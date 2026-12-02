// Pastas de animação e preparação em lote pela ponte de arquivos com o Unity (spec 130).
// Contrato: data-model.md. Pastas: animation-folders-request/response.json. Lote: animation-prepare-batch-*.json.
// Sem Unity, a leitura devolve a última lista conhecida (cache em dataRoot) com aviso.
import { randomUUID } from "node:crypto";
import { mkdir, readFile, rename, rm, writeFile } from "node:fs/promises";
import { dirname, join } from "node:path";

export const DEFAULT_ANIMATION_FOLDERS = Object.freeze([
  Object.freeze({ path: "Assets/_Project/Art/Animations/Tools", enabled: true, label: "Projeto · Tools" }),
]);
// Pacotes do projeto oferecidos como sugestão na primeira abertura (FR-006); nada é aplicado sem confirmação.
export const KNOWN_SUGGESTIONS = Object.freeze([
  Object.freeze({ path: "Assets/ThirdParty/Kevin Iglesias/Human Basic Motions FREE", label: "Kevin Iglesias · Basic Motions", fbxCount: null }),
  Object.freeze({ path: "Assets/Kevin Iglesias/Human Animations", label: "Kevin Iglesias · Human Animations · Fishing", fbxCount: null }),
]);
export const MAX_ANIMATION_FOLDERS = 20;
export const MAX_BATCH_IDS = 150;
const UNITY_ID = /^[a-f0-9]{32}:-?[0-9]+$/i;
const TERMINAL_BATCH = Object.freeze(["done", "cancelled", "failed"]);

export class AnimationBridgeError extends Error {
  constructor(status, message, code = "error", extra = {}) {
    super(message);
    this.status = status;
    this.code = code;
    Object.assign(this, extra);
  }
}

async function readJson(path) {
  try { return JSON.parse(await readFile(path, "utf8")); } catch { return null; }
}

async function writeAtomic(path, value) {
  await mkdir(dirname(path), { recursive: true });
  const temporary = path + "." + randomUUID() + ".tmp";
  await writeFile(temporary, JSON.stringify(value, null, 2) + "\n");
  await rename(temporary, path);
}

/** Valida a lista completa de pastas enviada pela API. Caminhos amplos (ex.: "Assets") são recusados. */
export function validateFolders(input) {
  if (!Array.isArray(input)) throw new AnimationBridgeError(400, "Envie a lista de pastas de animação.", "invalid");
  if (input.length > MAX_ANIMATION_FOLDERS) throw new AnimationBridgeError(400, `Use no máximo ${MAX_ANIMATION_FOLDERS} pastas de animação.`, "invalid");
  const seen = new Set();
  return input.map((entry) => {
    const path = typeof entry?.path === "string" ? entry.path.trim().replace(/\/+$/, "") : "";
    if (!/^Assets\/[^\\]+$/.test(path) || path.length > 200 || path.split("/").some((part) => part === "" || part === "." || part === "..")) {
      throw new AnimationBridgeError(422, `Caminho inválido: "${path || "(vazio)"}". Use uma pasta dentro de Assets (ex.: Assets/ThirdParty/Pacote).`, "invalid_path");
    }
    if (seen.has(path)) throw new AnimationBridgeError(422, `A pasta ${path} está repetida.`, "duplicate");
    seen.add(path);
    const label = typeof entry.label === "string" && entry.label.trim() ? entry.label.trim().slice(0, 80) : path.split("/").at(-1);
    if (entry.enabled !== undefined && typeof entry.enabled !== "boolean") throw new AnimationBridgeError(400, "enabled precisa ser verdadeiro ou falso.", "invalid");
    return { path, enabled: entry.enabled ?? true, label };
  });
}

/** Lote de preparação: só ids no formato Unity, sem repetição e até MAX_BATCH_IDS. */
export function validateBatchIds(input) {
  if (!Array.isArray(input?.ids) || input.ids.length < 1 || input.ids.length > MAX_BATCH_IDS) {
    throw new AnimationBridgeError(400, `Selecione de 1 a ${MAX_BATCH_IDS} animações por lote.`, "invalid");
  }
  const seen = new Set();
  for (const id of input.ids) {
    if (typeof id !== "string" || !UNITY_ID.test(id)) throw new AnimationBridgeError(400, "Cada animação precisa de identidade Unity válida.", "invalid");
    if (seen.has(id)) throw new AnimationBridgeError(400, "O lote contém animações repetidas.", "invalid");
    seen.add(id);
  }
  return input.ids;
}

export class AnimationFolderService {
  /**
   * bridgeRoot: pasta compartilhada com o Unity. dataRoot: onde fica o cache da última lista (gravável).
   * timeoutMs: quanto esperar a resposta do Unity. staleMs: idade sem resposta que vira "não respondeu".
   */
  constructor({ bridgeRoot, dataRoot, timeoutMs = 6_000, pollMs = 120, staleMs = 30_000, requestTtlMs = 60_000 }) {
    this.requestPath = join(bridgeRoot, "animation-folders-request.json");
    this.responsePath = join(bridgeRoot, "animation-folders-response.json");
    this.batchRequestPath = join(bridgeRoot, "animation-prepare-batch-request.json");
    this.batchResponsePath = join(bridgeRoot, "animation-prepare-batch-response.json");
    this.batchCancelPath = join(bridgeRoot, "animation-prepare-batch-cancel.json");
    this.cachePath = join(dataRoot, "animation-folders-cache.json");
    Object.assign(this, { timeoutMs, pollMs, staleMs, requestTtlMs });
    this.queue = Promise.resolve();
  }

  serialize(action) {
    const run = this.queue.then(action, action);
    this.queue = run.catch(() => {});
    return run;
  }

  async cache() {
    return (await readJson(this.cachePath)) ?? { animationFolders: [...DEFAULT_ANIMATION_FOLDERS], suggestions: [...KNOWN_SUGGESTIONS], observedAtUtc: null };
  }

  async remember(folders, suggestions, observedAtUtc) {
    const value = { animationFolders: folders, suggestions, observedAtUtc };
    await writeAtomic(this.cachePath, value).catch(() => {});
    return value;
  }

  async pendingFolderRequest() {
    const [request, response] = await Promise.all([readJson(this.requestPath), readJson(this.responsePath)]);
    if (!request || response?.requestId === request.requestId) return false;
    return Date.now() - Date.parse(request.createdAtUtc) < this.requestTtlMs;
  }

  /** Uma troca com o Unity: escreve o pedido e espera a resposta com o mesmo requestId. */
  async exchange(body) {
    return this.serialize(async () => {
      if (await this.pendingFolderRequest()) {
        throw new AnimationBridgeError(409, "O Unity ainda está atendendo a um pedido de pastas. Tente de novo em instantes.", "busy");
      }
      const request = { requestId: randomUUID(), createdAtUtc: new Date().toISOString(), ...body };
      await rm(this.responsePath, { force: true });
      await writeAtomic(this.requestPath, request);
      const deadline = Date.now() + this.timeoutMs;
      while (Date.now() < deadline) {
        const response = await readJson(this.responsePath);
        if (response?.requestId === request.requestId) return response;
        await new Promise((resolve) => setTimeout(resolve, this.pollMs));
      }
      await rm(this.requestPath, { force: true });
      throw new AnimationBridgeError(503, "O Unity não respondeu. Abra o projeto no Unity para ler ou alterar as pastas.", "unity_unavailable");
    });
  }

  /** Lê as pastas do Unity sem alterar nada; sem Unity, devolve a última lista conhecida com aviso. */
  async list() {
    const cached = await this.cache();
    try {
      const response = await this.exchange({ query: true });
      if (response.status === "ok") {
        const folders = Array.isArray(response.animationFolders) ? response.animationFolders : cached.animationFolders;
        const suggestions = Array.isArray(response.suggestions) ? response.suggestions : cached.suggestions;
        const value = await this.remember(folders, suggestions, response.observedAtUtc ?? new Date().toISOString());
        return { ...value, source: "unity", stale: false, diagnostic: response.diagnostic ?? "" };
      }
      return { ...cached, source: "cache", stale: true, diagnostic: response.diagnostic ?? "O Unity recusou a leitura das pastas." };
    } catch (error) {
      if (error.code !== "unity_unavailable" && error.code !== "busy") throw error;
      return { ...cached, source: "cache", stale: true,
        warning: error.code === "busy" ? "O Unity está ocupado; mostrando a última lista conhecida." : "Unity fechado: mostrando a última lista conhecida.",
        diagnostic: error.message };
    }
  }

  /** Substitui a lista inteira no Unity (ele aplica, grava FreyjaStudioFolders.json e regenera o catálogo). */
  async replace(input) {
    const folders = validateFolders(input);
    const response = await this.exchange({ animationFolders: folders });
    if (response.status !== "ok") {
      const current = await this.cache();
      throw new AnimationBridgeError(422, response.diagnostic || "O Unity não aplicou as pastas.", "refused",
        { animationFolders: current.animationFolders, suggestions: current.suggestions, unityStatus: response.status });
    }
    const suggestions = Array.isArray(response.suggestions) ? response.suggestions : (await this.cache()).suggestions;
    const value = await this.remember(response.animationFolders ?? folders, suggestions, response.observedAtUtc ?? new Date().toISOString());
    return { ...value, source: "unity", stale: false, diagnostic: response.diagnostic ?? "" };
  }

  /** Inicia um lote. O chamador já validou que os ids estão no catálogo e não estão prontos. */
  async startBatch(ids) {
    validateBatchIds({ ids });
    return this.serialize(async () => {
      const [current, response] = await Promise.all([readJson(this.batchRequestPath), readJson(this.batchResponsePath)]);
      const finished = response?.requestId === current?.requestId && TERMINAL_BATCH.includes(response?.status);
      if (current && !finished && Date.now() - Date.parse(current.createdAtUtc) < this.requestTtlMs * 10) {
        throw new AnimationBridgeError(409, "O Unity já está preparando um lote. Aguarde ou cancele o lote atual.", "busy");
      }
      const request = { requestId: randomUUID(), createdAtUtc: new Date().toISOString(), ids };
      await rm(this.batchCancelPath, { force: true });
      await rm(this.batchResponsePath, { force: true });
      await writeAtomic(this.batchRequestPath, request);
      return { requestId: request.requestId, status: "running", total: ids.length, done: 0, failed: [] };
    });
  }

  /** Progresso do lote. Sem resposta do Unity por `staleMs`, o lote vira "failed" (Unity fechado). */
  async batchStatus(requestId) {
    const response = await readJson(this.batchResponsePath);
    if (response?.requestId === requestId) return response;
    const current = await readJson(this.batchRequestPath);
    if (current?.requestId !== requestId) throw new AnimationBridgeError(404, "Lote de preparação não encontrado.", "not_found");
    if (Date.now() - Date.parse(current.createdAtUtc) >= this.staleMs) {
      const failed = { requestId, status: "failed", total: current.ids.length, done: 0, failed: [],
        diagnostic: "O Unity não respondeu ao lote. Abra o projeto no Unity e tente de novo.", updatedAtUtc: new Date().toISOString() };
      await writeAtomic(this.batchResponsePath, failed);
      await rm(this.batchRequestPath, { force: true });
      return failed;
    }
    return { requestId, status: "running", total: current.ids.length, done: 0, failed: [], diagnostic: "Aguardando o Unity iniciar o lote." };
  }

  /** Pede o cancelamento; o Unity para entre um clipe e outro. Lote já encerrado devolve o resultado final. */
  async cancelBatch(requestId) {
    return this.serialize(async () => {
      const response = await readJson(this.batchResponsePath);
      if (response?.requestId === requestId && TERMINAL_BATCH.includes(response.status)) return response;
      const current = await readJson(this.batchRequestPath);
      if (response?.requestId === requestId && current?.requestId !== requestId) return response;
      if (current?.requestId !== requestId) throw new AnimationBridgeError(404, "Lote de preparação não encontrado.", "not_found");
      await writeAtomic(this.batchCancelPath, { requestId, createdAtUtc: new Date().toISOString() });
      return { requestId, status: "running", total: current.ids.length, done: 0, failed: [], cancelRequested: true };
    });
  }
}
