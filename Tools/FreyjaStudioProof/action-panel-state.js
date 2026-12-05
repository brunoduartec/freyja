// Estado de apresentação da aba Ação (spec 145). Puro: sem DOM. app.js liga estas funções aos elementos;
// nada daqui é gravado no documento. Menu "+ Adicionar" (um painel por vez), resumos dos grupos recolhíveis
// e disponibilidade das opções de adição com a razão em texto.
import { isGotoSegment } from "./action-goto.js";
import { propInstancesOf } from "./template-action.js";

export const ADD_PANELS = ["clip", "template", "goto"];
const MAX_SEGMENTS = 6;

/**
 * Próximo painel aberto do menu. `choice` é uma opção de ADD_PANELS ou null (Esc / fechar).
 * Escolher a opção já aberta fecha; escolher outra troca o painel: nunca há dois abertos.
 */
export function nextAddPanel(current, choice) {
  if (!ADD_PANELS.includes(choice)) return null;
  return choice === current ? null : choice;
}

/**
 * Resumos de uma linha para os cabeçalhos dos grupos "Props e eventos" e "Repetição".
 * Ex.: "Nenhum prop", "2 props · 1 evento", "Uma vez", "Repetir 3×", "Até o término".
 */
export function groupSummary(draft) {
  const props = propInstancesOf(draft).length;
  const events = (draft?.events ?? []).length;
  const propText = props === 0 ? "Nenhum prop"
    : `${props} ${props === 1 ? "prop" : "props"}${events ? ` · ${events} ${events === 1 ? "evento" : "eventos"}` : ""}`;
  const repeat = draft?.repeat ?? { mode: "once" };
  const repeatText = repeat.mode === "count" ? `Repetir ${repeat.count ?? 3}×`
    : repeat.mode === "until_stop" ? "Até o término" : "Uma vez";
  return { props: propText, repeat: repeatText };
}

/**
 * Grupos a abrir quando "Salvar ação" falha. `errors` é a lista de `{ field, message }` da validação;
 * o campo diz o grupo: props/events/fit/anchor → "props"; repeat/goto_in_loop/count/maxWait → "repeat".
 * Erros de sequência (deslocamentos seguidos, pose sem aproximação) ficam na própria sequência: não abrem grupo.
 */
export function groupsWithErrors(errors = []) {
  const open = { props: false, repeat: false };
  for (const error of errors) {
    const field = String(error?.field ?? "");
    if (/^(props?|events?|fit|anchor)\b/i.test(field)) open.props = true;
    else if (/^(repeat|lifecycle|count|maxWait|stop)\b/i.test(field)) open.repeat = true;
  }
  return open;
}

/**
 * Disponibilidade das três opções do menu. `enabled` false traz `reason` (texto curto, mostrado na opção).
 * Para "Ir até", `afterIndexes` lista as posições válidas em "Inserir depois de" (-1 = no início);
 * não há posição depois de um deslocamento, então dois deslocamentos seguidos ficam de fora.
 */
export function addOptionAvailability(draft, templates = []) {
  const segments = draft?.segments ?? [];
  const full = segments.length >= MAX_SEGMENTS;
  const clips = segments.filter((segment) => !isGotoSegment(segment)).length;
  const repeat = draft?.repeat?.mode ?? "once";
  const afterIndexes = [];
  if (!segments.length || !isGotoSegment(segments[0])) afterIndexes.push(-1);
  // Depois de um clip, só se o próximo segmento não for deslocamento (evita dois deslocamentos seguidos).
  segments.forEach((segment, index) => {
    if (!isGotoSegment(segment) && !isGotoSegment(segments[index + 1] ?? {})) afterIndexes.push(index);
  });

  const clip = full ? { enabled: false, reason: `A ação já tem ${MAX_SEGMENTS} segmentos.` } : { enabled: true, reason: "" };

  const template = !templates.length ? { enabled: false, reason: "Nenhum template salvo. Crie um na aba Template." }
    : full ? { enabled: false, reason: `A ação já tem ${MAX_SEGMENTS} segmentos.` }
    : { enabled: true, reason: "" };

  let goto;
  if (!draft) goto = { enabled: false, reason: "Adicione um clip para começar a ação." };
  else if ((draft.schemaVersion ?? 1) < 5) goto = { enabled: false, reason: "Ação anterior à v5: abra \"Velocidade e trecho\" de um segmento para atualizar." };
  else if (clips === 0) goto = { enabled: false, reason: "A ação precisa de ao menos um clip antes de um deslocamento." };
  else if (full) goto = { enabled: false, reason: `A ação já tem ${MAX_SEGMENTS} segmentos.` };
  else if (!afterIndexes.length) goto = { enabled: false, reason: "Dois deslocamentos seguidos não são aceitos: deixe um clip entre eles." };
  else goto = { enabled: true, reason: repeat === "once" ? "" : "Com repetição, o deslocamento só pode ficar na Entrada." };
  goto = { ...goto, afterIndexes: goto.enabled ? afterIndexes : [] };

  return { clip, template, goto };
}
