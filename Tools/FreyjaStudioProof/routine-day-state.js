// Layout puro da Rotina do dia (spec 127). Não toca no DOM: converte o retrato do Unity em posições,
// miniaturas de fases e problemas agrupados. A agenda é resolvida pelo Unity; aqui só há geometria e rótulos.

export const DAY_MINUTES = 1440;
// Janela de prévia de uma ação com repetição "até a agenda" (mesma do estudo ACTION_TIMELINE_VISUAL_STUDY).
export const REPEAT_WINDOW = 3;

export const PROBLEM_LABELS = Object.freeze({
  overlap: "Sobreposição",
  gap: "Buraco no dia",
  recipe_missing: "Atividade sem receita",
  target_unresolved: "Destino não resolvido",
  studio_action_missing: "Ação Studio ausente da biblioteca",
  studio_action_revision_mismatch: "Revisão diferente da publicada",
  not_humanoid: "NPC sem Avatar humanoide",
  loader: "Diagnóstico do carregador",
});

export const LIVE_STATE_LABELS = Object.freeze({
  preparing: "preparando", running: "executando", exiting: "saindo", completed: "concluída",
  failed: "falhou", cancelled: "cancelada", idle: "ociosa",
});

const percent = (minute) => (minute / DAY_MINUTES) * 100;
const clampMinute = (value) => Math.min(DAY_MINUTES, Math.max(0, Number(value) || 0));

/** Posição e largura (em %) de um intervalo de minutos na régua de 24 h. */
export function span(start, end) {
  const from = clampMinute(start);
  const to = clampMinute(end);
  return { left: percent(from), width: Math.max(0, percent(to) - percent(from)) };
}

/**
 * Miniatura proporcional das fases de uma ação publicada: entrada, N iterações e saída.
 * Frações (0–1) do bloco inteiro. `repeat` é "until_stop" (janela de REPEAT_WINDOW) ou um número de repetições.
 */
export function actionPhases(studioAction) {
  if (!studioAction) return null;
  const enter = Math.max(0, Number(studioAction.enterSeconds) || 0);
  const iteration = Math.max(0, Number(studioAction.iterationSeconds) || 0);
  const exit = Math.max(0, Number(studioAction.exitSeconds) || 0);
  // O exportador manda repeatCount quando a repetição é contada; "until_stop" usa a janela da prévia.
  const counted = Number.isInteger(studioAction.repeatCount) && studioAction.repeatCount > 0 ? studioAction.repeatCount
    : typeof studioAction.repeat === "number" && studioAction.repeat > 0 ? Math.floor(studioAction.repeat) : null;
  const count = counted ?? REPEAT_WINDOW;
  const total = enter + count * iteration + exit;
  if (total <= 0) return null;
  return {
    enter: enter / total,
    iterations: Array.from({ length: count }, () => iteration / total),
    exit: exit / total,
    untilStop: counted === null,
    count,
  };
}

/** Código de problema e mensagem de um diagnóstico; ação Studio ausente/desatualizada vira problema implícito. */
function implicitProblems(block) {
  const status = block.studioAction?.status;
  if (status === "missing_action") return [{ code: "studio_action_missing", message: "A ação " + block.studioAction.actionId + " não está na biblioteca." }];
  if (status === "revision_mismatch") return [{ code: "studio_action_revision_mismatch", message: "A revisão publicada difere da biblioteca." }];
  return [];
}

/** Atribui cada bloco a uma sub-faixa livre, para que blocos sobrepostos fiquem visíveis lado a lado. */
function assignTracks(blocks) {
  const ends = [];
  for (const block of [...blocks].sort((a, b) => a.start - b.start || a.end - b.end)) {
    let track = ends.findIndex((end) => end <= block.start);
    if (track === -1) { track = ends.length; ends.push(block.end); } else ends[track] = block.end;
    block.track = track;
  }
  return Math.max(1, ends.length);
}

/** Nome de exibição quando o retrato não traz `name`: "world_ivo" vira "Ivo". */
export function displayName(npcId) {
  const base = String(npcId ?? "").replace(/^world_/, "").replace(/_/g, " ").trim();
  return base ? base.charAt(0).toUpperCase() + base.slice(1) : "NPC";
}

function layoutNpc(npc) {
  const diagnostics = Array.isArray(npc.diagnostics) ? npc.diagnostics : [];
  const blocks = (Array.isArray(npc.blocks) ? npc.blocks : []).map((raw) => {
    const start = clampMinute(raw.start);
    const end = clampMinute(raw.end);
    const studio = Boolean(raw.studioAction) || String(raw.activityId ?? "").startsWith("studio_");
    const own = diagnostics.filter((item) => item.entryId === raw.entryId).map((item) => ({ code: item.code, message: item.message }));
    const problems = [...own, ...implicitProblems(raw)];
    const unique = problems.filter((item, index) => problems.findIndex((other) => other.code === item.code) === index);
    return {
      id: raw.entryId,
      npcId: npc.npcId,
      start,
      end,
      ...span(start, end),
      activityId: raw.activityId ?? "",
      targetId: raw.targetId ?? null,
      origin: raw.origin ?? "",
      studioAction: raw.studioAction ?? null,
      phases: studio ? actionPhases(raw.studioAction) : null,
      kind: unique.length ? "problem" : studio ? "studio" : "legacy",
      problems: unique,
      track: 0,
    };
  });
  const tracks = assignTracks(blocks);
  // Buraco só ganha região na régua quando o retrato traz o intervalo; sem ele, conta só como problema.
  const gaps = diagnostics.filter((item) => item.code === "gap" && !item.entryId && Number.isFinite(item.start) && Number.isFinite(item.end)).map((item) => ({
    ...span(item.start, item.end), message: item.message ?? "Buraco na agenda.",
  }));
  // Diagnósticos sem bloco (sem entryId, ou entryId inexistente) ficam no NPC. Buraco também conta como problema.
  const blockIds = new Set(blocks.map((block) => block.id));
  const npcProblems = diagnostics
    .filter((item) => !item.entryId || !blockIds.has(item.entryId))
    .map((item) => ({ code: item.code, message: item.message ?? "", entryId: item.entryId ?? null, npcId: npc.npcId }));
  const blockProblems = blocks.flatMap((block) => block.problems.map((problem) => ({ ...problem, npcId: npc.npcId, entryId: block.id })));
  const problems = [...npcProblems, ...blockProblems];
  return { npcId: npc.npcId, name: npc.name ?? displayName(npc.npcId), tracks, blocks, gaps, problems };
}

/**
 * Layout do dia inteiro. Devolve as linhas por NPC, a lista de problemas (com NPC e bloco) e o resumo por código.
 * `document` é o retrato `schedule-day.json` (schemaVersion 1); diagnósticos globais viram problemas sem NPC.
 */
export function layoutDay(document) {
  const npcs = (Array.isArray(document?.npcs) ? document.npcs : []).map(layoutNpc);
  const globals = (Array.isArray(document?.diagnostics) ? document.diagnostics : []).map((item) => ({
    code: item.code, message: item.message ?? "", entryId: null, npcId: null,
  }));
  const problems = [...globals, ...npcs.flatMap((npc) => npc.problems)];
  return {
    hours: Array.from({ length: 25 }, (_, hour) => hour),
    npcs,
    problems,
    summary: summarizeProblems(problems),
  };
}

/** Agrupa problemas por código (ordem de PROBLEM_LABELS, depois os desconhecidos). */
export function summarizeProblems(problems) {
  const counts = new Map();
  for (const problem of problems) counts.set(problem.code, (counts.get(problem.code) ?? 0) + 1);
  const known = Object.keys(PROBLEM_LABELS).filter((code) => counts.has(code));
  const unknown = [...counts.keys()].filter((code) => !PROBLEM_LABELS[code]).sort();
  return {
    total: problems.length,
    byCode: [...known, ...unknown].map((code) => ({ code, label: PROBLEM_LABELS[code] ?? code, count: counts.get(code) })),
  };
}

/** Texto curto do resumo: "0 problemas", "1 problema", "N problemas". */
export function problemCountLabel(total) {
  return total === 0 ? "0 problemas" : total === 1 ? "1 problema" : `${total} problemas`;
}

/** Filtro por nome (sem acento e sem diferença de maiúsculas). */
export function filterNpcs(npcs, query) {
  const needle = normalize(query);
  return needle ? npcs.filter((npc) => normalize(npc.name).includes(needle)) : npcs;
}

const normalize = (text) => String(text ?? "").normalize("NFD").replace(/[̀-ͯ]/g, "").toLowerCase().trim();

/** Bloco planejado que cobre o minuto dado (ou null). */
export function blockAt(npc, minute) {
  return npc.blocks.find((block) => minute >= block.start && minute < block.end) ?? null;
}

/**
 * Estado ao vivo de um NPC frente ao plano. `live` é o retorno de /api/routine/live.
 * Sem Play Mode, nada é inventado: devolve só "stopped". Atividade diferente do plano aparece como "divergente".
 */
export function liveNpcStatus(npc, live) {
  if (!live || live.state !== "running") return { state: "stopped", label: "jogo parado" };
  const record = (live.npcs ?? []).find((item) => item.npcId === npc.npcId);
  if (!record) return { state: "unknown", label: "sem estado do jogo", gameMinute: live.gameMinute };
  const planned = blockAt(npc, live.gameMinute);
  const label = LIVE_STATE_LABELS[record.state] ?? record.state ?? "desconhecido";
  const divergent = Boolean(planned) && record.entryId !== planned.id && ["preparing", "running", "exiting"].includes(record.state);
  const failed = record.state === "failed";
  return {
    state: failed ? "failed" : divergent ? "divergent" : record.state,
    label: divergent ? `${label} · diverge do plano` : label,
    activityId: record.activityId ?? null,
    entryId: record.entryId ?? null,
    gameMinute: live.gameMinute,
  };
}

/** Posição (%) da linha de hora ao vivo, ou null fora de um dia válido. */
export function liveMarkerPercent(live) {
  if (!live || live.state !== "running" || !Number.isFinite(live.gameMinute)) return null;
  return percent(clampMinute(live.gameMinute));
}
