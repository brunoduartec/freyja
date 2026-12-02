// Layout puro da timeline da ação (spec 117, US2; estudo docs/freyja-studio/ACTION_TIMELINE_VISUAL_STUDY.md, nível 1).
// Sem DOM: converte o documento v4 (ou v1–v3) em faixas Fase, Animação, Prop e Eventos, com posição e largura
// proporcionais ao tempo. Usa as mesmas funções de ciclo (action-lifecycle-state.js) que o preview, então o playhead
// e a faixa de presença do prop concordam com a prévia. Só a primeira iteração é editável; as seguintes são esmaecidas.

import { lifecycleSpan, resolveLifecycle } from "./action-lifecycle-state.js";
import { isGotoSegment } from "./action-goto.js";

const EPS = 1e-9;
const DEFAULT_WINDOW = 2;
const ANCHOR_LABEL = { RightHand: "mão direita", LeftHand: "mão esquerda" };
const PHASE_RANK = { enter: 0, execute: 1, exit: 2 };

// Janela exibida: once = 1 iteração, count = N, until_stop = janela da prévia (padrão 2).
function windowFor(repeat, iterationLimit) {
  if (repeat.mode === "count") return repeat.count;
  if (repeat.mode === "until_stop") return iterationLimit ?? DEFAULT_WINDOW;
  return 1;
}

function repeatBadge(repeat, iterations) {
  if (repeat.mode === "count") return `×${iterations}`;
  if (repeat.mode === "until_stop") return "↻ até o término";
  return null;
}

/**
 * @param {object} document ação (v4, ou v1–v3 tratada como execução única sem fases)
 * @param {{iterationLimit?: number, stopRequestedAt?: number|null, playheadSeconds?: number,
 *   segmentLabels?: Record<string, string>, propName?: string}} options
 * Deslocamento (spec 128): bloco tracejado na faixa Animação, com duração = previewSeconds; não é editável aqui.
 */
export function buildActionTimeline(document, options = {}) {
  const repeat = document.repeat ?? { mode: "once", count: null, stop: null };
  const stopRequestedAt = repeat.mode === "until_stop" ? (options.stopRequestedAt ?? null) : null;
  const windowCount = windowFor(repeat, options.iterationLimit);
  const cycle = { iterationLimit: windowCount, stopRequestedAt };
  const span = lifecycleSpan(document, cycle);
  const enterSeconds = span.enterSeconds;
  const iterationSeconds = span.iterationSeconds;
  const exitSeconds = span.exitSeconds;
  const iterations = span.iterations;
  const cut = resolveLifecycle(document, 0, cycle);
  const exitStart = cut.exitStartSeconds ?? enterSeconds + iterations * iterationSeconds;
  const total = exitStart + exitSeconds;

  const ratio = (value) => (total > 0 ? value / total : 0);
  const block = (startSeconds, endSeconds, extra = {}) => ({
    startSeconds, endSeconds, durationSeconds: endSeconds - startSeconds,
    leftRatio: ratio(startSeconds), widthRatio: ratio(endSeconds - startSeconds), ...extra,
  });

  // Faixa Fase: Entrada, Loop (ou Execução, em once) e Saída.
  const phases = [];
  if (enterSeconds > EPS) phases.push(block(0, enterSeconds, { phase: "enter", label: "Entrada", badge: null }));
  if (exitStart - enterSeconds > EPS) {
    phases.push(block(enterSeconds, exitStart, {
      phase: "execute", label: repeat.mode === "once" ? "Execução" : "Loop", badge: repeatBadge(repeat, iterations),
    }));
  }
  if (exitSeconds > EPS) phases.push(block(exitStart, total, { phase: "exit", label: "Saída", badge: null }));

  // Offsets de cada segmento dentro da sua fase (mesma convenção de action-lifecycle-state.js).
  const segments = document.segments.map((segment) => ({
    ...segment, phase: segment.phase ?? "execute",
    ...(isGotoSegment(segment) ? { durationSeconds: segment.previewSeconds } : {}),
  }));
  const offsetOf = new Map();
  const cursor = { enter: 0, execute: 0, exit: 0 };
  for (const segment of segments) {
    offsetOf.set(segment.id, cursor[segment.phase]);
    cursor[segment.phase] += segment.durationSeconds;
  }

  // Faixa Animação: um bloco por segmento; na Execução, uma cópia por iteração exibida.
  const animation = [];
  segments.forEach((segment, index) => {
    const offset = offsetOf.get(segment.id);
    const label = options.segmentLabels?.[segment.id] ?? `Clip ${index + 1}`;
    const goto = isGotoSegment(segment);
    const gotoText = goto ? (options.segmentLabels?.[segment.id] ?? "Ir até") : label;
    const push = (iteration, start, end) => animation.push(block(start, end, {
      segmentId: segment.id, phase: segment.phase, iteration, faded: iteration > 0,
      editable: iteration === 0, label: gotoText, kind: goto ? "goto" : "clip", dashed: goto,
    }));
    if (segment.phase === "enter") push(0, offset, offset + segment.durationSeconds);
    else if (segment.phase === "exit") push(0, exitStart + offset, exitStart + offset + segment.durationSeconds);
    else {
      for (let iteration = 0; iteration < iterations; iteration += 1) {
        const start = enterSeconds + iteration * iterationSeconds + offset;
        if (start >= exitStart - EPS) break;
        push(iteration, start, Math.min(start + segment.durationSeconds, exitStart));
      }
    }
  });

  // Ocorrências dos eventos no tempo global, na mesma ordem que o estado de ciclo usa.
  const occurrences = [];
  for (const event of document.events ?? []) {
    const segment = segments.find((item) => item.id === event.segmentId);
    if (!segment) continue;
    const offset = offsetOf.get(segment.id);
    const base = { type: event.type, segmentId: segment.id, localTimeSeconds: event.localTimeSeconds, id: event.id, phase: segment.phase };
    if (segment.phase === "enter") occurrences.push({ ...base, at: offset + event.localTimeSeconds, iteration: 0, rank: 0 });
    else if (segment.phase === "exit") occurrences.push({ ...base, at: exitStart + offset + event.localTimeSeconds, iteration: 0, rank: 2 });
    else {
      for (let iteration = 0; iteration < iterations; iteration += 1) {
        const iterationStart = enterSeconds + iteration * iterationSeconds;
        if (iterationStart >= exitStart - EPS) break;
        const at = iterationStart + offset + event.localTimeSeconds;
        if (at <= exitStart + EPS) occurrences.push({ ...base, at, iteration, rank: 1 });
      }
    }
  }
  occurrences.sort((a, b) => (a.at - b.at) || (a.rank - b.rank) || (a.iteration - b.iteration));

  // Faixa Prop: intervalos attach → detach. Corte no meio da execução fecha no início da saída (tracejado).
  const intervals = [];
  let open = null;
  for (const occurrence of occurrences) {
    if (occurrence.type === "attach" && !open) open = occurrence;
    else if (occurrence.type === "detach" && open) {
      intervals.push(block(open.at, occurrence.at, { iteration: open.iteration, faded: open.iteration > 0, syntheticDetach: false }));
      open = null;
    }
  }
  if (open) {
    intervals.push(block(open.at, exitStart, {
      iteration: open.iteration, faded: open.iteration > 0, syntheticDetach: Boolean(cut.cutByDeadline && open.rank === PHASE_RANK.execute),
    }));
  }
  const prop = document.prop
    ? { label: `${options.propName ?? "Prop"} · ${ANCHOR_LABEL[document.prop.anchor?.semanticId] ?? "mão"}`, intervals }
    : null;

  // Faixa Eventos: marcadores presos a segmento + tempo local; só a primeira iteração é editável.
  const markers = occurrences.map((occurrence) => ({
    eventId: occurrence.id, type: occurrence.type, label: occurrence.type === "attach" ? "Attach" : "Detach",
    segmentId: occurrence.segmentId, localTimeSeconds: occurrence.localTimeSeconds, iteration: occurrence.iteration,
    timeSeconds: occurrence.at, leftRatio: ratio(occurrence.at), faded: occurrence.iteration > 0, editable: occurrence.iteration === 0,
  }));

  // Playhead: estado do mesmo cálculo do preview; o pedido de término aparece como linha própria.
  const playheadSeconds = Math.min(Math.max(options.playheadSeconds ?? 0, 0), total);
  const state = resolveLifecycle(document, playheadSeconds, cycle);
  const playhead = { seconds: playheadSeconds, leftRatio: ratio(playheadSeconds), phase: state.phase,
    iteration: state.iteration, segmentId: state.segmentId, propAttached: state.propAttached };
  const stop = stopRequestedAt === null ? null : {
    seconds: stopRequestedAt, leftRatio: ratio(stopRequestedAt), exitSeconds: exitStart, cutByDeadline: cut.cutByDeadline,
    text: cut.cutByDeadline ? "corte para a saída" : "termina a iteração",
  };

  return { totalSeconds: total, window: iterations, exitStartSeconds: exitStart,
    lanes: { phases, animation, prop, events: markers }, playhead, stop };
}

// Marcador de evento (spec 117, T009): novo tempo local dentro do próprio segmento, arredondado a 1 ms.
// Fora do segmento é recusado com explicação; o documento de entrada não é alterado.
export function moveEventLocalTime(document, eventId, localTimeSeconds) {
  const event = (document.events ?? []).find((item) => item.id === eventId);
  if (!event) throw new RangeError("O evento não existe.");
  const segment = document.segments.find((item) => item.id === event.segmentId);
  if (!segment) throw new RangeError("O segmento do evento não existe.");
  if (!Number.isFinite(localTimeSeconds)) throw new TypeError("O tempo local deve ser finito.");
  const rounded = Math.round(localTimeSeconds * 1000) / 1000;
  if (rounded < 0 || rounded > segment.durationSeconds + EPS) {
    throw new RangeError(`Fora do segmento: o marcador deve ficar entre 0 e ${segment.durationSeconds.toFixed(3)} s do clip.`);
  }
  return document.events.map((item) => (item.id === eventId
    ? { ...item, localTimeSeconds: Math.min(rounded, segment.durationSeconds) } : item));
}

// Transporte da timeline (spec 129, T010). Puro: o preview aplica o resultado; nada aqui toca o DOM.
const TRANSPORT_EPSILON = 1e-6;
const clampTime = (seconds, total) => Math.min(Math.max(seconds, 0), Math.max(total, 0));

export function transportSeek(seconds, totalSeconds) {
  if (!Number.isFinite(seconds)) throw new TypeError("O tempo deve ser finito.");
  return clampTime(seconds, totalSeconds);
}

/** Reproduzir: a partir do fim, recomeça do início. */
export function transportPlay(time, totalSeconds) {
  const start = time >= totalSeconds - TRANSPORT_EPSILON ? 0 : clampTime(time, totalSeconds);
  return { playing: true, time: start };
}

export function transportPause(time) {
  return { playing: false, time };
}

export function transportStop() {
  return { playing: false, time: 0 };
}

/** Quadro de reprodução: ao chegar ao fim, para no fim e marca o término (sem repetir). */
export function transportAfterFrame(time, totalSeconds, playing) {
  if (time >= totalSeconds - TRANSPORT_EPSILON) return { playing: false, time: totalSeconds, ended: true };
  return { playing, time, ended: false };
}

/** Repetir: só recomeça quando a ação chegou ao término e a repetição está ligada. */
export function transportRepeat(time, totalSeconds, repeat) {
  if (!repeat || time < totalSeconds - TRANSPORT_EPSILON) return null;
  return { playing: true, time: 0 };
}

/** Clique ou arraste na régua: fração da largura da linha, convertida para segundos. */
export function rulerSeconds(clientX, rectLeft, rectWidth, totalSeconds) {
  if (!(rectWidth > 0)) return 0;
  const fraction = Math.min(Math.max((clientX - rectLeft) / rectWidth, 0), 1);
  return fraction * Math.max(totalSeconds, 0);
}

/** Teclado: espaço alterna; setas andam `step` s; Home e End vão aos extremos. Outras teclas: null. */
export function keyboardTransport(key, time, totalSeconds, step = 0.05) {
  if (key === " ") return { type: "toggle" };
  if (key === "ArrowLeft") return { type: "seek", seconds: clampTime(time - step, totalSeconds) };
  if (key === "ArrowRight") return { type: "seek", seconds: clampTime(time + step, totalSeconds) };
  if (key === "Home") return { type: "seek", seconds: 0 };
  if (key === "End") return { type: "seek", seconds: Math.max(totalSeconds, 0) };
  return null;
}
