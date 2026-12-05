// Publicação pela tela Ação (spec 155, T007): corpo do POST, validação do painel e próximo passo por status.
// Sem DOM: app.js renderiza; as regras e os textos ficam aqui para o teste node --test.
import { ACTIVITY_ID_PATTERN, PUBLISH_TEMPLATES, publishFailureMessage, slugActivityId, stageLabel, suggestTemplate } from "./action-publish-state.js";

export const PUBLISH_POLL_INTERVAL_MS = 700;
const CAPABILITY_PATTERN = /^[A-Za-z0-9_.:\/-]{1,64}$/;
// Campos do painel: 422 nestes campos mostra a mensagem do servidor (o motivo é do formulário, não do catálogo).
const FORM_FIELDS = ["activityId", "template", "capability"];

// Corpo do POST. `capability` só vai com `at_slot` (o servidor recusa com outro modelo); `confirm` vai quando é booleano
// (false no primeiro envio do painel, true na confirmação do diff).
export function buildPublishBody({ revision, activityId, template, capability, confirm } = {}) {
  const body = { revision };
  if (activityId) body.activityId = activityId;
  if (template) body.template = template;
  if (template === "at_slot" && capability) body.capability = capability;
  if (typeof confirm === "boolean") body.confirm = confirm;
  return body;
}

// Valores iniciais do painel: o que já foi enviado, depois as sugestões do Unity, depois o que dá para inferir da ação.
export function publishFormDefaults(job, sent = {}, action = null) {
  const suggestions = job?.suggestions ?? {};
  const template = sent.template ?? suggestions.template ?? (action ? suggestTemplate(action) : "in_place");
  return {
    activityId: sent.activityId ?? suggestions.activityId ?? (action?.name ? slugActivityId(action.name) : ""),
    template,
    capability: template === "at_slot" ? (sent.capability ?? "") : "",
  };
}

// Mensagem do painel para o formulário (já aparado). Retorna null quando está válido.
export function publishFormError({ activityId, template, capability } = {}) {
  if (!ACTIVITY_ID_PATTERN.test(activityId ?? "")) return "ID da atividade: use studio_ seguido de 3 a 40 letras minúsculas, números ou _.";
  if (!PUBLISH_TEMPLATES.includes(template)) return "Escolha o modelo: in_place ou at_slot.";
  if (template === "at_slot" && !CAPABILITY_PATTERN.test(capability ?? "")) return "Capability: texto curto sem espaços (até 64 caracteres) para o modelo at_slot.";
  return null;
}

function revisionShort(job) {
  return String(job?.revision ?? "").slice(0, 12);
}

// Próximo passo a partir do corpo de GET .../publish/:id.
// kind: "wait" (ainda em andamento), "done", "noop", "form" (needs_input/planned; diff é texto), "error".
export function nextPublishStep(job) {
  const status = job?.status;
  if (!status || status === "pending") return { kind: "wait", text: stageLabel(job?.stage) || "Publicando…" };
  if (status === "published") return { kind: "done", text: `Publicada: ${job.activityId} · rev ${revisionShort(job)}` };
  if (status === "noop") return { kind: "noop", text: `Já publicada nesta revisão · rev ${revisionShort(job)}` };
  if (status === "needs_input" || status === "planned") {
    return { kind: "form", mode: status, diff: typeof job.diff === "string" ? job.diff : null, text: stageLabel(status) };
  }
  return { kind: "error", text: job.message || publishFailureMessage(status, job.diagnostic ?? null) };
}

// Passo a partir de uma resposta HTTP sem sucesso (POST ou GET). 401/403 pedem a chave de autoria.
export function publishHttpStep(httpStatus, body = {}) {
  if (httpStatus === 401 || httpStatus === 403) return { kind: "auth", text: "Publicar a ação exige a chave de autoria." };
  const formField = FORM_FIELDS.includes(body?.field);
  if (body?.error && (httpStatus === 400 || (httpStatus === 422 && formField))) return { kind: "error", text: body.error };
  return { kind: "error", text: publishFailureMessage(httpStatus, body?.diagnostic ?? null) };
}
