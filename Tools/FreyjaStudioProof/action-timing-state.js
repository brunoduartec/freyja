// Tempo por segmento (spec 118, schema v5): velocidade, trecho in/out e transição de entrada.
// Função pura. Em v5, o segmento guarda `clipIn`/`clipOut` (segundos do clip) e `speed`; a duração efetiva é
// (clipOut − clipIn) / speed e é o único tempo usado pelo ciclo (action-lifecycle-state.js) e pela sequência.
// Eventos da v5 guardam `clipTimeSeconds` (tempo do clip); o tempo efetivo do evento é derivado aqui.
// Documentos v1–v4 passam sem alteração: `speed` = 1 e sem trecho, e o tempo local continua em `localTimeSeconds`.

export const SPEED_MIN = 0.25;
export const SPEED_MAX = 4;
// Um quadro a 30 fps: menor trecho aceito.
export const MIN_TRIM_SECONDS = 1 / 30;
export const TRANSITION_KINDS = ["cut", "crossfade"];

const EPS = 1e-9;

function finite(value) {
  return typeof value === "number" && Number.isFinite(value);
}

/**
 * Valida um segmento v5 isoladamente. `clipDurationSeconds` (opcional) limita `clipOut`.
 * Lança RangeError com diagnóstico em português; nunca corrige em silêncio.
 */
export function validateSegmentTiming(segment, clipDurationSeconds = null) {
  if (!finite(segment.speed) || segment.speed < SPEED_MIN - EPS || segment.speed > SPEED_MAX + EPS) {
    throw new RangeError(`Velocidade deve estar entre ${SPEED_MIN} e ${SPEED_MAX}.`);
  }
  if (!finite(segment.clipIn) || segment.clipIn < 0) throw new RangeError("Início do trecho deve ser finito e não negativo.");
  if (!finite(segment.clipOut) || segment.clipOut <= segment.clipIn) throw new RangeError("O início do trecho deve ser menor que o fim.");
  if (segment.clipOut - segment.clipIn < MIN_TRIM_SECONDS - EPS) throw new RangeError("O trecho deve ter ao menos um quadro (1/30 s).");
  if (clipDurationSeconds !== null && segment.clipOut > clipDurationSeconds + 1e-4) {
    throw new RangeError("O fim do trecho passa da duração do clip.");
  }
  const transition = segment.transitionIn ?? { kind: "cut" };
  if (!TRANSITION_KINDS.includes(transition.kind)) throw new RangeError("Transição deve ser cut ou crossfade.");
  if (transition.kind === "cut" && transition.durationSeconds !== undefined && transition.durationSeconds !== null) {
    throw new RangeError("Corte seco não aceita duração.");
  }
  if (transition.kind === "crossfade" && (!finite(transition.durationSeconds) || transition.durationSeconds <= 0)) {
    throw new RangeError("Crossfade exige duração positiva.");
  }
  return true;
}

/** Duração efetiva do segmento: tempo que ele ocupa na sequência, sem contar sobreposição de transição. */
export function effectiveDuration(segment) {
  validateSegmentTiming(segment);
  return (segment.clipOut - segment.clipIn) / segment.speed;
}

/** Tempo efetivo dentro do segmento -> tempo do clip. */
export function effectiveToClipTime(segment, effectiveSeconds) {
  if (!finite(effectiveSeconds)) throw new RangeError("O tempo efetivo deve ser finito.");
  return segment.clipIn + effectiveSeconds * segment.speed;
}

/** Tempo do clip -> tempo efetivo dentro do segmento. Fora do trecho lança erro (nunca descarta). */
export function clipTimeToEffective(segment, clipTimeSeconds) {
  if (!finite(clipTimeSeconds)) throw new RangeError("O tempo do clip deve ser finito.");
  if (clipTimeSeconds < segment.clipIn - EPS || clipTimeSeconds > segment.clipOut + EPS) {
    throw new RangeError("Evento fora do trecho do segmento: reancore ou remova o evento.");
  }
  return Math.min(Math.max((clipTimeSeconds - segment.clipIn) / segment.speed, 0), (segment.clipOut - segment.clipIn) / segment.speed);
}

/**
 * Converte um documento v5 para a forma usada pelo ciclo: `durationSeconds` efetivo em cada segmento e
 * `localTimeSeconds` efetivo em cada evento. Documentos v1–v4 voltam como estão.
 */
export function normalizeTimingDocument(document) {
  // v6 (spec 128) = v5 para clips, mais deslocamentos: um goto ocupa `previewSeconds` e não tem clip nem velocidade.
  // v7 (spec 119) = v6 com várias instâncias de prop (os eventos continuam em tempo de clip).
  if (!(document?.schemaVersion >= 5)) return document;
  const segments = document.segments.map((segment) => {
    if (segment.kind === "goto") return { ...segment, durationSeconds: segment.previewSeconds };
    validateSegmentTiming(segment);
    return { ...segment, durationSeconds: effectiveDuration(segment) };
  });
  const byId = new Map(segments.map((segment) => [segment.id, segment]));
  const events = (document.events ?? []).map((event) => {
    const segment = byId.get(event.segmentId);
    if (!segment) throw new RangeError("O segmento do evento não existe.");
    if (segment.kind === "goto") throw new RangeError("Evento só existe em segmento de clip.");
    return { ...event, localTimeSeconds: clipTimeToEffective(segment, event.clipTimeSeconds) };
  });
  return { ...document, segments, events };
}

/**
 * Layout de uma sequência com transições. `transitionIn` de um segmento k > 0 sobrepõe d segundos com o
 * segmento k−1: o início de k fica em (fim de k−1) − d. A janela de sobreposição é [início de k, início de k + d];
 * a fronteira lógica (troca de dono para eventos e indicador) é o meio dela.
 * Regra: d ≤ metade de cada um dos dois segmentos. Crossfade no primeiro segmento é recusado.
 */
export function layoutSequence(segments) {
  const starts = [];
  const windows = [];
  let cursor = 0;
  let previous = null;
  segments.forEach((segment, index) => {
    const duration = segment.durationSeconds;
    const transition = segment.transitionIn ?? { kind: "cut" };
    let overlap = 0;
    if (transition.kind === "crossfade") {
      if (index === 0) throw new RangeError("O primeiro segmento não aceita crossfade.");
      overlap = transition.durationSeconds;
      if (overlap > previous.durationSeconds / 2 + EPS || overlap > duration / 2 + EPS) {
        throw new RangeError("Crossfade maior que metade de um dos segmentos.");
      }
    }
    const start = index === 0 ? 0 : cursor - overlap;
    starts.push(start);
    if (overlap > 0) windows.push({ start, end: start + overlap, boundary: start + overlap / 2, incoming: index });
    cursor = start + duration;
    previous = segment;
  });
  return { starts, totalSeconds: cursor, windows };
}

/** Duração total descontando sobreposições de transição. */
export function sequenceTotalSeconds(segments) {
  return layoutSequence(segments).totalSeconds;
}

/** Evento dentro de uma janela de crossfade é recusado nesta versão (dono ambíguo). */
export function eventInCrossfadeWindow(layout, globalSeconds) {
  return layout.windows.some((window) => globalSeconds > window.start - EPS && globalSeconds < window.end + EPS);
}
