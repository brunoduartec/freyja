// Roda sobre a pasta montada (scripts/montar.sh): node --test Tools/Web3D/tests/*.test.mjs
import test from 'node:test';
import assert from 'node:assert/strict';
import { readFile, access } from 'node:fs/promises';
import { execFileSync } from 'node:child_process';
import { cpSync, mkdtempSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { fileURLToPath } from 'node:url';
import { join } from 'node:path';

const root = fileURLToPath(new URL('..', import.meta.url));
const site = mkdtempSync(join(tmpdir(), 'web3d-'));
execFileSync('bash', [join(root, 'scripts/montar.sh'), site]);
const { Game } = await import(join(site, 'src/game.mjs'));
const { POOL, POOLS, suspectOf } = await import(join(site, 'src/suspects.mjs'));
const { dress } = await import(join(site, 'src/drama.mjs'));
const { OUTINGS } = await import(join(site, 'src/suspects-later.mjs'));
const { Outing, NOTICE } = await import(join(site, 'src/outing.mjs'));
const { Island, QUESTIONS, WORDS, blanks } = await import(join(site, 'src/ilha.mjs'));
const { HOME, SPOTS } = await import(join(site, 'src/casa.mjs'));
const L = await import(join(site, 'src/layout.mjs'));
const raw = await Promise.all([1, 2, 3].map(async n => JSON.parse(await readFile(join(site, `data/case-dia${n}.json`), 'utf8'))));
const cases = [...POOL.map((_, seed) => dress(raw[0], 1, {}, seed)), ...[2, 3].flatMap(n => POOLS[n].map((_, seed) => dress(raw[n - 1], n, {}, seed)))];
const dayOf = index => index < 4 ? 1 : index < 7 ? 2 : 3;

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
  const n = dayOf(index), tag = `${n} (${data.possessed})`;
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
    const free = data.interactions.filter(i => i.free && !i.condition.markers && !i.condition.allEvidence?.length);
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

for (const day of [1, 2, 3]) test(`dia ${day}: qualquer suspeito pode ser o culpado, e só ele se sustenta`, () => {
  const variants = cases.filter((_, i) => dayOf(i) === day);
  assert.deepEqual(variants.map(d => d.possessed), POOLS[day]);
  const menus = variants.map(data => data.interactions.map(i => `${i.characterId ?? i.point.label}: ${i.title}`).sort());
  for (const menu of menus) assert.deepEqual(menu, menus[0], 'o menu não pode entregar o culpado');
  for (const data of variants) {
    const all = data.evidence.map(e => e.id), game = new Game(data, { seed: 1 });
    assert.ok(data.victims.length > 1 && !data.victims.some(id => POOLS[day].includes(id)));
    for (const id of POOLS[day]) {
      const signs = data.evidence.filter(e => e.signOf === id).map(e => e.id), guilty = id === data.possessed;
      assert.ok(guilty ? signs.length >= 6 : signs.length <= 2, `${id} com ${data.possessed} possuído: ${signs}`);
      game.state.knownEvidence = all;
      assert.equal(game.supported(id, signs), guilty);
      assert.equal(game.accuse(id, signs).ok, guilty);
      if (!guilty) for (const sign of signs) assert.ok(game.refuted(sign), `a estranheza de ${id} fica sem explicação`);
      assert.ok(game.suspects().find(s => s.id === id).clues.length >= 5);
    }
    assert.doesNotMatch(JSON.stringify([data.interactions, data.guidance, data.evidence]), /undefined/);
  }
});

test('cada leva de saídas tem dois suspeitos, e quem é visto vira pista de graça', () => {
  cases.forEach((data, index) => {
    for (let seed = 0; seed < 400; seed += 37) {
      const game = new Game(data, { seed }), total = data.clock.actions;
      assert.equal(game.outing(), null);
      game.day.remaining = Math.floor(total * .75);
      const first = game.outing();
      assert.equal(new Set(first).size, 2);
      const spent = game.spent;
      assert.equal(game.witness(first[0]).about, game.suspects().find(s => s.id === first[0]).name);
      assert.equal(game.spent, spent);
      game.outs = 1;
      assert.equal(game.outing(), null);
      game.day.remaining = Math.floor(total * .45);
      const second = game.outing();
      assert.equal(second.length, 2);
      assert.ok(!second.includes(first[0]));
      game.outs = 2;
      assert.equal(game.outing(), null);
    }
  });
});

test('todo suspeito tem caminho até o lugar da saída, e perto demais ele desiste', () => {
  cases.forEach((data, index) => {
    const posts = L.postings(data, dayOf(index));
    for (const id of data.suspects) {
      const make = () => { const a = { x: posts[id][0], z: posts[id][1], speed: 0, place(x, z) { a.x = x; a.z = z; }, face() {} }; return a; };
      const run = (distance, limit = 200) => {
        const actor = make(), outing = new Outing(id, actor, OUTINGS[id].to), news = [];
        assert.ok(outing.path.length > 6, `sem caminho: ${id}`);
        const legs = outing.path.length;
        for (let t = 0; t < limit && outing.out; t += .05) {
          const event = outing.update(.05, { x: actor.x + distance, z: actor.z });
          if (event) news.push(event);
        }
        assert.ok(!outing.out, `${id} não voltou`);
        assert.ok(Math.hypot(actor.x - posts[id][0], actor.z - posts[id][1]) < .1);
        assert.ok(legs < 75, `${id} anda demais: ${legs}`);
        return news;
      };
      assert.deepEqual(run(NOTICE + 3), ['arrived', 'seen']);
      assert.deepEqual(run(NOTICE - 1), ['noticed']);
      assert.deepEqual(run(40), ['arrived', 'missed']);
    }
  });
});

test('Lara e Breno avisam quando dá para acusar, quando falta o lagarto e quando a luz acaba, sem dizer quem é', () => {
  for (const data of cases) {
    const game = new Game(data, { seed: 1 }), who = data.characters.find(c => c.id === data.possessed).name.split(' ')[0];
    assert.equal(game.nudge(), null);
    game.day.remaining = Math.floor(data.clock.actions * .6);
    assert.match(game.nudge(), /bicho rosa/);
    assert.equal(game.nudge(), null);
    const signs = data.evidence.filter(e => e.signOf === data.possessed).map(e => e.id);
    game.state.knownEvidence.push(...signs.slice(0, 3));
    const said = game.nudge();
    assert.match(said, /apontar alguém/);
    assert.ok(!said.includes(who));
    assert.ok(game.accuse(data.possessed, signs.slice(0, 3)).ok);
    game.state.knownEvidence.push(data.caterpillar.foundBy[0]);
    game.day.remaining = 4;
    assert.match(game.nudge(), /mesmo sem certeza/i);
    const copy = new Game(data, { saved: JSON.parse(JSON.stringify(game.save())) });
    assert.equal(copy.accused.id, data.possessed);
    assert.equal(copy.nudge(), null);
  }
});

test('o dia 3 conta quem foi o culpado do dia 2', () => {
  for (const who of POOLS[2]) for (const outcome of ['cured', 'death']) for (let seed = 0; seed < 3; seed++) {
    const name = who[0].toUpperCase() + who.slice(1);
    const three = dress(raw[2], 3, { 1: { who: 'rosa', outcome: 'cured' }, 2: { who, outcome, name: outcome === 'death' ? 'Clara Seixas' : null } }, seed);
    assert.match(three.introduction, outcome === 'death' ? new RegExp(`${name} matou Clara`) : new RegExp(`${name} voltou a si`));
    const game = new Game(three, { seed });
    assert.ok(game.begin('i-e13'));
    while (game.next());
    assert.ok(game.state.knownEvidence.includes('e13'));
    assert.doesNotMatch(JSON.stringify(three), /undefined|null matou/);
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

const hear = (game, id) => { assert.ok(game.begin(id), id); while (game.next()); };
const solve = (game, id) => assert.ok(game.solve(id, blanks(QUESTIONS.flatMap(q => q.parts).find(p => p.id === id))), id);

test('dá para entender a ilha inteira em três dias, e ainda sobra luz', () => {
  const one = new Game(cases[0], { seed: 1 });
  assert.equal(one.ilha.questions().length, 0);
  for (const id of ['d-joaquim', 'i-e09', 'i-e26', 'i-e07', 'i-e17']) hear(one, id);
  assert.equal(one.begin('m-acudiu'), null);
  assert.equal(one.solve('celina-1', ['galo', 'amanhecer']), false);
  solve(one, 'celina-1'); solve(one, 'celina-2');
  for (const id of ['m-acudiu', 'i-e18', 'i-e19']) hear(one, id);
  solve(one, 'maura-1'); hear(one, 'm-ombro');
  assert.equal(one.spent, 6);
  assert.equal(one.ilha.questions().at(-1).parts.length, 1, 'a frase da ordem espera a ordem');
  const two = new Game(cases[4], { seed: 1, ilha: JSON.parse(JSON.stringify(one.ilha.save())) });
  assert.equal(two.begin('m-celina'), null);
  assert.equal(two.begin('m-acudiu'), null);
  hear(two, 'm-ordem'); solve(two, 'maura-2'); hear(two, 'm-festa');
  assert.ok(two.ilha.open('saida'));
  const three = new Game(cases[7], { seed: 1, ilha: two.ilha.save() });
  hear(three, 'm-mesa'); solve(three, 'saida-1'); hear(three, 'm-silencio');
  assert.equal(two.spent + three.spent, 2);
  assert.equal(three.ilha.summary().length, 3);
  const copy = new Game(cases[7], { saved: JSON.parse(JSON.stringify(three.save())) });
  assert.deepEqual(copy.ilha.save(), three.ilha.save());
});

test('quem chega à ilha só no Dia 3 ainda consegue entender tudo', () => {
  const game = new Game(cases[7], { seed: 1 });
  for (const id of ['m-celina', 'm-maura', 'm-ordem', 'm-mesa']) hear(game, id);
  for (const id of ['celina-1', 'celina-2', 'maura-1', 'maura-2']) solve(game, id);
  hear(game, 'm-festa'); solve(game, 'saida-1');
  assert.equal(game.spent, 4);
});

test('toda lacuna tem escolha errada, e nenhuma palavra solta vira resposta', () => {
  const game = new Game(cases[7], { seed: 1 });
  for (const w of Object.keys(WORDS)) game.ilha.words.add(w);
  for (const part of QUESTIONS.flatMap(q => q.parts)) for (const w of blanks(part)) assert.ok(game.ilha.words4(w).length > 2);
  const cold = new Game(cases[0], { seed: 1 });
  assert.equal(cold.solve('celina-1', ['possuido', 'amanhecer']), false);
});

test('o caderno não entrega o culpado: comparar e desconfiar respondem igual para todos', () => {
  for (const data of cases) {
    const game = new Game(data, { seed: 1 });
    game.state.knownEvidence = data.evidence.map(e => e.id);
    for (const s of game.suspects()) for (const a of s.clues) for (const b of s.clues) if (a !== b) assert.notEqual(game.compare(a.id, b.id).kind, 'supports');
    const fresh = new Game(data, { seed: 1 });
    for (const id of data.suspects) {
      const mine = data.evidence.filter(e => e.about === fresh.first(id));
      const pair = mine.flatMap(a => mine.map(b => [a, b])).find(([a, b]) => { fresh.state.knownEvidence = [a.id, b.id]; return a !== b && !fresh.refuted(a.id) && !fresh.refuted(b.id); });
      fresh.state.knownEvidence = pair.map(e => e.id);
      assert.equal(fresh.accuse(id, pair.map(e => e.id)).text, 'Anotado. Só o lagarto vai dizer se você está certo.');
    }
  }
});

test('toda pista tem uma página, e cada pessoa mostra o que disse e o que se sabe dela', () => {
  for (const data of cases) {
    const game = new Game(data, { seed: 1 });
    game.state.knownEvidence = data.evidence.map(e => e.id);
    const people = game.people();
    for (const clue of game.clues()) assert.ok(['Hoje', 'Ilha'].includes(game.page(clue)) || people.some(p => p.name === game.page(clue)), clue.title);
    assert.deepEqual(people.slice(0, data.suspects.length).map(p => p.id).sort(), [...data.suspects].sort());
    assert.ok(!data.victims.includes('joaquim'));
  }
});

test('laje quebrada: só encaixa com o pedaço no bolso, e o bolso atravessa a gravação', () => {
  const game = new Game(cases[0], { seed: 1 });
  assert.equal(game.things().find(t => t.id === 'm-laje').needs, 'laje');
  assert.equal(game.begin('m-laje'), null);
  hear(game, 'i-e08');
  game.take('laje');
  const copy = new Game(cases[0], { saved: JSON.parse(JSON.stringify(game.save())) });
  assert.equal(copy.things().find(t => t.id === 'm-laje').needs, null);
  hear(copy, 'm-laje');
  assert.ok(copy.ilha.words.has('maura') && copy.ilha.words.has('agua'));
  assert.ok(!copy.things().some(t => t.id === 'm-laje'));
});

test('a rede de Celina: mexer adianta uma pista, deixar rende uma laranja, e Rosa lembra dos dois', () => {
  const nosy = new Game(cases[0], { seed: 1 }), kind = new Game(cases[0], { seed: 1 });
  assert.equal(nosy.choose('rede', 'mexeu')[0].id, 'm-lenco');
  assert.ok(nosy.ilha.words.has('mulher'));
  assert.equal(kind.choose('rede', 'deixou').length, 0);
  const next = (choice, who = 'artur') => dress(raw[1], 2, { 1: { who, outcome: 'cured' }, choices: { rede: choice } }, 0);
  assert.equal(next('deixou').gift, 'laranja');
  assert.match(next('mexeu').scenarios[0].opening, /sem dar bom-dia/);
  assert.doesNotMatch(next('mexeu', 'rosa').scenarios[0].opening, /Rosa passou/);
});

test('o lagarto foge de mãos vazias e vem comer quando há fruta e distância', async () => {
  // O navegador acha o three pelo importmap; o Node precisa de um pacote com esse nome.
  cpSync(join(site, 'vendor'), join(site, 'node_modules/three'), { recursive: true });
  writeFileSync(join(site, 'node_modules/three/package.json'), '{"type":"module","exports":"./three.module.min.js"}');
  const { Lizard } = await import(join(site, 'src/actors.mjs'));
  const liz = Object.create(Lizard.prototype), at = L.free(...L.PLACES['Horta da encosta'], .4);
  Object.assign(liz, { group: { position: { x: at[0], z: at[1], set(x, y, z) { this.x = x; this.z = z; } }, rotation: {} }, mixer: { update() {} }, scares: 0, goal: null, home: at });
  assert.ok(liz.update(.05, { x: at[0] + 2, z: at[1] }, 1));
  for (let i = 0; i < 100; i++) liz.update(.05, { x: 99, z: 99 }, 0);
  const bait = [liz.x + 2, liz.z];
  for (let i = 0; i < 60; i++) liz.update(.05, { x: bait[0] + 1, z: bait[1] }, 0, bait);
  assert.ok(!liz.eating, 'perto demais, ele não vem');
  for (let i = 0; i < 100; i++) liz.update(.05, { x: bait[0] + 5, z: bait[1] }, 0, bait);
  assert.ok(liz.eating);
  assert.equal(liz.update(.05, { x: bait[0] + 1, z: bait[1] }, 1.5, bait), false, 'devagar, dá para chegar');
  assert.ok(L.walkable(...L.free(...L.FRUIT, .5)));
});

test('casa de Rosa: ela abre a porta, os objetos se alcançam a pé e a folha muda com o culpado', () => {
  const ids = Object.keys(SPOTS);
  for (const data of cases.slice(0, 4)) {
    for (const id of ids) assert.ok(data.interactions.some(i => i.id === id), `${data.possessed}: ${id}`);
    const game = new Game(data, { seed: 7 }), play = id => { assert.ok(game.begin(id), `${data.possessed}: ${id}`); while (game.next()); };
    assert.equal(game.focus().length, 1);
    play('d-joaquim');
    assert.equal(game.focus()[0].target.id, 'rosa');
    play('c-convite');
    assert.equal(game.focus()[0].target.id, HOME);
    game.choices.volta = game.spent + 2;
    assert.ok(game.focus().length && game.focus().every(l => l.target.id !== HOME));
    delete game.choices.volta;
    for (const id of ids) play(id);
    assert.equal(game.left(HOME), 0);
    assert.ok(game.focus().length <= 3);
    play('c-osso');
    assert.ok(game.clues().some(e => e.id === 'm-presente'));
    const title = id => data.evidence.find(e => e.id === id).title;
    assert.equal(title('e11') === 'O nome em todas as linhas', data.possessed === 'artur');
    assert.equal(data.evidence.some(e => e.title === 'A rede que não avança'), data.possessed === 'rosa');
  }
  for (const data of cases.slice(4)) assert.equal(data.house, undefined);
  const seen = new Set(['-10,2']), queue = [[-10, 2]], at = ([i, j]) => [L.ROOM.x + i / 2, L.ROOM.z + j / 2];
  while (queue.length) {
    const [i, j] = queue.pop();
    for (const next of [[i + 1, j], [i - 1, j], [i, j + 1], [i, j - 1]]) {
      const [x, z] = at(next);
      if (seen.has(String(next)) || !L.indoors(x, z) || !L.walkable(x, z)) continue;
      seen.add(String(next)); queue.push(next);
    }
  }
  assert.ok(seen.size < 2000);
  for (const [id, { at: [x, z] }] of Object.entries(SPOTS)) assert.ok([...seen].some(k => { const [i, j] = k.split(',').map(Number); return Math.hypot(i / 2 - x, j / 2 - z) < 1.5; }), id);
});

// Um assunto que gasta luz no tempo por ação.
const costly = game => game.data.characters.flatMap(c => game.topics({ type: 'character', id: c.id })).find(t => !t.free && !t.done).id;

test('relógio corrido: perguntar não gasta luz, andar gasta, e o dia chega ao fim', () => {
  const data = cases[0], game = new Game(data, { seed: 1, pace: 'corrido' }), total = data.clock.actions;
  hear(game, costly(game));
  assert.equal(game.day.remaining, total);
  assert.equal(game.tick(game.step - .5), false);
  const copy = new Game(data, { saved: JSON.parse(JSON.stringify(game.save())) });
  assert.ok(copy.flows && copy.tick(1));
  assert.equal(copy.day.remaining, total - 1);
  assert.equal(copy.minutes, 8 * 60 + 25);
  for (let i = 0; i < 2000; i += 1) copy.tick(1);
  assert.equal(copy.day.remaining, 0);
  assert.equal(copy.minutes, 18 * 60);
  assert.ok(copy.turned);
  assert.equal(copy.cost(3), '1h15');
  assert.equal(JSON.parse(copy.report()).tempo, 'corrido');
});

test('tempo por ação: o relógio só anda com uma ação', () => {
  const data = cases[0], game = new Game(data, { seed: 1 });
  assert.equal(game.tick(9999), false);
  hear(game, costly(game));
  assert.equal(game.day.remaining, data.clock.actions - 1);
  assert.equal(game.cost(3), '3 ações');
  assert.equal(JSON.parse(game.report()).tempo, 'acao');
});
