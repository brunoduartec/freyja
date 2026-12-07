import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {validateCase} from '../src/case-loader.mjs';
import {applyAction, availableActions, canPropose, createSession, isRefuted} from '../src/investigation.mjs';
import {createDay, deliver, spendAction, takeCaterpillar} from '../src/day.mjs';

const data = validateCase(JSON.parse(readFileSync(new URL('../data/case-dia1.json', import.meta.url), 'utf8')));
const SOURCE_ACTIONS = new Set(['talk', 'examine', 'present']);
const victims = new Set(data.victims);

// Produtor de cada pista (cada pista tem exatamente um, verificado no teste de integridade abaixo).
const producerOf = new Map();
for (const interaction of data.interactions) {
  for (const line of interaction.lines) for (const id of line.effects?.evidence ?? []) producerOf.set(id, interaction);
}

function step(state, action, path) {
  const result = applyAction(data, state, action);
  assert.ok(result.ok, `Ação recusada ${JSON.stringify(action)}: ${result.feedback}`);
  path.push(action);
  return result.state;
}

function yieldsNewEvidence(state, action) {
  const interaction = data.interactions.find(i => i.id === action.interactionId);
  return (interaction?.lines ?? []).some(line => (line.effects?.evidence ?? []).some(id => !state.knownEvidence.includes(id)));
}

/**
 * Busca dirigida: aplica só ações reais (advance, talk, examine, present) até não haver mais pista nova.
 * Sem marcadores, condições só crescem com as pistas conhecidas, então o estado final contém todo conjunto alcançável.
 * O percurso é replayado com applyAction, então cada estado devolvido é de fato alcançável pela interface.
 */
function saturate(start) {
  let state = start;
  const path = [];
  for (;;) {
    if (state.dialogue) { state = step(state, {type: 'advance'}, path); continue; }
    const next = availableActions(data, state).find(a => SOURCE_ACTIONS.has(a.type) && yieldsNewEvidence(state, a));
    if (!next) return {state, path};
    state = step(state, next, path);
  }
}

// Fecho transitivo: a alternativa mais as pistas exigidas por condition.allEvidence de cada produtor.
function closure(evidenceIds) {
  const out = new Set();
  const stack = [...evidenceIds];
  while (stack.length) {
    const id = stack.pop();
    if (out.has(id)) continue;
    out.add(id);
    stack.push(...(producerOf.get(id)?.condition?.allEvidence ?? []));
  }
  return out;
}

const originsOf = ids => new Set([...ids].map(id => data.evidence.find(e => e.id === id)?.origin_id));
const disjoint = (a, b) => [...a].every(x => !b.has(x));
const reachableAlternatives = (state, h) => h.alternatives.filter(alt => canPropose(data, state, h.id, alt.evidenceIds));

const base = saturate(createSession(data));

test('pré-condição: o modelo é monótono (sem marcadores) e cada pista tem um único produtor', () => {
  const json = JSON.stringify(data.interactions);
  assert.doesNotMatch(json, /"(markers|notMarkers|anyEvidence|setMarkers|clearMarkers)"/);
  for (const evidence of data.evidence) assert.ok(producerOf.has(evidence.id), `Pista sem produtor: ${evidence.id}`);
  assert.equal(data.hypotheses.length, 7);
  assert.equal(data.evidence.length, 28);
});

test('(6) afirmações falsas: refutedBy existe, depoimento assertor fica ligado e nenhum depoimento não confiável está em conclusão', () => {
  const ids = new Set(data.evidence.map(e => e.id));
  const expected = {'claim-galo-causa': 'e26', 'claim-pai-cansado': 'e27', 'claim-visto-aceitou': 'e28'};
  const falseClaims = data.claims.filter(c => c.true === false);
  assert.deepEqual(falseClaims.map(c => c.id).sort(), Object.keys(expected).sort());
  for (const claim of falseClaims) {
    assert.ok(claim.refutedBy.length > 0, `${claim.id} sem refutação`);
    for (const id of claim.refutedBy) assert.ok(ids.has(id), `${claim.id} refutado por pista inexistente ${id}`);
    const asserter = data.evidence.find(e => e.id === expected[claim.id]);
    assert.ok(asserter.claimIds.includes(claim.id), `${expected[claim.id]} não assere ${claim.id}`);
    assert.notEqual(asserter.reliability, 'true', `${asserter.id} deveria ser não confiável`);
  }
  const inConclusions = new Set(data.hypotheses.flatMap(h => h.alternatives.flatMap(a => a.evidenceIds)));
  const unreliable = data.evidence.filter(e => e.reliability !== undefined && e.reliability !== 'true').map(e => e.id);
  assert.deepEqual(unreliable.filter(id => inConclusions.has(id)), []);
  // Peça refutadora não se sinaliza por si mesma; a falsa é sinalizada quando a refutação está conhecida.
  for (const id of ['e04', 'e16', 'e11', 'e12', 'e29']) assert.equal(isRefuted(data, base.state, id), false, `${id} sinalizada por si mesma`);
  assert.equal(isRefuted(data, base.state, 'e26'), true, 'E26 contradita por E04 após a busca');
  assert.equal(isRefuted(data, base.state, 'e28'), true, 'E28 contradita por E29 após a busca');
  assert.equal(data.claims.length, 11);
});

test('(7) E22 é via present: só abre com E23 apresentada a Caio, e o caso alcança E22 por essa rota', () => {
  const e22 = data.interactions.find(i => i.id === 'i-e22');
  assert.equal(e22.responseToEvidenceId, 'e23');
  assert.equal(e22.characterId, 'caio');
  assert.ok(base.state.knownEvidence.includes('e22'), 'E22 alcançável após a busca dirigida');
  const withoutE23 = {...base.state, knownEvidence: base.state.knownEvidence.filter(id => id !== 'e23')};
  assert.equal(canPropose(data, withoutE23, 'h-c3', ['e22', 'e23']), false);
});

test('(8) reações de Mostrar: present com a peça como condição, sem conceder pista nova', () => {
  const reactions = data.interactions.filter(i => i.id.startsWith('show-'));
  assert.deepEqual(reactions.map(i => i.id), ['show-e04-rosa', 'show-e29-nuno']);
  for (const r of reactions) {
    assert.equal(r.responseToEvidenceId, r.condition.allEvidence[0]);
    assert.deepEqual(r.lines.flatMap(l => l.effects?.evidence ?? []), []);
  }
});

test('(1) toda alternativa de toda conclusão é alcançável', () => {
  const unreachable = [];
  for (const h of data.hypotheses) {
    h.alternatives.forEach((alt, index) => {
      if (!canPropose(data, base.state, h.id, alt.evidenceIds)) unreachable.push(`${h.id}#${index} [${alt.evidenceIds.join(', ')}]`);
    });
  }
  assert.deepEqual(unreachable, []);
});

test('(2) cada conclusão tem ao menos duas alternativas alcançáveis com origens independentes', () => {
  for (const h of data.hypotheses) {
    const reachable = reachableAlternatives(base.state, h);
    assert.ok(reachable.length >= 2, `${h.id}: ${reachable.length} alternativa(s) alcançável(is)`);
    const independent = reachable.some((a, i) => reachable.slice(i + 1).some(b =>
      disjoint(originsOf(closure(a.evidenceIds)), originsOf(closure(b.evidenceIds)))));
    assert.ok(independent, `${h.id}: nenhum par de alternativas alcançáveis com origens disjuntas`);
  }
});

for (const victim of data.victims) {
  test(`(3) perda de ${victim} no início preserva ao menos uma alternativa por conclusão`, () => {
    const lost = applyAction(data, createSession(data), {type: 'loseSource', characterId: victim});
    assert.ok(lost.ok, lost.feedback);
    const {state} = saturate(lost.state);
    const blocked = data.hypotheses.filter(h => reachableAlternatives(state, h).length === 0).map(h => h.id);
    assert.deepEqual(blocked, [], `Sem alternativa alcançável após perda de ${victim}`);
  });
}

test('(4) nenhuma pista exige vítima possível como fonte e nenhuma vítima concede evidência', () => {
  assert.deepEqual(data.evidence.filter(e => victims.has(e.source?.id)).map(e => e.id), []);
  assert.deepEqual(data.interactions
    .filter(i => victims.has(i.characterId) && i.lines.some(l => (l.effects?.evidence ?? []).length))
    .map(i => i.id), []);
  assert.deepEqual(data.interactions
    .filter(i => (i.condition?.alive ?? []).some(id => victims.has(id)))
    .map(i => i.id), []);
});

test('(5) lagarta (E15 → pegar) e entrega certa cabem em 24 ações; entrega errada não encerra', () => {
  assert.equal(data.clock.actions, 24);
  const path = [];
  const state = step(createSession(data), {type: 'examine', interactionId: 'i-e15'}, path);
  let day = spendAction(createDay(data), 'examine').day;
  const took = takeCaterpillar(data, day, state.knownEvidence);
  assert.equal(took.ok, true, took.feedback);
  day = took.day;
  assert.equal(day.caterpillar, 'held');

  const cured = deliver(data, day, 'artur');
  assert.equal(cured.ok, true, cured.feedback);
  assert.equal(cured.day.over, true);
  assert.equal(cured.day.outcome, 'cured');
  const cost = data.clock.actions - cured.day.remaining;
  assert.equal(cost, 3, 'examinar + pegar + entregar');
  assert.ok(cost <= data.clock.actions, `Lagarta + entrega custam ${cost} ações, acima de ${data.clock.actions}`);

  const wrong = deliver(data, day, 'rosa');
  assert.equal(wrong.ok, true, wrong.feedback);
  assert.equal(wrong.day.over, false);
  assert.equal(wrong.day.caterpillar, 'hidden');
  assert.equal(wrong.day.wrongDeliveries, 1);
  assert.equal(data.clock.wrongDeliveryCost, 3);
  assert.equal(day.remaining - wrong.day.remaining, data.clock.wrongDeliveryCost, 'entrega errada custa wrongDeliveryCost ações');
  assert.equal(takeCaterpillar(data, wrong.day, state.knownEvidence).ok, true, 'a lagarta deve poder ser pega de novo');
});

test('registro: custo do percurso mínimo (informativo, não falha por custo)', () => {
  const path = [];
  const state = step(createSession(data), {type: 'examine', interactionId: 'i-e15'}, path);
  const held = takeCaterpillar(data, spendAction(createDay(data), 'examine').day, state.knownEvidence).day;
  const lagartaCost = data.clock.actions - held.remaining;
  const withDelivery = lagartaCost + 1;

  // Custo exato sob o modelo do caso: cada pista vem de um produtor e cada produtor custa 1 ação (examinar/conversar).
  let best = {cost: Infinity, combo: null};
  const chosen = [];
  const search = index => {
    if (index === data.hypotheses.length) {
      const union = new Set();
      for (const alt of chosen) for (const id of closure(alt.evidenceIds)) union.add(id);
      const cost = new Set([...union].map(id => producerOf.get(id).id)).size;
      if (cost < best.cost) best = {cost, combo: chosen.map(a => a.evidenceIds.join('+'))};
      return;
    }
    for (const alt of data.hypotheses[index].alternatives) {
      chosen.push(alt);
      search(index + 1);
      chosen.pop();
    }
  };
  search(0);

  console.log(`[custo Dia 1] lagarta (examinar E15 + pegar): ${lagartaCost} ações; lagarta + entrega: ${withDelivery} ações (de ${data.clock.actions}); `
    + `7 conclusões em sequência: ${best.cost} ações de investigação (alternativas ${best.combo.join(' | ')}).`);
  assert.ok(Number.isFinite(best.cost));
});
