import * as THREE from "three";
import { unityPositionToPreview, unityQuaternionToPreview, unityVectorToPreview } from "./attachment-transform.js";

// GLTFLoader also makes duplicated names unique ("IvoBatista" under a root
// "IvoBatista" becomes "IvoBatista_1"), so accept that numeric suffix too.
function sameNodeName(loaded, registered) {
  if (loaded === registered) return true;
  const deduplicated = /^(.*)_\d+$/.exec(loaded ?? "");
  return Boolean(deduplicated) && deduplicated[1] === registered;
}

export function findNode(root, path) {
  if (!path) return null;
  const exact = root.getObjectByName(path);
  if (exact) return exact;
  // GLTFLoader strips ':' from names such as the Unity Humanoid bone
  // "mixamorig:RightHand" while the manifest preserves the Unity path.
  const segments = path.split("/").filter(Boolean).map((segment) => segment.replaceAll(":", ""));
  const matches = [];
  const sameNameCandidates = [];
  const handLikeCandidates = [];
  root.traverse((candidate) => {
    if (/right|hand/i.test(candidate.name)) handLikeCandidates.push(candidate.name);
    if (candidate.name.replaceAll(":", "") !== segments.at(-1)) return;
    const chain = [];
    for (let current = candidate; current && current !== root; current = current.parent) {
      chain.unshift(current.name);
    }
    sameNameCandidates.push(chain.join("/"));
    const offset = chain.length - segments.length;
    if (offset < 0) return;
    if (segments.every((segment, index) => sameNodeName(chain[offset + index], segment))) matches.push(candidate);
  });
  if (matches.length > 1) throw new Error("O caminho do osso é ambíguo no GLB: " + path);
  if (matches.length === 0 && sameNameCandidates.length) {
    throw new Error("O osso não corresponde ao caminho registrado. Encontrado: " + sameNameCandidates.join(" | "));
  }
  if (matches.length === 0 && handLikeCandidates.length) {
    throw new Error("O caminho do osso não corresponde. Nós de mão encontrados: " + handLikeCandidates.slice(0, 8).join(" | "));
  }
  return matches[0] ?? null;
}

export function applyAttachmentTransform(preview, document) {
  if (!preview.prop || !preview.boneObject || !document) return;
  // UnityGLTF exports this rig with the X axis reflected into glTF's basis.
  // Apply the same basis change to attachment position and orientation.
  const pivot = document.localPivot ?? [0, 0, 0];
  preview.prop.quaternion.copy(unityQuaternionToPreview(document.localRotation));
  preview.prop.scale.fromArray(document.localScale);
  preview.setPivot(unityVectorToPreview(pivot));
  const effectivePosition = new THREE.Vector3(...unityPositionToPreview(document.localPosition));
  const pivotOffset = new THREE.Vector3(...unityVectorToPreview(pivot))
    .multiply(preview.prop.scale).applyQuaternion(preview.prop.quaternion);
  preview.prop.position.copy(effectivePosition).add(pivotOffset);
}
export async function captureAttachment(preview, manifest, document, parameters) {
  const prop = manifest.props.find(item => item.id === document.prop.id);
  const bone = manifest.bones.find(item =>
    item.semanticId === document.bone.semanticId && item.nodePath === document.bone.nodePath);
  if (!prop || !bone) throw new Error("A mão ou o prop não pertence ao manifesto.");
  await preview.loadAssets(manifest.character, prop);
  const target = findNode(preview.character, bone.nodePath);
  if (!target) throw new Error("A mão não foi encontrada no GLB.");
  preview.setBone(target);
  applyAttachmentTransform(preview, document);
  if (!preview.action) preview.selectClip(parameters.clip);
  return preview.capture(parameters);
}
