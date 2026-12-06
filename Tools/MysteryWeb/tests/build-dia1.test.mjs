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
  assert.deepEqual(data.clock, {actions: 24, wrongDeliveryCost: 3});
  assert.equal(data.possessed, 'artur');
  assert.deepEqual(data.markers, []);
});

test('ids são minúsculos e respeitam idPattern em todos os grupos', () => {
  const data = build();
  for (const group of ['characters', 'origins', 'claims', 'evidence', 'interactions', 'hypotheses', 'scenarios']) {
    for (const item of data[group]) assert.match(item.id, ID, `${group}: ${item.id}`);
  }
  assert.deepEqual(data.evidence.map(e => e.id), ['e01', 'e02', 'e03', 'e04']);
  assert.deepEqual(data.caterpillar.foundBy, ['e01']);
  assert.deepEqual(data.hypotheses.map(h => h.id), ['h-c1']);
  assert.deepEqual(data.claims.map(c => c.id), ['claim-c1', 'claim-galo-causa']);
  assert.deepEqual(data.interactions.map(i => i.id).slice(0, 4), ['i-e01', 'i-e02', 'i-e03', 'i-e04']);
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

test('via present: a interação exige a peça apresentada (responseToEvidenceId), sem mudar o pré-requisito', () => {
  const data = build();
  const byId = Object.fromEntries(data.interactions.map(i => [i.id, i]));
  assert.equal(byId['i-e02'].responseToEvidenceId, 'e01');
  assert.equal(byId['i-e01'].responseToEvidenceId, undefined);
  assert.equal(byId['i-e03'].responseToEvidenceId, undefined);
});

test('reações de Mostrar: present com condição na peça apresentada e sem efeitos', () => {
  const data = build();
  const reaction = data.interactions.find(i => i.id === 'show-e03-nuno');
  assert.equal(reaction.characterId, 'nuno');
  assert.equal(reaction.responseToEvidenceId, 'e03');
  assert.deepEqual(reaction.condition, {allEvidence: ['e03']});
  assert.deepEqual(reaction.lines.flatMap(l => (l.effects?.evidence ?? [])), []);
  assert.doesNotThrow(() => validateCase(data));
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

test('confiabilidade, sinal e afirmação falsa: depoimento falso assere o claim; refutedBy vira ids minúsculos', () => {
  const data = build();
  const e04 = data.evidence.find(e => e.id === 'e04');
  const e02 = data.evidence.find(e => e.id === 'e02');
  const e03 = data.evidence.find(e => e.id === 'e03');
  assert.equal(e04.reliability, 'belief');
  assert.deepEqual(e04.claimIds, ['claim-galo-causa']);
  assert.equal(e02.reliability, 'true');
  assert.equal(e02.signOf, undefined);
  assert.equal(e03.signOf, 'ivo');
  const claim = data.claims.find(c => c.id === 'claim-galo-causa');
  assert.equal(claim.true, false);
  assert.equal(claim.text, 'O galo causa a partida.');
  assert.deepEqual(claim.refutedBy, ['e01']);
  // A peça refutadora não se liga à falsa (senão seria sinalizada como refutada por si mesma).
  assert.deepEqual(data.evidence.find(e => e.id === 'e01').claimIds, ['claim-c1']);
  assert.equal(data.claims.find(c => c.id === 'claim-c1').true, true);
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

test('falha com mensagem clara quando falta texto de afirmação falsa', () => {
  const text = textMini();
  delete text.claims['galo-causa'];
  assert.throws(() => build(graphMini(), text), /Texto ausente para a afirmação galo-causa/);
});

test('falha quando a afirmação falsa não tem refutação', () => {
  const graph = graphMini();
  graph.claims[0].refutedBy = [];
  assert.throws(() => build(graph, textMini()), /Afirmação falsa galo-causa sem refutedBy/);
});

test('falha quando a reação apresenta pista inexistente', () => {
  const text = textMini();
  text.reactions[0].presentEvidence = 'E99';
  assert.throws(() => build(graphMini(), text), /Reação show-e03-nuno apresenta pista inexistente: E99/);
});

test('falha quando a fonte de uma pista não existe no texto', () => {
  const text = textMini();
  delete text.characters.ivo;
  assert.throws(() => build(graphMini(), text), /Fonte ivo da pista E03 não existe no texto/);
});
