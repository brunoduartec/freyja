import assert from "node:assert/strict";
import * as THREE from "three";
import { test } from "node:test";
import { previewTransformToUnity, unityPositionToPreview, unityQuaternionToPreview } from "./attachment-transform.js";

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
