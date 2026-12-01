import assert from "node:assert/strict";
import { test } from "node:test";
import { propStateAt } from "./action-event-state.js";

// Três segmentos: 0.8 s, 1.1 s e 0.9 s; início global de cada um: 0, 0.8 e 1.9. Total: 2.8 s.
const segments = [
  { id: "s1", durationSeconds: 0.8 },
  { id: "s2", durationSeconds: 1.1 },
  { id: "s3", durationSeconds: 0.9 },
];
const attachAt = (segmentId, localTimeSeconds) => ({ id: "a", propInstanceId: "p", type: "attach", segmentId, localTimeSeconds });
const detachAt = (segmentId, localTimeSeconds) => ({ id: "d", propInstanceId: "p", type: "detach", segmentId, localTimeSeconds });
const events = [attachAt("s2", 0.2), detachAt("s3", 0.5)]; // attach em 1.0 s, detach em 2.4 s

test("sem prop não há estado anexado em nenhum instante", () => {
  for (const time of [0, 0.5, 2.8]) assert.equal(propStateAt(segments, [], time).attached, false);
});

test("estado inicial é desanexado e o attach no zero é entregue no início", () => {
  assert.equal(propStateAt(segments, [attachAt("s1", 0), detachAt("s3", 0.9)], 0).attached, true);
  assert.equal(propStateAt(segments, events, 0).attached, false);
});

test("attach e detach seguem o tempo global, incluindo o instante exato de cada evento", () => {
  assert.equal(propStateAt(segments, events, 0.999).attached, false);
  assert.equal(propStateAt(segments, events, 1.0).attached, true);
  assert.equal(propStateAt(segments, events, 2.399).attached, true);
  assert.equal(propStateAt(segments, events, 2.4).attached, false);
  assert.equal(propStateAt(segments, events, 2.8).attached, false);
});

test("o último evento ocorrido é informado para exibir o estado corrente", () => {
  assert.equal(propStateAt(segments, events, 0.5).lastEventId, null);
  assert.equal(propStateAt(segments, events, 1.5).lastEventId, "a");
  assert.equal(propStateAt(segments, events, 2.5).lastEventId, "d");
});

test("busca em qualquer ordem produz o mesmo estado para o mesmo instante", () => {
  const times = [0, 0.8, 1.0, 1.7, 1.9, 2.4, 2.8, 0.3, 2.0];
  const forward = times.map(time => propStateAt(segments, events, time));
  const backward = [...times].reverse().map(time => propStateAt(segments, events, time)).reverse();
  assert.deepEqual(backward, forward);
  for (const time of times) assert.deepEqual(propStateAt(segments, events, time), propStateAt(segments, events, time));
});

test("fronteira entre segmentos é determinística: attach no fim do 1º e detach no zero do 2º é recusado", () => {
  assert.throws(() => propStateAt(segments, [attachAt("s1", 0.8), detachAt("s2", 0)], 0.8), /mesmo tempo global/);
});

test("attach no zero do segmento seguinte cai exatamente na fronteira", () => {
  const boundary = [attachAt("s2", 0), detachAt("s3", 0.5)];
  assert.equal(propStateAt(segments, boundary, 0.7999).attached, false);
  assert.equal(propStateAt(segments, boundary, 0.8).attached, true);
});

test("tempo fora do intervalo é limitado ao início e ao fim da sequência", () => {
  assert.equal(propStateAt(segments, events, -1).attached, false);
  assert.equal(propStateAt(segments, events, 99).attached, false);
  assert.equal(propStateAt(segments, [attachAt("s1", 0), detachAt("s3", 0.9)], 99).attached, false);
});

test("eventos inválidos são rejeitados sem produzir estado", () => {
  assert.throws(() => propStateAt(segments, [detachAt("s1", 0.1), attachAt("s2", 0.1)], 0.5), /attach deve preceder/);
  assert.throws(() => propStateAt(segments, [attachAt("s1", 0.9), detachAt("s3", 0.1)], 0.5), /fora da duração/);
  assert.throws(() => propStateAt(segments, [attachAt("inexistente", 0), detachAt("s3", 0.1)], 0.5), /segmento/);
  assert.throws(() => propStateAt(segments, [attachAt("s1", 0)], 0.5), /attach e um detach/);
  assert.throws(() => propStateAt(segments, [attachAt("s1", 0), { ...attachAt("s2", 0.1), id: "b" }], 0.5), /attach e um detach/);
  assert.throws(() => propStateAt(segments, events, Number.NaN), /finito/);
});
