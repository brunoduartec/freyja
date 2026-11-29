import { PreviewScene } from "./preview-scene.js";
import { captureAttachment } from "./attachment-preview.js";

window.renderAttachment = async ({ manifest, document, parameters }) => {
  const preview = new PreviewScene(window.document.getElementById("viewport"));
  try {
    return await captureAttachment(preview, manifest, document, parameters);
  } finally {
    preview.dispose();
  }
};
