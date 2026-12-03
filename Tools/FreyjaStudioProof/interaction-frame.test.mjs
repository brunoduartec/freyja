// Referencial de interação (spec 133, T003a): convenção do projeto, espelho em X (igual a attachment-transform.js).
import { test } from "node:test";
import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import { fileURLToPath } from "node:url";
import * as frame from "./interaction-frame.js";
import * as profile from "./interaction-profile.js";
import { unityPositionToPreview, unityQuaternionToPreview } from "./attachment-transform.js";

const IDENTITY = [0, 0, 0, 1];
const deg = (value) => (value * Math.PI) / 180;
const yaw = (degrees) => [0, Math.sin(deg(degrees) / 2), 0, Math.cos(deg(degrees) / 2)];
const distance = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);
const closeArrays = (a, b, epsilon = 1e-12) => a.length === b.length && a.every((value, i) => Math.abs(value - b[i]) < epsilon);
// Normaliza -0 para 0 (comparações de coordenadas nulas).
const clean = (values) => values.map((value) => value + 0);

test("tolerâncias de referencial: 5 mm e 1° (FR-002 da spec 132)", () => {
  assert.equal(frame.POSITION_TOLERANCE_M, 0.005);
  assert.equal(frame.ROTATION_TOLERANCE_DEG, 1);
});

test("espelho em X: posição (x, y, z) → (-x, y, z) e quaternion (x, y, z, w) → (x, -y, -z, w)", () => {
  assert.deepEqual(clean(frame.unityToThreePosition([1.25, -0.5, 3.75])), [-1.25, -0.5, 3.75]);
  assert.deepEqual(clean(frame.unityToThreeRotation([0.1, 0.2, 0.3, 0.9])), [0.1, -0.2, -0.3, 0.9]);
});

test("frente +Z do Unity (rotação identidade) continua +Z no Three.js", () => {
  const forwardThree = frame.rotateVector(frame.unityToThreeRotation(IDENTITY), [0, 0, 1]);
  assert.ok(closeArrays(forwardThree, [0, 0, 1]));
  const converted = frame.convertTransform({ position: [0, 0, 0], rotation: IDENTITY, scale: 1 });
  assert.ok(closeArrays(frame.rotateVector(converted.rotation, [0, 0, 1]), [0, 0, 1]));
});

test("vetor frente de um quaternion de 180° em Y vira -Z nos dois mundos", () => {
  const rotation = yaw(180);
  assert.ok(closeArrays(frame.rotateVector(rotation, [0, 0, 1]), [0, 0, -1], 1e-9));
  assert.ok(closeArrays(frame.rotateVector(frame.unityToThreeRotation(rotation), [0, 0, 1]), [0, 0, -1], 1e-9));
});

test("banco leste (use position [-0.43,0.4,0], rotation [0,1,0,-4.37e-8]) converte e volta idêntico", () => {
  const use = { position: [-0.43, 0.4, 0], rotation: [0, 1, 0, -4.37e-8] };
  const three = { position: frame.unityToThreePosition(use.position), rotation: frame.unityToThreeRotation(use.rotation) };
  assert.deepEqual(three.position, [0.43, 0.4, 0]);
  assert.deepEqual(three.rotation, [0, -1, 0, -4.37e-8]);
  assert.deepEqual(frame.unityToThreePosition(three.position), use.position);
  assert.deepEqual(frame.unityToThreeRotation(three.rotation), use.rotation);
});

test("round-trip em duas instâncias transladadas e rotacionadas: ponto e orientação do uso dentro de 5 mm e 1°", () => {
  const local = { approach: [0.35, 0, 0.9], use: [-0.2, 0.45, 0.1] };
  const useRotation = yaw(-90);
  const instances = [
    { position: [10, 0, 5], rotation: IDENTITY, scale: 1 },
    { position: [-3.2, 0.5, 12.4], rotation: yaw(37), scale: 2.5 },
  ];
  for (const instance of instances) {
    const converted = frame.convertTransform(instance);
    for (const key of ["approach", "use"]) {
      const unityWorld = frame.transformPoint(instance, local[key]);
      const threeWorld = frame.transformPoint(converted, frame.unityToThreePosition(local[key]));
      assert.ok(distance(threeWorld, frame.unityToThreePosition(unityWorld)) <= frame.POSITION_TOLERANCE_M, `${key} fora de 5 mm`);
    }
    const unityUse = frame.quaternionMultiply(instance.rotation, useRotation);
    const threeUse = frame.quaternionMultiply(converted.rotation, frame.unityToThreeRotation(useRotation));
    assert.ok(frame.quaternionAngleDegrees(frame.unityToThreeRotation(unityUse), threeUse) <= frame.ROTATION_TOLERANCE_DEG, "orientação do uso fora de 1°");
  }
});

test("consistência com attachment-transform.js: mesmo resultado para a mesma entrada", () => {
  const positions = [[1.25, -0.5, 3.75], [0, 0, 0.9], [-0.43, 0.4, 0]];
  for (const position of positions) {
    assert.ok(closeArrays(frame.unityToThreePosition(position), unityPositionToPreview(position)), `posição ${position}`);
  }
  const rotations = [IDENTITY, yaw(37), yaw(180), [0.2, 0.1, -0.3, Math.sqrt(1 - 0.04 - 0.01 - 0.09)]];
  for (const rotation of rotations) {
    const expected = unityQuaternionToPreview(rotation).toArray();
    assert.ok(closeArrays(frame.unityToThreeRotation(rotation), expected), `rotação ${rotation}`);
  }
});

test("interaction-profile.js reexporta as mesmas funções (API do perfil preservada)", () => {
  for (const name of ["POSITION_TOLERANCE_M", "ROTATION_TOLERANCE_DEG", "unityToThreePosition", "unityToThreeRotation",
    "convertTransform", "quaternionMultiply", "rotateVector", "transformPoint", "quaternionAngleDegrees"]) {
    assert.equal(profile[name], frame[name], name);
  }
});

test("interaction-frame.js é browser-safe: sem imports de node:*", async () => {
  const source = await readFile(fileURLToPath(new URL("./interaction-frame.js", import.meta.url)), "utf8");
  assert.equal(/from\s+["']node:/.test(source) || /import\s*\(\s*["']node:/.test(source), false);
});
