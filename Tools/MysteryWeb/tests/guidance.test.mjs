import test from 'node:test';
import assert from 'node:assert/strict';
import {buildCase} from '../scripts/build-dia1.mjs';
import {validateCase} from '../src/case-loader.mjs';
import {activeLeads, currentObjective, idleHint, initialKnown, openPeople} from '../src/guidance.mjs';
import {graphMini, textMini} from './fixtures-dia1.mjs';

const options = {caterpillar: {foundBy: ['E01'], location: 'galpao'}};
const guidanceText = () => ({
  objectives: [
    {id: 'obj-1', text: 'Por que Ivo parte?', hint: 'Olhe o galpão.', conclusion: 'C1'},
    {id: 'obj-2', text: 'Segundo', hint: 'Dica 2', conclusion: 'C1'},
  ],
  immediate: ['E03'],
  openAtStart: ['artur', 'ivo'],
  leads: [
    {id: 'ld-nuno', afterEvidence: 'E01', target: {type: 'character', id: 'nuno'}, text: 'Nuno viu.'},
    {id: 'ld-galpao', afterEvidence: null, target: {type: 'place', id: 'galpao'}, text: 'Veja o galpão.'},
  ],
});
const build = () => buildCase(graphMini(), {...textMini(), guidance: guidanceText()}, options);
const ctx = (extra = {}) => ({knownEvidence: [], askedInteractions: [], examinedInteractions: [], reachedHypotheses: [], actionsSinceClue: 0, ...extra});

test('build converte ids e mapeia lugar para o rótulo', () => {
  const data = build();
  assert.deepEqual(data.guidance.immediate, ['e03']);
  assert.equal(data.guidance.leads[0].afterEvidence, 'e01');
  assert.equal(data.guidance.leads[1].afterEvidence, null);
  assert.deepEqual(data.guidance.leads[1].target, {type: 'place', id: 'Galpão do cais'});
});

test('build sem guidance não adiciona a chave e é idêntico', () => {
  const data = buildCase(graphMini(), textMini(), options);
  assert.equal('guidance' in data, false);
  const again = buildCase(graphMini(), {...textMini(), guidance: undefined}, options);
  assert.equal(JSON.stringify(again), JSON.stringify(data));
});

test('objetivo atual avança quando a hipótese é alcançada', () => {
  const data = build();
  assert.equal(currentObjective(data, ctx()).id, 'obj-1');
  assert.equal(currentObjective(data, ctx({reachedHypotheses: ['h-c1']})), null);
});

test('encaminhamento ativo e inativo', () => {
  const data = build();
  assert.deepEqual(activeLeads(data, ctx()).map(l => l.id), ['ld-galpao']);
  assert.deepEqual(activeLeads(data, ctx({knownEvidence: ['e01']})).map(l => l.id), ['ld-nuno', 'ld-galpao']);
  const done = ctx({knownEvidence: ['E01'], askedInteractions: ['i-e02', 'show-e03-nuno'], examinedInteractions: ['i-e01']});
  assert.deepEqual(activeLeads(data, done), []);
});

test('dica só com actionsSinceClue >= 3', () => {
  const data = build();
  assert.equal(idleHint(data, ctx({actionsSinceClue: 2})), null);
  assert.equal(idleHint(data, ctx({actionsSinceClue: 3})), 'Olhe o galpão.');
  assert.equal(idleHint(data, ctx({actionsSinceClue: 5, reachedHypotheses: ['h-c1']})), null);
});

test('pistas imediatas e pessoas abertas', () => {
  const data = build();
  assert.deepEqual(initialKnown(data), ['e03']);
  assert.deepEqual(openPeople(data, ctx()), ['artur', 'ivo']);
  assert.deepEqual(openPeople(data, ctx({knownEvidence: ['e01']})), ['artur', 'ivo', 'nuno']);
  assert.deepEqual(openPeople(data, ctx({seenLeads: ['ld-nuno']})), ['artur', 'ivo', 'nuno']);
});

test('sem guidance, valores neutros', () => {
  const data = buildCase(graphMini(), textMini(), options);
  assert.equal(currentObjective(data, ctx()), null);
  assert.deepEqual(activeLeads(data, ctx()), []);
  assert.equal(idleHint(data, ctx({actionsSinceClue: 9})), null);
  assert.deepEqual(initialKnown(data), []);
  assert.deepEqual(openPeople(data, ctx()), data.characters.map(c => c.id));
});

test('não muta argumentos', () => {
  const data = build();
  const c = ctx({knownEvidence: ['e01']});
  const before = JSON.stringify([data, c]);
  currentObjective(data, c); activeLeads(data, c); idleHint(data, c); openPeople(data, c); initialKnown(data);
  assert.equal(JSON.stringify([data, c]), before);
});

test('loader rejeita referências inválidas', () => {
  const bad = mutate => {
    const data = build();
    mutate(data.guidance);
    return data;
  };
  assert.doesNotThrow(() => validateCase(build()));
  assert.throws(() => validateCase(bad(g => { g.objectives[0].conclusion = 'C9'; })), /conclusão inexistente/);
  assert.throws(() => validateCase(bad(g => { g.immediate = ['e99']; })), /pista inexistente/);
  assert.throws(() => validateCase(bad(g => { g.openAtStart = ['fantasma']; })), /personagem inexistente/);
  assert.throws(() => validateCase(bad(g => { g.leads[1].id = 'ld-nuno'; })), /duplicado/);
  assert.throws(() => validateCase(bad(g => { g.leads[0].afterEvidence = 'e99'; })), /pista inexistente/);
  assert.throws(() => validateCase(bad(g => { g.leads[0].target.id = 'fantasma'; })), /personagem inexistente/);
  assert.throws(() => validateCase(bad(g => { g.leads[1].target.id = 'Nenhum lugar'; })), /lugar inexistente/);
});
