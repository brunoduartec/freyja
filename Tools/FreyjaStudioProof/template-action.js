// Aplicação de "Adicionar template" a uma ação v5 (spec 129, T007). Puro: usado pela aba Ação e pela rota da API/MCP,
// para que as duas gravem a mesma coisa. Eventos da v5 guardam `clipTimeSeconds`; a UI e este módulo trabalham em
// tempo local ao segmento e convertem com action-timing-state.js.
import { clipTimeToEffective, effectiveToClipTime } from "./action-timing-state.js";

const PHASE_RANK = { enter: 0, execute: 1, exit: 2 };
const newId = () => globalThis.crypto.randomUUID();

/** Tempo local de um evento (v5: converte do tempo do clip). */
export function localTimeOf(draft, event) {
  if (!Number.isFinite(event?.clipTimeSeconds)) return event?.localTimeSeconds;
  const segment = draft.segments.find((item) => item.id === event.segmentId);
  return segment ? clipTimeToEffective(segment, event.clipTimeSeconds) : event.localTimeSeconds;
}

/** Campo de tempo a gravar no evento: `clipTimeSeconds` na v5, `localTimeSeconds` antes dela. */
export function timeFieldsFor(draft, segmentId, localTimeSeconds) {
  if (draft.schemaVersion !== 5 && draft.schemaVersion !== 6) return { localTimeSeconds };
  const segment = draft.segments.find((item) => item.id === segmentId);
  const clipTimeSeconds = segment && Number.isFinite(localTimeSeconds) ? effectiveToClipTime(segment, localTimeSeconds) : NaN;
  return { clipTimeSeconds };
}

/** Attach e detach padrão na execução (mesma iteração); mantém os que já são válidos. Muta o rascunho. */
export function normalizeActionEvents(draft) {
  if (!draft.prop) {
    draft.events = [];
    return;
  }
  const segments = draft.segments ?? [];
  if (!segments.length) return;
  const byId = new Map(segments.map((segment) => [segment.id, segment]));
  const work = segments.filter((segment) => (segment.phase ?? "execute") === "execute");
  const pool = work.length ? work : segments;
  const fallbacks = { attach: { segment: pool[0], time: 0 }, detach: { segment: pool.at(-1), time: pool.at(-1).durationSeconds } };
  draft.events = ["attach", "detach"].map((type) => {
    const current = (draft.events ?? []).find((event) => event.type === type);
    if (current && byId.has(current.segmentId)) return { ...current, propInstanceId: draft.prop.id };
    const fallback = fallbacks[type];
    const local = current && Number.isFinite(localTimeOf(draft, current))
      ? Math.min(Math.max(localTimeOf(draft, current), 0), fallback.segment.durationSeconds) : fallback.time;
    return {
      id: current?.id ?? newId(),
      propInstanceId: draft.prop.id,
      type,
      segmentId: fallback.segment.id,
      ...timeFieldsFor(draft, fallback.segment.id, local),
    };
  });
}

/** Primeiro índice em que a fase do novo segmento fica antes das fases seguintes (ordem enter, execute, exit). */
export function insertIndexForPhase(segments, phase) {
  const rank = PHASE_RANK[phase];
  const later = segments.findIndex((segment) => (PHASE_RANK[segment.phase ?? "execute"] ?? 1) > rank);
  return later < 0 ? segments.length : later;
}

/**
 * Aplica o plano de planTemplateAddition a uma cópia da ação v5. Não lê rede nem disco.
 * Lança RangeError com a mensagem para o autor quando não cabe (limite de segmentos, ação não v5).
 */
export function applyTemplateAddition(draft, plan, animation, { maxSegments }) {
  if (draft.schemaVersion !== 5 && draft.schemaVersion !== 6) throw new RangeError("A ação precisa ser v5 ou v6 para usar templates (velocidade e trecho).");
  const next = structuredClone(draft);
  next.repeat = next.repeat ?? { mode: "once", count: null, stop: null };
  for (const segment of next.segments) segment.phase = segment.phase ?? "execute";
  if (plan.clip) {
    if (next.segments.length >= maxSegments) throw new RangeError(`A ação já tem ${maxSegments} segmentos.`);
    const segment = {
      id: newId(),
      clip: { guid: animation.sourceAsset.guid, localFileId: animation.sourceAsset.localFileId },
      durationSeconds: animation.durationSeconds, playback: "once", speed: 1, clipIn: 0, clipOut: animation.durationSeconds,
      transitionIn: { kind: "cut" }, phase: plan.clip.phase, source: plan.source,
    };
    const index = insertIndexForPhase(next.segments, plan.clip.phase);
    next.segments = [...next.segments.slice(0, index), segment, ...next.segments.slice(index)];
  }
  if (plan.prop) {
    next.prop = { id: next.prop?.id ?? newId(), asset: plan.prop.asset, anchor: plan.prop.anchor, fit: plan.prop.fit, source: plan.prop.source };
    normalizeActionEvents(next);
  }
  return next;
}
