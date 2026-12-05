// Lógica de apresentação do editor "Pontos de interação" (spec 133, T004). Funções puras: sem DOM nem Three.js,
// testadas em Node (interaction-editor-view.test.mjs). A tela (interaction.js) só liga estas funções ao preview e aos campos.
// Referencial: poses em coordenadas Unity locais ao objeto (frente +Z); o Three usa interaction-frame.js (involutivo).
import {
  createInteractionEditorState, createSlot, dirtyFields, EDITOR_STATUS, getStatus, isDirty, selectSlot, slotLabel, useFacesInsideObject, useFacing, validateEditorState,
} from "./interaction-editor-state.js";
import { quaternionMultiply, unityToThreePosition, unityToThreeRotation } from "./interaction-frame.js";

export const KEY_STEP_M = 0.01;
export const KEY_SHIFT_STEP_M = 0.1;
export const KEY_ROTATE_DEG = 15;
export const STATUS_TEXT = Object.freeze({
  [EDITOR_STATUS.DRAFT]: "Rascunho (alterações não salvas)",
  [EDITOR_STATUS.SAVED]: "Salvo",
  [EDITOR_STATUS.APPLIED]: "Aplicado no Unity",
  [EDITOR_STATUS.PROVEN]: "Comprovado no Unity",
});

const isVector = (value, length) => Array.isArray(value) && value.length === length && value.every(Number.isFinite);
const roundValue = (value) => Math.round(value * 1e6) / 1e6;

/** Estado do editor a partir de um perfil salvo. Nome de exibição (`label`) sai do slot e vai para `labels`. */
export function editorStateFromProfile(profile, { catalog = null } = {}) {
  const labels = {};
  const slots = (profile.slots ?? []).map(({ label, ...slot }) => {
    if (typeof label === "string" && label.trim()) labels[slot.slotId] = label.trim();
    return slot;
  });
  return { ...createInteractionEditorState({ ...profile, slots }, { catalog }), labels };
}

/** Perfil novo (ainda não salvo) com um slot inicial. O primeiro salvamento usa POST. */
export function newProfileState({ id, name, object }, { catalog = null, seedSlots = [] } = {}) {
  // Slots já existentes no objeto do Unity (aproximação e pose reais) entram como ponto de partida editável.
  const slots = seedSlots.filter((slot) => typeof slot?.slotId === "string" && slot.slotId).map((slot) => ({
    slotId: slot.slotId,
    activityIds: Array.isArray(slot.activityIds) ? [...slot.activityIds] : [],
    action: null,
    approach: slot.approach?.position && slot.approach?.rotation ? { position: [...slot.approach.position], rotation: [...slot.approach.rotation] } : null,
    use: slot.pose?.position && slot.pose?.rotation ? { position: [...slot.pose.position], rotation: [...slot.pose.rotation] } : null,
  }));
  const base = createInteractionEditorState({ schemaVersion: 1, id, name, object, slots }, { catalog });
  if (slots.length) return selectSlot(base, slots[0].slotId);
  return createSlot(base, { label: "Assento 1" });
}

/** Poses iniciais de um slot novo: uso no centro do objeto e aproximação 1 m à frente (+Z local, Unity), para o gizmo já ter o que mover. */
export function defaultSlotPoses() {
  return {
    approach: { position: [0, 0, 1], rotation: [0, 1, 0, 0] },
    use: { position: [0, 0, 0], rotation: [0, 0, 0, 1] },
  };
}

/** Corpo do PUT/POST: o perfil do rascunho com `label` de volta nos slots e sem `revision` (o servidor define). */
export function profileBody(state) {
  const { id, name, object, schemaVersion } = state.draft;
  return {
    schemaVersion: schemaVersion ?? 1,
    id,
    name,
    object,
    slots: state.draft.slots.map(({ label: _stored, ...slot }) => {
      const label = state.labels[slot.slotId];
      return label ? { ...slot, label } : slot;
    }),
  };
}

/** Pose com posição e rotação (as duas partes). Pose parcial (uma parte ainda não definida) não é desenhada nem usada para a frente. */
export function hasFullPose(pose) {
  return Boolean(pose) && Array.isArray(pose.position) && Array.isArray(pose.rotation);
}

/** Pose para edição: a parte ausente vira o padrão (posição zero, rotação identidade). Não altera a entrada. */
export function completePose(pose) {
  return {
    position: Array.isArray(pose?.position) ? [...pose.position] : [0, 0, 0],
    rotation: Array.isArray(pose?.rotation) ? [...pose.rotation] : [0, 0, 0, 1],
  };
}

/** Teclado: setas no plano do objeto, PageUp/PageDown na vertical, R gira 15° em torno de Y (Shift+R inverte). */
export function keyboardCommand(key, { shift = false } = {}) {
  const step = shift ? KEY_SHIFT_STEP_M : KEY_STEP_M;
  switch (key) {
    case "ArrowLeft": return { kind: "move", delta: [-step, 0, 0] };
    case "ArrowRight": return { kind: "move", delta: [step, 0, 0] };
    case "ArrowUp": return { kind: "move", delta: [0, 0, step] };
    case "ArrowDown": return { kind: "move", delta: [0, 0, -step] };
    case "PageUp": return { kind: "move", delta: [0, step, 0] };
    case "PageDown": return { kind: "move", delta: [0, -step, 0] };
    case "r":
    case "R": return { kind: "rotate", degrees: shift ? -KEY_ROTATE_DEG : KEY_ROTATE_DEG };
    default: return null;
  }
}

/** Aplica um comando a uma pose ({ position[3], rotation[4] }, Unity local). Devolve pose nova; a entrada não muda. */
export function poseAfterCommand(pose, command) {
  if (command.kind === "move") {
    return { position: pose.position.map((value, i) => roundValue(value + command.delta[i])), rotation: [...pose.rotation] };
  }
  const half = ((command.degrees * Math.PI) / 180) / 2;
  // Rotação em torno do Y local do objeto: pré-multiplica o quaternion da pose.
  return { position: [...pose.position], rotation: quaternionMultiply([0, Math.sin(half), 0, Math.cos(half)], pose.rotation) };
}

/** Transformação de marcador Three.js para uma pose Unity local (mesma função nos dois sentidos). */
export function markerTransform(pose) {
  return { position: unityToThreePosition(pose.position), quaternion: unityToThreeRotation(pose.rotation) };
}

/** Pose Unity local a partir da posição e do quaternion do marcador Three.js. */
export function poseFromMarker(position, quaternion) {
  return { position: unityToThreePosition(position), rotation: unityToThreeRotation(quaternion) };
}

/** Texto de campo numérico: aceita vírgula decimal. Vazio ou não finito → null (não grava). */
export function parseFieldNumber(text) {
  const normalized = String(text ?? "").trim().replace(",", ".");
  if (normalized === "") return null;
  const value = Number(normalized);
  return Number.isFinite(value) ? value : null;
}

/** Limites do objeto no referencial Three.js ({ min, max }), a partir de { min, max } ou { center, size } em Unity. */
export function boundsInThree(bounds) {
  let min = null;
  let max = null;
  if (bounds && isVector(bounds.min, 3) && isVector(bounds.max, 3)) {
    [min, max] = [bounds.min, bounds.max];
  } else if (bounds && isVector(bounds.center, 3) && isVector(bounds.size, 3)) {
    min = bounds.center.map((value, i) => value - bounds.size[i] / 2);
    max = bounds.center.map((value, i) => value + bounds.size[i] / 2);
  } else {
    return null;
  }
  const a = unityToThreePosition(min);
  const b = unityToThreePosition(max);
  return { min: a.map((value, i) => Math.min(value, b[i])), max: a.map((value, i) => Math.max(value, b[i])) };
}

/** Objetos do catálogo que podem virar perfil (exportados pelo Unity com status ok). */
export function creatableObjects(catalog) {
  const objects = Array.isArray(catalog?.interactionObjects) ? catalog.interactionObjects : [];
  return objects.filter((object) => object?.status === "ok" && /^[a-f0-9]{32}$/.test(object.prefabGuid ?? ""));
}

/** Linhas da lista de slots: rótulo, seleção, incompleto (erro de validação) e sujo por slot. */
export function slotRows(state) {
  const { errors } = validateEditorState(state);
  const incomplete = new Set(errors.map((error) => error.slotId));
  const dirty = dirtyFields(state);
  return state.draft.slots.map((slot) => ({
    slotId: slot.slotId,
    label: slotLabel(state, slot.slotId),
    selected: slot.slotId === state.selectedSlotId,
    incomplete: incomplete.has(slot.slotId),
    dirty: Boolean(dirty[slot.slotId]),
  }));
}

/** Slots que a última aplicação no Unity usou (resposta do bridge com dryRun falso e status applied). */
export function slotsInApplication(applyStatus) {
  if (applyStatus?.status !== "applied" || applyStatus.dryRun !== false) return [];
  return (applyStatus.slots ?? []).map((slot) => slot.slotId);
}

/** Revisão aplicada no Unity segundo o bridge, ou null. */
export function appliedRevisionOf(applyStatus) {
  if (applyStatus?.status !== "applied" || applyStatus.dryRun !== false) return null;
  return Number.isInteger(applyStatus.revision) ? applyStatus.revision : null;
}

/** Exclusão bloqueada quando o slot aparece na última aplicação no Unity. Motivo textual ou null. */
export function deletionBlockReason(state, slotId, applyStatus) {
  if (!slotsInApplication(applyStatus).includes(slotId)) return null;
  return `O slot "${slotLabel(state, slotId)}" é usado pela última aplicação no Unity; não pode ser excluído.`;
}

/** Texto de status exibido: rascunho enquanto houver edição; senão salvo, aplicado ou comprovado. */
export function statusText(state) {
  return STATUS_TEXT[getStatus(state)];
}

/** Resumo dos campos em conflito após 412, por slot. */
export function conflictSummary(conflict) {
  if (!conflict) return [];
  return Object.entries(conflict.fields ?? {}).map(([slotId, fields]) => `${slotId}: ${fields.join(", ")}`);
}

/** Mensagem de falha ao salvar. Em 412 o rascunho fica no editor; a mensagem usa a revisão e o documento devolvidos. */
export function saveFailureMessage(status, body = {}) {
  if (status === 412) {
    const revision = body.currentRevision ?? body.document?.revision;
    return `Este perfil foi alterado em outro lugar (revisão atual ${revision ?? "desconhecida"}). ` +
      "Seu rascunho foi mantido: revise os campos e salve de novo para sobrescrever a versão do servidor.";
  }
  if (status === 428) return "A revisão lida não foi enviada (If-Match). Recarregue o perfil.";
  if (status === 409) return body.error ?? "Já existe um perfil com este id.";
  if (status === 400 || status === 422) {
    const first = body.errors?.[0];
    return first ? `${body.error ?? "Perfil inválido."} ${first.path}: ${first.message}` : body.error ?? "Perfil inválido.";
  }
  return body.error ?? `Falha ao salvar (HTTP ${status}).`;
}

/**
 * Frente do ponto de uso e alerta de autoria (T005a). `inside` = a frente aponta para dentro dos limites do objeto.
 * Sem pose de uso completa: front null. Limites ausentes ou inválidos: alerta indisponível (note), nunca alerta falso.
 */
export function facingReport(slot, objectBounds) {
  if (!hasFullPose(slot?.use)) {
    return { front: null, inside: false, note: "Ponto de uso incompleto (posição e rotação): a frente aparece depois de definido." };
  }
  const front = useFacing(slot.use.rotation);
  if (!objectBounds) return { front, inside: false, note: "Sem limites do objeto: alerta de autoria indisponível." };
  try {
    return { front, inside: useFacesInsideObject(slot, objectBounds), note: null };
  } catch {
    return { front, inside: false, note: "Limites do objeto inválidos: alerta de autoria indisponível." };
  }
}

/**
 * Capacidade derivada dos slots reserváveis (T006): um slot é reserváveis quando não tem erro de validação
 * (ação, atividades, aproximação e uso completos). Não há contagem separada: a capacidade é o número desses slots.
 */
export function capacityOf(state) {
  const { errors } = validateEditorState(state);
  const blocked = new Set(errors.map((error) => error.slotId).filter((id) => id !== null));
  const total = state.draft.slots.length;
  const reservable = state.draft.slots.filter((slot) => !blocked.has(slot.slotId)).length;
  return { reservable, total };
}

/** Texto da capacidade para a tela. */
export function capacityText(state) {
  const { reservable, total } = capacityOf(state);
  if (total === 0) return "Capacidade: nenhum slot.";
  const plural = reservable === 1 ? "slot reservável" : "slots reserváveis";
  return `Capacidade: ${reservable} ${plural} de ${total} (derivada dos slots completos; não há campo separado).`;
}

const ID_RULE = /^[a-z0-9][a-z0-9_-]{1,63}$/;

/** Id e nome sugeridos para um perfil novo a partir do objeto do catálogo. O Id é sempre válido e não colide com `profiles`. */
export function suggestProfileIdentity(object, profiles = []) {
  const raw = String(object?.name || String(object?.displayPath ?? "").split("/").pop()?.replace(/\.[^.]*$/, "") || "objeto");
  const words = raw.normalize("NFD").replace(/[\u0300-\u036f]/g, "")
    .replace(/([a-z0-9])([A-Z])/g, "$1 $2").split(/[^A-Za-z0-9]+/).filter(Boolean).map((word) => word.toLowerCase());
  let base = words.join("-").slice(0, 60).replace(/-+$/, "");
  if (!ID_RULE.test(base)) base = "objeto";
  const taken = new Set((profiles ?? []).map((profile) => profile?.id));
  let id = base;
  for (let n = 2; taken.has(id); n += 1) id = `${base}-${n}`;
  return { id, name: words.join(" ") ? words.join(" ").replace(/^./, (c) => c.toUpperCase()) : "Objeto" };
}

/** O que "Editar este objeto" faz: criar (nenhum perfil), abrir (um) ou pedir escolha (vários). */
export function editTargetOf(object, profiles = []) {
  const own = (profiles ?? []).filter((profile) => object?.displayPath && profile?.objectDisplayPath === object.displayPath);
  if (own.length === 0) return { action: "create" };
  if (own.length === 1) return { action: "open", id: own[0].id };
  return { action: "choose", ids: own.map((profile) => profile.id) };
}

/** Próximo passo sugerido, só pelo estado. Texto vazio quando nada está pendente. */
export function nextStepHint({ hasObjects = true, editor = null, playbackLoaded = false } = {}) {
  if (!hasObjects) return "Exporte os objetos interativos pelo Unity para começar.";
  if (!editor) return "Escolha um objeto e clique em “Editar este objeto”.";
  const slot = editor.draft.slots.find((entry) => entry.slotId === editor.selectedSlotId) ?? null;
  if (!slot) return "Selecione ou crie um slot.";
  if (!slot.action) return "Escolha a ação publicada do slot.";
  if (!hasFullPose(slot.use)) return "Defina o ponto de uso (posição e rotação).";
  if (!playbackLoaded) return "Carregue a reprodução para ver o personagem.";
  if (isDirty(editor) || editor.serverRevision === null) return "Salve o perfil (Ctrl+S).";
  return "";
}

// Seletor "Ação publicada" (spec 152): nome vindo do servidor do Studio; sem nome, o id curto. O valor gravado é sempre o id.
const shortActionId = (id) => `${String(id).slice(0, 8)}…`;
const actionDisplayName = (id, entry) => (typeof entry?.name === "string" && entry.name.trim() ? entry.name.trim() : shortActionId(id));

/** Rótulo de uma opção: "Nome · capability"; sem capability, "Nome · sem alvo — não serve para slot". */
export function actionOptionLabel(id, entry) {
  const name = actionDisplayName(id, entry);
  const capability = entry?.capability;
  if (typeof capability !== "string" || !capability) return `${name} · sem alvo — não serve para slot`;
  return `${name} · ${capability}`;
}

/** Opções do seletor de ação ({ value: id, label, title: id }), ordenadas por nome (pt-BR, sem acento). Sem catálogo: []. */
export function actionOptions(catalog) {
  const actions = catalog?.actions && typeof catalog.actions === "object" ? catalog.actions : {};
  const collator = new Intl.Collator("pt-BR", { sensitivity: "base", numeric: true });
  return Object.keys(actions)
    .sort((a, b) => collator.compare(actionDisplayName(a, actions[a]), actionDisplayName(b, actions[b])) || (a < b ? -1 : a > b ? 1 : 0))
    .map((id) => ({ value: id, label: actionOptionLabel(id, actions[id]), title: id }));
}

/** Linha de ajuda do seletor: de onde vem a lista e quais ações salvas no Studio ainda não estão publicadas. */
export function unpublishedHelp(catalog) {
  const base = "A lista traz só ações publicadas como atividade no Unity.";
  const unpublished = Array.isArray(catalog?.unpublished) ? catalog.unpublished : [];
  if (unpublished.length === 0) return base;
  const names = unpublished.map((entry) => (typeof entry?.name === "string" && entry.name.trim() ? entry.name.trim() : shortActionId(entry?.id)));
  return `${base} Salvas no Studio e ainda não publicadas: ${names.join(", ")} ` +
    "(aplicar no Unity e publicar como atividade: Freyja → Studio Proof → Publicar ação como atividade).";
}

/** Spec 153: texto da conexão; avisa quando o servidor diz que os perfis não são persistidos (container sem a pasta montada). */
export function connectionText(storage) {
  return storage?.persistent === false
    ? "Autoria conectada. ATENÇÃO: os perfis NÃO estão sendo persistidos (pasta do servidor sem mount); eles somem ao recriar o container."
    : "Autoria conectada.";
}
