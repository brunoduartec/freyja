// Roda sobre a pasta montada (scripts/montar.sh): node --test Tools/Web3D/tests/*.test.mjs
import test from 'node:test';
import assert from 'node:assert/strict';
import { readFile, access } from 'node:fs/promises';
import { execFileSync } from 'node:child_process';
import { mkdtempSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { fileURLToPath } from 'node:url';
import { join } from 'node:path';

const root = fileURLToPath(new URL('..', import.meta.url));
const site = mkdtempSync(join(tmpdir(), 'web3d-'));
execFileSync('bash', [join(root, 'scripts/montar.sh'), site]);
const { Game } = await import(join(site, 'src/game.mjs'));
const { POOL, suspectOf } = await import(join(site, 'src/suspects.mjs'));
const { dress } = await import(join(site, 'src/drama.mjs'));
const L = await import(join(site, 'src/layout.mjs'));
const raw = await Promise.all([1, 2, 3].map(async n => JSON.parse(await readFile(join(site, `data/case-dia${n}.json`), 'utf8'))));
const cases = [...POOL.map((_, seed) => dress(raw[0], 1, {}, seed)), dress(raw[1], 2), dress(raw[2], 3)];

// Do cais, por passos de meio metro, dá para chegar a quê?
function reach() {
  const seen = new Set(['12,60']), queue = [[12, 60]];
  while (queue.length) {
    const [i, j] = queue.pop();
    for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
      const key = `${i + a},${j + b}`;
      if (seen.has(key) || !L.walkable((i + a) / 2, (j + b) / 2)) continue;
      seen.add(key); queue.push([i + a, j + b]);
    }
  }
  return (x, z, d) => [...seen].some(k => { const [i, j] = k.split(',').map(Number); return Math.hypot(i / 2 - x, j / 2 - z) < d; });
}
const reachable = reach();

cases.forEach((data, index) => {
  const n = Math.max(1, index - 2), tag = n === 1 ? `1 (${data.possessed})` : n;
  test(`dia ${tag}: todo lugar, morador e lagarto fica ao alcance de Nilo`, async () => {
    for (const label of new Set(data.interactions.filter(i => i.point).map(i => i.point.label))) {
      assert.ok(L.PLACES[label], `lugar sem posição: ${label}`);
      assert.ok(reachable(...L.PLACES[label], 1.2), `lugar isolado: ${label}`);
    }
    for (const [id, [x, z]] of Object.entries(L.postings(data, n))) {
      assert.ok(reachable(x, z, 1), `morador isolado: ${id}`);
      await access(join(site, `models/${id}.json`));
    }
    assert.ok(reachable(...L.PLACES[L.LIZARD[data.caterpillar.location]], 1.2));
  });

  test(`dia ${tag}: explorar tudo leva ao lagarto e à cura sustentada`, () => {
    const game = new Game(data, { seed: 7 });
    game.day.remaining = 200;
    const targets = [...data.characters.map(c => ({ type: 'character', id: c.id })), ...Object.keys(L.PLACES).map(id => ({ type: 'place', id }))];
    for (let round = 0; round < 6; round++) for (const target of targets) for (const topic of game.topics(target)) {
      if (topic.done) continue;
      assert.ok(game.begin(topic.id));
      while (game.next());
    }
    assert.ok(game.lizardOut());
    assert.ok(game.catchLizard());
    const signs = game.clues().filter(e => e.signOf === data.possessed && !game.refuted(e.id)).map(e => e.id);
    assert.ok(game.supported(data.possessed, signs));
    assert.ok(game.give(data.possessed, signs).correct);
    assert.equal(game.settle().outcome, 'cured');
    assert.equal(game.settle(), null);
  });

  test(`dia ${tag}: errar custa luz, solta o lagarto, e o pôr do sol leva alguém`, () => {
    const game = new Game(data, { seed: 7 });
    const known = data.caterpillar.foundBy[0];
    game.state.knownEvidence.push(known);
    assert.ok(game.catchLizard());
    const before = game.day.remaining;
    const wrong = data.characters.find(c => c.id !== data.possessed).id;
    const result = game.give(wrong, []);
    assert.equal(result.correct, false);
    assert.equal(before - game.day.remaining, data.clock.wrongDeliveryCost);
    assert.ok(game.lizardOut());
    const copy = new Game(data, { saved: JSON.parse(JSON.stringify(game.save())) });
    assert.equal(copy.day.remaining, game.day.remaining);
    assert.equal(copy.objective().text, game.objective().text);
    copy.day.remaining = 0;
    assert.ok(copy.turned);
    assert.equal(copy.settle().victim, copy.doomed());
    assert.ok(data.victims.includes(copy.doomed()));
  });

  test(`dia ${tag}: a possessão cresce, e olhar de perto só acusa quem mudou`, () => {
    const game = new Game(data, { seed: 7 });
    const closeUp = id => game.topics({ type: 'character', id }).find(t => t.title === 'Olhar de perto');
    assert.equal(game.sign(), 0);
    assert.equal(closeUp(data.possessed), undefined);
    game.day.remaining = Math.floor(data.clock.actions * .6);
    assert.equal(game.sign(), 1);
    assert.equal(game.sign(), 0);
    for (const c of data.characters) {
      const before = game.day.remaining, known = game.clues().length;
      assert.ok(game.begin(closeUp(c.id).id));
      while (game.next());
      assert.equal(before - game.day.remaining, 1);
      assert.equal(game.clues().length - known, c.id === data.possessed ? 1 : 0, c.id);
      game.day.remaining = before;
    }
    assert.equal(game.evidence('d-perto').signOf, data.possessed);
    game.day.remaining = 2;
    assert.equal(game.sign(), 2);
  });

  test(`dia ${tag}: perguntar por que a vila não age é de graça`, () => {
    const game = new Game(data, { seed: 7 });
    const free = data.interactions.filter(i => i.free);
    assert.ok(free.length > 1);
    for (const i of free) { assert.ok(game.begin(i.id)); while (game.next()); }
    assert.equal(game.spent, 0);
    if (n === 1) assert.ok(game.clues().some(e => e.id === 'e24'));
  });
});

test('a coisa prefere quem falou com Nilo, e a morte de ontem muda as falas de hoje', () => {
  for (let seed = 0; seed < 9; seed++) {
    const game = new Game(cases[0], { seed });
    game.begin('talk-marina');
    while (game.next());
    assert.equal(game.doomed(), 'marina');
  }
  const past = { 1: { outcome: 'death', name: 'Marina' }, 2: { outcome: 'death', name: 'Clara' } };
  const two = dress(raw[1], 2, past), three = dress(raw[2], 3, past);
  assert.match(two.introduction, /matou Marina/);
  assert.match(three.introduction, /matou Clara/);
  for (const [data, ids] of [[two, ['e16', 'e17']], [three, ['e13', 'e14']]]) for (const id of ids) {
    const givers = data.interactions.filter(i => i.lines.some(l => l.effects?.evidence?.includes(id)));
    assert.equal(givers.length, 1);
    assert.doesNotMatch(JSON.stringify([givers, data.evidence.find(e => e.id === id)]), /pôs aquele bicho|voltou a ouvir|senti aquele bicho/);
  }
  assert.match(cases[4].introduction, /Artur voltou a si/);
});

test('dia 1: qualquer um dos quatro pode ser o culpado, e só ele se sustenta', () => {
  const menus = cases.slice(0, 4).map(data => data.interactions.map(i => `${i.characterId ?? i.point.label}: ${i.title}`).sort());
  for (const menu of menus) assert.deepEqual(menu, menus[0], 'o menu não pode entregar o culpado');
  assert.deepEqual(cases.slice(0, 4).map(d => d.possessed), POOL);
  for (const data of cases.slice(0, 4)) {
    const all = data.evidence.map(e => e.id), game = new Game(data, { seed: 1 });
    for (const id of POOL) {
      const signs = data.evidence.filter(e => e.signOf === id).map(e => e.id), guilty = id === data.possessed;
      assert.equal(signs.length, guilty ? 5 : 1, `${id} com ${data.possessed} possuído`);
      game.state.knownEvidence = [...signs];
      assert.equal(game.refuted(signs[0]), false);
      assert.equal(game.supported(id, signs), guilty);
      game.state.knownEvidence = all;
      if (!guilty) assert.ok(game.refuted(signs[0]), `a estranheza de ${id} fica sem explicação`);
    }
    assert.doesNotMatch(JSON.stringify(data.interactions), /undefined/);
  }
});

test('os dias 2 e 3 contam quem foi o culpado do dia 1', () => {
  for (const who of POOL) for (const outcome of ['cured', 'death']) {
    const past = { 1: { who, outcome, name: outcome === 'death' ? 'Marina Costa' : null } };
    const name = who[0].toUpperCase() + who.slice(1), two = dress(raw[1], 2, past), three = dress(raw[2], 3, past);
    assert.match(two.introduction, outcome === 'death' ? new RegExp(`${name} matou Marina`) : new RegExp(`${name} voltou a si`));
    assert.doesNotMatch(JSON.stringify([two, three]), /undefined|null matou/);
    const game = new Game(two, { seed: 1 });
    for (const id of ['i-e16', 'i-e17']) { assert.ok(game.begin(id)); while (game.next()); }
    assert.ok(['e16', 'e17'].every(id => game.state.knownEvidence.includes(id)));
    if (who !== 'artur') assert.doesNotMatch(JSON.stringify(two.interactions.find(i => i.id === 'i-e17').lines), /O Artur!/);
  }
});
