import test from 'node:test';
import assert from 'node:assert/strict';
import {createLog, logEvent, summarizeLog, exportLog} from '../src/session-log.mjs';

const day = {outcome: 'cured', wrongDeliveries: 2, remaining: 7, victim: null};

test('createLog cria registro versionado sem campos extras', () => {
  assert.deepEqual(createLog({caseId: 'dia1', seed: 4}), {version: 1, caseId: 'dia1', seed: 4, events: []});
});

test('chaves não permitidas do payload são descartadas', () => {
  const log = logEvent(createLog({caseId: 'dia1', seed: 1}), 'talk', {
    characterId: 'ivo', userAgent: 'Mozilla', email: 'a@b.c', timestamp: 123, remaining: 5,
  });
  assert.deepEqual(log.events[0], {n: 1, type: 'talk', characterId: 'ivo', remaining: 5});
});

test('tipo desconhecido lança erro', () => {
  assert.throws(() => logEvent(createLog({}), 'hack'), /Tipo de evento desconhecido: hack/);
});

test('logEvent não muta o log original', () => {
  const log = createLog({caseId: 'dia1', seed: 1});
  const next = logEvent(log, 'examine', {evidenceId: 'e01'});
  assert.deepEqual(log.events, []);
  assert.equal(next.events.length, 1);
  assert.notEqual(next, log);
  assert.notEqual(next.events, log.events);
});

test('numeração de eventos segue a ordem de inserção', () => {
  let log = createLog({caseId: 'dia1', seed: 1});
  for (const type of ['start', 'examine', 'close']) log = logEvent(log, type);
  assert.deepEqual(log.events.map(e => e.n), [1, 2, 3]);
});

test('summarizeLog resume o desfecho e conta evidências e eventos', () => {
  let log = createLog({caseId: 'dia1', seed: 9});
  log = logEvent(log, 'start');
  assert.deepEqual(summarizeLog(log, day, ['e01', 'e02']), {
    caseId: 'dia1', seed: 9, outcome: 'cured', wrongDeliveries: 2, remaining: 7,
    victim: null, evidenceCount: 2, events: 1,
  });
});

test('export contém apenas version, caseId, seed, summary e events', () => {
  let log = createLog({caseId: 'dia1', seed: 3});
  log = logEvent(log, 'deliver', {characterId: 'artur', correct: false, cost: 2});
  const parsed = JSON.parse(exportLog(log, day, ['e01']));
  assert.deepEqual(Object.keys(parsed), ['version', 'caseId', 'seed', 'summary', 'clues', 'leads', 'events']);
  assert.deepEqual(Object.keys(parsed.summary), [
    'caseId', 'seed', 'outcome', 'wrongDeliveries', 'remaining', 'victim', 'evidenceCount', 'events',
  ]);
  assert.deepEqual(Object.keys(parsed.events[0]), ['n', 'type', 'characterId', 'correct', 'cost']);
});

test('nenhum valor de string do export contém @', () => {
  let log = createLog({caseId: 'dia1', seed: 3});
  for (const type of ['start', 'talk', 'present', 'deliver', 'sunset']) {
    log = logEvent(log, type, {characterId: 'ivo', result: 'ok', interactionId: 'i-e01', tab: 'notas'});
  }
  const text = exportLog(log, day, ['e01']);
  const strings = [];
  JSON.parse(text, (key, value) => { if (typeof value === 'string') strings.push(value); return value; });
  assert.ok(strings.length > 0);
  for (const value of strings) assert.equal(value.includes('@'), false, value);
});

import test2 from 'node:test';
import assert2 from 'node:assert/strict';
import { createLog as cl, exportLog as el } from '../src/session-log.mjs';
test2('exportLog lista pistas obtidas com a ação', () => {
  const out = JSON.parse(el(cl({caseId: 'c', seed: 1}), {outcome: null, wrongDeliveries: 0, remaining: 20, victim: null}, ['e01','e02'], {e01: 1}));
  assert2.deepEqual(out.clues, [{evidenceId: 'e01', atAction: 1}, {evidenceId: 'e02', atAction: null}]);
});

test('eventos lead e clue aceitam leadId e state; export resume encaminhamentos', () => {
  let log = createLog({caseId: 'dia1', seed: 3});
  log = logEvent(log, 'clue', {evidenceId: 'e02', remaining: 14, nome: 'x'});
  log = logEvent(log, 'lead', {leadId: 'L1', state: 'shown'});
  log = logEvent(log, 'lead', {leadId: 'L2', state: 'shown'});
  log = logEvent(log, 'lead', {leadId: 'L1', state: 'followed', texto: 'livre'});
  assert.deepEqual(log.events[3], {n: 4, type: 'lead', leadId: 'L1', state: 'followed'});
  assert.equal('nome' in log.events[0], false);
  const out = JSON.parse(exportLog(log, day, ['e02'], {e02: 0}));
  assert.deepEqual(out.leads, {shown: ['L1', 'L2'], followed: ['L1'], ignored: ['L2']});
  assert.deepEqual(out.clues, [{evidenceId: 'e02', atAction: 0}]);
});
