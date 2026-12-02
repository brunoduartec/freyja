import test from "node:test";
import assert from "node:assert/strict";
import { buildActionTimeline } from "./action-timeline.js";
import { resolveLifecycle } from "./action-lifecycle-state.js";

const seg = (id, durationSeconds, phase) => ({
  id, clip: { guid: "g" + id, localFileId: "1" }, durationSeconds, playback: "once", speed: 1, phase,
});
const anchor = { semanticId: "RightHand", nodePath: "Rig/Hand" };
const prop = { id: "p", asset: { guid: "a", localFileId: "1" }, anchor, fit: {} };

// Entrada 0,8 s; execução 2 s com attach em 0,2 e detach em 1,5; saída 1,3 s.
function lifecycleDoc(repeat, extra = {}) {
  const execute = seg("x", 2, "execute");
  return {
    schemaVersion: 4,
    segments: [seg("e", 0.8, "enter"), execute, seg("o", 1.3, "exit")],
    prop,
    events: [
      { id: "att", propInstanceId: "p", type: "attach", segmentId: "x", localTimeSeconds: 0.2 },
      { id: "det", propInstanceId: "p", type: "detach", segmentId: "x", localTimeSeconds: 1.5 },
    ],
    repeat,
    ...extra,
  };
}
const until = (maxWaitSeconds = 5) => ({ mode: "until_stop", count: null, stop: { maxWaitSeconds, onDeadline: "cut_to_exit" } });
const once = { mode: "once", count: null, stop: null };

test("faixas Fase e Animação são proporcionais à duração, na ordem entrada, loop e saída", () => {
  const timeline = buildActionTimeline(lifecycleDoc(once));
  assert.equal(timeline.totalSeconds, 4.1);
  const [enter, loop, exit] = timeline.lanes.phases;
  assert.equal(enter.label, "Entrada");
  assert.equal(loop.label, "Execução");
  assert.equal(loop.badge, null);
  assert.equal(exit.label, "Saída");
  assert.ok(Math.abs(enter.widthRatio - 0.8 / 4.1) < 1e-12);
  assert.ok(Math.abs(exit.leftRatio - 2.8 / 4.1) < 1e-12);
  assert.equal(timeline.lanes.animation.length, 3);
  assert.ok(timeline.lanes.animation.every((item) => item.editable && !item.faded));
});

test("loop until_stop mostra a janela; iterações seguintes são esmaecidas e somente leitura", () => {
  const timeline = buildActionTimeline(lifecycleDoc(until()), { iterationLimit: 3 });
  assert.equal(timeline.totalSeconds, 0.8 + 3 * 2 + 1.3);
  assert.equal(timeline.lanes.phases[1].badge, "↻ até o término");
  const execute = timeline.lanes.animation.filter((item) => item.phase === "execute");
  assert.deepEqual(execute.map((item) => item.iteration), [0, 1, 2]);
  assert.deepEqual(execute.map((item) => item.faded), [false, true, true]);
  assert.deepEqual(execute.map((item) => item.editable), [true, false, false]);
});

test("count mostra o selo de contagem e esmaece as repetições", () => {
  const timeline = buildActionTimeline(lifecycleDoc({ mode: "count", count: 2, stop: null }));
  assert.equal(timeline.lanes.phases[1].badge, "×2");
  assert.equal(timeline.totalSeconds, 0.8 + 2 * 2 + 1.3);
  assert.equal(timeline.lanes.animation.filter((item) => item.phase === "execute" && item.faded).length, 1);
});

test("faixa do prop mostra um intervalo por iteração, com a âncora do prop", () => {
  const timeline = buildActionTimeline(lifecycleDoc(until()), { iterationLimit: 2, propName: "FishingRod" });
  assert.equal(timeline.lanes.prop.label, "FishingRod · mão direita");
  const [first, second] = timeline.lanes.prop.intervals;
  assert.ok(Math.abs(first.startSeconds - 1.0) < 1e-9 && Math.abs(first.endSeconds - 2.3) < 1e-9);
  assert.ok(Math.abs(second.startSeconds - 3.0) < 1e-9 && Math.abs(second.endSeconds - 4.3) < 1e-9);
  assert.equal(first.faded, false);
  assert.equal(second.faded, true);
  assert.ok(timeline.lanes.prop.intervals.every((item) => !item.syntheticDetach));
});

test("corte por prazo fecha o intervalo do prop no início da saída, tracejado, e concorda com o estado de ciclo", () => {
  const doc = lifecycleDoc(until(0.5), { events: [
    { id: "att", propInstanceId: "p", type: "attach", segmentId: "x", localTimeSeconds: 0 },
    { id: "det", propInstanceId: "p", type: "detach", segmentId: "x", localTimeSeconds: 1.9 },
  ] });
  const timeline = buildActionTimeline(doc, { iterationLimit: 3, stopRequestedAt: 1.0 });
  assert.equal(timeline.exitStartSeconds, 1.0);
  assert.equal(timeline.stop.text, "corte para a saída");
  const [interval] = timeline.lanes.prop.intervals;
  assert.equal(interval.syntheticDetach, true);
  assert.ok(Math.abs(interval.endSeconds - 1.0) < 1e-9);
  const cycle = resolveLifecycle(doc, 1.05, { iterationLimit: 3, stopRequestedAt: 1.0 });
  assert.equal(cycle.propAttached, false, "o preview também solta o prop no corte");
});

test("pedido de término no fim da iteração aparece como 'termina a iteração'", () => {
  const timeline = buildActionTimeline(lifecycleDoc(until(5)), { iterationLimit: 3, stopRequestedAt: 1.3 });
  assert.equal(timeline.stop.text, "termina a iteração");
  assert.equal(timeline.stop.cutByDeadline, false);
  assert.ok(Math.abs(timeline.exitStartSeconds - 2.8) < 1e-9);
});

test("playhead reproduz o estado de ciclo e a presença do prop em toda a linha do tempo", () => {
  const doc = lifecycleDoc(until(), {});
  const options = { iterationLimit: 2 };
  const timeline = buildActionTimeline(doc, options);
  const intervals = timeline.lanes.prop.intervals;
  for (let t = 0.025; t < timeline.totalSeconds; t += 0.05) {
    const inside = intervals.some((item) => t >= item.startSeconds && t < item.endSeconds);
    const state = resolveLifecycle(doc, t, options);
    assert.equal(state.propAttached, inside, `t=${t.toFixed(3)}`);
  }
});

test("marcadores de evento: primeira iteração editável, repetições esmaecidas", () => {
  const timeline = buildActionTimeline(lifecycleDoc(until()), { iterationLimit: 2 });
  const attach = timeline.lanes.events.filter((item) => item.type === "attach");
  assert.deepEqual(attach.map((item) => item.editable), [true, false]);
  assert.deepEqual(attach.map((item) => item.faded), [false, true]);
  assert.ok(Math.abs(attach[0].timeSeconds - 1.0) < 1e-9);
});

test("playhead é limitado à duração e informa fase e iteração", () => {
  const timeline = buildActionTimeline(lifecycleDoc(until()), { iterationLimit: 2, playheadSeconds: 999 });
  assert.equal(timeline.playhead.seconds, timeline.totalSeconds);
  assert.equal(timeline.playhead.phase, "exit");
  const start = buildActionTimeline(lifecycleDoc(until()), { iterationLimit: 2, playheadSeconds: -4 });
  assert.equal(start.playhead.seconds, 0);
  assert.equal(start.playhead.phase, "enter");
});

test("ação v1 sem fases nem prop tem uma faixa de execução e nenhuma faixa de prop", () => {
  const timeline = buildActionTimeline({ schemaVersion: 1, segments: [seg("a", 1.5)] });
  assert.equal(timeline.totalSeconds, 1.5);
  assert.equal(timeline.lanes.prop, null);
  assert.equal(timeline.lanes.phases.length, 1);
  assert.equal(timeline.lanes.phases[0].label, "Execução");
});

import { moveEventLocalTime } from "./action-timeline.js";

test("marcador movido fica preso ao segmento, com precisão de 1 ms, e fora dele é recusado", () => {
  const doc = lifecycleDoc(once);
  const moved = moveEventLocalTime(doc, "att", 0.12345);
  assert.equal(moved.find((item) => item.id === "att").localTimeSeconds, 0.123);
  assert.equal(doc.events.find((item) => item.id === "att").localTimeSeconds, 0.2, "o documento original não muda");
  assert.equal(moveEventLocalTime(doc, "det", 2).find((item) => item.id === "det").localTimeSeconds, 2, "fronteira do segmento é aceita");
  assert.throws(() => moveEventLocalTime(doc, "att", 2.5), /Fora do segmento/);
  assert.throws(() => moveEventLocalTime(doc, "att", -0.001), /Fora do segmento/);
  assert.throws(() => moveEventLocalTime(doc, "nao-existe", 0.1), /não existe/);
});

// Spec 129 (T010): estado de transporte puro (tocar, pausar, parar, repetir, régua, teclado, término).
import { keyboardTransport, rulerSeconds, transportAfterFrame, transportPause, transportPlay, transportRepeat, transportSeek, transportStop } from "./action-timeline.js";

test("tocar a partir do começo, pausar mantém a posição e parar volta ao início", () => {
  assert.deepEqual(transportPlay(0, 4), { playing: true, time: 0 });
  assert.deepEqual(transportPause(1.5), { playing: false, time: 1.5 });
  assert.deepEqual(transportStop(), { playing: false, time: 0 });
});

test("tocar no fim recomeça do início", () => {
  assert.deepEqual(transportPlay(4, 4), { playing: true, time: 0 });
});

test("seek é limitado ao intervalo e recusa valor não finito", () => {
  assert.equal(transportSeek(-1, 4), 0);
  assert.equal(transportSeek(9, 4), 4);
  assert.equal(transportSeek(2.25, 4), 2.25);
  assert.throws(() => transportSeek(Number.NaN, 4), TypeError);
});

test("término: ao chegar ao fim sem repetir, para no fim; com repetir, recomeça", () => {
  assert.deepEqual(transportAfterFrame(4.2, 4, true), { playing: false, time: 4, ended: true });
  assert.deepEqual(transportAfterFrame(2, 4, true), { playing: true, time: 2, ended: false });
  assert.equal(transportRepeat(4, 4, false), null);
  assert.deepEqual(transportRepeat(4, 4, true), { playing: true, time: 0 });
  assert.equal(transportRepeat(2, 4, true), null, "só recomeça ao terminar");
});

test("régua: clique e arraste convertem a posição do ponteiro em segundos, limitados à linha", () => {
  assert.equal(rulerSeconds(150, 100, 200, 4), 1);
  assert.equal(rulerSeconds(50, 100, 200, 4), 0);
  assert.equal(rulerSeconds(400, 100, 200, 4), 4);
  assert.equal(rulerSeconds(150, 100, 0, 4), 0, "régua sem largura não move o cursor");
});

test("teclado: espaço alterna, setas andam 0,05 s, Home e End vão aos extremos", () => {
  assert.deepEqual(keyboardTransport(" ", 1, 4), { type: "toggle" });
  assert.deepEqual(keyboardTransport("ArrowRight", 1, 4), { type: "seek", seconds: 1.05 });
  assert.deepEqual(keyboardTransport("ArrowLeft", 0.02, 4), { type: "seek", seconds: 0 });
  assert.deepEqual(keyboardTransport("Home", 1, 4), { type: "seek", seconds: 0 });
  assert.deepEqual(keyboardTransport("End", 1, 4), { type: "seek", seconds: 4 });
  assert.equal(keyboardTransport("a", 1, 4), null);
});
