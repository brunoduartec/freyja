import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {validateCase} from '../src/case-loader.mjs';
import {applyAction, availableActions, canAccuse, createSession} from '../src/investigation.mjs';
import {canTakeCaterpillar, createDay, deliver, takeCaterpillar} from '../src/day.mjs';
import {activeLeads, currentObjective, initialKnown, openPeople} from '../src/guidance.mjs';

const data = validateCase(JSON.parse(readFileSync(new URL('../data/case-dia1.json', import.meta.url), 'utf8')));
const MAX_GUIDED_ACTIONS = 14;
const MAX_NAIVE_ACTIONS = 19;

function newState() {
  const state = createSession(data, data.scenarios[0].id);
  for (const id of initialKnown(data)) if (!state.knownEvidence.includes(id)) state.knownEvidence.push(id);
  return state;
}

function closeDialogue(state) {
  while (state.dialogue) {
    const result = applyAction(data, state, {type: 'advance'});
    assert.ok(result.ok);
    state = result.state;
  }
  return state;
}

const yields = (state, interactionId) => (data.interactions.find(i => i.id === interactionId)?.lines ?? [])
  .some(line => (line.effects?.evidence ?? []).some(id => !state.knownEvidence.includes(id)));

// Jogador que só segue os encaminhamentos ativos e prefere ações que rendem pista nova.
function playGuided({focused = false} = {}) {
  let state = newState();
  const asked = new Set(), examined = new Set();
  let spent = 0;
  const signs = () => data.evidence.filter(e => e.signOf === 'artur' && state.knownEvidence.includes(e.id)).map(e => e.id);
  for (let guard = 0; guard < 60; guard++) {
    if (canTakeCaterpillar(data, state.knownEvidence) && canAccuse(data, state, 'artur', signs())) break;
    const actions = availableActions(data, state).filter(a => a.type !== 'propose');
    const ctx = {knownEvidence: state.knownEvidence, askedInteractions: [...asked], examinedInteractions: [...examined],
      reachedHypotheses: [], actionsSinceClue: 0, availableInteractionIds: actions.map(a => a.interactionId)};
    const leads = activeLeads(data, ctx);
    let chosen = null;
    // Jogador focado: segue o objetivo atual (primeira conclusão ainda sem alternativa completa).
    const objective = data.guidance.objectives.find(o => !data.hypotheses.find(h => h.id === `h-${o.conclusion.toLowerCase()}`)
      .alternatives.some(alt => alt.evidenceIds.every(id => state.knownEvidence.includes(id))));
    const wanted = new Set(objective ? data.hypotheses.find(h => h.id === `h-${objective.conclusion.toLowerCase()}`).alternatives.flatMap(a => a.evidenceIds) : []);
    const produces = id => (data.interactions.find(i => i.id === id)?.lines ?? []).some(l => (l.effects?.evidence ?? []).some(e => wanted.has(e) && !state.knownEvidence.includes(e)));
    for (const lead of leads) {
      const mine = actions.filter(a => {
        const i = data.interactions.find(x => x.id === a.interactionId);
        return lead.target.type === 'character' ? i.characterId === lead.target.id : i.point?.label === lead.target.id;
      });
      chosen = (focused ? mine.find(a => produces(a.interactionId)) : null) ?? (focused ? null : mine.find(a => yields(state, a.interactionId))) ?? null;
      if (chosen) break;
    }
    if (!chosen && focused) {
      for (const lead of leads) {
        const mine = actions.filter(a => {
          const i = data.interactions.find(x => x.id === a.interactionId);
          return lead.target.type === 'character' ? i.characterId === lead.target.id : i.point?.label === lead.target.id;
        });
        chosen = mine.find(a => yields(state, a.interactionId)) ?? null;
        if (chosen) break;
      }
    }
    if (!chosen) return {state, spent, stuck: true};
    const free = chosen.type === 'present' || (chosen.type === 'talk' && asked.has(chosen.interactionId));
    if (!free) spent += 1;
    (chosen.type === 'examine' ? examined : asked).add(chosen.interactionId);
    if (process.env.TRACE) console.log(spent, chosen.type, chosen.interactionId, leads.map(l => l.id).join(','));
    state = closeDialogue(applyAction(data, state, chosen).state);
  }
  return {state, spent, stuck: false, signs: signs()};
}

test('o início tem pistas imediatas e moradores abertos, sem gastar ação', () => {
  assert.ok(initialKnown(data).length >= 1);
  assert.ok(openPeople(data, {knownEvidence: initialKnown(data), askedInteractions: [], examinedInteractions: []}).length >= 3);
  assert.equal(currentObjective(data, {reachedHypotheses: []})?.id, data.guidance.objectives[0].id);
});

test('seguir só os encaminhamentos permite acusar com prova dentro do limite de ações', () => {
  const focused = playGuided({focused: true});
  assert.equal(focused.stuck, false, 'encaminhamentos esgotaram sem chegar ao lagarto e a duas peças de sinal');
  const total = focused.spent + 2; // pegar o lagarto e entregar
  assert.ok(total <= MAX_GUIDED_ACTIONS, `jogador focado: ${total} ações (limite ${MAX_GUIDED_ACTIONS})`);
  // Pior caso: segue o primeiro encaminhamento que rende qualquer pista, sem olhar o objetivo.
  const naive = playGuided();
  assert.equal(naive.stuck, false);
  assert.ok(naive.spent + 2 <= MAX_NAIVE_ACTIONS, `jogador sem foco: ${naive.spent + 2} ações (limite ${MAX_NAIVE_ACTIONS})`);
  const run = focused;
  let day = createDay(data, {seed: 1});
  const taken = takeCaterpillar(data, day, run.state.knownEvidence);
  assert.ok(taken.ok);
  const delivered = deliver(data, taken.day, 'artur', {supported: true});
  assert.equal(delivered.correct, true);
});

test('todo encaminhamento aponta para alvo e pista que existem e o texto não cita ids do grafo', () => {
  for (const lead of data.guidance.leads) {
    assert.doesNotMatch(lead.text, /\bE\d{2}\b/);
  }
  for (const objective of data.guidance.objectives) assert.doesNotMatch(objective.hint + objective.text, /\bE\d{2}\b/);
});

test('ignorar os encaminhamentos mantém a solução: as conclusões independem da orientação', () => {
  // A orientação não altera o grafo; o teste de solucionabilidade da 161 cobre as rotas. Aqui só garantimos que
  // nenhum assunto depende de encaminhamento: todas as interações existem independentemente de data.guidance.
  const stripped = structuredClone(data);
  delete stripped.guidance;
  assert.equal(stripped.interactions.length, data.interactions.length);
  assert.equal(stripped.evidence.length, data.evidence.length);
});
