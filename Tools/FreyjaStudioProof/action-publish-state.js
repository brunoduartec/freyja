// Publicação de ação no Studio (spec 155): funções puras de ID de atividade, modelo sugerido, rótulos e mensagens.
// Sem I/O: o servidor (job de publicação) e a UI usam o mesmo predicado.
import { isGotoSegment } from "./action-goto.js";

export const ACTIVITY_ID_PATTERN = /^studio_[a-z0-9_]{3,40}$/;
export const PUBLISH_TEMPLATES = ["in_place", "at_slot"];
export const PUBLISH_STAGES = ["importing", "publishing", "done", "failed", "needs_input", "planned"];

const STAGE_LABELS = {
  importing: "Importando no Unity…",
  publishing: "Publicando como atividade…",
  done: "Publicada",
  failed: "Falhou",
  needs_input: "Faltam informações",
  planned: "Pronta para confirmar",
};

const DEFAULT_SLUG = "acao";
const MAX_SLUG_LENGTH = 40;

// `studio_` + nome sem acento, em minúsculas, só [a-z0-9_], separadores colapsados e aparados.
// Nome sem letras úteis vira `studio_acao`; sigla curta (< 3 caracteres) ganha o sufixo `_acao`.
export function slugActivityId(name) {
  let slug = String(name ?? "")
    .normalize("NFD")
    .replace(/[̀-ͯ]/g, "")
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "_")
    .replace(/^_+|_+$/g, "");
  slug = slug.slice(0, MAX_SLUG_LENGTH).replace(/_+$/, "");
  if (!slug) slug = DEFAULT_SLUG;
  if (slug.length < 3) slug = DEFAULT_SLUG + "_" + slug;
  return "studio_" + slug;
}

// Modelo sugerido: `at_slot` quando a ação se desloca até um slot (destino de papel "approach"); senão `in_place`.
export function suggestTemplate(action) {
  const segments = Array.isArray(action?.segments) ? action.segments : [];
  const approaches = segments.some(segment => isGotoSegment(segment) && segment.destination?.role === "approach");
  return approaches ? "at_slot" : "in_place";
}

export function stageLabel(stage) {
  return STAGE_LABELS[stage] ?? "";
}

// Mensagens pt-BR por código de diagnóstico. O diagnóstico do Unity vem como `código: texto` (ex.: "play_mode: Saia…");
// o casamento é por prefixo para aceitar o texto que segue o código.
const DIAGNOSTIC_MESSAGES = [
  ["play_mode", "Saia do Play Mode no Unity Editor antes de publicar."],
  ["compiling", "O Unity Editor está compilando scripts. Aguarde terminar e publique de novo."],
  ["revision_mismatch", "A revisão importada no Unity não é a pedida. Recarregue a ação e publique de novo."],
  ["activity_id_in_use", "Já existe uma atividade com este ID. Escolha outro ID e publique de novo."],
  ["recipe_manually_edited", "A receita foi editada à mão no Unity. A publicação automática foi recusada para não sobrescrevê-la."],
  ["loader_refused", "O carregador do Unity recusou a receita gerada. Nada foi alterado."],
];

// Mensagem pt-BR para uma falha de publicação. `status` é o código HTTP (409/422) ou o status do job/Unity;
// `diagnostic` é o diagnóstico vindo do Unity (ou nulo), com o código no início.
export function publishFailureMessage(status, diagnostic) {
  if (status === 409) return "A ação mudou desde a última leitura. Recarregue a ação e publique a revisão atual.";
  if (status === 422) return "A ação ficou obsoleta: o catálogo de animações mudou e ela não é mais compatível. Revise a ação antes de publicar.";
  if (status === "expired") return "O Unity Editor não confirmou a publicação dentro do prazo.";
  const code = typeof diagnostic === "string" ? diagnostic : "";
  const known = DIAGNOSTIC_MESSAGES.find(([prefix]) => code.startsWith(prefix));
  return known ? known[1] : "Não foi possível publicar a ação. Verifique o Console do Unity.";
}
