import { createServer } from "node:http";
import { mkdir, open, readFile, readdir, realpath, rename, rm, stat, writeFile } from "node:fs/promises";
import { persistentMount } from "./storage-status.mjs";
import { createHash, randomUUID } from "node:crypto";
import { dirname, extname, join, normalize, resolve, sep } from "node:path";
import { fileURLToPath } from "node:url";
import { INTERACTION_PROFILE_SCHEMA_VERSION, PROFILE_ID_PATTERN } from "./interaction-profile.js";
import { InteractionProfileError, InteractionProfileService } from "./interaction-profile-service.mjs";
import { TemplateError, TemplateStore, toolLibrary } from "./tool-templates.mjs";
import { CategoryStore } from "./tool-categories.mjs";
import { applyTemplateAddition, propInstancesOf } from "./template-action.js";
import { catalogHandScale, planTemplateAddition } from "./template-fit.js";
import { absoluteTimeAt, resolveLifecycle } from "./action-lifecycle-state.js";
import { AnimationBridgeError, AnimationFolderService, KNOWN_SUGGESTIONS, validateBatchIds } from "./animation-folders-service.mjs";
import { GOTO_SCHEMA_VERSION, GotoRuleError, hasGoto, isGotoSegment, locationIndex, validateDestination, validateGotoSegmentShape, validateGotoSequence } from "./action-goto.js";
import { catalogCompatibility } from "./action-catalog-compat.js";
import { ACTIVITY_ID_PATTERN, PUBLISH_TEMPLATES, publishFailureMessage } from "./action-publish-state.js";
import { interactionPublishMessage } from "./interaction-publish-state.js";
import { createRoutineDayService, RoutineError } from "./routine-day-service.mjs";
import { clipTimeToEffective, effectiveDuration, eventInCrossfadeWindow, layoutSequence, normalizeTimingDocument, validateSegmentTiming } from "./action-timing-state.js";
import { propPlansOf, sequenceTimingsOf } from "./action-scene-prep.js";
import { publishedVisualOf, visualOf, visualUrlOf } from "./interaction-visual.js";
import { boundsInThree, facingReport, hasFullPose } from "./interaction-editor-view.js";
import { InteractionPlaybackError, playbackPlanOf } from "./interaction-playback.js";
import { checkPropEvents, PROP_HANDS, PROP_MAX_INSTANCES, PropEventError } from "./action-event-state.js";

const root = dirname(fileURLToPath(import.meta.url));
const workspace = await realpath(resolve(process.env.STUDIO_WORKSPACE ?? root));
const previewRoot = resolve(process.env.STUDIO_PREVIEW_ROOT ?? resolve(workspace, "previews"));
const dataRoot = resolve(process.env.STUDIO_DATA_ROOT ?? resolve(workspace, "data"));
// Separate roots keep fixture sessions isolated from the Unity project.
const documentsRoot = process.env.STUDIO_DOCUMENTS_ROOT
  ? resolve(process.env.STUDIO_DOCUMENTS_ROOT)
  : process.env.STUDIO_WORKSPACE
  ? resolve(dataRoot, "documents")
  : resolve(root, "../../Freyja/Assets/_Project/Studio/Attachments");
const actionsRoot = resolve(process.env.STUDIO_ACTIONS_ROOT ?? (process.env.STUDIO_WORKSPACE
  ? resolve(dataRoot, "actions") : resolve(root, "../../Freyja/Assets/_Project/Studio/Actions/Definitions")));
// Exclusão de ação (spec 117) confere receitas publicadas e assets importados no Unity, somente leitura.
// Locais nomeados (spec 128): exportados pelo Unity em previews/locations.json; ausência = lista indisponível.
const locationsPath = resolve(process.env.STUDIO_LOCATIONS_PATH ?? resolve(previewRoot, "locations.json"));
const recipesPath = resolve(process.env.STUDIO_RECIPES_PATH ?? resolve(root, "../../Freyja/Assets/_Project/NpcScheduling/Data/execution/recipes.json"));
const importedActionsRoot = resolve(process.env.STUDIO_IMPORTED_ACTIONS_ROOT ?? resolve(root, "../../Freyja/Assets/_Project/Studio/Actions"));
// Perfis de interação (spec 132, FR-003): dados em <dataRoot>/Studio/InteractionProfiles. Catálogo e aplicações vêm do Unity
// (previews); ausência do catálogo = só a forma é validada; ausência da lista de aplicações = exclusão recusada (falha fechada).
const interactionCatalogPath = resolve(process.env.STUDIO_INTERACTION_CATALOG_PATH ?? resolve(previewRoot, "interaction-catalog.json"));
const interactionApplicationsPath = resolve(process.env.STUDIO_INTERACTION_APPLICATIONS_PATH ?? resolve(previewRoot, "interaction-applications.json"));
// Capacidades de tempo (spec 118): arquivo versionado, lido pela API a cada validação. No Docker é montado em /studio-unity/actions.
const timingCapabilitiesPath = resolve(process.env.STUDIO_TIMING_CAPABILITIES_PATH ?? resolve(root, "../../Freyja/Assets/_Project/Studio/Actions/timing-capabilities.json"));
const templatesRoot = resolve(process.env.STUDIO_TEMPLATES_ROOT ?? (process.env.STUDIO_WORKSPACE
  ? resolve(dataRoot, "templates") : resolve(root, "../../Freyja/Assets/_Project/Studio/Templates")));
const templateStore = new TemplateStore(templatesRoot);
const categoryStore = new CategoryStore(templateStore);
const legacyDocumentsRoot = resolve(dataRoot, "documents");
const sourceFolderBridgeRoot = resolve(process.env.STUDIO_BRIDGE_ROOT ?? resolve(root, "../../Freyja/Library/FreyjaStudioBridge"));
const sourceFolderRequestPath = join(sourceFolderBridgeRoot, "folder-selection-request.json");
const sourceFolderResponsePath = join(sourceFolderBridgeRoot, "folder-selection-response.json");
const sourcePreparationRequestPath = join(sourceFolderBridgeRoot, "source-preparation-request.json");
const sourcePreparationResponsePath = join(sourceFolderBridgeRoot, "source-preparation-response.json");
const attachmentApplyRequestPath = join(sourceFolderBridgeRoot, "attachment-apply-request.json");
const attachmentApplyResponsePath = join(sourceFolderBridgeRoot, "attachment-apply-response.json");
const actionImportRequestPath = join(sourceFolderBridgeRoot, "action-import-request.json");
const actionImportResponsePath = join(sourceFolderBridgeRoot, "action-import-response.json");
const actionPublishRequestPath = join(sourceFolderBridgeRoot, "action-publish-request.json");
const actionPublishResponsePath = join(sourceFolderBridgeRoot, "action-publish-response.json");
const agentToken = process.env.STUDIO_AGENT_TOKEN;
const documentPath = resolve(dataRoot, "attachment.json");
const unityStatusPath = resolve(process.env.STUDIO_UNITY_STATUS_PATH ?? resolve(dataRoot, "unity-application-status.json"));
const sampleDefinitions = Object.assign(Object.create(null), {
  collect_water: { activityId: "collect_water", documentPath, legacy: true },
  fish: { activityId: "fish", documentPath: resolve(dataRoot, "attachment-fish.json"), legacy: false },
});
// Rotina do dia (spec 127): ponte do Unity e cache do último retrato por contexto (previews/ fica fora do Git).
const routineDay = createRoutineDayService({ bridgeRoot: sourceFolderBridgeRoot, cacheRoot: resolve(previewRoot, "schedule"),
  timeoutMs: Number(process.env.STUDIO_ROUTINE_TIMEOUT_MS ?? 15_000) });
// Pastas de animação e lote de preparação (spec 130): ponte com o Unity; cache da última lista em dataRoot.
const animationFolders = new AnimationFolderService({ bridgeRoot: sourceFolderBridgeRoot, dataRoot,
  timeoutMs: Number(process.env.STUDIO_FOLDER_TIMEOUT_MS ?? 6_000), staleMs: Number(process.env.STUDIO_BATCH_STALE_MS ?? 30_000) });
const unityReportPath = resolve(previewRoot, "attachment-report.json");
const browserReportPath = resolve(dataRoot, "browser-comparison.json");
const port = Number(process.env.PORT ?? 8009);
let documentWriteQueue = Promise.resolve();
let cachedManifest = null;

const MAX_CAPTURE_BYTES = 8 * 1024 * 1024;
const MAX_CAPTURE_BODY_BYTES = Math.ceil(MAX_CAPTURE_BYTES * 4 / 3) + 64 * 1024;
const MAX_CAPTURE_PIXELS = 2_000_000;
const UNITY_STATUS_TTL_MS = 5_000;
const SOURCE_FOLDER_REQUEST_TTL_MS = 120_000;
const SOURCE_PREPARATION_REQUEST_TTL_MS = 180_000;
const ATTACHMENT_APPLY_REQUEST_TTL_MS = 180_000;
const ACTION_IMPORT_REQUEST_TTL_MS = 180_000;
// Spec 155: TTL do pedido de publicação; o env existe só para o teste de expiração não esperar 3 minutos.
const ACTION_PUBLISH_REQUEST_TTL_MS = Number(process.env.STUDIO_ACTION_PUBLISH_TTL_MS ?? 180_000);
// Spec 155 (adendo, Pontos): TTL de cada pedido dry-run/apply ao Unity; o env existe só para o teste de expiração.
const INTERACTION_PUBLISH_TTL_MS = Number(process.env.STUDIO_INTERACTION_PUBLISH_TTL_MS ?? 180_000);
const MAX_SOURCE_PREPARATION_ITEMS = 8;
const PNG_SIGNATURE = Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]);
const PNG_CRC_TABLE = Uint32Array.from({ length: 256 }, (_, value) => {
  let crc = value;
  for (let bit = 0; bit < 8; bit += 1) crc = (crc & 1) ? (0xedb88320 ^ (crc >>> 1)) : (crc >>> 1);
  return crc >>> 0;
});

function response(res, status, value, headers = {}) {
  res.writeHead(status, { "Content-Type": "application/json; charset=utf-8", ...headers });
  res.end(JSON.stringify(value));
}

function manifestFailure(res, error) {
  if (error.code === "ENOENT") response(res, 404, { error: "Manifesto de preview ainda não foi exportado." }, { "Cache-Control": "no-store" });
  else response(res, 422, { error: "Manifesto inválido: " + error.message }, { "Cache-Control": "no-store" });
}

function containedPath(base, requested) {
  const candidate = resolve(base, normalize(requested));
  if (!candidate.startsWith(base + sep)) throw new Error("Caminho fora da raiz permitida.");
  return candidate;
}

async function safePath(base, requested) {
  const candidate = containedPath(base, requested);
  const actual = await realpath(candidate);
  if (!actual.startsWith(base + sep)) throw new Error("Caminho fora da raiz permitida.");
  return actual;
}

const uuid = /^[a-f0-9]{8}-[a-f0-9]{4}-4[a-f0-9]{3}-[89ab][a-f0-9]{3}-[a-f0-9]{12}$/;
const staticFiles = new Set(["prop-instances-state.js", "action-panel-state.js", "action-goto.js", "action-catalog-compat.js", "index.html","templates.html", "templates.js", "templates.css",
  "animation-catalog-state.js", "animation-picker.js", "animation-picker.css", "animation-folders-panel.js", "tool-template-state.js", "category-fit.js", "template-fit.js", "template-action.js", "studio-shell.js", "studio-shell.css", "prop-size.js", "app.js", "styles.css", "preview-scene.js", "action-sequence-state.js", "action-event-state.js", "action-lifecycle-state.js", "action-publish-ui-state.js", "action-publish-state.js", "action-timing-state.js", "action-scene-prep.js", "action-timeline.js",
  "attachment-transform.js", "interaction-frame.js", "attachment-preview.js", "authoring-state.js", "source-library-state.js", "workspace-state.js", "capture-preview.html", "capture-preview.js",
  "routine.html", "routine.css", "routine.js", "routine-day-state.js",
  "interaction.html", "interaction.css", "interaction.js", "interaction-editor-state.js", "interaction-editor-view.js", "interaction-playback.js", "interaction-visual.js", "interaction-markers.js", "interaction-publish-state.js", "interaction-publish-ui-state.js"]);

function httpError(status, message) {
  return Object.assign(new Error(message), { status });
}

async function readBody(req, maximumBytes = 64_000) {
  const chunks = [];
  let size = 0;
  for await (const chunk of req) {
    size += chunk.length;
    if (size > maximumBytes) {
      const error = new Error("Corpo da solicitação excede o limite permitido.");
      error.status = 413;
      throw error;
    }
    chunks.push(chunk);
  }
  return JSON.parse(Buffer.concat(chunks).toString("utf8"));
}

async function writeAtomicJson(path, value) {
  await mkdir(dirname(path), { recursive: true });
  const temporary = path + "." + randomUUID() + ".tmp";
  await writeFile(temporary, JSON.stringify(value, null, 2) + "\n", { flag: "wx" });
  await rename(temporary, path);
}

async function readJsonFile(path) {
  try { return JSON.parse(await readFile(path, "utf8")); }
  catch (error) { if (error.code === "ENOENT") return null; throw error; }
}


function validateDocument(document) {
  if (document?.schemaVersion !== 1 || typeof document.id !== "string" || typeof document.generationId !== "string") {
    throw new Error("schemaVersion, id e generationId são obrigatórios.");
  }
  for (const key of ["character", "clip", "prop"]) {
    if (!/^[0-9a-f]{32}$/i.test(document[key]?.guid ?? "") || !/^-?[0-9]+$/.test(document[key]?.localFileId ?? "")) {
      throw new Error("GUID e localFileId devem ser preservados como texto decimal.");
    }
  }
  if (!["RightHand", "LeftHand"].includes(document.bone?.semanticId) ||
      typeof document.bone?.nodePath !== "string" || !document.bone.nodePath.trim()) {
    throw new Error("A mão deve ser RightHand ou LeftHand e incluir o caminho do osso.");
  }
  const vectors = [document.localPosition, document.localRotation, document.localScale];
  if (vectors.some((vector) => !Array.isArray(vector) || vector.some((value) => !Number.isFinite(value)))) {
    throw new Error("As transformações devem conter números finitos.");
  }
  if (document.localPosition.length !== 3 || document.localRotation.length !== 4 || document.localScale.length !== 3 ||
      document.localScale.some((value) => value <= 0)) {
    throw new Error("Comprimentos de vetor ou escala inválidos.");
  }
  const quaternionLength = Math.hypot(...document.localRotation);
  if (quaternionLength < 1e-8) throw new Error("Quaternion nulo.");
  document.localRotation = document.localRotation.map((value) => value / quaternionLength);

  const baseline = document.baselineTransform;
  if (!baseline || [baseline.localPosition, baseline.localRotation, baseline.localScale].some((vector) =>
    !Array.isArray(vector) || vector.some((value) => !Number.isFinite(value)))) {
    throw new Error("A transformação de referência deve conter vetores numéricos finitos.");
  }
  if (baseline.localPosition.length !== 3 || baseline.localRotation.length !== 4 || baseline.localScale.length !== 3 ||
      baseline.localScale.some((value) => value <= 0)) throw new Error("A transformação de referência tem dimensões inválidas.");
  const baselineQuaternionLength = Math.hypot(...baseline.localRotation);
  if (baselineQuaternionLength < 1e-8) throw new Error("Quaternion de referência nulo.");
  baseline.localRotation = baseline.localRotation.map((value) => value / baselineQuaternionLength);
  const localPivot = document.localPivot ?? [0, 0, 0];
  if (!Array.isArray(localPivot) || localPivot.length !== 3 || localPivot.some((value) => !Number.isFinite(value))) {
    throw new Error("O pivot precisa conter três números finitos.");
  }
  document.localPivot = [...localPivot];
}

async function readSample(sampleId = "collect_water") {
  const sample = sampleDefinitions[sampleId];
  if (!sample) throw new Error("Amostra desconhecida.");
  let manifestPath = join(previewRoot, "manifest.json");
  if (!sample.legacy) {
    const catalog = JSON.parse(await readFile(await safePath(previewRoot, "catalog.json"), "utf8"));
    const entry = catalog.samples?.find((item) => item.id === sampleId);
    if (!entry?.manifestPath || entry.documentPath !== "data/attachment-fish.json") {
      throw new Error("A amostra de pesca não está disponível no catálogo.");
    }
    if (!entry.available) {
      throw new Error(entry.diagnostics?.join(" ") || "A amostra de pesca está indisponível.");
    }
    manifestPath = containedPath(previewRoot, entry.manifestPath);
  }
  return { sample, manifestPath };
}

async function readManifest(sampleId = "collect_water") {
  const sample = await readSample(sampleId);
  const manifestPath = await safePath(previewRoot, sample.manifestPath.slice(previewRoot.length + 1));
  const manifestSignature = await fileSignature(manifestPath);
  if (cachedManifest?.manifestPath === manifestPath && cachedManifest.manifestSignature === manifestSignature) {
    try {
      const characterSignature = await fileSignature(cachedManifest.characterPath);
      const propSignature = await fileSignature(cachedManifest.propPath);
      if (characterSignature === cachedManifest.characterSignature && propSignature === cachedManifest.propSignature) {
        return cachedManifest.manifest;
      }
    } catch {
      // Rebuild the cached value so missing or replaced previews fail through normal integrity validation.
    }
  }

  const manifestContent = await readFile(manifestPath, "utf8");
  const manifest = JSON.parse(manifestContent);
  const integrity = manifest.integrity;
  if (integrity?.algorithm !== "SHA-256") throw new Error("O manifesto não contém o contrato de integridade SHA-256.");
  const unsignedPayload = manifestContent.replace(/,\s*"integrity"\s*:\s*\{[^{}]*\}\s*(?=\})/s, "");
  const payloadHash = sha256(Buffer.from(unsignedPayload));
  const characterPath = await safePath(previewRoot, manifest.character.previewPath);
  const propPath = await safePath(previewRoot, manifest.props[0].previewPath);
  const characterHash = sha256(await readFile(characterPath));
  const propHash = sha256(await readFile(propPath));
  const generationHash = sha256(Buffer.from(
    manifest.generationId + "\n" + characterHash + "\n" + propHash + "\n" + payloadHash,
  ));
  if (integrity.manifestPayload !== payloadHash || integrity.characterGlb !== characterHash ||
      integrity.propGlb !== propHash || integrity.generation !== generationHash) {
    throw new Error("O hash do manifesto, dos GLBs ou da geração não corresponde ao preview atual.");
  }
  cachedManifest = {
    manifestPath,
    manifest,
    manifestSignature,
    characterPath,
    propPath,
    characterSignature: await fileSignature(characterPath),
    propSignature: await fileSignature(propPath),
  };
  return manifest;
}

async function readSourceCatalog() {
  const path = await safePath(previewRoot, "source-catalog.json");
  const catalog = JSON.parse(await readFile(path, "utf8"));
  if (catalog.schemaVersion !== 1 || !Array.isArray(catalog.items) ||
      !/^[a-f0-9]{32}$/.test(catalog.generationId)) throw new Error("Catálogo de pastas inválido.");
  for (const item of catalog.items) {
    if (!/^[a-f0-9]{32}:-?[0-9]+$/i.test(item.id ?? "") ||
        !["model", "animation", "prop"].includes(item.type)) throw new Error("Identidade de recurso inválida.");
  }
  return normalizeInteractionObjects(catalog);
}

// Spec 132 (T005): objetos interativos (referencial local e geometria de preview) exportados pelo Unity.
// Seção ausente vira []; seção malformada vira [] com diagnóstico, sem derrubar as animações e os props.
const INTERACTION_OBJECT_STATUSES = ["ok", "unsupported", "failed"];
function normalizeInteractionObjects(catalog) {
  const section = catalog.interactionObjects;
  if (section === undefined) {
    catalog.interactionObjects = [];
    return catalog;
  }
  const valid = Array.isArray(section) && section.every(entry =>
    /^[a-f0-9]{32}$/.test(entry?.prefabGuid ?? "") && /^-?[0-9]+$/.test(entry?.fileId ?? "") &&
    typeof entry.displayPath === "string" && INTERACTION_OBJECT_STATUSES.includes(entry.status) && Array.isArray(entry.slots));
  if (!valid) {
    catalog.interactionObjects = [];
    catalog.interactionObjectsDiagnostic = "Seção de objetos interativos inválida; reexporte o catálogo no Unity.";
  }
  return catalog;
}

async function publishedSourceFile(requested) {
  const catalog = await readSourceCatalog();
  const item = catalog.items.find(entry => entry.previewPath === requested &&
    ["ready", "failed"].includes(entry.status) && /^[a-f0-9]{64}$/.test(entry.hash ?? ""));
  // Spec 133 (T005b): malha de objeto interativo declarada no catálogo (visual.glb); hash opcional.
  const visual = item ? null : publishedVisualOf(catalog.interactionObjects, requested);
  if (!item && !visual) throw new Error("Recurso fora do catálogo publicado.");
  const path = await safePath(previewRoot, requested);
  const expected = item ? item.hash : visual.visual.hash;
  if (expected !== undefined && sha256(await readFile(path)) !== expected) throw new Error("A prévia não corresponde ao recurso publicado.");
  return path;
}

function identityKey(identity) {
  return identity?.guid && identity?.localFileId !== undefined ? `${identity.guid}:${identity.localFileId}`.toLowerCase() : "";
}

function sourceCharacterId(identity) {
  return identity?.guid ? `character-${identity.guid}-${identity.localFileId}`.toLowerCase() : "character";
}

async function readSourceManifest(clipId, propId) {
  const catalog = await readSourceCatalog();
  const clip = catalog.items.find(item => item.type === "animation" && item.id === clipId);
  const prop = catalog.items.find(item => item.type === "prop" && item.id === propId);
  if (!clip || !prop || clip.status !== "ready" || prop.status !== "ready") {
    throw staleDocumentError("Prepare a animação e o objeto escolhidos no Unity.");
  }
  if (!clip.character || !clip.rigSignature || !Array.isArray(clip.bones) || !clip.bones.length) {
    throw staleDocumentError("A animação preparada não contém rig compatível.");
  }
  await Promise.all([publishedSourceFile(clip.previewPath), publishedSourceFile(prop.previewPath)]);
  return {
    schemaVersion: 1,
    generationId: catalog.generationId,
    referenceCharacterHeightMeters: catalog.referenceCharacterHeightMeters,
    character: { id: sourceCharacterId(clip.character), name: clip.characterName || "Personagem preparado",
      sourceAsset: clip.character, previewPath: clip.previewPath, rigSignature: clip.rigSignature },
    clips: [clip], bones: clip.bones, props: [prop],
    exporter: { name: "UnityGLTF", version: "2.25.1" },
  };
}

async function manifestForDocument(document, sampleId) {
  if (document?.sourceCatalog === true) {
    const manifest = await readSourceManifest(document.clip?.id, document.prop?.id);
    if (document.generationId !== manifest.generationId &&
        document.rigSignature === manifest.character.rigSignature) {
      // Asset identities and rig paths are rechecked by assertDocumentMatchesManifest.
      manifest.compatibleGenerations = [document.generationId];
    }
    return manifest;
  }
  return readManifest(sampleId);
}

async function fileSignature(path) {
  const details = await stat(path, { bigint: true });
  return details.size.toString() + ":" + details.mtimeNs.toString();
}

async function readUnityReport() {
  return JSON.parse(await readFile(unityReportPath, "utf8"));
}

function sha256(data) {
  return createHash("sha256").update(data).digest("hex");
}

function crc32(data) {
  let crc = 0xffffffff;
  for (const byte of data) crc = PNG_CRC_TABLE[(crc ^ byte) & 0xff] ^ (crc >>> 8);
  return (crc ^ 0xffffffff) >>> 0;
}

function pngDimensions(data) {
  if (!Buffer.isBuffer(data) || data.length < 45 || !data.subarray(0, 8).equals(PNG_SIGNATURE)) {
    throw new Error("A captura não tem uma assinatura PNG válida.");
  }
  let offset = 8;
  let width = 0;
  let height = 0;
  let hasHeader = false;
  let hasImageData = false;
  let hasEnd = false;
  while (offset + 12 <= data.length) {
    const length = data.readUInt32BE(offset);
    const chunkEnd = offset + 12 + length;
    if (chunkEnd > data.length) throw new Error("O PNG contém um chunk incompleto.");
    const type = data.toString("ascii", offset + 4, offset + 8);
    const chunkData = data.subarray(offset + 8, offset + 8 + length);
    const expectedCrc = data.readUInt32BE(offset + 8 + length);
    if (crc32(data.subarray(offset + 4, offset + 8 + length)) !== expectedCrc) {
      throw new Error("O PNG contém um CRC de chunk inválido.");
    }
    if (!hasHeader) {
      if (type !== "IHDR" || length !== 13) throw new Error("O PNG não começa com um IHDR válido.");
      width = chunkData.readUInt32BE(0);
      height = chunkData.readUInt32BE(4);
      hasHeader = true;
    } else if (type === "IHDR") {
      throw new Error("O PNG contém mais de um IHDR.");
    }
    if (type === "IDAT") hasImageData = true;
    offset = chunkEnd;
    if (type === "IEND") {
      if (length !== 0) throw new Error("O chunk IEND do PNG deve estar vazio.");
      hasEnd = true;
      break;
    }
  }
  if (!hasHeader || !hasImageData || !hasEnd || offset !== data.length) {
    throw new Error("O PNG está incompleto ou contém dados após IEND.");
  }
  return { width, height };
}

function canonicalJson(value) {
  if (Array.isArray(value)) return "[" + value.map(canonicalJson).join(",") + "]";
  if (value && typeof value === "object") {
    return "{" + Object.keys(value).sort().map((key) => JSON.stringify(key) + ":" + canonicalJson(value[key])).join(",") + "}";
  }
  return JSON.stringify(value);
}

function validateCaptureParameters(capture, manifest) {
  if (capture?.schemaVersion !== 1 || !["saved", "draft"].includes(capture.origin)) {
    throw new Error("Origem ou versão da captura inválida.");
  }
  if (capture.generationId !== manifest.generationId) throw staleDocumentError("A captura pertence a outra geração de preview.");
  validateDocument(capture.document);
  assertDocumentMatchesManifest(capture.document, manifest);

  const clip = manifest.clips?.find((item) => item.id === capture.clipId);
  if (!clip) throw staleDocumentError("O clip capturado não pertence à geração atual.");
  const durationSeconds = Number(clip.durationSeconds);
  if (!Number.isFinite(capture.timeSeconds) || capture.timeSeconds < 0 ||
      Number.isFinite(durationSeconds) && capture.timeSeconds > durationSeconds) {
    throw new Error("O instante está fora do intervalo do clip.");
  }
  if (!["detail", "context"].includes(capture.cameraPreset)) throw new Error("Preset de câmera inválido.");
  const { width, height } = capture;
  if (!Number.isInteger(width) || !Number.isInteger(height) || width < 320 || height < 320 ||
      width > 1920 || height > 1080 || width * height > MAX_CAPTURE_PIXELS) {
    throw new Error("Dimensões da captura fora do limite permitido.");
  }
  return clip;
}

function validateCaptureRequest(capture, manifest) {
  const clip = validateCaptureParameters(capture, manifest);
  const { width, height } = capture;
  if (!capture.camera || [capture.camera.position, capture.camera.target].some((vector) =>
    !Array.isArray(vector) || vector.length !== 3 || vector.some((value) => !Number.isFinite(value))) ||
      !Number.isFinite(capture.camera.fov) || capture.camera.fov <= 0 || capture.camera.fov >= 180) {
    throw new Error("A câmera deve informar posição, alvo e FOV finitos.");
  }
  if (typeof capture.pngBase64 !== "string" || capture.pngBase64.length === 0) {
    throw new Error("O PNG está vazio.");
  }
  if (capture.pngBase64.length > Math.ceil(MAX_CAPTURE_BYTES * 4 / 3) + 4) {
    const error = new Error("O PNG excede 8 MiB.");
    error.status = 413;
    throw error;
  }
  if (capture.pngBase64.length % 4 !== 0 || !/^[A-Za-z0-9+/]*={0,2}$/.test(capture.pngBase64)) {
    throw new Error("O PNG Base64 está mal codificado.");
  }
  const png = Buffer.from(capture.pngBase64, "base64");
  if (png.length > MAX_CAPTURE_BYTES) {
    const error = new Error("O PNG excede 8 MiB.");
    error.status = 413;
    throw error;
  }
  if (png.toString("base64") !== capture.pngBase64) throw new Error("O PNG Base64 não está em forma canônica.");
  const dimensions = pngDimensions(png);
  if (dimensions.width !== width || dimensions.height !== height) {
    throw new Error("As dimensões internas do PNG diferem das dimensões solicitadas.");
  }
  if (dimensions.width * dimensions.height > MAX_CAPTURE_PIXELS) {
    throw new Error("A captura excede o limite de 2 megapixels.");
  }
  return { png, clip };
}

async function writeCapture(capture, manifest, png, clip, sampleId = "collect_water") {
  let document;
  if (capture.origin === "saved") {
    let current;
    try {
      current = uuid.test(capture.document.id)
        ? (await readManaged(capture.document.id)).document
        : JSON.parse(await readFile(sampleDefinitions[sampleId].documentPath, "utf8"));
    } catch {
      throw staleDocumentError("Não há uma revisão salva disponível para esta captura.");
    }
    validateDocument(current);
    assertDocumentMatchesManifest(current, manifest);
    if (current.id !== capture.document.id || current.revision !== capture.document.revision ||
        current.generationId !== capture.document.generationId ||
        (current.sampleId && current.sampleId !== sampleId)) {
      throw staleDocumentError("A revisão salva mudou antes da captura.");
    }
    document = current;
  } else {
    document = capture.document;
  }

  const id = randomUUID();
  const fileName = id + ".png";
  const metadataName = id + ".json";
  const captureDirectory = join(previewRoot, "captures");
  const pngPath = join(captureDirectory, fileName);
  const metadataPath = join(captureDirectory, metadataName);
  const pngTemporary = pngPath + ".tmp";
  const metadataTemporary = metadataPath + ".tmp";
  const digest = sha256(png);
  const draftHash = capture.origin === "draft" ? sha256(Buffer.from(canonicalJson(document))) : null;
  const createdAtUtc = new Date().toISOString();
  const metadata = {
    schemaVersion: 1,
    id,
    createdAtUtc,
    origin: capture.origin,
    sampleId,
    document: { id: document.id, revision: document.revision || "", generationId: document.generationId },
    draftHash,
    generationId: manifest.generationId,
    clip: { id: clip.id, name: clip.name || clip.exportedName || clip.id },
    timeSeconds: capture.timeSeconds,
    cameraPreset: capture.cameraPreset,
    camera: capture.camera,
    width: capture.width,
    height: capture.height,
    sha256: digest,
  };
  await mkdir(captureDirectory, { recursive: true });
  if (await realpath(captureDirectory) !== captureDirectory) throw httpError(403, "Raiz de capturas inválida.");
  try {
    await writeFile(pngTemporary, png, { flag: "wx" });
    await writeFile(metadataTemporary, JSON.stringify(metadata, null, 2) + "\n", { flag: "wx" });
    await rename(pngTemporary, pngPath);
    await rename(metadataTemporary, metadataPath);
  } catch (error) {
    await Promise.all([rm(pngTemporary, { force: true }), rm(metadataTemporary, { force: true }),
      rm(pngPath, { force: true }), rm(metadataPath, { force: true })]);
    throw error;
  }
  return {
    id,
    pngPath: "captures/" + fileName,
    metadataPath: "captures/" + metadataName,
    sha256: digest,
    origin: capture.origin,
    document: metadata.document,
    draftHash,
    generationId: manifest.generationId,
    clipId: clip.id,
    timeSeconds: capture.timeSeconds,
    cameraPreset: capture.cameraPreset,
    width: capture.width,
    height: capture.height,
    createdAtUtc,
  };
}

function assertDocumentMatchesManifest(document, manifest) {
  const compatibleGenerations = Array.isArray(manifest.compatibleGenerations) ? manifest.compatibleGenerations : [];
  if (document.generationId !== manifest.generationId && !compatibleGenerations.includes(document.generationId)) {
    throw staleDocumentError("O documento pertence a uma geração incompatível de preview. Recrie ou recarregue o documento.");
  }
  const sameAsset = (reference, asset) => reference?.guid === asset?.guid && reference?.localFileId === asset?.localFileId;
  if (!sameAsset(document.character, manifest.character?.sourceAsset)) throw staleDocumentError("A identidade de personagem não corresponde ao manifesto atual.");
  const clip = manifest.clips?.find((item) => item.id === document.clip?.id);
  if (!clip || !sameAsset(document.clip, clip.sourceAsset)) throw staleDocumentError("A identidade de clip não corresponde ao manifesto atual.");
  const prop = manifest.props?.find((item) => item.id === document.prop?.id);
  if (!prop || !sameAsset(document.prop, prop.sourceAsset)) throw staleDocumentError("A identidade de prop não corresponde ao manifesto atual.");
  if (!manifest.bones?.some((bone) => bone.semanticId === document.bone?.semanticId && bone.nodePath === document.bone?.nodePath)) {
    throw staleDocumentError("O osso não corresponde ao manifesto atual.");
  }
}

function staleDocumentError(message) {
  const error = new Error(message);
  error.status = 409;
  return error;
}

function documentEtag(content) {
  return '"' + Buffer.from(content).toString("base64url") + '"';
}

function ifNoneMatchMatches(header, etag) {
  return typeof header === "string" && header.split(",").some((value) => value.trim() === "*" || value.trim() === etag);
}

function unavailableUnityStatus(reasonCode, snapshot = {}) {
  return { ...snapshot, schemaVersion: 1, status: "unavailable", reasonCode };
}

async function readUnityApplicationStatus(sampleId = "collect_water", documentId = "") {
  let snapshot;
  try {
    snapshot = JSON.parse(await readFile(unityStatusPath, "utf8"));
  } catch (error) {
    return unavailableUnityStatus(error.code === "ENOENT" ? "heartbeat_missing" : "heartbeat_invalid");
  }
  snapshot = sampleId === "collect_water"
    ? snapshot.applications?.find((application) => application.sampleId === sampleId) ?? snapshot
    : snapshot.applications?.find((application) => application.sampleId === sampleId) ??
      (snapshot.destination?.activityId === sampleDefinitions[sampleId]?.activityId ? snapshot : null);
  if (!snapshot) return unavailableUnityStatus("sample_application_missing");
  let currentDocument;
  if (documentId) {
    try {
      const managed = await readManaged(documentId);
      currentDocument = managed.document;
      if (currentDocument.sampleId !== sampleId) return unavailableUnityStatus("document_sample_mismatch", snapshot);
      snapshot = { ...snapshot, ...snapshot.destinationState, sampleId };
    } catch {
      return unavailableUnityStatus("saved_document_unavailable");
    }
  }
  const observedAt = Date.parse(snapshot.observedAtUtc);
  const age = Date.now() - observedAt;
  if (snapshot.schemaVersion !== 1 || !Number.isFinite(observedAt) || age < -1000 || age > UNITY_STATUS_TTL_MS) {
    return unavailableUnityStatus("heartbeat_expired", snapshot);
  }

  try {
    const sample = sampleDefinitions[sampleId];
    if (!sample) return unavailableUnityStatus("sample_unknown");
    const manifest = await manifestForDocument(currentDocument, sampleId);
    if (!currentDocument) {
      currentDocument = JSON.parse(await readFile(sample.documentPath, "utf8"));
      validateDocument(currentDocument);
    }
    assertDocumentMatchesManifest(currentDocument, manifest);
  } catch {
    return unavailableUnityStatus("saved_document_unavailable", snapshot);
  }
  const currentReference = snapshot.document ?? {};
  const sameRevision = documentId
    ? snapshot.appliedRevision === currentDocument.revision
    : currentReference.id === currentDocument.id && currentReference.revision === currentDocument.revision &&
      currentReference.generationId === currentDocument.generationId && snapshot.appliedRevision === currentDocument.revision;
  const destination = snapshot.destination ?? {};
  const correctBinding = destination.scenePath === "Assets/_Project/Scenes/Ilha_Principal.unity" &&
    destination.npcId === "world_ivo" && destination.activityId === sampleDefinitions[sampleId]?.activityId &&
    (snapshot.sampleId === undefined || snapshot.sampleId === sampleId) &&
    typeof destination.globalObjectId === "string" && destination.globalObjectId.length > 0;
  const hashMatches = typeof snapshot.currentStateHash === "string" && snapshot.currentStateHash.length > 0 &&
    snapshot.currentStateHash === snapshot.appliedStateHash;
  const verified = snapshot.status === "applied" && sameRevision && correctBinding && hashMatches;
  if (verified) return { ...snapshot, status: "applied", reasonCode: "" };
  if (snapshot.status === "unavailable" || !correctBinding) {
    return { ...snapshot, status: "unavailable", reasonCode: snapshot.reasonCode || "binding_unavailable" };
  }
  return { ...snapshot, status: "not_applied", reasonCode: sameRevision ?
    (snapshot.reasonCode || "state_mismatch") : "saved_document_mismatch" };
}

function serializeDocumentWrite(update) {
  const result = documentWriteQueue.then(update, update);
  documentWriteQueue = result.then(() => undefined, () => undefined);
  return result;
}

async function serializeManagedWrite(update) {
  return serializeDocumentWrite(async () => {
    await mkdir(documentsRoot, { recursive: true });
    if (await realpath(documentsRoot) !== documentsRoot) throw httpError(403, "Raiz de definições inválida.");
    const lockPath = join(documentsRoot, ".studio-write.lock");
    let lock;
    try {
      lock = await open(lockPath, "wx");
    } catch (error) {
      if (error.code === "EEXIST") throw httpError(409, "Outra operação de autoria está em andamento. Tente novamente.");
      throw error;
    }
    try {
      return await update();
    } finally {
      await lock.close();
      await rm(lockPath, { force: true });
    }
  });
}

async function readManaged(id) {
  if (!uuid.test(id)) throw httpError(400, "ID inválido.");
  try {
    const path = await safePath(documentsRoot, id + ".json");
    if (path !== join(documentsRoot, id + ".json")) throw httpError(403, "Caminho de definição inválido.");
    const content = await readFile(path, "utf8");
    const document = JSON.parse(content);
    if (document.id !== id || !sampleDefinitions[document.sampleId]) throw httpError(422, "Identidade da definição inválida.");
    return { document, etag: documentEtag(content) };
  } catch (error) {
    if (error.code === "ENOENT") throw httpError(404, "Definição não encontrada.");
    throw error;
  }
}

async function validateManaged(snapshot, sampleId, id) {
  if (!sampleDefinitions[sampleId]) throw httpError(400, "Amostra desconhecida.");
  const manifest = await manifestForDocument(snapshot, sampleId);
  const draft = { ...snapshot, id, sampleId };
  validateDocument(draft);
  assertDocumentMatchesManifest(draft, manifest);
  draft.generationId = manifest.generationId;
  return draft;
}

async function saveManaged(document) {
  await mkdir(documentsRoot, { recursive: true });
  if (await realpath(documentsRoot) !== documentsRoot) throw httpError(403, "Raiz de definições inválida.");
  document.revision = randomUUID();
  const content = JSON.stringify(document, null, 2) + "\n";
  const path = join(documentsRoot, document.id + ".json");
  const temporary = path + "." + randomUUID() + ".tmp";
  try {
    await writeFile(temporary, content, { flag: "wx" });
    await rename(temporary, path);
  } finally {
    await rm(temporary, { force: true });
  }
  return { document, etag: documentEtag(content) };
}

// One writer per root; queues are deliberately independent of attachment documents.
const actionUuid = /^[a-f0-9]{8}-[a-f0-9]{4}-[1-8][a-f0-9]{3}-[89ab][a-f0-9]{3}-[a-f0-9]{12}$/;
const actionQueues = new Map();
function actionLock(id, operation) {
  const previous = actionQueues.get(id) ?? Promise.resolve();
  const result = previous.then(operation, operation);
  const tail = result.then(() => undefined, () => undefined);
  actionQueues.set(id, tail);
  tail.then(() => { if (actionQueues.get(id) === tail) actionQueues.delete(id); });
  return result;
}
function actionError(status, field, message, code = null) {
  return Object.assign(httpError(status, message), { field, ...(code ? { code } : {}) });
}
async function readTimingCapabilities() {
  try { return JSON.parse(await readFile(timingCapabilitiesPath, "utf8")); } catch { return null; }
}
function exactFields(value, required, optional = [], field = "document") {
  if (!value || typeof value !== "object" || Array.isArray(value) ||
      required.some(key => !Object.hasOwn(value, key)) ||
      Object.keys(value).some(key => !required.includes(key) && !optional.includes(key))) {
    throw actionError(422, field, "Campos ausentes ou não suportados.");
  }
}
function identity(value, field, extra = []) {
  exactFields(value, ["guid", "localFileId", ...extra], [], field);
  if (!/^[a-f0-9]{32}$/.test(value.guid) || typeof value.localFileId !== "string" ||
      !/^-?(0|[1-9][0-9]*)$/.test(value.localFileId) ||
      BigInt(value.localFileId) < -(1n << 63n) || BigInt(value.localFileId) > (1n << 63n) - 1n)
    throw actionError(422, field, "Identidade Unity inválida.");
}
function canonical(value) {
  if (Array.isArray(value)) return "[" + value.map(canonical).join(",") + "]";
  if (value && typeof value === "object") return "{" + Object.keys(value).sort().map(key => JSON.stringify(key) + ":" + canonical(value[key])).join(",") + "}";
  // IEEE-754 bits avoid cross-runtime differences in decimal number formatting.
  if (typeof value === "number") {
    const bits = Buffer.allocUnsafe(8);
    bits.writeDoubleBE(value === 0 ? 0 : value);
    return "N" + bits.toString("hex");
  }
  return JSON.stringify(value);
}
function actionRevision(document) {
  const { revision, ...content } = document;
  return createHash("sha256").update(canonical(content)).digest("hex");
}
// Schema v3 (spec 109): prop opcional e eventos attach/detach ancorados a segmentos.
const actionEventTypes = ["attach", "detach"];
const propAnchorSemanticIds = ["RightHand", "LeftHand"];
function validateVector(value, length, field, positive = false) {
  if (!Array.isArray(value) || value.length !== length || value.some(component => !Number.isFinite(component)))
    throw actionError(422, field, "Vetor inválido: são esperados números finitos.");
  if (positive && value.some(component => component <= 0)) throw actionError(422, field, "A escala deve ser positiva.");
}
function validatePropShape(document) {
  const { prop, events } = document;
  if (prop === null) {
    if (!Array.isArray(events) || events.length) throw actionError(422, "events", "Eventos exigem um prop.");
    return;
  }
  // Spec 129: origem de template (source) só existe na v5 (e, por instância, na v7); é opcional.
  validatePropInstance(prop, "prop", document.schemaVersion === 5 || document.schemaVersion === 7);
}
// Forma de uma instância de prop (v3–v6: `prop`; v7: cada item de `props`). Spec 119 reaproveita a mesma regra.
function validatePropInstance(prop, field, allowSource) {
  exactFields(prop, ["id", "asset", "anchor", "fit"], allowSource ? ["source"] : [], field);
  if (prop.source !== undefined) validateTemplateSource(prop.source, `${field}.source`);
  if (!actionUuid.test(prop.id ?? "")) throw actionError(422, `${field}.id`, "ID de prop inválido.");
  identity(prop.asset, `${field}.asset`);
  exactFields(prop.anchor, ["semanticId", "nodePath"], [], `${field}.anchor`);
  if (!propAnchorSemanticIds.includes(prop.anchor.semanticId) || typeof prop.anchor.nodePath !== "string" || !prop.anchor.nodePath.trim())
    throw actionError(422, `${field}.anchor`, "A âncora deve ser RightHand ou LeftHand e incluir o caminho do osso.");
  exactFields(prop.fit, ["localPosition", "localRotation", "localScale", "localPivot"], [], `${field}.fit`);
  validateVector(prop.fit.localPosition, 3, `${field}.fit.localPosition`);
  validateVector(prop.fit.localRotation, 4, `${field}.fit.localRotation`);
  validateVector(prop.fit.localScale, 3, `${field}.fit.localScale`, true);
  validateVector(prop.fit.localPivot, 3, `${field}.fit.localPivot`);
  if (Math.hypot(...prop.fit.localRotation) < 1e-8) throw actionError(422, `${field}.fit.localRotation`, "Quaternion nulo.");
}
// Schema v7 (spec 119): `props` com 2 a 3 instâncias e eventos por `propInstanceId`, incluindo transfer.
// Regra de linha do tempo (mão, iteração, ordem) vem de checkPropEvents em action-event-state.js.
const actionPropIdsOf = (document) => (document.schemaVersion >= 7 ? document.props : document.prop ? [document.prop] : []).map((prop) => prop.id);
function validatePropsV7(document) {
  const { props, events } = document;
  if (!Array.isArray(props) || props.length < 2 || props.length > PROP_MAX_INSTANCES)
    throw actionError(422, "props", `A versão 7 exige de 2 a ${PROP_MAX_INSTANCES} instâncias de prop; com uma só, a ação fica na versão 5 ou 6.`);
  props.forEach((prop, index) => validatePropInstance(prop, `props[${index}]`, true));
  if (new Set(props.map((prop) => prop.id)).size !== props.length) throw actionError(422, "props", "IDs de instância de prop devem ser únicos.");
  if (!Array.isArray(events)) throw actionError(422, "events", "Lista de eventos obrigatória.");
  const propIds = new Set(props.map((prop) => prop.id));
  const ids = new Set();
  const segmentById = new Map(document.segments.map((segment) => [segment.id, segment]));
  const parsed = events.map((event, index) => {
    const field = `events[${index}]`;
    const base = ["id", "propInstanceId", "type", "segmentId", "clipTimeSeconds"];
    exactFields(event, event?.type === "transfer" ? [...base, "toAnchor", "toFit"] : base, [], field);
    if (!actionUuid.test(event.id ?? "") || ids.has(event.id)) throw actionError(422, `${field}.id`, "ID de evento inválido ou repetido.");
    ids.add(event.id);
    if (!propIds.has(event.propInstanceId)) throw actionError(422, `${field}.propInstanceId`, "Evento referencia outra instância de prop.");
    if (!["attach", "detach", "transfer"].includes(event.type)) throw actionError(422, `${field}.type`, "Tipo de evento não suportado.");
    const segment = segmentById.get(event.segmentId);
    if (!segment) throw actionError(422, `${field}.segmentId`, "O segmento do evento não existe na sequência.");
    // Spec 128: eventos de prop só se ancoram em clip (o prop atravessa o deslocamento).
    if (isGotoSegment(segment)) throw actionError(422, `${field}.segmentId`, "Evento só existe em segmento de clip: o prop atravessa o deslocamento.");
    let local;
    try { local = clipTimeToEffective(segment, event.clipTimeSeconds); }
    catch (error) { throw actionError(422, `${field}.clipTimeSeconds`, error.message); }
    if (event.type === "transfer") {
      exactFields(event.toAnchor, ["semanticId", "nodePath"], [], `${field}.toAnchor`);
      if (!propAnchorSemanticIds.includes(event.toAnchor.semanticId) || typeof event.toAnchor.nodePath !== "string" || !event.toAnchor.nodePath.trim())
        throw actionError(422, `${field}.toAnchor`, "O destino da transferência deve ser RightHand ou LeftHand com o caminho do osso.");
      exactFields(event.toFit, ["localPosition", "localRotation", "localScale", "localPivot"], [], `${field}.toFit`);
      validateVector(event.toFit.localPosition, 3, `${field}.toFit.localPosition`);
      validateVector(event.toFit.localRotation, 4, `${field}.toFit.localRotation`);
      validateVector(event.toFit.localScale, 3, `${field}.toFit.localScale`, true);
      validateVector(event.toFit.localPivot, 3, `${field}.toFit.localPivot`);
      if (Math.hypot(...event.toFit.localRotation) < 1e-8) throw actionError(422, `${field}.toFit.localRotation`, "Quaternion nulo.");
    }
    return { ...event, localTimeSeconds: local, field };
  });
  const effective = document.segments.map((segment) => ({
    id: segment.id, phase: segment.phase ?? "execute", durationSeconds: isGotoSegment(segment) ? segment.previewSeconds : segment.durationSeconds,
  }));
  // A capacidade transfer é checada no catálogo (aceita aqui para a forma e a linha do tempo).
  try {
    checkPropEvents(effective, props.map((prop) => ({ id: prop.id, anchor: prop.anchor, fit: prop.fit })), parsed,
      { transferEnabled: true, repeatOnce: document.repeat?.mode === "once" });
  } catch (error) {
    if (error instanceof PropEventError) throw actionError(422, error.eventIndex === null ? "events" : `events[${error.eventIndex}]`, error.message);
    throw error;
  }
}
// Spec 119: transfer exige capacidade aprovada no arquivo da geração e rig (mesmo gate da 118).
async function checkTransferCapability(document, status) {
  const transfers = document.events.map((event, index) => ({ event, index })).filter(({ event }) => event.type === "transfer");
  if (transfers.length) await requireTimingCapability("transfer", document, status, `events[${transfers[0].index}].type`);
}
function validateEventsShape(document, segmentTimes) {
  const { prop, events } = document;
  if (!Array.isArray(events)) throw actionError(422, "events", "Lista de eventos obrigatória.");
  if (events.length !== 2) throw actionError(422, "events", "Com prop, a ação exige exatamente um attach e um detach.");
  const ids = new Set(), types = new Set(), globals = new Map();
  events.forEach((event, index) => {
    const field = `events[${index}]`;
    exactFields(event, ["id", "propInstanceId", "type", "segmentId", "localTimeSeconds"], [], field);
    if (!actionUuid.test(event.id ?? "") || ids.has(event.id)) throw actionError(422, `${field}.id`, "ID de evento inválido ou repetido.");
    ids.add(event.id);
    if (event.propInstanceId !== prop.id) throw actionError(422, `${field}.propInstanceId`, "Evento referencia outra instância de prop.");
    if (!actionEventTypes.includes(event.type)) throw actionError(422, `${field}.type`, "Tipo de evento não suportado.");
    if (types.has(event.type)) throw actionError(422, `${field}.type`, "Cada tipo de evento aparece uma vez nesta versão.");
    types.add(event.type);
    const segment = segmentTimes.get(event.segmentId);
    if (!segment) throw actionError(422, `${field}.segmentId`, "O segmento do evento não existe na sequência.");
    if (!Number.isFinite(event.localTimeSeconds) || event.localTimeSeconds < 0 || event.localTimeSeconds > segment.duration)
      throw actionError(422, `${field}.localTimeSeconds`, "Tempo local fora da duração do segmento.");
    globals.set(event.type, segment.start + event.localTimeSeconds);
  });
  if (!types.has("attach") || !types.has("detach")) throw actionError(422, "events", "A ação exige um attach e um detach.");
  const attach = globals.get("attach"), detach = globals.get("detach");
  if (Math.abs(attach - detach) < 1e-9) throw actionError(422, "events", "Attach e detach não podem ocupar o mesmo tempo global.");
  if (attach > detach) throw actionError(422, "events", "O attach deve preceder o detach na sequência.");
}
function normalizeActionProp(document) {
  if (document.schemaVersion < 3) return;
  const unit = (fit) => { const length = Math.hypot(...fit.localRotation); fit.localRotation = fit.localRotation.map(value => value / length); };
  for (const prop of document.schemaVersion >= 7 ? document.props : document.prop ? [document.prop] : []) unit(prop.fit);
  // Spec 119: o destino de cada transfer também é quaternion unitário.
  for (const event of document.events ?? []) if (event.type === "transfer") unit(event.toFit);
}
// Schema v4 (spec 114): fases por segmento, repetição e eventos repetidos por iteração.
const lifecyclePhaseRank = { enter: 0, execute: 1, exit: 2 };
const lifecycleMaxSegments = 6;
const lifecycleMaxPerPhase = 3;
const lifecycleMaxCount = 100;
const lifecycleMaxWaitSeconds = 30;
function validateRepeat(repeat) {
  exactFields(repeat, ["mode", "count", "stop"], [], "repeat");
  if (repeat.mode === "once") {
    if (repeat.count !== null || repeat.stop !== null) throw actionError(422, "repeat", "Repetição once não aceita contagem nem término.");
    return;
  }
  if (repeat.mode === "count") {
    if (!Number.isInteger(repeat.count) || repeat.count < 1 || repeat.count > lifecycleMaxCount)
      throw actionError(422, "repeat.count", "Contagem deve ser inteiro de 1 a 100.");
    if (repeat.stop !== null) throw actionError(422, "repeat.stop", "Repetição count não aceita política de término.");
    return;
  }
  if (repeat.mode !== "until_stop") throw actionError(422, "repeat.mode", "Modo de repetição deve ser once, count ou until_stop.");
  if (repeat.count !== null) throw actionError(422, "repeat.count", "until_stop não aceita contagem.");
  exactFields(repeat.stop, ["maxWaitSeconds", "onDeadline"], [], "repeat.stop");
  const maxWait = repeat.stop.maxWaitSeconds;
  if (!Number.isFinite(maxWait) || maxWait <= 0 || maxWait > lifecycleMaxWaitSeconds)
    throw actionError(422, "repeat.stop.maxWaitSeconds", "Prazo máximo de término deve estar em (0, 30] segundos.");
  if (repeat.stop.onDeadline !== "cut_to_exit") throw actionError(422, "repeat.stop.onDeadline", "Regra de corte não suportada nesta versão.");
}
function validateLifecyclePhases(segments) {
  let last = 0;
  const counts = [0, 0, 0];
  segments.forEach((segment, index) => {
    const rank = lifecyclePhaseRank[segment.phase];
    if (rank === undefined) throw actionError(422, `segments[${index}].phase`, "Fase deve ser enter, execute ou exit.");
    if (rank < last) throw actionError(422, `segments[${index}].phase`, "As fases devem ser contíguas e ordenadas: enter, execute, exit.");
    last = rank;
    counts[rank] += 1;
    if (counts[rank] > lifecycleMaxPerPhase) throw actionError(422, `segments[${index}].phase`, "Cada fase aceita no máximo três segmentos.");
  });
  if (counts[1] === 0) throw actionError(422, "segments", "A execução precisa de ao menos um segmento.");
}
// Schema v5 (spec 118): velocidade, trecho e transição por segmento. Regras de forma; capacidades são checadas no catálogo.
function validateV5Segment(segment, field) {
  exactFields(segment.transitionIn ?? {}, segment.transitionIn?.kind === "crossfade" ? ["kind", "durationSeconds"] : ["kind"], [], `${field}.transitionIn`);
  try { validateSegmentTiming(segment); }
  catch (error) {
    const sub = /Velocidade/.test(error.message) ? "speed" : /transi|Crossfade|Corte/i.test(error.message) ? "transitionIn" : "clipIn";
    throw actionError(422, `${field}.${sub}`, error.message);
  }
  const expected = (segment.clipOut - segment.clipIn) / segment.speed;
  if (!Number.isFinite(segment.durationSeconds) || Math.abs(segment.durationSeconds - expected) > 1e-6)
    throw actionError(422, `${field}.durationSeconds`, "Duração efetiva difere de (fim − início) / velocidade.");
}
// Layout de transições v5: crossfade só entre segmentos da mesma fase, nunca no primeiro segmento da fase,
// e nenhum evento dentro da janela de mistura.
function validateV5Transitions(document) {
  const phaseStart = new Set();
  document.segments.forEach((segment, index) => {
    if (index === 0 || segment.phase !== document.segments[index - 1].phase) phaseStart.add(index);
  });
  document.segments.forEach((segment, index) => {
    if (segment.transitionIn?.kind !== "crossfade") return;
    if (phaseStart.has(index)) throw actionError(422, `segments[${index}].transitionIn`, "Crossfade não cruza fases nem a primeira iteração.");
    // Spec 128: crossfade não atravessa um deslocamento (a sobreposição precisaria de dois clips).
    if (isGotoSegment(document.segments[index - 1])) throw actionError(422, `segments[${index}].transitionIn`, "Crossfade não cruza um deslocamento.");
  });
  let layout;
  try { layout = layoutSequence(document.segments.map(segment => ({ durationSeconds: isGotoSegment(segment) ? segment.previewSeconds : segment.durationSeconds, transitionIn: segment.transitionIn ?? { kind: "cut" } }))); }
  catch (error) { throw actionError(422, "segments", error.message); }
  const starts = layout.starts;
  document.events.forEach((event, eventIndex) => {
    const index = document.segments.findIndex(segment => segment.id === event.segmentId);
    const local = clipTimeToEffective(document.segments[index], event.clipTimeSeconds);
    if (eventInCrossfadeWindow(layout, starts[index] + local))
      throw actionError(422, `events[${eventIndex}].clipTimeSeconds`, "Evento dentro da janela de crossfade não é aceito nesta versão.");
  });
}
// Eventos v4: por fase, em ordem de segmento e tempo local; o estado do prop no início de cada iteração
// deve ser igual ao do fim dela, e a saída termina desanexada (mesma regra do estado de ciclo).
function validateLifecycleEvents(document) {
  const { prop, events, segments } = document;
  if (!Array.isArray(events)) throw actionError(422, "events", "Lista de eventos obrigatória.");
  const segmentIndex = new Map(segments.map((segment, index) => [segment.id, { index, segment }]));
  const ids = new Set();
  const parsed = events.map((event, index) => {
    const field = `events[${index}]`;
    const v5 = document.schemaVersion >= 5;
    exactFields(event, ["id", "propInstanceId", "type", "segmentId", v5 ? "clipTimeSeconds" : "localTimeSeconds"], [], field);
    if (!actionUuid.test(event.id ?? "") || ids.has(event.id)) throw actionError(422, `${field}.id`, "ID de evento inválido ou repetido.");
    ids.add(event.id);
    if (event.propInstanceId !== prop.id) throw actionError(422, `${field}.propInstanceId`, "Evento referencia outra instância de prop.");
    if (!actionEventTypes.includes(event.type)) throw actionError(422, `${field}.type`, "Tipo de evento não suportado.");
    const found = segmentIndex.get(event.segmentId);
    if (!found) throw actionError(422, `${field}.segmentId`, "O segmento do evento não existe na sequência.");
    // Spec 128: eventos de prop só se ancoram em clip; o prop atravessa o deslocamento sem evento nele.
    if (isGotoSegment(found.segment)) throw actionError(422, `${field}.segmentId`, "Evento só existe em segmento de clip: o prop atravessa o deslocamento.");
    let local;
    if (v5) {
      // v5 (spec 118): o evento é guardado em tempo do clip; fora do trecho o documento é recusado, nunca descartado.
      try { local = clipTimeToEffective(found.segment, event.clipTimeSeconds); }
      catch (error) { throw actionError(422, `${field}.clipTimeSeconds`, error.message); }
    } else {
      if (!Number.isFinite(event.localTimeSeconds) || event.localTimeSeconds < 0 || event.localTimeSeconds > found.segment.durationSeconds)
        throw actionError(422, `${field}.localTimeSeconds`, "Tempo local fora da duração do segmento.");
      local = event.localTimeSeconds;
    }
    return { type: event.type, index: found.index, local, phase: found.segment.phase, field };
  });
  const byPhase = { enter: [], execute: [], exit: [] };
  for (const item of parsed) byPhase[item.phase].push(item);
  for (const list of Object.values(byPhase)) {
    list.sort((a, b) => a.index - b.index || a.local - b.local);
    for (let i = 1; i < list.length; i += 1) {
      if (list[i].index === list[i - 1].index && Math.abs(list[i].local - list[i - 1].local) < 1e-9)
        throw actionError(422, list[i].field, "Dois eventos não podem ocupar o mesmo tempo no mesmo segmento.");
    }
  }
  const step = (attached, item) => {
    if (item.type === "attach") {
      if (attached) throw actionError(422, item.field, "Attach com prop já anexado.");
      return true;
    }
    if (!attached) throw actionError(422, item.field, "Detach sem prop anexado.");
    return false;
  };
  let state = false;
  for (const item of byPhase.enter) state = step(state, item);
  const iterationStart = state;
  for (const item of byPhase.execute) state = step(state, item);
  if (state !== iterationStart) throw actionError(422, "events", "Eventos de execução devem deixar o prop no estado inicial de cada iteração; anexo sem detach na mesma iteração acumularia.");
  for (const item of byPhase.exit) state = step(state, item);
  if (state) throw actionError(422, "events", "Ao fim da saída o prop deve estar desanexado.");
}
// Spec 129: cópia do ajuste de um template (.tooluse). Só guarda de onde veio; o template não é lido aqui.
const anyUuid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
function validateTemplateSource(source, field) {
  exactFields(source, ["kind", "templateId", "revision"], [], field);
  if (source.kind !== "tooluse") throw actionError(422, `${field}.kind`, "Origem desconhecida.");
  if (!anyUuid.test(source.templateId ?? "")) throw actionError(422, `${field}.templateId`, "ID de template inválido.");
  if (!anyUuid.test(source.revision ?? "")) throw actionError(422, `${field}.revision`, "Revisão de template inválida.");
}
// Deslocamento (spec 128): erros do módulo action-goto.js viram 422 com o mesmo campo.
function gotoError(error, status = 422) {
  if (error instanceof GotoRuleError) return actionError(status, error.field, error.message, error.code);
  return error;
}
async function readLocationDocument() {
  try { return JSON.parse(await readFile(locationsPath, "utf8")); } catch { return null; }
}
function validateActionShape(document, requireRevision = false) {
  const baseFields = ["schemaVersion", "id", "name", "catalogGenerationId", "rig", "segments"];
  const versionFields = { 1: [], 2: [], 3: ["prop", "events"], 4: ["prop", "events", "repeat"], 5: ["prop", "events", "repeat"], 6: ["prop", "events", "repeat"], 7: ["props", "events", "repeat"] };
  if (!Object.hasOwn(versionFields, document.schemaVersion)) throw actionError(422, "schemaVersion", "Versão não suportada.");
  exactFields(document, [...baseFields, ...versionFields[document.schemaVersion]], ["revision"]);
  if (!actionUuid.test(document.id ?? "")) throw actionError(422, "id", "ID inválido.");
  if (typeof document.name !== "string" || !document.name.trim()) throw actionError(422, "name", "Nome obrigatório.");
  if (!/^[a-f0-9]{32}$/.test(document.catalogGenerationId ?? "")) throw actionError(422, "catalogGenerationId", "Geração inválida.");
  identity(document.rig, "rig", ["signature"]);
  if (!/^[a-f0-9]{64}$/.test(document.rig.signature ?? "")) throw actionError(422, "rig.signature", "Assinatura inválida.");
  const maxSegments = document.schemaVersion >= 4 ? lifecycleMaxSegments : 3;
  const segmentCountValid = Array.isArray(document.segments) && (document.schemaVersion === 1
    ? document.segments.length === 1 : document.segments.length >= 1 && document.segments.length <= maxSegments);
  if (!segmentCountValid) throw actionError(422, "segments", document.schemaVersion === 1
    ? "Exatamente um segmento é obrigatório." : `A sequência deve conter de um a ${maxSegments} segmentos.`);
  const segmentIds = new Set();
  document.segments.forEach((segment, index) => {
    const field = `segments[${index}]`;
    if (!actionUuid.test(segment?.id ?? "")) throw actionError(422, `${field}.id`, "ID de segmento inválido.");
    if (segmentIds.has(segment.id)) throw actionError(422, `${field}.id`, "IDs de segmento devem ser únicos.");
    segmentIds.add(segment.id);
    if (isGotoSegment(segment)) {
      // Spec 128: deslocamento só existe a partir da v6; a regra de sequência é checada depois do laço.
      if (document.schemaVersion < GOTO_SCHEMA_VERSION) throw actionError(422, field, "Deslocamento exige a versão 6 da ação.");
      try { validateGotoSegmentShape(segment, field); } catch (error) { throw gotoError(error); }
      return;
    }
    if (segment.kind !== undefined && segment.kind !== "clip") throw actionError(422, `${field}.kind`, "Tipo de segmento desconhecido.");
    const v5Plus = document.schemaVersion >= 5;
    const segmentFields = v5Plus ? ["id", "clip", "durationSeconds", "playback", "speed", "phase", "clipIn", "clipOut", "transitionIn"]
      : document.schemaVersion === 4 ? ["id", "clip", "durationSeconds", "playback", "speed", "phase"] : ["id", "clip", "durationSeconds", "playback", "speed"];
    exactFields(segment, segmentFields, [...(v5Plus ? ["source"] : []), ...(document.schemaVersion >= GOTO_SCHEMA_VERSION ? ["kind"] : [])], field);
    if (segment.source !== undefined) validateTemplateSource(segment.source, `${field}.source`);
    identity(segment.clip, `${field}.clip`);
    if (!Number.isFinite(segment.durationSeconds) || segment.durationSeconds <= 0) throw actionError(422, `${field}.durationSeconds`, "Duração inválida.");
    if (segment.playback !== "once") throw actionError(422, `${field}.playback`, "Playback não suportado.");
    if (!v5Plus && segment.speed !== 1) throw actionError(422, `${field}.speed`, "Velocidade só existe a partir da v5.");
    if (v5Plus) validateV5Segment(segment, field);
  });
  if (document.schemaVersion >= 4) {
    validateLifecyclePhases(document.segments);
    validateRepeat(document.repeat);
  }
  if (document.schemaVersion >= GOTO_SCHEMA_VERSION) {
    // Spec 128: a v6 existe só com ao menos um deslocamento; sem ele a ação volta à v5 (não há v6 vazia).
    // Spec 119: a v7 só existe com várias instâncias e pode ter deslocamento ou não.
    if (document.schemaVersion === GOTO_SCHEMA_VERSION && !hasGoto(document.segments)) throw actionError(422, "schemaVersion", "A versão 6 exige ao menos um deslocamento: sem ele, a ação fica na versão 5.");
    if (hasGoto(document.segments)) {
      try { validateGotoSequence(document.segments, { repeat: document.repeat }); } catch (error) { throw gotoError(error); }
    }
  }
  if (document.schemaVersion >= 7) {
    validatePropsV7(document);
    validateV5Transitions(document);
  } else if (document.schemaVersion >= 3) {
    const segmentTimes = new Map();
    let cursor = 0;
    for (const segment of document.segments) {
      const duration = isGotoSegment(segment) ? segment.previewSeconds : segment.durationSeconds;
      segmentTimes.set(segment.id, { start: cursor, duration });
      cursor += duration;
    }
    validatePropShape(document);
    if (document.prop === null) {
      if (!Array.isArray(document.events) || document.events.length) throw actionError(422, "events", "Eventos exigem um prop.");
    } else if (document.schemaVersion >= 4) {
      validateLifecycleEvents(document);
      if (document.schemaVersion >= 5) validateV5Transitions(document);
    }
    else validateEventsShape(document, segmentTimes);
  }
  if ((requireRevision || Object.hasOwn(document, "revision")) && !/^[a-f0-9]{64}$/.test(document.revision ?? "")) throw actionError(422, "revision", "Revisão inválida.");
}
// Gate Unity por capacidade (spec 118): só aceita o que o arquivo versionado aprova para esta geração e rig.
async function requireTimingCapability(name, document, status, field) {
  const capabilities = await readTimingCapabilities();
  const entry = capabilities?.capabilities?.[name];
  const sameGeneration = capabilities?.generationId === document.catalogGenerationId && capabilities?.rigSignature === document.rig.signature;
  if (!entry?.enabled || !sameGeneration)
    throw actionError(status, field, `Capacidade de tempo "${name}" não aprovada para esta geração e rig (medição preview × Unity pendente).`, "unsupported_timing_capability");
}
async function validateActionCatalog(document, status = 422) {
  let catalog;
  try { catalog = await readSourceCatalog(); } catch { throw actionError(status, "catalogGenerationId", "Catálogo indisponível ou inválido."); }
  // Spec 131: geração diferente só recusa se rig, clipes ou props usados pela ação mudaram (motivo específico).
  const compat = catalogCompatibility(document, catalog);
  if (!compat.compatible) throw actionError(status, compat.field, compat.reason);
  for (let index = 0; index < document.segments.length; index += 1) {
    const segment = document.segments[index];
    const field = `segments[${index}]`;
    if (isGotoSegment(segment)) continue;
    const item = catalog.items.find(entry => entry.type === "animation" && entry.id === segment.clip.guid + ":" + segment.clip.localFileId);
    if (!item || item.status !== "ready" || item.sourceAsset?.guid !== segment.clip.guid || item.sourceAsset?.localFileId !== segment.clip.localFileId)
      throw actionError(status, `${field}.clip`, "Animação ausente ou indisponível.");
    // Spec 129: clip em loop só na v5 e só na fase Execução (cada iteração toca o clip uma vez).
    if (item.loop === true && document.schemaVersion < 5)
      throw actionError(status, `${field}.clip`, "Animações em loop não são suportadas nesta versão.");
    if (item.loop === true && segment.phase !== "execute")
      throw actionError(status, `${field}.clip`, "Animação em loop só é aceita na fase Execução: ela toca uma vez por iteração.");
    if (item.character?.guid !== document.rig.guid || item.character?.localFileId !== document.rig.localFileId || item.rigSignature !== document.rig.signature)
      throw actionError(status, "rig", "Rig incompatível com a animação.");
    if (document.schemaVersion >= 5) {
      if (segment.clipOut > item.durationSeconds + 1e-4) throw actionError(status, `${field}.clipOut`, "O fim do trecho passa da duração do clip no catálogo.");
      // Crossfade adiado para o backlog (decisão 01/12/2026): recusado sempre, mesmo com capacidade no arquivo.
      if (segment.transitionIn?.kind === "crossfade")
        throw actionError(status, `${field}.transitionIn`, "Crossfade adiado: o runtime de mistura ainda não existe (backlog).", "unsupported_timing_capability");
      const uses = [
        ["speed", segment.speed !== 1],
        ["trim", segment.clipIn > 0 || segment.clipOut < item.durationSeconds - 1e-4],
      ];
      for (const [name, used] of uses) if (used) await requireTimingCapability(name, document, status, `${field}.${name}`);
    } else if (item.durationSeconds !== segment.durationSeconds) throw actionError(status, `${field}.durationSeconds`, "Duração difere do catálogo.");
    for (const [propIndex, prop] of (document.schemaVersion >= 7 ? document.props : document.prop ? [document.prop] : []).entries()) {
      if (!item.bones?.some(bone => bone.semanticId === prop.anchor.semanticId && bone.nodePath === prop.anchor.nodePath))
        throw actionError(status, document.schemaVersion >= 7 ? `props[${propIndex}].anchor` : "prop.anchor", "A âncora do prop não existe no rig da ação.");
    }
    // Spec 119: o destino de transfer precisa existir no rig do clip em que o evento acontece.
    for (const [eventIndex, event] of (document.events ?? []).entries()) {
      if (event.type !== "transfer" || event.segmentId !== segment.id) continue;
      if (!item.bones?.some(bone => bone.semanticId === event.toAnchor.semanticId && bone.nodePath === event.toAnchor.nodePath))
        throw actionError(status, `events[${eventIndex}].toAnchor`, "O destino da transferência não existe no rig do clip.");
    }
  }
  if (document.segments.some(isGotoSegment)) {
    // Spec 128: lista indisponível = aviso (no log) e aceita; lista presente = destino precisa existir como ponto.
    const index = locationIndex(await readLocationDocument());
    if (!index) console.warn(JSON.stringify({ action: document.id, warning: "locations_unavailable" }));
    else document.segments.forEach((segment, position) => {
      if (!isGotoSegment(segment)) return;
      try { validateDestination(segment.destination, index, `segments[${position}].destination`); }
      catch (error) { throw gotoError(error, status); }
    });
  }
  const instances = document.schemaVersion >= 7 ? document.props : document.prop ? [document.prop] : [];
  instances.forEach(({ asset }, index) => {
    const field = document.schemaVersion >= 7 ? `props[${index}].asset` : "prop.asset";
    const propItem = catalog.items.find(entry => entry.type === "prop" && entry.id === asset.guid + ":" + asset.localFileId);
    if (!propItem || propItem.status !== "ready" || propItem.sourceAsset?.guid !== asset.guid || propItem.sourceAsset?.localFileId !== asset.localFileId)
      throw actionError(status, field, "Prop ausente ou indisponível no catálogo.");
  });
  if (document.schemaVersion >= 7) await checkTransferCapability(document, status);
}
async function ensureActionsRoot() {
  await mkdir(actionsRoot, { recursive: true });
  if (await realpath(actionsRoot) !== actionsRoot) throw actionError(403, "root", "Raiz de ações inválida.");
}
async function readAction(id) {
  if (!actionUuid.test(id)) throw actionError(400, "id", "ID inválido.");
  try {
    await ensureActionsRoot();
    const path = await safePath(actionsRoot, id + ".json");
    if (path !== join(actionsRoot, id + ".json")) throw actionError(403, "id", "Arquivo de ação inválido.");
    const document = JSON.parse(await readFile(path, "utf8"));
    validateActionShape(document, true);
    if (document.id !== id || actionRevision(document) !== document.revision) throw actionError(409, "revision", "Integridade da ação alterada externamente.");
    return document;
  } catch (error) {
    if (error.code === "ENOENT") throw actionError(404, "id", "Ação não encontrada.");
    if (error instanceof SyntaxError) throw actionError(409, "document", "Documento persistido inválido.");
    throw error;
  }
}
async function saveAction(document) {
  await ensureActionsRoot();
  const path = join(actionsRoot, document.id + ".json");
  const temporary = path + "." + randomUUID() + ".tmp";
  try {
    await writeFile(temporary, JSON.stringify(document, null, 2) + "\n", { flag: "wx" });
    await rename(temporary, path);
  } finally { await rm(temporary, { force: true }); }
}
// Spec 129 (T007): decide e monta a ação com o template. Recusas trazem campo e motivo; a escala vem do catálogo.
async function planActionTemplate(current, body) {
  if (!body || typeof body !== "object") throw actionError(400, "body", "Corpo inválido.");
  if (!["clip-prop", "prop", "clip"].includes(body.mode)) throw actionError(422, "mode", "Modo: clip-prop, prop ou clip.");
  if (body.mode !== "prop" && !["enter", "execute", "exit"].includes(body.phase)) throw actionError(422, "phase", "Escolha a fase: enter, execute ou exit.");
  let template;
  try { template = (await templateStore.read(body.template)).document; }
  catch (error) { throw actionError(error instanceof TemplateError ? error.status : 422, "template", error.message); }
  const catalog = await readSourceCatalog();
  // Spec 131: a ação só recusa template se o que ela usa mudou no catálogo (mesmo predicado da validação).
  const compat = catalogCompatibility(current, catalog);
  if (!compat.compatible) throw actionError(422, compat.field, compat.reason);
  const animation = catalog.items.find(item => item.type === "animation" && item.id === template.animation.guid + ":" + template.animation.localFileId);
  if (!animation || animation.status !== "ready") throw actionError(422, "template.animation", "O clip deste template não está pronto na geração atual.");
  if (animation.character?.guid !== current.rig.guid || animation.character?.localFileId !== current.rig.localFileId || animation.rigSignature !== current.rig.signature)
    throw actionError(422, "rig", "O clip do template é de outro rig desta ação.");
  const handScale = catalogHandScale(catalog.items, animation.character, template.hand);
  if (!(handScale > 0)) throw actionError(422, "handScale", "Escala da mão ausente no catálogo deste modelo: prepare o personagem de novo.", "hand_scale_unavailable");
  const plan = planTemplateAddition({ template, animation, draftProps: propInstancesOf(current), mode: body.mode, phase: body.phase ?? null, handScale });
  if (!plan.ok) throw actionError(422, "template", plan.message, plan.offerClipOnly ? "prop_conflict" : "template_refused");
  try { return applyTemplateAddition(current, plan, animation, { maxSegments: lifecycleMaxSegments }); }
  catch (error) { if (error instanceof RangeError) throw actionError(422, "segments", error.message); throw error; }
}
const interactionProfiles = new InteractionProfileService({ root: dataRoot, catalog: readInteractionCatalog, dependencyLookup: readInteractionDependencies });
// Catálogo exportado pelo Unity: prefabs interativos, ações publicadas (revisão e capability) e capability por atividade.
async function readInteractionCatalog() {
  let text;
  try { text = await readFile(interactionCatalogPath, "utf8"); }
  catch (error) { if (error.code === "ENOENT") return null; throw httpError(503, "Não foi possível ler o catálogo de interação."); }
  let catalog;
  try { catalog = JSON.parse(text); } catch { throw httpError(503, "Catálogo de interação inválido."); }
  if (!Array.isArray(catalog?.prefabGuids) || !catalog.actions || typeof catalog.actions !== "object" ||
      !catalog.activityCapabilities || typeof catalog.activityCapabilities !== "object") throw httpError(503, "Catálogo de interação inválido.");
  return catalog;
}
// Spec 152 (T003): só a rota GET /api/interaction-catalog usa esta cópia enriquecida (a validação de perfil lê o catálogo cru).
// `name` vem do documento salvo da ação; ação sem documento fica só com id/revisão/capability; ação ilegível vira log e segue sem nome.
// `unpublished`: ações salvas no Studio que não estão no catálogo, ordenadas por nome.
async function enrichInteractionCatalog(catalog) {
  const logSkipped = (id, error) => console.error(JSON.stringify({ tool: "interaction_catalog", skipped: id, status: error.status ?? 500 }));
  const saved = new Map();
  let names = [];
  try {
    await ensureActionsRoot();
    names = (await readdir(actionsRoot)).filter(name => name.endsWith(".json") && actionUuid.test(name.slice(0, -5))).map(name => name.slice(0, -5));
  } catch (error) { logSkipped("actions-directory", error); }
  for (const id of new Set([...Object.keys(catalog.actions), ...names])) {
    try { saved.set(id, await readAction(id)); }
    catch (error) { if (error.status !== 404) logSkipped(id, error); }
  }
  const actions = {};
  for (const [id, entry] of Object.entries(catalog.actions)) {
    const document = saved.get(id);
    actions[id] = typeof document?.name === "string" ? { ...entry, name: document.name } : { ...entry };
  }
  const unpublished = [...saved.entries()]
    .filter(([id]) => !Object.hasOwn(catalog.actions, id))
    .map(([id, document]) => ({ id, name: document.name }))
    .sort((a, b) => String(a.name).localeCompare(String(b.name), "pt-BR"));
  return { ...catalog, actions, unpublished };
}
// Spec 153: no Docker (STUDIO_REQUIRE_PERSISTENT_DATA=1) a pasta dos perfis precisa ser um mount do host (storage-status.mjs).
// Fora do Docker não há exigência: persistent null.
async function profileStorageStatus() {
  if (process.env.STUDIO_REQUIRE_PERSISTENT_DATA !== "1") return { persistent: null };
  try { return { persistent: persistentMount(await readFile("/proc/self/mountinfo", "utf8"), dataRoot) }; }
  catch { return { persistent: false }; }
}
// Aplicações no Unity que usam um perfil: lista [{ profileId, ... }]. Sem lista, a exclusão é recusada (503).
async function readInteractionDependencies(id) {
  let list;
  try { list = JSON.parse(await readFile(interactionApplicationsPath, "utf8")); }
  catch { throw httpError(503, "Não foi possível conferir as aplicações do perfil; a exclusão foi recusada."); }
  if (!Array.isArray(list)) throw httpError(503, "Lista de aplicações do perfil inválida; a exclusão foi recusada.");
  return list.filter(entry => entry?.profileId === id);
}
// Pedido de aplicação de perfil no Unity (spec 132, FR-007, T009): arquivo na ponte, um por vez, sem prazo.
// Com o Unity fechado o pedido fica pendente e sem efeito; a resposta do Unity é lida por GET.
const interactionApplyRequestPath = join(sourceFolderBridgeRoot, "interaction-apply-request.json");
const interactionApplyResponsePath = join(sourceFolderBridgeRoot, "interaction-apply-response.json");
const APPLY_REQUEST_FIELDS = ["dryRun", "destinationPath", "expectedDestinationHash"];
// Destino de aplicação: prefab (.prefab) dentro de Assets/, sem subir de pasta nem barra invertida.
function isPrefabDestination(destination) {
  return typeof destination === "string" && destination.startsWith("Assets/") && destination.endsWith(".prefab") &&
    !destination.includes("..") && !destination.includes("\\") && destination.length <= 200;
}
function applyRequestErrors(input) {
  if (!input || typeof input !== "object" || Array.isArray(input)) return [{ path: "", code: "invalid_type", message: "O pedido precisa ser um objeto JSON." }];
  const errors = Object.keys(input).filter((key) => !APPLY_REQUEST_FIELDS.includes(key))
    .map((key) => ({ path: key, code: "unknown_field", message: `Campo "${key}" não existe no pedido de aplicação.` }));
  if (typeof input.dryRun !== "boolean") errors.push({ path: "dryRun", code: "invalid_dry_run", message: "dryRun: true (prévia) ou false (aplicar)." });
  const destination = input.destinationPath;
  if (!isPrefabDestination(destination)) {
    errors.push({ path: "destinationPath", code: "invalid_destination", message: "Destino: prefab (.prefab) dentro de Assets/." });
  }
  if (input.dryRun === false && !(typeof input.expectedDestinationHash === "string" && /^[a-f0-9]{64}$/.test(input.expectedDestinationHash))) {
    errors.push({ path: "expectedDestinationHash", code: "hash_required", message: "Aplicar exige o hash do destino lido na prévia (dry-run)." });
  }
  return errors;
}
// Pendente = pedido em disco sem resposta do mesmo requestId. Pedido ilegível também bloqueia (falha fechada).
async function pendingApplyRequest() {
  const [request, result] = await Promise.all([
    readJsonFile(interactionApplyRequestPath).catch((error) => (error instanceof SyntaxError ? { requestId: null } : Promise.reject(error))),
    readJsonFile(interactionApplyResponsePath).catch((error) => (error instanceof SyntaxError ? null : Promise.reject(error))),
  ]);
  if (!request) return null;
  return request.requestId && result?.requestId === request.requestId ? null : request;
}
async function requestInteractionApply(id, expectedRevision, input) {
  const errors = applyRequestErrors(input);
  if (errors.length) throw new InteractionProfileError(422, "Pedido de aplicação inválido: corrija os campos indicados.", "invalid_apply_request", { errors });
  const doc = await interactionProfiles.get(id);
  if (doc.revision !== expectedRevision) {
    throw new InteractionProfileError(412, `Revisão ${expectedRevision} desatualizada; a atual é ${doc.revision}. Releia o perfil.`,
      "revision_conflict", { currentRevision: doc.revision });
  }
  await interactionProfiles.assertValid(doc);
  return serializeBridgeRequestWrite(async () => {
    const pending = await pendingApplyRequest();
    if (pending) throw new InteractionProfileError(409, "Já há um pedido de aplicação pendente; aguarde o Unity responder.", "apply_pending",
      { pendingRequestId: pending.requestId });
    const request = { requestId: randomUUID(), profileId: id, revision: doc.revision, dryRun: input.dryRun,
      destinationPath: input.destinationPath, ...(input.dryRun ? {} : { expectedDestinationHash: input.expectedDestinationHash }),
      createdAtUtc: new Date().toISOString(), profile: doc };
    await writeAtomicJson(interactionApplyRequestPath, request);
    return { requestId: request.requestId, profileId: id, revision: doc.revision, dryRun: input.dryRun,
      destinationPath: input.destinationPath, status: "pending" };
  });
}
// Estado do último pedido do perfil: pendente (pedido sem resposta) ou o resultado que o Unity gravou.
async function interactionApplyStatus(id) {
  const [request, result] = await Promise.all([readJsonFile(interactionApplyRequestPath), readJsonFile(interactionApplyResponsePath)]);
  if (request?.profileId === id && result?.requestId !== request.requestId) {
    return { requestId: request.requestId, profileId: id, revision: request.revision, dryRun: request.dryRun,
      destinationPath: request.destinationPath, status: "pending" };
  }
  if (result?.profileId === id) return result;
  throw new InteractionProfileError(404, "Nenhum pedido de aplicação para este perfil.", "apply_request_not_found");
}

// Publicação de perfil na aba Pontos (spec 155, adendo): dry-run e apply passam por requestInteractionApply (sem escrita
// própria na ponte), encadeados num job em memória, um por vez. Destino: o pedido ou o último prefab registrado para o perfil.
const interactionPublishJobs = new Map();
const INTERACTION_PUBLISH_FIELDS = ["revision", "destinationPath"];
const INTERACTION_PUBLISH_POLL_MS = 500;

// Último prefab em que o perfil foi aplicado (registro gravado pelo Unity). Sem registro: null.
async function latestApplicationPrefab(id) {
  let list;
  try { list = JSON.parse(await readFile(interactionApplicationsPath, "utf8")); }
  catch (error) {
    if (error.code === "ENOENT") return null;
    throw httpError(503, "Registro de aplicações ilegível; informe o prefab de destino.");
  }
  if (!Array.isArray(list)) throw httpError(503, "Registro de aplicações inválido; informe o prefab de destino.");
  const entries = list.filter(entry => entry?.profileId === id && isPrefabDestination(entry.prefab))
    .sort((a, b) => String(b.appliedUtc).localeCompare(String(a.appliedUtc)));
  return entries[0]?.prefab ?? null;
}

function interactionPublishErrors(input) {
  if (!input || typeof input !== "object" || Array.isArray(input)) return [{ path: "", code: "invalid_type", message: "O pedido precisa ser um objeto JSON." }];
  const errors = Object.keys(input).filter(key => !INTERACTION_PUBLISH_FIELDS.includes(key))
    .map(key => ({ path: key, code: "unknown_field", message: `Campo "${key}" não existe na publicação.` }));
  if (!Number.isInteger(input.revision) || input.revision < 1) errors.push({ path: "revision", code: "invalid_revision", message: "revision: inteiro a partir de 1." });
  if (input.destinationPath !== undefined && !isPrefabDestination(input.destinationPath)) {
    errors.push({ path: "destinationPath", code: "invalid_destination", message: "Destino: prefab (.prefab) dentro de Assets/." });
  }
  return errors;
}

async function requestInteractionPublish(id, input) {
  const errors = interactionPublishErrors(input);
  if (errors.length) throw new InteractionProfileError(422, "Pedido de publicação inválido: corrija os campos indicados.", "invalid_publish_request", { errors });
  const doc = await interactionProfiles.get(id);
  if (doc.revision !== input.revision) {
    throw new InteractionProfileError(412, `Revisão ${input.revision} desatualizada; a atual é ${doc.revision}. Releia o perfil.`,
      "revision_conflict", { currentRevision: doc.revision });
  }
  await interactionProfiles.assertValid(doc);
  const destinationPath = input.destinationPath ?? await latestApplicationPrefab(id);
  if (!destinationPath) {
    throw Object.assign(new InteractionProfileError(422, interactionPublishMessage("destination_required"), "destination_required"), { field: "destinationPath" });
  }
  const pending = await pendingApplyRequest();
  // Checagem e registro do job sem await entre elas: dois POSTs não passam juntos.
  if ([...interactionPublishJobs.values()].some(job => !job.result)) {
    throw new InteractionProfileError(409, "Já existe uma publicação de perfil em andamento.", "publish_in_progress");
  }
  if (pending) throw new InteractionProfileError(409, interactionPublishMessage("apply_pending"), "apply_pending", { pendingRequestId: pending.requestId });
  const job = { publishId: randomUUID(), profileId: id, revision: doc.revision, destinationPath, stage: "previewing", result: null };
  for (const [key, entry] of interactionPublishJobs) if (entry.result) interactionPublishJobs.delete(key);
  interactionPublishJobs.set(job.publishId, job);
  void runInteractionPublish(job);
  return { publishId: job.publishId, profileId: id, revision: job.revision, destinationPath, stage: job.stage };
}

// Espera a resposta do pedido aceito (pelo requestId, não pelo último do perfil). Passado o TTL, expira o pedido.
async function interactionApplyRound(job, { dryRun, expectedDestinationHash }) {
  const startedAt = Date.now();
  const accepted = await requestInteractionApply(job.profileId, job.revision,
    { dryRun, destinationPath: job.destinationPath, ...(dryRun ? {} : { expectedDestinationHash }) });
  for (;;) {
    const result = await readJsonFile(interactionApplyResponsePath);
    if (result?.requestId === accepted.requestId) return result;
    if (Date.now() - startedAt >= INTERACTION_PUBLISH_TTL_MS) return expireInteractionApply(accepted);
    await publishSleep(INTERACTION_PUBLISH_POLL_MS);
  }
}

// Como na publicação de ação: grava a resposta "expired" e tira o pedido da ponte antes de o Unity agir nele.
async function expireInteractionApply(accepted) {
  const late = await readJsonFile(interactionApplyResponsePath);
  if (late?.requestId === accepted.requestId) return late;
  const expired = { requestId: accepted.requestId, profileId: accepted.profileId, revision: accepted.revision, dryRun: accepted.dryRun,
    destinationPath: accepted.destinationPath, status: "expired", reason: "unity_timeout", diff: null, destinationHash: null, errors: [] };
  const current = await readJsonFile(interactionApplyRequestPath);
  if (current?.requestId === accepted.requestId) {
    await writeAtomicJson(interactionApplyResponsePath, expired);
    await rm(interactionApplyRequestPath, { force: true });
  }
  return expired;
}

// Resposta do Unity -> resultado do job. "update"/"noop" na prévia seguem para a aplicação; o resto é desfecho.
function outcomeOf(result) {
  if (result.status === "expired") return { status: "expired", code: "expired", reason: "unity_timeout" };
  const diff = result.diff ?? null;
  const errors = result.errors ?? [];
  if (result.status === "applied" || result.status === "noop") return { status: result.status, reason: result.reason ?? null, diff, errors };
  if (["refused", "rejected", "blocked_manual_edit"].includes(result.status)) {
    return { status: "refused", code: result.reason, reason: result.reason ?? null, diff, errors };
  }
  return { status: "failed", code: result.status === "rolled_back" ? "rolled_back" : result.reason, reason: result.reason ?? null, diff, errors };
}

function finishInteractionPublish(job, { status, code = null, reason = null, diff = null, errors = [] }) {
  const done = status === "applied" || status === "noop";
  job.stage = done ? "done" : "failed";
  job.result = { publishId: job.publishId, profileId: job.profileId, revision: job.revision, destinationPath: job.destinationPath,
    stage: job.stage, status, reason, message: done ? null : interactionPublishMessage(code ?? reason), diff, errors };
}

async function runInteractionPublish(job) {
  try {
    job.stage = "previewing";
    const preview = await interactionApplyRound(job, { dryRun: true });
    if (!["update", "noop"].includes(preview.status)) return finishInteractionPublish(job, outcomeOf(preview));
    if (!/^[a-f0-9]{64}$/.test(preview.destinationHash ?? "")) return finishInteractionPublish(job, { status: "failed", code: "hash_missing", reason: "hash_missing" });
    job.stage = "applying";
    // Aplica com o hash lido na prévia: se o prefab mudou, o Unity recusa com o diff atual e não sobrescreve.
    const applied = await interactionApplyRound(job, { dryRun: false, expectedDestinationHash: preview.destinationHash });
    return finishInteractionPublish(job, outcomeOf(applied));
  } catch (error) {
    const code = error.code ?? null;
    finishInteractionPublish(job, { status: "failed", code, reason: code });
  }
}

async function interactionPublishStatus(id, publishId) {
  if (!/^[0-9a-f-]{36}$/.test(publishId)) throw new InteractionProfileError(400, "ID de publicação inválido.", "invalid_publish_id", { field: "publishId" });
  const job = interactionPublishJobs.get(publishId);
  if (!job || job.profileId !== id) throw new InteractionProfileError(404, "Publicação não encontrada.", "publish_not_found", { field: "publishId" });
  return job.result ?? { publishId, profileId: id, revision: job.revision, destinationPath: job.destinationPath, stage: job.stage, status: "pending" };
}

// Captura de perfil (spec 134, FR-003): objeto, marcadores e a ação publicada no ponto de uso do slot, pela mesma preparação
// do editor. O PNG vem com revisão do perfil, geração do catálogo, slot e instante; nada é gravado no perfil.
const INTERACTION_CAPTURE_FIELDS = ["revision", "slotId", "timeSeconds", "cameraPreset", "width", "height"];
async function renderInteractionCapture(id, input) {
  const bad = (field, message) => Object.assign(new InteractionProfileError(400, message, "invalid_capture"), { field });
  if (!input || typeof input !== "object" || Array.isArray(input) || Object.keys(input).some(key => !INTERACTION_CAPTURE_FIELDS.includes(key))) {
    throw bad("document", "Campos de captura ausentes ou não suportados.");
  }
  if (!Number.isInteger(input.revision) || input.revision < 1) throw bad("revision", "Revisão do perfil inválida.");
  if (typeof input.slotId !== "string" || !input.slotId) throw bad("slotId", "Informe o slot.");
  const timeSeconds = input.timeSeconds ?? 0;
  if (!Number.isFinite(timeSeconds) || timeSeconds < 0) throw bad("timeSeconds", "Tempo inválido.");
  const view = input.cameraPreset ?? "context";
  if (!["context", "slot"].includes(view)) throw bad("cameraPreset", "Vista deve ser context ou slot.");
  const { width, height } = input;
  if (!Number.isInteger(width) || !Number.isInteger(height) || width < 320 || height < 320 || width > 1920 || height > 1080 ||
      width * height > MAX_CAPTURE_PIXELS) throw bad("width", "Tamanho deve ficar entre 320×320 e 1920×1080, com até 2 megapixels.");
  if (rendering) throw httpError(429, "Já existe uma captura em andamento.");
  rendering = true;
  try {
    const profile = await interactionProfiles.get(id);
    if (profile.revision !== input.revision) {
      throw new InteractionProfileError(412, `Revisão ${input.revision} desatualizada; a atual é ${profile.revision}. Releia o perfil.`,
        "revision_conflict", { currentRevision: profile.revision });
    }
    const slot = profile.slots.find(entry => entry.slotId === input.slotId);
    if (!slot) throw Object.assign(new InteractionProfileError(404, `Slot "${input.slotId}" não existe nesta revisão.`, "slot_not_found"), { field: "slotId" });
    if (!slot.action) throw Object.assign(new InteractionProfileError(422, "O slot não tem ação publicada para reproduzir.", "slot_without_action"), { field: "slots.action" });
    if (!hasFullPose(slot.use)) throw Object.assign(new InteractionProfileError(422, "O slot não tem ponto de uso completo (posição e rotação).", "slot_without_use"), { field: "slots.use" });
    const action = await readAction(slot.action.id);
    if (String(action.revision) !== String(slot.action.revision)) {
      throw Object.assign(new InteractionProfileError(409, "A ação mudou depois do perfil (revisão da ação diferente da gravada no slot).", "action_revision_mismatch",
        { actionRevision: action.revision }), { field: "slots.action.revision" });
    }
    await validateActionCatalog(action, 409);
    const catalog = await readSourceCatalog().catch(() => { throw httpError(503, "Catálogo do Studio indisponível."); });
    const record = (catalog.interactionObjects ?? []).find(entry => entry.prefabGuid === profile.object.prefabGuid && String(entry.fileId) === String(profile.object.fileId)) ?? null;
    let plan;
    try { plan = playbackPlanOf(action, catalog.items); }
    catch (error) {
      if (error instanceof InteractionPlaybackError) throw Object.assign(new InteractionProfileError(422, error.message, error.code), { field: "slots.action" });
      throw error;
    }
    const visual = record ? visualOf(record) : { status: "absent" };
    const payload = {
      items: plan.items, prep: plan.prep, slots: profile.slots, selectedSlotId: slot.slotId,
      visual: visual.status === "ok" ? { url: visualUrlOf(visual.glb), position: visual.position, rotation: visual.rotation } : null,
      bounds: boundsInThree(record?.bounds), timeSeconds, view, width, height,
    };
    const rendered = await import("./capture-runner.mjs").then(({ renderInteraction }) => renderInteraction("http://127.0.0.1:" + port, payload))
      .catch(error => {
        const message = String(error.message).split("\n")[0].replace(/^page\.evaluate: Error: /, "");
        throw /janela da ação/.test(message) ? Object.assign(new InteractionProfileError(422, message, "time_out_of_window"), { field: "timeSeconds" })
          : httpError(503, "Renderização indisponível: " + message);
      });
    const png = Buffer.from(rendered.pngBase64 ?? "", "base64");
    let dimensions;
    try { dimensions = pngDimensions(png); }
    catch (error) { throw httpError(503, "Renderização devolveu PNG inválido: " + error.message); }
    if (dimensions.width !== width || dimensions.height !== height) throw httpError(503, "Renderização devolveu outro tamanho.");
    const captureDirectory = join(previewRoot, "captures");
    await mkdir(captureDirectory, { recursive: true });
    if (await realpath(captureDirectory) !== captureDirectory) throw httpError(403, "Raiz de capturas inválida.");
    const stem = `interaction-${id}-r${profile.revision}-${slot.slotId}-${Math.round(timeSeconds * 1000)}ms-${view}-${width}x${height}`;
    const facing = facingReport(slot, record?.bounds ?? null);
    const metadata = {
      schemaVersion: 1, profileId: id, profileRevision: profile.revision, slotId: slot.slotId, catalogGenerationId: catalog.generationId,
      actionId: action.id, actionRevision: action.revision, timeSeconds, cameraPreset: view, width, height, camera: rendered.camera ?? null,
      meshShown: visual.status === "ok", meshNote: visual.status === "ok" ? null : (visual.reason ?? "Sem malha do objeto: só limites e marcadores."),
      useFront: facing.front, facesInsideObject: facing.inside, facingNote: facing.note,
      pngPath: "captures/" + stem + ".png", metadataPath: "captures/" + stem + ".json", capturedAtUtc: new Date().toISOString(),
    };
    await writeFile(join(previewRoot, metadata.pngPath), png);
    await writeAtomicJson(join(previewRoot, metadata.metadataPath), metadata);
    return { ...metadata, pngBase64: png.toString("base64") };
  } finally {
    rendering = false;
  }
}

async function handleInteractionProfiles(req, res, url) {
  const noStore = { "Cache-Control": "no-store" };
  const etagFor = (revision) => ({ ...noStore, ETag: '"' + revision + '"' });
  const route = url.pathname.slice("/api/interaction-profiles".length);
  const ifMatchRevision = () => {
    const header = req.headers["if-match"];
    if (!header) throw Object.assign(new InteractionProfileError(428, "If-Match é obrigatório.", "precondition_required"), { field: "If-Match" });
    const parsed = header.match(/^"?(\d+)"?$/);
    if (!parsed) throw Object.assign(new InteractionProfileError(400, "If-Match deve ser a revisão do ETag, ex.: \"2\".", "invalid_if_match"), { field: "If-Match" });
    return Number(parsed[1]);
  };
  if (req.method === "GET" && route === "") return response(res, 200, { items: await interactionProfiles.list(), storage: await profileStorageStatus() }, noStore);
  if (req.method === "POST" && route === "") {
    const doc = await interactionProfiles.create(await readBody(req));
    return response(res, 201, doc, etagFor(doc.revision));
  }
  // Valida como a criação gravaria (schemaVersion e revision fixados); não grava nada.
  if (req.method === "POST" && route === "/validate") {
    const input = await readBody(req);
    const result = await interactionProfiles.validate({ ...input, schemaVersion: INTERACTION_PROFILE_SCHEMA_VERSION, revision: 1 });
    if (!result.valid) return response(res, 422, { valid: false, error: "Perfil inválido: corrija os campos indicados.", code: "invalid_profile", errors: result.errors }, noStore);
    return response(res, 200, { valid: true, errors: [] }, noStore);
  }
  const applyMatch = route.match(/^\/([^/]+)\/apply-request$/);
  if (applyMatch) {
    if (!PROFILE_ID_PATTERN.test(applyMatch[1])) throw Object.assign(new InteractionProfileError(400, "ID inválido.", "invalid_id"), { field: "id" });
    if (req.method === "GET") return response(res, 200, await interactionApplyStatus(applyMatch[1]), noStore);
    if (req.method === "POST") {
      const accepted = await requestInteractionApply(applyMatch[1], ifMatchRevision(), await readBody(req));
      return response(res, 202, accepted, noStore);
    }
    throw new InteractionProfileError(404, "Operação desconhecida.", "operation");
  }
  const publishMatch = route.match(/^\/([^/]+)\/publish(?:\/([^/]+))?$/);
  if (publishMatch) {
    const [, id, publishId] = publishMatch;
    if (!PROFILE_ID_PATTERN.test(id)) throw Object.assign(new InteractionProfileError(400, "ID inválido.", "invalid_id"), { field: "id" });
    if (req.method === "POST" && !publishId) return response(res, 202, await requestInteractionPublish(id, await readBody(req, 2_048)), noStore);
    if (req.method === "GET" && publishId) return response(res, 200, await interactionPublishStatus(id, publishId), noStore);
    throw new InteractionProfileError(404, "Operação desconhecida.", "operation");
  }
  const captureMatch = route.match(/^\/([^/]+)\/capture$/);
  if (captureMatch && req.method === "POST") {
    if (!PROFILE_ID_PATTERN.test(captureMatch[1])) throw Object.assign(new InteractionProfileError(400, "ID inválido.", "invalid_id"), { field: "id" });
    return response(res, 201, await renderInteractionCapture(captureMatch[1], await readBody(req, 4_096)), noStore);
  }
  const match = route.match(/^\/([^/]+)(\/export)?$/);
  if (!match) throw new InteractionProfileError(404, "Operação desconhecida.", "operation");
  const id = match[1];
  if (!PROFILE_ID_PATTERN.test(id)) throw Object.assign(new InteractionProfileError(400, "ID inválido.", "invalid_id"), { field: "id" });
  if (req.method === "GET" && match[2]) {
    const exported = await interactionProfiles.export(id);
    const requested = url.searchParams.get("revision");
    if (requested !== null && Number(requested) !== exported.revision) {
      throw Object.assign(new InteractionProfileError(409, "Revisão solicitada não é a atual.", "revision_mismatch"), { field: "revision" });
    }
    return response(res, 200, exported, etagFor(exported.revision));
  }
  if (req.method === "GET" && !match[2]) {
    const doc = await interactionProfiles.get(id);
    return response(res, 200, doc, etagFor(doc.revision));
  }
  if (req.method === "PUT" && !match[2]) {
    const expected = ifMatchRevision();
    const doc = await interactionProfiles.update(id, await readBody(req), expected);
    return response(res, 200, doc, etagFor(doc.revision));
  }
  if (req.method === "DELETE" && !match[2]) {
    const expected = ifMatchRevision();
    return response(res, 200, await interactionProfiles.remove(id, expected), noStore);
  }
  throw new InteractionProfileError(404, "Operação desconhecida.", "operation");
}
// Erros do serviço: status, código e campos extras (errors, dependencies, currentRevision) preservados no corpo.
function sendInteractionProfileError(res, error) {
  const status = error.status ?? (error instanceof SyntaxError ? 400 : 500);
  const conflict = error.currentRevision !== undefined;
  const body = {
    error: error.status ? error.message : "Falha ao processar perfil de interação.",
    field: error.field ?? (status === 412 ? "If-Match" : "document"),
    ...(error.code ? { code: error.code } : {}),
    ...(error.errors ? { errors: error.errors } : {}),
    ...(error.dependencies ? { dependencies: error.dependencies } : {}),
    ...(conflict ? { currentRevision: error.currentRevision } : {}),
    ...(error.document ? { document: error.document } : {}),
  };
  response(res, status, body, { "Cache-Control": "no-store", ...(conflict ? { ETag: '"' + error.currentRevision + '"' } : {}) });
}
async function handleActions(req, res, url) {
  const send =(status, value) => response(res, status, value, { "Cache-Control": "no-store", ...(value?.revision ? { ETag: '"' + value.revision + '"' } : {}) });
  const route = url.pathname.slice("/api/actions".length);
  if (req.method === "GET" && route === "") return send(200, await listActions(url.searchParams));
  const publishRoute = route.match(/^\/([^/]+)\/publish(?:\/([^/]+))?$/);
  if (publishRoute) {
    const [, id, publishId] = publishRoute;
    if (!actionUuid.test(id)) throw actionError(400, "id", "ID inválido.");
    if (req.method === "POST" && !publishId) return send(202, await requestActionPublish(id, await readBody(req, 2_048)));
    if (req.method === "GET" && publishId) return send(200, await actionPublishStatus(id, publishId));
    throw actionError(404, "operation", "Operação desconhecida.");
  }
  const operation = route.match(/^\/([^/]+)\/(duplicate|capture|import)(?:\/([^/]+))?$/);
  if (operation) {
    const [, id, name, requestId] = operation;
    if (!actionUuid.test(id)) throw actionError(400, "id", "ID inválido.");
    if (req.method === "POST" && name === "duplicate" && !requestId) return send(201, await duplicateAction(id));
    if (req.method === "POST" && name === "capture" && !requestId) return send(201, await renderActionCapture(id, await readBody(req, 4_096)));
    if (req.method === "POST" && name === "import" && !requestId) return send(202, await requestActionImport(id, await readBody(req, 2_048)));
    if (req.method === "GET" && name === "import" && requestId) return send(200, await actionImportStatus(id, requestId));
    throw actionError(404, "operation", "Operação desconhecida.");
  }
  if (req.method === "POST" && (route === "" || route === "/validate")) {
    const input = await readBody(req);
    const document = { ...input, id: input?.id ?? randomUUID() };
    validateActionShape(document);
    if (route === "/validate") { await validateActionCatalog(document); return send(200, { valid: true }); }
    return actionLock(document.id, async () => {
      try { await readAction(document.id); throw actionError(409, "id", "Ação já existe."); }
      catch (error) { if (error.status !== 404) throw error; }
      await validateActionCatalog(document);
      delete document.revision;
      normalizeActionProp(document);
      document.revision = actionRevision(document);
      await saveAction(document);
      return send(201, document);
    });
  }
  const removal = route.match(/^\/([^/]+)$/);
  if (req.method === "DELETE" && removal) {
    const id = removal[1];
    if (!actionUuid.test(id)) throw actionError(400, "id", "ID inválido.");
    if (!req.headers["if-match"]) throw actionError(428, "If-Match", "If-Match é obrigatório.");
    return actionLock(id, async () => {
      const current = await readAction(id);
      if (req.headers["if-match"] !== '"' + current.revision + '"') {
        response(res, 412, { error: "Revisão obsoleta.", field: "If-Match", revision: current.revision, document: current }, { ETag: '"' + current.revision + '"', "Cache-Control": "no-store" });
        return;
      }
      const reference = await actionReferences(id);
      if (reference === "published") throw actionError(409, "published", "Ação publicada como atividade: a receita ainda a referencia. Não é possível excluir.");
      if (reference === "imported") throw actionError(409, "imported", "Ação importada como asset no Unity. Não é possível excluir.");
      await rm(join(actionsRoot, id + ".json"), { force: true });
      await rm(join(actionsRoot, id + ".json.meta"), { force: true });
      return send(200, { id, deleted: true });
    });
  }
  // Spec 129 (T007): adicionar template à ação pela mesma regra da aba Ação (planTemplateAddition + applyTemplateAddition).
  const templateAddition = route.match(/^\/([^/]+)\/templates$/);
  if (req.method === "POST" && templateAddition) {
    if (!actionUuid.test(templateAddition[1])) throw actionError(400, "id", "ID inválido.");
    if (!req.headers["if-match"]) throw actionError(428, "If-Match", "If-Match é obrigatório.");
    const addId = templateAddition[1];
    return actionLock(addId, async () => {
      const current = await readAction(addId);
      if (req.headers["if-match"] !== '"' + current.revision + '"') {
        response(res, 412, { error: "Revisão obsoleta.", field: "If-Match", revision: current.revision, document: current }, { ETag: '"' + current.revision + '"', "Cache-Control": "no-store" });
        return;
      }
      const next = await planActionTemplate(current, await readBody(req));
      validateActionShape(next);
      await validateActionCatalog(next);
      delete next.revision;
      normalizeActionProp(next);
      next.revision = actionRevision(next);
      await saveAction(next);
      return send(200, next);
    });
  }
  const match = route.match(/^\/([^/]+)(\/export)?$/);
  if (!match || !actionUuid.test(match[1])) throw actionError(400, "id", "ID ou operação inválidos.");
  const id = match[1];
  if (req.method === "GET") return actionLock(id, async () => {
    const document = await readAction(id);
    if (match[2]) {
      if (url.searchParams.get("revision") !== document.revision) throw actionError(409, "revision", "Revisão solicitada não é a atual.");
      await validateActionCatalog(document, 409);
    }
    return send(200, document);
  });
  if (req.method === "PUT" && !match[2]) {
    if (!req.headers["if-match"]) throw actionError(428, "If-Match", "If-Match é obrigatório.");
    const document = await readBody(req);
    validateActionShape(document);
    if (document.id !== id) throw actionError(422, "id", "ID diverge da rota.");
    return actionLock(id, async () => {
      const current = await readAction(id);
      if (req.headers["if-match"] !== '"' + current.revision + '"') {
        response(res, 412, { error: "Revisão obsoleta.", field: "If-Match", revision: current.revision, document: current }, { ETag: '"' + current.revision + '"', "Cache-Control": "no-store" });
        return;
      }
      // Upgrades are explicit (v1->v2, v2->v3 for a prop, v2/v1->v4 and v3->v4 for phases and repeat); downgrades are refused.
      // v6 volta à v5 só quando o último deslocamento sai (validateActionShape recusa v5 com deslocamento).
      const upgrades = { 1: [1, 2, 4, 5], 2: [2, 3, 4, 5], 3: [3, 4, 5], 4: [4, 5], 5: [5, 6, 7], 6: [6, 5, 7], 7: [7, 6, 5] };
      if (!upgrades[current.schemaVersion]?.includes(document.schemaVersion)) throw actionError(422, "schemaVersion", "Não é possível rebaixar nem pular versões da ação.");
      // Spec 128: a v6 nasce só ao inserir o primeiro deslocamento; ação sem deslocamento continua na versão anterior.
      if (current.schemaVersion === 5 && document.schemaVersion === 6 && !hasGoto(document.segments))
        throw actionError(422, "schemaVersion", "A versão 6 só é aceita ao inserir um deslocamento.");
      if (current.schemaVersion < 7 && document.schemaVersion < 7) {
        if (current.prop && document.prop && document.prop.id !== current.prop.id)
          throw actionError(422, "prop.id", "A identidade do prop deve permanecer estável.");
      }
      // Spec 119: a v7 nasce ao adicionar a segunda instância (a atual permanece); volta à v5/v6 só com uma restante.
      if (current.schemaVersion < 7 && document.schemaVersion === 7 && (!current.prop || !document.props.some(prop => prop.id === current.prop.id)))
        throw actionError(422, "props", "A versão 7 nasce ao adicionar a segunda instância: a instância atual precisa permanecer.");
      if (current.schemaVersion === 7 && document.schemaVersion < 7 && (!document.prop || !current.props.some(prop => prop.id === document.prop.id)))
        throw actionError(422, "prop", "A ação volta à versão 5 ou 6 só quando resta uma instância de prop, que deve ser uma das atuais.");
      if (document.schemaVersion === 1 && document.segments[0].id !== current.segments[0].id)
        throw actionError(422, "segments[0].id", "ID do segmento deve permanecer estável.");
      const currentSegments = new Map(current.segments.map(segment => [segment.id, segment]));
      for (let index = 0; index < document.segments.length; index += 1) {
        const segment = document.segments[index];
        const prior = currentSegments.get(segment.id);
        if (prior && isGotoSegment(prior) !== isGotoSegment(segment))
          throw actionError(422, `segments[${index}].id`, "Um ID existente não pode trocar de clip para deslocamento (ou o contrário).");
        if (prior && !isGotoSegment(segment) && (prior.clip.guid !== segment.clip.guid || prior.clip.localFileId !== segment.clip.localFileId))
          throw actionError(422, `segments[${index}].id`, "Um ID existente não pode ser associado a outro clip.");
      }
      await validateActionCatalog(document);
      const checked = await readAction(id);
      if (checked.revision !== current.revision) throw actionError(412, "revision", "Ação mudou durante a gravação.");
      delete document.revision;
      normalizeActionProp(document);
      document.revision = actionRevision(document);
      await saveAction(document);
      return send(200, document);
    });
  }
  throw actionError(404, "operation", "Operação desconhecida.");
}

// Ordem da lista e do cursor: nome (pt-BR) e, em empate, id. O cursor guarda a última ação da página.
function actionOrder(a, b) {
  return a.name.localeCompare(b.name, "pt-BR") || a.id.localeCompare(b.id);
}
function encodeActionCursor(document) {
  return Buffer.from(JSON.stringify([document.name, document.id])).toString("base64url");
}
function decodeActionCursor(text) {
  let value = null;
  try { value = JSON.parse(Buffer.from(text, "base64url").toString("utf8")); } catch { value = null; }
  if (!Array.isArray(value) || value.length !== 2 || typeof value[0] !== "string" || !actionUuid.test(value[1] ?? "")) {
    throw actionError(400, "cursor", "Cursor inválido.");
  }
  return { name: value[0], id: value[1] };
}
// Obsoleta (spec 131): o predicado de compatibilidade decide; o motivo específico vai junto na lista.
function actionSummary(document, catalog, updatedAt) {
  const rig = catalog?.items.find(entry => entry.type === "model" && entry.id === document.rig.guid + ":" + document.rig.localFileId);
  const compat = catalogCompatibility(document, catalog);
  return {
    id: document.id, name: document.name, revision: document.revision, schemaVersion: document.schemaVersion,
    segmentCount: document.segments.length, repeatMode: document.repeat?.mode ?? "once",
    rig: { guid: document.rig.guid, localFileId: document.rig.localFileId, name: rig?.name ?? null },
    updatedAt: updatedAt.toISOString(), stale: !compat.compatible, staleReason: compat.compatible ? null : compat.reason,
  };
}

// Lista (spec 116, ampliada na 117): busca por nome, paginação por cursor de nome e id, resumo para a UI e o MCP.
async function listActions(params) {
  const limitText = params.get("limit") ?? "20";
  const cursorText = params.get("cursor");
  const query = (params.get("query") ?? "").trim().toLocaleLowerCase("pt-BR");
  if (!/^[0-9]{1,3}$/.test(limitText) || Number(limitText) < 1 || Number(limitText) > 50) throw actionError(400, "limit", "Limite deve ser de 1 a 50.");
  if (query.length > 120) throw actionError(400, "query", "Busca com mais de 120 caracteres.");
  const after = cursorText === null ? null : decodeActionCursor(cursorText);
  await ensureActionsRoot();
  const catalog = await readSourceCatalog().catch(() => null);
  const names = (await readdir(actionsRoot)).filter(name => name.endsWith(".json") && actionUuid.test(name.slice(0, -5)));
  const found = [];
  for (const name of names) {
    try {
      const document = await readAction(name.slice(0, -5));
      if (!document.name.toLocaleLowerCase("pt-BR").includes(query)) continue;
      const { mtime } = await stat(join(actionsRoot, name));
      found.push({ document, updatedAt: mtime });
    } catch (error) { console.error(JSON.stringify({ tool: "list_actions", skipped: name.slice(0, -5), status: error.status ?? 500 })); }
  }
  found.sort((a, b) => actionOrder(a.document, b.document));
  const eligible = after ? found.filter(item => actionOrder(item.document, after) > 0) : found;
  const limit = Number(limitText);
  const page = eligible.slice(0, limit);
  return {
    items: page.map(({ document, updatedAt }) => actionSummary(document, catalog, updatedAt)),
    nextCursor: eligible.length > limit ? encodeActionCursor(page.at(-1).document) : null,
  };
}

// Nomes em uso: a cópia recebe "(cópia)" e, se ocupado, "(cópia 2)", "(cópia 3)"...
async function uniqueCopyName(sourceName) {
  const taken = new Set();
  for (const name of await readdir(actionsRoot)) {
    if (!name.endsWith(".json") || !actionUuid.test(name.slice(0, -5))) continue;
    try { taken.add((await readAction(name.slice(0, -5))).name); }
    catch { /* ação ilegível não ocupa nome */ }
  }
  const first = sourceName + " (cópia)";
  if (!taken.has(first)) return first;
  for (let number = 2; ; number += 1) {
    const candidate = `${sourceName} (cópia ${number})`;
    if (!taken.has(candidate)) return candidate;
  }
}

// Cópia com novas identidades (ação, segmentos, prop e eventos); os eventos seguem os novos segmentos.
// Passa pela mesma validação e pelo catálogo atual antes de gravar: se falhar, nada é gravado.
async function duplicateAction(id) {
  return actionLock(id, async () => {
    const source = await readAction(id);
    const copy = structuredClone(source);
    delete copy.revision;
    copy.id = randomUUID();
    copy.name = await uniqueCopyName(source.name);
    const segmentIds = new Map(copy.segments.map(segment => [segment.id, randomUUID()]));
    copy.segments = copy.segments.map(segment => ({ ...segment, id: segmentIds.get(segment.id) }));
    if (copy.schemaVersion >= 7) {
      // Spec 119: cada instância ganha ID novo; os eventos seguem a instância e o segmento novos.
      const propIds = new Map(copy.props.map(prop => [prop.id, randomUUID()]));
      copy.props = copy.props.map(prop => ({ ...prop, id: propIds.get(prop.id) }));
      copy.events = copy.events.map(event => ({ ...event, id: randomUUID(), propInstanceId: propIds.get(event.propInstanceId),
        segmentId: segmentIds.get(event.segmentId) ?? event.segmentId }));
    } else if (copy.prop) {
      const propId = randomUUID();
      copy.prop = { ...copy.prop, id: propId };
      copy.events = copy.events.map(event => ({ ...event, id: randomUUID(), propInstanceId: propId,
        segmentId: segmentIds.get(event.segmentId) ?? event.segmentId }));
    }
    validateActionShape(copy);
    await validateActionCatalog(copy);
    normalizeActionProp(copy);
    copy.revision = actionRevision(copy);
    await saveAction(copy);
    return copy;
  });
}

// Exclusão (spec 117): recusa se a receita publicada ou o asset importado ainda referenciam a ação.
// Falha fechada: se a conferência não é possível, a exclusão também é recusada.
function referencesActionId(value, id) {
  if (Array.isArray(value)) return value.some(item => referencesActionId(item, id));
  if (!value || typeof value !== "object") return false;
  if (value.source?.actionId === id) return true;
  return Object.values(value).some(item => referencesActionId(item, id));
}
async function assetFiles(directory) {
  const files = [];
  for (const entry of await readdir(directory, { withFileTypes: true })) {
    const path = join(directory, entry.name);
    if (entry.isDirectory()) files.push(...await assetFiles(path));
    else if (entry.name.endsWith(".asset")) files.push(path);
  }
  return files;
}
async function actionReferences(id) {
  let recipes;
  try { recipes = JSON.parse(await readFile(recipesPath, "utf8")); }
  catch { throw httpError(503, "Não foi possível conferir as receitas publicadas; a exclusão foi recusada."); }
  if (referencesActionId(recipes, id)) return "published";
  let files;
  try { files = await assetFiles(importedActionsRoot); }
  catch { throw httpError(503, "Não foi possível conferir os assets importados; a exclusão foi recusada."); }
  for (const file of files) {
    const text = await readFile(file, "utf8").catch(() => { throw httpError(503, "Não foi possível ler um asset importado; a exclusão foi recusada."); });
    if (text.split(/\r?\n/).some(line => line.trim() === "actionId: " + id)) return "imported";
  }
  return null;
}

const captureFields = ["revision", "point", "timeSeconds", "iterationLimit", "cameraPreset", "width", "height"];
// Captura de ação: ponto por fase/iteração/tempo local (ou tempo absoluto), janela de iterações opcional.
function parseActionCapture(input) {
  if (!input || typeof input !== "object" || Array.isArray(input) || Object.keys(input).some(key => !captureFields.includes(key))) {
    throw actionError(400, "document", "Campos de captura ausentes ou não suportados.");
  }
  if (!/^[a-f0-9]{64}$/.test(input.revision ?? "")) throw actionError(400, "revision", "Revisão inválida.");
  if ((input.point === undefined) === (input.timeSeconds === undefined)) throw actionError(400, "point", "Informe point ou timeSeconds, não ambos.");
  if (input.point !== undefined) {
    const { phase, iteration = 0, localTime } = input.point ?? {};
    if (!["enter", "execute", "exit"].includes(phase) || !Number.isFinite(localTime) || localTime < 0 || !Number.isInteger(iteration) || iteration < 0) {
      throw actionError(400, "point", "Ponto inválido: fase, iteração inteira e tempo local finito são obrigatórios.");
    }
  } else if (!Number.isFinite(input.timeSeconds) || input.timeSeconds < 0) throw actionError(400, "timeSeconds", "Tempo inválido.");
  if (input.iterationLimit !== undefined && (!Number.isInteger(input.iterationLimit) || input.iterationLimit < 1 || input.iterationLimit > 10)) {
    throw actionError(400, "iterationLimit", "Janela de iterações deve ser de 1 a 10.");
  }
  if (!["detail", "context"].includes(input.cameraPreset)) throw actionError(400, "cameraPreset", "Vista deve ser detail ou context.");
  if (!Number.isInteger(input.width) || !Number.isInteger(input.height) || input.width < 320 || input.height < 320 ||
      input.width > 1920 || input.height > 1080 || input.width * input.height > MAX_CAPTURE_PIXELS) {
    throw actionError(400, "width", "Tamanho deve ficar entre 320×320 e 1920×1080, com até 2 megapixels.");
  }
  return input;
}

async function renderActionCapture(id, input) {
  if (rendering) throw httpError(429, "Já existe uma captura em andamento.");
  rendering = true;
  try {
    const request = parseActionCapture(input);
    const action = await readAction(id);
    if (request.revision !== action.revision) throw actionError(409, "revision", "A revisão solicitada não é a atual.");
    await validateActionCatalog(action, 409);
    // until_stop sem janela não tem duração finita; a captura exige a janela de iterações.
    if (action.repeat?.mode === "until_stop" && !request.iterationLimit) {
      throw actionError(422, "iterationLimit", "Ação até o término exige a janela de iterações da captura.");
    }
    const options = request.iterationLimit ? { iterationLimit: request.iterationLimit } : {};
    let timeSeconds;
    try {
      timeSeconds = request.point ? absoluteTimeAt(action, request.point, options) : request.timeSeconds;
      resolveLifecycle(action, timeSeconds, options);
    } catch (error) { throw actionError(422, "point", error.message); }
    const instances = action.schemaVersion >= 7 ? action.props : action.prop ? [action.prop] : [];
    if (request.cameraPreset === "detail" && !instances.length) throw actionError(422, "cameraPreset", "A vista de detalhe exige um prop anexado.");
    const state = resolveLifecycle(action, timeSeconds, options);
    const catalog = await readSourceCatalog().catch(() => { throw actionError(409, "catalogGenerationId", "Catálogo indisponível."); });
    const compat = catalogCompatibility(action, catalog);
    if (!compat.compatible) throw actionError(409, compat.field, compat.reason);
    const items = action.segments.map((segment, index) => {
      if (isGotoSegment(segment)) return { gotoStep: true, id: segment.id, previewSeconds: segment.previewSeconds }; // deslocamento: sem clip; a prévia segura o último quadro
      const item = catalog.items.find(entry => entry.type === "animation" && entry.id === segment.clip.guid + ":" + segment.clip.localFileId);
      if (!item?.previewPath || item.status !== "ready") throw actionError(422, `segments[${index}].clip`, "Clip sem prévia publicada na geração atual.");
      return item;
    });
    // Spec 119: uma prévia por instância (propPlansOf, igual ao playback); `propPlan` é a primeira (v3–v6 tem só uma).
    const propPlans = propPlansOf(action, (prop, index) => {
      const propItem = catalog.items.find(entry => entry.type === "prop" && entry.id === prop.asset.guid + ":" + prop.asset.localFileId);
      const field = action.schemaVersion >= 7 ? `props[${index}].asset` : "prop.asset";
      if (!propItem?.previewPath) throw actionError(422, field, "Prop sem prévia publicada na geração atual.");
      return propItem.previewPath;
    });
    const propPlan = propPlans?.[0] ?? null;
    // Trecho e velocidade (spec 118) da mesma preparação do playback; a página aplica e o ciclo sai do `action`.
    const timings = sequenceTimingsOf(action);
    const payload = { action, items, timings, propPlan, propPlans, timeSeconds, iterationLimit: request.iterationLimit ?? null,
      cameraPreset: request.cameraPreset, width: request.width, height: request.height };
    const rendered = await import("./capture-runner.mjs").then(({ renderAction }) => renderAction("http://127.0.0.1:" + port, payload))
      .catch(error => { throw httpError(503, "Renderização indisponível: " + error.message); });
    const png = Buffer.from(rendered.pngBase64 ?? "", "base64");
    let dimensions;
    try { dimensions = pngDimensions(png); }
    catch (error) { throw httpError(503, "Renderização devolveu PNG inválido: " + error.message); }
    if (dimensions.width !== request.width || dimensions.height !== request.height) throw httpError(503, "Renderização devolveu outro tamanho.");
    const captureDirectory = join(previewRoot, "captures");
    await mkdir(captureDirectory, { recursive: true });
    if (await realpath(captureDirectory) !== captureDirectory) throw httpError(403, "Raiz de capturas inválida.");
    const stem = `action-${action.id}-${action.revision.slice(0, 12)}-${Math.round(timeSeconds * 1000)}ms-${request.cameraPreset}-${request.width}x${request.height}`;
    const metadata = {
      schemaVersion: 1, actionId: action.id, revision: action.revision, catalogGenerationId: action.catalogGenerationId,
      point: request.point ?? null, timeSeconds, iterationLimit: request.iterationLimit ?? null,
      resolved: { phase: state.phase, iteration: state.iteration, segmentId: state.segmentId, segmentLocalTime: state.localTime },
      cameraPreset: request.cameraPreset, width: request.width, height: request.height, camera: rendered.camera ?? null,
      pngPath: "captures/" + stem + ".png", metadataPath: "captures/" + stem + ".json", capturedAtUtc: new Date().toISOString(),
    };
    await writeFile(join(previewRoot, metadata.pngPath), png);
    await writeAtomicJson(join(previewRoot, metadata.metadataPath), metadata);
    return { ...metadata, pngBase64: png.toString("base64") };
  } finally {
    rendering = false;
  }
}

// Pedido de importação pela ponte (um por vez). O Unity revalida o JSON que o servidor validou.
async function requestActionImport(id, input) {
  if (!input || typeof input !== "object" || Array.isArray(input) || Object.keys(input).some(key => !["revision", "destinationPath"].includes(key))) {
    throw actionError(400, "document", "Campos de importação ausentes ou não suportados.");
  }
  return actionLock(id, async () => {
    const action = await readAction(id);
    if (input.revision !== action.revision) throw actionError(409, "revision", "A revisão solicitada não é a atual.");
    await validateActionCatalog(action, 409);
    const destinationPath = input.destinationPath ?? `Assets/_Project/Studio/Actions/Definitions/${id}.asset`;
    if (typeof destinationPath !== "string" || destinationPath.includes("..") ||
        !/^Assets\/_Project\/[A-Za-z0-9_\/-]+\.asset$/.test(destinationPath)) {
      throw actionError(422, "destinationPath", "Destino deve ser um asset em Assets/_Project/.");
    }
    const request = { requestId: randomUUID(), actionId: id, revision: action.revision, destinationPath,
      documentJson: JSON.stringify(action), createdAtUtc: new Date().toISOString(), status: "pending" };
    await serializeBridgeRequestWrite(async () => {
      const pending = await Promise.all([
        hasPendingBridgeRequest(sourceFolderRequestPath, sourceFolderResponsePath, SOURCE_FOLDER_REQUEST_TTL_MS),
        hasPendingBridgeRequest(sourcePreparationRequestPath, sourcePreparationResponsePath, SOURCE_PREPARATION_REQUEST_TTL_MS),
        hasPendingBridgeRequest(attachmentApplyRequestPath, attachmentApplyResponsePath, ATTACHMENT_APPLY_REQUEST_TTL_MS),
        hasPendingBridgeRequest(actionImportRequestPath, actionImportResponsePath, ACTION_IMPORT_REQUEST_TTL_MS),
        hasPendingBridgeRequest(actionPublishRequestPath, actionPublishResponsePath, ACTION_PUBLISH_REQUEST_TTL_MS),
      ]);
      if (pending.some(Boolean)) throw httpError(409, "O Unity já está processando outra solicitação.");
      await rm(actionImportResponsePath, { force: true });
      await writeAtomicJson(actionImportRequestPath, request);
    });
    return { requestId: request.requestId, actionId: id, revision: action.revision, destinationPath, status: "pending" };
  });
}

async function actionImportStatus(id, requestId) {
  if (!actionUuid.test(requestId) && !/^[0-9a-f-]{36}$/.test(requestId)) throw actionError(400, "requestId", "ID de solicitação inválido.");
  const result = await readJsonFile(actionImportResponsePath);
  if (result?.requestId === requestId && result.actionId === id) return result;
  const current = await readJsonFile(actionImportRequestPath);
  if (current?.requestId !== requestId || current.actionId !== id) throw actionError(404, "requestId", "Solicitação de importação não encontrada.");
  if (Date.now() - Date.parse(current.createdAtUtc) >= ACTION_IMPORT_REQUEST_TTL_MS) {
    const expired = { ...current, status: "expired", diagnostic: "O Unity Editor não confirmou a importação dentro do prazo." };
    await writeAtomicJson(actionImportResponsePath, expired);
    await rm(actionImportRequestPath, { force: true });
    return expired;
  }
  return { requestId, actionId: id, revision: current.revision, destinationPath: current.destinationPath, status: "pending" };
}

// Publicação de ação (spec 155): import pela ponte, pedido de publicação e espera da resposta do Unity.
// Um job por vez, em memória; sem estado persistente (reiniciar o servidor descarta o job, repetir é seguro).
const actionPublishJobs = new Map();
const ACTION_PUBLISH_BODY_FIELDS = ["revision", "activityId", "template", "capability", "confirm"];
const ACTION_PUBLISH_OUTCOMES = ["published", "noop", "planned", "needs_input", "refused", "failed", "expired"];
const ACTION_PUBLISH_POLL_MS = 500;
const publishSleep = (ms) => new Promise(resolvePromise => setTimeout(resolvePromise, ms));

function validatePublishInput(input) {
  if (!input || typeof input !== "object" || Array.isArray(input) || Object.keys(input).some(key => !ACTION_PUBLISH_BODY_FIELDS.includes(key))) {
    throw actionError(400, "document", "Campos de publicação ausentes ou não suportados.");
  }
  if (typeof input.revision !== "string" || !/^[a-f0-9]{64}$/.test(input.revision)) throw actionError(422, "revision", "Revisão inválida.");
  const fields = { revision: input.revision, activityId: null, template: null, capability: null, confirm: input.confirm === true };
  if (input.confirm !== undefined && typeof input.confirm !== "boolean") throw actionError(422, "confirm", "Confirmação deve ser verdadeira ou falsa.");
  if (input.activityId !== undefined) {
    if (typeof input.activityId !== "string" || !ACTIVITY_ID_PATTERN.test(input.activityId)) {
      throw actionError(422, "activityId", "ID de atividade deve ser studio_ seguido de 3 a 40 letras minúsculas, números ou _.");
    }
    fields.activityId = input.activityId;
  }
  if (input.template !== undefined) {
    if (!PUBLISH_TEMPLATES.includes(input.template)) throw actionError(422, "template", "Modelo deve ser in_place ou at_slot.");
    fields.template = input.template;
  }
  if (input.capability !== undefined) {
    if (input.template !== "at_slot") throw actionError(422, "capability", "Capacidade só se aplica ao modelo at_slot.");
    if (typeof input.capability !== "string" || !/^[A-Za-z0-9_.:\/-]{1,64}$/.test(input.capability)) {
      throw actionError(422, "capability", "Capacidade deve ser um texto curto sem espaços.");
    }
    fields.capability = input.capability;
  }
  return fields;
}

async function anyActionBridgeRequestPending() {
  const pending = await Promise.all([
    hasPendingBridgeRequest(sourceFolderRequestPath, sourceFolderResponsePath, SOURCE_FOLDER_REQUEST_TTL_MS),
    hasPendingBridgeRequest(sourcePreparationRequestPath, sourcePreparationResponsePath, SOURCE_PREPARATION_REQUEST_TTL_MS),
    hasPendingBridgeRequest(attachmentApplyRequestPath, attachmentApplyResponsePath, ATTACHMENT_APPLY_REQUEST_TTL_MS),
    hasPendingBridgeRequest(actionImportRequestPath, actionImportResponsePath, ACTION_IMPORT_REQUEST_TTL_MS),
    hasPendingBridgeRequest(actionPublishRequestPath, actionPublishResponsePath, ACTION_PUBLISH_REQUEST_TTL_MS),
  ]);
  return pending.some(Boolean);
}

async function requestActionPublish(id, input) {
  const fields = validatePublishInput(input);
  return actionLock(id, async () => {
    const action = await readAction(id);
    if (fields.revision !== action.revision) throw actionError(409, "revision", "A revisão solicitada não é a atual.");
    await validateActionCatalog(action, 409);
    const job = { publishId: randomUUID(), actionId: id, revision: action.revision, fields, stage: "importing", result: null };
    // Checagem e registro do job na mesma fila da ponte: dois POSTs não passam juntos.
    await serializeBridgeRequestWrite(async () => {
      if ([...actionPublishJobs.values()].some(entry => !entry.result)) throw httpError(409, "Já existe uma publicação em andamento.");
      if (await anyActionBridgeRequestPending()) throw httpError(409, "O Unity já está processando outra solicitação.");
      for (const [key, entry] of actionPublishJobs) if (entry.result) actionPublishJobs.delete(key);
      actionPublishJobs.set(job.publishId, job);
    });
    void runActionPublish(job);
    return { publishId: job.publishId, actionId: id, revision: job.revision, stage: job.stage };
  });
}

function finishActionPublish(job, outcome = {}) {
  const status = ACTION_PUBLISH_OUTCOMES.includes(outcome.status) ? outcome.status : "failed";
  const stage = { published: "done", noop: "done", planned: "planned", needs_input: "needs_input" }[status] ?? "failed";
  const failed = ["refused", "failed", "expired"].includes(status);
  job.stage = stage;
  job.result = { publishId: job.publishId, actionId: job.actionId, revision: job.revision, stage, status,
    diagnostic: outcome.diagnostic ?? null,
    message: failed ? (outcome.message ?? publishFailureMessage(status, outcome.diagnostic)) : null,
    diff: outcome.diff ?? null, suggestions: outcome.suggestions ?? null, activityId: outcome.activityId ?? null };
}

async function runActionPublish(job) {
  try {
    const imported = await requestActionImport(job.actionId, { revision: job.revision });
    for (;;) {
      const status = await actionImportStatus(job.actionId, imported.requestId);
      if (status.status === "applied" || status.status === "already-applied") break;
      if (status.status !== "pending") {
        return finishActionPublish(job, { status: ["refused", "expired"].includes(status.status) ? status.status : "failed",
          diagnostic: status.diagnostic ?? null });
      }
      await publishSleep(ACTION_PUBLISH_POLL_MS);
    }
    job.stage = "publishing";
    const requestId = randomUUID();
    const request = { requestId, actionId: job.actionId, revision: job.revision, activityId: job.fields.activityId,
      template: job.fields.template, capability: job.fields.capability, confirm: job.fields.confirm,
      createdAtUtc: new Date().toISOString(), status: "pending" };
    await serializeBridgeRequestWrite(async () => {
      if (await anyActionBridgeRequestPending()) throw httpError(409, "O Unity já está processando outra solicitação.");
      await rm(actionPublishResponsePath, { force: true });
      await writeAtomicJson(actionPublishRequestPath, request);
    });
    for (;;) {
      const response = await readJsonFile(actionPublishResponsePath);
      if (response?.requestId === requestId) return finishActionPublish(job, response);
      if (Date.now() - Date.parse(request.createdAtUtc) >= ACTION_PUBLISH_REQUEST_TTL_MS) {
        // Como na importação: a resposta expirada fica gravada e o pedido sai da ponte antes de o Unity agir nele.
        await writeAtomicJson(actionPublishResponsePath, { requestId, actionId: job.actionId, revision: job.revision, status: "expired", diagnostic: null });
        await rm(actionPublishRequestPath, { force: true });
        return finishActionPublish(job, { status: "expired" });
      }
      await publishSleep(ACTION_PUBLISH_POLL_MS);
    }
  } catch (error) {
    const message = error.field === "revision" ? publishFailureMessage(409)
      : error.status === 422 ? publishFailureMessage(422)
      : error.message || publishFailureMessage("failed");
    finishActionPublish(job, { status: "failed", message });
  }
}

async function actionPublishStatus(id, publishId) {
  if (!/^[0-9a-f-]{36}$/.test(publishId)) throw actionError(400, "publishId", "ID de publicação inválido.");
  const job = actionPublishJobs.get(publishId);
  if (!job || job.actionId !== id) throw actionError(404, "publishId", "Publicação não encontrada.");
  return job.result ?? { publishId, actionId: id, revision: job.revision, stage: job.stage, status: "pending" };
}

let rendering = false;

async function renderManaged(input) {
  if (rendering) throw httpError(429, "Já existe uma captura em andamento.");
  rendering = true;
  try {
    const saved = input.origin === "saved" ? (await readManaged(input.id)).document : null;
    if (saved && saved.revision !== input.revision) throw staleDocumentError("A revisão solicitada mudou.");
    const sampleId = saved?.sampleId ?? input.sampleId;
    const manifest = await manifestForDocument(saved ?? input.document, sampleId);
    const document = saved ?? await validateManaged(input.document, sampleId, randomUUID());
    const capture = { ...input, schemaVersion: 1, document };
    const clip = validateCaptureParameters(capture, manifest);
    const rendered = await import("./capture-runner.mjs").then(({ renderAttachment }) => renderAttachment("http://127.0.0.1:" + port, manifest, document, {
      clip, timeSeconds: capture.timeSeconds, cameraPreset: capture.cameraPreset, width: capture.width, height: capture.height,
    })).catch(error => { throw httpError(503, "Renderização indisponível: " + error.message); });
    const metadata = await serializeDocumentWrite(async () => {
      const current = await manifestForDocument(document, sampleId);
      const finalCapture = { ...capture, ...rendered };
      const checked = validateCaptureRequest(finalCapture, current);
      return writeCapture(finalCapture, current, checked.png, checked.clip, sampleId);
    });
    return { ...metadata, pngBase64: rendered.pngBase64 };
  } finally {
    rendering = false;
  }
}

async function handleManaged(req, res, url) {
  const { method } = req;
  const route = url.pathname.slice("/api/authoring/".length);
  const send = (status, value, etag) => response(res, status, value, {
    "Cache-Control": "no-store", ...(etag ? { ETag: etag } : {}),
  });
  if (method === "POST" && route === "capture") return send(201, await renderManaged(await readBody(req)));
  if (method === "GET" && route === "sources") return send(200, await readSourceCatalog());
  if (method === "GET" && route === "source-manifest") {
    return send(200, await readSourceManifest(url.searchParams.get("clip"), url.searchParams.get("prop")));
  }
  if (method === "GET" && route === "catalog") {
    const samples = await Promise.all(Object.keys(sampleDefinitions).map(async (id) => {
      try { return { id, manifest: await readManifest(id) }; }
      catch (error) { return { id, error: error.message }; }
    }));
    return send(200, { samples });
  }
  if (method === "GET" && route === "documents") {
    const sampleId = url.searchParams.get("sample");
    if (!sampleDefinitions[sampleId]) throw httpError(400, "Amostra desconhecida.");
    const files = await readdir(documentsRoot).catch(error => {
      if (error.code === "ENOENT") return [];
      throw error;
    });
    const documents = [];
    for (const file of files) {
      const id = file.slice(0, -5);
      if (!file.endsWith(".json") || !uuid.test(id)) continue;
      const entry = await readManaged(id).catch(error => {
        if (error.status === 404 || error.status === 422 || error instanceof SyntaxError) return null;
        throw error;
      });
      const document = entry?.document;
      if (document?.sampleId === sampleId) documents.push({
        id, revision: document.revision, sampleId: document.sampleId,
        clipId: document.clip?.id, propId: document.prop?.id, hand: document.bone?.semanticId,
      });
    }
    return send(200, { documents });
  }
  if (method === "GET" && route === "legacy-documents") {
    if (documentsRoot === legacyDocumentsRoot) return send(200, { documents: [] });
    const files = await readdir(legacyDocumentsRoot).catch(error => {
      if (error.code === "ENOENT") return [];
      throw error;
    });
    const documents = [];
    for (const file of files) {
      const id = file.slice(0, -5);
      if (!file.endsWith(".json") || !uuid.test(id)) continue;
      try {
        const path = await safePath(legacyDocumentsRoot, file);
        const document = JSON.parse(await readFile(path, "utf8"));
        if (document.id === id && sampleDefinitions[document.sampleId]) {
          documents.push({ id, sampleId: document.sampleId, revision: document.revision });
        }
      } catch { /* Ignore files that cannot be safely read. */ }
    }
    return send(200, { documents });
  }
  if (method === "POST" && route === "import-legacy") {
    const { id, sampleId } = await readBody(req);
    if (!uuid.test(id) || !sampleDefinitions[sampleId] || documentsRoot === legacyDocumentsRoot) {
      throw httpError(400, "Definição anterior inválida.");
    }
    const path = await safePath(legacyDocumentsRoot, id + ".json");
    const document = JSON.parse(await readFile(path, "utf8"));
    if (document.id !== id || document.sampleId !== sampleId) throw httpError(422, "Definição anterior incompatível.");
    const result = await serializeManagedWrite(async () => {
      const existing = await readManaged(id).catch(error => {
        if (error.status === 404) return null;
        throw error;
      });
      if (existing) throw httpError(409, "Este encaixe já existe no projeto.");
      const checked = await validateManaged(document, sampleId, id);
      return saveManaged(checked);
    });
    return send(201, result.document, result.etag);
  }
  if (method === "POST" && ["documents", "validate"].includes(route)) {
    const { sampleId, document } = await readBody(req);
    const draft = await validateManaged(document, sampleId, randomUUID());
    if (route === "validate") return send(200, { valid: true });
    const saved = await serializeManagedWrite(() => saveManaged(draft));
    return send(201, saved.document, saved.etag);
  }
  if (method === "POST" && /^documents\/[0-9a-f-]+\/apply$/.test(route)) {
    const id = route.split("/")[1];
    if (!uuid.test(id)) throw httpError(400, "ID de documento inválido.");
    const input = await readBody(req, 2_048);
    const saved = await readManaged(id);
    if (input?.documentId !== id || input?.revision !== saved.document.revision ||
        input?.sampleId !== saved.document.sampleId) {
      throw httpError(409, "A revisão salva mudou. Salve novamente antes de aplicar.");
    }
    const choice = input.choice ?? "apply";
    if (!["apply", "keep", "replace"].includes(choice)) throw httpError(400, "Escolha de aplicação inválida.");
    if (choice !== "apply") {
      if (typeof input.expectedStateHash !== "string" || !/^[a-f0-9]{64}$/i.test(input.expectedStateHash)) {
        throw httpError(400, "Hash do estado local inválido.");
      }
      const prior = await readJsonFile(attachmentApplyResponsePath);
      if (prior?.status !== "conflict" || prior.documentId !== id ||
          prior.revision !== saved.document.revision || !input.expectedStateHash ||
          prior.currentStateHash !== input.expectedStateHash) {
        throw httpError(409, "O estado local mudou desde a confirmação do conflito. Consulte novamente e tente outra vez.");
      }
    }
    if (choice === "keep") return send(200, { documentId: id, revision: saved.document.revision,
      sampleId: saved.document.sampleId, status: "kept", diagnostic: "A configuração local foi mantida; a revisão continua salva e não aplicada." });
    const request = {
      requestId: randomUUID(), documentId: id, revision: saved.document.revision,
      sampleId: saved.document.sampleId, choice,
      expectedStateHash: choice === "replace" ? input.expectedStateHash : "",
      createdAtUtc: new Date().toISOString(), status: "pending",
    };
    await serializeBridgeRequestWrite(async () => {
      const folderPending = await hasPendingBridgeRequest(sourceFolderRequestPath, sourceFolderResponsePath, SOURCE_FOLDER_REQUEST_TTL_MS);
      const preparationPending = await hasPendingBridgeRequest(sourcePreparationRequestPath, sourcePreparationResponsePath, SOURCE_PREPARATION_REQUEST_TTL_MS);
      const applicationPending = await hasPendingBridgeRequest(attachmentApplyRequestPath, attachmentApplyResponsePath, ATTACHMENT_APPLY_REQUEST_TTL_MS);
      const actionImportPending = await hasPendingBridgeRequest(actionImportRequestPath, actionImportResponsePath, ACTION_IMPORT_REQUEST_TTL_MS);
      const actionPublishPending = await hasPendingBridgeRequest(actionPublishRequestPath, actionPublishResponsePath, ACTION_PUBLISH_REQUEST_TTL_MS);
      if (folderPending || preparationPending || applicationPending || actionImportPending || actionPublishPending) throw httpError(409, "O Unity já está processando outra solicitação.");
      await rm(attachmentApplyResponsePath, { force: true });
      await writeAtomicJson(attachmentApplyRequestPath, request);
    });
    return send(202, { requestId: request.requestId, documentId: id, revision: request.revision,
      sampleId: request.sampleId, status: "pending" });
  }
  if (method === "GET" && /^applications\/[0-9a-f-]+$/.test(route)) {
    const requestId = route.slice("applications/".length);
    if (!uuid.test(requestId)) throw httpError(400, "ID de solicitação inválido.");
    const result = await readJsonFile(attachmentApplyResponsePath);
    if (result?.requestId === requestId) return send(200, result);
    const current = await readJsonFile(attachmentApplyRequestPath);
    if (current?.requestId !== requestId) throw httpError(404, "Solicitação de aplicação não encontrada.");
    if (Date.now() - Date.parse(current.createdAtUtc) >= ATTACHMENT_APPLY_REQUEST_TTL_MS) {
      const expired = { ...current, status: "expired", diagnostic: "O Unity Editor não confirmou a aplicação dentro do prazo." };
      await writeAtomicJson(attachmentApplyResponsePath, expired);
      await rm(attachmentApplyRequestPath, { force: true });
      return send(200, expired);
    }
    return send(200, { requestId, documentId: current.documentId, revision: current.revision,
      sampleId: current.sampleId, status: "pending" });
  }
  const match = /^documents\/([^/]+)(?:\/(export))?$/.exec(route);
  if (!match) throw httpError(404, "Operação de autoria desconhecida.");
  const [, id, operation] = match;
  if (method === "PUT" && !operation) {
    const draft = await readBody(req);
    const result = await serializeManagedWrite(async () => {
      const current = await readManaged(id);
      if (req.headers["if-match"] !== current.etag) return { ...current, conflict: true };
      const checked = await validateManaged(draft, current.document.sampleId, id);
      // Salvar sem mudança não cria revisão: o Unity responde "já aplicado" e a cena não muda (spec 122).
      const withoutRevision = ({ revision, ...rest }) => canonical(rest);
      if (withoutRevision(checked) === withoutRevision(current.document)) return current;
      return saveManaged(checked);
    });
    return send(result.conflict ? 409 : 200, result.conflict
      ? { error: "Conflito. Releia o documento antes de gravar.", document: result.document }
      : result.document, result.etag);
  }
  if (method === "GET") {
    const { document, etag } = await readManaged(id);
    const manifest = await manifestForDocument(document, document.sampleId);
    assertDocumentMatchesManifest(document, manifest);
    const generationChanged = document.generationId !== manifest.generationId;
    if (operation && generationChanged) throw staleDocumentError("Salve a definição novamente para usar a geração atual.");
    if (operation === "export" && url.searchParams.get("revision") !== document.revision) {
      return send(409, { error: "A revisão solicitada mudou.", document }, etag);
    }
    if (!operation && !generationChanged && ifNoneMatchMatches(req.headers["if-none-match"], etag)) {
      res.writeHead(304, { ETag: etag, "Cache-Control": "no-store" });
      return res.end();
    }
    return send(200, { ...document, generationId: manifest.generationId }, etag);
  }
  throw httpError(404, "Operação de autoria desconhecida.");
}

async function handleTemplates(req, res, url) {
  const noStore = { "Cache-Control": "no-store" };
  if (url.pathname === "/api/tools" && req.method === "GET") {
    return response(res, 200, toolLibrary(await readSourceCatalog()), noStore);
  }
  if (url.pathname === "/api/templates" && req.method === "GET") {
    return response(res, 200, { folder: "Assets/_Project/Studio/Templates", templates: await templateStore.list() }, noStore);
  }
  if (url.pathname === "/api/templates" && req.method === "POST") {
    const library = toolLibrary(await readSourceCatalog());
    const saved = await templateStore.save(await readBody(req), library);
    return response(res, 201, saved, { ...noStore, ETag: saved.etag });
  }
  if (url.pathname === "/api/categories" && req.method === "GET") {
    return response(res, 200, { categories: await categoryStore.list() }, noStore);
  }
  if (url.pathname.startsWith("/api/categories/")) {
    const id = decodeURIComponent(url.pathname.slice("/api/categories/".length));
    if (req.method === "GET") {
      const { document, etag } = await categoryStore.read(id);
      return response(res, 200, { document, etag }, { ...noStore, ETag: etag });
    }
    if (req.method === "PUT") {
      const library = toolLibrary(await readSourceCatalog());
      const saved = await categoryStore.save(id, await readBody(req), library, { ifMatch: req.headers["if-match"] ?? null });
      return response(res, 200, saved, { ...noStore, ETag: saved.etag });
    }
    throw new TemplateError(405, "Operação de categoria indisponível.");
  }
  const file = decodeURIComponent(url.pathname.slice("/api/templates/".length));
  if (req.method === "GET") {
    const { document, etag } = await templateStore.read(file);
    return response(res, 200, { file, document, etag }, { ...noStore, ETag: etag });
  }
  if (req.method === "PUT") {
    const library = toolLibrary(await readSourceCatalog());
    const saved = await templateStore.save(await readBody(req), library, { file, ifMatch: req.headers["if-match"] ?? null });
    return response(res, 200, saved, { ...noStore, ETag: saved.etag });
  }
  throw new TemplateError(405, "Operação de template indisponível.");
}

function authorized(req) {
  return Boolean(agentToken && req.headers.authorization === "Bearer " + agentToken);
}

let bridgeRequestWriteTail = Promise.resolve();
async function serializeBridgeRequestWrite(action) {
  const previous = bridgeRequestWriteTail;
  let release;
  bridgeRequestWriteTail = new Promise(resolvePromise => { release = resolvePromise; });
  await previous;
  try { return await action(); }
  finally { release(); }
}

async function hasPendingBridgeRequest(requestPath, responsePath, ttlMs) {
  const [request, result] = await Promise.all([readJsonFile(requestPath), readJsonFile(responsePath)]);
  return request?.status === "pending" && result?.requestId !== request.requestId &&
    Date.now() - Date.parse(request.createdAtUtc) < ttlMs;
}

async function handle(req, res) {
  const url = new URL(req.url, "http://127.0.0.1");
  const publicPort = Number(process.env.STUDIO_PUBLIC_PORT ?? port);
  const allowedHosts = new Set(["127.0.0.1:" + publicPort, "localhost:" + publicPort]);
  const internalHost = process.env.STUDIO_INTERNAL_HOST ?? "";
  if (/^[a-z0-9.-]+:[0-9]{1,5}$/.test(internalHost) && Number(internalHost.split(":").at(-1)) === port) {
    allowedHosts.add(internalHost);
  }
  if (!allowedHosts.has(req.headers.host) ||
      (req.headers.origin && req.headers.origin !== "http://" + req.headers.host) ||
      (req.headers["sec-fetch-site"] && !["same-origin", "none"].includes(req.headers["sec-fetch-site"]))) {
    return response(res, 403, { error: "Origem local inválida." });
  }
  if (url.pathname === "/api/tools" || url.pathname === "/api/templates" || url.pathname.startsWith("/api/templates/") ||
      url.pathname === "/api/categories" || url.pathname.startsWith("/api/categories/")) {
    // Templates de ferramenta: a origem já é restrita ao loopback acima, então não pedimos a chave de autoria.
    try { await handleTemplates(req, res, url); }
    catch (error) {
      const status = error instanceof TemplateError ? error.status : error instanceof SyntaxError ? 400 : error.code === "ENOENT" ? 404 : 500;
      response(res, status, { error: status === 404 && !(error instanceof TemplateError)
        ? "Prévia das ferramentas indisponível: abra o Unity e use Freyja › Studio › Preparar ferramentas para o Studio."
        : error.message, field: error.field ?? "template" }, { "Cache-Control": "no-store" });
    }
    return;
  }
  if (url.pathname === "/api/routine/day" && req.method === "GET") {
    // Retrato da Rotina: Unity pela ponte; com o Unity fechado, o último retrato salvo deste contexto.
    try {
      response(res, 200, await routineDay.day(url.searchParams.get("context")), { "Cache-Control": "no-store" });
    } catch (error) {
      const status = error instanceof RoutineError ? error.status : 500;
      response(res, status, { error: error instanceof RoutineError ? error.message : "Falha ao obter a rotina: " + error.message,
        ...(error.accepted ? { accepted: error.accepted } : {}) }, { "Cache-Control": "no-store" });
    }
    return;
  }
  if (url.pathname === "/api/routine/live" && req.method === "GET") {
    try {
      response(res, 200, await routineDay.live(), { "Cache-Control": "no-store" });
    } catch (error) {
      response(res, 500, { error: "Falha ao ler o estado ao vivo: " + error.message }, { "Cache-Control": "no-store" });
    }
    return;
  }
  if (url.pathname === "/api/authoring-status" && req.method === "GET") {
    return response(res, 200, { configured: Boolean(agentToken), authorized: authorized(req) }, { "Cache-Control": "no-store" });
  }
  if (url.pathname === "/api/source-folders/select" && req.method === "POST") {
    if (!authorized(req)) return response(res, 403, { error: "Seleção de pastas requer a credencial de autoria local." });
    try {
      const input = await readBody(req, 1_024);
      if (!new Set(["models", "animations", "props", "animationOutput", "propOutput"]).has(input?.category)) {
        throw httpError(400, "Selecione uma origem ou destino de saída válido.");
      }
      const request = {
        requestId: randomUUID(),
        category: input.category,
        status: "pending",
        createdAtUtc: new Date().toISOString(),
      };
      await serializeBridgeRequestWrite(async () => {
        const folderPending = await hasPendingBridgeRequest(sourceFolderRequestPath, sourceFolderResponsePath, SOURCE_FOLDER_REQUEST_TTL_MS);
        const preparationPending = await hasPendingBridgeRequest(sourcePreparationRequestPath, sourcePreparationResponsePath, SOURCE_PREPARATION_REQUEST_TTL_MS);
        const publishPending = await hasPendingBridgeRequest(actionPublishRequestPath, actionPublishResponsePath, ACTION_PUBLISH_REQUEST_TTL_MS);
        if (folderPending || preparationPending || publishPending) throw httpError(409, "O Editor já está aguardando outra solicitação.");
        await rm(sourceFolderResponsePath, { force: true });
        await writeAtomicJson(sourceFolderRequestPath, request);
      });
      response(res, 202, { requestId: request.requestId, status: request.status }, { "Cache-Control": "no-store" });
    } catch (error) {
      response(res, error.status ?? 400, { error: error.message }, { "Cache-Control": "no-store" });
    }
    return;
  }
  if (url.pathname === "/api/source-preparation" && req.method === "POST") {
    if (!authorized(req)) return response(res, 403, { error: "Preparar recursos requer a credencial de autoria local." });
    try {
      const input = await readBody(req, 4_096);
      if (!Array.isArray(input?.items) || input.items.length < 1 || input.items.length > MAX_SOURCE_PREPARATION_ITEMS) {
        throw httpError(400, `Selecione de 1 a ${MAX_SOURCE_PREPARATION_ITEMS} recursos por vez.`);
      }
      const seen = new Set();
      const items = input.items.map(item => {
        if (!item || !/^[a-f0-9]{32}:-?[0-9]+$/i.test(item.id ?? "") || !["model", "animation", "prop"].includes(item.type)) {
          throw httpError(400, "Cada recurso precisa de identidade Unity e categoria válidas.");
        }
        if (seen.has(item.id)) throw httpError(400, "O pedido contém recursos duplicados.");
        seen.add(item.id);
        return { id: item.id, type: item.type };
      });
      const hasAnimation = items.some(item => item.type === "animation");
      const characterId = input?.characterId ?? null;
      if (characterId !== null && !/^[a-f0-9]{32}:-?[0-9]+$/i.test(characterId)) {
        throw httpError(400, "O modelo escolhido precisa de identidade Unity válida.");
      }
      if (hasAnimation && !characterId) throw httpError(400, "Escolha um modelo de personagem antes de preparar animações.");
      const catalog = await readSourceCatalog();
      if (items.some(item => item.type === "prop" && catalog.folders?.props?.path === "Assets")) {
        throw httpError(422, "A pasta de props está ampla demais. Escolha uma pasta específica de props antes de preparar objetos.");
      }
      if (items.some(item => item.type === "model" && catalog.folders?.models?.path === "Assets")) {
        throw httpError(422, "A pasta de modelos está ampla demais. Escolha uma pasta específica de modelos.");
      }
      const characterModel = characterId
        ? catalog.items.find(entry => entry.type === "model" && entry.id.toLowerCase() === characterId.toLowerCase()) : null;
      if (hasAnimation && characterModel && characterModel.status !== "ready") {
        throw httpError(422, `Prepare o modelo ${characterModel.name} antes de preparar animações para ele.`);
      }
      for (const item of items) {
        const found = catalog.items.find(entry => entry.id === item.id && entry.type === item.type);
        if (!found) throw httpError(404, "Um dos recursos não está mais no catálogo. Atualize a biblioteca.");
        const preparedForOtherCharacter = found.type === "animation" && found.status === "ready" &&
          characterId && identityKey(found.character) !== characterId.toLowerCase();
        if (!["not-prepared", "failed"].includes(found.status) && !preparedForOtherCharacter) {
          throw httpError(409, found.status === "ready" ? `${found.name} já está preparado.` : `${found.name} não pode ser preparado agora.`);
        }
      }
      const request = { requestId: randomUUID(), items, ...(characterId ? { characterId } : {}), status: "pending", createdAtUtc: new Date().toISOString() };
      await serializeBridgeRequestWrite(async () => {
        const preparationPending = await hasPendingBridgeRequest(sourcePreparationRequestPath, sourcePreparationResponsePath, SOURCE_PREPARATION_REQUEST_TTL_MS);
        const folderPending = await hasPendingBridgeRequest(sourceFolderRequestPath, sourceFolderResponsePath, SOURCE_FOLDER_REQUEST_TTL_MS);
        const publishPending = await hasPendingBridgeRequest(actionPublishRequestPath, actionPublishResponsePath, ACTION_PUBLISH_REQUEST_TTL_MS);
        if (preparationPending || folderPending || publishPending) throw httpError(409, "O Unity já está processando outra solicitação.");
        await rm(sourcePreparationResponsePath, { force: true });
        await writeAtomicJson(sourcePreparationRequestPath, request);
      });
      response(res, 202, { requestId: request.requestId, status: request.status }, { "Cache-Control": "no-store" });
    } catch (error) {
      response(res, error.status ?? 400, { error: error.message }, { "Cache-Control": "no-store" });
    }
    return;
  }
  if (url.pathname.startsWith("/api/source-preparation/") && req.method === "GET") {
    if (!authorized(req)) return response(res, 403, { error: "Preparar recursos requer a credencial de autoria local." });
    const requestId = url.pathname.slice("/api/source-preparation/".length);
    if (!uuid.test(requestId)) return response(res, 400, { error: "ID de solicitação inválido." }, { "Cache-Control": "no-store" });
    try {
      const result = await readJsonFile(sourcePreparationResponsePath);
      if (result?.requestId === requestId) {
        response(res, 200, result, { "Cache-Control": "no-store" });
        return;
      }
      const current = await readJsonFile(sourcePreparationRequestPath);
      if (current?.requestId !== requestId) {
        response(res, 404, { error: "Solicitação de preparação não encontrada." }, { "Cache-Control": "no-store" });
        return;
      }
      if (Date.now() - Date.parse(current.createdAtUtc) >= SOURCE_PREPARATION_REQUEST_TTL_MS) {
        const expired = { requestId, status: "expired", diagnostic: "O Unity Editor não concluiu a preparação a tempo." };
        await writeAtomicJson(sourcePreparationResponsePath, expired);
        await rm(sourcePreparationRequestPath, { force: true });
        response(res, 200, expired, { "Cache-Control": "no-store" });
        return;
      }
      response(res, 200, { requestId, status: "pending" }, { "Cache-Control": "no-store" });
    } catch (error) {
      response(res, 500, { error: "Não foi possível consultar a preparação: " + error.message }, { "Cache-Control": "no-store" });
    }
    return;
  }
  if (url.pathname.startsWith("/api/source-folders/select/") && req.method === "DELETE") {
    if (!authorized(req)) return response(res, 403, { error: "Seleção de pastas requer a credencial de autoria local." });
    const requestId = url.pathname.slice("/api/source-folders/select/".length);
    if (!uuid.test(requestId)) return response(res, 400, { error: "ID de solicitação inválido." }, { "Cache-Control": "no-store" });
    try {
      let cancelled = null;
      await serializeBridgeRequestWrite(async () => {
        const [current, result] = await Promise.all([readJsonFile(sourceFolderRequestPath), readJsonFile(sourceFolderResponsePath)]);
        if (current?.requestId !== requestId || result?.requestId === requestId) return;
        cancelled = { requestId, status: "cancelled", diagnostic: "Seleção cancelada no Studio; a pasta anterior foi mantida." };
        await writeAtomicJson(sourceFolderResponsePath, cancelled);
        await rm(sourceFolderRequestPath, { force: true });
      });
      if (!cancelled) return response(res, 404, { error: "Solicitação já concluída ou inexistente." }, { "Cache-Control": "no-store" });
      response(res, 200, cancelled, { "Cache-Control": "no-store" });
    } catch (error) {
      response(res, 500, { error: "Não foi possível cancelar a seleção: " + error.message }, { "Cache-Control": "no-store" });
    }
    return;
  }
  if (url.pathname.startsWith("/api/source-folders/select/") && req.method === "GET") {
    if (!authorized(req)) return response(res, 403, { error: "Seleção de pastas requer a credencial de autoria local." });
    const requestId = url.pathname.slice("/api/source-folders/select/".length);
    if (!uuid.test(requestId)) return response(res, 400, { error: "ID de solicitação inválido." }, { "Cache-Control": "no-store" });
    try {
      const result = await readJsonFile(sourceFolderResponsePath);
      if (result?.requestId === requestId) {
        response(res, 200, result, { "Cache-Control": "no-store" });
        return;
      }
      const current = await readJsonFile(sourceFolderRequestPath);
      if (current?.requestId !== requestId) {
        response(res, 404, { error: "Solicitação não encontrada." }, { "Cache-Control": "no-store" });
        return;
      }
      if (Date.now() - Date.parse(current.createdAtUtc) >= SOURCE_FOLDER_REQUEST_TTL_MS) {
        const expired = { requestId, status: "expired", diagnostic: "O Unity Editor não concluiu a seleção a tempo." };
        await writeAtomicJson(sourceFolderResponsePath, expired);
        await rm(sourceFolderRequestPath, { force: true });
        response(res, 200, expired, { "Cache-Control": "no-store" });
        return;
      }
      response(res, 200, { requestId, status: "pending" }, { "Cache-Control": "no-store" });
    } catch (error) {
      response(res, 500, { error: "Não foi possível consultar a seleção: " + error.message }, { "Cache-Control": "no-store" });
    }
    return;
  }
  if (url.pathname === "/api/source-folders" && req.method === "GET") {
    try {
      const list = await animationFolders.list();
      return response(res, 200, { ...list, knownSuggestions: KNOWN_SUGGESTIONS }, { "Cache-Control": "no-store" });
    } catch (error) {
      return response(res, error.status ?? 500, { error: error.message, code: error.code ?? "error" }, { "Cache-Control": "no-store" });
    }
  }
  if (url.pathname === "/api/source-folders/animations" && req.method === "PUT") {
    if (!authorized(req)) return response(res, 403, { error: "Alterar pastas requer a credencial de autoria local." }, { "Cache-Control": "no-store" });
    try {
      const input = await readBody(req, 16_000);
      const saved = await animationFolders.replace(input?.animationFolders);
      return response(res, 200, saved, { "Cache-Control": "no-store" });
    } catch (error) {
      const current = error.animationFolders ? { animationFolders: error.animationFolders, suggestions: error.suggestions } : {};
      return response(res, error.status ?? 400, { error: error.message, code: error.code ?? "invalid", ...current }, { "Cache-Control": "no-store" });
    }
  }
  if (url.pathname === "/api/animations/prepare" && req.method === "POST") {
    if (!authorized(req)) return response(res, 403, { error: "Preparar animações requer a credencial de autoria local." }, { "Cache-Control": "no-store" });
    try {
      const ids = validateBatchIds(await readBody(req, 16_000));
      const catalog = await readSourceCatalog();
      const byId = new Map(catalog.items.filter((entry) => entry.type === "animation").map((entry) => [entry.id, entry]));
      const preparable = [];
      const skipped = [];
      for (const id of ids) {
        const found = byId.get(id);
        if (!found) throw new AnimationBridgeError(404, "Uma das animações não está mais no catálogo. Atualize a biblioteca.", "not_found");
        const state = found.state ?? (found.status === "ready" ? "ready" : "not-prepared");
        if (state === "ready") skipped.push({ id, reason: "já preparada" });
        else if (state === "not-prepared") preparable.push(id);
        else throw new AnimationBridgeError(422, `${found.displayName ?? found.name} não pode ser preparada: ${found.diagnostic || state}.`, "not_preparable");
      }
      if (preparable.length === 0) throw new AnimationBridgeError(409, "Nenhuma animação selecionada precisa de preparação.", "nothing_to_prepare");
      const started = await animationFolders.startBatch(preparable);
      return response(res, 202, { ...started, skipped }, { "Cache-Control": "no-store" });
    } catch (error) {
      const status = error instanceof AnimationBridgeError ? error.status : error.status ?? (error instanceof SyntaxError ? 400 : 500);
      return response(res, status, { error: error.message, code: error.code ?? "error" }, { "Cache-Control": "no-store" });
    }
  }
  if (url.pathname.startsWith("/api/animations/prepare/") && (req.method === "GET" || req.method === "DELETE")) {
    if (req.method === "DELETE" && !authorized(req)) return response(res, 403, { error: "Cancelar requer a credencial de autoria local." }, { "Cache-Control": "no-store" });
    const requestId = url.pathname.slice("/api/animations/prepare/".length);
    if (!uuid.test(requestId)) return response(res, 400, { error: "ID de solicitação inválido.", code: "invalid" }, { "Cache-Control": "no-store" });
    try {
      const result = req.method === "GET" ? await animationFolders.batchStatus(requestId) : await animationFolders.cancelBatch(requestId);
      return response(res, req.method === "GET" ? 200 : 202, result, { "Cache-Control": "no-store" });
    } catch (error) {
      return response(res, error.status ?? 500, { error: error.message, code: error.code ?? "error" }, { "Cache-Control": "no-store" });
    }
  }
  if (agentToken && req.method !== "GET" &&
      ["/api/document", "/api/captures", "/api/browser-comparison"].includes(url.pathname) && !authorized(req)) {
    return response(res, 403, { error: "A gravação requer a credencial do serviço local." });
  }
  // Spec 133 (T004): catálogo de interação exportado pelo Unity (prefabs, ações publicadas, capacidades). Só leitura.
  if (url.pathname === "/api/interaction-catalog") {
    if (!authorized(req)) return response(res, 403, { error: "Catálogo de interação requer a credencial do serviço local." }, { "Cache-Control": "no-store" });
    if (req.method !== "GET") return response(res, 405, { error: "Operação não suportada.", code: "method_not_allowed" }, { "Cache-Control": "no-store" });
    try {
      const catalog = await readInteractionCatalog();
      if (!catalog) return response(res, 404, { error: "Catálogo de interação ausente: exporte pelo Unity.", code: "catalog_missing" }, { "Cache-Control": "no-store" });
      return response(res, 200, await enrichInteractionCatalog(catalog), { "Cache-Control": "no-store" });
    } catch (error) {
      return response(res, error.status ?? 500, { error: error.message, code: "catalog_invalid" }, { "Cache-Control": "no-store" });
    }
  }
  if (url.pathname === "/api/interaction-profiles" || url.pathname.startsWith("/api/interaction-profiles/")) {
    if (!authorized(req)) return response(res, 403, { error: "Perfis de interação requerem a credencial do serviço local." });
    try { await handleInteractionProfiles(req, res, url); }
    catch (error) { sendInteractionProfileError(res, error); }
    return;
  }
  if (url.pathname === "/api/actions" || url.pathname.startsWith("/api/actions/")) {
    if (!authorized(req)) return response(res, 403, { error: "Ações requerem a credencial do serviço local." });
    try { await handleActions(req, res, url); }
    catch (error) { response(res, error.status ?? (error instanceof SyntaxError ? 400 : 500), { error: error.status ? error.message : "Falha ao processar ação.", field: error.field ?? "document", ...(error.code ? { code: error.code } : {}) }, { "Cache-Control": "no-store" }); }
    return;
  }
  if (url.pathname.startsWith("/api/authoring/")) {
    if (!authorized(req)) {
      return response(res, 403, { error: "Autoria requer a credencial do serviço local." });
    }
    try { await handleManaged(req, res, url); }
    catch (error) { response(res, error.status ?? 400, { error: error.message }); }
    return;
  }
  if (req.method === "GET" && url.pathname === "/api/unity-report") {
    try {
      const report = await readUnityReport();
      response(res, 200, report);
    } catch (error) {
      response(res, error.code === "ENOENT" ? 404 : 422, { error: "Relatório Unity indisponível: " + error.message });
    }
    return;
  }
  if (req.method === "GET" && url.pathname === "/api/unity-application") {
    const sampleId = url.searchParams.get("sample") ?? "collect_water";
    response(res, 200, await readUnityApplicationStatus(sampleId, url.searchParams.get("document") ?? ""), { "Cache-Control": "no-store" });
    return;
  }
  if (req.method === "POST" && url.pathname === "/api/captures") {
    try {
      if (!["127.0.0.1", "::1", "::ffff:127.0.0.1"].includes(req.socket.remoteAddress)) {
        response(res, 403, { error: "Capturas só podem ser gravadas por loopback." });
        return;
      }
      const capture = await readBody(req, MAX_CAPTURE_BODY_BYTES);
      if (uuid.test(capture?.document?.id) && !authorized(req)) throw httpError(403, "Captura requer a credencial do serviço local.");
      const sampleId = url.searchParams.get("sample") ?? "collect_water";
      const manifest = await manifestForDocument(capture.document, sampleId);
      const { png, clip } = validateCaptureRequest(capture, manifest);
      const saved = await writeCapture(capture, manifest, png, clip, sampleId);
      response(res, 201, saved, { "Cache-Control": "no-store" });
    } catch (error) {
      response(res, error.status ?? 400, { error: error.message }, { "Cache-Control": "no-store" });
    }
    return;
  }
  if (req.method === "POST" && url.pathname === "/api/browser-comparison") {
    try {
      const remote = req.socket.remoteAddress;
      if (!["127.0.0.1", "::1", "::ffff:127.0.0.1"].includes(remote)) {
        response(res, 403, { error: "A comparação só pode ser gravada por loopback." });
        return;
      }
      const comparison = await readBody(req);
      const [manifest, unityReport] = await Promise.all([readManifest(), readUnityReport()]);
      if (comparison?.schemaVersion !== 1 || comparison.generationId !== manifest.generationId ||
          comparison.generationId !== unityReport.generationId || !Array.isArray(comparison.samples) ||
          comparison.samples.length !== 10) {
        throw new Error("Geração ou quantidade de amostras incompatível com o relatório Unity.");
      }
      const expectedSamples = new Set(unityReport.clips.flatMap((clip) =>
        clip.samples.map((sample) => clip.id + "|" + sample.timeSeconds)));
      const seenSamples = new Set();
      for (const sample of comparison.samples) {
        const key = sample.clipId + "|" + sample.timeSeconds;
        if (!expectedSamples.has(key) || seenSamples.has(key)) {
          throw new Error("Amostra não pertence aos dez pares clip/instante do relatório Unity.");
        }
        seenSamples.add(key);
      }
      if (seenSamples.size !== expectedSamples.size) {
        throw new Error("A comparação não contém todos os pares clip/instante do relatório Unity.");
      }
      const serialized = JSON.stringify(comparison, null, 2) + "\n";
      await mkdir(dirname(browserReportPath), { recursive: true });
      const temporary = browserReportPath + "." + randomUUID() + ".tmp";
      await writeFile(temporary, serialized, { flag: "wx" });
      await rename(temporary, browserReportPath);
      response(res, 201, { saved: true, path: "data/browser-comparison.json", generationId: comparison.generationId });
    } catch (error) {
      response(res, error.status ?? 400, { error: error.message });
    }
    return;
  }
  if (req.method === "GET" && url.pathname === "/api/source-manifest") {
    try {
      response(res, 200, await readSourceManifest(url.searchParams.get("clip"), url.searchParams.get("prop")),
        { "Cache-Control": "no-store" });
    } catch (error) {
      response(res, error.status ?? 422, { error: error.message }, { "Cache-Control": "no-store" });
    }
    return;
  }
  if (req.method === "GET" && url.pathname === "/api/locations") {
    // Spec 128: lista de locais nomeados exportada pelo Unity. Ausente = 404 com aviso claro (a UI mostra e segue).
    const text = await readFile(locationsPath, "utf8").catch(() => null);
    if (text === null) return response(res, 404, { error: "Lista de locais não exportada. Exporte a cena Ilha_Principal pelo Unity (gera previews/locations.json).", code: "locations_unavailable" }, { "Cache-Control": "no-store" });
    let document;
    try { document = JSON.parse(text); } catch { return response(res, 409, { error: "Lista de locais inválida (JSON).", code: "locations_invalid" }, { "Cache-Control": "no-store" }); }
    if (!locationIndex(document)) return response(res, 409, { error: "Lista de locais sem o campo locations.", code: "locations_invalid" }, { "Cache-Control": "no-store" });
    return response(res, 200, document, { "Cache-Control": "no-store" });
  }
  if (req.method === "GET" && url.pathname === "/api/source-catalog") {
    try { response(res, 200, await readSourceCatalog(), { "Cache-Control": "no-store" }); }
    catch (error) {
      response(res, error.code === "ENOENT" ? 404 : 422,
        { error: error.code === "ENOENT" ? "Configure e prepare as pastas no Unity." : error.message },
        { "Cache-Control": "no-store" });
    }
    return;
  }
  if (req.method === "GET" && url.pathname === "/api/manifest") {
    try {
      response(res, 200, await readManifest(url.searchParams.get("sample") ?? "collect_water"));
    } catch (error) {
      manifestFailure(res, error);
    }
    return;
  }
  if (url.pathname.startsWith("/api/preview/") && req.method === "GET") {
    try {
      const requested = decodeURIComponent(url.pathname.slice("/api/preview/".length));
      const captureFile = /^captures\/([a-f0-9-]+)\.(png|json)$/.exec(requested);
      const manifests = captureFile ? [] : await Promise.all(Object.keys(sampleDefinitions)
        .map(id => readManifest(id).catch(() => null)));
      const legacy = (captureFile && uuid.test(captureFile[1])) || manifests.some(manifest =>
        manifest && [manifest.character.previewPath, ...manifest.props.map(prop => prop.previewPath)].includes(requested));
      const path = legacy ? await safePath(previewRoot, requested) : await publishedSourceFile(requested);
      const body = await readFile(path);
      const extension = extname(path);
      const types = { ".glb": "model/gltf-binary", ".png": "image/png", ".json": "application/json; charset=utf-8" };
      res.writeHead(200, { "Content-Type": types[extension] ?? "application/octet-stream", "Cache-Control": "no-store" });
      res.end(body);
    } catch (error) {
      response(res, 404, { error: error.message });
    }
    return;
  }
  if (req.method === "GET" && url.pathname === "/api/document") {
    const sampleId = url.searchParams.get("sample") ?? "collect_water";
    const sample = sampleDefinitions[sampleId];
    if (!sample) {
      response(res, 404, { error: "Amostra desconhecida." }, { "Cache-Control": "no-store" });
      return;
    }
    let content;
    try {
      content = await readFile(sample.documentPath, "utf8");
    } catch {
      response(res, 404, { error: "Documento de teste ainda não existe." }, { "Cache-Control": "no-store" });
      return;
    }
    let document;
    try {
      document = JSON.parse(content);
    } catch (error) {
      response(res, 422, { error: "Documento inválido: " + error.message }, { "Cache-Control": "no-store" });
      return;
    }
    const etag = documentEtag(content);
    try {
      const manifest = await readManifest(sampleId);
      assertDocumentMatchesManifest(document, manifest);
      document.generationId = manifest.generationId;
      if (ifNoneMatchMatches(req.headers["if-none-match"], etag)) {
        res.writeHead(304, { ETag: etag, "Cache-Control": "no-store" });
        res.end();
      } else response(res, 200, document, { ETag: etag, "Cache-Control": "no-store" });
    } catch (error) {
      if (error.status === 409) {
        response(res, 409, { error: error.message, staleDocument: true }, { ETag: etag, "Cache-Control": "no-store" });
        return;
      }
      manifestFailure(res, error);
    }
    return;
  }
  if (req.method === "PUT" && url.pathname === "/api/document") {
    try {
      const sampleId = url.searchParams.get("sample") ?? "collect_water";
      const sample = sampleDefinitions[sampleId];
      if (!sample) throw new Error("Amostra desconhecida.");
      const document = await readBody(req);
      if (sampleId === "fish" && document.id !== "ivo-fishing-rod") throw new Error("Documento incompatível com a amostra de pesca.");
      validateDocument(document);
      assertDocumentMatchesManifest(document, await readManifest(sampleId));
      const result = await serializeDocumentWrite(async () => {
        const current = await readFile(sample.documentPath, "utf8").catch(() => null);
        const expected = current === null ? "*" : documentEtag(current);
        if ((current === null && req.headers["if-none-match"] !== "*") ||
            (current !== null && req.headers["if-match"] !== expected)) return { conflict: current, etag: expected };
        document.revision = randomUUID();
        const serialized = JSON.stringify(document, null, 2) + "\n";
        await mkdir(dirname(sample.documentPath), { recursive: true });
        const temporary = sample.documentPath + "." + randomUUID() + ".tmp";
        await writeFile(temporary, serialized, { flag: "wx" });
        await rename(temporary, sample.documentPath);
        return { serialized, etag: documentEtag(serialized) };
      });
      if (result?.conflict !== undefined) {
        response(res, 409, {
          error: "Conflito. Releia o documento antes de gravar.",
          document: result.conflict === null ? null : JSON.parse(result.conflict),
        }, { ETag: result.etag, "Cache-Control": "no-store" });
        return;
      }
      response(res, 200, document, { ETag: result.etag, "Cache-Control": "no-store" });
    } catch (error) {
      response(res, error.status ?? 400, { error: error.message });
    }
    return;
  }
  if (req.method === "GET") {
    // A tela simples de templates é a entrada; o Studio completo continua em /avancado.
    const requested = url.pathname === "/" ? "templates.html" : url.pathname === "/avancado" ? "index.html"
      : url.pathname === "/rotina" ? "routine.html" : url.pathname === "/interacao" ? "interaction.html" : url.pathname.slice(1);
    try {
      if (!staticFiles.has(requested) && !/^node_modules\/three\/(build|examples\/jsm)\/.+\.js$/.test(requested)) {
        throw new Error("Recurso estático indisponível.");
      }
      const path = await safePath(root, requested);
      const body = await readFile(path);
      const types = { ".html": "text/html; charset=utf-8", ".css": "text/css; charset=utf-8", ".js": "text/javascript; charset=utf-8", ".json": "application/json; charset=utf-8" };
      // no-cache: o navegador revalida a cada carga e não roda JS antigo depois de atualizar o Studio.
      res.writeHead(200, { "Content-Type": types[extname(path)] ?? "application/octet-stream", "Cache-Control": "no-cache" });
      res.end(body);
    } catch {
      response(res, 404, { error: "Arquivo não encontrado." });
    }
    return;
  }
  response(res, 404, { error: "Rota não encontrada." });
}

const bindAddress = process.env.STUDIO_BIND === "0.0.0.0" ? "0.0.0.0" : "127.0.0.1";
createServer((req, res) => {
  handle(req, res).catch((error) => response(res, 500, { error: error.message }));
}).listen(port, bindAddress, () => {
  console.log("Freyja Studio Proof em http://127.0.0.1:" + port);
});
