import assert from "node:assert/strict";
import { test } from "node:test";
import { canAddInstance, describeInstances, handLabel, instanceEventsSummary, needsV7Upgrade, setPropInstances } from "./prop-instances-state.js";

const ASSET = { guid: "c".repeat(32), localFileId: "1003" };
const A = { id: "00000000-0000-4000-8000-000000000001", asset: ASSET, anchor: { semanticId: "RightHand", nodePath: "R" }, fit: {}, source: { kind: "tooluse", templateId: "t", revision: "r1" } };
const B = { id: "00000000-0000-4000-8000-000000000002", asset: ASSET, anchor: { semanticId: "LeftHand", nodePath: "L" }, fit: {} };
const C = { id: "00000000-0000-4000-8000-000000000003", asset: ASSET, anchor: { semanticId: "RightHand", nodePath: "R" }, fit: {} };
const segments = [
  { id: "s1", kind: undefined, durationSeconds: 1, phase: "enter", clipIn: 0, clipOut: 1, speed: 1 },
  { id: "s2", durationSeconds: 1, phase: "execute", clipIn: 0, clipOut: 1, speed: 1 },
];
const draft = (extra = {}) => ({ schemaVersion: 5, segments, prop: A, events: [
  { id: "e1", propInstanceId: A.id, type: "attach", segmentId: "s1", clipTimeSeconds: 0.2 },
  { id: "e2", propInstanceId: A.id, type: "detach", segmentId: "s2", clipTimeSeconds: 0.5 },
], ...extra });

test("duas instâncias viram v7 com props e sem prop; eventos de instância removida saem", () => {
  const next = setPropInstances(draft(), [A, B]);
  assert.equal(next.schemaVersion, 7);
  assert.equal(next.prop, undefined);
  assert.deepEqual(next.props.map((prop) => prop.id), [A.id, B.id]);
  const back = setPropInstances(next, [B]);
  assert.equal(back.schemaVersion, 5, "uma instância volta à v5 sem deslocamento");
  assert.equal(back.prop.id, B.id);
  assert.equal(back.props, undefined);
  assert.deepEqual(back.events, [], "eventos da instância A saem com ela");
});

test("com deslocamento a volta é v6; sem instância a ação fica sem prop na v5", () => {
  const withGoto = draft({ schemaVersion: 7, props: [A, B], segments: [...segments, { id: "g", kind: "goto", phase: "execute", previewSeconds: 2, destination: { role: "target" } }] });
  delete withGoto.prop;
  assert.equal(setPropInstances(withGoto, [A]).schemaVersion, 6);
  const none = setPropInstances(draft(), []);
  assert.equal(none.prop, null);
  assert.equal(none.schemaVersion, 5);
  assert.deepEqual(none.events, []);
});

test("limite de três instâncias é aplicado e canAddInstance respeita a vaga", () => {
  assert.throws(() => setPropInstances(draft(), [A, B, C, { ...A, id: "00000000-0000-4000-8000-000000000004" }]), /até 3/);
  assert.equal(canAddInstance(draft()), true);
  assert.equal(canAddInstance(setPropInstances(draft(), [A, B, C])), false);
});

test("subir a ação para v7 só é pedido com confirmação quando a segunda instância vem de outra mão e a ação é v5/v6", () => {
  assert.equal(needsV7Upgrade(draft(), { ok: true, instance: { newInstance: true } }), true);
  assert.equal(needsV7Upgrade(draft(), { ok: true, instance: { replaceId: A.id } }), false);
  assert.equal(needsV7Upgrade(draft({ prop: null }), { ok: true, instance: { newInstance: false } }), false);
  assert.equal(needsV7Upgrade(setPropInstances(draft(), [A, B]), { ok: true, instance: { newInstance: true } }), false, "já é v7");
  assert.equal(needsV7Upgrade(draft(), { ok: false }), false);
});

test("resumo de eventos e rótulo da mão ficam em português e em ordem de tempo", () => {
  const withTransfer = draft({ schemaVersion: 7, props: [A, B], events: [
    { id: "e1", propInstanceId: A.id, type: "attach", segmentId: "s1", clipTimeSeconds: 0.2 },
    { id: "e2", propInstanceId: A.id, type: "transfer", segmentId: "s2", clipTimeSeconds: 0.1, toAnchor: { semanticId: "LeftHand", nodePath: "L" }, toFit: {} },
    { id: "e3", propInstanceId: A.id, type: "detach", segmentId: "s2", clipTimeSeconds: 0.5 },
  ] });
  delete withTransfer.prop;
  assert.equal(instanceEventsSummary(withTransfer, A), "anexa no segmento 1 · 0.200 s · passa à mão Esquerda no segmento 2 · 0.100 s · solta no segmento 2 · 0.500 s");
  assert.equal(instanceEventsSummary(withTransfer, B), "Sem eventos");
  assert.equal(handLabel("RightHand"), "Direita");
  const rows = describeInstances(withTransfer);
  assert.equal(rows.length, 2);
  assert.equal(rows[0].templateId, "t");
  assert.equal(rows[1].hand, "Esquerda");
});
