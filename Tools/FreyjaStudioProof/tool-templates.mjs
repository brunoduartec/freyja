// Templates de uso de ferramenta (spec 120).
// Um template é um arquivo .tooluse (JSON) salvo em Assets/_Project/Studio/Templates/.
// O Unity o importa como ToolUseTemplate; o Studio o lista, reabre e regrava.
import { createHash, randomUUID } from "node:crypto";
import { mkdir, readdir, readFile, rename, rm, writeFile } from "node:fs/promises";
import { join } from "node:path";
import { maxTemplateScale, propDiagonalMeters } from "./prop-size.js";

export const TEMPLATE_KIND = "freyja.tooluse";
export const TEMPLATE_EXTENSION = ".tooluse";
export const TOOL_FOLDERS = Object.freeze({
  models: "Assets/_Project/Art/Characters/Residents/Moradores060/IvoBatista",
  animations: "Assets/_Project/Art/Animations/Tools",
  props: "Assets/_Project/Art/Props/Tools",
});
const MAX_TEMPLATE_BYTES = 16_000;
const FILE_PATTERN = /^[A-Za-z0-9][A-Za-z0-9_-]{0,63}\.tooluse$/;
const ID_PATTERN = /^[a-f0-9]{8}-[a-f0-9]{4}-4[a-f0-9]{3}-[89ab][a-f0-9]{3}-[a-f0-9]{12}$/;
const UNITY_ID = /^[a-f0-9]{32}:-?[0-9]+$/i;

export class TemplateError extends Error {
  constructor(status, message, field = "template") {
    super(message);
    this.status = status;
    this.field = field;
  }
}

/** Pivô do prop em metros do próprio prop (referencial Unity); ausente vira zero. */
function pivotVector(value) {
  if (value === undefined || value === null) return [0, 0, 0];
  if (!Array.isArray(value) || value.length !== 3 || !value.every(Number.isFinite) || value.some((item) => Math.abs(item) > 10)) {
    throw new TemplateError(422, "O pivô precisa de 3 números, cada um de no máximo 10 m.", "localPivot");
  }
  return value.map((item) => Math.round(Number(item) * 1e6) / 1e6);
}

const inFolder = (item, folder) => typeof item.path === "string" && item.path.startsWith(folder + "/");
const formatMeters = (value) => Number(value).toFixed(2).replace(".", ",");

/** Lista Ivo, as animações prontas para Ivo e os props prontos das pastas fixas. */
export function toolLibrary(catalog) {
  const items = Array.isArray(catalog?.items) ? catalog.items : [];
  const ready = items.filter((item) => item.status === "ready" && item.previewPath && UNITY_ID.test(item.id ?? ""));
  const character = ready.find((item) => item.type === "model" && inFolder(item, TOOL_FOLDERS.models)) ?? null;
  const characterKey = character ? `${character.guid}:${character.localFileId}` : "";
  // Spec 130: clipes de qualquer pasta configurada (catálogo com `package`/`state`); catálogo antigo segue por TOOL_FOLDERS.animations.
  const usableAnimation = (item) => item.package !== undefined ? true : inFolder(item, TOOL_FOLDERS.animations);
  const animations = ready
    .filter((item) => item.type === "animation" && usableAnimation(item) && animationState(item) === "ready")
    .filter((item) => !characterKey || `${item.character?.guid}:${item.character?.localFileId}` === characterKey)
    .filter((item) => Array.isArray(item.bones) && item.bones.length > 0)
    .map((item) => ({
      id: item.id, name: item.name, path: item.path, previewPath: item.previewPath, exportedName: item.exportedName,
      durationSeconds: item.durationSeconds, loop: Boolean(item.loop), bones: item.bones,
      sourceAsset: { guid: item.guid, localFileId: item.localFileId },
      package: item.package ?? "", group: item.group ?? "", displayName: item.displayName || item.name,
    }));
  // Todos os clipes do catálogo (inclusive não preparados, incompatíveis e ignorados) para o seletor pesquisável.
  const catalogAnimations = items
    .filter((item) => item.type === "animation" && UNITY_ID.test(item.id ?? ""))
    .map((item) => ({
      id: item.id, name: item.name, displayName: item.displayName || item.name, path: item.path,
      package: item.package ?? "", group: item.group ?? "", durationSeconds: Number(item.durationSeconds) || 0,
      loop: Boolean(item.loop), state: animationState(item), diagnostic: item.diagnostic ?? "",
    }));
  const props = ready
    .filter((item) => item.type === "prop" && inFolder(item, TOOL_FOLDERS.props))
    .map((item) => ({
      id: item.id, name: item.name, path: item.path, previewPath: item.previewPath,
      preparedScaleFactor: Number(item.preparedScaleFactor) > 0 ? Number(item.preparedScaleFactor) : 1,
      preparedDimensionsMeters: Array.isArray(item.preparedDimensionsMeters) ? item.preparedDimensionsMeters : null,
      sourceAsset: { guid: item.guid, localFileId: item.localFileId },
    }));
  const pending = items.filter((item) => item.status !== "ready" &&
    ((item.type === "animation" && usableAnimation(item)) || inFolder(item, TOOL_FOLDERS.props)))
    .map((item) => ({ name: item.name, path: item.path, status: item.status, diagnostic: item.diagnostic ?? "" }));
  return {
    generationId: catalog?.generationId ?? "",
    folders: TOOL_FOLDERS,
    character: character && { id: character.id, name: character.name, path: character.path },
    animations: animations.sort((a, b) => a.name.localeCompare(b.name)),
    catalog: catalogAnimations,
    props: props.sort((a, b) => a.name.localeCompare(b.name)),
    referenceCharacterHeightMeters: catalog?.referenceCharacterHeightMeters ?? null,
    pending,
  };
}

/** Estado do clipe no catálogo: `state` novo ou, em catálogos antigos, `status`. */
function animationState(item) {
  if (["ready", "not-prepared", "incompatible", "ignored"].includes(item.state)) return item.state;
  return item.status === "ready" ? "ready" : "not-prepared";
}

function finiteArray(value, length, field) {
  if (!Array.isArray(value) || value.length !== length || !value.every(Number.isFinite)) {
    throw new TemplateError(422, `${field} precisa de ${length} números.`, field);
  }
  return value.map(Number);
}

/** Converte um nome livre em nome de arquivo estável (sem acentos, até 64 caracteres). */
export function templateFileName(name) {
  const slug = String(name ?? "").normalize("NFD").replace(/[̀-ͯ]/g, "")
    .replace(/[^A-Za-z0-9]+/g, "_").replace(/^_+|_+$/g, "").slice(0, 55);
  if (!slug) throw new TemplateError(422, "Dê um nome ao template.", "name");
  return slug + TEMPLATE_EXTENSION;
}

/** Valida o rascunho vindo do browser contra a biblioteca e monta o documento gravado. */
export function buildTemplate(input, library, previous = null) {
  if (!input || typeof input !== "object") throw new TemplateError(400, "Corpo inválido.");
  const name = String(input.name ?? "").trim();
  if (!name || name.length > 80) throw new TemplateError(422, "Dê um nome ao template (até 80 caracteres).", "name");
  const animation = library.animations.find((item) => item.id === input.animationId);
  if (!animation) throw new TemplateError(422, "Escolha uma animação da pasta de ferramentas.", "animationId");
  const prop = library.props.find((item) => item.id === input.propId);
  if (!prop) throw new TemplateError(422, "Escolha um prop da pasta de ferramentas.", "propId");
  if (!["RightHand", "LeftHand"].includes(input.hand)) throw new TemplateError(422, "Escolha a mão.", "hand");
  const localPosition = finiteArray(input.localPosition, 3, "localPosition");
  const rotation = finiteArray(input.localRotation, 4, "localRotation");
  const magnitude = Math.hypot(...rotation);
  if (magnitude < 1e-6) throw new TemplateError(422, "Rotação inválida.", "localRotation");
  const localScale = finiteArray(input.localScale, 3, "localScale");
  if (localScale.some((value) => value <= 0 || value > 100)) throw new TemplateError(422, "Tamanho precisa ser positivo.", "localScale");
  // Spec 125: o prop nunca fica maior que o personagem.
  const max = maxTemplateScale(prop.preparedDimensionsMeters, library.referenceCharacterHeightMeters);
  if (Math.max(...localScale) > max + 1e-6) {
    const meters = prop.preparedDimensionsMeters ? formatMeters(propDiagonalMeters(prop.preparedDimensionsMeters) * Math.max(...localScale)) : "";
    throw new TemplateError(422,
      `O prop ficaria com ${meters} m, maior que o personagem (${formatMeters(library.referenceCharacterHeightMeters)} m). Tamanho máximo: ${formatMeters(max)}×.`,
      "localScale");
  }
  const localPivot = pivotVector(input.localPivot);
  const id = previous?.id ?? (ID_PATTERN.test(input.id ?? "") ? input.id : randomUUID());
  return {
    schemaVersion: 1,
    kind: TEMPLATE_KIND,
    id,
    name,
    revision: randomUUID(),
    animation: { guid: animation.sourceAsset.guid, localFileId: animation.sourceAsset.localFileId, name: animation.name },
    prop: { guid: prop.sourceAsset.guid, localFileId: prop.sourceAsset.localFileId, name: prop.name,
      preparedScaleFactor: prop.preparedScaleFactor },
    hand: input.hand,
    localPosition,
    localRotation: rotation.map((value) => value / magnitude),
    localScale,
    localPivot,
  };
}

/** Lê um .tooluse e devolve também os IDs usados pelo Studio para reabrir a combinação. */
export function parseTemplate(text) {
  const document = JSON.parse(text);
  if (document?.kind !== TEMPLATE_KIND || document.schemaVersion !== 1) throw new TemplateError(422, "Arquivo não é um template de ferramenta.");
  return {
    ...document,
    localPivot: document.localPivot ?? [0, 0, 0],
    animationId: `${document.animation?.guid}:${document.animation?.localFileId}`,
    propId: `${document.prop?.guid}:${document.prop?.localFileId}`,
  };
}

export const templateEtag = (text) => '"' + createHash("sha256").update(text).digest("hex").slice(0, 32) + '"';

export class TemplateStore {
  constructor(root) {
    this.root = root;
    this.tail = Promise.resolve();
  }

  path(file) {
    if (!FILE_PATTERN.test(file ?? "")) throw new TemplateError(400, "Nome de arquivo de template inválido.", "file");
    return join(this.root, file);
  }

  async list() {
    let entries = [];
    try { entries = await readdir(this.root); }
    catch (error) { if (error.code === "ENOENT") return []; throw error; }
    const result = [];
    for (const file of entries.filter((entry) => FILE_PATTERN.test(entry)).sort()) {
      try {
        const document = parseTemplate(await readFile(this.path(file), "utf8"));
        result.push({ file, id: document.id, name: document.name, animation: document.animation?.name,
          prop: document.prop?.name, hand: document.hand, revision: document.revision, category: document.category });
      } catch (error) {
        result.push({ file, error: "Arquivo ilegível: " + error.message });
      }
    }
    return result;
  }

  async read(file) {
    const text = await readFile(this.path(file), "utf8").catch((error) => {
      if (error.code === "ENOENT") throw new TemplateError(404, "Template não encontrado.", "file");
      throw error;
    });
    return { document: parseTemplate(text), etag: templateEtag(text) };
  }

  /** Grava de forma atômica. Sem `file`, cria um arquivo novo a partir do nome. */
  save(input, library, { file = null, ifMatch = null } = {}) {
    const run = async () => {
      let previous = null;
      let target = file;
      if (target) {
        const current = await this.read(target);
        if (ifMatch && ifMatch !== current.etag) {
          throw new TemplateError(409, "O template mudou desde que foi aberto. Reabra antes de salvar.", "file");
        }
        previous = current.document;
        if (previous.category) throw new TemplateError(409, "Este template é gerado por uma categoria. Ajuste a categoria.", "file");
      } else {
        target = templateFileName(input?.name);
        const exists = await readFile(this.path(target)).then(() => true, () => false);
        if (exists) throw new TemplateError(409, `Já existe um template chamado ${target}. Abra-o ou use outro nome.`, "name");
      }
      const document = buildTemplate(input, library, previous);
      const text = JSON.stringify(document, null, 2) + "\n";
      if (Buffer.byteLength(text) > MAX_TEMPLATE_BYTES) throw new TemplateError(413, "Template grande demais.");
      await mkdir(this.root, { recursive: true });
      const temporary = join(this.root, `.${target}.${randomUUID()}.tmp`);
      try {
        await writeFile(temporary, text, { encoding: "utf8", flag: "wx" });
        await rename(temporary, this.path(target));
      } finally {
        await rm(temporary, { force: true });
      }
      return { file: target, document: parseTemplate(text), etag: templateEtag(text) };
    };
    const result = this.tail.then(run, run);
    this.tail = result.catch(() => {});
    return result;
  }
}
