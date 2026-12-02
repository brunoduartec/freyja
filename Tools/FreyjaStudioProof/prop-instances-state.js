// Instâncias de prop da aba Ação (spec 119, UI). Puro: sem DOM. A aba Ação monta a lista e chama estas funções.
// Regra de gravação: uma instância usa `prop` (v5, ou v6 com deslocamento); duas ou três usam `props` (v7).
import { hasGoto } from "./action-goto.js";
import { PROP_MAX_INSTANCES } from "./action-event-state.js";
import { localTimeOf, propInstancesOf } from "./template-action.js";

export { propInstancesOf };

/** Nome do lado da mão para a lista ("Direita" / "Esquerda"). */
export function handLabel(semanticId) {
  return semanticId === "LeftHand" ? "Esquerda" : "Direita";
}

/**
 * Grava a lista de instâncias no rascunho (muta). 2+ instâncias viram v7 com `props`; 0–1 voltam a `prop` na v5,
 * ou na v6 quando a ação ainda tem deslocamento. Eventos de instâncias removidas saem do rascunho.
 */
export function setPropInstances(draft, instances) {
  if (instances.length > PROP_MAX_INSTANCES) throw new RangeError(`A ação aceita até ${PROP_MAX_INSTANCES} instâncias de prop.`);
  const kept = new Set(instances.map((instance) => instance.id));
  draft.events = (draft.events ?? []).filter((event) => kept.has(event.propInstanceId));
  if (instances.length >= 2) {
    draft.schemaVersion = 7;
    delete draft.prop;
    draft.props = instances;
    return draft;
  }
  delete draft.props;
  draft.prop = instances[0] ?? null;
  if (draft.schemaVersion === 6 || draft.schemaVersion === 7) draft.schemaVersion = hasGoto(draft.segments ?? []) ? 6 : 5;
  if (!instances.length) draft.events = [];
  return draft;
}

/** Adicionar uma instância precisa de vaga (até três) e não pode repetir a mão de outra instância no mesmo instante. */
export function canAddInstance(draft) {
  return propInstancesOf(draft).length < PROP_MAX_INSTANCES;
}

/** Confirmação inline: uma segunda instância numa ação v5/v6 com prop leva a ação à v7. */
export function needsV7Upgrade(draft, plan) {
  return plan?.ok === true && plan.instance?.newInstance === true &&
    (draft?.schemaVersion === 5 || draft?.schemaVersion === 6) && Boolean(draft.prop);
}

/** Texto curto dos eventos de uma instância: anexa, transfere e solta, em tempo local ao segmento (s). */
export function instanceEventsSummary(draft, instance) {
  const events = (draft?.events ?? []).filter((event) => event.propInstanceId === instance.id);
  const at = (event) => {
    const segment = (draft.segments ?? []).findIndex((item) => item.id === event.segmentId);
    const time = localTimeOf(draft, event);
    return `${segment + 1} · ${Number(time).toFixed(3)} s`;
  };
  const segmentIndex = (event) => (draft.segments ?? []).findIndex((item) => item.id === event.segmentId);
  const typeOrder = { attach: 0, transfer: 1, detach: 2 };
  const ordered = events.slice().sort((a, b) => segmentIndex(a) - segmentIndex(b)
    || localTimeOf(draft, a) - localTimeOf(draft, b) || typeOrder[a.type] - typeOrder[b.type]);
  const parts = [];
  for (const event of ordered) {
    if (event.type === "attach") parts.push(`anexa no segmento ${at(event)}`);
    else if (event.type === "detach") parts.push(`solta no segmento ${at(event)}`);
    else if (event.type === "transfer") parts.push(`passa à mão ${handLabel(event.toAnchor?.semanticId)} no segmento ${at(event)}`);
  }
  return parts.length ? parts.join(" · ") : "Sem eventos";
}

/** Lista de instâncias prontas para a UI: ordem, mão e origem; não lê template nem disco. */
export function describeInstances(draft) {
  return propInstancesOf(draft).map((instance, index) => ({
    id: instance.id,
    index,
    hand: handLabel(instance.anchor?.semanticId),
    templateId: instance.source?.templateId ?? null,
    revision: instance.source?.revision ?? null,
    summary: instanceEventsSummary(draft, instance),
  }));
}
