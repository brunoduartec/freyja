import assert from "node:assert/strict";
import * as THREE from "three";
import { test } from "node:test";
import { previewTransformToUnity, unityPositionToPreview, unityQuaternionToPreview, unityVectorToPreview } from "./attachment-transform.js";

test("converte TRS entre o documento Unity e o objeto editado no GLB", () => {
  const positionUnity = [0.1275, -0.032, 0.081];
  const positionPreview = unityPositionToPreview(positionUnity);
  assert.deepEqual(positionPreview, [-0.1275, -0.032, 0.081]);

  const quaternionUnity = new THREE.Quaternion().setFromEuler(new THREE.Euler(0.37, -0.62, 1.11, "XYZ"));
  const quaternionPreview = unityQuaternionToPreview(quaternionUnity.toArray());
  const transformUnity = previewTransformToUnity(
    new THREE.Vector3(...positionPreview),
    quaternionPreview,
    new THREE.Vector3(0.013, 0.017, 0.019),
  );

  assert.deepEqual(transformUnity.position, positionUnity);
  assert.deepEqual(transformUnity.scale, [0.013, 0.017, 0.019]);
  assert.ok(Math.abs(new THREE.Quaternion(...transformUnity.quaternion).dot(quaternionUnity)) > 0.9999999);
  const rotationFromFields = new THREE.Quaternion().setFromEuler(new THREE.Euler(
    ...transformUnity.rotationDegrees.map(THREE.MathUtils.degToRad),
    "XYZ",
  ));
  assert.ok(Math.abs(rotationFromFields.dot(quaternionUnity)) > 0.9999999);
});

test("pivot mantém a posição Unity efetiva com escalas não uniformes e rotações compostas", () => {
  const expectedPosition = [0.37, -0.22, 0.14];
  const pivotUnity = [0.23, -0.08, 0.41];
  const scale = new THREE.Vector3(0.5, 1.7, 2.2);
  for (const angles of [[0.2, -0.7, 1.1], [-1.2, 0.4, 0.3], [2.1, 1.5, -0.8]]) {
    const quaternionUnity = new THREE.Quaternion().setFromEuler(new THREE.Euler(...angles, "XYZ"));
    const quaternionPreview = unityQuaternionToPreview(quaternionUnity.toArray());
    const effectivePreview = new THREE.Vector3(...unityPositionToPreview(expectedPosition));
    const pivotOffset = new THREE.Vector3(...unityVectorToPreview(pivotUnity))
      .multiply(scale).applyQuaternion(quaternionPreview);
    const anchorPreview = effectivePreview.clone().add(pivotOffset);

    const result = previewTransformToUnity(anchorPreview, quaternionPreview, scale, pivotUnity);
    assert.ok(result.position.every((value, index) => Math.abs(value - expectedPosition[index]) < 1e-10));
    assert.deepEqual(result.scale, scale.toArray());
    assert.ok(Math.abs(new THREE.Quaternion(...result.quaternion).dot(quaternionUnity)) > 0.9999999);
  }
});
