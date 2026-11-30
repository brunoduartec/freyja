import * as THREE from "three";

export function unityPositionToPreview(position) {
  return [-position[0], position[1], position[2]];
}

export function unityVectorToPreview(vector) {
  return [-vector[0], vector[1], vector[2]];
}

export function previewVectorToUnity(vector) {
  return [-vector[0], vector[1], vector[2]];
}

export function unityQuaternionToPreview(quaternion) {
  return new THREE.Quaternion(quaternion[0], -quaternion[1], -quaternion[2], quaternion[3]).normalize();
}

export function previewTransformToUnity(position, quaternion, scale, localPivot = [0, 0, 0]) {
  const unityQuaternion = new THREE.Quaternion(quaternion.x, -quaternion.y, -quaternion.z, quaternion.w).normalize();
  const rotation = new THREE.Euler().setFromQuaternion(unityQuaternion, "XYZ");
  const pivot = new THREE.Vector3(...unityVectorToPreview(localPivot)).multiply(scale).applyQuaternion(quaternion);
  const effectivePosition = position.clone().sub(pivot);
  return {
    position: [-effectivePosition.x, effectivePosition.y, effectivePosition.z],
    quaternion: unityQuaternion.toArray(),
    rotationDegrees: [rotation.x, rotation.y, rotation.z].map(THREE.MathUtils.radToDeg),
    scale: scale.toArray(),
  };
}
