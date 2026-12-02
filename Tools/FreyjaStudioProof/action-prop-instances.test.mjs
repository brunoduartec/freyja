import assert from "node:assert/strict";
import { test } from "node:test";
import { checkPropEvents, PropEventError, propInstanceStatesAt, propStateAt } from "./action-event-state.js";

// Três segmentos de execução: 0.8 s, 1.1 s e 0.9 s (início global 0, 0.8 e 1.9; total 2.8 s).
const segments = [
  { id: "s1", durationSeconds: 0.8, phase: "enter" },
  { id: "s2", durationSeconds: 1.1, phase: "execute" },
  { id: "s3", durationSeconds: 0.9, phase: "exit" },
];
const RIGHT = { semanticId: "RightHand", nodePath: "Ivo/Rig/RightHand" };
const LEFT = { semanticId: "LeftHand", nodePath: "Ivo/Rig/LeftHand" };
const FIT = { localPosition: [0, 0, 0], localRotation: [0, 0, 0, 1], localScale: [1, 1, 1], localPivot: [0, 0, 0] };
const FIT_LEFT = { ...FIT, localPosition: [0.1, 0, 0] };
// Duas instâncias do mesmo prefab: IDs lógicos diferentes, mesmo asset.
const ASSET = { guid: "c".repeat(32), localFileId: "1003" };
const bucketA = { id: "00000000-0000-4000-8000-000000000001", asset: ASSET, anchor: RIGHT, fit: FIT };
const bucketB = { id: "00000000-0000-4000-8000-000000000002", asset: ASSET, anchor: LEFT, fit: FIT_LEFT };
const props = [bucketA, bucketB];
const ev = (id, propInstanceId, type, segmentId, localTimeSeconds, extra = {}) => ({ id, propInstanceId, type, segmentId, localTimeSeconds, ...extra });

test("duas instâncias do mesmo prefab têm estado próprio por instante", () => {
  // Entrada: A anexa em 0.1 s e B em 0.5 s; Saída: A sai em 2.0 s e B em 2.1 s (fim da sequência em 2.8 s).
  const events = [
    ev("a1", bucketA.id, "attach", "s1", 0.1),
    ev("a2", bucketB.id, "attach", "s1", 0.5),
    ev("a3", bucketA.id, "detach", "s3", 0.1),
    ev("a4", bucketB.id, "detach", "s3", 0.2),
  ];
  checkPropEvents(segments, props, events);
  const early = propInstanceStatesAt(segments, props, events, 0.3);
  assert.equal(early.get(bucketA.id).attached, true);
  assert.equal(early.get(bucketB.id).attached, false);
  const mid = propInstanceStatesAt(segments, props, events, 1.0);
  assert.equal(mid.get(bucketA.id).attached, true);
  assert.equal(mid.get(bucketB.id).attached, true);
  assert.equal(mid.get(bucketB.id).anchor.semanticId, "LeftHand");
  const late = propInstanceStatesAt(segments, props, events, 2.05);
  assert.equal(late.get(bucketA.id).attached, false);
  assert.equal(late.get(bucketA.id).lastEventId, "a3");
  assert.equal(late.get(bucketB.id).attached, true);
});

test("busca em qualquer ordem produz o mesmo estado por instância", () => {
  const events = [ev("a1", bucketA.id, "attach", "s1", 0.1), ev("a2", bucketB.id, "attach", "s1", 0.5),
    ev("a3", bucketA.id, "detach", "s2", 0.5), ev("a4", bucketB.id, "detach", "s3", 0.2)];
  const times = [0, 0.4, 0.8, 1.0, 1.9, 2.4, 2.8, 0.2, 1.5];
  const forward = times.map((time) => propInstanceStatesAt(segments, props, events, time));
  const backward = [...times].reverse().map((time) => propInstanceStatesAt(segments, props, events, time)).reverse();
  assert.deepEqual(backward, forward);
});

test("ids de instância repetidos são recusados", () => {
  assert.throws(() => checkPropEvents(segments, [bucketA, { ...bucketB, id: bucketA.id }], []), /repetidos/);
});

test("quatro instâncias são recusadas e uma instância é o mínimo", () => {
  const four = [bucketA, bucketB, { ...bucketA, id: "00000000-0000-4000-8000-000000000003" }, { ...bucketA, id: "00000000-0000-4000-8000-000000000004" }];
  assert.throws(() => checkPropEvents(segments, four, []), /de 1 a 3/);
  assert.throws(() => checkPropEvents(segments, [], []), /de 1 a 3/);
});

test("eventos simultâneos seguem a ordem detach < transfer < attach, independente da ordem do array", () => {
  // Dentro da Execução (iteração inteira): A anexa à mão direita em 0.9 s e sai em 1.0 s; B entra na mesma mão em 1.0 s.
  // A validade só existe com o detach de A antes do attach de B no mesmo instante.
  const bRight = { ...bucketB, anchor: RIGHT };
  const events = [
    ev("a1", bucketA.id, "attach", "s2", 0.1),
    ev("a2", bucketA.id, "detach", "s2", 0.2),
    ev("b1", bRight.id, "attach", "s2", 0.2),
    ev("b2", bRight.id, "detach", "s2", 0.5),
  ];
  checkPropEvents(segments, [bucketA, bRight], events);
  checkPropEvents(segments, [bucketA, bRight], [...events].reverse());
  const states = propInstanceStatesAt(segments, [bucketA, bRight], events, 1.0);
  assert.equal(states.get(bucketA.id).attached, false);
  assert.equal(states.get(bRight.id).attached, true);
  assert.equal(states.get(bRight.id).lastEventId, "b1");
});

test("duas instâncias na mesma mão ao mesmo tempo são recusadas com motivo", () => {
  const bRight = { ...bucketB, anchor: RIGHT };
  const events = [ev("a1", bucketA.id, "attach", "s1", 0.5), ev("b1", bRight.id, "attach", "s1", 0.5),
    ev("a2", bucketA.id, "detach", "s3", 0.1), ev("b2", bRight.id, "detach", "s3", 0.2)];
  let error;
  try { checkPropEvents(segments, [bucketA, bRight], events); } catch (caught) { error = caught; }
  assert.ok(error instanceof PropEventError);
  assert.match(error.message, /mesma mão/);
  assert.equal(error.eventIndex, 1);
});

test("regra de iteração vale por instância: anexo sem detach na Execução acumularia", () => {
  const events = [ev("a1", bucketA.id, "attach", "s2", 0.1), ev("a2", bucketA.id, "detach", "s3", 0.1),
    ev("b1", bucketB.id, "attach", "s1", 0.1), ev("b2", bucketB.id, "detach", "s3", 0.2)];
  assert.throws(() => checkPropEvents(segments, props, events), /acumularia/);
});

test("uma instância sem detach na saída deixa o prop anexado e é recusada", () => {
  const events = [ev("a1", bucketA.id, "attach", "s1", 0.1), ev("b1", bucketB.id, "attach", "s1", 0.2), ev("b2", bucketB.id, "detach", "s3", 0.1)];
  assert.throws(() => checkPropEvents(segments, props, events), /attach e um detach|desanexado/);
});

test("transfer é recusado por padrão (capacidade false) e valido com a capacidade aprovada", () => {
  const transfer = ev("t1", bucketA.id, "transfer", "s2", 0.5, { toAnchor: LEFT, toFit: FIT_LEFT });
  const events = [ev("a1", bucketA.id, "attach", "s1", 0.1), transfer, ev("a2", bucketA.id, "detach", "s3", 0.1),
    ev("b1", bucketB.id, "attach", "s1", 0.5)];
  // B entra na mão esquerda no mesmo instante em que A não está nela: só B precisa de ausência de conflito.
  const withoutB = events.filter((event) => event.propInstanceId !== bucketB.id);
  assert.throws(() => checkPropEvents(segments, [bucketA], withoutB), (error) => error.eventIndex === 1 && /capacidade transfer/.test(error.message));
  checkPropEvents(segments, [bucketA], withoutB, { transferEnabled: true });
  const states = propInstanceStatesAt(segments, [bucketA], withoutB, 1.5);
  assert.equal(states.get(bucketA.id).anchor.semanticId, "LeftHand");
  assert.equal(states.get(bucketA.id).attached, true);
});

test("transfer inválido: instância não anexada, mesma mão, destino sem ajuste ou mesmo instante do attach", () => {
  const opts = { transferEnabled: true };
  const notAttached = [ev("t1", bucketA.id, "transfer", "s2", 0.1, { toAnchor: LEFT, toFit: FIT_LEFT }), ev("a1", bucketA.id, "attach", "s2", 0.5), ev("a2", bucketA.id, "detach", "s3", 0.1)];
  assert.throws(() => checkPropEvents(segments, [bucketA], notAttached, opts), /exige a instância anexada/);
  const sameHand = [ev("a1", bucketA.id, "attach", "s1", 0.1), ev("t1", bucketA.id, "transfer", "s2", 0.1, { toAnchor: RIGHT, toFit: FIT }), ev("a2", bucketA.id, "detach", "s3", 0.1)];
  assert.throws(() => checkPropEvents(segments, [bucketA], sameHand, opts), /outra mão/);
  const noFit = [ev("a1", bucketA.id, "attach", "s1", 0.1), ev("t1", bucketA.id, "transfer", "s2", 0.1, { toAnchor: LEFT }), ev("a2", bucketA.id, "detach", "s3", 0.1)];
  assert.throws(() => checkPropEvents(segments, [bucketA], noFit, opts), /ajuste de destino/);
  const sameInstant = [ev("a1", bucketA.id, "attach", "s1", 0.5), ev("t1", bucketA.id, "transfer", "s1", 0.5, { toAnchor: LEFT, toFit: FIT_LEFT }), ev("a2", bucketA.id, "detach", "s3", 0.1)];
  assert.throws(() => checkPropEvents(segments, [bucketA], sameInstant, opts), /mesmo instante/);
});

test("transfer na Execução exige repetição única", () => {
  const events = [ev("a1", bucketA.id, "attach", "s1", 0.1), ev("t1", bucketA.id, "transfer", "s2", 0.5, { toAnchor: LEFT, toFit: FIT_LEFT }), ev("a2", bucketA.id, "detach", "s3", 0.1)];
  assert.throws(() => checkPropEvents(segments, [bucketA], events, { transferEnabled: true, repeatOnce: false }), /repetição única/);
  checkPropEvents(segments, [bucketA], events, { transferEnabled: true, repeatOnce: true });
});

test("regressão: propStateAt (v1–v6, um prop) segue igual", () => {
  const single = [ev("a", bucketA.id, "attach", "s1", 0.2), ev("d", bucketA.id, "detach", "s3", 0.5)];
  const { attached } = propStateAt(segments, single.map(({ propInstanceId, ...rest }) => rest), 1.5);
  assert.equal(attached, true);
});
