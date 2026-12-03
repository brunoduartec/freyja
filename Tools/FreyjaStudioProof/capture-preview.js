import { PreviewScene } from "./preview-scene.js";
import { captureAttachment } from "./attachment-preview.js";
import { applyScenePrep, scenePrepOf } from "./action-scene-prep.js";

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
