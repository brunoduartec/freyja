// Orientação dos pontos (spec 133, T005a): espelhamento X de interaction-frame.js contra geometria sintética de um banco
// (frente +Z no Unity), giro de 180° do uso invertendo a frente e alerta de autoria iguais nos dois referenciais.
// A comparação com o GLB real e com o NPC no Unity fica no plano de testes manuais.
import { test } from "node:test";
import assert from "node:assert/strict";
import {
  convertTransform, quaternionMultiply, transformPoint, unityToThreePosition, unityToThreeRotation,
} from "./interaction-frame.js";
import { useFacesInsideObject, useFacing } from "./interaction-editor-state.js";
import { facingReport } from "./interaction-editor-view.js";

const deg = (value) => (value * Math.PI) / 180;
const yaw = (degrees) => [0, Math.sin(deg(degrees) / 2), 0, Math.cos(deg(degrees) / 2)];
const IDENTITY = [0, 0, 0, 1];
const close = (actual, expected, digits = 9) => {
  assert.equal(actual.length, expected.length);
  actual.forEach((value, i) => assert.ok(Math.abs(value - expected[i]) < 10 ** -digits, `${actual} != ${expected}`));
};

// Banco sintético em coordenadas locais do objeto (Unity): assento voltado para +Z, encosto em z ≈ -0,2.
const BENCH_LOCAL_CENTER = [0.5, 0.25, 0];
const BENCH_LOCAL_BOUNDS = { min: [0.1, 0, -0.2], max: [0.9, 0.5, 0.2] };
// Objeto de cena com posição e rotação não triviais (assimetria em X e Z para o espelho aparecer).
const BENCH_OBJECT = { position: [2.5, 0.3, -1.25], rotation: yaw(33), scale: 1 };

test("geometria sintética: cantos do banco convertidos para Three.js coincidem com o espelho X dos cantos Unity", () => {
  const threeObject = convertTransform(BENCH_OBJECT);
  const corners = [];
  for (const x of [BENCH_LOCAL_BOUNDS.min[0], BENCH_LOCAL_BOUNDS.max[0]]) {
    for (const y of [BENCH_LOCAL_BOUNDS.min[1], BENCH_LOCAL_BOUNDS.max[1]]) {
      for (const z of [BENCH_LOCAL_BOUNDS.min[2], BENCH_LOCAL_BOUNDS.max[2]]) corners.push([x, y, z]);
    }
  }
  // A malha exportada do Unity já está no espaço glTF (espelhado em X): o vértice Three é o espelho do vértice Unity.
  for (const local of corners) {
    const unityWorld = transformPoint(BENCH_OBJECT, local);
    const threeWorld = transformPoint(threeObject, unityToThreePosition(local));
    close(threeWorld, unityToThreePosition(unityWorld));
  }
});

test("frente do banco: +Z local do assento (Unity) vira o espelho em X no mundo Three.js", () => {
  const threeObject = convertTransform(BENCH_OBJECT);
  const unityForward = transformPoint(BENCH_OBJECT, [0, 0, 1]);
  const unityOrigin = transformPoint(BENCH_OBJECT, [0, 0, 0]);
  const threeForward = transformPoint(threeObject, [0, 0, 1]);
  const threeOrigin = transformPoint(threeObject, [0, 0, 0]);
  close(
    threeForward.map((value, i) => value - threeOrigin[i]),
    [-(unityForward[0] - unityOrigin[0]), unityForward[1] - unityOrigin[1], unityForward[2] - unityOrigin[2]],
  );
});

test("espelho do quaternion: a frente de unityToThreeRotation(q) é o espelho X da frente de q", () => {
  const samples = [yaw(0), yaw(90), yaw(-120), [0.2, 0.5, 0.1, 0.8].map((v, _, a) => v / Math.hypot(...a))];
  for (const q of samples) {
    const f = useFacing(q);
    close(useFacing(unityToThreeRotation(q)), [-f[0], f[1], f[2]]);
  }
});

test("giro de 180° do uso inverte a frente nos dois referenciais", () => {
  const base = IDENTITY;
  const turned = quaternionMultiply(yaw(180), base);
  close(useFacing(turned), [0, 0, -1]);
  close(useFacing(unityToThreeRotation(turned)), [0, 0, -1]);
  const front = useFacing(base);
  const back = useFacing(turned);
  close(back.map((value) => -value), front);
});

test("alerta de autoria: uso no encosto apontando para o banco dispara; girado 180° não", () => {
  const useBackOfBench = { position: [0.5, 0, -0.4], rotation: IDENTITY };
  const bounds = { center: BENCH_LOCAL_CENTER };
  assert.equal(useFacesInsideObject({ use: useBackOfBench }, bounds), true);
  const turned = { position: [0.5, 0, -0.4], rotation: yaw(180) };
  assert.equal(useFacesInsideObject({ use: turned }, bounds), false);
});

test("alerta idêntico em Unity e Three.js para usos do banco girado no mundo (mesma decisão nos dois referenciais)", () => {
  const threeObject = convertTransform(BENCH_OBJECT);
  const centerUnity = transformPoint(BENCH_OBJECT, BENCH_LOCAL_CENTER);
  const centerThree = transformPoint(threeObject, unityToThreePosition(BENCH_LOCAL_CENTER));
  const localPoses = [
    { position: [0.5, 0, -0.4], rotation: IDENTITY },
    { position: [0.5, 0, -0.4], rotation: yaw(180) },
    { position: [0.5, 0, 0.6], rotation: IDENTITY },
    { position: [0.5, 0, 0.6], rotation: yaw(180) },
    { position: [0.1, 0.2, -0.1], rotation: yaw(90) },
    { position: [0.9, 0.2, 0.1], rotation: yaw(-90) },
  ];
  const decisions = [];
  for (const local of localPoses) {
    const unityPose = {
      position: transformPoint(BENCH_OBJECT, local.position),
      rotation: quaternionMultiply(BENCH_OBJECT.rotation, local.rotation),
    };
    const threePose = {
      position: unityToThreePosition(unityPose.position),
      rotation: unityToThreeRotation(unityPose.rotation),
    };
    const unityAlert = useFacesInsideObject({ use: unityPose }, { center: centerUnity });
    const threeAlert = useFacesInsideObject({ use: threePose }, { center: centerThree });
    assert.equal(threeAlert, unityAlert, `pose ${JSON.stringify(local)}`);
    decisions.push(unityAlert);
  }
  assert.ok(decisions.includes(true) && decisions.includes(false), "a amostra precisa cobrir os dois resultados");
});

test("relatório de frente: pose incompleta, limites ausentes e limites inválidos não geram alerta falso", () => {
  const complete = { use: { position: [0.5, 0, -0.4], rotation: IDENTITY } };
  assert.equal(facingReport({ use: { position: [0, 0, 0], rotation: null } }, { center: BENCH_LOCAL_CENTER }).front, null);
  const missing = facingReport(complete, null);
  assert.equal(missing.inside, false);
  assert.match(missing.note, /Sem limites/);
  const invalid = facingReport(complete, { center: [1, 2] });
  assert.equal(invalid.inside, false);
  assert.match(invalid.note, /inválidos/);
  const alert = facingReport(complete, { center: BENCH_LOCAL_CENTER });
  assert.equal(alert.inside, true);
  assert.equal(alert.note, null);
});
