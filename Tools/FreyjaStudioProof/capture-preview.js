import { PreviewScene } from "./preview-scene.js";
import { captureAttachment } from "./attachment-preview.js";
import * as THREE from "three";
import { applyScenePrep, scenePrepOf } from "./action-scene-prep.js";
import { makeMarker, MARKER_COLORS } from "./interaction-markers.js";
import { markerTransform, hasFullPose } from "./interaction-editor-view.js";
import { alignmentOf } from "./interaction-playback.js";

window.renderAttachment = async ({ manifest, document, parameters }) => {
  const preview = new PreviewScene(window.document.getElementById("viewport"));
  try {
    return await captureAttachment(preview, manifest, document, parameters);
  } finally {
    preview.dispose();
  }
};

// Captura de ação salva (spec 116): mesma sequência, ciclo e prop da prévia do Studio, em tempo absoluto.
// Preparação igual à do playback (FR-006, action-scene-prep.js). O servidor resolve no catálogo os itens e as
// prévias de prop, e envia trecho/velocidade e props já calculados; o ciclo sai do próprio `action` (v4–v7).
window.renderAction = async ({ action, items, timings, propPlan, propPlans, timeSeconds, iterationLimit, cameraPreset, width, height }) => {
  const preview = new PreviewScene(window.document.getElementById("viewport"));
  try {
    await preview.loadSequence(items);
    await applyScenePrep(preview, scenePrepOf(action, { timings, propPlans: propPlans ?? propPlan, iterationLimit }));
    return await preview.captureSequence({ timeSeconds, cameraPreset, width, height });
  } finally {
    preview.dispose();
  }
};

// Captura de perfil de interação (spec 134): mesma preparação de cena do editor (action-scene-prep.js e interaction-playback.js).
// Cena = objeto (malha e limites), marcadores de aproximação/uso com a seta do uso, e o rig da ação alinhado ao uso do slot.
window.renderInteraction = async ({ items, prep, slots, selectedSlotId, visual, bounds, timeSeconds, view, width, height }) => {
  const preview = new PreviewScene(window.document.getElementById("viewport"));
  try {
    await preview.loadSequence(items);
    await applyScenePrep(preview, prep);
    const reference = new THREE.Group();
    preview.scene.add(reference);
    reference.add(new THREE.AxesHelper(0.5));
    const box = new THREE.Box3();
    if (bounds) {
      box.min.fromArray(bounds.min);
      box.max.fromArray(bounds.max);
      reference.add(new THREE.Box3Helper(box.clone(), new THREE.Color(0x8fd3c7)));
    }
    if (visual) {
      const gltf = await preview.loader.loadAsync(visual.url);
      const group = new THREE.Group();
      group.add(gltf.scene);
      group.position.fromArray(visual.position);
      group.quaternion.fromArray(visual.rotation);
      reference.add(group);
    }
    const focus = new THREE.Box3(new THREE.Vector3(-0.5, 0, -0.5), new THREE.Vector3(0.5, 1, 0.5));
    if (!box.isEmpty()) focus.copy(box);
    focus.expandByPoint(new THREE.Vector3(0, 0, 0));
    const selected = slots.find((slot) => slot.slotId === selectedSlotId) ?? null;
    const selectedPoints = [];
    for (const slot of slots) {
      for (const which of ["approach", "use"]) {
        if (!hasFullPose(slot[which])) continue;
        const marker = makeMarker(MARKER_COLORS[which]);
        const transform = markerTransform(slot[which]);
        marker.position.fromArray(transform.position);
        marker.quaternion.fromArray(transform.quaternion);
        marker.scale.setScalar(slot.slotId === selectedSlotId ? 1.25 : 1);
        reference.add(marker);
        focus.expandByPoint(marker.position);
        if (slot.slotId === selectedSlotId) selectedPoints.push(marker.position.clone());
      }
    }
    const align = () => {
      const alignment = alignmentOf(selected);
      if (!alignment) return;
      preview.character.position.fromArray(alignment.position);
      preview.character.quaternion.fromArray(alignment.quaternion);
      preview.character.updateMatrixWorld(true);
    };
    preview.character.visible = true;
    const frame = () => {
      align();
      const framed = new THREE.Box3();
      if (view === "slot" && selectedPoints.length) {
        for (const point of selectedPoints) framed.expandByPoint(point);
        framed.expandByScalar(0.9);
        framed.expandByObject(preview.character);
      } else {
        framed.copy(focus);
        framed.expandByObject(preview.character);
      }
      const center = framed.getCenter(new THREE.Vector3());
      const size = framed.getSize(new THREE.Vector3());
      const distance = Math.max(size.x, size.y, size.z, 1) * (view === "slot" ? 1.5 : 1.7);
      preview.controls.target.copy(center);
      preview.camera.position.set(center.x + distance * 0.7, center.y + distance * 0.55, center.z + distance);
      preview.camera.near = 0.02;
      preview.camera.far = Math.max(50, distance * 10);
      preview.camera.updateProjectionMatrix();
      preview.controls.update();
    };
    align();
    return await preview.captureInteraction({ timeSeconds, width, height, prepare: align, frame });
  } finally {
    preview.dispose();
  }
};
