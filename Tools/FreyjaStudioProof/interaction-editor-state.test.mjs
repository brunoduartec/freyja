import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import {
  INTERACTION_EDITOR_OVERLAP_THRESHOLD_M,
  InteractionEditorError,
  beginGesture,
  canRedo,
  canUndo,
  clearConflict,
  createInteractionEditorState,
  createSlot,
  deleteSlot,
  discardFieldDraft,
  discardSlotDraft,
  dirtyFields,
  duplicateSlot,
  endGesture,
  getSelectedSlot,
  getStatus,
  isDirty,
  markApplied,
  markConflict,
  markProven,
  markSaved,
  redo,
  renameSlot,
  selectSlot,
  setSlotField,
  slotLabel,
  undo,
  useFacesInsideObject,
  useFacing,
  validateEditorState,
} from "./interaction-editor-state.js";

const CATALOG = {
  prefabGuids: ["0123456789abcdef0123456789abcdef"],
  actions: {
    sit_bench: { revision: "hash-a1", capability: "sit" },
    drink_well: { revision: "hash-w1", capability: "drink" },
  },
  activityCapabilities: { sit: "sit", sit_alt: "sit", collect: "drink" },
};

const profileFixture = () => ({
  schemaVersion: 1,
  id: "bench-park",
  name: "Banco do parque",
  revision: 3,
  object: {
    prefabGuid: "0123456789abcdef0123456789abcdef",
    fileId: "100100000",
    displayPath: "Assets/_Project/Props/Bench.prefab",
    scale: [1, 1, 1],
  },
  slots: [
    {
      slotId: "seat_left",
      activityIds: ["sit"],
      action: { id: "sit_bench", revision: "hash-a1" },
      approach: { position: [-0.6, 0, 0.2], rotation: [0, 0, 0, 1] },
      use: { position: [-0.43, 0.4, 0], rotation: [0, 1, 0, 0] },
    },
    {
      slotId: "seat_right",
      activityIds: ["sit"],
      action: { id: "sit_bench", revision: "hash-a1" },
      approach: { position: [0.6, 0, 0.2], rotation: [0, 0, 0, 1] },
      use: { position: [0.43, 0.4, 0], rotation: [0, 1, 0, 0] },
    },
  ],
});

const newState = (profile = profileFixture(), options = { catalog: CATALOG }) =>
  createInteractionEditorState(profile, options);

const seatLeft = (state) => state.draft.slots.find((slot) => slot.slotId === "seat_left");
const seatRight = (state) => state.draft.slots.find((slot) => slot.slotId === "seat_right");

// Perfil de referência (ao salvar, o servidor devolve a revisão nova).
const savedAs = (state, revision) => {
  const document = structuredClone(state.draft);
  document.revision = revision;
  return document;
};

test("perfil carregado: slots, status salvo, nenhuma seleção e nada sujo", () => {
  const state = newState();
  assert.equal(state.draft.slots.length, 2);
  assert.equal(state.selectedSlotId, null);
  assert.equal(getSelectedSlot(state), null);
  assert.equal(getStatus(state), "saved");
  assert.equal(isDirty(state), false);
  assert.deepEqual(dirtyFields(state), {});
  assert.deepEqual(validateEditorState(state), { valid: true, errors: [], warnings: [] });
});

test("seleção de slot: seleciona, limpa e recusa slot inexistente", () => {
  const selected = selectSlot(newState(), "seat_right");
  assert.equal(selected.selectedSlotId, "seat_right");
  assert.equal(getSelectedSlot(selected).slotId, "seat_right");
  assert.equal(selectSlot(selected, null).selectedSlotId, null);
  assert.throws(() => selectSlot(selected, "nao_existe"), (error) => error instanceof InteractionEditorError && error.code === "slot_not_found");
});

test("rascunho por campo: editar use.position sujá só aquele campo e descartar restaura o salvo", () => {
  const edited = setSlotField(newState(), "seat_left", "use.position", [-0.5, 0.45, 0.02]);
  assert.deepEqual(dirtyFields(edited), { seat_left: ["use.position"] });
  assert.equal(getStatus(edited), "draft");
  assert.deepEqual(seatLeft(edited).use.position, [-0.5, 0.45, 0.02]);

  const discarded = discardFieldDraft(edited, "seat_left", "use.position");
  assert.deepEqual(seatLeft(discarded).use.position, [-0.43, 0.4, 0]);
  assert.equal(isDirty(discarded), false);
  assert.equal(getStatus(discarded), "saved");
});

test("rascunho por slot: edições em campos distintos e descarte do slot inteiro", () => {
  let state = setSlotField(newState(), "seat_left", "approach.position", [-0.7, 0, 0.1]);
  state = setSlotField(state, "seat_left", "activityIds", ["sit", "sit_alt"]);
  state = setSlotField(state, "seat_right", "action", { id: "sit_bench", revision: "hash-a1" });
  assert.deepEqual(dirtyFields(state), { seat_left: ["approach.position", "activityIds"] });

  const discarded = discardSlotDraft(state, "seat_left");
  assert.deepEqual(dirtyFields(discarded), {});
  assert.deepEqual(seatLeft(discarded).activityIds, ["sit"]);
});

test("campos de pose: rotação é normalizada, quaternion nulo e posição inválida são recusados", () => {
  const state = setSlotField(newState(), "seat_left", "approach.rotation", [0, 0, 0, 2]);
  assert.deepEqual(seatLeft(state).approach.rotation, [0, 0, 0, 1]);
  assert.throws(() => setSlotField(state, "seat_left", "use.rotation", [0, 0, 0, 0]), InteractionEditorError);
  assert.throws(() => setSlotField(state, "seat_left", "use.position", [0, Number.NaN, 0]), InteractionEditorError);
});

test("slotId é imutável: campo fora da lista editável é recusado", () => {
  assert.throws(() => setSlotField(newState(), "seat_left", "slotId", "outro_id"), (error) => error.code === "unknown_field");
});

test("undo/redo: um gesto com vários movimentos vira um passo", () => {
  const original = newState();
  let state = beginGesture(original);
  state = setSlotField(state, "seat_left", "use.position", [-0.44, 0.41, 0]);
  state = setSlotField(state, "seat_left", "use.position", [-0.46, 0.42, 0.01]);
  state = setSlotField(state, "seat_left", "use.position", [-0.47, 0.43, 0.02]);
  assert.equal(canUndo(state), false, "durante o gesto não há passo desfazível");
  state = endGesture(state);
  assert.equal(canUndo(state), true);

  const undone = undo(state);
  assert.deepEqual(seatLeft(undone).use.position, [-0.43, 0.4, 0]);
  assert.equal(canUndo(undone), false);
  assert.equal(canRedo(undone), true);

  const redone = redo(undone);
  assert.deepEqual(seatLeft(redone).use.position, [-0.47, 0.43, 0.02]);
});

test("undo/redo: edição fora de gesto vira passo; nova edição apaga o refazer", () => {
  let state = setSlotField(newState(), "seat_left", "use.position", [-0.5, 0.4, 0]);
  state = setSlotField(state, "seat_right", "use.position", [0.5, 0.4, 0]);
  state = undo(state);
  assert.deepEqual(seatRight(state).use.position, [0.43, 0.4, 0]);
  state = setSlotField(state, "seat_left", "use.position", [-0.55, 0.4, 0]);
  assert.equal(canRedo(state), false);
});

test("undo/redo: sem histórico devolve o mesmo estado", () => {
  const state = newState();
  assert.equal(undo(state), state);
  assert.equal(redo(state), state);
});

test("criar slot: ID novo, único entre rascunho e salvo, selecionado e incompleto", () => {
  const ids = ["seat_left", "seat_right"];
  const state = createSlot(newState(), { idFactory: () => ids.shift() ?? "slot_novo01" });
  const created = state.draft.slots.at(-1);
  assert.equal(created.slotId, "slot_novo01");
  assert.equal(state.selectedSlotId, "slot_novo01");
  assert.equal(created.approach, null);
  assert.equal(validateEditorState(state).valid, false);
  assert.deepEqual(dirtyFields(state), { slot_novo01: ["slot:added"] });
});

test("criar slot: ID repetido em loop é recusado sem travar", () => {
  assert.throws(() => createSlot(newState(), { idFactory: () => "seat_left" }), (error) => error.code === "slot_id_exhausted");
});

test("criar slot gera IDs padrão de 8 hexadecimais", () => {
  const state = createSlot(newState());
  assert.match(state.selectedSlotId, /^slot_[0-9a-f]{8}$/);
});

test("renomear não muda slotId nem referências e volta com desfazer", () => {
  const before = newState();
  const renamed = renameSlot(before, "seat_left", "Assento da janela");
  assert.equal(slotLabel(renamed, "seat_left"), "Assento da janela");
  assert.equal(renamed.draft.slots[0].slotId, "seat_left");
  assert.deepEqual(seatLeft(renamed), seatLeft(before));
  assert.deepEqual(dirtyFields(renamed), {}, "rótulo não é campo do perfil v1");
  assert.equal(slotLabel(undo(renamed), "seat_left"), "seat_left");
  assert.throws(() => renameSlot(before, "seat_left", "   "), (error) => error.code === "invalid_label");
});

test("duplicar slot gera slotId novo e copia a configuração", () => {
  const state = duplicateSlot(newState(), "seat_left", { idFactory: () => "seat_copy1" });
  assert.equal(state.selectedSlotId, "seat_copy1");
  const copy = state.draft.slots.find((slot) => slot.slotId === "seat_copy1");
  assert.deepEqual(copy.use, seatLeft(state).use);
  assert.deepEqual(copy.action, { id: "sit_bench", revision: "hash-a1" });
  assert.equal(slotLabel(state, "seat_copy1"), "seat_left (cópia)");
  assert.equal(state.draft.slots.findIndex((slot) => slot.slotId === "seat_copy1"), 1);
});

test("excluir slot referenciado por aplicação no Unity é bloqueado", () => {
  const state = newState();
  assert.throws(
    () => deleteSlot(state, "seat_left", { isSlotReferenced: (id) => id === "seat_left" }),
    (error) => error instanceof InteractionEditorError && error.code === "slot_referenced",
  );
  assert.equal(state.draft.slots.length, 2);
});

test("excluir slot não referenciado remove do rascunho, limpa seleção e desfaz", () => {
  let state = selectSlot(newState(), "seat_right");
  state = deleteSlot(state, "seat_right", { isSlotReferenced: () => false });
  assert.equal(state.draft.slots.length, 1);
  assert.equal(state.selectedSlotId, null);
  assert.deepEqual(dirtyFields(state), { seat_right: ["slot:removed"] });

  const restored = discardSlotDraft(state, "seat_right");
  assert.deepEqual(restored.draft.slots.map((slot) => slot.slotId), ["seat_left", "seat_right"]);
  assert.deepEqual(dirtyFields(restored), {});
});

test("validação: slotId duplicado é erro", () => {
  const state = newState();
  const draft = structuredClone(state.draft);
  draft.slots[1].slotId = "seat_left";
  const broken = { ...state, draft };
  const report = validateEditorState(broken);
  assert.equal(report.valid, false);
  assert.ok(report.errors.some((error) => error.code === "slot_duplicate" && error.path === "slots[1].slotId"));
});

test("validação: slot vazio ou sem approach/use é incompleto", () => {
  const state = createSlot(newState(), { idFactory: () => "slot_vazio1" });
  const report = validateEditorState(state);
  const paths = report.errors.map((error) => error.path);
  assert.ok(paths.includes("slots[2].approach.position"));
  assert.ok(paths.includes("slots[2].use.rotation"));
  assert.ok(paths.includes("slots[2].activityIds"));
  assert.ok(paths.includes("slots[2].action"));
  assert.ok(report.errors.every((error) => error.code === "slot_incomplete" || error.slotId === "slot_vazio1"));
});

test("validação: ação incompatível com as atividades do slot é erro claro", () => {
  const state = setSlotField(newState(), "seat_left", "activityIds", ["collect"]);
  const report = validateEditorState(state);
  const error = report.errors.find((item) => item.code === "capability_mismatch");
  assert.ok(error, "capability_mismatch esperado");
  assert.equal(error.slotId, "seat_left");
  assert.match(error.message, /drink/);
});

test("validação: ação não publicada e revisão defasada são referências", () => {
  const missing = setSlotField(newState(), "seat_left", "action", { id: "sit_xxx", revision: "hash-a1" });
  assert.ok(validateEditorState(missing).errors.some((error) => error.code === "reference_missing"));
  const stale = setSlotField(newState(), "seat_left", "action", { id: "sit_bench", revision: "hash-old" });
  assert.ok(validateEditorState(stale).errors.some((error) => error.code === "reference_stale"));
});

test("validação: sem catálogo só checa a forma; lista vazia de slots é erro", () => {
  const state = deleteSlot(newState(undefined, { catalog: null }), "seat_left", {});
  const report = validateEditorState(state);
  assert.equal(report.valid, true);
  const empty = deleteSlot(state, "seat_right", {});
  assert.ok(validateEditorState(empty).errors.some((error) => error.code === "slots_required"));
});

test("aviso (não erro) de sobreposição de poses abaixo de 0,3 m", () => {
  assert.equal(INTERACTION_EDITOR_OVERLAP_THRESHOLD_M, 0.3);
  const near = setSlotField(newState(), "seat_right", "use.position", [-0.2, 0.4, 0]);
  const report = validateEditorState(near);
  assert.equal(report.valid, true);
  assert.equal(report.errors.length, 0);
  assert.equal(report.warnings.length, 1);
  assert.equal(report.warnings[0].code, "use_overlap");
  assert.deepEqual(report.warnings[0].slotIds, ["seat_left", "seat_right"]);
  assert.ok(Math.abs(report.warnings[0].distanceM - 0.23) < 1e-9);
});

test("limiar de sobreposição é configurável e padrão é 0,3 m", () => {
  const near = setSlotField(newState(), "seat_right", "use.position", [-0.2, 0.4, 0]);
  const relaxed = { ...near, config: { ...near.config, overlapThresholdM: 0.1 } };
  assert.equal(validateEditorState(relaxed).warnings.length, 0);
  const far = setSlotField(newState(), "seat_right", "use.position", [0.43, 0.4, 0]);
  assert.equal(validateEditorState(far).warnings.length, 0, "0,86 m não é sobreposição");
});

test("ciclo de vida: salvar exige rascunho válido e vira salvo", () => {
  const invalid = createSlot(newState(), { idFactory: () => "slot_vazio1" });
  assert.throws(() => markSaved(invalid, { serverRevision: 4 }), (error) => error.code === "invalid_draft");

  const edited = setSlotField(newState(), "seat_left", "use.position", [-0.5, 0.4, 0]);
  assert.equal(getStatus(edited), "draft");
  const saved = markSaved(edited, { document: savedAs(edited, 4), serverRevision: 4 });
  assert.equal(getStatus(saved), "saved");
  assert.equal(saved.serverRevision, 4);
  assert.equal(saved.saved.revision, 4);
  assert.equal(isDirty(saved), false);
});

test("ciclo de vida: aplicar só de salvo sem pendências e com a revisão salva", () => {
  const edited = setSlotField(newState(), "seat_left", "use.position", [-0.5, 0.4, 0]);
  assert.throws(() => markApplied(edited, { revision: 3 }), (error) => error.code === "unsaved_changes");

  const saved = markSaved(edited, { document: savedAs(edited, 4), serverRevision: 4 });
  assert.throws(() => markApplied(saved, { revision: 3 }), (error) => error.code === "revision_mismatch");
  const applied = markApplied(saved, { revision: 4 });
  assert.equal(getStatus(applied), "applied");
});

test("ciclo de vida: comprovar só de aplicado; saved → proven é inválido", () => {
  const saved = markSaved(newState(), { document: savedAs(newState(), 4), serverRevision: 4 });
  assert.throws(() => markProven(saved, { revision: 4 }), (error) => error.code === "invalid_transition");
  const proven = markProven(markApplied(saved, { revision: 4 }), { revision: 4 });
  assert.equal(getStatus(proven), "proven");
});

test("ciclo de vida: editar um comprovado volta a rascunho; desfazer até o salvo mostra o estado anterior", () => {
  const proven = markProven(markApplied(markSaved(newState(), { document: savedAs(newState(), 4), serverRevision: 4 }), { revision: 4 }), { revision: 4 });
  const edited = setSlotField(proven, "seat_left", "use.position", [-0.5, 0.4, 0]);
  assert.equal(getStatus(edited), "draft");
  assert.equal(getStatus(undo(edited)), "proven");
});

test("ciclo de vida: salvar de novo após aplicado devolve a salvo (a cópia do Unity ficou antiga)", () => {
  const applied = markApplied(markSaved(newState(), { document: savedAs(newState(), 4), serverRevision: 4 }), { revision: 4 });
  const edited = setSlotField(applied, "seat_left", "use.position", [-0.5, 0.4, 0]);
  const resaved = markSaved(edited, { document: savedAs(edited, 5), serverRevision: 5 });
  assert.equal(getStatus(resaved), "saved");
});

test("conflito 412: guarda a revisão nova, mantém a edição local e marca só o que divergiu", () => {
  const base = newState();
  const local = setSlotField(base, "seat_left", "use.position", [-0.5, 0.4, 0]);

  // Outro autor mudou o assento esquerdo (outro uso) e a aproximação do direito.
  const server = savedAs(base, 5);
  server.slots[0].use.position = [-0.47, 0.42, 0];
  server.slots[1].approach.position = [0.7, 0, 0.1];

  const conflicted = markConflict(local, { serverRevision: 5, serverDocument: server });
  assert.equal(conflicted.serverRevision, 5);
  assert.equal(conflicted.saved.revision, 5);
  assert.deepEqual(conflicted.conflict.fields, { seat_left: ["use.position"] });
  assert.deepEqual(seatLeft(conflicted).use.position, [-0.5, 0.4, 0], "edição local preservada");
  assert.deepEqual(seatRight(conflicted).approach.position, [0.7, 0, 0.1], "campo não editado recebe o valor do servidor");
  assert.equal(isDirty(conflicted), true);
  assert.equal(canUndo(conflicted), false, "histórico descartado pela nova base");
  assert.equal(getStatus(conflicted), "draft");

  const resolved = markSaved(conflicted, { document: savedAs(conflicted, 6), serverRevision: 6 });
  assert.equal(resolved.conflict, null);
  assert.equal(getStatus(resolved), "saved");
});

test("conflito 412 exige o perfil do servidor e clearConflict limpa o aviso", () => {
  const state = newState();
  assert.throws(() => markConflict(state, { serverRevision: 5 }), (error) => error.code === "invalid_profile");
  const conflicted = markConflict(state, { serverRevision: 5, serverDocument: savedAs(state, 5) });
  assert.equal(clearConflict(conflicted).conflict, null);
});

test("estado é imutável: alterar o retorno lança erro e o anterior não muda", () => {
  const before = newState();
  const after = setSlotField(before, "seat_left", "use.position", [-0.5, 0.4, 0]);
  assert.deepEqual(seatLeft(before).use.position, [-0.43, 0.4, 0]);
  assert.throws(() => {
    after.draft.slots.push({ slotId: "x_slot" });
  }, TypeError);
});

test("módulo é browser-safe: sem imports node:*", () => {
  const source = readFileSync(fileURLToPath(new URL("./interaction-editor-state.js", import.meta.url)), "utf8");
  assert.equal(/from\s+["']node:/.test(source), false);
  assert.equal(/import\(["']node:/.test(source), false);
});

// Orientação: a frente do use é +Z local girado pelo quaternion (Unity, mão esquerda).

const close = (actual, expected, epsilon = 1e-9) => {
  actual.forEach((value, i) => assert.ok(Math.abs(value - expected[i]) < epsilon, `componente ${i}: ${value} != ${expected[i]}`));
};

test("useFacing: identidade aponta +Z; rotação de 180° em Y aponta -Z", () => {
  close(useFacing([0, 0, 0, 1]), [0, 0, 1]);
  close(useFacing([0, 1, 0, 0]), [0, 0, -1]);
});

test("useFacing: quaternion do banco (0,1,0,~0) normalizado aponta -Z", () => {
  // w ≈ 0 deixa o eixo levemente inclinado (≈ 2e-4); a tolerância cobre só isso.
  close(useFacing([0, 1, 0, 1e-4]), [0, 0, -1], 1e-3);
});

test("useFacing: rotação de 90° em Y leva +Z para +X", () => {
  const s = Math.SQRT1_2;
  close(useFacing([0, s, 0, s]), [1, 0, 0], 1e-6);
});

// Banco simulado: objeto com centro a 0,2 m de altura e 0,5 m à frente (+Z) do use do assento esquerdo.
const bankBounds = { center: [-0.43, 0.2, 0.5] };

test("useFacesInsideObject: frente +Z aponta para o centro do banco → alerta (true)", () => {
  const slot = { use: { position: [-0.43, 0.4, 0], rotation: [0, 0, 0, 1] } };
  assert.equal(useFacesInsideObject(slot, bankBounds), true);
});

test("useFacesInsideObject: quaternion (0,1,0,~0) do banco aponta para fora → sem alerta (false)", () => {
  const slot = { use: { position: [-0.43, 0.4, 0], rotation: [0, 1, 0, 1e-4] } };
  assert.equal(useFacesInsideObject(slot, bankBounds), false);
});

test("useFacesInsideObject: girar o use em 180° inverte o alerta", () => {
  const facingIn = { use: { position: [-0.43, 0.4, 0], rotation: [0, 0, 0, 1] } };
  const facingOut = { use: { position: [-0.43, 0.4, 0], rotation: [0, 1, 0, 0] } };
  assert.notEqual(useFacesInsideObject(facingIn, bankBounds), useFacesInsideObject(facingOut, bankBounds));
});

test("useFacesInsideObject: limites em min/max, ponto de uso ausente e centro coincidente", () => {
  const slot = { use: { position: [-0.43, 0.4, 0], rotation: [0, 0, 0, 1] } };
  const minMax = { min: [-0.93, 0, 0.3], max: [0.07, 0.4, 0.7] };
  assert.equal(useFacesInsideObject(slot, minMax), true);
  assert.equal(useFacesInsideObject({ use: null }, bankBounds), false);
  const atCenter = { use: { position: [0, 0, 0], rotation: [0, 0, 0, 1] } };
  assert.equal(useFacesInsideObject(atCenter, { center: [0, 0, 0] }), false);
});
