// Rotina do dia (spec 127): pedido do retrato ao Unity pela ponte, cache do último retrato por contexto
// e leitura do estado ao vivo. O Studio não resolve agenda: só repassa o contexto e mostra o que o Unity devolve.
import { createHash, randomUUID } from "node:crypto";
import { mkdir, readFile, rename, rm, writeFile } from "node:fs/promises";
import { join } from "node:path";

export const DAYS = ["monday", "tuesday", "wednesday", "thursday", "friday", "saturday", "sunday"];
export const LIVE_STALE_MS = 5_000;
const WEATHER_PATTERN = /^[a-z][a-z_]{0,31}$/;
const FLAG_PATTERN = /^[a-z][a-z_]{0,31}$/;
const MAX_FLAGS = 16;

export class RoutineError extends Error {
  constructor(status, message, extra = {}) {
    super(message);
    this.status = status;
    Object.assign(this, extra);
  }
}

/** Valida o contexto do dia. Dia da semana é fixo; clima e flags são conferidos pelo resolvedor no Unity. */
export function parseRoutineContext(text) {
  let value;
  try { value = JSON.parse(text ?? ""); } catch {
    throw new RoutineError(400, "Contexto inválido: envie um JSON com dayOfWeek, weather e flags.", { accepted: { dayOfWeek: DAYS } });
  }
  const invalid = (message) => new RoutineError(400, "Contexto inválido: " + message, { accepted: { dayOfWeek: DAYS } });
  if (!value || typeof value !== "object" || Array.isArray(value)) throw invalid("esperado um objeto.");
  if (!DAYS.includes(value.dayOfWeek)) throw invalid("dayOfWeek deve ser um dos dias da semana.");
  if (typeof value.weather !== "string" || !WEATHER_PATTERN.test(value.weather)) throw invalid("weather deve ser um identificador minúsculo, como clear ou rain.");
  if (!Array.isArray(value.flags) || value.flags.length > MAX_FLAGS ||
      value.flags.some((flag) => typeof flag !== "string" || !FLAG_PATTERN.test(flag))) {
    throw invalid(`flags deve ser uma lista de até ${MAX_FLAGS} identificadores minúsculos.`);
  }
  return { dayOfWeek: value.dayOfWeek, weather: value.weather, flags: [...new Set(value.flags)].sort() };
}

export function contextKey(context) {
  return createHash("sha256").update(JSON.stringify(context)).digest("hex").slice(0, 16);
}

async function readJson(path) {
  try { return JSON.parse(await readFile(path, "utf8")); } catch { return null; }
}

async function writeAtomicJson(path, value) {
  await mkdir(join(path, ".."), { recursive: true });
  const temporary = path + "." + randomUUID() + ".tmp";
  await writeFile(temporary, JSON.stringify(value, null, 2) + "\n", { flag: "wx" });
  await rename(temporary, path);
}

function validDocument(document, context) {
  return document && typeof document === "object" && document.schemaVersion === 1 &&
    Array.isArray(document.npcs) && document.context?.dayOfWeek === context.dayOfWeek &&
    document.context?.weather === context.weather;
}

/**
 * Serviço da Rotina. `bridgeRoot` é a ponte do Unity (um pedido por vez); `cacheRoot` guarda o último retrato
 * por contexto e fica fora do Git. `timeoutMs` é o prazo de espera pelo Unity.
 */
export function createRoutineDayService({ bridgeRoot, cacheRoot, timeoutMs = 15_000, pollMs = 200, now = () => Date.now(), staleMs = LIVE_STALE_MS }) {
  const requestPath = join(bridgeRoot, "schedule-day-request.json");
  const responsePath = join(bridgeRoot, "schedule-day-response.json");
  const livePath = join(bridgeRoot, "schedule-live.json");
  const cachePath = (key) => join(cacheRoot, key + ".json");
  let queue = Promise.resolve();
  const serialized = (action) => {
    const run = queue.then(action, action);
    queue = run.catch(() => {});
    return run;
  };

  /**
   * Pede o retrato ao Unity e espera a resposta com o mesmo requestId. Contrato do Unity (StudioProofApplicationMonitor):
   * pedido achatado { requestId, createdAtUtc, dayOfWeek, weather, flags }; resposta { requestId, status, diagnostic, day }.
   * Lança erro 504 se o Unity não responder.
   */
  async function askUnity(context) {
    const request = { requestId: randomUUID(), createdAtUtc: new Date(now()).toISOString(), ...context };
    try {
      await rm(responsePath, { force: true });
      await writeAtomicJson(requestPath, request);
    } catch {
      // Ponte ausente ou sem escrita: é o mesmo caso de Unity indisponível.
      throw new RoutineError(504, "A ponte do Unity não está disponível.");
    }
    const deadline = now() + timeoutMs;
    while (now() < deadline) {
      await new Promise((resolve) => setTimeout(resolve, pollMs));
      const result = await readJson(responsePath);
      if (result?.requestId === request.requestId) return result;
    }
    await rm(requestPath, { force: true });
    throw new RoutineError(504, "O Unity não respondeu.");
  }

  async function day(contextText) {
    const context = parseRoutineContext(contextText);
    const key = contextKey(context);
    return serialized(async () => {
      try {
        const result = await askUnity(context);
        if (result.status === "refused") throw new RoutineError(422, result.diagnostic || "O Unity recusou o contexto.");
        if (result.status !== "ok") throw new RoutineError(502, result.diagnostic || "O Unity não gerou o retrato (" + result.status + ").");
        const document = result.day;
        if (!validDocument(document, context)) throw new RoutineError(422, "O retrato devolvido pelo Unity não confere com o contexto pedido.");
        const savedAtUtc = new Date(now()).toISOString();
        await writeAtomicJson(cachePath(key), { savedAtUtc, context, document, generatedAt: result.observedAtUtc ?? null });
        return { source: "unity", savedAtUtc, context, document };
      } catch (error) {
        if (!(error instanceof RoutineError) || error.status !== 504) throw error;
        // Unity fechado ou sem resposta: mostra o último retrato deste contexto, com data e aviso.
        const cached = await readJson(cachePath(key));
        if (cached && validDocument(cached.document, context)) {
          return {
            source: "cache", savedAtUtc: cached.savedAtUtc, context, document: cached.document,
            warning: "O Unity não respondeu. Mostrando o último retrato salvo em " + cached.savedAtUtc + ".",
          };
        }
        throw new RoutineError(503, "O Unity não respondeu e não há retrato salvo para este contexto. Abra o Unity Editor com o projeto Freyja e atualize a Rotina.");
      }
    });
  }

  /** Estado ao vivo: `running` com a hora do jogo; `stopped` quando o arquivo falta ou está parado há mais de 5 s. */
  async function live() {
    const state = await readJson(livePath);
    const updated = Date.parse(state?.updatedAtUtc);
    if (!state || Number.isNaN(updated)) return { state: "stopped", reason: "Jogo parado: o Unity não está em Play Mode." };
    const ageMs = now() - updated;
    if (ageMs > staleMs) return { state: "stopped", reason: "Jogo parado: sem atualização do Unity há mais de 5 s.", lastUpdatedAtUtc: state.updatedAtUtc };
    return { state: "running", ageMs, ...state };
  }

  return { day, live };
}
