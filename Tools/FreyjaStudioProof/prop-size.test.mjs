import assert from "node:assert/strict";
import test from "node:test";
import { clampTemplateScale, maxTemplateScale, propDiagonalMeters, propSizeReport } from "./prop-size.js";

// Dimensões reais do catálogo da 120 (preparedDimensionsMeters) e altura do Ivo.
const rod = [0.48632824420928955, 0.2248077392578125, 0.7500002384185791];
const bucket = [0.14861299097537994, 0.14167024195194244, 0.19843006134033203];
const ivo = 1.769998550415039;

test("limite da vara e do balde pela diagonal da caixa", () => {
  assert.ok(Math.abs(propDiagonalMeters(rod) - 0.9216) < 1e-3);
  assert.ok(Math.abs(maxTemplateScale(rod, ivo) - 1.92) < 0.01);
  assert.ok(Math.abs(maxTemplateScale(bucket, ivo) - 6.2) < 0.05);
});

test("sem dimensões ou altura não há limite", () => {
  assert.equal(maxTemplateScale([], ivo), Infinity);
  assert.equal(maxTemplateScale(undefined, ivo), Infinity);
  assert.equal(maxTemplateScale(rod, 0), Infinity);
});

test("trava a escala no limite e mantém abaixo dele", () => {
  const max = maxTemplateScale(rod, ivo);
  assert.deepEqual(clampTemplateScale([1.2, 1.2, 1.2], max), [1.2, 1.2, 1.2]);
  assert.deepEqual(clampTemplateScale([5, 5, 5], max), [max, max, max]);
  assert.deepEqual(clampTemplateScale([1, 3, 1], Infinity), [3, 3, 3]);
});

test("tamanho no limite é 100% da altura", () => {
  const report = propSizeReport(rod, maxTemplateScale(rod, ivo), ivo);
  assert.ok(Math.abs(report.meters - ivo) < 1e-9);
  assert.ok(Math.abs(report.percent - 100) < 1e-9);
});
