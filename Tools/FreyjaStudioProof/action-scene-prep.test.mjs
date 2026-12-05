import assert from "node:assert/strict";
import { test } from "node:test";
import { applyScenePrep, lifecycleDocumentFor, propPlansOf, scenePrepOf, sequenceItemsOf, sequenceTimingsOf, wantsLifecycle } from "./action-scene-prep.js";
import { lifecycleSpan, resolveLifecycle } from "./action-lifecycle-state.js";
import { propInstanceStatesAt } from "./action-event-state.js";

// Catálogo de teste: clipes de 4 s e 3 s (chave guid:localFileId), prévia de prop por instância.
const CLIPS = {
  "g1:1": { id: "g1:1", durationSeconds: 4, previewPath: "clips/g1.glb", exportedName: "A", status: "ready" },
  "g2:2": { id: "g2:2", durationSeconds: 3, previewPath: "clips/g2.glb", exportedName: "B", status: "ready" },
};
const clipItemOf = (segment) => CLIPS[`${segment.clip.guid}:${segment.clip.localFileId}`];
const propPathOf = (instance) => `props/${instance.id}.glb`;
const FIT = { localPosition: [0, 0, 0], localRotation: [0, 0, 0, 1], localScale: [1, 1, 1], localPivot: [0, 0, 0] };
const ANCHOR = { semanticId: "RightHand", nodePath: "Root/Hand" };
const clipRef = (guid, localFileId) => ({ guid, localFileId });

// v5: trecho e velocidade por segmento; evento de prop no tempo do clip (2,0 s com trecho 0,5–3,5 a 2× → 0,75 s).
const v5 = {
  schemaVersion: 5, id: "a5", revision: "r5", catalogGenerationId: "00000000000000000000000000000001",
  repeat: { mode: "count", count: 2, stop: null },
  segments: [
    { id: "s1", clip: clipRef("g1", "1"), durationSeconds: 4, phase: "enter", speed: 2, clipIn: 0.5, clipOut: 3.5, transitionIn: { kind: "cut" } },
    { id: "s2", clip: clipRef("g2", "2"), durationSeconds: 3, phase: "execute", speed: 1, clipIn: 0, clipOut: 3, transitionIn: { kind: "cut" } },
    { id: "s3", clip: clipRef("g1", "1"), durationSeconds: 4, phase: "exit", speed: 0.5, clipIn: 1, clipOut: 2, transitionIn: { kind: "cut" } },
  ],
  events: [
    { id: "e1", propInstanceId: "p1", type: "attach", segmentId: "s1", clipTimeSeconds: 2 },
    { id: "e2", propInstanceId: "p1", type: "detach", segmentId: "s3", clipTimeSeconds: 1.5 },
  ],
  prop: { id: "p1", asset: { guid: "pa", localFileId: "9" }, anchor: ANCHOR, fit: FIT },
};

// v6: um deslocamento "Ir até" (goto) entre dois clipes; sem clipes de 0 s nem goto com velocidade.
const v6 = {
  schemaVersion: 6, id: "a6", revision: "r6", catalogGenerationId: "00000000000000000000000000000001",
  repeat: { mode: "once", count: null, stop: null },
  segments: [
    { id: "s1", clip: clipRef("g1", "1"), durationSeconds: 4, phase: "enter", speed: 1, clipIn: 0, clipOut: 3, transitionIn: { kind: "cut" } },
    { id: "d1", kind: "goto", phase: "execute", previewSeconds: 2, destination: { role: "delivery_target" } },
    { id: "s2", clip: clipRef("g2", "2"), durationSeconds: 3, phase: "exit", speed: 1, clipIn: 0, clipOut: 2, transitionIn: { kind: "cut" } },
  ],
  events: [],
  prop: null,
};

// v7: duas instâncias de prop, cada uma com eventos próprios.
const v7 = {
  schemaVersion: 7, id: "a7", revision: "r7", catalogGenerationId: "00000000000000000000000000000001",
  repeat: { mode: "count", count: 2, stop: null },
  segments: [
    { id: "s1", clip: clipRef("g1", "1"), durationSeconds: 4, phase: "enter", speed: 1, clipIn: 0.5, clipOut: 4, transitionIn: { kind: "cut" } },
    { id: "s2", clip: clipRef("g2", "2"), durationSeconds: 3, phase: "execute", speed: 2, clipIn: 0, clipOut: 3, transitionIn: { kind: "cut" } },
    { id: "s3", clip: clipRef("g2", "2"), durationSeconds: 3, phase: "exit", speed: 1, clipIn: 0, clipOut: 3, transitionIn: { kind: "cut" } },
  ],
  events: [
    { id: "e1", propInstanceId: "p1", type: "attach", segmentId: "s1", clipTimeSeconds: 1 },
    { id: "e2", propInstanceId: "p2", type: "attach", segmentId: "s2", clipTimeSeconds: 1 },
    { id: "e3", propInstanceId: "p1", type: "detach", segmentId: "s3", clipTimeSeconds: 2 },
    { id: "e4", propInstanceId: "p2", type: "detach", segmentId: "s3", clipTimeSeconds: 0.5 },
  ],
  props: [
    { id: "p1", asset: { guid: "pa", localFileId: "9" }, anchor: ANCHOR, fit: FIT },
    { id: "p2", asset: { guid: "pb", localFileId: "8" }, anchor: { semanticId: "LeftHand", nodePath: "Root/HandL" }, fit: FIT },
  ],
};

const close = (actual, expected, message) => assert.ok(Math.abs(actual - expected) < 1e-9, `${message}: ${actual} != ${expected}`);

test("v5: trecho e velocidade por segmento alimentam a prévia; clipe inteiro vira null em v4", () => {
  assert.deepEqual(sequenceTimingsOf(v5), [
    { speed: 2, clipIn: 0.5, clipOut: 3.5 },
    { speed: 1, clipIn: 0, clipOut: 3 },
    { speed: 0.5, clipIn: 1, clipOut: 2 },
  ]);
  assert.equal(sequenceTimingsOf({ ...v5, schemaVersion: 4, segments: v5.segments.map(({ speed, clipIn, clipOut, ...rest }) => rest) }), null);
});

test("v5: duração efetiva e evento em tempo local saem do trecho, não do clipe inteiro", () => {
  const document = lifecycleDocumentFor(v5);
  close(document.segments[0].durationSeconds, 1.5, "(3,5 − 0,5) / 2");
  close(document.segments[1].durationSeconds, 3, "trecho inteiro a 1×");
  close(document.segments[2].durationSeconds, 2, "(2 − 1) / 0,5");
  close(document.events[0].localTimeSeconds, 0.75, "(2,0 − 0,5) / 2");
  close(document.events[1].localTimeSeconds, 1.0, "(1,5 − 1) / 0,5");
  close(lifecycleSpan(document, { iterationLimit: 3 }).totalSeconds, 1.5 + 2 * 3 + 2, "entrada + 2 execuções + saída");
});

test("v6: deslocamento vira goto sem clipe, sem velocidade e com a duração da prévia", () => {
  const items = sequenceItemsOf(v6, clipItemOf);
  assert.equal(items.length, 3);
  assert.deepEqual(items[1], { gotoStep: true, id: "d1", previewSeconds: 2 });
  assert.equal(items[0].id, "g1:1");
  assert.deepEqual(sequenceTimingsOf(v6)[1], null, "goto não tem trecho");
  const document = lifecycleDocumentFor(v6);
  assert.deepEqual(document.segments[1], { id: "d1", kind: "goto", phase: "execute", previewSeconds: 2, durationSeconds: 2 });
  close(lifecycleSpan(document).totalSeconds, 3 + 2 + 2, "entrada 3 s, execução 2 s (goto), saída 2 s");
});

test("v7: uma prévia por instância, com os eventos de cada uma e a prévia resolvida no catálogo", () => {
  const calls = [];
  const plans = propPlansOf(v7, (instance, index) => { calls.push(index); return propPathOf(instance); });
  assert.deepEqual(calls, [0, 1]);
  assert.deepEqual(plans.map((plan) => plan.instanceId), ["p1", "p2"]);
  assert.deepEqual(plans.map((plan) => plan.previewPath), ["props/p1.glb", "props/p2.glb"]);
  assert.deepEqual(plans[0].events.map((event) => event.id), ["e1", "e3"]);
  assert.deepEqual(plans[1].events.map((event) => event.id), ["e2", "e4"]);
  assert.equal(plans[0].anchor.nodePath, "Root/Hand");
  assert.equal(plans[1].anchor.nodePath, "Root/HandL");
});

test("sem prop a preparação limpa a prévia (null) e o ciclo só vale a partir da v4", () => {
  assert.equal(propPlansOf({ ...v6, schemaVersion: 6 }, propPathOf), null);
  assert.equal(wantsLifecycle({ schemaVersion: 3 }), false);
  assert.equal(wantsLifecycle({ schemaVersion: 3, lifecycleEdited: true }), true);
  assert.equal(wantsLifecycle({ schemaVersion: 4 }), true);
  assert.equal(scenePrepOf({ ...v6, schemaVersion: 3, segments: [v6.segments[0]], prop: null }, { clipItemOf }).lifecycle, null);
});

test("erro de trecho: com onTimingError o ciclo segue com os segmentos crus; sem ele, sobe", () => {
  const broken = { ...v5, segments: [{ ...v5.segments[0], speed: 9 }, ...v5.segments.slice(1)] };
  assert.throws(() => lifecycleDocumentFor(broken), /Velocidade/);
  let reported = null;
  const document = lifecycleDocumentFor(broken, { onTimingError: (error) => { reported = error.message; } });
  assert.match(reported, /Velocidade/);
  assert.equal(document.segments[0].durationSeconds, 4, "segmento cru, sem duração efetiva");
});

// Simula o caminho da captura: o servidor resolve catálogo, calcula timings e props, envia JSON; a página aplica.
function serverPayload(action) {
  const items = sequenceItemsOf(action, clipItemOf);
  return { action, items, timings: sequenceTimingsOf(action), propPlans: propPlansOf(action, propPathOf) };
}

// Gravador de chamadas do PreviewScene: registra a ordem e os argumentos da preparação.
function recordingPreview() {
  const calls = [];
  return {
    calls,
    setSequenceTiming(timings) { calls.push(["timing", timings]); },
    setSequenceLifecycle(config) { calls.push(["lifecycle", config]); },
    async setSequenceProp(plans) { calls.push(["props", plans]); },
  };
}

// Estado derivado no instante absoluto, pelas funções puras que a prévia usa (ciclo, props e fase do ciclo).
function stateAt(prep, time) {
  const { document, iterationLimit } = prep.lifecycle;
  const span = lifecycleSpan(document, { iterationLimit });
  const state = resolveLifecycle(document, time, { iterationLimit });
  const segments = document.segments.map((segment) => ({ id: segment.id, durationSeconds: segment.durationSeconds }));
  const descriptors = (prep.propPlans ?? []).map((plan) => ({ id: plan.instanceId, anchor: plan.anchor, fit: plan.fit }));
  const events = [...new Map((prep.propPlans ?? []).flatMap((plan) => plan.events)
    .map((event) => [event.id, event])).values()];
  let props = [];
  if (descriptors.length && state.segmentId) {
    const offset = segments.slice(0, segments.findIndex((segment) => segment.id === state.segmentId))
      .reduce((total, segment) => total + segment.durationSeconds, 0);
    const states = propInstanceStatesAt(segments, descriptors, events, offset + state.localTime);
    props = [...states].map(([id, value]) => ({ id, attached: value.attached, lastEventId: value.lastEventId }));
  }
  return {
    duration: span.totalSeconds,
    phase: state.phase,
    segmentId: state.segmentId,
    localTime: Math.round(state.localTime * 1e6) / 1e6,
    props,
  };
}

for (const [label, action] of [["v5", v5], ["v6", v6], ["v7", v7]]) {
  test(`paridade ${label}: playback e captura produzem a mesma preparação e o mesmo estado no mesmo instante`, async () => {
    // Playback do Composer: documento e catálogo locais.
    const playback = scenePrepOf(action, { clipItemOf, propPreviewPathOf: propPathOf, iterationLimit: 3,
      onTimingError: (error) => { throw error; } });
    const playbackPreview = recordingPreview();
    await applyScenePrep(playbackPreview, playback);

    // Captura: payload do servidor (JSON) e a página aplicando a mesma preparação.
    const wire = JSON.parse(JSON.stringify(serverPayload(action)));
    const captured = scenePrepOf(wire.action, { timings: wire.timings, propPlans: wire.propPlans, iterationLimit: 3 });
    const capturePreview = recordingPreview();
    await applyScenePrep(capturePreview, captured);

    assert.deepEqual(capturePreview.calls, playbackPreview.calls, "mesmas chamadas à prévia, na mesma ordem");
    assert.deepEqual(captured.timings, playback.timings);

    const span = lifecycleSpan(playback.lifecycle.document, { iterationLimit: 3 });
    const instants = [0, 0.25, 0.5, 0.75, 1].map((fraction) => fraction * span.totalSeconds);
    let anyAttached = false;
    for (const time of instants) {
      const expected = stateAt(playback, time);
      assert.deepEqual(stateAt(captured, time), expected, `estado em ${time.toFixed(3)} s`);
      anyAttached ||= expected.props.some((prop) => prop.attached);
    }
    if (action.schemaVersion !== 6) assert.ok(anyAttached, "o prop aparece em algum instante (o teste não é vazio)");
  });
}

test("paridade v6: a posição do deslocamento é igual nos dois caminhos", () => {
  const playback = scenePrepOf(v6, { clipItemOf, iterationLimit: 3 });
  const wire = JSON.parse(JSON.stringify(serverPayload(v6)));
  const captured = scenePrepOf(wire.action, { timings: wire.timings, propPlans: wire.propPlans, iterationLimit: 3 });
  const inGoto = stateAt(playback, 3.5);
  assert.equal(inGoto.segmentId, "d1");
  assert.deepEqual(stateAt(captured, 3.5), inGoto);
  assert.ok(inGoto.localTime >= 0 && inGoto.localTime <= 2, "tempo local dentro da prévia do deslocamento");
});
