import { test } from "node:test";
import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import { fileURLToPath } from "node:url";
import { dirname, join } from "node:path";
import {
  GotoRuleError, derivePieces, gotoLabel, gotoWarnings, hasGoto, locationIndex,
  destinationFromValue, destinationValue, locationGroups, recipeClipReference, validateDestination, validateGotoSequence,
} from "./action-goto.js";

const here = dirname(fileURLToPath(import.meta.url));
const fixture = JSON.parse(await readFile(join(here, "fixtures/locations/locations.json"), "utf8"));
const index = locationIndex(fixture);

const clip = (id, phase = "execute") => ({ id, kind: "clip", phase, clip: { guid: "a".repeat(32), localFileId: "1" }, durationSeconds: 1 });
const gotoInLoopExit = () => {};
const goto = (id, destination, phase = "execute", previewSeconds = 3) => ({ id, kind: "goto", phase, destination, previewSeconds });

function rule(fn, field, code) {
  assert.throws(fn, (error) => error instanceof GotoRuleError && (field === undefined || error.field === field) && (code === undefined || error.code === code));
}

test("destino por papel e por local, exatamente um", () => {
  assert.doesNotThrow(() => validateDestination({ role: "delivery_target" }));
  assert.doesNotThrow(() => validateDestination({ location: "pier_fishing_point" }, index));
  rule(() => validateDestination({ role: "delivery_target", location: "square_largo" }), "destination");
  rule(() => validateDestination({}), "destination");
  rule(() => validateDestination({ role: "casa" }), "destination.role");
  rule(() => validateDestination({ location: "" }), "destination.location");
});

test("local inexistente e região são recusados com motivo", () => {
  rule(() => validateDestination({ location: "village_square" }, index), "destination.location", "destination_region");
  rule(() => validateDestination({ location: "nao_existe" }, index), "destination.location", "destination_missing");
});

test("sem lista de locais a forma é checada e a existência não", () => {
  assert.doesNotThrow(() => validateDestination({ location: "qualquer" }, null));
  assert.deepEqual(gotoWarnings({ hasGotoSegments: true, locationsAvailable: false }).length, 1);
  assert.deepEqual(gotoWarnings({ hasGotoSegments: false, locationsAvailable: false }), []);
});

test("gotos adjacentes são recusados; com um clip entre eles passam", () => {
  rule(() => validateGotoSequence([clip("c1"), goto("g1", { role: "delivery_target" }), goto("g2", { role: "target" })]), "segments[2]", "adjacent_goto");
  assert.equal(validateGotoSequence([clip("c1"), goto("g1", { role: "delivery_target" }), clip("c2")]), true);
});

test("goto na Execução com until_stop ou count é recusado; na entrada não, e na saída só sem repetição", () => {
  const until = { mode: "until_stop", count: null, stop: { maxWaitSeconds: 5, onDeadline: "cut_to_exit" } };
  rule(() => validateGotoSequence([clip("c1"), goto("g1", { role: "target" })], { repeat: until }), "segments[1].phase", "goto_in_loop");
  rule(() => validateGotoSequence([clip("c1"), goto("g1", { role: "target" })], { repeat: { mode: "count", count: 2 } }), "segments[1].phase", "goto_in_loop");
  assert.equal(validateGotoSequence([goto("g1", { role: "target" }, "enter"), clip("c1")], { repeat: until }), true);
  assert.equal(validateGotoSequence([clip("c1"), goto("g1", { role: "target" }, "exit"), clip("c2", "exit")]), true);
});

test("pose exige aproximação antes na mesma ação", () => {
  rule(() => validateGotoSequence([goto("g1", { role: "pose" }), clip("c1")]), "segments[0].destination", "pose_without_approach");
  rule(() => validateGotoSequence([clip("c1"), goto("g1", { role: "pose" }), clip("c2")]), "segments[1].destination", "pose_without_approach");
  assert.equal(validateGotoSequence([clip("c0"), goto("g0", { role: "approach" }), clip("c1"), goto("g2", { role: "pose" })]), true);
});

test("previewSeconds entre 0,5 e 30 e fase válida", () => {
  rule(() => validateGotoSequence([clip("c1"), goto("g1", { role: "target" }, "execute", 0.4)]), "segments[1].previewSeconds");
  rule(() => validateGotoSequence([clip("c1"), goto("g1", { role: "target" }, "execute", 31)]), "segments[1].previewSeconds");
  rule(() => validateGotoSequence([clip("c1"), { ...goto("g1", { role: "target" }), previewSeconds: undefined }]), "segments[1].previewSeconds");
  assert.equal(validateGotoSequence([clip("c1"), goto("g1", { role: "target" }, "execute", 0.5)]), true);
  assert.equal(validateGotoSequence([clip("c1"), goto("g1", { role: "target" }, "execute", 30)]), true);
});

test("ação só com deslocamentos é recusada; campos extras também", () => {
  rule(() => validateGotoSequence([goto("g1", { role: "target" })]), "segments");
  rule(() => validateGotoSequence([clip("c1"), { ...goto("g1", { role: "target" }), clip: {} }]), "segments[1].clip");
});

test("trechos derivados: k em ordem, sem trecho para deslocamento", () => {
  const segments = [goto("g0", { role: "approach" }, "enter"), clip("c1"), clip("c2"), goto("g1", { role: "delivery_target" }), clip("c3")];
  assert.deepEqual(derivePieces(segments), [{ k: 0, segmentIds: ["c1", "c2"] }, { k: 1, segmentIds: ["c3"] }]);
  assert.deepEqual(derivePieces([clip("a"), clip("b")]), [{ k: 0, segmentIds: ["a", "b"] }]);
});

test("referência de receita: sem goto usa studio:<id>, com goto usa #k", () => {
  const id = "11111111-1111-4111-8111-111111111111";
  assert.equal(recipeClipReference(id, [clip("a")], 0), `studio:${id}`);
  assert.equal(recipeClipReference(id, [clip("a"), goto("g", { role: "target" }), clip("b")], 1), `studio:${id}#1`);
  assert.equal(hasGoto([clip("a")]), false);
  assert.equal(hasGoto([clip("a"), goto("g", { role: "target" })]), true);
});

test("rótulos da timeline", () => {
  assert.equal(gotoLabel(goto("g", { role: "delivery_target" })), "Ir até · Entrega");
  assert.equal(gotoLabel(goto("g", { location: "pier_fishing_point" }), (id) => "Cais"), "Ir até · Cais");
});

test("valores do seletor vão e voltam para o mesmo destino", () => {
  assert.equal(destinationValue({ role: "delivery_target" }), "role:delivery_target");
  assert.equal(destinationValue({ location: "pier_fishing_point" }), "location:pier_fishing_point");
  assert.deepEqual(destinationFromValue("role:pose"), { role: "pose" });
  assert.deepEqual(destinationFromValue("location:well_water"), { location: "well_water" });
  assert.throws(() => destinationFromValue("role:casa"), GotoRuleError);
  assert.throws(() => destinationFromValue(""), GotoRuleError);
});

test("locais agrupados por região com rótulos em ordem", () => {
  const groups = locationGroups(fixture);
  assert.deepEqual(groups.map((group) => group.regionId), ["beach", "home_B1", "pier", "service_church", "service_venda", "village_square", "well"]);
  const beach = groups.find((group) => group.regionId === "beach");
  assert.deepEqual(beach.items.map((item) => item.id), ["beach_center", "beach_east", "beach_west"]);
  assert.deepEqual(locationGroups(null), []);
});

test("prop anexado na entrada continua na mão durante o deslocamento e sai na saída", async () => {
  const { resolveLifecycle, lifecycleSpan } = await import("./action-lifecycle-state.js");
  const document = {
    schemaVersion: 6,
    segments: [
      { ...clip("e1", "enter"), clipIn: 0, clipOut: 1, speed: 1, transitionIn: { kind: "cut" }, durationSeconds: 1 },
      goto("g1", { role: "delivery_target" }, "execute", 2),
      { ...clip("w1", "execute"), clipIn: 0, clipOut: 1, speed: 1, transitionIn: { kind: "cut" }, durationSeconds: 1 },
      { ...clip("x1", "exit"), clipIn: 0, clipOut: 1, speed: 1, transitionIn: { kind: "cut" }, durationSeconds: 1 },
    ],
    events: [
      { id: "a1", propInstanceId: "p", type: "attach", segmentId: "e1", clipTimeSeconds: 0.5 },
      { id: "d1", propInstanceId: "p", type: "detach", segmentId: "x1", clipTimeSeconds: 0.5 },
    ],
    repeat: { mode: "once", count: null, stop: null },
  };
  assert.equal(lifecycleSpan(document).totalSeconds, 1 + 2 + 1 + 1);
  // Anexo em 0,5 s (entrada); detach em 4,5 s (início da saída = 4 s, + 0,5 s). O deslocamento vai de 1 s a 3 s.
  assert.equal(resolveLifecycle(document, 0.3).propAttached, false);
  for (const time of [0.6, 1.5, 2.9, 3.6, 4.4]) {
    assert.equal(resolveLifecycle(document, time).propAttached, true, `t=${time}`);
  }
  assert.equal(resolveLifecycle(document, 1.5).segmentId, "g1");
  assert.equal(resolveLifecycle(document, 4.6).propAttached, false);
});

test("com repetição, deslocamento na Saída também é recusado (regra espelhada na Unity)", () => {
  assert.throws(() => validateGotoSequence([clip("c1"), goto("g1", { role: "target" }, "exit"), clip("c2", "exit")], { repeat: { mode: "until_stop" } }), (error) => error.code === "goto_in_loop" || /Entrada/.test(error.message));
});
