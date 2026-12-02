// Até três segmentos em v1–v3; até seis em v4 (spec 114). A adição usa o limite pedido pelo chamador.
const MAX_SEGMENTS = 3;
const MAX_LIFECYCLE_SEGMENTS = 6;

function assertSequence(segments) {
  if (!Array.isArray(segments) || segments.length < 1 || segments.length > MAX_LIFECYCLE_SEGMENTS) {
    throw new TypeError("A sequência deve conter de um a seis segmentos.");
  }
  for (const [index, segment] of segments.entries()) {
    if (!segment || typeof segment.id !== "string" || !segment.id ||
        !Number.isFinite(segment.durationSeconds) || segment.durationSeconds <= 0) {
      throw new TypeError(`Segmento ${index + 1} tem duração ou identidade inválida.`);
    }
  }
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

// Operação única de reordenação: arrastar e teclado chamam esta função com o índice final desejado.
export function moveSequenceSegment(segments, id, targetIndex) {
  if (!Array.isArray(segments)) throw new TypeError("A sequência deve ser uma lista.");
  if (!Number.isInteger(targetIndex)) throw new TypeError("O índice de destino deve ser inteiro.");
  const from = segments.findIndex((segment) => segment.id === id);
  if (from < 0) throw new RangeError("O segmento não existe.");
  if (targetIndex < 0 || targetIndex >= segments.length) throw new RangeError("O destino está fora da sequência.");
  const next = segments.slice();
  const [moved] = next.splice(from, 1);
  next.splice(targetIndex, 0, moved);
  assertPhaseOrder(next);
  return next;
}

export function sequenceDuration(segments) {
  assertSequence(segments);
  return segments.reduce((total, segment) => total + segment.durationSeconds, 0);
}

export function mapSequenceTime(segments, absoluteTime) {
  if (!Number.isFinite(absoluteTime)) throw new TypeError("O tempo da sequência deve ser finito.");
  const totalDuration = sequenceDuration(segments);
  const target = Math.min(Math.max(absoluteTime, 0), totalDuration);
  let start = 0;
  for (let index = 0; index < segments.length; index += 1) {
    const segment = segments[index];
    const end = start + segment.durationSeconds;
    const isLastAtEnd = index === segments.length - 1 && target >= totalDuration;
    if (target < end || isLastAtEnd) {
      return {
        index,
        segmentId: segment.id,
        localTime: isLastAtEnd ? segment.durationSeconds : target - start,
        totalDuration,
      };
    }
    start = end;
  }
  throw new Error("Não foi possível localizar o tempo na sequência.");
}
