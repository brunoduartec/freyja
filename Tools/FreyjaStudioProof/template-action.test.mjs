import assert from "node:assert/strict";
import test from "node:test";
import { applyTemplateAddition, insertIndexForPhase, normalizeActionEvents } from "./template-action.js";

const seg = (id, phase, duration = 1) => ({ id, clip: { guid: "a".repeat(32), localFileId: "1" }, durationSeconds: duration,
  playback: "once", speed: 1, clipIn: 0, clipOut: duration, transitionIn: { kind: "cut" }, phase });
const draft = (segments, extra = {}) => ({ schemaVersion: 5, id: "11111111-2222-4333-8444-555555555555", name: "x",
  catalogGenerationId: "b".repeat(32), rig: { guid: "c".repeat(32), localFileId: "1", signature: "d".repeat(64) },
  segments, prop: null, events: [], repeat: { mode: "once", count: null, stop: null }, ...extra });
const TEMPLATE = { id: "aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee", revision: "ffffffff-0000-4111-8222-333333333333",
  prop: { guid: "e".repeat(32), localFileId: "9" }, hand: "RightHand", localPosition: [0.005, 0.002, -0.001],
  localRotation: [0, 0, 0, 1], localScale: [0.01, 0.01, 0.01], localPivot: [0, 0, 0.1] };
const ANIMATION = { loop: false, durationSeconds: 2, sourceAsset: { guid: "f".repeat(32), localFileId: "7" },
  bones: [{ semanticId: "RightHand", nodePath: "Ivo/Hand" }] };
const CLIP_PROP = { ok: true, clip: { phase: "enter" }, source: { kind: "tooluse", templateId: TEMPLATE.id, revision: TEMPLATE.revision },
  prop: { asset: TEMPLATE.prop, anchor: { semanticId: "RightHand", nodePath: "Ivo/Hand" }, fit: { localPosition: [0.5, 0, 0], localRotation: [0, 0, 0, 1], localScale: [1, 1, 1], localPivot: [0, 0, 0.1] }, source: { kind: "tooluse", templateId: TEMPLATE.id, revision: TEMPLATE.revision } } };

test("segmento novo entra antes das fases seguintes e depois das anteriores", () => {
  const segments = [seg("s1", "enter"), seg("s2", "execute"), seg("s3", "exit")];
  assert.equal(insertIndexForPhase(segments, "enter"), 1, "depois da entrada existente");
  assert.equal(insertIndexForPhase(segments, "execute"), 2, "depois da execução existente, antes da saída");
  assert.equal(insertIndexForPhase(segments, "exit"), 3, "no fim, depois da saída existente");
  assert.equal(insertIndexForPhase([], "exit"), 0);
});

test("clip e prop: segmento com origem e cortes da v5; prop com origem; eventos em tempo do clip", () => {
  const next = applyTemplateAddition(draft([seg("s2", "execute")]), CLIP_PROP, ANIMATION, { maxSegments: 6 });
  assert.equal(next.segments.length, 2);
  const added = next.segments[0];
  assert.equal(added.phase, "enter");
  assert.deepEqual(added.source, CLIP_PROP.source);
  assert.deepEqual(added.clip, ANIMATION.sourceAsset);
  assert.equal(added.clipOut, 2);
  assert.deepEqual(next.prop.source, CLIP_PROP.source);
  assert.equal(next.events.length, 2);
  for (const event of next.events) assert.equal(typeof event.clipTimeSeconds, "number", "v5 guarda tempo do clip");
  assert.equal(next.events.find((event) => event.type === "attach").segmentId, "s2", "padrão na execução");
});

test("ação original não muda (cópia)", () => {
  const base = draft([seg("s2", "execute")]);
  applyTemplateAddition(base, CLIP_PROP, ANIMATION, { maxSegments: 6 });
  assert.equal(base.segments.length, 1);
  assert.equal(base.prop, null);
});

test("limite de segmentos e ação que não é v5 são recusados com motivo", () => {
  const full = draft([seg("a", "execute"), seg("b", "execute"), seg("c", "execute")]);
  assert.throws(() => applyTemplateAddition(full, CLIP_PROP, ANIMATION, { maxSegments: 3 }), /já tem 3 segmentos/);
  assert.throws(() => applyTemplateAddition({ ...draft([]), schemaVersion: 4 }, CLIP_PROP, ANIMATION, { maxSegments: 6 }), /v5/);
});

test("normalizar eventos preserva attach válido e completa o detach", () => {
  const base = draft([seg("s1", "execute", 2)], { prop: { id: "p1", asset: TEMPLATE.prop, anchor: { semanticId: "RightHand", nodePath: "x" }, fit: {} } });
  base.events = [{ id: "e1", propInstanceId: "p1", type: "attach", segmentId: "s1", clipTimeSeconds: 0.5 }];
  normalizeActionEvents(base);
  assert.equal(base.events.find((event) => event.type === "attach").clipTimeSeconds, 0.5);
  assert.equal(base.events.find((event) => event.type === "detach").segmentId, "s1");
});

test("elevação automática (spec 145, FR-007) sobe a versão e nunca desce", () => {
  const instance = { id: "p1", asset: TEMPLATE.prop, anchor: CLIP_PROP.prop.anchor, fit: CLIP_PROP.prop.fit, source: CLIP_PROP.prop.source };
  const cases = [
    // v5 sem prop: adiciona clip e prop sem mudar a versão.
    { name: "v5 sem prop segue v5", input: draft([seg("s2", "execute")]), plan: CLIP_PROP, expected: 5 },
    // v6 (com deslocamento) não volta para v5.
    { name: "v6 segue v6", input: draft([seg("s2", "execute")], { schemaVersion: 6 }), plan: CLIP_PROP, expected: 6 },
    // Segunda instância numa v5 com prop: sobe para v7.
    { name: "v5 com prop e nova instância sobe para v7", input: draft([seg("s2", "execute")], { prop: instance }),
      plan: { ...CLIP_PROP, instance: { newInstance: true } }, expected: 7 },
    // v7 com instâncias: continua v7.
    { name: "v7 segue v7", input: { ...draft([seg("s2", "execute")], { schemaVersion: 7 }), props: [instance] },
      plan: { ...CLIP_PROP, instance: { newInstance: true } }, expected: 7 },
  ];
  for (const { name, input, plan, expected } of cases) {
    const next = applyTemplateAddition(input, plan, ANIMATION, { maxSegments: 6 });
    assert.equal(next.schemaVersion, expected, name);
    assert.ok(next.schemaVersion >= input.schemaVersion, `${name}: a versão não pode descer`);
  }
});
