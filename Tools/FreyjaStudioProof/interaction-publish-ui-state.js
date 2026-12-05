// Publicação na aba Pontos (spec 155, adendo, T012): corpo do POST, validação do caminho digitado e texto do passo.
// Sem DOM: interaction.js renderiza; os textos de estágio e falha vêm de interaction-publish-state.js.
import { interactionPublishMessage, interactionStageLabel } from "./interaction-publish-state.js";

export const INTERACTION_PUBLISH_POLL_INTERVAL_MS = 700;

// Corpo do POST: a revisão salva vai no corpo (sem If-Match). O destino só vai quando foi digitado no diálogo.
export function publishBody({ revision, destinationPath } = {}) {
  const body = { revision };
  if (typeof destinationPath === "string" && destinationPath.trim()) body.destinationPath = destinationPath.trim();
  return body;
}

// Aviso antes de enviar o caminho digitado (mesma regra do servidor). Null quando está válido.
export function destinationInputError(value) {
  const path = String(value ?? "").trim();
  if (!path) return "Informe o caminho do prefab.";
  if (!path.startsWith("Assets/") || !path.endsWith(".prefab") || path.includes("..") || path.includes("\\") || path.length > 200) {
    return "Destino: prefab (.prefab) dentro de Assets/, sem .. nem barra invertida.";
  }
  return null;
}

// Nome do arquivo do prefab para "Aplicado em <arquivo>".
export function prefabFileName(path) {
  const text = String(path ?? "");
  return text.split("/").pop() || text;
}

// Passo de uma resposta sem sucesso (POST ou GET). 401/403 pedem a chave de autoria.
export function publishHttpStep(httpStatus, body = {}) {
  if (httpStatus === 401 || httpStatus === 403) return { kind: "error", text: "Publicar exige a chave de autoria (Configurações ⚙)." };
  return { kind: "error", text: body?.error || interactionPublishMessage(body?.code) };
}

// Passo a partir do GET do job. kind: "wait" (em andamento), "applied", "noop", "refused", "failed".
// `diff` vem do Unity quando há (recusa por hash divergente traz o diff atual do prefab).
export function publishStep(job) {
  const status = job?.status;
  if (!status || status === "pending") return { kind: "wait", text: interactionStageLabel(job?.stage) || "Publicando…", diff: null };
  const diff = typeof job.diff === "string" ? job.diff : null;
  if (status === "applied") return { kind: "applied", text: `Aplicado em ${prefabFileName(job.destinationPath)} · rev ${job.revision}`, diff };
  if (status === "noop") return { kind: "noop", text: "Sem alterações no prefab", diff: null };
  return { kind: status === "refused" ? "refused" : "failed", text: job.message || interactionPublishMessage(job.reason), diff };
}
