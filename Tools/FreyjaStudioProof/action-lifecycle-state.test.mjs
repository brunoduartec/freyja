import assert from "node:assert/strict";
import { test } from "node:test";
import { absoluteTimeAt, lifecycleSpan, resolveLifecycle } from "./action-lifecycle-state.js";

// Vetores de data-model.md (114): entrada 0,83 s, iteração 2 s, saída 0,87 s.
const E = 0.83, I = 2, X = 0.87;

function doc({ mode = "until_stop", count = null, maxWaitSeconds = 5, events = [] } = {}) {
  return {
    segments: [
      { id: "enter", durationSeconds: E, phase: "enter" },
      { id: "work", durationSeconds: I, phase: "execute" },
      { id: "exit", durationSeconds: X, phase: "exit" },
    ],
    repeat: {
      mode,
      count: mode === "count" ? count : null,
      stop: mode === "until_stop" ? { maxWaitSeconds, onDeadline: "cut_to_exit" } : null,
    },
    events,
  };
}

const close = (actual, expected, message) => assert.ok(Math.abs(actual - expected) < 1e-9, `${message}: ${actual} != ${expected}`);

test("início da ação é a entrada, segmento 0, tempo zero", () => {
  const state = resolveLifecycle(doc(), 0);
  assert.equal(state.phase, "enter");
  assert.equal(state.segmentId, "enter");
  assert.equal(state.localTime, 0);
  assert.equal(state.iteration, null);
  assert.equal(state.finished, false);
});

test("fronteira entrada → execução pertence à iteração 0, tempo zero", () => {
  const state = resolveLifecycle(doc(), E);
  assert.equal(state.phase, "execute");
  assert.equal(state.iteration, 0);
  assert.equal(state.segmentId, "work");
  close(state.localTime, 0, "tempo local");
});

test("meio da iteração 3 (k=2, u=1) é identificado", () => {
  const state = resolveLifecycle(doc(), E + 2 * I + 1);
  assert.equal(state.phase, "execute");
  assert.equal(state.iteration, 2);
  close(state.localTime, 1, "tempo local");
});

test("pedido com folga conclui a iteração e começa a saída em 2,83", () => {
  const state = resolveLifecycle(doc(), 2.83, { stopRequestedAt: 1.5 });
  assert.equal(state.phase, "exit");
  assert.equal(state.segmentId, "exit");
  assert.equal(state.cutByDeadline, false);
  close(state.exitStartSeconds, 2.83, "início da saída");
});

test("pedido sem folga corta para a saída imediatamente e indica o corte", () => {
  const short = doc({ maxWaitSeconds: 0.5 });
  const state = resolveLifecycle(short, 1.0, { stopRequestedAt: 1.0 });
  assert.equal(state.phase, "exit");
  assert.equal(state.cutByDeadline, true);
  close(state.exitStartSeconds, 1.0, "início da saída");
});

test("prazo exatamente igual à folga ainda conclui a iteração", () => {
  const exact = doc({ maxWaitSeconds: 1.83 });
  const state = resolveLifecycle(exact, E + I, { stopRequestedAt: 1.0 });
  assert.equal(state.cutByDeadline, false);
  close(state.exitStartSeconds, 2.83, "início da saída");
});

test("pedido na entrada leva à saída em 0,83 sem iterações", () => {
  const state = resolveLifecycle(doc(), E, { stopRequestedAt: 0.4 });
  assert.equal(state.phase, "exit");
  assert.equal(state.iteration, null);
  close(state.exitStartSeconds, E, "início da saída");
  assert.equal(state.cutByDeadline, false);
});

test("pedido exatamente na fronteira entre iterações (s = E + 2I) pertence à iteração seguinte", () => {
  const state = resolveLifecycle(doc(), E + 2 * I + 0.5, { stopRequestedAt: E + 2 * I });
  close(state.exitStartSeconds, E + 3 * I, "início da saída");
  assert.equal(state.cutByDeadline, false);
});

test("pedido durante a saída é ignorado e a saída segue a linha natural", () => {
  const windowed = doc();
  const state = resolveLifecycle(windowed, E + 1 * I + X / 2, { stopRequestedAt: E + 3 * I + 0.1, iterationLimit: 1 });
  close(state.exitStartSeconds, E + I, "início natural da saída");
  assert.equal(state.phase, "exit");
});

test("count 3 sem pedido: após 3 iterações entra na saída", () => {
  const counted = doc({ mode: "count", count: 3 });
  const atExit = resolveLifecycle(counted, E + 3 * I);
  assert.equal(atExit.phase, "exit");
  assert.equal(atExit.segmentId, "exit");
  assert.equal(atExit.finished, false);
  const done = resolveLifecycle(counted, E + 3 * I + X + 0.001);
  assert.equal(done.finished, true);
});

test("once: uma iteração e saída, sem pedido de término", () => {
  const once = doc({ mode: "once" });
  assert.equal(resolveLifecycle(once, E + I - 0.001).phase, "execute");
  assert.equal(resolveLifecycle(once, E + I).phase, "exit");
});

test("término de saída: finished só após a duração da saída", () => {
  const state = resolveLifecycle(doc(), E + I + X, { stopRequestedAt: E + 0.1 });
  assert.equal(state.finished, true);
  const before = resolveLifecycle(doc(), E + I + X - 0.01, { stopRequestedAt: E + 0.1 });
  assert.equal(before.finished, false);
});

test("pedido repetido com o mesmo primeiro instante é idempotente", () => {
  const first = resolveLifecycle(doc(), 3, { stopRequestedAt: 1.5 });
  const again = resolveLifecycle(doc(), 3, { stopRequestedAt: 1.5 });
  assert.deepEqual(first, again);
});

test("consulta de qualquer instante é determinística, independente da ordem", () => {
  const times = [5.83, 0, 2.5, 9.9, 0.83, 4.2];
  const forward = times.map(time => resolveLifecycle(doc(), time, { stopRequestedAt: 3.1 }));
  const backward = times.slice().reverse().map(time => resolveLifecycle(doc(), time, { stopRequestedAt: 3.1 })).reverse();
  assert.deepEqual(forward, backward);
});

test("prop: attach e detach em cada iteração, sempre um único estado por instante", () => {
  const withProp = doc({ mode: "count", count: 10, events: [
    { id: "a", propInstanceId: "p", type: "attach", segmentId: "work", localTimeSeconds: 0.4 },
    { id: "d", propInstanceId: "p", type: "detach", segmentId: "work", localTimeSeconds: 1.2 },
  ] });
  for (let k = 0; k < 10; k += 1) {
    const base = E + k * I;
    assert.equal(resolveLifecycle(withProp, base + 0.2).propAttached, false, `k=${k} antes do attach`);
    assert.equal(resolveLifecycle(withProp, base + 0.4).propAttached, true, `k=${k} no attach`);
    assert.equal(resolveLifecycle(withProp, base + 1.0).propAttached, true, `k=${k} com prop`);
    assert.equal(resolveLifecycle(withProp, base + 1.2).propAttached, false, `k=${k} no detach`);
  }
  assert.equal(resolveLifecycle(withProp, E + 10 * I + 0.1).propAttached, false, "saída desanexada");
});

test("prop anexado na entrada e removido na saída permanece entre iterações", () => {
  const held = doc({ mode: "count", count: 10, events: [
    { id: "a", propInstanceId: "p", type: "attach", segmentId: "enter", localTimeSeconds: 0.1 },
    { id: "d", propInstanceId: "p", type: "detach", segmentId: "exit", localTimeSeconds: 0.5 },
  ] });
  assert.equal(resolveLifecycle(held, 0.05).propAttached, false);
  assert.equal(resolveLifecycle(held, 0.2).propAttached, true);
  assert.equal(resolveLifecycle(held, E + 7 * I).propAttached, true, "durante iterações");
  assert.equal(resolveLifecycle(held, E + 10 * I + 0.3).propAttached, true, "saída antes do detach");
  assert.equal(resolveLifecycle(held, E + 10 * I + 0.6).propAttached, false, "após o detach da saída");
});

test("corte no meio da iteração com prop anexado pela execução desanexa no início da saída", () => {
  const cutDoc = doc({ maxWaitSeconds: 0.5, events: [
    { id: "a", propInstanceId: "p", type: "attach", segmentId: "work", localTimeSeconds: 0.1 },
    { id: "d", propInstanceId: "p", type: "detach", segmentId: "work", localTimeSeconds: 1.2 },
  ] });
  const before = resolveLifecycle(cutDoc, 1.2, { stopRequestedAt: 1.5 });
  assert.equal(before.phase, "execute");
  assert.equal(before.propAttached, true);
  const after = resolveLifecycle(cutDoc, 1.5, { stopRequestedAt: 1.5 });
  assert.equal(after.phase, "exit");
  assert.equal(after.cutByDeadline, true);
  assert.equal(after.propAttached, false);
});

test("eventos de execução após o corte não são entregues", () => {
  const cutDoc = doc({ maxWaitSeconds: 0.5, events: [
    { id: "a", propInstanceId: "p", type: "attach", segmentId: "work", localTimeSeconds: 1.5 },
    { id: "d", propInstanceId: "p", type: "detach", segmentId: "work", localTimeSeconds: 1.8 },
  ] });
  const state = resolveLifecycle(cutDoc, 1.2, { stopRequestedAt: 1.0 });
  assert.equal(state.phase, "exit");
  assert.equal(state.propAttached, false);
});

test("lifecycleSpan informa fronteiras e duração total da janela", () => {
  const span = lifecycleSpan(doc({ mode: "count", count: 3 }));
  close(span.enterSeconds, E, "entrada");
  close(span.iterationSeconds, I, "iteração");
  close(span.exitSeconds, X, "saída");
  assert.equal(span.iterations, 3);
  close(span.totalSeconds, E + 3 * I + X, "total");
});

test("documentos sem fase nem repetição (v1–v3) equivalem a uma execução once sem saída", () => {
  const legacy = { segments: [{ id: "s", durationSeconds: 2 }] };
  assert.equal(resolveLifecycle(legacy, 1).phase, "execute");
  const end = resolveLifecycle(legacy, 2);
  assert.equal(end.finished, true);
  assert.equal(end.segmentId, null);
});

test("entradas inválidas são recusadas", () => {
  assert.throws(() => resolveLifecycle(doc(), -1), RangeError);
  assert.throws(() => resolveLifecycle(doc(), NaN), RangeError);
  assert.throws(() => resolveLifecycle({ segments: [{ id: "e", durationSeconds: 1, phase: "enter" }] }, 0), RangeError);
  assert.throws(() => resolveLifecycle(doc({ mode: "count", count: 0 }), 0), RangeError);
  assert.throws(() => resolveLifecycle(doc({ mode: "count", count: 101 }), 0), RangeError);
  assert.throws(() => resolveLifecycle(doc(), 0, { stopRequestedAt: NaN }), RangeError);
});

test("término fechado na fronteira não inicia a iteração seguinte: attach no início dela não ocorre", () => {
  // Attach e detach na execução cobrem a iteração inteira (0 → I). Pedido em E + 0,5 com folga conclui a
  // iteração 0 em E + I; a iteração 1 nunca começa, então o attach dela (também em E + I) não pode ocorrer.
  const boundary = doc({ events: [
    { id: "a", propInstanceId: "p", type: "attach", segmentId: "work", localTimeSeconds: 0 },
    { id: "d", propInstanceId: "p", type: "detach", segmentId: "work", localTimeSeconds: I },
  ] });
  const state = resolveLifecycle(boundary, E + I + 0.5, { stopRequestedAt: E + 0.5 });
  assert.equal(state.phase, "exit");
  assert.equal(state.propAttached, false);
  // Sem pedido, a mesma iteração fecha e a seguinte começa normalmente: o prop anexa no início da 1ª.
  assert.equal(resolveLifecycle(boundary, E + I + 0.001).propAttached, true);
});

test("absoluteTimeAt converte fase, iteração e tempo local no instante absoluto da janela", () => {
  const options = { iterationLimit: 3 };
  close(absoluteTimeAt(doc(), { phase: "enter", localTime: 0.4 }, options), 0.4, "entrada");
  close(absoluteTimeAt(doc(), { phase: "execute", iteration: 0, localTime: 0 }, options), E, "início da iteração 0");
  close(absoluteTimeAt(doc(), { phase: "execute", iteration: 2, localTime: 1 }, options), E + 2 * I + 1, "iteração 2");
  close(absoluteTimeAt(doc(), { phase: "exit", localTime: 0.87 }, options), E + 3 * I + X, "fim da saída");
  // Round-trip: o estado resolvido no instante calculado pertence à mesma fase e iteração.
  const state = resolveLifecycle(doc(), absoluteTimeAt(doc(), { phase: "execute", iteration: 1, localTime: 0.5 }, options), options);
  assert.equal(state.phase, "execute");
  assert.equal(state.iteration, 1);
});

test("absoluteTimeAt recusa iteração fora da janela, saída sem janela finita e tempo local inválido", () => {
  assert.throws(() => absoluteTimeAt(doc(), { phase: "execute", iteration: 3, localTime: 0 }, { iterationLimit: 3 }), RangeError);
  assert.throws(() => absoluteTimeAt(doc(), { phase: "exit", localTime: 0 }, {}), RangeError);
  assert.throws(() => absoluteTimeAt(doc(), { phase: "enter", localTime: E + 0.1 }, {}), RangeError);
  assert.throws(() => absoluteTimeAt(doc(), { phase: "execute", iteration: 0, localTime: -1 }, {}), RangeError);
  assert.throws(() => absoluteTimeAt(doc(), { phase: "walk", localTime: 0 }, {}), RangeError);
});

// Spec 118 (v5): o ciclo usa tempo efetivo; o evento é guardado em tempo do clip.
test("v5: velocidade e trecho alteram a duração efetiva da iteração e o evento segue o quadro do clip", () => {
  const v5 = {
    schemaVersion: 5,
    segments: [
      // Execução: clip de 2 s, trecho 0,5–2,5 s a velocidade 2 → 1 s efetivo.
      { id: "work", durationSeconds: 99, phase: "execute", speed: 2, clipIn: 0.5, clipOut: 2.5, transitionIn: { kind: "cut" } },
      // Saída: clip de 1,3 s recortado de 0,2 a 1,3 s a velocidade 1 → 1,1 s efetivo.
      { id: "exit", durationSeconds: 99, phase: "exit", speed: 1, clipIn: 0.2, clipOut: 1.3, transitionIn: { kind: "cut" } },
    ],
    // attach no clip 1,5 s = (1,5−0,5)/2 = 0,5 s efetivo; detach no clip 2,0 s = 0,75 s efetivo.
    events: [
      { id: "11111111-1111-4111-8111-111111111111", segmentId: "work", clipTimeSeconds: 1.5, type: "attach" },
      { id: "22222222-2222-4222-8222-222222222222", segmentId: "work", clipTimeSeconds: 2.0, type: "detach" },
    ],
    repeat: { mode: "count", count: 2, stop: null },
  };
  const span = lifecycleSpan(v5);
  close(span.iterationSeconds, 1, "iteração efetiva");
  close(span.exitSeconds, 1.1, "saída efetiva");
  close(span.totalSeconds, 3.1, "total efetivo");
  // Dentro da segunda iteração (t = 1 + 0,5): o prop está anexado; em t = 1 + 0,75 já saiu.
  assert.equal(resolveLifecycle(v5, 1.5).propAttached, true);
  assert.equal(resolveLifecycle(v5, 1.8).propAttached, false);
  assert.equal(resolveLifecycle(v5, 0.6).propAttached, true);
});
