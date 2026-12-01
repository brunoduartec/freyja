import assert from "node:assert/strict";
import test from "node:test";
import {
  boneLocalToTemplate,
  clipLoopAllowed,
  createTemplateSource,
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
