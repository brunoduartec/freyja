import test from 'node:test';
import assert from 'node:assert/strict';
import {buildCase} from '../scripts/build-dia1.mjs';
import {validateCase} from '../src/case-loader.mjs';
import {graphMini, textMini} from './fixtures-dia1.mjs';

// A lagarta do teste aponta para E01 (o grafo real usa E13-E15, que o caso mínimo não tem).
const options = {caterpillar: {foundBy: ['E01'], location: 'galpao'}};
const build = (graph = graphMini(), text = textMini()) => buildCase(graph, text, options);
const ID = /^[a-z][a-z0-9_-]*$/;

test('constrói caso day válido pelo validateCase', () => {
  const data = build();
  assert.doesNotThrow(() => validateCase(data));
  assert.equal(data.profile, 'day');
  assert.equal(data.version, 1);
  assert.deepEqual(data.clock, {actions: 24, wrongDeliveryCost: 1});
  assert.equal(data.possessed, 'artur');
  assert.deepEqual(data.markers, []);
});

test('ids são minúsculos e respeitam idPattern em todos os grupos', () => {
  const data = build();
  for (const group of ['characters', 'origins', 'claims', 'evidence', 'interactions', 'hypotheses', 'scenarios']) {
    for (const item of data[group]) assert.match(item.id, ID, `${group}: ${item.id}`);
  }
  assert.deepEqual(data.evidence.map(e => e.id), ['e01', 'e02', 'e03']);
  assert.deepEqual(data.caterpillar.foundBy, ['e01']);
  assert.deepEqual(data.hypotheses.map(h => h.id), ['h-c1']);
  assert.deepEqual(data.claims.map(c => c.id), ['claim-c1']);
  assert.deepEqual(data.interactions.map(i => i.id).slice(0, 3), ['i-e01', 'i-e02', 'i-e03']);
});

test('condição de interação vem de requires', () => {
  const data = build();
  const byId = Object.fromEntries(data.interactions.map(i => [i.id, i]));
  assert.deepEqual(byId['i-e02'].condition, {allEvidence: ['e01']});
  assert.deepEqual(byId['i-e01'].condition, {allEvidence: []});
});

test('acesso: lugar vira ponto com label, pessoa vira characterId, e o efeito fica na última fala', () => {
  const data = build();
  const byId = Object.fromEntries(data.interactions.map(i => [i.id, i]));
  assert.deepEqual(byId['i-e01'].point, {x: .45, y: .85, label: 'Galpão do cais'});
  assert.equal(byId['i-e01'].characterId, undefined);
  assert.equal(byId['i-e03'].characterId, 'ivo');
  assert.equal(byId['i-e03'].point, undefined);
  assert.equal(byId['i-e02'].characterId, 'nuno');
  assert.deepEqual(byId['i-e02'].lines[0].effects, undefined);
  assert.deepEqual(byId['i-e02'].lines[1].effects, {evidence: ['e02']});
});

test('minOrigins conta origens distintas dentro de cada alternativa', () => {
  const data = build();
  const [first, second] = data.hypotheses[0].alternatives;
  assert.deepEqual(first, {evidenceIds: ['e01', 'e02'], minOrigins: 2});
  assert.deepEqual(second, {evidenceIds: ['e03'], minOrigins: 1});
});

test('fonte e afirmação das pistas seguem o grafo e o texto', () => {
  const data = build();
  const e01 = data.evidence.find(e => e.id === 'e01');
  const e03 = data.evidence.find(e => e.id === 'e03');
  assert.deepEqual(e01.source, {kind: 'place', id: 'galpao', label: 'Galpão do cais'});
  assert.deepEqual(e03.source, {kind: 'person', id: 'ivo', label: 'Ivo'});
  assert.deepEqual(e03.claimIds, ['claim-c1']);
  assert.equal(e03.nature, 'observation');
});

test('falha com mensagem clara quando falta texto de pista', () => {
  const text = textMini();
  delete text.evidence.E02;
  assert.throws(() => build(graphMini(), text), /Texto ausente para a pista E02/);
});

test('falha com mensagem clara quando falta texto de conclusão', () => {
  const text = textMini();
  delete text.conclusions.C1;
  assert.throws(() => build(graphMini(), text), /Texto ausente para a conclusão C1/);
});

test('falha quando a fonte de uma pista não existe no texto', () => {
  const text = textMini();
  delete text.characters.ivo;
  assert.throws(() => build(graphMini(), text), /Fonte ivo da pista E03 não existe no texto/);
});
