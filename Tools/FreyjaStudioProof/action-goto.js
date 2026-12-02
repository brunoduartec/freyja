// Passo de deslocamento "Ir até" (spec 128, schema v6). Função pura: a mesma validação serve ao servidor (API e MCP)
// e à UI. Segmento goto: { id, kind: "goto", phase, destination, previewSeconds }. Segmentos de clip não têm `kind`
// (ou têm "clip") e seguem as regras da v5.
// Trechos são derivados, nunca gravados: trecho k é a sequência contígua de clips entre deslocamentos.

export const GOTO_SCHEMA_VERSION = 6;
export const GOTO_ROLES = ["target", "approach", "pose", "delivery_target"];
export const GOTO_ROLE_LABELS = {
  target: "Alvo da atividade",
  approach: "Aproximação do slot",
  pose: "Pose do slot",
  delivery_target: "Entrega",
};
export const GOTO_ROLE_HELP = {
  target: "O ponto onde a atividade acontece (ex.: poço, mesa de trabalho).",
  approach: "Um passo antes do slot, para reservar o lugar. Obrigatório antes de Pose.",
  pose: "A posição exata do slot, onde o personagem para. Exige Aproximação antes.",
  delivery_target: "O lugar de entrega da atividade (ex.: casa do destinatário, armazém).",
};
export const PREVIEW_MIN_SECONDS = 0.5;
export const PREVIEW_MAX_SECONDS = 30;
export const PREVIEW_DEFAULT_SECONDS = 3;
const PHASES = ["enter", "execute", "exit"];
const EPS = 1e-9;

/** Erro de regra com campo e motivo em português; o servidor converte em 422 com o mesmo campo. */
export class GotoRuleError extends RangeError {
  constructor(field, message, code = null) {
    super(message);
    this.name = "GotoRuleError";
    this.field = field;
    this.code = code;
  }
}

export function isGotoSegment(segment) {
  return segment?.kind === "goto";
}

export function hasGoto(segments) {
  return Array.isArray(segments) && segments.some(isGotoSegment);
}

/** Nomes de um destino de deslocamento: exatamente um de role ou location. */
export function destinationKind(destination) {
  if (!destination || typeof destination !== "object" || Array.isArray(destination)) return null;
  const keys = Object.keys(destination);
  if (keys.length !== 1) return null;
  if (keys[0] === "role") return "role";
  if (keys[0] === "location") return "location";
  return null;
}

/** Lista de locais: { locations: [{ id, regionId, kind, label }] }. Aceita o formato de previews/locations.json. */
export function locationIndex(locationDocument) {
  if (!locationDocument || !Array.isArray(locationDocument.locations)) return null;
  const points = new Map(), regions = new Set();
  for (const location of locationDocument.locations) {
    if (typeof location?.id !== "string" || !location.id) continue;
    points.set(location.id, location);
    if (typeof location.regionId === "string") regions.add(location.regionId);
  }
  return { points, regions };
}

/**
 * Valida o destino de um deslocamento. `index` (de locationIndex) é opcional: sem ele, só a forma é checada e o
 * chamador registra o aviso de lista indisponível.
 */
export function validateDestination(destination, index = null, field = "destination") {
  const kind = destinationKind(destination);
  if (kind === null) throw new GotoRuleError(field, "Destino inválido: escolha um papel ou um local (exatamente um).");
  if (kind === "role") {
    if (!GOTO_ROLES.includes(destination.role)) throw new GotoRuleError(`${field}.role`, "Papel de destino desconhecido.");
    return;
  }
  const id = destination.location;
  if (typeof id !== "string" || !id.trim()) throw new GotoRuleError(`${field}.location`, "Local de destino obrigatório.");
  if (!index) return;
  if (index.points.has(id)) return;
  if (index.regions.has(id)) {
    throw new GotoRuleError(`${field}.location`, `"${id}" é uma região, não um ponto. Escolha um local dentro dela: o NPC só para em pontos.`, "destination_region");
  }
  throw new GotoRuleError(`${field}.location`, `Local "${id}" não existe na lista exportada da cena.`, "destination_missing");
}

/** Forma e faixa de um segmento goto (campos exatos; `previewSeconds` 0,5–30). */
export function validateGotoSegmentShape(segment, field = "segment") {
  const allowed = ["id", "kind", "phase", "destination", "previewSeconds"];
  const extra = Object.keys(segment).find((key) => !allowed.includes(key));
  if (extra !== undefined) throw new GotoRuleError(`${field}.${extra}`, "Campo não suportado em deslocamento.");
  if (!PHASES.includes(segment.phase)) throw new GotoRuleError(`${field}.phase`, "Fase deve ser enter, execute ou exit.");
  const seconds = segment.previewSeconds;
  if (typeof seconds !== "number" || !Number.isFinite(seconds) || seconds < PREVIEW_MIN_SECONDS - EPS || seconds > PREVIEW_MAX_SECONDS + EPS) {
    throw new GotoRuleError(`${field}.previewSeconds`, `Duração de prévia deve estar entre ${PREVIEW_MIN_SECONDS} e ${PREVIEW_MAX_SECONDS} segundos.`);
  }
}

/**
 * Regras estruturais de uma sequência com deslocamentos (sem catálogo nem arquivo de locais).
 * `version` é a schemaVersion do documento; `repeat` é a repetição (once/count/until_stop).
 * Lança GotoRuleError com o campo do segmento que violou a regra.
 */
export function validateGotoSequence(segments, { repeat = { mode: "once" }, index = null } = {}) {
  if (!Array.isArray(segments)) throw new GotoRuleError("segments", "Sequência de segmentos obrigatória.");
  let previousGoto = false;
  let approachSeen = false;
  let clipCount = 0;
  segments.forEach((segment, position) => {
    const field = `segments[${position}]`;
    if (!isGotoSegment(segment)) {
      clipCount += 1;
      previousGoto = false;
      return;
    }
    validateGotoSegmentShape(segment, field);
    if (previousGoto) throw new GotoRuleError(field, "Dois deslocamentos seguidos não são aceitos: deixe um clip entre eles.", "adjacent_goto");
    previousGoto = true;
    if ((segment.phase === "execute" || segment.phase === "exit") && (repeat.mode === "until_stop" || repeat.mode === "count")) {
      throw new GotoRuleError(`${field}.phase`, "Com repetição \"até o término\" ou contagem, o deslocamento só pode ficar na Entrada (antes da Execução).", "goto_in_loop");
    }
    validateDestination(segment.destination, index, `${field}.destination`);
    if (segment.destination.role === "pose" && !approachSeen) {
      throw new GotoRuleError(`${field}.destination`, "Pose do slot exige um deslocamento para a Aproximação antes dele na mesma ação.", "pose_without_approach");
    }
    if (segment.destination.role === "approach") approachSeen = true;
  });
  if (clipCount === 0) throw new GotoRuleError("segments", "A ação precisa de ao menos um clip de animação.");
  return true;
}

/**
 * Trechos derivados: sequências contíguas de clips entre deslocamentos, em ordem (k começa em 0).
 * Devolve [{ k, segmentIds }]. Não há trecho para deslocamentos consecutivos (recusados antes).
 */
export function derivePieces(segments) {
  const pieces = [];
  let current = null;
  for (const segment of segments) {
    if (isGotoSegment(segment)) { current = null; continue; }
    if (!current) {
      current = { k: pieces.length, segmentIds: [] };
      pieces.push(current);
    }
    current.segmentIds.push(segment.id);
  }
  return pieces;
}

/**
 * Referência de receita de um trecho. Ação sem deslocamento usa `studio:<id>`; com deslocamento, `studio:<id>#k`.
 */
export function recipeClipReference(actionId, segments, k = 0) {
  if (!hasGoto(segments)) return `studio:${actionId}`;
  return `studio:${actionId}#${k}`;
}

/** Duração de um deslocamento na linha do tempo: a prévia (nunca usada no jogo). */
export function gotoSeconds(segment) {
  return segment.previewSeconds;
}

/** Rótulo curto do destino para a timeline e o seletor: "Ir até · Entrega" ou "Ir até · Igreja · frente". */
export function gotoLabel(segment, labelOf = (id) => id) {
  const destination = segment.destination;
  if (destinationKind(destination) === "role") return `Ir até · ${GOTO_ROLE_LABELS[destination.role] ?? destination.role}`;
  return `Ir até · ${labelOf(destination.location)}`;
}

/**
 * Lista de avisos (sem bloquear): lista de locais indisponível. Usado pelo servidor e pelo seletor.
 */
export function gotoWarnings({ hasGotoSegments, locationsAvailable }) {
  const warnings = [];
  if (hasGotoSegments && !locationsAvailable) {
    warnings.push("Lista de locais indisponível: destinos por local não foram conferidos contra a cena.");
  }
  return warnings;
}

/** Valor de um <option> do seletor de destino: "role:<papel>" ou "location:<id do ponto>". */
export function destinationValue(destination) {
  const kind = destinationKind(destination);
  if (kind === "role") return `role:${destination.role}`;
  if (kind === "location") return `location:${destination.location}`;
  throw new GotoRuleError("destination", "Destino inválido.");
}

/** Inverso de destinationValue. Valor desconhecido lança GotoRuleError (o seletor nunca gera um). */
export function destinationFromValue(value) {
  const text = String(value ?? "");
  const separator = text.indexOf(":");
  const kind = separator < 0 ? "" : text.slice(0, separator);
  const id = separator < 0 ? "" : text.slice(separator + 1);
  if (kind === "role" && GOTO_ROLES.includes(id)) return { role: id };
  if (kind === "location" && id) return { location: id };
  throw new GotoRuleError("destination", "Destino desconhecido.");
}

/**
 * Locais agrupados por região, para o seletor: [{ regionId, items: [{ id, label, kind }] }], em ordem de região e de rótulo.
 * Aceita o documento de previews/locations.json; sem lista, devolve [].
 */
export function locationGroups(locationDocument) {
  const index = locationIndex(locationDocument);
  if (!index) return [];
  const groups = new Map();
  for (const location of index.points.values()) {
    const regionId = typeof location.regionId === "string" && location.regionId ? location.regionId : "outros";
    if (!groups.has(regionId)) groups.set(regionId, []);
    groups.get(regionId).push({ id: location.id, label: typeof location.label === "string" && location.label ? location.label : location.id, kind: location.kind ?? "other" });
  }
  return [...groups.entries()]
    .sort(([a], [b]) => a.localeCompare(b, "pt-BR"))
    .map(([regionId, items]) => ({ regionId, items: items.sort((a, b) => a.label.localeCompare(b.label, "pt-BR")) }));
}
