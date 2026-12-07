import test from 'node:test';
import assert from 'node:assert/strict';
import {fixture} from './fixtures.mjs';
import {validateCase} from '../src/case-loader.mjs';

test('reliability, signOf e refutedBy são opcionais e válidos quando presentes', () => {
  assert.doesNotThrow(() => validateCase(fixture()));
  const data = fixture();
  data.evidence[0].reliability = 'belief';
  data.evidence[0].signOf = 'ivo';
  data.claims[1].refutedBy = ['record'];
  assert.doesNotThrow(() => validateCase(data));
});

test('reliability aceita só os cinco tipos e só em depoimento', () => {
  for (const reliability of ['true','belief','omission','protective_lie','opinion']) {
    const data = fixture(); data.evidence[0].reliability = reliability;
    assert.doesNotThrow(() => validateCase(data), reliability);
  }
  const unknown = fixture(); unknown.evidence[0].reliability = 'mentira';
  assert.throws(() => validateCase(unknown), /Confiabilidade inválida report/);

  const onObservation = fixture(); onObservation.evidence[1].reliability = 'true';
  assert.throws(() => validateCase(onObservation), /Confiabilidade só vale para depoimento record/);
});

test('signOf precisa ser id de personagem existente', () => {
  const ghost = fixture(); ghost.evidence[0].signOf = 'ghost';
  assert.throws(() => validateCase(ghost), /Sinal de pessoa inválido report/);

  const notString = fixture(); notString.evidence[0].signOf = null;
  assert.throws(() => validateCase(notString), /Sinal de pessoa inválido report/);
});

test('refutedBy precisa ser lista de ids de evidência existentes', () => {
  const ghost = fixture(); ghost.claims[1].refutedBy = ['ghost'];
  assert.throws(() => validateCase(ghost), /Pista que refuta inválida em claim_false/);

  const notList = fixture(); notList.claims[1].refutedBy = 'record';
  assert.throws(() => validateCase(notList), /Pista que refuta inválida em claim_false/);
});
