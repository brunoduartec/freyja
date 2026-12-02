// Estado de ciclo da ação (spec 114, schema v4): fase, iteração, segmento, tempo local e prop.
// Função pura: o mesmo (documento, tempo, pedido de término) produz o mesmo estado, em preview e nos testes.
// Documentos v1–v3 (sem `phase` e sem `repeat`) equivalem a uma execução `once` sem entrada nem saída.
// Documentos v5 (spec 118) são normalizados para tempo efetivo em action-timing-state.js antes do cálculo.
import { normalizeTimingDocument } from "./action-timing-state.js";

const EPS = 1e-9;
const PHASE_RANK = { enter: 0, execute: 1, exit: 2 };
const MAX_COUNT = 100;
const MAX_WAIT_LIMIT = 30;

function finiteNonNegative(value, message) {
  if (!Number.isFinite(value) || value < 0) throw new RangeError(message);
}

function buildModel(input, options) {
  const document = normalizeTimingDocument(input);
  if (!document || !Array.isArray(document.segments) || document.segments.length < 1) {
    throw new RangeError("A ação não tem segmentos.");
  }
  const repeat = document.repeat ?? { mode: "once", count: null, stop: null };
  let lastRank = -1;
  const segments = document.segments.map((segment, index) => {
    const phase = segment.phase ?? "execute";
    const rank = PHASE_RANK[phase];
    if (rank === undefined) throw new RangeError("Fase desconhecida.");
    if (rank < lastRank) throw new RangeError("As fases devem ser contíguas e ordenadas: enter, execute, exit.");
    lastRank = rank;
    if (!Number.isFinite(segment.durationSeconds) || segment.durationSeconds <= 0) {
      throw new RangeError("Duração de segmento inválida.");
    }
    return { id: segment.id, duration: segment.durationSeconds, phase, index };
  });

  const enterSegs = segments.filter(s => s.phase === "enter");
  const execSegs = segments.filter(s => s.phase === "execute");
  const exitSegs = segments.filter(s => s.phase === "exit");
  if (execSegs.length === 0) throw new RangeError("A execução precisa de ao menos um segmento.");
  // Offsets dentro de cada fase, usados para o tempo absoluto de cada evento.
  const offsets = new Map();
  for (const list of [enterSegs, execSegs, exitSegs]) {
    let cursor = 0;
    for (const segment of list) {
      offsets.set(segment.id, cursor);
      cursor += segment.duration;
    }
  }

  const E = enterSegs.reduce((total, s) => total + s.duration, 0);
  const I = execSegs.reduce((total, s) => total + s.duration, 0);
  const X = exitSegs.reduce((total, s) => total + s.duration, 0);
  if (!(I > 0)) throw new RangeError("A duração de uma iteração deve ser positiva.");

  let N;
  if (repeat.mode === "once") N = 1;
  else if (repeat.mode === "count") {
    if (!Number.isInteger(repeat.count) || repeat.count < 1 || repeat.count > MAX_COUNT) {
      throw new RangeError("Contagem deve ser inteiro de 1 a 100.");
    }
    N = repeat.count;
  } else if (repeat.mode === "until_stop") {
    const limit = options.iterationLimit;
    if (limit !== undefined && limit !== null && (!Number.isInteger(limit) || limit < 1)) {
      throw new RangeError("A janela de iterações deve ser inteiro positivo.");
    }
    N = limit ?? Infinity;
  } else throw new RangeError("Modo de repetição desconhecido.");

  const naturalEnd = E + N * I;
  let exitStart = naturalEnd;
  let cutByDeadline = false;
  const stopAt = options.stopRequestedAt;
  // Só término por pedido existe em until_stop; once e count terminam pela própria contagem.
  if (stopAt !== undefined && stopAt !== null && repeat.mode === "until_stop") {
    finiteNonNegative(stopAt, "O instante do pedido de término deve ser finito e não negativo.");
    const maxWait = repeat.stop?.maxWaitSeconds;
    if (!Number.isFinite(maxWait) || maxWait <= 0 || maxWait > MAX_WAIT_LIMIT) {
      throw new RangeError("Prazo máximo de término deve estar em (0, 30] segundos.");
    }
    let candidate = null, cut = false;
    if (stopAt < E) candidate = E;
    else if (stopAt < naturalEnd) {
      const k = Math.floor((stopAt - E) / I + EPS);
      const iterationEnd = E + (k + 1) * I;
      if (iterationEnd - stopAt <= maxWait + EPS) candidate = iterationEnd;
      else { candidate = stopAt; cut = true; }
    }
    if (candidate !== null && candidate < exitStart) {
      exitStart = candidate;
      cutByDeadline = cut;
    }
  }

  const events = (document.events ?? []).map(event => {
    const segment = segments.find(s => s.id === event.segmentId);
    if (!segment) throw new RangeError("O segmento do evento não existe.");
    return { id: event.id, type: event.type, segment, local: event.localTimeSeconds, offset: offsets.get(segment.id) };
  });

  return { segments, enterSegs, execSegs, exitSegs, E, I, X, N, naturalEnd, exitStart, cutByDeadline, events };
}

// Localiza o segmento de uma fase para um tempo relativo ao início da fase; fronteiras pertencem ao seguinte.
function locate(list, u) {
  if (list.length === 0) return { segment: null, localTime: 0 };
  let start = 0;
  for (const segment of list) {
    const end = start + segment.duration;
    if (u + EPS < end) return { segment, localTime: Math.max(0, u - start) };
    start = end;
  }
  const last = list[list.length - 1];
  return { segment: last, localTime: last.duration };
}

/**
 * @param {object} document ação v4 (ou v1–v3, tratada como execução once sem fases)
 * @param {number} time tempo desde o início da ação, em segundos
 * @param {{stopRequestedAt?: number|null, iterationLimit?: number|null}} options
 *   stopRequestedAt: primeiro instante do pedido de término (só until_stop);
 *   iterationLimit: janela finita de iterações para until_stop (preview); ausente = sem limite (agenda).
 */
export function resolveLifecycle(document, time, options = {}) {
  if (!Number.isFinite(time) || time < 0) throw new RangeError("O tempo deve ser finito e não negativo.");
  const model = buildModel(document, options);
  const { E, I, X, N, exitStart, cutByDeadline, events, enterSegs, execSegs, exitSegs } = model;

  let phase, iteration = null, located, finished = false;
  if (time + EPS >= exitStart) {
    phase = "exit";
    const u = Math.max(0, time - exitStart);
    finished = u + EPS >= X;
    if (finished) {
      const last = exitSegs[exitSegs.length - 1] ?? null;
      located = { segment: last, localTime: last ? last.duration : 0 };
    } else located = locate(exitSegs, u);
  } else if (time + EPS < E) {
    phase = "enter";
    located = locate(enterSegs, time);
  } else {
    phase = "execute";
    const rel = time - E;
    let k = Math.floor(rel / I + EPS);
    if (Number.isFinite(N) && k >= N) k = N - 1;
    iteration = k;
    located = locate(execSegs, Math.max(0, rel - k * I));
  }

  // Eventos: tempo absoluto de cada ocorrência; execução só entra antes do início da saída (o corte impede o resto).
  const occurrences = [];
  for (const event of events) {
    const { segment, local, offset } = event;
    const rank = PHASE_RANK[segment.phase];
    if (segment.phase === "enter") {
      const at = offset + local;
      if (at <= time + EPS) occurrences.push({ at, rank, iter: 0, index: segment.index, type: event.type });
    } else if (segment.phase === "exit") {
      const at = exitStart + offset + local;
      if (at <= time + EPS) occurrences.push({ at, rank, iter: 0, index: segment.index, type: event.type });
    } else {
      for (let j = 0; Number.isFinite(N) ? j < N : true; j += 1) {
        // Uma iteração só conta se começou antes da saída e antes do tempo consultado; a que começa
        // exatamente no início da saída nunca roda.
        const iterationStart = E + j * I;
        if (iterationStart >= exitStart - EPS || iterationStart > time + EPS) break;
        const at = iterationStart + offset + local;
        if (at <= time + EPS && at <= exitStart + EPS) occurrences.push({ at, rank, iter: j, index: segment.index, type: event.type });
      }
    }
  }
  occurrences.sort((a, b) => (a.at - b.at) || (a.rank - b.rank) || (a.iter - b.iter) || (a.index - b.index));

  let attached = false, lastAttachRank = null;
  for (const occurrence of occurrences) {
    if (occurrence.type === "attach" && !attached) { attached = true; lastAttachRank = occurrence.rank; }
    else if (occurrence.type === "detach" && attached) attached = false;
  }
  // Corte no meio da iteração: um anexo feito pela execução é desfeito no início da saída.
  if (phase === "exit" && cutByDeadline && attached && lastAttachRank === PHASE_RANK.execute) attached = false;

  return {
    phase,
    iteration,
    segmentId: located.segment ? located.segment.id : null,
    localTime: located.localTime,
    propAttached: attached,
    finished,
    cutByDeadline,
    exitStartSeconds: Number.isFinite(exitStart) ? exitStart : null,
  };
}

/** Fronteiras e tamanho da janela, para o preview montar a linha do tempo. */
export function lifecycleSpan(document, options = {}) {
  const model = buildModel(document, options);
  const iterations = Number.isFinite(model.N) ? model.N : null;
  return {
    enterSeconds: model.E,
    iterationSeconds: model.I,
    exitSeconds: model.X,
    iterations,
    totalSeconds: iterations === null ? null : model.E + model.N * model.I + model.X,
  };
}

/**
 * Converte um ponto de fase em tempo absoluto da janela (spec 116, captura de ação).
 * `localTime` é relativo ao início da fase (enter, exit) ou da iteração (execute); `iteration` é 0-based.
 * Para exit exige janela finita: `iterationLimit` em until_stop, ou once/count.
 */
export function absoluteTimeAt(document, point, options = {}) {
  const span = lifecycleSpan(document, options);
  const { phase, iteration = 0, localTime } = point ?? {};
  if (!Number.isFinite(localTime) || localTime < 0) throw new RangeError("O tempo local deve ser finito e não negativo.");
  if (phase === "enter") {
    if (localTime > span.enterSeconds + EPS) throw new RangeError("Tempo local fora da entrada.");
    return localTime;
  }
  if (phase === "execute") {
    if (!Number.isInteger(iteration) || iteration < 0 || (span.iterations !== null && iteration >= span.iterations)) {
      throw new RangeError("Iteração fora da janela da ação.");
    }
    if (localTime > span.iterationSeconds + EPS) throw new RangeError("Tempo local fora da iteração.");
    return span.enterSeconds + iteration * span.iterationSeconds + localTime;
  }
  if (phase === "exit") {
    if (span.iterations === null) throw new RangeError("A saída exige uma janela finita de iterações.");
    if (localTime > span.exitSeconds + EPS) throw new RangeError("Tempo local fora da saída.");
    return span.enterSeconds + span.iterations * span.iterationSeconds + localTime;
  }
  throw new RangeError("Fase desconhecida.");
}

/** Documento de ciclo a partir de uma ação salva (mesma forma usada pela prévia do Studio). */
export function lifecycleDocumentOf(action) {
  const v5 = action.schemaVersion === 5 || action.schemaVersion === 6;
  return {
    schemaVersion: v5 ? action.schemaVersion : undefined,
    segments: action.segments.map((segment) => (segment.kind === "goto"
      // Deslocamento (spec 128): intervalo de prévia, sem clip.
      ? { id: segment.id, kind: "goto", phase: segment.phase ?? "execute", previewSeconds: segment.previewSeconds, durationSeconds: segment.previewSeconds }
      : {
        id: segment.id,
        durationSeconds: segment.durationSeconds,
        phase: segment.phase ?? "execute",
        ...(v5 ? { speed: segment.speed, clipIn: segment.clipIn, clipOut: segment.clipOut, transitionIn: segment.transitionIn } : {}),
      })),
    events: action.events ?? [],
    repeat: action.repeat ?? { mode: "once", count: null, stop: null },
  };
}
