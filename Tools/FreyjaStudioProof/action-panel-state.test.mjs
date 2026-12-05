import test from "node:test";
import assert from "node:assert/strict";
import { ADD_PANELS, addOptionAvailability, groupSummary, groupsWithErrors, nextAddPanel } from "./action-panel-state.js";

const clip = (id) => ({ id, kind: "clip", phase: "execute", durationSeconds: 1, sourceAsset: { guid: "a".repeat(32), localFileId: "1" } });
const goto = (id) => ({ id, kind: "goto", phase: "execute", previewSeconds: 3, destination: { role: "target" } });
const prop = (id, semanticId = "RightHand") => ({ id, anchor: { semanticId, nodePath: "Hips/RightHand" } });
const draft = (segments = [], extra = {}) => ({ schemaVersion: 6, segments, events: [], repeat: { mode: "once", count: null, stop: null }, ...extra });

test("menu: um painel aberto por vez, escolha repetida fecha, Esc fecha", () => {
  assert.deepEqual(ADD_PANELS, ["clip", "template", "goto"]);
  assert.equal(nextAddPanel(null, "clip"), "clip");
  assert.equal(nextAddPanel("clip", "goto"), "goto");
  assert.equal(nextAddPanel("goto", "goto"), null);
  assert.equal(nextAddPanel("clip", null), null, "Esc fecha");
  assert.equal(nextAddPanel("clip", "inexistente"), null, "opção desconhecida fecha");
});

test("resumos de uma linha dos grupos", () => {
  assert.deepEqual(groupSummary(draft()), { props: "Nenhum prop", repeat: "Uma vez" });
  assert.deepEqual(groupSummary(draft([], { prop: prop("p1") })), { props: "1 prop", repeat: "Uma vez" });
  const two = draft([], { props: [prop("p1"), prop("p2", "LeftHand")], events: [{ id: "e1", propInstanceId: "p1" }], schemaVersion: 7 });
  assert.equal(groupSummary(two).props, "2 props · 1 evento");
  assert.equal(groupSummary(draft([], { events: [{}, {}] })).props, "Nenhum prop");
  assert.equal(groupSummary(draft([], { repeat: { mode: "count", count: 3 } })).repeat, "Repetir 3×");
  assert.equal(groupSummary(draft([], { repeat: { mode: "until_stop" } })).repeat, "Até o término");
});

test("grupos com erro abrem ao salvar; erro de sequência não abre grupo", () => {
  assert.deepEqual(groupsWithErrors([]), { props: false, repeat: false });
  assert.deepEqual(groupsWithErrors([{ field: "props[0].anchor", message: "x" }]), { props: true, repeat: false });
  assert.deepEqual(groupsWithErrors([{ field: "events[1]", message: "x" }]), { props: true, repeat: false });
  assert.deepEqual(groupsWithErrors([{ field: "repeat.count", message: "x" }]), { props: false, repeat: true });
  assert.deepEqual(groupsWithErrors([{ field: "segments[2]", message: "adjacent_goto" }]), { props: false, repeat: false });
});

test("ação vazia: clip e template/ir até explicados, ir até sem clip desabilitado", () => {
  const none = addOptionAvailability(null, []);
  assert.equal(none.clip.enabled, true);
  assert.equal(none.template.enabled, false);
  assert.match(none.template.reason, /Nenhum template salvo/);
  assert.equal(none.goto.enabled, false);
  assert.match(none.goto.reason, /Adicione um clip/);
  const empty = addOptionAvailability(draft([]), [{ file: "x.tooluse" }]);
  assert.equal(empty.template.enabled, true);
  assert.equal(empty.goto.enabled, false);
  assert.deepEqual(empty.goto.afterIndexes, []);
});

test("Ir até após Ir até: posições bloqueadas e razão quando não há posição", () => {
  const a = addOptionAvailability(draft([clip("c1"), goto("g1"), clip("c2")]), []);
  assert.equal(a.goto.enabled, true);
  assert.deepEqual(a.goto.afterIndexes, [-1, 2], "não se insere depois de c1 (seguido de g1) nem em g1");
  const b = addOptionAvailability(draft([clip("c1"), goto("g1")]), []);
  assert.deepEqual(b.goto.afterIndexes, [-1]);
});

test("Execução com repetição: Ir até avisa que só cabe na Entrada", () => {
  const repeated = addOptionAvailability(draft([clip("c1")], { repeat: { mode: "count", count: 3 } }), []);
  assert.equal(repeated.goto.enabled, true);
  assert.match(repeated.goto.reason, /só pode ficar na Entrada/);
});

test("versão anterior à v5 e limite de seis segmentos", () => {
  const old = addOptionAvailability(draft([clip("c1")], { schemaVersion: 4 }), []);
  assert.equal(old.goto.enabled, false);
  assert.match(old.goto.reason, /anterior à v5/);
  const full = addOptionAvailability(draft([1, 2, 3, 4, 5, 6].map((n) => clip("c" + n))), [{}]);
  assert.equal(full.clip.enabled, false);
  assert.equal(full.template.enabled, false);
  assert.equal(full.goto.enabled, false);
});
