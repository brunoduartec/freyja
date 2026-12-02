// Aplicação de "Adicionar template" a uma ação v5+ (spec 129, T007; spec 119 para vários props). Puro: usado pela aba
// Ação e pela rota da API/MCP, para que as duas gravem a mesma coisa. Eventos da v5+ guardam `clipTimeSeconds`; a UI e
// este módulo trabalham em tempo local ao segmento e convertem com action-timing-state.js.
import { clipTimeToEffective, effectiveToClipTime } from "./action-timing-state.js";
import { PROP_MAX_INSTANCES } from "./action-event-state.js";

const PHASE_RANK = { enter: 0, execute: 1, exit: 2 };
const newId = () => globalThis.crypto.randomUUID();

/** Instâncias de prop do documento: `props` na v7, `prop` (uma, ou nenhuma) nas versões anteriores. */
export function propInstancesOf(draft) {
  if (!draft) return [];
  if (draft.schemaVersion >= 7) return draft.props ?? [];
  return draft.prop ? [draft.prop] : [];
}

/** Tempo local de um evento (v5: converte do tempo do clip). */
export function localTimeOf(draft, event) {
  if (!Number.isFinite(event?.clipTimeSeconds)) return event?.localTimeSeconds;
  const segment = draft.segments.find((item) => item.id === event.segmentId);
  return segment ? clipTimeToEffective(segment, event.clipTimeSeconds) : event.localTimeSeconds;
}

/** Campo de tempo a gravar no evento: `clipTimeSeconds` na v5 e posteriores, `localTimeSeconds` antes dela. */
export function timeFieldsFor(draft, segmentId, localTimeSeconds) {
  if (draft.schemaVersion < 5) return { localTimeSeconds };
  const segment = draft.segments.find((item) => item.id === segmentId);
  const clipTimeSeconds = segment && Number.isFinite(localTimeSeconds) ? effectiveToClipTime(segment, localTimeSeconds) : NaN;
  return { clipTimeSeconds };
}

// Attach no início da execução e detach no fim dela (ou da sequência, sem execução): o padrão de uma instância.
function defaultInstanceFallbacks(segments) {
  const work = segments.filter((segment) => (segment.phase ?? "execute") === "execute");
  const pool = work.length ? work : segments;
  return { attach: { segment: pool[0], time: 0 }, detach: { segment: pool.at(-1), time: pool.at(-1).durationSeconds } };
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
  const fallbacks = defaultInstanceFallbacks(segments);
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

/**
 * Eventos da v7 (spec 119): mantém todos os válidos (inclusive transfer) e completa, para cada instância, o attach e
 * o detach padrão que faltarem. Versões anteriores seguem normalizeActionEvents. Muta o rascunho.
 */
export function normalizeInstanceEvents(draft) {
  if (draft.schemaVersion < 7) {
    normalizeActionEvents(draft);
    return;
  }
  const segments = draft.segments ?? [];
  const instances = draft.props ?? [];
  const byId = new Map(segments.map((segment) => [segment.id, segment]));
  const kept = (draft.events ?? []).filter((event) => instances.some((prop) => prop.id === event.propInstanceId) && byId.has(event.segmentId));
  const fallbacks = defaultInstanceFallbacks(segments);
  const added = [];
  for (const prop of instances) {
    for (const type of ["attach", "detach"]) {
      if (kept.some((event) => event.propInstanceId === prop.id && event.type === type)) continue;
      const fallback = fallbacks[type];
      added.push({ id: newId(), propInstanceId: prop.id, type, segmentId: fallback.segment.id, ...timeFieldsFor(draft, fallback.segment.id, fallback.time) });
    }
  }
  draft.events = [...kept, ...added];
}

/** Primeiro índice em que a fase do novo segmento fica antes das fases seguintes (ordem enter, execute, exit). */
export function insertIndexForPhase(segments, phase) {
  const rank = PHASE_RANK[phase];
  const later = segments.findIndex((segment) => (PHASE_RANK[segment.phase ?? "execute"] ?? 1) > rank);
  return later < 0 ? segments.length : later;
}

/**
 * Aplica o plano de planTemplateAddition a uma cópia da ação v5+. Não lê rede nem disco.
 * Lança RangeError com a mensagem para o autor quando não cabe (limite de segmentos e de instâncias, ação não v5+).
 * Uma instância nova numa ação v5/v6 que já tem prop leva a ação à v7 (a atual permanece com o mesmo ID).
 */
export function applyTemplateAddition(draft, plan, animation, { maxSegments }) {
  if (draft.schemaVersion < 5) throw new RangeError("A ação precisa ser v5 ou mais recente para usar templates (velocidade e trecho).");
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
    const fields = { asset: plan.prop.asset, anchor: plan.prop.anchor, fit: plan.prop.fit, source: plan.prop.source };
    if (plan.instance?.replaceId) {
      const target = propInstancesOf(next).find((prop) => prop.id === plan.instance.replaceId);
      if (!target) throw new RangeError("A instância de prop a atualizar não existe mais na ação.");
      Object.assign(target, fields);
    } else if (next.schemaVersion >= 7) {
      if (next.props.length >= PROP_MAX_INSTANCES) throw new RangeError(`A ação já tem ${PROP_MAX_INSTANCES} instâncias de prop.`);
      next.props = [...next.props, { id: newId(), ...fields }];
    } else if (next.prop && plan.instance?.newInstance) {
      // Spec 119: a segunda instância leva a ação à v7; a primeira mantém ID, encaixe e eventos.
      next.props = [next.prop, { id: newId(), ...fields }];
      delete next.prop;
      next.schemaVersion = 7;
    } else {
      next.prop = { id: next.prop?.id ?? newId(), ...fields };
    }
    normalizeInstanceEvents(next);
  }
  return next;
}
