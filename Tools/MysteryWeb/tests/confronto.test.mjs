import test from 'node:test';
import assert from 'node:assert/strict';
import {fixture} from './fixtures.mjs';
import {createSession, canPropose, isRefuted, confront, canAccuse} from '../src/investigation.mjs';

// Fixture com refutação: a afirmação falsa 'claim_false' é refutada pelo registro observado 'record'.
function refutingData() {
  const data = fixture();
  data.claims[1].refutedBy = ['record'];
  return data;
}
const withKnown = (data, known) => ({...createSession(data), knownEvidence: [...known]});

test('isRefuted: pista com afirmação falsa refutada por pista conhecida', () => {
  const data = refutingData();
  assert.equal(isRefuted(data, withKnown(data, ['rumor_a']), 'rumor_a'), false);
  assert.equal(isRefuted(data, withKnown(data, ['record', 'rumor_a']), 'rumor_a'), true);
  assert.equal(isRefuted(data, withKnown(data, ['record']), 'false_record'), true);
  assert.equal(isRefuted(data, withKnown(data, ['record']), 'report'), false);
  assert.equal(isRefuted(data, withKnown(data, []), 'ghost'), false);
});

test('confront: contradiz nos dois sentidos, citando a afirmação refutada', () => {
  const data = refutingData();
  const state = withKnown(data, ['record', 'rumor_a']);
  assert.deepEqual(confront(data, state, 'rumor_a', 'record'), {result: 'contradicts', claimId: 'claim_false'});
  assert.deepEqual(confront(data, state, 'record', 'rumor_a'), {result: 'contradicts', claimId: 'claim_false'});
});

test('confront: apoia quando as duas estão na mesma alternativa, em qualquer ordem', () => {
  const data = refutingData();
  const state = withKnown(data, ['report', 'record']);
  assert.deepEqual(confront(data, state, 'report', 'record'), {result: 'supports'});
  assert.deepEqual(confront(data, state, 'record', 'report'), {result: 'supports'});
});

test('confront: nada a concluir sem relação, com ids desconhecidos, iguais ou não conhecidos', () => {
  const data = refutingData();
  const state = withKnown(data, ['report', 'alternative', 'record']);
  assert.deepEqual(confront(data, state, 'report', 'alternative'), {result: 'nothing'});
  assert.deepEqual(confront(data, state, 'record', 'record'), {result: 'nothing'});
  assert.deepEqual(confront(data, state, 'record', 'ghost'), {result: 'nothing'});
  assert.deepEqual(confront(data, state, 'record', 'rumor_b'), {result: 'nothing'});
  assert.deepEqual(confront(data, withKnown(data, []), 'record', 'report'), {result: 'nothing'});
});

test('canAccuse: exige 2 sinais da pessoa de origens distintas', () => {
  const data = fixture();
  data.evidence.find(e => e.id === 'report').signOf = 'artur';
  data.evidence.find(e => e.id === 'rumor_a').signOf = 'artur';
  data.evidence.find(e => e.id === 'rumor_b').signOf = 'artur';
  const state = withKnown(data, ['report', 'rumor_a', 'rumor_b']);
  assert.equal(canAccuse(data, state, 'artur', ['report']), false);
  assert.equal(canAccuse(data, state, 'artur', ['report', 'rumor_a']), true);
  assert.equal(canAccuse(data, state, 'teresa', ['report', 'rumor_a']), false);
  assert.equal(canAccuse(data, state, 'artur', []), false);
});

test('canAccuse: origens iguais não contam como dois sinais', () => {
  const data = fixture();
  data.evidence.find(e => e.id === 'rumor_a').signOf = 'artur';
  data.evidence.find(e => e.id === 'rumor_b').signOf = 'artur';
  const state = withKnown(data, ['rumor_a', 'rumor_b']);
  assert.equal(canAccuse(data, state, 'artur', ['rumor_a', 'rumor_b']), false);
});

test('canAccuse: peça refutada não sustenta a acusação', () => {
  const data = refutingData();
  data.evidence.find(e => e.id === 'report').signOf = 'artur';
  data.evidence.find(e => e.id === 'rumor_a').signOf = 'artur';
  data.evidence.find(e => e.id === 'rumor_b').signOf = 'artur';
  const before = withKnown(data, ['report', 'rumor_a']);
  assert.equal(canAccuse(data, before, 'artur', ['report', 'rumor_a']), true);
  const after = withKnown(data, ['report', 'rumor_a', 'record']);
  assert.equal(canAccuse(data, after, 'artur', ['report', 'rumor_a']), false);
  assert.equal(canAccuse(data, after, 'artur', ['report']), false);
});

test('canAccuse: peças desconhecidas invalidam a acusação', () => {
  const data = fixture();
  data.evidence.find(e => e.id === 'report').signOf = 'artur';
  data.evidence.find(e => e.id === 'rumor_a').signOf = 'artur';
  const state = withKnown(data, ['report']);
  assert.equal(canAccuse(data, state, 'artur', ['report', 'rumor_a']), false);
  assert.equal(canAccuse(data, state, 'artur', ['report', 'ghost']), false);
});

test('canPropose rejeita alternativa com peça refutada e aceita sem refutação', () => {
  const data = fixture();
  data.hypotheses[0].alternatives = [{evidenceIds: ['report', 'false_record'], minOrigins: 2}];
  const state = withKnown(data, ['report', 'false_record']);
  assert.equal(canPropose(data, state, 'imposed', ['report', 'false_record']), true);

  data.claims[1].refutedBy = ['report'];
  assert.equal(canPropose(data, state, 'imposed', ['report', 'false_record']), false);
});
