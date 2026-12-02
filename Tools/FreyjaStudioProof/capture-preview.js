import { PreviewScene } from "./preview-scene.js";
import { captureAttachment } from "./attachment-preview.js";
import { lifecycleDocumentOf } from "./action-lifecycle-state.js";

window.renderAttachment = async ({ manifest, document, parameters }) => {
  const preview = new PreviewScene(window.document.getElementById("viewport"));
  try {
    return await captureAttachment(preview, manifest, document, parameters);
  } finally {
    preview.dispose();
  }
};

// Captura de ação salva (spec 116): mesma sequência, ciclo e prop da prévia do Studio, em tempo absoluto.
window.renderAction = async ({ action, items, propPlan, propPlans, timeSeconds, iterationLimit, cameraPreset, width, height }) => {
  const preview = new PreviewScene(window.document.getElementById("viewport"));
  try {
    await preview.loadSequence(items);
    preview.setSequenceLifecycle(action.schemaVersion === 4
      ? { document: lifecycleDocumentOf(action), iterationLimit: iterationLimit ?? undefined } : null);
    // Spec 119: uma prévia por instância (v7); v3–v6 seguem com uma só.
    await preview.setSequenceProp(propPlans ?? propPlan);
    return await preview.captureSequence({ timeSeconds, cameraPreset, width, height });
  } finally {
    preview.dispose();
  }
};
