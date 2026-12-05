// Publicação de perfil de interação na aba Pontos (spec 155, adendo): rótulos de estágio e mensagens pt-BR.
// Sem I/O: o servidor (job de publicação) e a tela usam os mesmos textos.

export const INTERACTION_PUBLISH_STAGES = ["previewing", "applying", "done", "failed"];

const STAGE_LABELS = {
  previewing: "Conferindo o prefab (prévia)…",
  applying: "Aplicando no prefab…",
  done: "Publicado",
  failed: "Falhou",
};

export function interactionStageLabel(stage) {
  return STAGE_LABELS[stage] ?? "";
}

// Mensagem por código: códigos do servidor (HTTP/job) e motivos do Unity (`reason`). Desconhecido cai no padrão.
const MESSAGES = {
  play_mode: "Saia do Play Mode no Unity Editor antes de publicar o ponto.",
  expired: "O Unity Editor não respondeu dentro do prazo. Nada foi confirmado; publique de novo com o Unity aberto.",
  revision_conflict: "O perfil mudou depois da última leitura. Releia o perfil e publique a revisão atual.",
  apply_pending: "Já há um pedido de aplicação pendente. Aguarde o Unity responder e publique de novo.",
  destination_required: "Informe o prefab de destino (arquivo .prefab em Assets/). Este perfil ainda não foi aplicado em nenhum prefab.",
  destination_changed: "Hash divergente: o prefab foi alterado depois da prévia. Nada foi gravado; veja o diff e publique de novo.",
  invalid_profile: "O perfil está inválido para publicar. Corrija os campos indicados e salve antes.",
  rolled_back: "A aplicação foi desfeita porque a verificação no Unity não passou. O prefab voltou ao estado anterior.",
  target_invalid: "O destino não é um prefab existente em Assets/. Escolha outro caminho.",
  reference_mismatch: "O prefab de destino não é o objeto deste perfil (GUID diferente). Escolha o prefab correto.",
  catalog_failed: "O catálogo de interação do Unity está indisponível. Verifique o Console do Unity.",
  not_found: "Perfil não encontrado. Recarregue a lista de perfis.",
};

const FALLBACK = "Não foi possível publicar o ponto. Verifique o Console do Unity.";

// Mensagem pt-BR para um código de falha. Código vazio ou desconhecido devolve a mensagem padrão.
export function interactionPublishMessage(code) {
  return MESSAGES[code] ?? FALLBACK;
}
