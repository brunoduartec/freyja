// Referencial de interação (spec 133, T003a): conversão Unity ↔ Three.js e matemática de quaternion.
// Browser-safe: sem imports de Node (o navegador carrega este arquivo pela allowlist do servidor).
// Convenção do projeto (igual à de attachment-transform.js): espelhamento em X.
//   posição    (x, y, z)       → (-x, y, z)
//   quaternion (x, y, z, w)    → (x, -y, -z, w)
// Frente +Z no Unity (rotação identidade) continua +Z no Three; a conversão é involutiva
// (ida e volta é a mesma função). Não normaliza: quaternions unitários de entrada saem com os mesmos valores.
// `0 - value` em vez de `-value`: evita -0 em coordenadas nulas (comparações e JSON ficam iguais).

// Tolerâncias de referencial (FR-002 da spec 132): a calibrar em Edit/Play Mode.
export const POSITION_TOLERANCE_M = 0.005;
export const ROTATION_TOLERANCE_DEG = 1;

const flip = (value) => 0 - value;

/** Ponto/posição Unity → Three.js. A mesma função vale nos dois sentidos. */
export function unityToThreePosition([x, y, z]) {
  return [flip(x), y, z];
}

/** Quaternion Unity → Three.js [x, y, z, w]. A mesma função vale nos dois sentidos. */
export function unityToThreeRotation([x, y, z, w]) {
  return [x, flip(y), flip(z), w];
}

/** Transformação de objeto ({ position, rotation, scale }) convertida para o referencial Three.js. */
export function convertTransform({ position, rotation, scale = 1 }) {
  return { position: unityToThreePosition(position), rotation: unityToThreeRotation(rotation), scale };
}

/** Produto de quaternions [x, y, z, w] (a × b). */
export function quaternionMultiply(a, b) {
  const [ax, ay, az, aw] = a;
  const [bx, by, bz, bw] = b;
  return [
    aw * bx + ax * bw + ay * bz - az * by,
    aw * by - ax * bz + ay * bw + az * bx,
    aw * bz + ax * by - ay * bx + az * bw,
    aw * bw - ax * bx - ay * by - az * bz,
  ];
}

/** Rotaciona um vetor por um quaternion unitário: q v q*. */
export function rotateVector(q, [vx, vy, vz]) {
  const [x, y, z, w] = q;
  const [px, py, pz] = quaternionMultiply(quaternionMultiply(q, [vx, vy, vz, 0]), [-x, -y, -z, w]);
  return [px, py, pz];
}

/** Ponto local → mundo para uma transformação com escala uniforme. */
export function transformPoint({ position, rotation, scale = 1 }, local) {
  const rotated = rotateVector(rotation, local.map((value) => value * scale));
  return [position[0] + rotated[0], position[1] + rotated[1], position[2] + rotated[2]];
}

/** Ângulo entre rotações, em graus. q e -q são a mesma rotação. */
export function quaternionAngleDegrees(a, b) {
  const dot = Math.abs(a.reduce((sum, value, i) => sum + value * b[i], 0));
  return (2 * Math.acos(Math.min(1, dot)) * 180) / Math.PI;
}
