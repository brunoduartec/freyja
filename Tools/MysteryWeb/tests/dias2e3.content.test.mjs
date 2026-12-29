// Dias 2 e 3: as mesmas garantias do Dia 1 (alcance, origens independentes, perda de vítima e orientação).
import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {validateCase} from '../src/case-loader.mjs';
import {buildCase} from '../scripts/build-dia1.mjs';
import {applyAction, availableActions, canAccuse, canPropose, confront, createSession, isRefuted} from '../src/investigation.mjs';
import {canTakeCaterpillar} from '../src/day.mjs';
import {activeLeads, initialKnown, openPeople} from '../src/guidance.mjs';

const read = path => JSON.parse(readFileSync(new URL(path, import.meta.url), 'utf8'));
const DAYS = [
  {n: 2, possessed: 'luana', name: 'Luana', wrong: 'sara'},
  {n: 3, possessed: 'ivo', name: 'Ivo', wrong: 'mauro'},
];

for (const {n, possessed, name, wrong} of DAYS) {
  const data = validateCase(read(`../data/case-dia${n}.json`));
  const producer = new Map(data.interactions.flatMap(i => i.lines.flatMap(l => (l.effects?.evidence ?? []).map(id => [id, i]))));
  const fresh = (state, id) => data.interactions.find(i => i.id === id).lines.some(l => (l.effects?.evidence ?? []).some(e => !state.knownEvidence.includes(e)));
  const start = () => {
    const state = createSession(data);
    state.knownEvidence.push(...initialKnown(data));
    return state;
  };
  const settle = state => {
    while (state.dialogue) state = applyAction(data, state, {type: 'advance'}).state;
    return state;
  };
  const saturate = state => {
    for (;;) {
      const next = availableActions(data, state).find(a => a.type !== 'propose' && fresh(state, a.interactionId));
      if (!next) return state;
      state = settle(applyAction(data, state, next).state);
    }
  };
  const closure = ids => {
    const out = new Set(), stack = [...ids];
    while (stack.length) {
      const id = stack.pop();
      if (out.has(id)) continue;
      out.add(id);
      stack.push(...(producer.get(id)?.condition?.allEvidence ?? []));
    }
    return new Set([...out].map(id => data.evidence.find(e => e.id === id).origin_id));
  };
  const full = saturate(start());

  test(`dia ${n}: o caso publicado sai do grafo e do texto`, () => {
    const built = buildCase(read(`../../../docs/design/grafo-pistas-dia${n}.json`), read(`../data/dia${n}-texto.json`));
    assert.deepEqual(JSON.parse(JSON.stringify(built)), read(`../data/case-dia${n}.json`));
    assert.equal(data.possessed, possessed);
  });

  test(`dia ${n}: toda pista é alcançável e toda conclusão tem dois caminhos de origens separadas`, () => {
    assert.equal(full.knownEvidence.length, data.evidence.length);
    for (const h of data.hypotheses) {
      for (const alt of h.alternatives) assert.ok(canPropose(data, full, h.id, alt.evidenceIds), `${h.id} [${alt.evidenceIds}]`);
      const origins = h.alternatives.map(a => closure(a.evidenceIds));
      assert.ok(origins.some((a, i) => origins.slice(i + 1).some(b => [...a].every(x => !b.has(x)))), `${h.id} sem par independente`);
    }
  });

  test(`dia ${n}: perder uma vítima não fecha nenhuma conclusão`, () => {
    assert.equal(data.victims.length, 3);
    for (const characterId of data.victims) {
      const state = saturate(applyAction(data, start(), {type: 'loseSource', characterId}).state);
      for (const h of data.hypotheses) assert.ok(h.alternatives.some(a => canPropose(data, state, h.id, a.evidenceIds)), `${h.id} sem ${characterId}`);
    }
  });

  test(`dia ${n}: mentiras e palpites são desmentidos e nunca sustentam uma conclusão`, () => {
    const used = new Set(data.hypotheses.flatMap(h => h.alternatives.flatMap(a => a.evidenceIds)));
    const doubtful = data.evidence.filter(e => e.reliability && e.reliability !== 'true');
    assert.equal(doubtful.length, 3);
    for (const e of doubtful) {
      assert.ok(!used.has(e.id), e.id);
      assert.ok(isRefuted(data, full, e.id), e.id);
      const claim = data.claims.find(c => c.true === false && e.claimIds.includes(c.id));
      for (const id of claim.refutedBy) assert.equal(confront(data, full, e.id, id).result, 'contradicts');
    }
  });

  test(`dia ${n}: só ${name} pode ser provado, com dois sinais de origens distintas`, () => {
    const signs = data.evidence.filter(e => e.signOf).map(e => e.id);
    assert.ok(signs.length >= 4);
    assert.ok(canAccuse(data, full, possessed, signs));
    assert.ok(!canAccuse(data, full, possessed, signs.slice(0, 1)));
    for (const person of data.characters) if (person.id !== possessed) assert.ok(!canAccuse(data, full, person.id, signs), person.id);
    assert.ok(data.characters.some(c => c.id === wrong));
  });

  test(`dia ${n}: objetivos e explicações não entregam o nome, e nenhum texto cita ids`, () => {
    for (const h of data.hypotheses.filter(h => h.id === 'h-c2')) assert.doesNotMatch(h.text, new RegExp(name));
    for (const o of data.guidance.objectives.filter(o => o.conclusion === 'C2')) assert.doesNotMatch(o.text + o.hint, new RegExp(name));
    assert.doesNotMatch(JSON.stringify([data.guidance.leads.map(l => l.text), data.guidance.objectives.map(o => o.text + o.hint)]), /\bE\d{2}\b/);
    assert.ok(openPeople(data, {knownEvidence: initialKnown(data)}).length >= 3);
  });

  test(`dia ${n}: seguir só os encaminhamentos prova a escolha com folga para um erro`, () => {
    let state = start(), spent = 0;
    const asked = new Set(), examined = new Set();
    const signs = () => data.evidence.filter(e => e.signOf === possessed && state.knownEvidence.includes(e.id)).map(e => e.id);
    while (!(canTakeCaterpillar(data, state.knownEvidence) && canAccuse(data, state, possessed, signs()))) {
      const actions = availableActions(data, state).filter(a => a.type !== 'propose');
      const leads = activeLeads(data, {knownEvidence: state.knownEvidence, askedInteractions: [...asked], examinedInteractions: [...examined], availableInteractionIds: actions.map(a => a.interactionId)});
      const chosen = leads.flatMap(lead => actions.filter(a => {
        const i = data.interactions.find(x => x.id === a.interactionId);
        return lead.target.type === 'character' ? i.characterId === lead.target.id : i.point?.label === lead.target.id;
      })).find(a => fresh(state, a.interactionId));
      assert.ok(chosen, `encaminhamentos esgotados após ${spent} ações: ${state.knownEvidence}`);
      if (chosen.type !== 'present') spent += 1;
      (chosen.type === 'examine' ? examined : asked).add(chosen.interactionId);
      state = settle(applyAction(data, state, chosen).state);
    }
    const total = spent + 2; // pegar o lagarto e entregar
    console.log(`[custo Dia ${n}] pior caso seguindo encaminhamentos: ${total} de ${data.clock.actions} ações`);
    // Um erro custa 3 ações, mais 1 para pegar o lagarto de novo.
    assert.ok(total + 4 <= data.clock.actions, `${total} ações não deixam espaço para um erro`);
  });
}
