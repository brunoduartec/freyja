import { test } from "node:test";
import assert from "node:assert/strict";
import { catalogCompatibility } from "./action-catalog-compat.js";

const RIG = { guid: "a".repeat(32), localFileId: "100", signature: "1".repeat(64) };
const CLIP_A = { guid: "b".repeat(32), localFileId: "201" };
const CLIP_B = { guid: "c".repeat(32), localFileId: "202" };
const PROP_A = { guid: "d".repeat(32), localFileId: "301" };
const PROP_B = { guid: "e".repeat(32), localFileId: "302" };
const GOTO = { id: "99999999-9999-4999-8999-999999999999", kind: "goto", phase: "execute", previewSeconds: 2, destination: { kind: "point", id: "p" } };
const SEG = (id, clip, durationSeconds, extra = {}) => ({ id, clip, durationSeconds, playback: "once", speed: 1, ...extra });

const clipItem = (clip, durationSeconds, extra = {}) => ({
  id: clip.guid + ":" + clip.localFileId, type: "animation", status: "ready", sourceAsset: clip,
  character: { guid: RIG.guid, localFileId: RIG.localFileId }, rigSignature: RIG.signature, durationSeconds, ...extra,
});
const propItem = (asset, extra = {}) => ({ id: asset.guid + ":" + asset.localFileId, type: "prop", status: "ready", sourceAsset: asset, ...extra });
const rigItem = (extra = {}) => ({ id: RIG.guid + ":" + RIG.localFileId, type: "model", status: "ready", rigSignature: RIG.signature, ...extra });

// Catálogo base: rig + dois clipes (0.8 s e 1.2 s) + dois props. A geração é trocada para simular republicação.
const catalog = (generationId = "2".repeat(32), overrides = {}) => ({
  schemaVersion: 1, generationId,
  items: [rigItem(), clipItem(CLIP_A, 0.8), clipItem(CLIP_B, 1.2), propItem(PROP_A), propItem(PROP_B), ...(overrides.extra ?? [])],
  ...overrides.top,
});

// Ação v4 com um segmento de clipe e um prop; geração gravada "1..."
const actionV4 = (overrides = {}) => ({
  schemaVersion: 4, id: "f1111111-1111-4111-8111-111111111111", name: "Ação", catalogGenerationId: "1".repeat(32),
  rig: RIG, segments: [SEG("f2222222-2222-4222-8222-222222222222", CLIP_A, 0.8, { phase: "execute" })],
  prop: { id: "c4444444-4444-4444-8444-444444444444", asset: PROP_A, anchor: { semanticId: "RightHand", nodePath: "a/b" }, fit: {} },
  events: [], repeat: { mode: "once", count: null, stop: null }, ...overrides,
});

const actionV5 = (overrides = {}) => ({
  ...actionV4({ schemaVersion: 5 }),
  segments: [SEG("f2222222-2222-4222-8222-222222222222", CLIP_A, 0.8, { phase: "execute", clipIn: 0, clipOut: 0.8, transitionIn: { kind: "cut" } })],
  ...overrides,
});

const actionV7 = (overrides = {}) => {
  const { prop, ...rest } = actionV5({ schemaVersion: 7 });
  return {
    ...rest,
    props: [
      { id: "c4444444-4444-4444-8444-444444444444", asset: PROP_A, anchor: { semanticId: "RightHand", nodePath: "a/b" }, fit: {} },
      { id: "c5555555-5555-4555-8555-555555555555", asset: PROP_B, anchor: { semanticId: "RightHand", nodePath: "a/b" }, fit: {} },
    ],
    events: [],
    ...overrides,
  };
};

test("mesma geração é compatível mesmo sem ativos no catálogo", () => {
  const action = actionV4({ catalogGenerationId: "2".repeat(32) });
  assert.deepEqual(catalogCompatibility(action, { generationId: "2".repeat(32), items: [] }), { compatible: true, reason: null, field: null });
});

test("geração diferente com ativos iguais é compatível", () => {
  assert.equal(catalogCompatibility(actionV4(), catalog()).compatible, true);
  assert.equal(catalogCompatibility(actionV5(), catalog()).compatible, true);
  assert.equal(catalogCompatibility(actionV7(), catalog()).compatible, true);
});

test("catálogo ausente ou inválido não presume compatibilidade", () => {
  for (const missing of [null, undefined, {}]) {
    const result = catalogCompatibility(actionV4(), missing);
    assert.equal(result.compatible, false);
    assert.equal(result.field, "catalogGenerationId");
    assert.match(result.reason, /indisponível/);
  }
});

test("clipe ausente no catálogo atual vira motivo com o número do segmento", () => {
  const withoutClip = { generationId: "2".repeat(32), items: catalog().items.filter(item => item.id !== CLIP_A.guid + ":" + CLIP_A.localFileId) };
  const result = catalogCompatibility(actionV4(), withoutClip);
  assert.deepEqual(result, { compatible: false, field: "segments[0].clip", reason: "Clipe do segmento 1 não existe mais no catálogo atual." });
});

test("clipe não pronto é recusado", () => {
  const cat = catalog("2".repeat(32), { extra: [] });
  cat.items.find(item => item.type === "animation" && item.id === CLIP_A.guid + ":" + CLIP_A.localFileId).status = "failed";
  const result = catalogCompatibility(actionV4(), cat);
  assert.equal(result.compatible, false);
  assert.equal(result.field, "segments[0].clip");
  assert.match(result.reason, /não está pronto/);
});

test("duração diferente na v4 vira motivo com a duração antiga e a nova", () => {
  const cat = catalog();
  cat.items.find(item => item.id === CLIP_A.guid + ":" + CLIP_A.localFileId).durationSeconds = 0.9;
  const result = catalogCompatibility(actionV4(), cat);
  assert.equal(result.compatible, false);
  assert.equal(result.field, "segments[0].durationSeconds");
  assert.match(result.reason, /mudou de duração/);
  assert.match(result.reason, /0\.8 s/);
  assert.match(result.reason, /0\.9 s/);
});

test("duração dentro da tolerância de 1e-4 continua compatível", () => {
  const cat = catalog();
  cat.items.find(item => item.id === CLIP_A.guid + ":" + CLIP_A.localFileId).durationSeconds = 0.80005;
  assert.equal(catalogCompatibility(actionV4(), cat).compatible, true);
});

test("v5: trecho que passa da duração atual do clipe é recusado com o motivo", () => {
  const cat = catalog();
  cat.items.find(item => item.id === CLIP_A.guid + ":" + CLIP_A.localFileId).durationSeconds = 0.5;
  const result = catalogCompatibility(actionV5(), cat);
  assert.equal(result.compatible, false);
  assert.equal(result.field, "segments[0].clipOut");
  assert.match(result.reason, /Clipe do segmento 1 ficou menor/);
});

test("loop: aceito só na v5 na fase Execução; na v4 e nas fases Entrada/Saída é recusado", () => {
  const looping = () => {
    const cat = catalog();
    cat.items.find(item => item.id === CLIP_A.guid + ":" + CLIP_A.localFileId).loop = true;
    return cat;
  };
  assert.equal(catalogCompatibility(actionV5(), looping()).compatible, true, "v5 Execução em loop");
  const v4 = catalogCompatibility(actionV4(), looping());
  assert.equal(v4.compatible, false, "v4 não aceita loop");
  assert.equal(v4.field, "segments[0].clip");
  const enter = actionV5({ segments: [SEG("f2222222-2222-4222-8222-222222222222", CLIP_A, 0.8, { phase: "enter", clipIn: 0, clipOut: 0.8, transitionIn: { kind: "cut" } })] });
  const entering = catalogCompatibility(enter, looping());
  assert.equal(entering.compatible, false, "fase Entrada não aceita loop");
  assert.match(entering.reason, /loop/);
});

test("rig diferente ou sem o modelo de referência vira motivo de rig", () => {
  const changed = catalog();
  changed.items.find(item => item.type === "model").rigSignature = "9".repeat(64);
  const result = catalogCompatibility(actionV4(), changed);
  assert.deepEqual(result, { compatible: false, field: "rig", reason: "O rig mudou desde a gravação da ação (assinatura diferente)." });
  const missing = { generationId: "2".repeat(32), items: catalog().items.filter(item => item.type !== "model") };
  assert.equal(catalogCompatibility(actionV4(), missing).field, "rig");
});

test("clipe de outro rig é recusado mesmo com o modelo igual", () => {
  const cat = catalog();
  cat.items.find(item => item.id === CLIP_A.guid + ":" + CLIP_A.localFileId).rigSignature = "9".repeat(64);
  const result = catalogCompatibility(actionV4(), cat);
  assert.equal(result.compatible, false);
  assert.match(result.reason, /outro rig/);
});

test("prop ausente ou não pronto vira motivo de prop", () => {
  const missing = { generationId: "2".repeat(32), items: catalog().items.filter(item => item.type !== "prop") };
  const result = catalogCompatibility(actionV4(), missing);
  assert.deepEqual(result, { compatible: false, field: "prop.asset", reason: "O prop da ação não existe mais ou não está pronto no catálogo atual." });
  const cat = catalog();
  cat.items.find(item => item.type === "prop").status = "failed";
  assert.equal(catalogCompatibility(actionV4(), cat).field, "prop.asset");
});

test("v7 confere cada instância de prop", () => {
  const withoutSecond = { generationId: "2".repeat(32), items: catalog().items.filter(item => item.id !== PROP_B.guid + ":" + PROP_B.localFileId) };
  const result = catalogCompatibility(actionV7(), withoutSecond);
  assert.equal(result.compatible, false);
  assert.equal(result.field, "props[1].asset");
  assert.match(result.reason, /instância 2/);
  assert.equal(catalogCompatibility(actionV7(), catalog()).compatible, true);
});

test("segmentos de deslocamento não afetam a compatibilidade", () => {
  const action = actionV5({ schemaVersion: 6, segments: [SEG("f2222222-2222-4222-8222-222222222222", CLIP_A, 0.8, { phase: "execute", clipIn: 0, clipOut: 0.8, transitionIn: { kind: "cut" } }), GOTO] });
  const onlyGoto = { generationId: "2".repeat(32), items: catalog().items.filter(item => item.type !== "animation") };
  assert.equal(catalogCompatibility(action, onlyGoto).field, "segments[0].clip", "o clipe ainda conta");
  const goOnly = actionV5({ schemaVersion: 6, segments: [GOTO] });
  assert.equal(catalogCompatibility(goOnly, onlyGoto).compatible, true);
});

test("troca de clipe removido em um segmento ainda aponta o segmento certo", () => {
  const action = actionV5({ segments: [
    SEG("f2222222-2222-4222-8222-222222222222", CLIP_A, 0.8, { phase: "enter", clipIn: 0, clipOut: 0.8, transitionIn: { kind: "cut" } }),
    SEG("f3333333-3333-4333-8333-333333333333", CLIP_B, 1.2, { phase: "execute", clipIn: 0, clipOut: 1.2, transitionIn: { kind: "cut" } }),
  ] });
  const cat = { generationId: "2".repeat(32), items: catalog().items.filter(item => item.id !== CLIP_B.guid + ":" + CLIP_B.localFileId) };
  const result = catalogCompatibility(action, cat);
  assert.equal(result.field, "segments[1].clip");
  assert.match(result.reason, /segmento 2/);
});
