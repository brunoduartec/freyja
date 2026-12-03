// Reprodução da ação no ponto de uso (spec 133, T005): alinhamento, plano do preview (mesma preparação do Composer),
// props sem duplicar, erros claros e aviso de personagem de referência. Testes sem DOM nem Three.js.
import { test } from "node:test";
import assert from "node:assert/strict";
import {
  actionRigOf, alignmentOf, identityKey, InteractionPlaybackError, playbackPlanOf, referenceCharacterNotice, scrubLabel,
} from "./interaction-playback.js";
import { editorStateFromProfile } from "./interaction-editor-view.js";
import { sequenceTimingsOf } from "./action-scene-prep.js";

const RIG = { guid: "1c7454b1464f64940a8585f7c956067e", localFileId: "2265145618601765656", signature: "b".repeat(64) };
const OTHER_RIG = { guid: "9".repeat(32), localFileId: "77" };
const CLIP_A = { guid: "5e220a3c389264677988ae10c5482184", localFileId: "4996995007976980875" };
const CLIP_B = { guid: "5e220a3c389264677988ae10c5482184", localFileId: "1111" };
const PROP = { guid: "a9f6c24c6df9c4116935f548b73be357", localFileId: "2304344848807131956" };
const ANCHOR = { semanticId: "RightHand", nodePath: "Root/Hand" };
const FIT = { localPosition: [0, 0, 0], localRotation: [0, 0, 0, 1], localScale: [1, 1, 1], localPivot: [0, 0, 0] };
const deepCopy = (value) => structuredClone(value);

// Catálogo de itens (source catalog): clipes do rig de referência, um clip de outro rig e um prop com prévia.
const clipItem = (ref, name, extra = {}) => ({
  id: identityKey(ref), type: "animation", status: "ready", name, exportedName: name, previewPath: `clips/${name}.glb`,
  durationSeconds: 4, character: { guid: RIG.guid, localFileId: RIG.localFileId }, rigSignature: RIG.signature, ...extra,
});
const CATALOG = [
  clipItem(CLIP_A, "Sit"),
  clipItem(CLIP_B, "Idle"),
  { id: identityKey(PROP), type: "prop", status: "ready", name: "Cup", previewPath: "props/cup.glb" },
];

const segment = (id, clip, extra = {}) => ({
  id, clip, durationSeconds: 4, phase: "execute", speed: 1, clipIn: 0, clipOut: 4, transitionIn: { kind: "cut" }, ...extra,
});

// Ação v7 com dois segmentos, um prop e um evento de encaixe.
const doc = (overrides = {}) => ({
  schemaVersion: 7, id: "a7", name: "Sentar", revision: "r7", catalogGenerationId: "0".repeat(32), rig: { ...RIG },
  repeat: { mode: "once", count: null, stop: null },
  segments: [segment("s1", CLIP_A, { phase: "enter" }), segment("s2", CLIP_B, { clipOut: 3 })],
  events: [{ id: "e1", propInstanceId: "p1", type: "attach", segmentId: "s1", clipTimeSeconds: 1 }],
  props: [{ id: "p1", asset: { ...PROP }, anchor: ANCHOR, fit: FIT }],
  ...overrides,
});

const slot = (overrides = {}) => ({
  slotId: "slot_a1", activityIds: ["sentar"], action: { id: "a7", revision: "r7" },
  approach: { position: [0, 0, 1], rotation: [0, 0, 0, 1] },
  use: { position: [-0.43, 0.4, 0], rotation: [0, 0.7071068, 0, 0.7071068] },
  ...overrides,
});

test("alinhamento do personagem: raiz no ponto de uso, em Three.js (espelho X); pose incompleta → null", () => {
  const align = alignmentOf(slot());
  assert.deepEqual(align.position, [0.43, 0.4, 0]);
  assert.deepEqual(align.quaternion, [0, -0.7071068, 0, 0.7071068]);
  assert.equal(alignmentOf(slot({ use: { position: [0, 0, 0], rotation: null } })), null);
  assert.equal(alignmentOf(null), null);
});

test("seek e play não movem âncoras: o alinhamento e o perfil ficam iguais depois de montar o plano", () => {
  const current = slot();
  const before = deepCopy(current);
  const first = alignmentOf(current);
  const plan = playbackPlanOf(doc(), CATALOG);
  assert.ok(plan.prep);
  const second = alignmentOf(current);
  assert.deepEqual(current, before, "o slot não muda");
  assert.deepEqual(second, first, "o alinhamento não muda com a reprodução");
});

test("plano do preview: um item por segmento e a mesma preparação de trecho/velocidade do Composer (v5+)", () => {
  const v5 = doc({
    schemaVersion: 5, props: undefined, prop: null,
    segments: [segment("s1", CLIP_A, { speed: 2, clipIn: 0.5, clipOut: 3.5 }), segment("s2", CLIP_B)],
    events: [],
  });
  const plan = playbackPlanOf(v5, CATALOG);
  assert.equal(plan.items.length, 2);
  assert.equal(plan.items[0].previewPath, "clips/Sit.glb");
  assert.deepEqual(plan.prep.timings, sequenceTimingsOf(v5));
  assert.deepEqual(plan.prep.timings[0], { speed: 2, clipIn: 0.5, clipOut: 3.5 });
});

test("props não duplicam: um plano por instância, idempotente entre montagens", () => {
  const first = playbackPlanOf(doc(), CATALOG);
  const second = playbackPlanOf(doc(), CATALOG);
  assert.equal(first.prep.propPlans.length, 1);
  assert.deepEqual(second.prep.propPlans, first.prep.propPlans);
  assert.equal(first.propCount, 1);
});

test("v7 com dois props: dois planos, cada um com os próprios eventos (sem mistura)", () => {
  const PROP_B = { guid: "b".repeat(32), localFileId: "5" };
  const catalog = [...CATALOG, { id: identityKey(PROP_B), type: "prop", status: "ready", previewPath: "props/bowl.glb" }];
  const two = doc({
    props: [{ id: "p1", asset: { ...PROP }, anchor: ANCHOR, fit: FIT }, { id: "p2", asset: { ...PROP_B }, anchor: ANCHOR, fit: FIT }],
    events: [
      { id: "e1", propInstanceId: "p1", type: "attach", segmentId: "s1", clipTimeSeconds: 1 },
      { id: "e2", propInstanceId: "p2", type: "attach", segmentId: "s2", clipTimeSeconds: 1 },
    ],
  });
  const plan = playbackPlanOf(two, catalog);
  assert.deepEqual(plan.prep.propPlans.map((entry) => entry.instanceId), ["p1", "p2"]);
  assert.deepEqual(plan.prep.propPlans[0].events.map((event) => event.id), ["e1"]);
  assert.deepEqual(plan.prep.propPlans[1].events.map((event) => event.id), ["e2"]);
  assert.equal(plan.propCount, 2);
});

test("o plano não altera o documento nem o catálogo", () => {
  const document = doc();
  const catalog = deepCopy(CATALOG);
  playbackPlanOf(document, catalog);
  assert.deepEqual(document, doc());
  assert.deepEqual(catalog, CATALOG);
});

test("erros claros: clip ausente, clip não pronto, clip de outro rig, prop sem prévia e ação vazia", () => {
  const code = (action, catalog = CATALOG) => {
    try { playbackPlanOf(action, catalog); } catch (error) { assert.ok(error instanceof InteractionPlaybackError, error.message); return error.code; }
    return "ok";
  };
  assert.equal(code(doc(), CATALOG.filter((item) => item.id !== identityKey(CLIP_B))), "clip_missing");
  assert.equal(code(doc(), CATALOG.map((item) => (item.id === identityKey(CLIP_B) ? { ...item, status: "failed" } : item))), "clip_not_ready");
  assert.equal(code(doc(), CATALOG.map((item) => (item.id === identityKey(CLIP_B) ? { ...item, character: OTHER_RIG } : item))), "clip_other_rig");
  assert.equal(code(doc(), CATALOG.filter((item) => item.type !== "prop")), "prop_missing");
  assert.equal(code(doc({ segments: [] })), "action_empty");
  assert.equal(code(doc({ rig: undefined })), "action_rig_missing");
  assert.equal(code(doc()), "ok");
});

test("identidade do rig da ação", () => {
  assert.deepEqual(actionRigOf(doc()), { guid: RIG.guid, localFileId: RIG.localFileId });
  assert.equal(actionRigOf({}), null);
});

test("personagem de referência: sem escolha não há aviso; igual ao rig não alerta; diferente alerta sem mudar o perfil", () => {
  const rig = { guid: RIG.guid, localFileId: RIG.localFileId };
  assert.equal(referenceCharacterNotice({ selectedModel: null, actionRig: rig }), null);
  assert.equal(referenceCharacterNotice({ selectedModel: { guid: RIG.guid, localFileId: RIG.localFileId }, actionRig: rig }), null);
  const other = referenceCharacterNotice({ selectedModel: { guid: OTHER_RIG.guid, localFileId: OTHER_RIG.localFileId }, actionRig: rig });
  assert.match(other, /proporção e aproximação/);
  assert.match(other, /perfil não mudou/);
  assert.match(referenceCharacterNotice({ selectedModel: { guid: RIG.guid, localFileId: RIG.localFileId }, actionRig: null }), /Sem ação/);
});

test("trocar o personagem de referência não altera o perfil (estado do editor igual antes e depois)", () => {
  const profile = { schemaVersion: 1, id: "banco-leste", name: "Banco", revision: 3, object: { prefabGuid: "a".repeat(32), fileId: "1", displayPath: "Banco" }, slots: [slot({ slotId: "slot_a1", label: "Leste", activityIds: ["sentar"] })] };
  const state = editorStateFromProfile(profile);
  const before = JSON.stringify(state.draft);
  referenceCharacterNotice({ selectedModel: { guid: OTHER_RIG.guid, localFileId: OTHER_RIG.localFileId }, actionRig: { guid: RIG.guid, localFileId: RIG.localFileId } });
  referenceCharacterNotice({ selectedModel: null, actionRig: null });
  assert.equal(JSON.stringify(state.draft), before);
});

test("rótulo do tempo: vírgula decimal e segundos com duas casas", () => {
  assert.equal(scrubLabel(1.5, 4), "1,50 / 4,00 s");
  assert.equal(scrubLabel(NaN, 0), "0,00 / 0,00 s");
});
