// Até três segmentos em v1–v3; até seis em v4 (spec 114). A adição usa o limite pedido pelo chamador.
// Deslocamento "Ir até" (spec 128): ocupa previewSeconds na sequência e não tem clip.
import { PREVIEW_DEFAULT_SECONDS, isGotoSegment, validateGotoSegmentShape } from "./action-goto.js";
const MAX_SEGMENTS = 3;
const MAX_LIFECYCLE_SEGMENTS = 6;

// Duração que o segmento ocupa na sequência: clip usa durationSeconds; deslocamento, previewSeconds.
export function segmentSeconds(segment) {
  return isGotoSegment(segment) ? segment.previewSeconds : segment.durationSeconds;
}

function assertSequence(segments) {
  if (!Array.isArray(segments) || segments.length < 1 || segments.length > MAX_LIFECYCLE_SEGMENTS) {
    throw new TypeError("A sequência deve conter de um a seis segmentos.");
  }
  for (const [index, segment] of segments.entries()) {
    if (!segment || typeof segment.id !== "string" || !segment.id || !Number.isFinite(segmentSeconds(segment)) || segmentSeconds(segment) <= 0) {
      throw new TypeError(`Segmento ${index + 1} tem duração ou identidade inválida.`);
    }
  }
}

/** Deslocamento novo (spec 128). A validação de forma é a mesma do servidor. */
export function createGotoSegment({ destination, phase = "execute", previewSeconds = PREVIEW_DEFAULT_SECONDS, id = globalThis.crypto?.randomUUID?.() }) {
  if (typeof id !== "string" || !id) throw new TypeError("O ID do segmento é obrigatório.");
  const segment = { id, kind: "goto", phase, destination, previewSeconds };
  validateGotoSegmentShape(segment, "segmento");
  return segment;
}

export function createSequenceSegment(clip, id = globalThis.crypto?.randomUUID?.()) {
  if (!clip || clip.status !== "ready") throw new TypeError("Escolha um clip preparado.");
  if (clip.loop === true) throw new TypeError("Clips em loop não são aceitos.");
  if (!Number.isFinite(clip.durationSeconds) || clip.durationSeconds <= 0) {
    throw new TypeError("A duração do clip deve ser positiva.");
  }
  if (typeof id !== "string" || !id) throw new TypeError("O ID do segmento é obrigatório.");
  const source = clip.sourceAsset ?? clip;
  if (typeof source.guid !== "string" || !source.guid ||
      typeof source.localFileId !== "string" || !source.localFileId) {
    throw new TypeError("O clip precisa ter identidade Unity estável.");
  }
  return {
    id,
    clip: { guid: source.guid, localFileId: source.localFileId },
    durationSeconds: clip.durationSeconds,
    playback: "once",
    speed: 1,
  };
}

export function addSequenceSegment(segments, clip, id = globalThis.crypto?.randomUUID?.(), limit = MAX_SEGMENTS) {
  if (!Array.isArray(segments)) throw new TypeError("A sequência deve ser uma lista.");
  if (segments.length >= limit) throw new RangeError("O limite é de três segmentos.");
  const segment = createSequenceSegment(clip, id);
  if (segments.some((item) => item.id === segment.id)) throw new TypeError("O ID do segmento deve ser único.");
  return [...segments, segment];
}

export function removeSequenceSegment(segments, id) {
  if (!Array.isArray(segments)) throw new TypeError("A sequência deve ser uma lista.");
  return segments.filter((segment) => segment.id !== id);
}

// Fases da v4 (spec 114) em ordem de execução: a sequência precisa ficar não decrescente.
const PHASE_RANK = { enter: 0, execute: 1, exit: 2 };

function assertPhaseOrder(segments) {
  let last = 0;
  for (const segment of segments) {
    if (segment.phase === undefined) return; // v1–v3 não têm fases
    const rank = PHASE_RANK[segment.phase];
    if (rank === undefined || rank < last) {
      throw new RangeError("Mover o segmento quebraria a ordem das fases: enter, execute, exit.");
    }
    last = rank;
  }
}

const PHASE_NAME = { enter: "Entrada", execute: "Execução", exit: "Saída" };

// Spec 151: a fase segue a posição, com a menor mudança possível. No topo da lista o clip vira Entrada; no fim, Saída
// (exceto clip em loop, que só vive em Execução); no meio ele guarda a fase se os vizinhos permitirem e, senão,
// assume a fase mais próxima compatível com a ordem Entrada → Execução → Saída.
const PHASE_BY_RANK = ["enter", "execute", "exit"];
const NEIGHBOR_RANK = { enter: 0, execute: 1, exit: 2 };

function phaseForPosition(next, index, moved, loop) {
  const prevRank = index > 0 ? NEIGHBOR_RANK[next[index - 1].phase] ?? 0 : 0;
  const nextRank = index < next.length - 1 ? NEIGHBOR_RANK[next[index + 1].phase] ?? 2 : 2;
  let rank = NEIGHBOR_RANK[moved.phase];
  if (!loop && next.length > 1) {
    if (index === 0) rank = 0;
    else if (index === next.length - 1) rank = 2;
  }
  return PHASE_BY_RANK[Math.max(prevRank, Math.min(rank, nextRank))];
}

function reorderedWithPhase(segments, id, targetIndex, { isLoop } = {}) {
  if (!Array.isArray(segments)) throw new TypeError("A sequência deve ser uma lista.");
  if (!Number.isInteger(targetIndex)) throw new TypeError("O índice de destino deve ser inteiro.");
  const from = segments.findIndex((segment) => segment.id === id);
  if (from < 0) throw new RangeError("O segmento não existe.");
  if (targetIndex < 0 || targetIndex >= segments.length) throw new RangeError("O destino está fora da sequência.");
  const next = segments.slice();
  const [moved] = next.splice(from, 1);
  next.splice(targetIndex, 0, moved);
  if (moved.phase === undefined) return { next, phase: undefined, changed: false }; // v1–v3 não têm fases
  const loop = Boolean(isLoop?.(moved));
  const phase = phaseForPosition(next, targetIndex, moved, loop);
  if (loop && phase !== "execute") {
    throw new RangeError(`Animação em loop só é aceita na fase Execução: soltar aqui a tornaria ${PHASE_NAME[phase]}. Use um clip sem loop.`);
  }
  if (moved.phase === "execute" && phase !== "execute" && !segments.some((item) => item.id !== id && item.phase === "execute")) {
    throw new RangeError("O único clip em Execução não pode passar das fases de Entrada ou Saída. Mude a fase dele ou adicione outro clip em Execução.");
  }
  if (phase !== moved.phase) next[targetIndex] = { ...moved, phase };
  try {
    assertPhaseOrder(next);
  } catch {
    // Só sobra o único clip em Execução cruzando Entrada/Saída: a ação precisa de um clip de Execução.
    throw new RangeError("O único clip em Execução não pode passar das fases de Entrada ou Saída. Mude a fase dele ou adicione outro clip em Execução.");
  }
  return { next, phase, changed: phase !== moved.phase };
}

/** Fase que o segmento teria ao ser movido para `targetIndex` (indicador do arrasto); recusas viram `refused`. */
export function phaseAfterMove(segments, id, targetIndex, options = {}) {
  try {
    const { phase, changed } = reorderedWithPhase(segments, id, targetIndex, options);
    return { phase, changed, refused: null };
  } catch (error) {
    if (!(error instanceof RangeError)) throw error;
    return { phase: undefined, changed: false, refused: error.message };
  }
}

// Operação única de reordenação: arrastar, teclado e botões chamam esta função com o índice final desejado.
export function moveSequenceSegment(segments, id, targetIndex, options = {}) {
  return reorderedWithPhase(segments, id, targetIndex, options).next;
}

export function sequenceDuration(segments) {
  assertSequence(segments);
  return segments.reduce((total, segment) => total + segmentSeconds(segment), 0);
}

export function mapSequenceTime(segments, absoluteTime) {
  if (!Number.isFinite(absoluteTime)) throw new TypeError("O tempo da sequência deve ser finito.");
  const totalDuration = sequenceDuration(segments);
  const target = Math.min(Math.max(absoluteTime, 0), totalDuration);
  let start = 0;
  for (let index = 0; index < segments.length; index += 1) {
    const segment = segments[index];
    const end = start + segmentSeconds(segment);
    const isLastAtEnd = index === segments.length - 1 && target >= totalDuration;
    if (target < end || isLastAtEnd) {
      return {
        index,
        segmentId: segment.id,
        localTime: isLastAtEnd ? segmentSeconds(segment) : target - start,
        totalDuration,
      };
    }
    start = end;
  }
  throw new Error("Não foi possível localizar o tempo na sequência.");
}
