// Página: carrega modelos, lê toque e teclado, move a câmera e mostra conversas, caderno e mapa.
import * as THREE from 'three';
import { GLTFLoader } from '../vendor/GLTFLoader.js';
import { Game } from './game.mjs';
import { DOORS, FRUIT, HOUSES, LIZARD, PIER, PLACES, ROOM, colliders, free, ground, height, postings, walkable } from './layout.mjs';
import { Held, ITEMS, build, fitStone, joinStrips, mend, pullThread, thingFor } from './hands.mjs';
import { World, flatten, tint } from './world.mjs';
import { dress } from './drama.mjs';
import { NAMES, suspectOf } from './suspects.mjs';
import { WORDS, blanks } from './ilha.mjs';
import { CAUGHT, HOME, RECALL, SHEET, SPOTS } from './casa.mjs';
import { interior } from './interior.mjs';
import { OUTINGS } from './suspects-later.mjs';
import { Outing } from './outing.mjs';
import { attack, eve, scream, SPOT } from './scenes.mjs';
import * as sound from './sound.mjs';
import { Actor, Companion, Lizard, Resident, sampleClip } from './actors.mjs';

const $ = id => document.getElementById(id);
const make = (tag, props = {}, ...children) => { const node = Object.assign(document.createElement(tag), props); node.append(...children.filter(Boolean)); return node; };
const DAYS = [null, 'Dia 1 · O caderno do cais', 'Dia 2 · A voz na escola', 'Dia 3 · A mala no cais'];
let pixel = 1.6;
const KEY = 'freyja3d';

const renderer = new THREE.WebGLRenderer({ canvas: $('view'), antialias: false, powerPreference: 'high-performance' });
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.BasicShadowMap;
const scene = new THREE.Scene();
const camera = new THREE.PerspectiveCamera(52, 1, .1, 260);
const resize = () => {
  const w = innerWidth, h = innerHeight;
  renderer.setPixelRatio(1 / pixel);
  renderer.setSize(w, h, false);
  camera.aspect = w / h;
  camera.fov = w < h ? 62 : 48;
  camera.updateProjectionMatrix();
};
addEventListener('resize', resize);
resize();

// Modelos -----------------------------------------------------------------
const cache = new Map(), loader = new GLTFLoader();
// Texturas por <img>: a página hospedada pode recusar fetch de blob:, que é o caminho padrão do carregador.
loader.register(parser => { parser.textureLoader = new THREE.TextureLoader(parser.options.manager); return { name: 'textura-por-imagem' }; });
let wanted = 0, ready = 0;
const progress = () => { $('bar').value = wanted ? ready / wanted : 0; $('load').textContent = `Carregando a ilha: ${ready} de ${wanted} modelos`; };
async function load(names) {
  await Promise.all(names.map(async name => {
    if (cache.has(name)) return;
    wanted += 1; progress();
    // Cada modelo viaja como JSON em base64: a hospedagem não serve .glb.
    const response = await fetch(`models/${name}.json`);
    if (!response.ok) throw new Error(`Modelo ${name}: ${response.status}`);
    const bytes = Uint8Array.from(atob((await response.json()).glb), c => c.charCodeAt(0));
    const gltf = await loader.parseAsync(bytes.buffer, '');
    flatten(gltf.scene);
    cache.set(name, gltf);
    ready += 1; progress();
  }));
}
const SCENERY = [...new Set(HOUSES.map(h => h[0])), 'chafariz', 'pier', 'bote', 'barco', 'pine', 'cypress'];

// Estado da cena ----------------------------------------------------------
let world, samples, player, lizard, companions = [], residents = new Map(), extras = [];
let game = null, dayNumber = 1, places = {}, data = null;
let mode = 'title'; // title, walk, talk, sheet, scene, end
let near = null, talkTo = null, trail = [], yaw = 0, pitch = .3, dragged = 0, leads = [], stage = null, fresh = false;
let saved = null, past = {}, remains = null;
let cut = null;     // cena em andamento
let hunt = null;    // o tempo entre o grito e o ataque
let quake = 0;
let home = null;    // Nilo dentro da casa de Artur e Rosa: { t, warned }
let room = null;    // o cenário da casa por dentro
let quiet = 0;      // segundos andando sem achar nada novo
let outings = [];   // suspeitos que saíram sozinhos agora

// Como o dia passa: por ação ou pelo relógio. A escolha fica para a próxima partida.
const PACES = [['acao', 'Por ação', 'Cada pergunta, busca ou tarefa gasta um pedaço do dia. Andar não gasta.'], ['corrido', 'Relógio corrido', 'O dia passa enquanto você anda, como na versão do Unity. Perguntar e ler não gastam.']];
let pace = 'acao';
try { if (localStorage.getItem('freyja3d-tempo') === 'corrido') pace = 'corrido'; } catch { /* sem armazenamento */ }
function setPace(value) {
  pace = value;
  try { localStorage.setItem('freyja3d-tempo', value); } catch { /* sem armazenamento */ }
  const box = $('pace');
  box.replaceChildren(make('b', { textContent: 'Como o tempo passa' }), make('div', {}, ...PACES.map(([id, text]) => make('button', { ariaPressed: String(id === pace), textContent: text, onclick: () => setPace(id) }))),
    make('small', { textContent: PACES.find(p => p[0] === pace)[2] }));
}

const store = {
  read() { try { return JSON.parse(localStorage.getItem(KEY)); } catch { return null; } },
  write(value) { try { localStorage.setItem(KEY, JSON.stringify(value)); } catch { /* sem armazenamento: joga sem continuar depois */ } },
};
const snapshot = () => game && player ? { dia: dayNumber, game: game.save(), past, cast: 6, at: where(), yaw } : saved;
const where = () => home ? [...ROOM.outside] : [player.x, player.z];
const keep = () => store.write(saved = snapshot());

// O culpado é sorteado, e nunca é o mesmo da última vez que aquele dia foi jogado.
function draw(number) {
  const LAST = `freyja3d-ultimo${number === 1 ? '' : number}`, roll = () => Math.floor(Math.random() * 4294967296);
  let seed = roll();
  let last = (draw.last ??= {})[number];
  try { last = localStorage.getItem(LAST) ?? last; } catch { /* sem armazenamento */ }
  while (suspectOf(seed, number) === last) seed = roll();
  draw.last[number] = suspectOf(seed, number);
  try { localStorage.setItem(LAST, draw.last[number]); } catch { /* sem armazenamento */ }
  return seed;
}
async function start(number, from = null) {
  $('days').querySelectorAll('button').forEach(b => { b.disabled = true; });
  $('load').hidden = $('bar').hidden = false;
  const response = await fetch(`data/case-dia${number}.json`);
  if (from) past = from.past ?? {};
  const seed = from?.game.day.seed ?? draw(number);
  data = dress(await response.json(), number, past, seed);
  await load(data.characters.map(c => c.id));
  dayNumber = number;
  // Começar pelo Dia 1 do menu esquece a ilha; jogar de novo ou seguir adiante mantém o que Nilo entendeu.
  if (!from && number === 1 && !again.asked) past = {};
  game = new Game(data, { seed, saved: from?.game, ilha: past.ilha, pace });
  news.clear();
  faces.clear();
  remains?.removeFromParent();
  remains = hunt = null;
  outings = [];
  home = null;
  quiet = 0;
  for (const r of residents.values()) scene.remove(r.group);
  residents = new Map();
  const posts = postings(data, number);
  for (const c of data.characters) {
    const resident = new Resident(c.id, cache.get(c.id), samples, posts[c.id]);
    residents.set(c.id, resident);
    scene.add(resident.group);
  }
  places = Object.fromEntries([...new Set(data.interactions.filter(i => i.point).map(i => i.point.label))].map(label => [label, PLACES[label]]));
  residents.get(data.possessed).odd = true;
  setThings();
  if (!from && data.gift) game.take(data.gift);
  player.group.visible = true;
  player.place(...(from?.at ?? [6, 32]));
  yaw = from?.yaw ?? Math.PI;
  player.turn(yaw);
  trail = [[player.x, player.z]];
  companions.forEach((c, i) => { c.group.visible = true; c.place(player.x + (i ? .9 : -.9), player.z + 1.2); c.turn(yaw); });
  lizard.group.visible = false;
  stage = null;
  fresh = false;
  $('title').hidden = true;
  $('hud').hidden = false;
  mode = 'walk';
  refresh();
  sound.loop('mar', .16);
  if (from) { keep(); if (game.turned) turnPoint(); }
  else if (number === 1 && !again.asked) prologue();
  else opening();
}

function opening() {
  mode = 'sheet';
  $('hud').hidden = false;
  sheet(DAYS[dayNumber], [
    make('p', { textContent: data.introduction }),
    make('p', { textContent: data.scenarios[0].opening }),
    make('p', { className: 'note', textContent: `Ande com o polegar esquerdo e gire a câmera arrastando no lado direito. No computador, use WASD ou setas, Shift para ir devagar e E para falar. ${game.flows ? 'O dia passa enquanto você anda e para durante as conversas' : 'Perguntar e examinar gastam a luz do dia'}, e ao pôr do sol alguém mata. Os objetos com losango podem ser pegos e virados na mão. O losango rosa mostra onde há uma pista a seguir, e tocar no objetivo dá uma dica. Quando um suspeito sair andando sozinho, siga de longe${game.flows ? '' : ': isso não gasta luz'}.` }),
  ], make('button', { className: 'main', textContent: 'Começar o dia', onclick: closeSheet }));
}

// Fazer com as mãos -----------------------------------------------------------
let held = null, dots = [];
function openHands(title, stageNode, onClose) {
  mode = 'hands';
  $('hud').hidden = $('talk').hidden = $('toast').hidden = true;
  $('hands-title').textContent = title;
  $('hands-stage').replaceChildren(...[stageNode].filter(Boolean));
  $('hands').className = stageNode ? 'solid' : '';
  $('hands').hidden = false;
  $('names').hidden = true;
  $('hands-close').onclick = () => closeHands(onClose);
}
function closeHands(then) {
  held?.free();
  held = null;
  dots = [];
  $('hands').hidden = true;
  $('names').hidden = false;
  $('hands-stage').replaceChildren();
  resize();
  if (then) return then();
  $('hud').hidden = false;
  mode = 'walk';
  snap = true;
  refresh();
  keep();
  dusk();
  wrapUp();
}
// O lugar avisa quando já deu o que tinha.
let finished = null;
function wrapUp() {
  const label = finished;
  finished = null;
  if (label && mode === 'walk' && $('toast').hidden && !game.left(label) && !game.over) toast('Lara: «Acho que aqui já deu, gênio.»', 3600);
}
function handsSay(text, ...rest) { $('hands-say').replaceChildren(make('p', { className: 'line', textContent: text }), ...rest.filter(Boolean)); $('hands-say').scrollTop = 0; }
const found = clue => make('p', { className: 'clue' }, make('b', { textContent: `Pista: ${clue.title}` }), make('small', { textContent: `Anotado em ${game.page(clue)}` }));
// Conclui a interação: só agora a ação é gasta e a pista entra no caderno.
function settleThing(id) {
  const clues = [];
  if (game.begin(id)) while (game.open) clues.push(...(game.next()?.clues ?? []));
  quiet = 0;
  if (clues.length) finished = game.interaction(id).point?.label ?? null;
  clues.forEach(noted);
  refresh();
  keep();
  return clues;
}
function hold3d(spec, title) {
  openHands(title);
  held = new Held(renderer, spec);
  renderer.setPixelRatio(Math.min(devicePixelRatio, 1.5));
  renderer.setSize(innerWidth, innerHeight, false);
}
function inspect(thing) {
  const base = thingFor(dayNumber, thing.id), lines = game.interaction(thing.id).lines, spec = { ...base, spots: base.spots.slice(0, lines.length) }, seen = new Set();
  hold3d(spec, thing.title);
  handsSay('Gire com o dedo e toque no que chamar a atenção.');
  dots = spec.spots.map((_, i) => make('button', { className: 'dot', ariaLabel: `Detalhe ${i + 1}`, onclick: () => {
    if (seen.has(i) && seen.size === dots.length) return;
    seen.add(i);
    dots[i].classList.add('seen');
    const text = lines.filter((_, n) => n === i || (i === dots.length - 1 && n > i)).map(l => l.text).join(' ');
    if (seen.size < dots.length) return handsSay(text, make('p', { className: 'note', textContent: 'Há mais alguma coisa. Vire o objeto.' }));
    const clues = settleThing(thing.id).map(found), leave = make('button', { className: 'main', textContent: 'Deixar onde estava', onclick: () => closeHands() });
    if (spec.take && !game.items.has(spec.take)) return handsSay(text, ...clues, make('button', { className: 'main', textContent: 'Levar comigo', onclick: () => { game.take(spec.take); sound.play('impacto', .15, 2); closeHands(); toast(`${ITEMS[spec.take].name} no bolso.`); } }), make('button', { className: 'plain', textContent: 'Deixar onde estava', onclick: () => closeHands() }));
    if (spec.choice === 'rede' && !game.choices.rede) return handsSay(`${text} Há alguma coisa dobrada lá dentro. Rosa pediu para não mexer.`, ...clues,
      make('button', { className: 'main soft', textContent: 'Deixar como está', onclick: () => { game.choose('rede', 'deixou'); closeHands(); } }),
      make('button', { className: 'main soft', textContent: 'Desdobrar a rede', onclick: () => {
        const extra = game.choose('rede', 'mexeu');
        extra.forEach(noted);
        handsSay('Um lenço que não é da ilha, duro de sal. Eu dobro a rede de novo, mas o nó não fica igual.', ...extra.map(found), make('p', { className: 'recall', textContent: 'Rosa vai se lembrar disso.' }), leave);
        refresh(); keep();
      } }));
    handsSay(text, ...clues, leave);
  } }));
  $('hands-stage').replaceChildren(...dots);
}
// Um objeto do bolso, só para olhar.
function lookAt(item) {
  hold3d({ kind: ITEMS[item].kind }, ITEMS[item].name);
  handsSay(ITEMS[item].text, make('button', { className: 'main', textContent: 'Guardar', onclick: () => closeHands() }));
}
// Gestos da casa: juntar as tiras e puxar o fio. O desenho muda com quem está possuído; o gesto, não.
function crafting(thing) {
  const end = () => {
    sound.play('impacto', .2, 1.6);
    const text = game.interaction(thing.id).lines.map(l => l.text).join(' '), clues = settleThing(thing.id).map(found), needle = thing.id === 'i-rosa-2';
    if (needle) { game.take('agulha'); refresh(); keep(); }
    handsSay(text, ...clues, needle && make('p', { className: 'line', textContent: 'A agulha de rede estava embaixo.' }), make('button', { className: 'main', textContent: needle ? 'Levar a agulha para Rosa' : 'Deixar no cesto', onclick: () => closeHands() }));
  };
  if (SPOTS[thing.id].craft === 'fio') {
    const odd = data.possessed === 'rosa';
    openHands(thing.title, pullThread(odd, n => {
      sound.play('impacto', .08, 2.6);
      handsSay(odd ? ['', 'O fio vem fácil. A malha se abre e se fecha de novo.', 'De novo no mesmo lugar.', 'O fio está gasto aqui. Só aqui.'][n] : ['', 'Uma carreira inteira se solta.', 'Outra. Os nós vão ficando apertados demais.', 'Tem alguma coisa escura no meio da malha.'][n]);
    }, end));
    return handsSay('Um fio ficou para fora da rede de Rosa. Puxe para baixo.');
  }
  const guilty = data.possessed === 'artur';
  openHands(thing.title, joinStrips(SHEET[guilty ? 'guilty' : 'clear'], guilty ? -1 : 2, () => sound.play('impacto', .06, 2.8), end));
  handsSay('Cinco tiras, com a letra de Artur. Arraste cada uma para o lado até a folha fazer sentido.');
}
function fitting(thing) {
  openHands(thing.title, fitStone(() => sound.play('impacto', .12, 1.8), () => {
    sound.play('impacto', .5, 1.1);
    const lines = game.interaction(thing.id).lines.map(l => l.text).join(' ');
    const clues = settleThing(thing.id).map(found);
    game.drop('laje');
    refresh(); keep();
    handsSay(lines, ...clues, make('button', { className: 'main', textContent: 'Continuar', onclick: () => closeHands() }));
  }));
  handsSay('Arraste o pedaço. Toque nele para girar.');
}
function mending(id) {
  const back = () => { mode = 'talk'; $('talk').hidden = false; $('hud').hidden = true; };
  openHands('Remendar a rede com Rosa', mend(left => {
    sound.play('impacto', .1, 2.4);
    handsSay(['', 'Rosa: «Esse nó eu aprendi com sete anos. Aperta.»', 'Rosa: «Aí. Rede com buraco não perdoa.»', 'Rosa: «Você não é tão inútil, criatura.»'][left] || '');
  }, () => {
    handsSay('A rede fecha. Rosa fica um tempo com a mão parada no último nó.', make('button', { className: 'main', textContent: 'Continuar', onclick: () => closeHands(() => { back(); speak(id); }) }));
  }), () => { back(); topics(); });
  handsSay('Rosa segura a malha. Arraste cada fio solto até o nó do outro lado do rasgo.');
}

// Objetos no mundo: cada coisa tem o seu lugar, e se pega sem passar por um menu.
const things = new Map();
let crate = null, bait = null;
function setThings() {
  for (const t of things.values()) scene.remove(t.group);
  things.clear();
  scene.remove(...[crate, bait?.mesh].filter(Boolean));
  bait = null;
  const byPlace = {}, taken = [];
  if (room) scene.remove(room);
  room = data.house ? interior() : null;
  if (room) scene.add(room);
  for (const i of data.interactions) if (i.point && data.house && SPOTS[i.id]) {
    const { at: [ax, az], y } = SPOTS[i.id], group = new THREE.Group(), item = build(i.id === 'm-agulha' ? { kind: 'tin' } : thingFor(dayNumber, i.id)), mark = new THREE.Mesh(new THREE.OctahedronGeometry(.1), new THREE.MeshBasicMaterial({ color: '#fff4df' }));
    item.scale.setScalar(i.id === 'c-ver-relogio' ? .75 : .5);
    item.rotation.x = ['c-ver-relogio', 'm-agulha'].includes(i.id) ? 0 : -1;
    mark.position.y = i.id === 'c-ver-relogio' ? .55 : .5;
    group.add(item, mark);
    group.position.set(ROOM.x + ax, y, ROOM.z + az);
    scene.add(group);
    things.set(i.id, { id: i.id, label: HOME, x: ROOM.x + ax, z: ROOM.z + az, group, mark, inside: true, stay: true });
  } else if (i.point) (byPlace[i.point.label] ??= []).push(i);
  for (const [label, list] of Object.entries(byPlace)) list.forEach((i, n) => {
    const [px, pz] = PLACES[label], a = n / list.length * Math.PI * 2 + .6, r = list.length > 1 ? 1.7 : 0;
    const [x, z] = freeSpot(px + Math.cos(a) * r, pz + Math.sin(a) * r, taken), group = new THREE.Group(), spec = i.needs === 'laje' ? { kind: 'slab' } : thingFor(dayNumber, i.id);
    taken.push([x, z]);
    if (spec) {
      const box = new THREE.Mesh(new THREE.BoxGeometry(.7, .6, .5), new THREE.MeshLambertMaterial({ color: '#8a6238', flatShading: true })), item = build(spec);
      box.position.y = .3; box.castShadow = true;
      item.scale.setScalar(.72); item.position.y = 1; item.rotation.x = -.25;
      group.add(box, item);
    }
    const mark = new THREE.Mesh(new THREE.OctahedronGeometry(.15), new THREE.MeshBasicMaterial({ color: '#fff4df' }));
    mark.position.y = spec ? 1.85 : 1;
    group.add(mark);
    group.position.set(x, ground(x, z), z);
    group.rotation.y = Math.atan2(PLACES[label][0] - x, PLACES[label][1] - z) + Math.PI;
    scene.add(group);
    things.set(i.id, { id: i.id, label, x, z, group, mark });
  });
  crate = new THREE.Group();
  const box = new THREE.Mesh(new THREE.BoxGeometry(.9, .5, .7), new THREE.MeshLambertMaterial({ color: '#8a6238', flatShading: true }));
  box.position.y = .25;
  crate.add(box, ...[[-.25, -.12], [0, .1], [.25, -.1], [.02, -.18]].map(([x, z]) => { const o = build({ kind: 'orange' }); o.scale.setScalar(.36); o.position.set(x, .6, z); return o; }));
  const [cx, cz] = free(...FRUIT, .5);
  crate.position.set(cx, ground(cx, cz), cz);
  scene.add(crate);
}
function freeSpot(x, z, taken) {
  for (let i = 0; i < 90; i++) {
    const r = .28 * Math.sqrt(i), a = i * 2.4, px = x + r * Math.cos(a), pz = z + r * Math.sin(a);
    if (walkable(px, pz, .45) && taken.every(t => Math.hypot(t[0] - px, t[1] - pz) > 1.3)) return [px, pz];
  }
  return free(x, z);
}
function doThing(id) {
  const thing = game.things().find(t => t.id === id);
  if (!thing) return;
  if (thing.needs) return toast(`Falta um pedaço desta laje. ${game.done.has('i-e08') ? 'Ele ficou na sala comunitária.' : 'As letras param no meio.'}`, 4200);
  if (game.interaction(id).needs === 'laje') return fitting(thing);
  if (data.house && SPOTS[id]?.craft) return crafting(thing);
  if (thingFor(dayNumber, id)) return inspect(thing);
  openTalk({ type: 'place', id: thing.place });
  speak(id);
}
function layBait() {
  const mesh = build({ kind: 'orange' });
  mesh.scale.setScalar(.4);
  mesh.position.set(player.x, player.group.position.y + .15, player.z);
  bait = { at: [player.x, player.z], mesh };
  scene.add(mesh);
  toast('Agora se afaste e espere. Ele vem pelo cheiro.', 4200);
}
function clearBait() { if (bait) scene.remove(bait.mesh); bait = null; }
function pockets() {
  $('bag').replaceChildren(...[...game.items].filter(i => ITEMS[i]).map(i => make('button', { textContent: ITEMS[i].name, onclick: () => { if (mode === 'walk') lookAt(i); } })));
}

// Relógio, objetivo e pistas ----------------------------------------------
function refresh() {
  const total = data.clock.actions, left = game.day.remaining;
  showHour();
  $('light').firstElementChild.style.width = `${left / total * 100}%`;
  $('left').textContent = hunt ? 'corra' : game.flows ? 'o sol se põe às 18h' : left === 1 ? '1 ação até o grito' : `${left} ações até o grito`;
  $('clock').className = hunt || left <= total * .3 ? 'late' : '';
  const { text, hint } = game.objective();
  leads = game.focus();
  $('goal').textContent = hunt ? `É ${hunt.name}. Os gritos vêm do largo.` : goalText();
  $('book').classList.toggle('call', game.ready && !game.accused && !hunt);
  $('hint').textContent = hunt ? '' : `${text} ` + (hint ?? leads.map(l => l.text).at(-1) ?? '') + ` A ilha: ${game.ilha.step()}`;
  for (const r of residents.values()) r.stage = game.signs;
  sound.loop('drone', hunt ? .5 : [.0, .14, .3][game.signs]);
  $('fresh').hidden = !fresh;
  const open = new Set(game.things().map(t => t.id));
  for (const t of things.values()) {
    t.group.visible = open.has(t.id) || Boolean(t.stay);
    t.mark.visible = open.has(t.id);
    t.mark.material.color.set(leads.some(l => l.target.id === t.label) ? '#ff6f8b' : '#fff4df');
  }
  pockets();
  if (game.lizardOut() && !lizard.group.visible) lizard.appear(PLACES[LIZARD[data.caterpillar.location]]);
  if (game.holding) hold();
}
function showHour() {
  const text = `${Math.floor(game.minutes / 60)}h${String(game.minutes % 60).padStart(2, '0')}`;
  if ($('hour').textContent !== text) $('hour').textContent = text;
}
function goalText() {
  const early = game.morning();
  if (home) return home.warned ? 'Alguém está chegando. A porta fica à esquerda.' : game.left(HOME) ? 'Mexa no que chamar a atenção. Artur pode voltar.' : 'Aqui já deu. A porta fica à esquerda.';
  if (early) return early.text;
  if (game.items.has('agulha')) return 'Devolva a agulha a Rosa, na porta da casa dela.';
  const active = outings.filter(o => o.open).map(o => game.person(o.id).name.split(' ')[0]);
  const sure = game.accused && game.person(game.accused.id).name.split(' ')[0], where = LIZARD[data.caterpillar.location];
  if (active.length) return `Siga ${active.join(' ou ')} de longe. Se chegar perto, a pessoa desiste.`;
  if (game.holding) return sure ? `Entregue o lagarto a ${sure}.` : 'Você está com o lagarto. Entregue a quem você acha que vai matar.';
  if (game.ready && !sure) return 'Você já sabe o bastante para desconfiar de alguém. Abra Pessoas no caderno.';
  if (game.lizardOut()) {
    const how = game.items.has('laranja') ? 'Ponha a laranja no chão perto dele e se afaste.' : 'Ele foge de mãos vazias. Rita deixa laranjas na porta da venda.';
    return `${sure ? `Você desconfia de ${sure}. ` : ''}Lagarto: ${where}. ${how}`;
  }
  if (sure) return `Você desconfia de ${sure}. Agora descubra onde está o lagarto.`;
  const names = game.suspects().map(s => s.name), last = names.pop();
  return `${names.join(', ')} ou ${last}? Ache quem vai matar antes do grito.`;
}
function hold() {
  lizard.group.visible = true;
  lizard.goal = null;
}
let toastTimer;
function toast(text, time = 2600) {
  $('toast').textContent = text;
  $('toast').hidden = false;
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => { $('toast').hidden = true; }, time);
}

// Conversa ----------------------------------------------------------------
function openTalk(target) {
  talkTo = target;
  mode = 'talk';
  $('talk').hidden = false;
  $('hud').hidden = true;
  $('toast').hidden = true;
  $('who').textContent = target.type === 'character' ? game.person(target.id).name : target.id;
  if (target.id === 'artur' && game.choices.casa === 'pego') {
    game.choose('casa', 'lembrou');
    return $('say').replaceChildren(make('p', { className: 'who', textContent: 'Artur' }), make('p', { className: 'line', textContent: RECALL }), make('button', { className: 'main', textContent: 'Continuar', onclick: topics }));
  }
  topics();
}
function topics() {
  const list = game.topics(talkTo).sort((a, b) => a.done - b.done), box = $('say');
  if (talkTo.type === 'place' && !list.length) return closeTalk();
  const nodes = [];
  if (game.holding && talkTo.type === 'character') nodes.push(make('button', { className: 'row give', textContent: 'Entregar o lagarto', onclick: giving }));
  for (const topic of list) nodes.push(make('button', { className: `row${topic.done ? ' done' : ''}`, onclick: () => speak(topic.id) },
    make('span', { textContent: topic.show ? `Mostrar: ${topic.show}` : topic.title }),
    make('small', { textContent: topic.done ? 'já ouvido' : game.flows ? '' : topic.free ? 'sem custo' : '1 ação' })));
  if (!list.length) nodes.push(make('p', { className: 'note', textContent: 'Por enquanto não há o que perguntar aqui.' }));
  box.replaceChildren(...nodes);
  box.scrollTop = 0;
}
function speak(id) {
  quiet = 0;
  const doing = game.interaction(id).doing;
  if (doing === 'rede' && !game.done.has(id) && mode === 'talk' && !mending.done) { mending.done = true; return mending(id); }
  mending.done = false;
  if (game.begin(id)) say();
}
function say() {
  const line = game.next();
  refresh();
  keep();
  if (!line) {
    if (game.day.remaining <= 0 || talkTo.type === 'place') return closeTalk();
    return topics();
  }
  line.clues.forEach(noted);
  const button = make('button', { className: 'main', textContent: line.last ? 'Concluir' : 'Continuar', onclick: say });
  $('say').replaceChildren(
    make('p', { className: 'who', textContent: line.speaker }),
    make('p', { className: 'line', textContent: line.text }),
    ...line.clues.map(c => make('p', { className: 'clue' }, make('b', { textContent: `Pista: ${c.title}` }), make('small', { textContent: `Anotado em ${game.page(c)}` }))),
    button);
  $('say').scrollTop = 0;
  button.focus({ preventScroll: true });
}
function noted(clue) {
  fresh = true;
  const page = game.page(clue);
  news.add(page === 'Ilha' ? 'ilha' : page === 'Hoje' ? 'hoje' : 'pessoas');
}
function closeTalk() {
  // Sair no meio da fala ainda registra o que faltava ouvir: a ação já foi paga.
  while (game.open) game.next()?.clues.forEach(noted);
  if (talkTo?.type === 'place') finished = talkTo.id;
  $('talk').hidden = true;
  $('hud').hidden = false;
  talkTo = null;
  mode = 'walk';
  if (home?.caught) return leaveHouse();
  refresh();
  keep();
  dusk();
  wrapUp();
}
$('leave').onclick = closeTalk;

// Telas cheias ------------------------------------------------------------
function sheet(title, body, foot, tabs) {
  const box = $('sheet');
  box.className = '';
  box.replaceChildren(make('div', {},
    make('div', { className: 'top' }, make('h2', { textContent: title }), make('button', { className: 'close', ariaLabel: 'Fechar', textContent: '×', onclick: closeSheet }), tabs),
    ...body.filter(Boolean), foot && make('div', { className: 'foot' }, foot)));
  box.hidden = false;
  box.scrollTop = 0;
}
function closeSheet() {
  $('sheet').hidden = true;
  mode = talkTo ? 'talk' : 'walk';
  if (!talkTo) { refresh(); keep(); }
}
// Caderno: quatro páginas -----------------------------------------------------
const TABS = [['hoje', 'Hoje', () => todayPage()], ['pessoas', 'Pessoas', () => peoplePage()], ['ilha', 'Ilha', () => islandPage()], ['mapa', 'Mapa', () => bigMap()]];
let lastTab = 'hoje';
const news = new Set(); // páginas com algo que ainda não foi lido
function book(tab, body, foot, title = 'Caderno') {
  mode = 'sheet';
  lastTab = tab;
  news.delete(tab);
  sheet(title, body, foot, make('nav', { className: 'tabs' }, ...TABS.map(([id, text, open]) => {
    const b = make('button', { textContent: text, onclick: open, className: news.has(id) ? 'new' : '' });
    if (id === tab) b.ariaCurrent = 'page';
    return b;
  })));
}
function notebook() {
  fresh = false;
  // Abre na página que recebeu a novidade, ou na última que estava aberta.
  const id = news.has(lastTab) ? lastTab : [...news][0] ?? lastTab;
  TABS.find(t => t[0] === id)[2]();
}
const card = (clue, props = {}) => make(props.onclick ? 'button' : 'article', { className: `piece${game.struck(clue.id) ? ' false' : ''}`, ...props },
  make('b', { textContent: clue.title }), make('span', { textContent: clue.description }), make('small', { textContent: `${clue.nature === 'testimony' ? 'Quem contou' : clue.source.kind === 'person' ? 'Quem observei' : 'Onde vi'}: ${clue.source.label}` }));

function todayPage() {
  const sure = game.accused && game.first(game.accused.id), question = game.ilha.questions().find(q => !q.done), loose = game.loose();
  book('hoje', [
    make('section', { className: 'ask' }, make('h3', { textContent: 'Quem vai matar hoje?' }), make('p', { textContent: goalText() }),
      make('button', { className: 'main', textContent: sure ? `Ver ${sure}` : 'Ver pessoas', onclick: () => sure ? personPage(game.accused.id) : peoplePage() })),
    make('section', { className: 'ask' }, make('h3', { textContent: question?.title ?? 'O que aconteceu nesta ilha?' }), make('p', { textContent: game.ilha.step() }),
      make('button', { className: 'main soft', textContent: 'Ver ilha', onclick: islandPage })),
    leads.length && make('h3', { textContent: 'Para seguir' }), ...leads.slice(-3).reverse().map(l => make('p', { className: 'note', textContent: l.text })),
    loose.length && make('h3', { textContent: 'Outras pistas de hoje' }), ...loose.map(c => card(c)),
    ...Object.entries(past).filter(([n]) => Number(n) < dayNumber).reverse().map(([n, d]) => make('details', {}, make('summary', { textContent: `Dia ${n}` }), make('p', { className: 'note', textContent: d.outcome === 'cured' ? `${nameOf(d.who)} voltou a si com o lagarto nas mãos.` : `${nameOf(d.who)} matou ${d.name ?? 'alguém'} e voltou a si sem lembrar.` }))),
  ]);
}
const nameOf = id => NAMES[id] ?? id;

const faces = new Map();
let studio;
// O retrato sai do próprio modelo: desenha a cabeça sozinha e recorta o meio da tela.
function face(id) {
  if (!faces.has(id)) {
    const actor = residents.get(id), home = actor.group.parent;
    if (!studio) {
      studio = { scene: new THREE.Scene(), camera: new THREE.PerspectiveCamera(24, 1, .1, 20) };
      const sun = new THREE.DirectionalLight('#fff1d8', 2.6);
      sun.position.set(2, 3, 4);
      studio.scene.background = new THREE.Color('#8fb7c9');
      studio.scene.add(sun, new THREE.HemisphereLight('#ffffff', '#8a7a9a', 1.6));
    }
    const { group } = actor, at = group.position.clone(), turn = group.rotation.y, seen = [group.visible, actor.body.visible];
    group.position.set(0, 0, 0); group.rotation.y = 0; group.visible = actor.body.visible = true;
    studio.scene.add(group);
    studio.camera.aspect = camera.aspect;
    studio.camera.position.set(.25, actor.tall - .12, 2.1 * Math.max(1, .5 / Math.min(1, camera.aspect)));
    studio.camera.lookAt(0, actor.tall - .17, 0);
    studio.camera.updateProjectionMatrix();
    renderer.render(studio.scene, studio.camera);
    const canvas = make('canvas', { width: 72, height: 72 }), size = Math.min(renderer.domElement.width, renderer.domElement.height);
    canvas.getContext('2d').drawImage(renderer.domElement, (renderer.domElement.width - size) / 2, (renderer.domElement.height - size) / 2, size, size, 0, 0, 72, 72);
    home?.add(group);
    group.position.copy(at); group.rotation.y = turn; [group.visible, actor.body.visible] = seen;
    faces.set(id, canvas.toDataURL());
  }
  return make('img', { src: faces.get(id), alt: '', width: 56, height: 56 });
}
function peoplePage() {
  const all = game.people(), row = p => {
    const sure = game.accused?.id === p.id, last = [...p.about, ...p.said].at(-1);
    return make('button', { className: `person${sure ? ' sure' : ''}`, onclick: () => personPage(p.id) }, face(p.id),
      make('span', {}, make('b', { textContent: p.name }), make('small', { textContent: sure ? 'Você desconfia' : game.cleared.includes(p.id) ? 'O lagarto fugiu: não era' : last?.title ?? 'Nada anotado ainda' })));
  };
  book('pessoas', [
    make('p', { className: 'note', textContent: 'Joaquim ouviu a porta destas pessoas antes de clarear. Todas têm um segredo. Uma tem algo que ninguém explica.' }),
    ...all.filter(p => p.door).map(row),
    all.some(p => !p.door) && make('h3', { textContent: 'Outros moradores' }), ...all.filter(p => !p.door).map(row),
  ]);
}
function personPage(id) {
  const p = game.people().find(x => x.id === id) ?? { id, name: game.first(id), about: [], said: [], door: false };
  const picked = new Set(), list = [...p.about, ...p.said], sure = game.accused?.id === id;
  const note = make('p', { textContent: list.length > 1 ? 'Toque em duas pistas para comparar.' : 'Pergunte aos vizinhos e siga de longe para saber mais.' });
  const compare = make('button', { className: 'main soft', disabled: true, textContent: 'Comparar', onclick: () => {
    const pair = game.compare(...picked);
    keep();
    personPage(id);
    $('sheet').querySelector(`[data-pair="${pair.a}+${pair.b}"]`)?.scrollIntoView({ block: 'center' });
  } });
  const doubt = p.door && make('button', { className: 'main', disabled: true, textContent: `Desconfiar de ${p.name}`, onclick: () => {
    const { ok, text } = game.accuse(id, [...picked]);
    if (!ok) { note.textContent = text; return; }
    sound.play('tensao', .5);
    keep();
    personPage(id);
    toast(text, 3600);
  } });
  const nodes = new Map(), piece = clue => {
    const node = card(clue, { ariaPressed: 'false', onclick: () => {
      if (picked.has(clue.id)) picked.delete(clue.id);
      else { if (picked.size > 1) picked.delete([...picked][0]); picked.add(clue.id); }
      for (const [key, n] of nodes) n.ariaPressed = String(picked.has(key));
      compare.disabled = picked.size !== 2;
      if (doubt) doubt.disabled = picked.size !== 2;
      note.textContent = picked.size === 2 ? `Desconfio de ${p.name} porque ${[...picked].map(k => `«${game.evidence(k).title}»`).join(' e ')}.` : 'Toque em duas pistas para comparar.';
      if (picked.size === 2 && !doubt) note.textContent = 'Comparar as duas?';
    } });
    nodes.set(clue.id, node);
    return node;
  };
  const pairs = game.pairs.filter(x => [x.a, x.b].every(k => list.some(c => c.id === k)));
  book('pessoas', [
    make('button', { className: 'back', textContent: '‹ Todas as pessoas', onclick: peoplePage }),
    sure && make('section', { className: 'ask' }, make('p', { textContent: `Desconfio de ${p.name} porque ${game.accused.evidence.map(k => `«${game.evidence(k).title}»`).join(' e ')}.` }), make('p', { className: 'note', textContent: game.holding ? `Leve o lagarto até ${p.name}.` : 'Falta o lagarto rosa para ter certeza.' })),
    ...pairs.map(x => { const n = make('p', { className: `verdict ${x.kind}`, textContent: game.verdict(x) }); n.dataset.pair = `${x.a}+${x.b}`; return n; }),
    p.about.length && make('h3', { textContent: `O que se sabe de ${p.name}` }), ...p.about.map(piece),
    p.said.length && make('h3', { textContent: `O que ${p.name} disse` }), ...p.said.map(piece),
    !list.length && make('p', { textContent: `Você ainda não sabe nada de ${p.name}.` }),
  ], list.length ? make('div', {}, note, make('div', { className: 'pair' }, compare, doubt)) : null, p.name);
}

const written = {}; // lacunas preenchidas e ainda não aceitas, por frase
function islandPage() {
  const open = game.ilha.questions(), nodes = [];
  if (!open.length) nodes.push(make('p', { textContent: 'A vila diz que é o galo. Ninguém explica por quê.' }), make('p', { className: 'note', textContent: game.ilha.step() }));
  for (const q of open) {
    nodes.push(make('h3', { textContent: q.title }), ...q.parts.map(phrase));
    if (q.notes.length) nodes.push(make('details', {}, make('summary', { textContent: 'O que você já sabe' }), ...q.notes.map(n => make('article', { className: 'piece' }, make('b', { textContent: n.title }), make('span', { textContent: n.description }), make('small', { textContent: `Dia ${n.day} · ${n.from}` })))));
  }
  if (open.length) nodes.push(make('h3', { textContent: 'Próximo passo' }), make('p', { textContent: game.ilha.step() }));
  book('ilha', nodes);
}
function phrase(part) {
  const box = make('section', { className: `phrase${part.solved ? ' solved' : ''}` });
  box.append(make('p', { className: 'village' }, 'A vila diz: ', make(part.solved ? 's' : 'span', { textContent: part.village })));
  if (part.solved) {
    box.append(make('p', { className: 'ink' }, ...part.text.map(t => typeof t === 'string' ? t : make('b', { textContent: WORDS[Object.keys(t)[0]][1] }))));
    return box;
  }
  const answers = blanks(part), mine = written[part.id] ??= answers.map(() => null), choice = make('div', { className: 'words' }), note = make('p', { className: 'note', hidden: true });
  const go = make('button', { className: 'main soft', textContent: 'Escrever no caderno', disabled: mine.includes(null), onclick: () => {
    if (!game.solve(part.id, mine)) { note.textContent = 'A história ainda não fecha assim. Nada se perdeu: troque uma palavra ou procure mais.'; note.hidden = false; return; }
    delete written[part.id];
    sound.play('galo', .25);
    refresh(); keep(); islandPage();
    toast(game.topics({ type: 'character', id: 'joaquim' }).some(t => /^m-/.test(t.id) && t.free && !t.done) ? 'Agora faz sentido. Joaquim vai querer ouvir isso.' : 'Agora faz sentido.', 4200);
  } });
  let at = 0;
  box.append(make('p', { className: 'ink' }, ...part.text.map(t => {
    if (typeof t === 'string') return t;
    const i = at++, blank = make('button', { className: 'blank', textContent: mine[i] ? WORDS[mine[i]][1] : '', ariaLabel: mine[i] ? WORDS[mine[i]][1] : 'Lacuna: escolher palavra', onclick: () => {
      box.querySelectorAll('.blank').forEach(b => { b.ariaExpanded = String(b === blank); });
      choice.replaceChildren(...game.ilha.words4(answers[i]).map(w => make('button', { textContent: WORDS[w][1], ariaPressed: String(mine[i] === w), onclick: () => {
        mine[i] = w;
        blank.textContent = blank.ariaLabel = WORDS[w][1];
        blank.ariaExpanded = 'false';
        choice.replaceChildren();
        note.hidden = true;
        go.disabled = mine.includes(null);
      } })));
      if (!choice.childElementCount) choice.append(make('p', { className: 'note', textContent: 'Você ainda não ouviu nada que caiba aqui.' }));
    } });
    return blank;
  })), choice, note, go);
  return box;
}

function giving() {
  mode = 'sheet';
  const person = game.person(talkTo.id), name = game.first(person.id), picked = new Set();
  if (game.accused?.id === person.id) return sheet(`Entregar a ${name}?`, [
    make('p', { textContent: `Você desconfia de ${name} porque:` }), ...game.accused.evidence.map(id => card(game.evidence(id))),
    make('p', { className: 'note', textContent: `Se não for ${name}, o lagarto foge e o dia perde ${game.cost(data.clock.wrongDeliveryCost)}.` }),
  ], make('button', { className: 'main', textContent: 'Entregar o lagarto', onclick: () => deliverTo(person, game.accused.evidence) }));
  const about = game.clues().filter(c => c.about === name), nodes = about.map(clue => card(clue, { ariaPressed: 'false', onclick: () => {
    if (picked.has(clue.id)) picked.delete(clue.id);
    else { if (picked.size > 1) picked.delete([...picked][0]); picked.add(clue.id); }
    nodes.forEach((n, i) => { n.ariaPressed = String(picked.has(about[i].id)); });
  } }));
  sheet(`Entregar a ${name}?`, [
    make('p', { textContent: about.length ? `Por que ${name}? Marque até duas pistas, ou entregue por palpite.` : `Você não sabe nada de estranho sobre ${name}. Será um palpite.` }),
    make('p', { className: 'note', textContent: `Se não for ${name}, o lagarto foge e o dia perde ${game.cost(data.clock.wrongDeliveryCost)}.` }), ...nodes,
  ], make('button', { className: 'main', textContent: 'Entregar o lagarto', onclick: () => deliverTo(person, [...picked]) }));
}
function deliverTo(person, evidence) {
  const result = game.give(person.id, evidence);
  $('sheet').hidden = true;
  $('talk').hidden = true;
  $('hud').hidden = false;
  talkTo = null;
  mode = 'walk';
  if (!result.correct) { lizard.group.visible = false; clearBait(); }
  refresh();
  keep();
  if (game.day.over) return finish();
  if (dusk()) return;
  toast(`${person.name.split(' ')[0]} não era a pessoa. ${result.feedback}`, 4200);
}

// Sinais e cenas da possessão -----------------------------------------------
// Depois de cada ação: a luz acabou, ou a possessão deu mais um sinal? Devolve true se o dia virou.
function dusk() {
  if (home) {
    if (!game.turned) return false;
    leaveHouse();
    return true;
  }
  if (game.turned) { turnPoint(); return true; }
  const sign = game.sign();
  if (!sign) {
    if (outings.some(o => o.open)) return false;
    if (depart()) return false;
    const text = game.nudge();
    if (text) { toast(text, 6500); refresh(); keep(); }
    return false;
  }
  const one = residents.get(data.possessed);
  const [spot] = Object.entries(PLACES).sort(([, a], [, b]) => Math.hypot(a[0] - one.x, a[1] - one.z) - Math.hypot(b[0] - one.x, b[1] - one.z))[0];
  setTimeout(() => {
    if (mode !== 'walk') return;
    sound.play(sign === 1 ? 'grito-longe' : 'galo-errado', 1);
    quake = sign === 1 ? .35 : .15;
    toast(sign === 1 ? `Um grito ao longe, perto de: ${spot}. Todos fingem que não ouviram. Agora você pode olhar as pessoas de perto.` : 'O galo canta fora de hora. Quem está possuído já não consegue ficar parado.', 7000);
  }, 700);
  refresh();
  keep();
  return false;
}
// Dois suspeitos saem sozinhos ao mesmo tempo, cada um para um lado. Só dá para seguir um.
function depart() {
  const who = game.outing();
  if (!who) return false;
  // Quem ainda voltava da saída anterior continua o caminho, ou sai de novo com a mesma casa.
  outings = [...outings.filter(o => !who.includes(o.id)), ...who.map(id => new Outing(id, residents.get(id), OUTINGS[id].to, outings.find(o => o.id === id)?.home))];
  const names = who.map(id => game.person(id).name.split(' ')[0]);
  toast(`${names.join(' e ')} ${names.length > 1 ? 'saíram andando, para lados diferentes' : 'saiu andando'}, sem dizer aonde. ${names.length > 1 ? 'Siga só uma pessoa, de longe' : 'Vá atrás, de longe'}${game.flows ? '' : ': não gasta luz'}.`, 7000);
  refresh();
  return true;
}
function followOutings(dt) {
  for (const o of [...outings]) {
    const name = game.person(o.id).name.split(' ')[0], r = o.actor, news = o.update(dt, player);
    if (o.phase === 'act' && r.odd && Math.random() < dt * .5) r.jolt = .2;
    r.animate(dt);
    if (news === 'noticed') { toast(`${name} percebeu você e desistiu. Da próxima vez, fique mais longe.`, 4200); r.lookAt(player.x, player.z, 1); }
    if (news === 'arrived' && Math.hypot(player.x - r.x, player.z - r.z) < 24) toast(`${name} parou e olhou em volta. Veja o que faz, sem chegar perto.`, 3600);
    if (news === 'seen') return caught(o);
    if (!o.out) outings.splice(outings.indexOf(o), 1);
    if (news) closeOuting();
  }
}
// A leva termina quando ninguém mais está indo ou agindo.
function closeOuting() {
  if (!outings.some(o => o.open) && game.outing()) game.outs += 1;
  refresh();
  keep();
}
function caught(o) {
  const clue = game.witness(o.id);
  // Quem não foi seguido termina o que tinha de fazer sem testemunha.
  for (const other of outings) if (other.open) other.leave();
  closeOuting();
  talkTo = { type: 'character', id: o.id, spying: true };
  mode = 'talk';
  noted(clue);
  $('talk').hidden = false;
  $('hud').hidden = $('toast').hidden = true;
  $('who').textContent = 'De longe, sem ser visto';
  $('say').replaceChildren(make('p', { className: 'who', textContent: clue.source.label }), make('p', { className: 'line', textContent: clue.description }),
    make('p', { className: 'clue' }, make('b', { textContent: `Pista: ${clue.title}` }), make('small', { textContent: `Anotado em ${game.page(clue)}` })), make('button', { className: 'main', textContent: 'Concluir', onclick: closeTalk }));
}
// A casa por dentro -------------------------------------------------------------
function settleParty(x, z, step) {
  player.place(x, z);
  trail = [[x, z]];
  companions.forEach((c, i) => c.place(x + step[i][0], z + step[i][1]));
  snap = true;
  near = null;
}
function enterHouse() {
  if (!data.house) return toast('Rosa trancou a porta hoje. Não há nada para ver aqui.');
  if (!game.done.has('c-convite')) return toast(game.done.has('d-joaquim') ? 'A porta está encostada. Melhor falar com Rosa antes.' : 'A porta está encostada. Breno: «Tem um velho no cais querendo falar com a gente, Nilão.»', 3800);
  if (game.shut()) return toast('Artur trancou a porta. Volte mais tarde.');
  if (performance.now() < (enterHouse.wait ?? 0)) return toast('Artur está lá dentro. Espere ele sair.');
  home = { t: 0, warned: false };
  settleParty(ROOM.x + ROOM.entry[0], ROOM.z + ROOM.entry[1], [[-.45, -.75], [-.35, 1.1]]);
  yaw = Math.PI;
  player.turn(Math.PI / 2);
  sound.play('impacto', .15, .8);
  refresh();
  if (game.left(HOME)) toast('Breno: «A gente fica na porta, Nilão. Olha tudo, mas olha rápido.»', 3600);
}
function leaveHouse() {
  const caught = home.caught, fled = home.warned && !caught, rest = game.left(HOME);
  if (caught) { const a = residents.get('artur'); a.place(...caught); a.goal = null; }
  if (fled) { game.choices.artur = 'escapou'; enterHouse.wait = performance.now() + 15000; }
  home = null;
  settleParty(...ROOM.outside, [[-.9, .5], [.9, .6]]);
  yaw = 0;
  player.turn(0);
  sound.play('impacto', .15, .8);
  refresh();
  keep();
  if (dusk()) return;
  if ($('toast').hidden || caught || fled) toast(caught ? 'A chave gira duas vezes. Artur vai se lembrar disso.' : fled ? `Artur entra e não vê vocês. ${rest ? 'Dá para voltar daqui a pouco.' : ''}` : rest ? 'Breno: «Ficou coisa sem olhar lá dentro, Nilão.»' : 'Lara: «Acho que aqui já deu, gênio.»', 4200);
}
// O tempo só corre enquanto Nilo anda pela casa. Artur vem uma vez por dia, com aviso.
const WARN = 16, ARRIVE = 27;
function haunt(dt) {
  if (game.choices.artur || hunt || outings.some(o => o.id === 'artur')) return;
  const before = home.t;
  home.t += dt;
  if (home.warned && Math.floor(before / .62) !== Math.floor(home.t / .62)) sound.play('impacto', .05 + (home.t - WARN) * .012, .7);
  if (!home.warned && home.t > WARN) {
    home.warned = true;
    refresh();
    toast('Breno: «Passos. É o Artur, Nilão! Sai pela porta, agora!»', 5200);
  }
  if (home.t < ARRIVE) return;
  const artur = residents.get('artur');
  game.choices.artur = 'pegou';
  game.choose('casa', 'pego');
  game.choices.volta = game.spent + 2;
  home.caught = [artur.x, artur.z];
  artur.place(ROOM.x - ROOM.hw + .5, ROOM.z + 1.05);
  artur.lookAt(player.x, player.z, 1);
  sound.play('impacto', .5, .6);
  talkTo = { type: 'character', id: 'artur' };
  mode = 'talk';
  $('talk').hidden = false;
  $('hud').hidden = $('toast').hidden = true;
  $('who').textContent = 'Artur Marçal';
  const line = n => $('say').replaceChildren(make('p', { className: 'who', textContent: 'Artur' }), make('p', { className: 'line', textContent: CAUGHT[n] }), make('button', { className: 'main', textContent: n ? 'Sair' : 'Continuar', onclick: () => n ? closeTalk() : line(1) }));
  line(0);
}
const kit = {
  scene, get eye() { return goalEye; }, get aim() { return goalAim; }, get player() { return player; }, get companions() { return companions; },
  cut() { snap = true; }, black(on) { $('black').classList.toggle('on', on); }, shake(k) { quake = k; },
  caption(text) { $('caption').textContent = text; $('caption').hidden = !text; },
};
function run(shot, then) {
  cut = { ...shot, t: 0, step: 0, then };
  mode = 'scene';
  near = null;
  snap = true;
  world.shown = null;
  for (const t of things.values()) t.mark.layers.set(1);
  $('hud').hidden = $('toast').hidden = $('talk').hidden = true;
  $('skip').hidden = false;
  $('red').classList.toggle('on', Boolean(shot.red));
}
function endCut() {
  const { then, end } = cut;
  cut = null;
  quake = 0;
  $('skip').hidden = true;
  $('red').classList.remove('on');
  kit.black(false);
  kit.caption('');
  world.shown = null;
  snap = true;
  then(end());
}
$('skip').onclick = () => { if (cut) endCut(); };
function rollCut(dt) {
  cut.t += dt;
  while (cut.beats[cut.step] && cut.beats[cut.step][0] <= cut.t) cut.beats[cut.step++][1]();
  cut.tick(cut.t, dt);
  cut.cast.forEach(a => { if (!a.fallen) a.animate(dt); });
  if (cut.t >= cut.length) endCut();
}
function prologue() {
  const dark = cache.get('marinheiro'), sailor = new Actor('marinheiro', dark), shade = new Actor('vulto', dark);
  shade.body.traverse(n => { if (n.isMesh) n.material = new THREE.MeshBasicMaterial({ color: '#0d0b1c' }); });
  scene.add(sailor.group, shade.group);
  for (const r of residents.values()) r.group.visible = false;
  player.place(6, 35); player.turn(Math.PI);
  companions.forEach((c, i) => { c.place(5.1 + i * 1.8, 36); c.turn(Math.PI); });
  $('hud').hidden = true;
  run(eve(kit, sailor, shade), () => {
    for (const r of residents.values()) r.group.visible = true;
    player.place(6, 32);
    companions.forEach((c, i) => c.place(player.x + (i ? .9 : -.9), player.z + 1.2));
    sound.play('galo', .6);
    opening();
  });
}
// O grito revela a pessoa. Sobra correr até o largo, sem poder impedir.
function turnPoint() {
  outings = [];
  const one = residents.get(data.possessed), victim = residents.get(game.doomed()), name = one => game.person(one.id).name.split(' ')[0];
  lizard.group.visible = false;
  run(scream(kit, one, name(one)), () => {
    victim.place(...SPOT.victim);
    victim.turn(-Math.PI / 2);
    hunt = { t: 0, next: 4, one, victim, name: name(one) };
    // Quem não é nem a vítima nem a pessoa possuída corre para dentro de casa.
    for (const r of residents.values()) if (r !== one && r !== victim) {
      const [, x, z] = [...HOUSES].sort((a, b) => Math.hypot(a[1] - r.x, a[2] - r.z) - Math.hypot(b[1] - r.x, b[2] - r.z))[0];
      r.flee = [x, z];
    }
    mode = 'walk';
    $('hud').hidden = false;
    refresh();
    toast('As portas batem, uma por uma. Ninguém vem ajudar.', 5000);
  });
}
function chase(dt) {
  hunt.t += dt;
  const { one, victim } = hunt, far = Math.hypot(player.x - one.x, player.z - one.z);
  if ((hunt.next -= dt) < 0) { hunt.next = 5.5; sound.play('grito', Math.min(1, 9 / Math.max(6, far)), .9 + Math.random() * .16); quake = Math.min(.4, 4 / far); }
  for (const r of residents.values()) {
    if (r === one || r === victim) { r.speed = 0; r.animate(dt); continue; }
    if (!r.group.visible) continue;
    const dx = r.flee[0] - r.x, dz = r.flee[1] - r.z, d = Math.hypot(dx, dz);
    r.speed = 3.8;
    r.face(Math.atan2(dx, dz), dt);
    if (r.step(dx / d * 3.8 * dt, dz / d * 3.8 * dt) < dt || d < 3 || hunt.t > 12) r.group.visible = false;
    else r.animate(dt);
  }
  if (far > 7.5 && hunt.t < 24) return;
  kit.black(true);
  const both = [one, victim].map(r => game.person(r.id).name.split(' ')[0]);
  for (const r of residents.values()) if (r !== one && r !== victim) r.group.visible = false;
  player.group.visible = false;
  companions.forEach(c => { c.group.visible = false; });
  run(attack(kit, one, victim, both), pool => { remains = pool; player.group.visible = true; hunt = null; finish(); });
}

function finish() {
  const end = game.settle() ?? game.sunset;
  if (!end) return;
  mode = 'end';
  $('hud').hidden = true;
  const cured = end.outcome === 'cured', person = residents.get(cured ? data.possessed : end.victim);
  past = { ...past, [dayNumber]: { who: data.possessed, outcome: end.outcome, victim: end.victim, name: end.victim && game.person(end.victim).name }, ilha: game.ilha.save(), choices: game.choices };
  stage = cured ? person : 'night';
  if (cured) { lizard.group.visible = true; lizard.goal = null; } else lizard.group.visible = false;
  sound.loop('drone', 0);
  const last = [...game.log.events].reverse().find(e => e.type === 'deliver' && e.correct);
  const wrong = game.day.wrongDeliveries;
  const proof = cured ? (last?.result === 'sustentada' ? 'Você provou a escolha com as pistas. ' : 'Foi um palpite, sem pistas que o sustentassem. ') : 'O que estava dentro da pessoa saiu. Amanhã será outra. ';
  const erros = wrong === 1 ? ' e 1 entrega errada' : wrong ? ` e ${wrong} entregas erradas` : '';
  const actions = [];
  if (dayNumber < 3) actions.push(make('button', { className: 'main', textContent: `Seguir para o Dia ${dayNumber + 1}`, onclick: () => again(dayNumber + 1) }));
  actions.push(make('button', { className: actions.length ? 'plain' : 'main', textContent: `Jogar o Dia ${dayNumber} com outro culpado`, onclick: () => again(dayNumber) }));
  const other = PACES.find(p => p[0] !== game.pace);
  actions.push(make('button', { className: 'plain', textContent: `Jogar o Dia ${dayNumber} com o tempo ${other[0] === 'acao' ? 'por ação' : 'de relógio corrido'}`, onclick: () => { setPace(other[0]); again(dayNumber); } }));
  const copy = make('button', { className: 'plain', textContent: 'Copiar registro da partida', onclick: async () => {
    try { await navigator.clipboard.writeText(game.report()); copy.textContent = 'Registro copiado'; } catch { copy.textContent = 'Este aparelho não deixou copiar'; }
  } });
  $('sheet').className = 'see';
  $('sheet').replaceChildren(make('div', { id: 'end' },
    make('h2', { textContent: game.ilha.done('saida') && dayNumber === 3 ? (cured ? 'Hoje ninguém morre, e você entendeu a ilha.' : 'Ninguém impediu, mas você entendeu a ilha.') : cured ? 'Hoje ninguém morre.' : 'Ninguém impediu.' }), make('p', { textContent: end.text }),
    make('p', { className: 'note', textContent: `${proof}${game.clues().length === 1 ? '1 pista reunida' : `${game.clues().length} pistas reunidas`}${erros}.` }),
    make('p', { className: 'note', textContent: `Tempo ${game.flows ? 'de relógio corrido' : 'por ação'}: a partida levou ${Math.max(1, Math.round(game.played / 60))} min.` }),
    make('p', { className: 'note', textContent: `A ilha: ${game.ilha.summary().join(' ') || 'você ainda não perguntou o que aconteceu aqui.'}` }), ...actions, copy));
  $('sheet').hidden = false;
  keep();
  record();
}
function again(number) {
  again.asked = true;
  $('sheet').hidden = true;
  $('title').hidden = false;
  start(number).catch(fail);
}
// Guarda a partida terminada no banco da página, quando ele existe, para revisar o teste depois.
async function record() {
  try {
    const db = await window.claude?.use?.('db');
    await db?.doc(`sessoes/d${dayNumber}-${game.day.seed}`).set({ savedAt: new Date().toString(), who: data.possessed, tempo: game.pace, segundos: Math.round(game.played), ilha: [...game.ilha.solved], escolhas: game.choices, comparacoes: game.pairs.length, session: game.report() });
  } catch { /* sem permissão: o botão de copiar continua valendo */ }
}

// Mapa --------------------------------------------------------------------
const MAP = { x: -50, z: -36, w: 100, d: 80 };
let mapBase;
function drawBase() {
  mapBase = make('canvas', { width: 200, height: 160 });
  const g = mapBase.getContext('2d');
  for (let i = 0; i < 200; i++) for (let j = 0; j < 160; j++) {
    const x = MAP.x + i / 2, z = MAP.z + j / 2;
    g.fillStyle = height(x, z) < .1 ? '#3f9cab' : tint(x, z);
    g.fillRect(i, j, 1, 1);
  }
  g.fillStyle = '#a0713f';
  g.fillRect((PIER.x0 - MAP.x) * 2, (PIER.z0 - MAP.z) * 2, (PIER.x1 - PIER.x0) * 2, 40);
  g.fillStyle = '#cf5a35';
  for (const c of colliders.slice(0, HOUSES.length)) g.fillRect((c.x - c.hw - MAP.x) * 2, (c.z - c.hd - MAP.z) * 2, c.hw * 4, c.hd * 4);
}
const spots = () => [
  ...data.characters.filter(c => game.state.aliveSources.includes(c.id)).map(c => ({ name: c.name.split(' ')[0], x: residents.get(c.id).x, z: residents.get(c.id).z, lead: outings.some(o => o.id === c.id && o.open) || leads.some(l => l.target.id === c.id) })),
  ...Object.entries(places).filter(([label]) => game.things().some(t => t.place === label)).map(([label, [x, z]]) => ({ name: label, x, z, place: true, lead: leads.some(l => l.target.id === label) })),
  ...(game.lizardOut() ? [{ name: 'Lagarto', x: lizard.x, z: lizard.z, lead: true }] : []),
  ...(game.lizardOut() && !game.items.has('laranja') ? [{ name: 'Laranjas', x: crate.position.x, z: crate.position.z, lead: true }] : []),
];
function minimap() {
  const g = $('map').getContext('2d'), k = 96 / MAP.w, at = p => [(p.x - MAP.x) * k, (p.z - MAP.z) * k];
  g.drawImage(mapBase, 0, 0, 96, 77);
  for (const p of spots()) { g.fillStyle = p.lead ? '#ff4f76' : p.place ? '#fff4df' : '#232547'; const [x, y] = at(p), s = p.lead ? 5 : 3; g.fillRect(x - s / 2, y - s / 2, s, s); }
  const [px, pz] = where(), [x, y] = at({ x: px, z: pz });
  g.save(); g.translate(x, Math.min(74, y)); g.rotate(-player.yaw); g.fillStyle = '#ffdf6b'; g.strokeStyle = '#232547';
  g.beginPath(); g.moveTo(0, 6); g.lineTo(4, -4); g.lineTo(-4, -4); g.closePath(); g.fill(); g.stroke(); g.restore();
}
function bigMap() {
  const box = make('div', { id: 'bigmap' });
  const canvas = make('canvas', { width: 200, height: 160 });
  canvas.getContext('2d').drawImage(mapBase, 0, 0);
  const g = canvas.getContext('2d');
  for (const s of spots()) { g.fillStyle = s.lead ? '#ff4f76' : s.place ? '#fff4df' : '#232547'; g.fillRect((s.x - MAP.x) * 2 - 1.5, (s.z - MAP.z) * 2 - 1.5, 3, 3); }
  box.append(canvas);
  const used = [];
  const label = (p, className) => {
    const s = make('span', { textContent: p.name, className });
    // Rótulos vizinhos descem um degrau para não se cobrirem.
    let left = Math.min(88, Math.max(12, (p.x - MAP.x) / MAP.w * 100)), top = Math.min(95, (p.z - MAP.z) / MAP.d * 100);
    const half = p.name.length * 1.05 + 2;
    const base = top, clash = () => used.some(u => Math.abs(u.left - left) < u.half + half && Math.abs(u.top - top) < 6.6);
    for (let i = 1; i < 20 && (clash() || top > 96 || top < 3); i++) top = base + (i % 2 ? 1 : -1) * Math.ceil(i / 2) * 6.7;
    used.push({ left, top, half });
    s.style.left = `${left}%`; s.style.top = `${top}%`;
    box.append(s);
  };
  spots().filter(p => p.lead).forEach(p => label(p, 'lead'));
  label({ name: 'Nilo', x: where()[0], z: where()[1] }, 'you');
  const rest = spots().filter(p => !p.lead).map(p => p.name).join(', ');
  book('mapa', [box, make('h3', { textContent: 'Para seguir' }), ...leads.map(l => make('p', { className: 'note', textContent: l.text })), make('h3', { textContent: 'Também na ilha' }), make('p', { className: 'note', textContent: `${rest}.` })]);
}
$('map').onclick = bigMap;
$('map').onkeydown = e => { if (e.key === 'Enter') bigMap(); };
$('book').onclick = notebook;
$('objective').onclick = () => { $('objective').ariaExpanded = String($('objective').ariaExpanded !== 'true'); };

// Toque e teclado ---------------------------------------------------------
const grip = { id: null, x: 0, y: 0 };
$('hands-stage').addEventListener('pointerdown', e => { if (held && grip.id === null && e.target === $('hands-stage')) { Object.assign(grip, { id: e.pointerId, x: e.clientX, y: e.clientY }); $('hands-stage').setPointerCapture(e.pointerId); } });
$('hands-stage').addEventListener('pointermove', e => { if (e.pointerId === grip.id && held) { held.turn(e.clientX - grip.x, e.clientY - grip.y); grip.x = e.clientX; grip.y = e.clientY; } });
for (const type of ['pointerup', 'pointercancel']) $('hands-stage').addEventListener(type, e => { if (e.pointerId === grip.id) grip.id = null; });
const stick = { id: null, x: 0, y: 0, dx: 0, dy: 0 }, look = { id: null, x: 0, y: 0 }, keys = new Set();
const view = $('view');
view.addEventListener('pointerdown', e => {
  if (mode !== 'walk') return;
  view.setPointerCapture(e.pointerId);
  if (e.pointerType !== 'mouse' && e.clientX < innerWidth * .5 && stick.id === null) {
    Object.assign(stick, { id: e.pointerId, x: e.clientX, y: e.clientY, dx: 0, dy: 0 });
    Object.assign($('stick').style, { left: `${Math.max(4, e.clientX - 58)}px`, top: `${Math.min(innerHeight - 120, e.clientY - 58)}px`, bottom: 'auto' });
  } else if (look.id === null) Object.assign(look, { id: e.pointerId, x: e.clientX, y: e.clientY });
});
view.addEventListener('pointermove', e => {
  if (e.pointerId === stick.id) {
    const dx = e.clientX - stick.x, dy = e.clientY - stick.y, d = Math.hypot(dx, dy), k = Math.min(1, d / 48) / (d || 1);
    stick.dx = dx * k; stick.dy = dy * k;
    $('stick').firstElementChild.style.transform = `translate(${stick.dx * 42}px,${stick.dy * 42}px)`;
  } else if (e.pointerId === look.id && !home) {
    yaw -= (e.clientX - look.x) * .0075;
    pitch = Math.min(.95, Math.max(.06, pitch + (e.clientY - look.y) * .005));
    look.x = e.clientX; look.y = e.clientY;
    dragged = 1.6;
  }
});
const release = e => {
  if (e.pointerId === stick.id) { stick.id = null; stick.dx = stick.dy = 0; $('stick').removeAttribute('style'); $('stick').firstElementChild.style.transform = ''; }
  if (e.pointerId === look.id) look.id = null;
};
view.addEventListener('pointerup', release);
view.addEventListener('pointercancel', release);
addEventListener('blur', () => keys.clear());
addEventListener('keyup', e => keys.delete(e.key.toLowerCase()));
addEventListener('keydown', e => {
  const key = e.key.toLowerCase();
  if (mode === 'walk') {
    keys.add(key);
    if (key.startsWith('arrow')) e.preventDefault();
    if (key === 'e' && near) act();
    if (key === 'c') notebook();
    if (key === 'm') bigMap();
  } else if (mode === 'hands' && held && key.startsWith('arrow')) {
    e.preventDefault();
    held.turn(key === 'arrowleft' ? -30 : key === 'arrowright' ? 30 : 0, key === 'arrowup' ? -30 : key === 'arrowdown' ? 30 : 0);
  } else if (key === 'escape') { if (mode === 'hands') $('hands-close').click(); else if (mode === 'talk') closeTalk(); else if (mode === 'sheet') closeSheet(); }
});
function input() {
  const k = (...names) => names.some(n => keys.has(n)) ? 1 : 0;
  let x = stick.dx + k('d', 'arrowright') - k('a', 'arrowleft'), y = stick.dy + k('s', 'arrowdown') - k('w', 'arrowup');
  const d = Math.hypot(x, y);
  if (d < .12) return { x: 0, y: 0, d: 0 };
  const slow = keys.has('shift') ? .45 : 1;
  return { x: x / d, y: y / d, d: Math.min(1, d) * slow };
}

function findNear() {
  if (hunt) return null;
  let best = null;
  const offer = (target, x, z, reach, text) => {
    const gap = Math.hypot(player.x - x, player.z - z) / reach;
    // Entre dois vizinhos, vale o que está à frente de Nilo.
    const d = gap * (1.35 - .35 * Math.cos(Math.atan2(x - player.x, z - player.z) - player.yaw));
    if (gap < 1 && (!best || d < best.d)) best = { ...target, d, text };
  };
  if (game.lizardOut() && lizard.group.visible) {
    if (lizard.eating) offer({ type: 'lizard' }, lizard.x, lizard.z, 1.8, 'Pegar o lagarto');
    else if (game.items.has('laranja') && !bait && Math.hypot(player.x - lizard.x, player.z - lizard.z) < 13) best = { type: 'bait', d: .8, text: 'Pôr a laranja no chão' };
  }
  if (best?.type === 'lizard') return best;
  if (home) {
    const open = new Set(game.things().map(t => t.id));
    for (const t of things.values()) if (t.inside && open.has(t.id)) offer({ type: 'thing', id: t.id }, t.x, t.z, 1.5, game.interaction(t.id).title);
    if (!best || home.warned) offer({ type: 'exit' }, ROOM.x - ROOM.hw, ROOM.z + 1.05, 1.5, 'Sair da casa');
    return best;
  }
  offer({ type: 'enter' }, ...ROOM.door, 1.7, 'Entrar na casa de Rosa');
  for (const d of DOORS) offer({ type: 'door', id: d.i }, d.x, d.z, 1.3, 'Bater à porta');
  if (!game.items.has('laranja') && !game.holding) offer({ type: 'fruit' }, crate.position.x, crate.position.z, 2, 'Pegar uma laranja');
  for (const [id, r] of residents) if (r.group.visible) offer({ type: 'character', id }, r.x, r.z, 2.6, `Falar com ${game.person(id).name.split(' ')[0]}`);
  for (const t of things.values()) if (t.group.visible) offer({ type: 'thing', id: t.id }, t.x, t.z, 1.9, game.interaction(t.id).title);
  return best;
}
function act() {
  if (!near) return;
  if (near.type === 'thing') return doThing(near.id);
  if (near.type === 'enter') return enterHouse();
  if (near.type === 'exit') return leaveHouse();
  if (near.type === 'door') return toast(['Trancada. Depois do grito, ninguém abre para visita.', 'Ninguém atende. Hoje não há o que ver aqui.', 'Uma tranca corre do lado de dentro. Aqui não vão abrir.'][near.id % 3]);
  if (near.type === 'bait') return layBait();
  if (near.type === 'fruit') { game.take('laranja'); toast('Laranja no bolso. Rita vai anotar.'); refresh(); keep(); return; }
  if (near.type !== 'lizard') return openTalk(near);
  if (!game.catchLizard()) return;
  game.drop('laranja');
  clearBait();
  toast('Você pegou o lagarto. Agora decida a quem entregar.', 3600);
  refresh();
  keep();
  dusk();
}
$('act').onclick = act;

// Câmera e nomes ----------------------------------------------------------
const eye = new THREE.Vector3(), aim = new THREE.Vector3(), goalEye = new THREE.Vector3(), goalAim = new THREE.Vector3();
let snap = true;
function clearDistance(from, dir, wantedDistance) {
  for (let d = .8; d < wantedDistance; d += .25) {
    const x = from.x + dir.x * d, y = from.y + dir.y * d, z = from.z + dir.z * d;
    if (y < ground(x, z) + .3 || colliders.some(c => c.hw && y < height(c.x, c.z) + c.h && Math.abs(x - c.x) < c.hw + .35 && Math.abs(z - c.z) < c.hd + .35)) return Math.max(.8, d - .3);
  }
  return wantedDistance;
}
const dir = new THREE.Vector3();
function portrait(actor, toward, low) {
  // Rosto na metade de cima da tela: o painel ocupa a de baixo.
  const y = actor.group.position.y + actor.tall, d = camera.aspect < 1 ? 2.5 : 2.2;
  dir.set(Math.sin(toward), 0, Math.cos(toward));
  goalEye.set(actor.x, y - .1, actor.z).addScaledVector(dir, d);
  goalEye.y = Math.max(goalEye.y, ground(goalEye.x, goalEye.z) + .5);
  goalAim.set(actor.x, y - low, actor.z);
}
// Celular deitado: o painel fica à direita e a cena desliza para a esquerda.
const sideways = () => innerHeight <= 480 && innerWidth > innerHeight;
let shift = 0;
function film(dt) {
  const side = sideways() && (mode === 'talk' || mode === 'end') ? 1 : 0;
  if (side !== shift) {
    shift = side;
    if (side) camera.setViewOffset(innerWidth, innerHeight, innerWidth * .26, 0, innerWidth, innerHeight);
    else camera.clearViewOffset();
  }
  player.body.visible = true;
  companions.forEach(c => { c.body.visible = true; });
  if (cut) { /* a cena já pôs a câmera no lugar */
  } else if (mode === 'title') {
    const a = performance.now() / 24000;
    goalEye.set(Math.sin(a) * 24, 13, 6 + Math.cos(a) * 26);
    goalAim.set(0, 3, 0);
    if (goalEye.distanceTo(eye) > 30) snap = true;
  } else if (stage === 'night') {
    goalEye.set(SPOT.victim[0] + .5, height(...SPOT.victim) + 4.4, SPOT.victim[1] + 7.2);
    goalAim.set(SPOT.victim[0] + .2, height(...SPOT.victim) - (sideways() ? 0 : 2.2), SPOT.victim[1] + 1.4);
  } else if (stage) {
    portrait(stage, stage.yaw + .35, sideways() ? .72 : 1.35);
    player.body.visible = false;
    companions.forEach(c => { c.body.visible = false; });
  } else if (talkTo?.type === 'character') {
    const r = residents.get(talkTo.id);
    portrait(r, Math.atan2(player.x - r.x, player.z - r.z) + .3, .72);
    player.body.visible = false;
    companions.forEach(c => { c.body.visible = false; });
  } else if (home) {
    // De cima e de frente, como uma casa de bonecas. A câmera acompanha Nilo sem passar das paredes.
    const tall = camera.aspect < 1, reach = tall ? 3.2 : 1.6;
    goalAim.set(ROOM.x + Math.max(-reach, Math.min(reach, player.x - ROOM.x)), .5, ROOM.z + (tall ? .1 : -.3));
    goalEye.copy(goalAim).add(dir.set(0, tall ? 7.6 : 6.4, tall ? 7.4 : 6.6));
  } else {
    const slope = talkTo ? .45 : pitch;
    dir.set(-Math.sin(yaw) * Math.cos(slope), Math.sin(slope), -Math.cos(yaw) * Math.cos(slope));
    goalAim.set(player.x, player.group.position.y + 1.45, player.z);
    const d = clearDistance(goalAim, dir, camera.aspect < 1 ? 6.4 : 5.6);
    goalEye.copy(goalAim).addScaledVector(dir, d);
    if (d < 1.4) player.body.visible = false;
    companions.forEach(c => { if (Math.hypot(c.x - goalEye.x, c.z - goalEye.z) < 1.3) c.body.visible = false; });
  }
  const k = snap ? 1 : 1 - Math.exp(-dt * (mode === 'walk' ? 14 : 6));
  snap = false;
  eye.lerp(goalEye, k);
  aim.lerp(goalAim, k);
  camera.position.copy(eye);
  if (quake > .01) {
    quake *= Math.exp(-dt * 1.6);
    if (!still.matches) camera.position.add(dir.set(Math.random() - .5, Math.random() - .5, Math.random() - .5).multiplyScalar(quake * .35));
  }
  camera.lookAt(aim);
}
const tags = new Map(), point = new THREE.Vector3();
function names() {
  const show = new Set();
  const tag = (id, text, x, y, z, reach, className) => {
    const d = Math.hypot(x - player.x, z - player.z);
    if (d > reach) return;
    point.set(x, y, z).project(camera);
    if (point.z > 1 || Math.abs(point.x) > 1.05 || Math.abs(point.y) > 1 || (1 - point.y) / 2 * innerHeight < 118) return;
    let node = tags.get(id);
    if (!node) { node = make('span'); $('names').append(node); tags.set(id, node); }
    if (node.textContent !== text) node.textContent = text;
    if (node.className !== className) node.className = className;
    node.style.transform = `translate(${((point.x + 1) / 2 * innerWidth).toFixed(1)}px,${((1 - point.y) / 2 * innerHeight).toFixed(1)}px) translate(-50%,-100%)`;
    show.add(id);
  };
  if (mode === 'walk') {
    const open = new Set([...things.values()].filter(t => t.group.visible).map(t => t.label));
    for (const [id, r] of residents) if (r.group.visible) { const lead = hunt ? r === hunt.one : outings.some(o => o.id === id && o.open) || leads.some(l => l.target.id === id); tag(id, game.person(id).name.split(' ')[0], r.x, r.group.position.y + r.tall + .22, r.z, lead ? 60 : 11, lead ? 'lead' : ''); }
    for (const [id, [x, z]] of Object.entries(places)) if (open.has(id)) { const lead = leads.some(l => l.target.id === id); tag(`p:${id}`, id, x, ground(x, z) + 2.5, z, lead ? 40 : 14, lead ? 'place lead' : 'place'); }
    if (game.lizardOut()) tag('lizard', 'Lagarto', lizard.x, lizard.group.position.y + .7, lizard.z, 30, 'lead');
  }
  for (const [id, node] of tags) node.hidden = !show.has(id);
}

// Laço --------------------------------------------------------------------
let before = performance.now(), ticks = 0, slow = 0, level = 0;
const still = matchMedia('(prefers-reduced-motion:reduce)');
function frame(now) {
  requestAnimationFrame(frame);
  const dt = Math.min(.05, (now - before) / 1000);
  before = now;
  if (!world || document.hidden) return;
  ticks += 1;
  if (mode === 'hands') {
    if (!held) return;
    held.draw(innerWidth, innerHeight, still.matches).forEach((p, i) => { if (!dots[i]) return; dots[i].hidden = !p; if (p) dots[i].style.transform = `translate(${p[0]}px,${p[1]}px) translate(-50%,-50%)`; });
    return;
  }
  // Aparelho lento: primeiro pixels maiores, depois sem sombras.
  if (mode === 'walk') slow = slow * .97 + (dt > .04 ? .03 : 0);
  if (slow > .7 && level < 2) { level += 1; slow = 0; if (level === 1) { pixel = 2.3; resize(); } else world.sun.castShadow = false; }
  let speed = 0;
  if (game && mode !== 'end' && mode !== 'title') game.played += dt;
  if (game && mode === 'walk') {
    if (!hunt && game.flows) { if (game.tick(dt)) { refresh(); keep(); dusk(); } else showHour(); }
  }
  if (game && mode === 'walk') {
    const move = input();
    if (move.d) {
      const heading = yaw + Math.atan2(-move.x, -move.y);
      speed = move.d * 4.9;
      const done = player.step(Math.sin(heading) * speed * dt, Math.cos(heading) * speed * dt);
      player.face(heading, dt);
      if (dragged <= 0 && !home) yaw -= move.x * dt * 1.35;
      if (done < speed * dt * .2) speed *= .3;
      const last = trail.at(-1);
      if (Math.hypot(player.x - last[0], player.z - last[1]) > .25) { trail.push([player.x, player.z]); if (trail.length > 60) trail.shift(); }
    }
    dragged -= dt;
    if (game.lizardOut() && lizard.update(dt, player, speed, bait?.at)) toast(bait ? 'O lagarto se assustou. Afaste-se da laranja e volte devagar.' : 'O lagarto foge de mãos vazias. Talvez uma fruta ajude.');
    if (outings.length && !hunt) followOutings(dt);
    if (home) haunt(dt);
    else if (!hunt && (quiet += dt) > 75) { quiet = 0; const text = game.remind(); if (text && $('toast').hidden) toast(text, 5200); }
    if (ticks % 6 === 0 && mode === 'walk') {
      near = findNear();
      $('act').hidden = !near;
      if (near && $('act').textContent !== near.text) $('act').textContent = near.text;
      minimap();
    }
  }
  if (cut) rollCut(dt);
  else if (hunt && mode === 'walk') { player.speed = speed; player.animate(dt); companions.forEach(c => c.update(dt, player, trail)); chase(dt); }
  else if (game) {
    player.speed = speed;
    player.animate(dt);
    companions.forEach(c => { if (home) { c.speed = 0; c.lookAt(player.x, player.z, dt * .5); c.animate(dt); } else c.update(dt, player, trail); });
    for (const [id, r] of residents) {
      if (home?.caught && id === 'artur') { r.speed = 0; r.animate(dt); continue; }
      const talking = talkTo?.id === id;
      if (r.fallen) continue;
      // Quem saiu sozinho segue o próprio caminho e espera enquanto há conversa ou caderno aberto.
      if (outings.some(o => o.id === id)) { if (mode !== 'walk') { r.speed = 0; r.animate(dt); } continue; }
      if (stage === r || (stage === 'night' && r.id === data.possessed)) { r.speed = 0; r.animate(dt); } else r.update(dt, talking ? player : mode === 'walk' ? player : { x: 999, z: 999 }, mode !== 'walk');
    }
    if (game.holding) {
      const side = player.yaw - 1.25;
      lizard.group.position.set(player.x + Math.sin(side) * .2, player.group.position.y + 1.36, player.z + Math.cos(side) * .2);
      lizard.group.rotation.y = player.yaw;
      lizard.group.scale.setScalar(.5);
      lizard.group.visible = player.body.visible;
    } else if (stage && stage !== 'night') {
      const f = stage.yaw + .5;
      lizard.group.position.set(stage.x + Math.sin(f) * .75, ground(stage.x, stage.z), stage.z + Math.cos(f) * .75);
      lizard.group.rotation.y = f + 2.6;
      lizard.group.scale.setScalar(.8);
    } else lizard.group.scale.setScalar(1);
    for (const t of things.values()) {
      t.mark.layers.set(mode === 'walk' ? 0 : 1);
      if (!still.matches) t.mark.rotation.y = now / 700;
    }
  }
  const moment = cut ? cut.moment : !game ? .25 : stage === 'night' ? 1.12 : hunt ? 1.02 : game.spent / data.clock.actions;
  world.update(still.matches ? 0 : dt, moment, mode === 'title' ? { x: 0, z: 2 } : player);
  if (still.matches) world.shown = moment;
  if (home) { scene.background.set('#1c1d3a'); scene.fog.color.copy(scene.background); }
  extras.forEach(a => a.animate(dt));
  film(dt);
  names();
  renderer.render(scene, camera);
}

function fail(error) {
  console.error(error);
  $('title').hidden = false;
  $('load').hidden = false;
  $('load').textContent = 'A ilha não carregou inteira. Confira a conexão e abra a página de novo.';
}
function menu() {
  const from = saved && !saved.game?.sunset ? saved : null;
  const button = (text, side, go, onclick) => make('button', { className: go ? 'go' : '', onclick }, make('span', { textContent: text }), make('small', { textContent: side }));
  $('days').replaceChildren(
    ...(from ? [button(`Continuar o Dia ${from.dia}`, 'de onde parou', true, () => start(from.dia, from).catch(fail))] : []),
    ...[1, 2, 3].map(n => button(DAYS[n], n === 1 && !from ? 'comece aqui' : '', n === 1 && !from, () => start(n).catch(fail))));
  setPace(pace);
  $('load').hidden = $('bar').hidden = true;
}
async function boot(state) {
  saved = state?.dia ? state : store.read();
  past = saved?.past ?? {};
  if (saved && saved.cast !== 6) saved = null; // partida de antes da casa por dentro
  await load([...SCENERY, 'nilo', 'lara', 'breno', 'lagarto', 'galo', 'gato', 'marinheiro']);
  samples = { idle: sampleClip(cache.get('nilo'), /idle/i, 12), walk: sampleClip(cache.get('nilo'), /walk/i, 14) };
  world = new World(scene, name => cache.get(name).scene);
  drawBase();
  player = new Actor('nilo', cache.get('nilo'), samples);
  companions = [new Companion('lara', cache.get('lara'), samples, 1.7), new Companion('breno', cache.get('breno'), samples, 2.9)];
  lizard = new Lizard(cache.get('lagarto'));
  player.place(6, 32);
  player.turn(Math.PI);
  companions.forEach((c, i) => c.place(5.2 + i * 1.6, 34));
  scene.add(player.group, lizard.group, ...companions.map(c => c.group));
  for (const [name, x, z, tall] of [['galo', -4, 9, .62], ['gato', 4.2, -2.5, .42]]) {
    const gltf = cache.get(name), [px, pz] = free(x, z), animal = { group: gltf.scene, mixer: new THREE.AnimationMixer(gltf.scene) };
    const box = new THREE.Box3().setFromObject(gltf.scene);
    animal.group.scale.setScalar(tall / (box.max.y - box.min.y));
    animal.group.position.set(px, ground(px, pz), pz);
    animal.group.rotation.y = x;
    animal.group.traverse(n => { n.frustumCulled = false; });
    animal.mixer.clipAction(gltf.animations.find(a => /idle/i.test(a.name))).play();
    animal.animate = dt => animal.mixer.update(dt);
    extras.push(animal);
    scene.add(animal.group);
  }
  menu();
}
requestAnimationFrame(frame);
addEventListener('pointerdown', sound.wake);
addEventListener('keydown', sound.wake);
const mute = () => { $('sound').textContent = sound.enabled() ? 'Som' : 'Sem som'; $('sound').ariaPressed = String(sound.enabled()); };
$('sound').onclick = () => { sound.toggle(); mute(); };
mute();
// Acesso para o teste automático.
window.freyja = { get game() { return game; }, get player() { return player; }, get residents() { return residents; }, get lizard() { return lizard; }, get mode() { return mode; }, get cut() { return cut; }, get hunt() { return hunt; }, get outings() { return outings; }, dusk, get places() { return places; }, get things() { return things; }, get held() { return held; }, get bait() { return bait; }, get home() { return home; }, enterHouse, leaveHouse, get near() { return near; }, info: renderer.info, set yaw(v) { yaw = v; } };
const hot = window.claude?.hot;
hot?.snapshot?.(() => snapshot() ?? {});
if (hot?.ready) hot.ready(state => boot(state).catch(fail));
else boot(hot?.data).catch(fail);
