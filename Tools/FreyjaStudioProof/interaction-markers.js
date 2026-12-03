// Marcadores de aproximação e uso (spec 133/134): mesma aparência no editor e na captura. Só Three.js, sem DOM.
import * as THREE from "three";

export const MARKER_COLORS = Object.freeze({ approach: 0xf2b15c, use: 0x6fd3e0 });

/** Esfera com seta para +Z local (frente do ponto no referencial Unity, espelhada em X só na posição). */
export function makeMarker(color) {
  const group = new THREE.Group();
  group.add(new THREE.Mesh(new THREE.SphereGeometry(0.04, 12, 8), new THREE.MeshBasicMaterial({ color })));
  group.add(new THREE.ArrowHelper(new THREE.Vector3(0, 0, 1), new THREE.Vector3(0, 0, 0), 0.35, color, 0.09, 0.05));
  return group;
}
