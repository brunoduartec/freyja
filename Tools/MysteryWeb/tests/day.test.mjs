import test from 'node:test';
import assert from 'node:assert/strict';
import {fixture} from './fixtures.mjs';
import {createDay,spendAction,isSunset,canTakeCaterpillar,takeCaterpillar,deliver,resolveSunset} from '../src/day.mjs';

// Dia mínimo: 3 ações, vítimas ivo/teresa/artur, possuída teresa, lagarta achada pela evidência 'report'.
function dayData() {
  return {...fixture(), clock:{actions:3}, victims:['ivo','teresa','artur'], possessed:'teresa', caterpillar:{foundBy:['report'], location:'Celeiro'}};
}
const ok = (r) => { assert.equal(r.ok, true, r.feedback); return r.day; };

test('ações custam 1 para examine, talk, take e deliver; 0 para as demais; nunca abaixo de 0', () => {
  const data = dayData();
  let day = createDay(data, {seed: 1});
  assert.equal(day.remaining, 3);
  for (const kind of ['examine','talk','take','deliver']) {
    day = spendAction(day, kind).day;
  }
  assert.equal(day.remaining, 0);
  assert.equal(spendAction(day, 'examine').day.remaining, 0);
  for (const kind of ['notebook','dialogue','advance']) {
    assert.equal(spendAction(createDay(data), kind).day.remaining, 3, kind);
  }
  assert.equal(spendAction(createDay(data), 'talk').day.log.length, 1);
  assert.equal(isSunset(day), true);
});

test('entrega errada não encerra o dia e não dá ações extras', () => {
  const data = dayData();
  let day = ok(takeCaterpillar(data, createDay(data), ['report']));
  assert.equal(day.remaining, 2);
  const after = deliver(data, day, 'artur');
  assert.equal(after.ok, true);
  assert.equal(after.day.over, false);
  assert.equal(after.day.outcome, null);
  assert.equal(after.day.wrongDeliveries, 1);
  assert.equal(after.day.caterpillar, 'hidden');
  assert.equal(after.day.remaining, 1);
  assert.equal(isSunset(after.day), false);
});

test('entrega errada gasta wrongDeliveryCost ações no total, sem ficar abaixo de 0', () => {
  const data = {...dayData(), clock:{actions:5, wrongDeliveryCost:3}};
  const held = ok(takeCaterpillar(data, createDay(data), ['report']));
  assert.equal(held.remaining, 4);
  const after = ok(deliver(data, held, 'artur'));
  assert.equal(after.remaining, 1);
  assert.equal(after.wrongDeliveries, 1);
  assert.equal(after.over, false);
  const low = {...dayData(), clock:{actions:2, wrongDeliveryCost:10}};
  const heldLow = ok(takeCaterpillar(low, createDay(low), ['report']));
  const floored = ok(deliver(low, heldLow, 'artur'));
  assert.equal(floored.remaining, 0);
  assert.equal(isSunset(floored), true);
});

test('custo padrão da entrega errada é 1 e a entrega certa custa 1 com qualquer custo configurado', () => {
  const data = {...dayData(), clock:{actions:5, wrongDeliveryCost:4}};
  const held = ok(takeCaterpillar(data, createDay(data), ['report']));
  const cured = ok(deliver(data, held, 'teresa'));
  assert.equal(cured.remaining, 3);
  const plain = dayData();
  const heldPlain = ok(takeCaterpillar(plain, createDay(plain), ['report']));
  assert.equal(ok(deliver(plain, heldPlain, 'artur')).remaining, 1);
});

test('entrega certa cura e encerra o dia', () => {
  const data = dayData();
  const held = ok(takeCaterpillar(data, createDay(data), ['report']));
  const cured = deliver(data, held, 'teresa');
  assert.equal(cured.ok, true);
  assert.equal(cured.day.over, true);
  assert.equal(cured.day.outcome, 'cured');
  assert.equal(cured.day.wrongDeliveries, 0);
  assert.equal(isSunset(cured.day), true);
});

test('sem lagarta não entrega e não gasta ação', () => {
  const data = dayData();
  const day = createDay(data);
  const r = deliver(data, day, 'teresa');
  assert.equal(r.ok, false);
  assert.equal(r.day.remaining, 3);
  assert.equal(r.day.over, false);
  assert.ok(r.feedback.length > 0);
});

test('lagarta só é pega com pista conhecida e não pode ser pega duas vezes', () => {
  const data = dayData();
  const day = createDay(data);
  assert.equal(canTakeCaterpillar(data, []), false);
  assert.equal(takeCaterpillar(data, day, []).ok, false);
  assert.equal(canTakeCaterpillar(data, ['report']), true);
  const held = ok(takeCaterpillar(data, day, ['report']));
  assert.equal(held.caterpillar, 'held');
  assert.equal(held.remaining, 2);
  const again = takeCaterpillar(data, held, ['report']);
  assert.equal(again.ok, false);
  assert.equal(again.day.remaining, 2);
});

test('pôr do sol sorteia apenas entre vítimas vivas', () => {
  const data = dayData();
  for (let seed = 0; seed < 40; seed++) {
    const day = {...createDay(data, {seed}), dead: ['ivo','artur']};
    const r = resolveSunset(data, day);
    assert.equal(r.ok, true);
    assert.equal(r.day.victim, 'teresa');
    assert.equal(r.day.outcome, 'death');
    assert.equal(r.day.over, true);
    assert.deepEqual(r.day.dead, ['ivo','artur','teresa']);
  }
});

test('mesma semente produz a mesma vítima', () => {
  const data = dayData();
  const run = seed => resolveSunset(data, createDay(data, {seed})).day.victim;
  for (const seed of [1, 7, 42, 9001]) {
    assert.equal(run(seed), run(seed));
    assert.ok(data.victims.includes(run(seed)));
  }
  const victims = new Set(Array.from({length: 60}, (_, seed) => run(seed)));
  assert.ok(victims.size > 1, 'sementes diferentes devem variar o resultado');
});

test("sem vítima viva no pôr do sol o resultado é 'spared'", () => {
  const data = dayData();
  const day = {...createDay(data, {seed: 5}), dead: ['ivo','teresa','artur']};
  const r = resolveSunset(data, day);
  assert.equal(r.ok, true);
  assert.equal(r.day.outcome, 'spared');
  assert.equal(r.day.victim, null);
  assert.equal(r.day.over, true);
  assert.deepEqual(r.day.dead, ['ivo','teresa','artur']);
});

test('pôr do sol após cura não altera o resultado', () => {
  const data = dayData();
  const held = ok(takeCaterpillar(data, createDay(data), ['report']));
  const cured = ok(deliver(data, held, 'teresa'));
  const r = resolveSunset(data, cured);
  assert.equal(r.day.outcome, 'cured');
  assert.equal(r.day.victim, null);
});

test('entrega sem sustentação é chute; a certa cura mesmo assim e registra chute', () => {
  const data = dayData();
  const held = ok(takeCaterpillar(data, createDay(data), ['report']));
  const cured = deliver(data, held, 'teresa');
  assert.equal(cured.correct, true);
  assert.equal(cured.chute, true);
  assert.equal(cured.day.outcome, 'cured');
  assert.deepEqual(cured.day.log.at(-1), {kind: 'caterpillar', event: 'delivered', characterId: 'teresa', correct: true, chute: true});
});

test('entrega sustentada não é chute; certa e errada são marcadas em correct', () => {
  const data = {...dayData(), clock:{actions:5, wrongDeliveryCost:3}};
  const held = ok(takeCaterpillar(data, createDay(data), ['report']));
  const cured = deliver(data, held, 'teresa', {supported: true});
  assert.equal(cured.correct, true);
  assert.equal(cured.chute, false);
  assert.equal(cured.day.outcome, 'cured');

  const wrong = deliver(data, held, 'artur', {supported: true});
  assert.equal(wrong.ok, true);
  assert.equal(wrong.correct, false);
  assert.equal(wrong.chute, false);
  assert.equal(wrong.day.wrongDeliveries, 1);
  assert.equal(wrong.day.remaining, 1);
  assert.deepEqual(wrong.day.log.at(-1), {kind: 'caterpillar', event: 'delivered', characterId: 'artur', correct: false, chute: false});
});

test('entrega errada sem sustentação gasta o custo configurado e registra chute', () => {
  const data = {...dayData(), clock:{actions:5, wrongDeliveryCost:3}};
  const held = ok(takeCaterpillar(data, createDay(data), ['report']));
  const wrong = deliver(data, held, 'ivo');
  assert.equal(wrong.correct, false);
  assert.equal(wrong.chute, true);
  assert.equal(wrong.day.remaining, 1);
  assert.equal(wrong.day.caterpillar, 'hidden');
  assert.equal(wrong.day.over, false);
});

test('deliver com supported não muta os argumentos', () => {
  const data = dayData();
  const held = ok(takeCaterpillar(data, createDay(data), ['report']));
  const before = structuredClone(held);
  deliver(data, held, 'artur', {supported: true});
  deliver(data, held, 'teresa', {supported: true});
  assert.deepEqual(held, before);
});

test('funções não mutam o argumento', () => {
  const data = dayData();
  const dataBefore = structuredClone(data);
  const day = createDay(data, {seed: 3});
  const dayBefore = structuredClone(day);
  const knownEvidence = ['report'];
  const knownBefore = structuredClone(knownEvidence);

  spendAction(day, 'examine');
  takeCaterpillar(data, day, knownEvidence);
  const held = ok(takeCaterpillar(data, day, knownEvidence));
  assert.deepEqual(day, dayBefore);

  const heldBefore = structuredClone(held);
  deliver(data, held, 'artur');
  assert.deepEqual(held, heldBefore);

  resolveSunset(data, held);
  assert.deepEqual(held, heldBefore);
  assert.deepEqual(data, dataBefore);
  assert.deepEqual(knownEvidence, knownBefore);
});
