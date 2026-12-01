import assert from "node:assert/strict";
import { test } from "node:test";
import {
  MIN_TRIM_SECONDS, clipTimeToEffective, effectiveDuration, effectiveToClipTime, eventInCrossfadeWindow,
  layoutSequence, normalizeTimingDocument, sequenceTotalSeconds, validateSegmentTiming,
} from "./action-timing-state.js";

const close = (actual, expected, message) => assert.ok(Math.abs(actual - expected) < 1e-9, `${message}: ${actual} != ${expected}`);
const seg = (over = {}) => ({ id: "a", clipIn: 0, clipOut: 2, speed: 1, ...over });

test("duração efetiva é (out − in) / speed", () => {
  close(effectiveDuration(seg({ clipIn: 0.2, clipOut: 1.3, speed: 1 })), 1.1, "trecho sem velocidade");
  close(effectiveDuration(seg({ clipIn: 0, clipOut: 2, speed: 2 })), 1, "dobro de velocidade");
  close(effectiveDuration(seg({ clipIn: 0.5, clipOut: 2.5, speed: 0.5 })), 4, "metade de velocidade");
});

test("conversão efetivo ↔ clip é inversa e respeita o trecho", () => {
  const s = seg({ clipIn: 0.4, clipOut: 1.4, speed: 2 });
  close(effectiveToClipTime(s, 0), 0.4, "início do trecho");
  close(effectiveToClipTime(s, 0.25), 0.9, "meio em tempo do clip");
  close(clipTimeToEffective(s, 0.9), 0.25, "volta ao tempo efetivo");
  close(clipTimeToEffective(s, 0.4), 0, "início exato do trecho");
  close(clipTimeToEffective(s, 1.4), 0.5, "fim exato do trecho");
});

test("evento fora do trecho é recusado com diagnóstico, nunca descartado", () => {
  const s = seg({ clipIn: 0.4, clipOut: 1.4 });
  assert.throws(() => clipTimeToEffective(s, 0.2), /fora do trecho/);
  assert.throws(() => clipTimeToEffective(s, 1.6), /fora do trecho/);
});

test("velocidade fora de 0,25–4 é recusada", () => {
  assert.throws(() => validateSegmentTiming(seg({ speed: 0.2 })), /Velocidade/);
  assert.throws(() => validateSegmentTiming(seg({ speed: 4.5 })), /Velocidade/);
  assert.throws(() => validateSegmentTiming(seg({ speed: Number.NaN })), /Velocidade/);
  validateSegmentTiming(seg({ speed: 0.25 }));
  validateSegmentTiming(seg({ speed: 4 }));
});

test("in ≥ out e trecho menor que um quadro são recusados", () => {
  assert.throws(() => validateSegmentTiming(seg({ clipIn: 1, clipOut: 1 })), /menor que o fim/);
  assert.throws(() => validateSegmentTiming(seg({ clipIn: 1, clipOut: 0.5 })), /menor que o fim/);
  assert.throws(() => validateSegmentTiming(seg({ clipIn: 1, clipOut: 1 + MIN_TRIM_SECONDS / 2 })), /quadro/);
  validateSegmentTiming(seg({ clipIn: 1, clipOut: 1 + MIN_TRIM_SECONDS }));
});

test("trecho que passa da duração do clip é recusado", () => {
  assert.throws(() => validateSegmentTiming(seg({ clipOut: 2.5 }), 2), /passa da duração/);
  validateSegmentTiming(seg({ clipOut: 2 }), 2);
});

test("transição: corte seco por padrão; crossfade exige duração positiva", () => {
  validateSegmentTiming(seg());
  validateSegmentTiming(seg({ transitionIn: { kind: "cut" } }));
  validateSegmentTiming(seg({ transitionIn: { kind: "crossfade", durationSeconds: 0.2 } }));
  assert.throws(() => validateSegmentTiming(seg({ transitionIn: { kind: "crossfade", durationSeconds: 0 } })), /positiva/);
  assert.throws(() => validateSegmentTiming(seg({ transitionIn: { kind: "fade" } })), /cut ou crossfade/);
});

test("normalização v5: durationSeconds efetivo e localTimeSeconds a partir de clipTimeSeconds", () => {
  const doc = {
    schemaVersion: 5,
    segments: [
      { id: "a", durationSeconds: 99, clipIn: 0, clipOut: 2, speed: 1, phase: "execute" },
      { id: "b", durationSeconds: 99, clipIn: 0.5, clipOut: 2.5, speed: 2, phase: "execute" },
    ],
    events: [{ id: "e1", segmentId: "b", clipTimeSeconds: 1.5, type: "attach" }],
  };
  const out = normalizeTimingDocument(doc);
  close(out.segments[0].durationSeconds, 2, "segmento a");
  close(out.segments[1].durationSeconds, 1, "segmento b");
  close(out.events[0].localTimeSeconds, 0.5, "evento: (1,5 − 0,5) / 2");
  assert.equal(doc.segments[0].durationSeconds, 99, "documento de entrada não é alterado");
});

test("v1–v4 passam sem conversão", () => {
  const v4 = { schemaVersion: 4, segments: [{ id: "a", durationSeconds: 3 }], events: [{ id: "e", segmentId: "a", localTimeSeconds: 1 }] };
  assert.equal(normalizeTimingDocument(v4), v4);
});

test("sobreposição de crossfade: total desconta d e a fronteira lógica é o meio da janela", () => {
  const segments = [
    { id: "a", durationSeconds: 2, transitionIn: { kind: "cut" } },
    { id: "b", durationSeconds: 3, transitionIn: { kind: "crossfade", durationSeconds: 0.4 } },
    { id: "c", durationSeconds: 1, transitionIn: { kind: "cut" } },
  ];
  const layout = layoutSequence(segments);
  close(layout.starts[1], 1.6, "início de b antecipado em d");
  close(layout.starts[2], 4.6, "início de c após b");
  close(layout.totalSeconds, 5.6, "total = 6 − 0,4");
  close(sequenceTotalSeconds(segments), 5.6, "total direto");
  close(layout.windows[0].boundary, 1.8, "fronteira no meio da janela [1,6; 2,0]");
});

test("crossfade maior que metade de um dos segmentos é recusado", () => {
  const segments = [
    { id: "a", durationSeconds: 1, transitionIn: { kind: "cut" } },
    { id: "b", durationSeconds: 3, transitionIn: { kind: "crossfade", durationSeconds: 0.6 } },
  ];
  assert.throws(() => layoutSequence(segments), /metade/);
});

test("crossfade no primeiro segmento é recusado", () => {
  assert.throws(() => layoutSequence([{ id: "a", durationSeconds: 2, transitionIn: { kind: "crossfade", durationSeconds: 0.2 } }]), /primeiro segmento/);
});

test("evento dentro da janela de crossfade é detectado", () => {
  const layout = layoutSequence([
    { id: "a", durationSeconds: 2, transitionIn: { kind: "cut" } },
    { id: "b", durationSeconds: 3, transitionIn: { kind: "crossfade", durationSeconds: 0.4 } },
  ]);
  assert.equal(eventInCrossfadeWindow(layout, 1.7), true);
  assert.equal(eventInCrossfadeWindow(layout, 1.0), false);
  assert.equal(eventInCrossfadeWindow(layout, 2.5), false);
});
