import assert from "node:assert/strict";
import test from "node:test";
import {
  boneLocalToTemplate,
  catalogHandScale,
  clipLoopAllowed,
  createTemplateSource,
  handScaleOf,
  keepTemplateSource,
  planTemplateAddition,
  templateSourceStatus,
  templateToFit,
} from "./template-fit.js";

// Vetores compartilhados com o teste Edit Mode em C# (T004): mesmos números, mesmos resultados.
// handScale = escala relativa do osso da mão em rigs Mixamo (~100 em relação ao personagem).
const RIGHT = {
  localPosition: [0.5, 0.2, -0.1],
  localRotation: [0, 0, 0, 1],
  localScale: [1, 1, 1],
  localPivot: [0.05, -0.1, 0.2],
};

test("mão direita: posição e escala divididas pela escala do osso, pivô intacto", () => {
  const fit = templateToFit(RIGHT, 100);
  assert.deepEqual(fit.localPosition, [0.005, 0.002, -0.001]);
  assert.deepEqual(fit.localScale, [0.01, 0.01, 0.01]);
  assert.deepEqual(fit.localRotation, [0, 0, 0, 1]);
  assert.deepEqual(fit.localPivot, [0.05, -0.1, 0.2]);
});

test("mão esquerda usa a mesma conversão (a mão só muda o osso alvo)", () => {
  const left = { ...RIGHT, localRotation: [0.1, 0.2, 0.3, 0.9273618495495703] };
  const fit = templateToFit(left, 100);
  assert.deepEqual(fit.localPosition, [0.005, 0.002, -0.001]);
  assert.deepEqual(fit.localRotation, [0.1, 0.2, 0.3, 0.9273618495495703]);
});

test("escala não uniforme é preservada eixo a eixo", () => {
  const fit = templateToFit({ ...RIGHT, localScale: [2, 1.5, 0.5] }, 50);
  assert.deepEqual(fit.localScale, [0.04, 0.03, 0.01]);
});

test("pivô nunca é dividido pela escala da mão", () => {
  const fit = templateToFit({ ...RIGHT, localPivot: [0, 0.002709, 0.176409] }, 100);
  assert.deepEqual(fit.localPivot, [0, 0.002709, 0.176409]);
});

test("escala de osso inválida cai para 1 (sem divisão por zero)", () => {
  const fit = templateToFit(RIGHT, 0);
  assert.deepEqual(fit.localPosition, [0.5, 0.2, -0.1]);
  assert.deepEqual(fit.localScale, [1, 1, 1]);
});

test("ida e volta template → fit → template é identidade", () => {
  const back = boneLocalToTemplate(templateToFit(RIGHT, 100), 100);
  const round = (value) => Math.round(value * 1e9) / 1e9;
  assert.deepEqual(back.localPosition.map(round), RIGHT.localPosition);
  assert.deepEqual(back.localScale.map(round), RIGHT.localScale);
  assert.deepEqual(back.localPivot, RIGHT.localPivot);
});

test("clip em loop só é aceito na fase Execução", () => {
  assert.equal(clipLoopAllowed(false, "enter"), true);
  assert.equal(clipLoopAllowed(false, "exit"), true);
  assert.equal(clipLoopAllowed(true, "execute"), true);
  assert.equal(clipLoopAllowed(true, "enter"), false);
  assert.equal(clipLoopAllowed(true, "exit"), false);
  assert.equal(clipLoopAllowed(true, undefined), false);
});

test("origem do template: cópia com kind, templateId e revision", () => {
  const template = { id: "11111111-2222-4333-8444-555555555555", revision: "rev-1" };
  assert.deepEqual(createTemplateSource(template), { kind: "tooluse", templateId: template.id, revision: "rev-1" });
});

test("estado da origem: atual, mudou ou sumiu", () => {
  const source = { kind: "tooluse", templateId: "t1", revision: "rev-1" };
  assert.equal(templateSourceStatus(source, { id: "t1", revision: "rev-1" }), "current");
  assert.equal(templateSourceStatus(source, { id: "t1", revision: "rev-2" }), "changed");
  assert.equal(templateSourceStatus(source, null), "missing");
  assert.equal(templateSourceStatus(null, null), "none");
});

// Spec 129 (T005): planejamento puro de "Adicionar template" na aba Ação.
const TEMPLATE = {
  id: "11111111-2222-4333-8444-555555555555",
  revision: "ef2e9686-afe3-4a65-9abc-cbb4c3f5e5c1",
  animation: { guid: "a".repeat(32), localFileId: "7400000" },
  prop: { guid: "b".repeat(32), localFileId: "2304344848807131956" },
  hand: "RightHand",
  localPosition: [0.5, 0.2, -0.1],
  localRotation: [0, 0, 0, 1],
  localScale: [1, 1, 1],
  localPivot: [0.05, -0.1, 0.2],
};
const CLIP = { id: `${"a".repeat(32)}:7400000`, loop: false, bones: [{ semanticId: "RightHand", nodePath: "Ivo/Rig/RightHand" }] };
const PROP_SAME = { id: "p1", asset: { guid: "b".repeat(32), localFileId: "2304344848807131956" } };
const PROP_OTHER = { id: "p2", asset: { guid: "c".repeat(32), localFileId: "1" }, anchor: { semanticId: "RightHand", nodePath: "Ivo/Rig/RightHand" } };
const PROP_LEFT = { id: "p3", asset: { guid: "d".repeat(32), localFileId: "2" }, anchor: { semanticId: "LeftHand", nodePath: "Ivo/Rig/LeftHand" } };

test("clip e prop: segmento com origem, prop com ajuste convertido, mão e nodePath do clip", () => {
  const plan = planTemplateAddition({ template: TEMPLATE, animation: CLIP, draftProp: null, mode: "clip-prop", phase: "enter", handScale: 100 });
  assert.equal(plan.ok, true);
  assert.deepEqual(plan.source, { kind: "tooluse", templateId: TEMPLATE.id, revision: TEMPLATE.revision });
  assert.deepEqual(plan.clip, { phase: "enter" });
  assert.deepEqual(plan.prop.fit, templateToFit(TEMPLATE, 100));
  assert.deepEqual(plan.prop.anchor, { semanticId: "RightHand", nodePath: "Ivo/Rig/RightHand" });
  assert.deepEqual(plan.prop.asset, TEMPLATE.prop);
  assert.deepEqual(plan.prop.source, plan.source);
});

test("clip em loop é recusado fora da Execução com motivo, e aceito na Execução", () => {
  const loop = { ...CLIP, loop: true };
  const refused = planTemplateAddition({ template: TEMPLATE, animation: loop, draftProp: null, mode: "clip-prop", phase: "exit", handScale: 100 });
  assert.equal(refused.ok, false);
  assert.match(refused.message, /Execução/);
  assert.equal(refused.offerClipOnly, undefined);
  const accepted = planTemplateAddition({ template: TEMPLATE, animation: loop, draftProp: null, mode: "clip-prop", phase: "execute", handScale: 100 });
  assert.equal(accepted.ok, true);
});

test("prop diferente na mesma mão é recusado e oferece só o clip", () => {
  const refused = planTemplateAddition({ template: TEMPLATE, animation: CLIP, draftProp: PROP_OTHER, mode: "clip-prop", phase: "enter", handScale: 100 });
  assert.equal(refused.ok, false);
  assert.equal(refused.offerClipOnly, true);
  assert.match(refused.message, /mão direita/);
  const clipOnly = planTemplateAddition({ template: TEMPLATE, animation: CLIP, draftProp: PROP_OTHER, mode: "clip", phase: "enter", handScale: 100 });
  assert.equal(clipOnly.ok, true);
  assert.equal(clipOnly.prop, null);
});

// Spec 119: até 3 instâncias, uma por mão; template de outra mão entra como nova instância.
test("prop de outra mão entra como nova instância e a ação aponta para ela", () => {
  const leftTemplate = { ...TEMPLATE, hand: "LeftHand" };
  const bothHands = { ...CLIP, bones: [...CLIP.bones, { semanticId: "LeftHand", nodePath: "Ivo/Rig/LeftHand" }] };
  const plan = planTemplateAddition({ template: leftTemplate, animation: bothHands, draftProps: [PROP_OTHER], mode: "clip-prop", phase: "execute", handScale: 100 });
  assert.equal(plan.ok, true);
  assert.deepEqual(plan.instance, { newInstance: true });
  assert.equal(plan.prop.anchor.semanticId, "LeftHand");
});

test("mesma mão com o mesmo prop reaproveita a instância (atualiza o ajuste, mesmo ID)", () => {
  const sameProp = { id: "p5", asset: TEMPLATE.prop, anchor: { semanticId: "RightHand", nodePath: "Ivo/Rig/RightHand" } };
  const replaced = planTemplateAddition({ template: TEMPLATE, animation: CLIP, draftProps: [sameProp, PROP_LEFT], mode: "prop", phase: null, handScale: 100 });
  assert.equal(replaced.ok, true);
  assert.deepEqual(replaced.instance, { replaceId: "p5" });
});

test("a quarta instância é recusada com oferta de só o clip", () => {
  const full = [PROP_OTHER, { ...PROP_OTHER, id: "p4" }, { ...PROP_OTHER, id: "p6" }];
  const refused = planTemplateAddition({ template: { ...TEMPLATE, hand: "LeftHand" }, animation: CLIP, draftProps: full, mode: "clip-prop", phase: "execute", handScale: 100 });
  assert.equal(refused.ok, false);
  assert.equal(refused.offerClipOnly, true);
  assert.match(refused.message, /3 props/);
});

test("prop igual ao já existente é reaproveitado", () => {
  const plan = planTemplateAddition({ template: TEMPLATE, animation: CLIP, draftProp: PROP_SAME, mode: "clip-prop", phase: "enter", handScale: 100 });
  assert.equal(plan.ok, true);
});

test("só o prop: sem segmento, com ajuste e origem", () => {
  const plan = planTemplateAddition({ template: TEMPLATE, animation: CLIP, draftProp: null, mode: "prop", phase: null, handScale: 100 });
  assert.equal(plan.ok, true);
  assert.equal(plan.clip, null);
  assert.deepEqual(plan.prop.source, plan.source);
});

test("mão sem osso no clip é recusada com motivo", () => {
  const noHand = { ...CLIP, bones: [{ semanticId: "LeftHand", nodePath: "Ivo/Rig/LeftHand" }] };
  const refused = planTemplateAddition({ template: TEMPLATE, animation: noHand, draftProp: null, mode: "clip-prop", phase: "enter", handScale: 100 });
  assert.equal(refused.ok, false);
  assert.match(refused.message, /mão/);
});

test("escala da mão medida pela razão de escala mundial do osso e do corpo", () => {
  assert.equal(handScaleOf(100, 1), 100);
  assert.equal(handScaleOf(50, 0), 50);
  assert.equal(handScaleOf(0.01, 0.01), 1);
});

// Spec 129 (T006): "Atualizar" e "Manter" mudam só o que o autor escolheu.
test("manter registra a revisão atual sem mexer no ajuste copiado", () => {
  const source = { kind: "tooluse", templateId: TEMPLATE.id, revision: "rev-antiga" };
  const kept = keepTemplateSource(source, { id: TEMPLATE.id, revision: "rev-nova" });
  assert.deepEqual(kept, { kind: "tooluse", templateId: TEMPLATE.id, revision: "rev-nova" });
  assert.equal(templateSourceStatus(kept, { id: TEMPLATE.id, revision: "rev-nova" }), "current");
  assert.notEqual(kept, source, "não altera o objeto original");
});

test("atualizar usa o plano novo do template: ajuste e origem da revisão nova", () => {
  const updated = { ...TEMPLATE, revision: "rev-nova", localPosition: [0.1, 0.2, 0.3] };
  const plan = planTemplateAddition({ template: updated, animation: CLIP, draftProp: PROP_SAME, mode: "prop", phase: null, handScale: 100 });
  assert.equal(plan.ok, true);
  assert.deepEqual(plan.prop.fit.localPosition, [0.001, 0.002, 0.003]);
  assert.equal(plan.source.revision, "rev-nova");
});

// Spec 129 (T007): escala exportada pelo catálogo do Unity por modelo.
test("escala da mão vem do modelo do catálogo, por mão; ausente vira null", () => {
  const items = [
    { type: "model", status: "ready", guid: "g1", localFileId: "1", handScale: 100.000015, leftHandScale: 100 },
    { type: "model", status: "ready", guid: "g2", localFileId: "1" },
    { type: "animation", status: "ready", guid: "g1", localFileId: "1", handScale: 5 },
  ];
  assert.equal(catalogHandScale(items, { guid: "g1", localFileId: "1" }, "RightHand"), 100.000015);
  assert.equal(catalogHandScale(items, { guid: "g1", localFileId: "1" }, "LeftHand"), 100);
  assert.equal(catalogHandScale(items, { guid: "g2", localFileId: "1" }, "RightHand"), null, "catálogo antigo");
  assert.equal(catalogHandScale(items, { guid: "zz", localFileId: "1" }, "RightHand"), null);
});
