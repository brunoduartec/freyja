// Lógica de apresentação do editor de pontos de interação (spec 133, T004). Testes sem DOM nem Three.js.
import { test } from "node:test";
import assert from "node:assert/strict";
import {
  appliedRevisionOf, boundsInThree, completePose, conflictSummary, creatableObjects, deletionBlockReason, editorStateFromProfile,
  hasFullPose, keyboardCommand, markerTransform, newProfileState, parseFieldNumber, poseAfterCommand, poseFromMarker, profileBody,
  saveFailureMessage, slotRows, slotsInApplication, statusText, connectionText,
} from "./interaction-editor-view.js";
import { createInteractionEditorState, markConflict, markSaved, selectSlot, setSlotField } from "./interaction-editor-state.js";
import { capacityOf, capacityText, defaultSlotPoses } from "./interaction-editor-view.js";
import { actionOptionLabel, actionOptions, unpublishedHelp } from "./interaction-editor-view.js";
import { editTargetOf, nextStepHint, suggestProfileIdentity } from "./interaction-editor-view.js";
import { quaternionAngleDegrees } from "./interaction-frame.js";

const object = { prefabGuid: "a".repeat(32), fileId: "100100000", displayPath: "Assets/_Project/Props/Banco.prefab" };
const catalog = {
  prefabGuids: ["a".repeat(32)],
  actions: { "act-1": { revision: "r1", capability: "sit" } },
  activityCapabilities: { sentar: "sit" },
};
const slot = (slotId, label, approachZ = 1, useX = 0) => ({
  slotId,
  label,
  activityIds: ["sentar"],
  action: { id: "act-1", revision: "r1" },
  approach: { position: [0, 0, approachZ], rotation: [0, 0, 0, 1] },
  use: { position: [useX, 0, 0.5], rotation: [0, 0, 0, 1] },
});
const profile = (revision = 3) => ({
  schemaVersion: 1,
  id: "banco-leste",
  name: "Banco leste",
  revision,
  object,
  slots: [slot("slot_a1", "Assento leste"), slot("slot_b2", "Assento oeste", 1, 1.2)],
});
const STATUS_TEXT_DRAFT = "Rascunho (alterações não salvas)";
const close = (actual, expected, digits = 9) => assert.ok(Math.abs(actual - expected) < 10 ** -digits, `${actual} != ${expected}`);

test("teclado: setas no plano, PageUp/PageDown na vertical, R gira 15° e Shift inverte", () => {
  assert.deepEqual(keyboardCommand("ArrowUp"), { kind: "move", delta: [0, 0, 0.01] });
  assert.deepEqual(keyboardCommand("ArrowLeft", { shift: true }), { kind: "move", delta: [-0.1, 0, 0] });
  assert.deepEqual(keyboardCommand("PageDown"), { kind: "move", delta: [0, -0.01, 0] });
  assert.deepEqual(keyboardCommand("r"), { kind: "rotate", degrees: 15 });
  assert.deepEqual(keyboardCommand("R", { shift: true }), { kind: "rotate", degrees: -15 });
  assert.equal(keyboardCommand("Enter"), null);
});

test("poseAfterCommand move a posição sem alterar a entrada", () => {
  const pose = { position: [0.5, 0, 1], rotation: [0, 0, 0, 1] };
  const moved = poseAfterCommand(pose, { kind: "move", delta: [0, 0, 0.01] });
  assert.deepEqual(moved.position, [0.5, 0, 1.01]);
  assert.deepEqual(pose.position, [0.5, 0, 1], "entrada intacta");
});

test("poseAfterCommand gira 15° em torno de Y e mantém quaternion unitário", () => {
  const pose = { position: [0, 0, 0], rotation: [0, 0, 0, 1] };
  const once = poseAfterCommand(pose, { kind: "rotate", degrees: 15 });
  const twice = poseAfterCommand(once, { kind: "rotate", degrees: 15 });
  close(quaternionAngleDegrees(once.rotation, [0, 0, 0, 1]), 15, 6);
  close(quaternionAngleDegrees(twice.rotation, [0, 0, 0, 1]), 30, 6);
  close(Math.hypot(...twice.rotation), 1);
});

test("pose parcial: completePose preenche a parte ausente; hasFullPose exige as duas", () => {
  assert.equal(hasFullPose({ position: [0, 0, 0], rotation: null }), false);
  assert.equal(hasFullPose(null), false);
  assert.equal(hasFullPose({ position: [1, 0, 0], rotation: [0, 0, 0, 1] }), true);
  const filled = completePose({ position: [0.5, 0, 0], rotation: null });
  assert.deepEqual(filled, { position: [0.5, 0, 0], rotation: [0, 0, 0, 1] });
  assert.deepEqual(completePose(undefined), { position: [0, 0, 0], rotation: [0, 0, 0, 1] });
});

test("marcador Three.js e pose Unity são inversos (mesma conversão nos dois sentidos)", () => {
  const pose = { position: [0.3, 0.45, -1.2], rotation: [0.1, 0.2, 0.3, 0.927] };
  const marker = markerTransform(pose);
  assert.deepEqual(marker.position, [-0.3, 0.45, -1.2]);
  const back = poseFromMarker(marker.position, marker.quaternion);
  assert.deepEqual(back.position, pose.position);
  assert.deepEqual(back.rotation, pose.rotation);
});

test("campos numéricos aceitam vírgula e recusam vazio ou texto", () => {
  assert.equal(parseFieldNumber("0,25"), 0.25);
  assert.equal(parseFieldNumber(" -1.5 "), -1.5);
  assert.equal(parseFieldNumber(""), null);
  assert.equal(parseFieldNumber("abc"), null);
  assert.equal(parseFieldNumber("Infinity"), null);
});

test("limites do objeto vão para o referencial Three.js (espelho em X)", () => {
  const bounds = boundsInThree({ min: [-0.5, 0, -0.2], max: [0.3, 0.9, 0.2] });
  assert.deepEqual(bounds.min, [-0.3, 0, -0.2]);
  assert.deepEqual(bounds.max, [0.5, 0.9, 0.2]);
  const fromCenter = boundsInThree({ center: [0, 0.5, 0], size: [1, 1, 1] });
  assert.deepEqual(fromCenter.min, [-0.5, 0, -0.5]);
  assert.equal(boundsInThree(undefined), null);
});

test("perfil salvo: labels saem do slot e voltam no corpo; corpo não leva revision", () => {
  const state = editorStateFromProfile(profile(), { catalog });
  assert.equal(state.labels.slot_a1, "Assento leste");
  assert.equal("label" in state.draft.slots[0], false, "rascunho não guarda label no slot");
  const body = profileBody(state);
  assert.equal(body.slots[0].label, "Assento leste");
  assert.equal("revision" in body, false);
  assert.deepEqual(body.slots.map((s) => s.slotId), ["slot_a1", "slot_b2"]);
});

test("perfil novo: um slot inicial, rascunho sem revisão e POST previsto", () => {
  const state = newProfileState({ id: "banco-novo", name: "Banco novo", object }, { catalog });
  assert.equal(state.serverRevision, null);
  assert.equal(state.draft.slots.length, 1);
  assert.equal(statusText(state), STATUS_TEXT_DRAFT);
  const rows = slotRows(state);
  assert.equal(rows[0].incomplete, true, "slot inicial sem ação e pose é incompleto");
  assert.equal(rows[0].selected, true, "novo slot fica selecionado");
});

test("linhas da lista marcam sujo e incompleto por slot", () => {
  let state = editorStateFromProfile(profile(), { catalog });
  state = selectSlot(state, "slot_b2");
  state = setSlotField(state, "slot_b2", "use.position", [0.1, 0, 0.5]);
  const rows = slotRows(state);
  assert.deepEqual(rows.map((row) => [row.slotId, row.dirty, row.incomplete, row.selected]), [
    ["slot_a1", false, false, false],
    ["slot_b2", true, false, true],
  ]);
});

test("salvo reflete no status; edição volta a rascunho", () => {
  let state = editorStateFromProfile(profile(), { catalog });
  assert.equal(statusText(state), "Salvo");
  state = setSlotField(state, "slot_a1", "use.position", [0.2, 0, 0.5]);
  assert.equal(statusText(state), STATUS_TEXT_DRAFT);
  state = markSaved(state, { document: { ...profile(4), slots: profileBody(state).slots }, serverRevision: 4 });
  assert.equal(statusText(state), "Salvo");
});

test("exclusão bloqueada para slot da última aplicação no Unity", () => {
  const applied = { status: "applied", dryRun: false, profileId: "banco-leste", revision: 3, slots: [{ slotId: "slot_a1", status: "applied" }] };
  const state = editorStateFromProfile(profile(), { catalog });
  assert.deepEqual(slotsInApplication(applied), ["slot_a1"]);
  assert.match(deletionBlockReason(state, "slot_a1", applied), /não pode ser excluído/);
  assert.equal(deletionBlockReason(state, "slot_b2", applied), null);
  assert.equal(deletionBlockReason(state, "slot_a1", { status: "applied", dryRun: true, slots: [{ slotId: "slot_a1" }] }), null, "dry-run não aplica");
});

test("aplicação real só conta com status applied, dryRun falso e revisão inteira", () => {
  assert.equal(appliedRevisionOf({ status: "applied", dryRun: false, revision: 3 }), 3);
  assert.equal(appliedRevisionOf({ status: "applied", dryRun: true, revision: 3 }), null);
  assert.equal(appliedRevisionOf({ status: "pending", dryRun: false, revision: 3 }), null);
  assert.equal(appliedRevisionOf(null), null);
});

test("objetos criáveis: só status ok com GUID de prefab válido", () => {
  const list = creatableObjects({
    interactionObjects: [
      { ...object, status: "ok", slots: [] },
      { ...object, prefabGuid: "b".repeat(32), status: "unsupported", slots: [] },
      { ...object, prefabGuid: "nao-guid", status: "ok", slots: [] },
    ],
  });
  assert.equal(list.length, 1);
  assert.deepEqual(creatableObjects(null), []);
});

test("412: rascunho preservado e mensagem com a revisão e o documento devolvidos", () => {
  let state = editorStateFromProfile(profile(), { catalog });
  state = setSlotField(state, "slot_a1", "use.position", [0.2, 0, 0.5]);
  const serverDocument = profile(5);
  state = markConflict(state, { serverRevision: 5, serverDocument });
  assert.equal(state.draft.slots[0].use.position[0], 0.2, "edição local mantida");
  assert.equal(state.serverRevision, 5);
  assert.match(saveFailureMessage(412, { currentRevision: 5, document: serverDocument }), /revisão atual 5.*Seu rascunho foi mantido/);
  assert.deepEqual(conflictSummary({ fields: { slot_a1: ["use.position"] } }), ["slot_a1: use.position"]);
  assert.deepEqual(conflictSummary(null), []);
});

test("mensagens de falha: 428, 409 e 422 com o primeiro erro de campo", () => {
  assert.match(saveFailureMessage(428), /If-Match/);
  assert.equal(saveFailureMessage(409, { error: "Já existe um perfil \"x\"." }), "Já existe um perfil \"x\".");
  assert.equal(
    saveFailureMessage(422, { error: "Perfil inválido: corrija os campos indicados.", errors: [{ path: "slots[0].action", message: "Escolha uma ação." }] }),
    "Perfil inválido: corrija os campos indicados. slots[0].action: Escolha uma ação.",
  );
  assert.equal(saveFailureMessage(500, {}), "Falha ao salvar (HTTP 500).");
});

test("capacidade derivada dos slots reserváveis (T006): slot completo conta, slot incompleto não; sem contagem separada", () => {
  const complete = createInteractionEditorState(profile(), { catalog });
  assert.deepEqual(capacityOf(complete), { reservable: 2, total: 2 });
  assert.match(capacityText(complete), /2 slots reserváveis de 2/);
  const withIncomplete = setSlotField(complete, "slot_b2", "action", null);
  assert.deepEqual(capacityOf(withIncomplete), { reservable: 1, total: 2 });
  assert.match(capacityText(withIncomplete), /1 slot reservável de 2/);
  const empty = createInteractionEditorState({ schemaVersion: 1, id: "x", name: "x", object, slots: [] }, { catalog });
  assert.equal(capacityText(empty), "Capacidade: nenhum slot.");
});

test("perfil novo parte dos slots do objeto no Unity (aproximação e pose reais), com o primeiro selecionado", () => {
  const seed = [
    { slotId: "sit_left", activityIds: ["sit"], approach: { position: [-0.43, 1.15, 1.18], rotation: [0, 1, 0, 0] }, pose: { position: [-0.43, 1.15, 0], rotation: [0, 1, 0, 0] } },
    { slotId: "sit_right", activityIds: ["sit"], approach: null, pose: null },
  ];
  const state = newProfileState({ id: "banco-x", name: "Banco", object: { prefabGuid: "a".repeat(32), fileId: "100100000", displayPath: "Assets/x.prefab" } }, { seedSlots: seed });
  assert.deepEqual(state.draft.slots.map((slot) => slot.slotId), ["sit_left", "sit_right"]);
  assert.equal(state.selectedSlotId, "sit_left");
  assert.deepEqual(state.draft.slots[0].use.position, [-0.43, 1.15, 0]);
  assert.deepEqual(state.draft.slots[0].approach.position, [-0.43, 1.15, 1.18]);
  assert.equal(state.draft.slots[1].use, null);
});

test("slot novo recebe poses iniciais completas para o gizmo ter o que mover", () => {
  const poses = defaultSlotPoses();
  assert.equal(hasFullPose(poses.approach), true);
  assert.equal(hasFullPose(poses.use), true);
});

test("sugere Id e nome válidos a partir do objeto, com acentos, camelCase e colisão", () => {
  assert.deepEqual(suggestProfileIdentity({ name: "BenchProvisional" }, []), { id: "bench-provisional", name: "Bench provisional" });
  assert.equal(suggestProfileIdentity({ name: "Poço Água_01" }, []).id, "poco-agua-01");
  assert.equal(suggestProfileIdentity({ displayPath: "Assets/X/StoneWell.prefab" }, []).id, "stone-well");
  assert.equal(suggestProfileIdentity({ name: "Banco" }, [{ id: "banco" }, { id: "banco-2" }]).id, "banco-3");
  assert.equal(suggestProfileIdentity({ name: "!!" }, []).id, "objeto");
  const long = suggestProfileIdentity({ name: "a".repeat(200) }, [{ id: "a".repeat(60) }]).id;
  assert.match(long, /^[a-z0-9][a-z0-9_-]{1,63}$/);
  assert.match(suggestProfileIdentity(undefined, []).id, /^[a-z0-9][a-z0-9_-]{1,63}$/);
});

test("Editar este objeto cria, abre ou pede escolha conforme os perfis do objeto", () => {
  const obj = { displayPath: "A.prefab" };
  const profile = (id, path) => ({ id, objectDisplayPath: path });
  assert.deepEqual(editTargetOf(obj, [profile("x", "B.prefab")]), { action: "create" });
  assert.deepEqual(editTargetOf(obj, [profile("x", "A.prefab"), profile("y", "B.prefab")]), { action: "open", id: "x" });
  assert.deepEqual(editTargetOf(obj, [profile("x", "A.prefab"), profile("z", "A.prefab")]), { action: "choose", ids: ["x", "z"] });
  assert.deepEqual(editTargetOf(undefined, []), { action: "create" });
});

test("a dica de próximo passo segue o estado do editor", () => {
  assert.match(nextStepHint({ hasObjects: false }), /Exporte/);
  assert.match(nextStepHint({}), /Editar este objeto/);
  const draft = newProfileState({ id: "banco", name: "Banco", object }, { catalog });
  assert.match(nextStepHint({ editor: draft }), /ação/);
  const withAction = setSlotField(draft, draft.selectedSlotId, "action", { id: "act-1", revision: "r1" });
  const posed = { ...withAction, draft: { ...withAction.draft, slots: withAction.draft.slots.map((s) => ({ ...s, use: { position: [0, 0, 0], rotation: [0, 0, 0, 1] } })) } };
  assert.match(nextStepHint({ editor: posed }), /reprodução/);
  assert.match(nextStepHint({ editor: posed, playbackLoaded: true }), /Salve/);
  const saved = selectSlot(editorStateFromProfile({ schemaVersion: 1, id: "banco", name: "Banco", object, revision: 1, slots: [slot("s1", "A")] }, { catalog }), "s1");
  assert.equal(nextStepHint({ editor: saved, playbackLoaded: true }), "");
  assert.match(nextStepHint({ editor: saved, playbackLoaded: false }), /reprodução/);
});

// Spec 152 (T002): seletor de ação com nome, id curto, sem capability, ordenação, catálogo ausente e não publicadas.

test("rótulo da ação usa o nome e cai para o id curto quando não há nome", () => {
  assert.equal(actionOptionLabel("864d3158-dbeb-43dd-8312-b23ccce8e85e", { revision: "r", capability: "sit", name: "Sentar no banco" }), "Sentar no banco · sit");
  assert.equal(actionOptionLabel("864d3158-dbeb-43dd-8312-b23ccce8e85e", { revision: "r", capability: "sit" }), "864d3158… · sit");
  assert.equal(actionOptionLabel("864d3158-dbeb-43dd-8312-b23ccce8e85e", { revision: "r", capability: "sit", name: "   " }), "864d3158… · sit");
});

test("ação sem capability (ex.: Pescar) aparece como sem alvo", () => {
  assert.equal(actionOptionLabel("a1b2c3d4-0000-4000-8000-000000000000", { revision: "r", capability: null, name: "Pescar" }),
    "Pescar · sem alvo — não serve para slot");
});

test("opções: valor é o id, title é o id, ordenadas por nome sem acento", () => {
  const options = actionOptions({
    actions: {
      "id-b": { revision: "r", capability: "sit", name: "Varrer cais" },
      "id-c": { revision: "r", capability: "sit", name: "Árvore" },
      "id-a": { revision: "r", capability: null, name: "Ascender" },
      "id-d": { revision: "r", capability: "sit" },
    },
  });
  assert.deepEqual(options.map((o) => o.value), ["id-c", "id-a", "id-d", "id-b"]);
  assert.deepEqual(options[1], { value: "id-a", label: "Ascender · sem alvo — não serve para slot", title: "id-a" });
  assert.equal(options[2].label, "id-d… · sit");
});

test("catálogo ausente ou vazio gera lista vazia", () => {
  assert.deepEqual(actionOptions(null), []);
  assert.deepEqual(actionOptions(undefined), []);
  assert.deepEqual(actionOptions({ actions: {} }), []);
});

test("ajuda sem ações não publicadas diz só a origem da lista", () => {
  assert.equal(unpublishedHelp({ actions: {} }), "A lista traz só ações publicadas como atividade no Unity.");
  assert.equal(unpublishedHelp(null), "A lista traz só ações publicadas como atividade no Unity.");
  assert.equal(unpublishedHelp({ unpublished: [] }), "A lista traz só ações publicadas como atividade no Unity.");
});

test("ajuda lista as ações salvas e não publicadas com nome", () => {
  const text = unpublishedHelp({ actions: {}, unpublished: [{ id: "x", name: "Buscar Água" }, { id: "y", name: "Regar" }] });
  assert.equal(text, "A lista traz só ações publicadas como atividade no Unity. Salvas no Studio e ainda não publicadas: Buscar Água, Regar " +
    "(aplicar no Unity e publicar como atividade: Freyja → Studio Proof → Publicar ação como atividade).");
});

test("spec 153: a conexão avisa quando os perfis não são persistidos e fica neutra nos demais casos", () => {
  assert.equal(connectionText({ persistent: true }), "Autoria conectada.");
  assert.equal(connectionText({ persistent: null }), "Autoria conectada.");
  assert.equal(connectionText(undefined), "Autoria conectada.");
  assert.match(connectionText({ persistent: false }), /NÃO estão sendo persistidos/);
});
