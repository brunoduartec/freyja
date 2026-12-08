// Orientação ao jogador (spec 162). Funções puras: sem DOM, sem mutar argumentos.
// ctx = {knownEvidence, askedInteractions, examinedInteractions, reachedHypotheses, actionsSinceClue, seenLeads?}
//
// Convenções do caso gerado por scripts/build-dia1.mjs:
// - conclusão Cn do grafo vira a hipótese `h-cn` (minúscula); objective.conclusion = "Cn" -> `h-cn`.
// - ids de pistas são minúsculos (e03); comparamos em minúsculas.
// - lugar não tem id próprio no caso: é o `point.label` das interações de exploração;
//   target {type:'place', id} usa esse rótulo.
// - pessoa: interações com `characterId`.

const low = value => String(value).toLowerCase();
const list = value => value ?? [];

export const hypothesisIdFor = conclusion => `h-${low(conclusion)}`;

export function currentObjective(data, ctx) {
  const reached = new Set(list(ctx?.reachedHypotheses));
  return list(data?.guidance?.objectives).find(o => !reached.has(hypothesisIdFor(o.conclusion))) ?? null;
}

function hasNew(data, ctx, target) {
  // ctx.availableInteractionIds (opcional): só conta interação disponível agora (condições atendidas).
  const available = ctx.availableInteractionIds ? new Set(list(ctx.availableInteractionIds)) : null;
  const interactions = list(data.interactions).filter(i => !available || available.has(i.id));
  if (target?.type === 'character') {
    const asked = new Set(list(ctx.askedInteractions));
    return interactions.some(i => i.characterId === target.id && !asked.has(i.id));
  }
  if (target?.type === 'place') {
    const examined = new Set(list(ctx.examinedInteractions));
    return interactions.some(i => i.point?.label === target.id && !examined.has(i.id));
  }
  return false;
}

export function activeLeads(data, ctx) {
  const known = new Set(list(ctx?.knownEvidence).map(low));
  return list(data?.guidance?.leads).filter(lead => (
    (lead.afterEvidence == null || known.has(low(lead.afterEvidence))) && hasNew(data, ctx ?? {}, lead.target)
  ));
}

export function idleHint(data, ctx) {
  if (!(ctx?.actionsSinceClue >= 3)) return null;
  return currentObjective(data, ctx)?.hint ?? null;
}

export function initialKnown(data) {
  return list(data?.guidance?.immediate).map(low);
}

export function openPeople(data, ctx) {
  const guidance = data?.guidance;
  if (!guidance) return list(data?.characters).map(c => c.id);
  const open = new Set(list(guidance.openAtStart));
  const seen = new Set(list(ctx?.seenLeads));
  for (const lead of activeLeads(data, ctx ?? {})) if (lead.target?.type === 'character') open.add(lead.target.id);
  for (const lead of list(guidance.leads)) {
    if (seen.has(lead.id) && lead.target?.type === 'character') open.add(lead.target.id);
  }
  return [...open];
}
