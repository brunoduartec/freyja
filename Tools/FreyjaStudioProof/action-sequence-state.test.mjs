import test from "node:test";
import assert from "node:assert/strict";
import {
  addSequenceSegment,
  createSequenceSegment,
  mapSequenceTime,
  moveSequenceSegment,
  phaseAfterMove,
  removeSequenceSegment,
  sequenceDuration,
} from "./action-sequence-state.js";

const clip = (name, durationSeconds = 1) => ({
  id: name,
  name,
  status: "ready",
  durationSeconds,
  loop: false,
  sourceAsset: { guid: `guid-${name}`, localFileId: `file-${name}` },
});

const segment = (id, durationSeconds = 1) => createSequenceSegment(clip(id, durationSeconds), id);

test("creates a stable full-clip once segment", () => {
  assert.deepEqual(createSequenceSegment(clip("a", 1.25), "segment-a"), {
    id: "segment-a",
    clip: { guid: "guid-a", localFileId: "file-a" },
    durationSeconds: 1.25,
    playback: "once",
    speed: 1,
  });
});

test("adds up to three clips with unique segment ids", () => {
  let segments = [];
  segments = addSequenceSegment(segments, clip("a"), "segment-a");
  segments = addSequenceSegment(segments, clip("b"), "segment-b");
  segments = addSequenceSegment(segments, clip("c"), "segment-c");
  assert.deepEqual(segments.map((item) => item.id), ["segment-a", "segment-b", "segment-c"]);
  assert.throws(() => addSequenceSegment(segments, clip("d"), "segment-d"), /três/);
  assert.throws(() => addSequenceSegment(segments.slice(0, 2), clip("d"), "segment-a"), /único/);
});

test("rejects unprepared, looping, or invalid clips", () => {
  assert.throws(() => createSequenceSegment({ ...clip("a"), status: "not-prepared" }, "a"), /preparado/);
  assert.throws(() => createSequenceSegment({ ...clip("a"), loop: true }, "a"), /loop/);
  assert.throws(() => createSequenceSegment({ ...clip("a"), durationSeconds: 0 }, "a"), /duração/);
  assert.throws(() => createSequenceSegment({ ...clip("a"), sourceAsset: null }, "a"), /identidade/);
});

test("move por índice alvo reordena sem mudar identidades e recusa índice fora da lista", () => {
  const segments = [segment("a"), segment("b"), segment("c")];
  assert.deepEqual(moveSequenceSegment(segments, "c", 0).map((item) => item.id), ["c", "a", "b"]);
  assert.deepEqual(moveSequenceSegment(segments, "a", 2).map((item) => item.id), ["b", "c", "a"]);
  assert.deepEqual(moveSequenceSegment(segments, "b", 1), segments);
  assert.equal(moveSequenceSegment(segments, "a", 2)[2], segments[0], "mesmo objeto de segmento");
  assert.throws(() => moveSequenceSegment(segments, "a", 3), RangeError);
  assert.throws(() => moveSequenceSegment(segments, "a", -1), RangeError);
  assert.throws(() => moveSequenceSegment(segments, "a", 1.5), TypeError);
  assert.throws(() => moveSequenceSegment(segments, "zz", 0), RangeError);
});

test("arrastar e teclado chegam à mesma sequência pela mesma operação", () => {
  const segments = [segment("a"), segment("b"), segment("c"), segment("d")];
  const byKeyboard = [1, 2].reduce((current, step) => moveSequenceSegment(current, "a", step), segments);
  const byDrag = moveSequenceSegment(segments, "a", 2);
  assert.deepEqual(byKeyboard, byDrag);
});

const phasedList = () => [
  { ...segment("e1"), phase: "enter" },
  { ...segment("x1"), phase: "execute" },
  { ...segment("x2"), phase: "execute" },
  { ...segment("o1"), phase: "exit" },
];
const phasesOf = (segments) => segments.map((item) => `${item.id}:${item.phase}`);

test("spec 151: a fase segue a posição nas três regiões (antes, entre e depois dos clips de Execução)", () => {
  const phased = phasedList();
  assert.deepEqual(phasesOf(moveSequenceSegment(phased, "x2", 0)), ["x2:enter", "e1:enter", "x1:execute", "o1:exit"]);
  assert.deepEqual(phasesOf(moveSequenceSegment(phased, "e1", 3)), ["x1:execute", "x2:execute", "o1:exit", "e1:exit"]);
  assert.deepEqual(phasesOf(moveSequenceSegment(phased, "e1", 1)), ["x1:execute", "e1:execute", "x2:execute", "o1:exit"]);
  assert.deepEqual(phasesOf(moveSequenceSegment(phased, "o1", 0)), ["o1:enter", "e1:enter", "x1:execute", "x2:execute"]);
  assert.deepEqual(phasesOf(moveSequenceSegment(phased, "x2", 1)), ["e1:enter", "x2:execute", "x1:execute", "o1:exit"]);
});

test("spec 151: subir e descer o quanto quiser: um passo por vez atravessa as fases até as pontas", () => {
  let list = [
    { ...segment("x1"), phase: "execute" },
    { ...segment("x2"), phase: "execute" },
    { ...segment("idle"), phase: "execute" },
  ];
  list = moveSequenceSegment(list, "idle", 1);
  assert.equal(list[1].phase, "execute");
  list = moveSequenceSegment(list, "idle", 0);
  assert.deepEqual(phasesOf(list), ["idle:enter", "x1:execute", "x2:execute"]);
  list = moveSequenceSegment(list, "idle", 1);
  assert.equal(list[1].phase, "execute", "voltar para o meio devolve Execução");
  list = moveSequenceSegment(list, "idle", 2);
  assert.deepEqual(phasesOf(list), ["x1:execute", "x2:execute", "idle:exit"]);
});

test("spec 151: o segmento só ganha cópia quando a fase muda; sem mudança mantém o mesmo objeto", () => {
  const phased = phasedList();
  const same = moveSequenceSegment(phased, "x2", 1);
  assert.equal(same[1], phased[2], "mesma fase: mesmo objeto");
  const changed = moveSequenceSegment(phased, "x2", 0);
  assert.notEqual(changed[0], phased[2]);
  assert.equal(phased[2].phase, "execute", "a lista original não é alterada");
});

test("spec 151: o único clip em Execução mantém a fase e não cruza Entrada/Saída", () => {
  const sole = [
    { ...segment("e1"), phase: "enter" },
    { ...segment("x1"), phase: "execute" },
    { ...segment("o1"), phase: "exit" },
  ];
  assert.throws(() => moveSequenceSegment(sole, "x1", 0), /único clip em Execução/);
  assert.throws(() => moveSequenceSegment(sole, "x1", 2), /único clip em Execução/);
  assert.equal(phaseAfterMove(sole, "x1", 0).refused !== null, true);
  const onlyOne = [{ ...segment("x1"), phase: "execute" }];
  assert.deepEqual(phasesOf(moveSequenceSegment(onlyOne, "x1", 0)), ["x1:execute"]);
});

test("spec 151: clip em loop só fica em Execução; fora dela a recusa explica a razão e nada muda", () => {
  const phased = phasedList();
  const isLoop = (item) => item.id === "x2";
  assert.throws(() => moveSequenceSegment(phased, "x2", 0, { isLoop }), /loop só é aceita na fase Execução.*Entrada/);
  assert.throws(() => moveSequenceSegment(phased, "x2", 3, { isLoop }), /loop só é aceita na fase Execução.*Saída/);
  assert.deepEqual(phasesOf(moveSequenceSegment(phased, "x2", 1, { isLoop })), ["e1:enter", "x2:execute", "x1:execute", "o1:exit"]);
  assert.equal(phaseAfterMove(phased, "x2", 0, { isLoop }).refused.includes("loop"), true);
  assert.deepEqual(phasesOf(phased), ["e1:enter", "x1:execute", "x2:execute", "o1:exit"]);
});

test("spec 151: phaseAfterMove informa a fase de destino sem mexer na lista e v1–v3 seguem sem fases", () => {
  const phased = phasedList();
  assert.deepEqual(phaseAfterMove(phased, "x2", 0), { phase: "enter", changed: true, refused: null });
  assert.deepEqual(phaseAfterMove(phased, "x2", 2), { phase: "execute", changed: false, refused: null });
  const legacy = [segment("a"), segment("b"), segment("c")];
  assert.deepEqual(phaseAfterMove(legacy, "a", 2), { phase: undefined, changed: false, refused: null });
  assert.deepEqual(moveSequenceSegment(legacy, "a", 2).map((item) => item.id), ["b", "c", "a"]);
});

test("removes only the selected segment", () => {
  const segments = [segment("a"), segment("b"), segment("c")];
  assert.deepEqual(removeSequenceSegment(segments, "b").map((item) => item.id), ["a", "c"]);
  assert.deepEqual(segments.map((item) => item.id), ["a", "b", "c"]);
});

test("maps absolute time to local time and accumulates duration", () => {
  const segments = [segment("a", 0.8), segment("b", 1.1), segment("c", 0.9)];
  assert.ok(Math.abs(sequenceDuration(segments) - 2.8) < 1e-12);
  const start = mapSequenceTime(segments, 0);
  assert.deepEqual({ ...start, totalDuration: 2.8 }, { index: 0, segmentId: "a", localTime: 0, totalDuration: 2.8 });
  const middle = mapSequenceTime(segments, 0.4);
  assert.deepEqual({ ...middle, totalDuration: 2.8 }, { index: 0, segmentId: "a", localTime: 0.4, totalDuration: 2.8 });
  const second = mapSequenceTime(segments, 1);
  assert.equal(second.index, 1);
  assert.equal(second.segmentId, "b");
  assert.ok(Math.abs(second.localTime - 0.2) < 1e-12);
  assert.ok(Math.abs(second.totalDuration - 2.8) < 1e-12);
});

test("chooses the next segment exactly at each boundary", () => {
  const segments = [segment("a", 1), segment("b", 2), segment("c", 3)];
  assert.deepEqual(mapSequenceTime(segments, 1), { index: 1, segmentId: "b", localTime: 0, totalDuration: 6 });
  assert.deepEqual(mapSequenceTime(segments, 3), { index: 2, segmentId: "c", localTime: 0, totalDuration: 6 });
});

test("pins the last segment at sequence end and clamps out-of-range seeks", () => {
  const segments = [segment("a", 1), segment("b", 2)];
  assert.deepEqual(mapSequenceTime(segments, 3), { index: 1, segmentId: "b", localTime: 2, totalDuration: 3 });
  assert.deepEqual(mapSequenceTime(segments, 10), { index: 1, segmentId: "b", localTime: 2, totalDuration: 3 });
  assert.deepEqual(mapSequenceTime(segments, -1), { index: 0, segmentId: "a", localTime: 0, totalDuration: 3 });
});

test("repeated reverse seeks resolve deterministically", () => {
  const segments = [segment("a", 1), segment("b", 0.5), segment("c", 2)];
  const times = [2.8, 0.25, 1.5, 1, 0.99, 0.25];
  const first = times.map((time) => mapSequenceTime(segments, time));
  const second = times.map((time) => mapSequenceTime(segments, time));
  assert.deepEqual(second, first);
});

test("rejects empty sequences and non-finite seek values", () => {
  assert.throws(() => sequenceDuration([]), /segmento/);
  assert.throws(() => mapSequenceTime([segment("a")], Number.NaN), /tempo/);
});
