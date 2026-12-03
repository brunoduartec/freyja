// Estado puro do editor "Pontos de interação" (spec 133, US1/US2, FR-002, FR-004, FR-005).
// Browser-safe: sem node:* (o gerador de slotId usa globalThis.crypto). Formato do perfil igual ao v1 de interaction-profile.js:
// { schemaVersion, id, name, revision, object, slots: [{ slotId, activityIds, action: {id, revision}, approach, use }] },
// onde approach/use = { position[3], rotation[4] } no referencial local do objeto (Unity, frente +Z).
//
// Contrato: cada operação devolve um estado novo; o anterior não muda (objetos congelados). Operações inválidas
// lançam InteractionEditorError; problemas do rascunho aparecem em validateEditorState ({ valid, errors, warnings }).
// Nome de exibição do slot fica em `labels` (fora do perfil: o schema v1 rejeita campos extras em slot).
// Histórico: uma pilha de instantâneos do rascunho; um gesto (beginGesture..endGesture) é um único passo.
// Não reutiliza AuthoringState: ele guarda um único transform, não uma lista de slots com rascunho por campo.

export const INTERACTION_EDITOR_OVERLAP_THRESHOLD_M = 0.3;
export const INTERACTION_EDITOR_HISTORY_LIMIT = 100;
export const EDITOR_STATUS = Object.freeze({ DRAFT: "draft", SAVED: "saved", APPLIED: "applied", PROVEN: "proven" });
export const SLOT_EDIT_FIELDS = Object.freeze([
  "approach.position", "approach.rotation", "use.position", "use.rotation", "activityIds", "action",
]);

const SLOT_ID_PATTERN = /^[A-Za-z][A-Za-z0-9_-]{2,63}$/;
const LABEL_MAX_LENGTH = 80;
const MAX_ID_ATTEMPTS = 100;
const EPSILON = 1e-8;

export class InteractionEditorError extends Error {
  constructor(code, message) {
    super(message);
    this.name = "InteractionEditorError";
    this.code = code;
  }
}

const clone = (value) => structuredClone(value);
const sameJson = (a, b) => JSON.stringify(a) === JSON.stringify(b);
const isFiniteVector = (value, length) => Array.isArray(value) && value.length === length && value.every(Number.isFinite);

function deepFreeze(value) {
  if (value && typeof value === "object" && !Object.isFrozen(value)) {
    Object.values(value).forEach(deepFreeze);
    Object.freeze(value);
  }
  return value;
}

function normalizeQuaternion(value) {
  if (!isFiniteVector(value, 4)) throw new InteractionEditorError("invalid_value", "Rotação precisa de quatro números finitos (quaternion).");
  const magnitude = Math.hypot(...value);
  if (magnitude < EPSILON) throw new InteractionEditorError("invalid_value", "A rotação precisa ser um quaternion não nulo.");
  return value.map((component) => component / magnitude);
}

function normalizeFieldValue(field, value) {
  if (field === "action") {
    if (value === null) return null;
    if (!value || typeof value.id !== "string" || !value.id.trim() || typeof value.revision !== "string" || !value.revision.trim()) {
      throw new InteractionEditorError("invalid_value", "Ação precisa de id e revision (token texto não vazio).");
    }
    return { id: value.id, revision: value.revision };
  }
  if (field === "activityIds") {
    if (!Array.isArray(value) || !value.every((id) => typeof id === "string" && id.trim() !== "")) {
      throw new InteractionEditorError("invalid_value", "Atividades precisam ser textos não vazios.");
    }
    return [...value];
  }
  if (value === null) return null;
  if (field.endsWith(".position")) {
    if (!isFiniteVector(value, 3)) throw new InteractionEditorError("invalid_value", "Posição precisa de três números finitos.");
    return [...value];
  }
  return normalizeQuaternion(value);
}

function emptyValue(field) {
  if (field === "activityIds") return [];
  return null;
}

function readField(slot, field) {
  if (field === "activityIds" || field === "action") return slot?.[field] ?? emptyValue(field);
  const [pose, part] = field.split(".");
  return slot?.[pose]?.[part] ?? null;
}

function writeField(slot, field, value) {
  if (field === "activityIds" || field === "action") {
    slot[field] = value;
    return;
  }
  const [pose, part] = field.split(".");
  if (value === null && slot[pose] == null) return;
  const next = { position: null, rotation: null, ...(slot[pose] ?? {}), [part]: value };
  slot[pose] = next.position === null && next.rotation === null ? null : next;
}

function findSlot(slots, slotId) {
  return slots.find((slot) => slot.slotId === slotId);
}

function requireDraftSlot(state, slotId) {
  const slot = findSlot(state.draft.slots, slotId);
  if (!slot) throw new InteractionEditorError("slot_not_found", `Slot "${slotId}" não existe no rascunho.`);
  return slot;
}

function requireField(field) {
  if (!SLOT_EDIT_FIELDS.includes(field)) {
    throw new InteractionEditorError("unknown_field", `Campo "${field}" não é editável (slotId é imutável).`);
  }
}

function normalizeLabel(label) {
  const trimmed = typeof label === "string" ? label.trim() : "";
  if (!trimmed || trimmed.length > LABEL_MAX_LENGTH) {
    throw new InteractionEditorError("invalid_label", `Nome de exibição: de 1 a ${LABEL_MAX_LENGTH} caracteres.`);
  }
  return trimmed;
}

function snapshotOf(state) {
  return { draft: state.draft, labels: state.labels };
}

// Registra um passo no histórico, salvo quando há um gesto aberto (o passo é gravado no endGesture).
function commit(state, draft, labels = state.labels) {
  if (sameJson(draft, state.draft) && sameJson(labels, state.labels)) return state;
  const next = { ...state, draft, labels };
  if (state.gesture) return deepFreeze(next);
  return deepFreeze({
    ...next,
    past: [...state.past, snapshotOf(state)].slice(-INTERACTION_EDITOR_HISTORY_LIMIT),
    future: [],
  });
}

/** Slot → rótulo de exibição (o slotId quando não há nome). */
export function slotLabel(state, slotId) {
  return state.labels[slotId] ?? slotId;
}

export function createInteractionEditorState(profile, { catalog = null, overlapThresholdM = INTERACTION_EDITOR_OVERLAP_THRESHOLD_M } = {}) {
  if (!profile || typeof profile !== "object" || !Array.isArray(profile.slots)) {
    throw new InteractionEditorError("invalid_profile", "O perfil precisa ter a lista de slots.");
  }
  if (!Number.isFinite(overlapThresholdM) || overlapThresholdM < 0) {
    throw new InteractionEditorError("invalid_threshold", "Limiar de sobreposição precisa ser um número não negativo (metros).");
  }
  return deepFreeze({
    saved: clone(profile),
    draft: clone(profile),
    selectedSlotId: null,
    labels: {},
    status: profile.revision ? EDITOR_STATUS.SAVED : EDITOR_STATUS.DRAFT,
    serverRevision: profile.revision ?? null,
    conflict: null,
    gesture: null,
    past: [],
    future: [],
    config: { catalog: catalog ? clone(catalog) : null, overlapThresholdM },
  });
}

// Seleção (não entra no histórico)

export function selectSlot(state, slotId) {
  if (slotId !== null && !findSlot(state.draft.slots, slotId)) {
    throw new InteractionEditorError("slot_not_found", `Slot "${slotId}" não existe no rascunho.`);
  }
  return deepFreeze({ ...state, selectedSlotId: slotId });
}

export function getSelectedSlot(state) {
  return state.selectedSlotId === null ? null : findSlot(state.draft.slots, state.selectedSlotId) ?? null;
}

// Edição de campos e histórico por gesto

export function setSlotField(state, slotId, field, value) {
  requireField(field);
  requireDraftSlot(state, slotId);
  const normalized = normalizeFieldValue(field, value);
  const draft = clone(state.draft);
  writeField(findSlot(draft.slots, slotId), field, normalized);
  return commit(state, deepFreeze(draft));
}

export function beginGesture(state) {
  if (state.gesture) return state;
  return deepFreeze({ ...state, gesture: snapshotOf(state) });
}

export function endGesture(state) {
  if (!state.gesture) return state;
  const before = state.gesture;
  const closed = { ...state, gesture: null };
  if (sameJson(before.draft, state.draft) && sameJson(before.labels, state.labels)) return deepFreeze(closed);
  return deepFreeze({
    ...closed,
    past: [...state.past, before].slice(-INTERACTION_EDITOR_HISTORY_LIMIT),
    future: [],
  });
}

export const canUndo = (state) => !state.gesture && state.past.length > 0;
export const canRedo = (state) => !state.gesture && state.future.length > 0;

export function undo(state) {
  if (!canUndo(state)) return state;
  const previous = state.past[state.past.length - 1];
  return deepFreeze({
    ...state,
    draft: previous.draft,
    labels: previous.labels,
    past: state.past.slice(0, -1),
    future: [...state.future, snapshotOf(state)],
  });
}

export function redo(state) {
  if (!canRedo(state)) return state;
  const next = state.future[state.future.length - 1];
  return deepFreeze({
    ...state,
    draft: next.draft,
    labels: next.labels,
    past: [...state.past, snapshotOf(state)],
    future: state.future.slice(0, -1),
  });
}

// Slots: criar, duplicar, renomear, excluir

function nextSlotId(state, idFactory) {
  const used = new Set([...state.draft.slots, ...state.saved.slots].map((slot) => slot.slotId));
  for (let attempt = 0; attempt < MAX_ID_ATTEMPTS; attempt += 1) {
    const id = idFactory();
    if (typeof id === "string" && SLOT_ID_PATTERN.test(id) && !used.has(id)) return id;
  }
  throw new InteractionEditorError("slot_id_exhausted", "Não foi possível gerar um slotId novo e único.");
}

export function generateSlotId() {
  const bytes = globalThis.crypto.getRandomValues(new Uint8Array(4));
  return `slot_${[...bytes].map((byte) => byte.toString(16).padStart(2, "0")).join("")}`;
}

export function createSlot(state, { label, idFactory = generateSlotId } = {}) {
  if (state.gesture) throw new InteractionEditorError("gesture_open", "Feche o gesto em andamento antes de criar um slot.");
  const slotId = nextSlotId(state, idFactory);
  const draft = clone(state.draft);
  draft.slots.push({ slotId, activityIds: [], action: null, approach: null, use: null });
  const labels = { ...state.labels };
  if (label !== undefined) labels[slotId] = normalizeLabel(label);
  const next = commit(state, deepFreeze(draft), labels);
  return deepFreeze({ ...next, selectedSlotId: slotId });
}

export function duplicateSlot(state, slotId, { idFactory = generateSlotId } = {}) {
  const source = requireDraftSlot(state, slotId);
  const newId = nextSlotId(state, idFactory);
  const draft = clone(state.draft);
  const copy = { ...clone(source), slotId: newId };
  const index = draft.slots.findIndex((slot) => slot.slotId === slotId);
  draft.slots.splice(index + 1, 0, copy);
  const labels = { ...state.labels, [newId]: `${slotLabel(state, slotId)} (cópia)`.slice(0, LABEL_MAX_LENGTH) };
  const next = commit(state, deepFreeze(draft), labels);
  return deepFreeze({ ...next, selectedSlotId: newId });
}

export function renameSlot(state, slotId, label) {
  requireDraftSlot(state, slotId);
  return commit(state, state.draft, { ...state.labels, [slotId]: normalizeLabel(label) });
}

/** Exclusão bloqueada quando `isSlotReferenced(slotId)` é verdadeiro (aplicação no Unity, dependência injetada, síncrona). */
export function deleteSlot(state, slotId, { isSlotReferenced = () => false } = {}) {
  requireDraftSlot(state, slotId);
  if (isSlotReferenced(slotId)) {
    throw new InteractionEditorError("slot_referenced", `Slot "${slotId}" é usado por aplicação no Unity; não pode ser excluído.`);
  }
  const draft = clone(state.draft);
  draft.slots = draft.slots.filter((slot) => slot.slotId !== slotId);
  const labels = { ...state.labels };
  delete labels[slotId];
  const next = commit(state, deepFreeze(draft), labels);
  return deepFreeze({ ...next, selectedSlotId: state.selectedSlotId === slotId ? null : state.selectedSlotId });
}

// Rascunho: sujo por slot e por campo; descartar restaura o salvo

export function dirtyFields(state) {
  const result = {};
  const savedById = new Map(state.saved.slots.map((slot) => [slot.slotId, slot]));
  const draftIds = new Set(state.draft.slots.map((slot) => slot.slotId));
  for (const slot of state.draft.slots) {
    const saved = savedById.get(slot.slotId);
    if (!saved) {
      result[slot.slotId] = ["slot:added"];
      continue;
    }
    const changed = SLOT_EDIT_FIELDS.filter((field) => !sameJson(readField(saved, field), readField(slot, field)));
    if (changed.length) result[slot.slotId] = changed;
  }
  for (const slot of state.saved.slots) {
    if (!draftIds.has(slot.slotId)) result[slot.slotId] = ["slot:removed"];
  }
  return result;
}

export const isDirty = (state) => Object.keys(dirtyFields(state)).length > 0;

/** Status exibido: rascunho enquanto houver edição não salva; senão o último estado persistido. */
export function getStatus(state) {
  return isDirty(state) ? EDITOR_STATUS.DRAFT : state.status;
}

export function discardFieldDraft(state, slotId, field) {
  requireField(field);
  requireDraftSlot(state, slotId);
  const savedSlot = findSlot(state.saved.slots, slotId);
  const value = savedSlot ? clone(readField(savedSlot, field)) : emptyValue(field);
  const draft = clone(state.draft);
  writeField(findSlot(draft.slots, slotId), field, value);
  return commit(state, deepFreeze(draft));
}

export function discardSlotDraft(state, slotId) {
  const draftSlot = findSlot(state.draft.slots, slotId);
  const savedSlot = findSlot(state.saved.slots, slotId);
  if (!savedSlot) {
    if (!draftSlot) return state;
    const labels = { ...state.labels };
    delete labels[slotId];
    const next = commit(state, deepFreeze({ ...clone(state.draft), slots: state.draft.slots.filter((slot) => slot.slotId !== slotId) }), labels);
    return deepFreeze({ ...next, selectedSlotId: state.selectedSlotId === slotId ? null : state.selectedSlotId });
  }
  const slots = draftSlot
    ? state.draft.slots.map((slot) => (slot.slotId === slotId ? clone(savedSlot) : clone(slot)))
    : [...state.draft.slots.map((slot) => clone(slot))];
  if (!draftSlot) {
    const index = state.saved.slots.indexOf(savedSlot);
    slots.splice(Math.min(index, slots.length), 0, clone(savedSlot));
  }
  return commit(state, deepFreeze({ ...clone(state.draft), slots }));
}

// Validação (erros bloqueiam salvar; avisos não)

export function validateEditorState(state) {
  const errors = [];
  const warnings = [];
  const catalog = state.config.catalog;
  const slots = state.draft.slots;
  const fail = (slotId, path, code, message) => errors.push({ slotId, path, code, message });

  if (slots.length === 0) fail(null, "slots", "slots_required", "Informe ao menos um slot.");

  const seen = new Set();
  slots.forEach((slot, index) => {
    const base = `slots[${index}]`;
    const id = slot.slotId;
    if (!SLOT_ID_PATTERN.test(id)) {
      fail(id, `${base}.slotId`, "slot_incomplete", "slotId: letras, números, _ ou -, 3 a 64 caracteres.");
    } else if (seen.has(id)) {
      fail(id, `${base}.slotId`, "slot_duplicate", `slotId "${id}" já usado neste perfil.`);
    }
    seen.add(id);

    if (!Array.isArray(slot.activityIds) || slot.activityIds.length === 0) {
      fail(id, `${base}.activityIds`, "slot_incomplete", "Informe ao menos uma atividade.");
    }

    for (const pose of ["approach", "use"]) {
      for (const part of ["position", "rotation"]) {
        if (readField(slot, `${pose}.${part}`) === null) {
          fail(id, `${base}.${pose}.${part}`, "slot_incomplete", `Slot sem ${pose === "approach" ? "aproximação" : "ponto de uso"} (${part}).`);
        }
      }
    }

    if (!slot.action) {
      fail(id, `${base}.action`, "slot_incomplete", "Escolha uma ação publicada.");
    } else if (catalog) {
      const published = catalog.actions?.[slot.action.id];
      if (!published) {
        fail(id, `${base}.action.id`, "reference_missing", `Ação "${slot.action.id}" não está publicada.`);
      } else if (String(published.revision) !== slot.action.revision) {
        fail(id, `${base}.action.revision`, "reference_stale", `Revisão ${slot.action.revision} difere da publicada (${published.revision}).`);
      }
      (slot.activityIds ?? []).forEach((activity, position) => {
        const capability = catalog.activityCapabilities?.[activity];
        if (capability === undefined) {
          fail(id, `${base}.activityIds[${position}]`, "reference_missing", `Atividade "${activity}" não existe no catálogo.`);
        } else if (published && capability !== published.capability) {
          fail(id, `${base}.activityIds[${position}]`, "capability_mismatch",
            `Atividade "${activity}" pede "${capability}", mas a ação "${slot.action.id}" entrega "${published.capability}".`);
        }
      });
    }
  });

  const threshold = state.config.overlapThresholdM;
  const withUse = slots.filter((slot) => readField(slot, "use.position") !== null);
  for (let i = 0; i < withUse.length; i += 1) {
    for (let j = i + 1; j < withUse.length; j += 1) {
      const a = withUse[i].use.position;
      const b = withUse[j].use.position;
      const distance = Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);
      if (distance < threshold) {
        warnings.push({
          code: "use_overlap",
          slotIds: [withUse[i].slotId, withUse[j].slotId],
          distanceM: distance,
          message: `Pontos de uso de "${withUse[i].slotId}" e "${withUse[j].slotId}" estão a ${distance.toFixed(2)} m (limiar ${threshold} m): possível sobreposição de poses (aviso de autoria).`,
        });
      }
    }
  }

  return { valid: errors.length === 0, errors, warnings };
}

// Ciclo de vida: rascunho → salvo → aplicado → comprovado
// Transições: salvar exige rascunho válido (de qualquer status, inclusive aplicado/comprovado: a cópia do Unity fica desatualizada);
// aplicar exige rascunho sem edição pendente e revisão salva igual à informada (saved|applied|proven → applied; proven volta a applied);
// comprovar exige aplicado (applied → proven). Não há saved → proven direto nem draft → applied/proven.

function requireIdle(state) {
  if (state.gesture) throw new InteractionEditorError("gesture_open", "Feche o gesto em andamento antes desta operação.");
}

export function markSaved(state, { document = null, serverRevision } = {}) {
  requireIdle(state);
  if (!Number.isInteger(serverRevision) || serverRevision < 1) {
    throw new InteractionEditorError("invalid_revision", "Revisão do servidor: inteiro a partir de 1.");
  }
  if (!validateEditorState(state).valid) {
    throw new InteractionEditorError("invalid_draft", "O rascunho tem erros de validação; corrija antes de salvar.");
  }
  const saved = clone(document ?? state.draft);
  saved.revision = serverRevision;
  return deepFreeze({
    ...state,
    saved,
    draft: clone(saved),
    status: EDITOR_STATUS.SAVED,
    serverRevision,
    conflict: null,
  });
}

export function markApplied(state, { revision } = {}) {
  requireIdle(state);
  if (isDirty(state) || state.status === EDITOR_STATUS.DRAFT) {
    throw new InteractionEditorError("unsaved_changes", "Salve o rascunho antes de aplicar no Unity.");
  }
  if (revision !== state.saved.revision) {
    throw new InteractionEditorError("revision_mismatch", `Aplicação pede a revisão ${revision}; o salvo é ${state.saved.revision}.`);
  }
  return deepFreeze({ ...state, status: EDITOR_STATUS.APPLIED });
}

export function markProven(state, { revision } = {}) {
  requireIdle(state);
  if (isDirty(state) || state.status !== EDITOR_STATUS.APPLIED) {
    throw new InteractionEditorError("invalid_transition", "Só um perfil aplicado no Unity, sem edição pendente, pode ser comprovado.");
  }
  if (revision !== state.saved.revision) {
    throw new InteractionEditorError("revision_mismatch", `Comprovação pede a revisão ${revision}; o salvo é ${state.saved.revision}.`);
  }
  return deepFreeze({ ...state, status: EDITOR_STATUS.PROVEN });
}

/**
 * Revisão otimista (412): adota a revisão e o perfil do servidor. Campo que o autor não editou recebe o valor do servidor;
 * campo editado localmente e alterado no servidor vira conflito (fica no rascunho, marcado em `conflict.fields`).
 * O histórico é descartado, pois a base mudou.
 */
export function markConflict(state, { serverRevision, serverDocument } = {}) {
  if (!Number.isInteger(serverRevision) || serverRevision < 1) {
    throw new InteractionEditorError("invalid_revision", "Revisão do servidor: inteiro a partir de 1.");
  }
  if (!serverDocument || typeof serverDocument !== "object" || !Array.isArray(serverDocument.slots)) {
    throw new InteractionEditorError("invalid_profile", "Conflito precisa do perfil do servidor para rebasear o rascunho.");
  }
  const oldById = new Map(state.saved.slots.map((slot) => [slot.slotId, slot]));
  const newById = new Map(serverDocument.slots.map((slot) => [slot.slotId, slot]));
  const conflictFields = {};
  const slots = [];

  for (const slot of state.draft.slots) {
    const oldSlot = oldById.get(slot.slotId);
    const newSlot = newById.get(slot.slotId);
    if (!oldSlot) {
      slots.push(clone(slot));
      continue;
    }
    if (!newSlot) {
      if (sameJson(oldSlot, slot)) continue;
      conflictFields[slot.slotId] = ["slot:removed-on-server"];
      slots.push(clone(slot));
      continue;
    }
    const rebased = clone(slot);
    for (const field of SLOT_EDIT_FIELDS) {
      const local = readField(slot, field);
      const base = readField(oldSlot, field);
      const remote = readField(newSlot, field);
      if (sameJson(local, base)) {
        writeField(rebased, field, clone(remote));
      } else if (!sameJson(local, remote)) {
        (conflictFields[slot.slotId] ??= []).push(field);
      }
    }
    slots.push(rebased);
  }

  for (const newSlot of serverDocument.slots) {
    if (!oldById.has(newSlot.slotId) && !findSlot(state.draft.slots, newSlot.slotId)) slots.push(clone(newSlot));
  }

  const saved = clone(serverDocument);
  saved.revision = serverRevision;
  const draft = { ...clone(state.draft), slots };
  return deepFreeze({
    ...state,
    saved,
    draft,
    status: EDITOR_STATUS.SAVED,
    serverRevision,
    conflict: { serverRevision, fields: conflictFields },
    gesture: null,
    past: [],
    future: [],
  });
}

export function clearConflict(state) {
  return deepFreeze({ ...state, conflict: null });
}

// Orientação (alerta de autoria; não é validação de colisão).

/** Frente do ponto de uso: +Z local girado pelo quaternion [x, y, z, w] (Unity, mão esquerda, frente +Z). */
export function useFacing(useRotation) {
  const [x, y, z, w] = normalizeQuaternion(useRotation);
  const forward = [0, 0, 1];
  // v' = v + 2w(u×v) + 2u×(u×v), com u = (x, y, z); equivale a q v q* para quaternion unitário.
  const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const u = [x, y, z];
  const t = cross(u, forward).map((component) => 2 * component);
  const uxt = cross(u, t);
  return [0, 1, 2].map((i) => forward[i] + w * t[i] + uxt[i]);
}

function boundsCenter(bounds) {
  if (bounds && isFiniteVector(bounds.center, 3)) return bounds.center;
  if (bounds && isFiniteVector(bounds.min, 3) && isFiniteVector(bounds.max, 3)) {
    return bounds.min.map((value, i) => (value + bounds.max[i]) / 2);
  }
  throw new InteractionEditorError("invalid_bounds", "Limites do objeto: { center[3] } ou { min[3], max[3] }.");
}

/**
 * Alerta de autoria: true quando a frente do `use` aponta para o centro dos limites do objeto
 * (produto escalar entre a frente e o vetor use→centro > 0). Ponto de uso sem posição ou rotação: false.
 */
export function useFacesInsideObject(slot, objectBounds) {
  const use = slot?.use;
  if (!use || !isFiniteVector(use.position, 3) || !isFiniteVector(use.rotation, 4)) return false;
  const center = boundsCenter(objectBounds);
  const facing = useFacing(use.rotation);
  const toCenter = center.map((value, i) => value - use.position[i]);
  return facing.reduce((sum, component, i) => sum + component * toCenter[i], 0) > 0;
}
