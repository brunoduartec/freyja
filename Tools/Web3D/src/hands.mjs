// Coisas para fazer com as mãos no teste 3D: objetos que giram e se examinam, consertos e encaixes.
// Proposta de 31/12, pedida pelo Bruno ("não só ficar falando"). Sem regras de jogo aqui: quem chama decide o que cada gesto vale.
import * as THREE from 'three';

const F = 1, B = -1; // frente e verso
// Cada ponto: [x, y, lado]. A ordem segue as falas da interação.
const paper = (front, spots, more = {}) => ({ kind: 'paper', front, spots, ...more });
const book = (left, right, spots) => ({ kind: 'book', left, right, spots });
export const THINGS = {
  1: {
    'i-e01': paper(['EMBARQUE', '', 'Ivo Batista', '', 'Tarde do', 'terceiro dia', '', '              ✓'], [[0, .12, F], [.22, -.36, F]]),
    'i-e04': book(['14   30', '15   30', '16   31', '     ═══', '17   30', '18   30'], ['Artur M.', '', 'chegadas', 'e partidas'], [[-.3, .12, F], [-.3, -.12, F]]),
    'i-e07': { kind: 'photo', back: ['Todos os que', 'dividiam', 'a água.', '', '     Amélia'], spots: [[-.36, -.06, F], [0, .05, B]] },
    'i-e08': { kind: 'slab', spots: [[.05, .16, F], [-.2, -.22, B]], take: 'laje' },
    'i-e10': { kind: 'net', tag: ['Celina', '16'], spots: [[.3, -.1, F], [.3, -.1, B]], choice: 'rede' },
    'i-e11': paper(['hoje', '', 'em terra:', '33', '', 'Raul', 'Lídia', 'Marina'], [[0, .2, F], [-.1, -.2, F]], { torn: true }),
    'i-e16': book(['barco   noite', 'Aurora  a bordo', 'S. Pedro a bordo'], ['em terra', '', '30', '30'], [[-.3, .1, F], [.3, -.05, F]]),
    'i-e20': { kind: 'rock', spots: [[0, .1, F], [.3, -.12, F]] },
    'i-nuno-2': paper(['Ivo,', '', 'eu queria', 'dizer que', '~~~~~~'], [[0, 0, F]], { crumpled: true }),
    'i-rita-2': paper(['RECADOS', '', '~~~~~~~~~', '~~~~~', '~~~~~~~~'], [[0, 0, F]]),
  },
  2: {
    'i-e06': paper(['Luana'], [[-.2, .1, F], [.1, -.05, F]], { wide: true, strike: 0 }),
    'i-e19': book(['Embarque', 'Ivo Batista', '3º dia, tarde'], ['L. pediu', 'um dia'], [[-.3, .1, F], [.3, .05, F]]),
  },
  3: {
    'i-e01': { kind: 'case', spots: [[0, -.02, F], [0, .42, F]] },
    'i-e09': paper(['Come', 'e me', 'responde.', '', 'Tua mãe.'], [[0, .1, F], [0, -.1, B]], { back: ['~~~~~~', '~~~~', '~~~~~~~', '', 'Mãe, meu pai', 'não é doido.'] }),
    'i-e15': book(['barco   noite', 'Aurora  a bordo'], ['em terra', '', '30'], [[-.3, .1, F], [.3, -.05, F]]),
    'i-ines-2': paper(['~~~~~ 02h', '~~~~~ 03h', '~~~~~ 04h', '~~~~~ 05h'], [[0, 0, F]]),
  },
};
const ORDER = paper(['Recolher a', 'vasilha da casa', 'da água.', 'Fechar a levada', 'de baixo.', 'Não avisar', 'a moradora.'], [[0, .1, F], [0, 0, B]], { back: ['', 'Maura', '', '', '__________'], backStrike: 1 });
const TABLE = { kind: 'table', spots: [[0, 0, F], [.1, .02, B]] };
export const thingFor = (day, id) => THINGS[day]?.[id] ?? { 'm-ordem': ORDER, 'm-mesa': TABLE }[id] ?? null;

// Objetos que cabem no bolso.
export const ITEMS = {
  laje: { name: 'Pedaço de laje', kind: 'slab', text: 'Uma ponta de pedra com «Recebido» e o fim de um nome. A borda quebrada quer encontrar a outra.' },
  laranja: { name: 'Laranja', kind: 'orange', text: 'Madura. Tem cheiro forte. Alguém pequeno gosta de morder essas.' },
};

function sheetOf(lines, { w = 384, h = 512, tone = '#f0e0bd', strike = -1, size = 46, stone = false } = {}) {
  const canvas = Object.assign(document.createElement('canvas'), { width: w, height: h }), g = canvas.getContext('2d');
  g.fillStyle = tone; g.fillRect(0, 0, w, h);
  for (let i = 0; i < 260; i++) { g.fillStyle = `rgba(90,60,30,${Math.random() * .07})`; g.fillRect(Math.random() * w, Math.random() * h, 3 + Math.random() * 16, 3 + Math.random() * 9); }
  const step = Math.min(size * 1.25, (h - 50) / Math.max(1, lines.length));
  const widest = () => Math.max(...lines.map(l => g.measureText(l).width), 1);
  g.font = `600 ${size}px Alegreya, Georgia, serif`;
  const fit = Math.min(1, (w - 50) / widest());
  g.font = `600 ${Math.floor(size * fit)}px Alegreya, Georgia, serif`;
  g.textBaseline = 'middle';
  const top = (h - step * lines.length) / 2 + step / 2;
  lines.forEach((line, i) => {
    g.fillStyle = stone ? '#3b3440' : '#2c2550';
    g.fillText(line, 26, top + i * step);
    if (i === strike) { g.fillRect(20, top + i * step - 3, g.measureText(line).width + 14, 6); }
  });
  const map = new THREE.CanvasTexture(canvas);
  map.colorSpace = THREE.SRGBColorSpace;
  return map;
}
const flat = (map, color) => new THREE.MeshLambertMaterial(map ? { map } : { color });
function panel(w, h, d, front, back, side = '#c9b285') {
  const edge = flat(null, side);
  return new THREE.Mesh(new THREE.BoxGeometry(w, h, d), [edge, edge, edge, edge, flat(front), flat(back)]);
}
function photograph() {
  const canvas = Object.assign(document.createElement('canvas'), { width: 512, height: 384 }), g = canvas.getContext('2d');
  g.fillStyle = '#e9d9b8'; g.fillRect(0, 0, 512, 384); g.fillStyle = '#a58c69'; g.fillRect(24, 24, 464, 300);
  g.fillStyle = '#c9b08a'; g.fillRect(24, 24, 464, 130); g.fillStyle = '#7d674c'; g.fillRect(270, 150, 170, 60);
  const person = (x, y, s, tone) => { g.fillStyle = tone; g.beginPath(); g.arc(x, y - 74 * s, 17 * s, 0, 7); g.fill(); g.fillRect(x - 19 * s, y - 56 * s, 38 * s, 76 * s); };
  for (let i = 0; i < 9; i++) person(232 + i * 28, 248 + (i % 2) * 24, .95 + (i % 3) * .08, i % 2 ? '#54412f' : '#6b543d');
  person(84, 270, 1.15, '#46362a'); g.fillStyle = '#d8c7a4'; g.fillRect(106, 258, 28, 32); g.strokeStyle = '#46362a'; g.lineWidth = 3; g.beginPath(); g.arc(120, 258, 14, Math.PI, 0); g.stroke();
  const map = new THREE.CanvasTexture(canvas); map.colorSpace = THREE.SRGBColorSpace; return map;
}
export function build(spec) {
  const group = new THREE.Group(), add = (...m) => { group.add(...m); return m[0]; };
  const { kind } = spec;
  if (kind === 'paper') {
    const w = spec.wide ? .95 : .78, h = spec.wide ? .45 : 1.04, size = { w: spec.wide ? 512 : 384, h: spec.wide ? 242 : 512, size: spec.wide ? 110 : 46 };
    const front = sheetOf(spec.front, { ...size, strike: spec.strike }), back = sheetOf(spec.back ?? [''], { ...size, tone: '#e4d0a6', strike: spec.backStrike });
    if (!spec.torn) { const p = add(panel(w, h, .012, front, back)); if (spec.crumpled) { p.scale.set(.95, .8, 1); p.rotation.z = .12; } }
    else for (let i = 0; i < 4; i++) {
      const strip = panel(w / 4 - .012, h, .01, front.clone(), back);
      const uv = strip.geometry.attributes.uv;
      for (let v = 16; v < 20; v++) uv.setX(v, (i + uv.getX(v)) / 4);
      strip.position.set((i - 1.5) * w / 4 * 1.12, [.04, -.05, .07, -.02][i], 0); strip.rotation.z = [.06, -.03, .02, -.07][i];
      add(strip);
    }
  } else if (kind === 'book') {
    for (const [side, lines] of [[-1, spec.left], [1, spec.right]]) {
      const page = add(panel(.6, .84, .07, sheetOf(lines, { w: 360, h: 504, size: 44 }), sheetOf([''], { tone: '#7a4632' }), '#e7d8b4'));
      page.position.set(side * .3, 0, .02); page.rotation.y = side * -.13;
    }
  } else if (kind === 'photo') {
    add(panel(1.12, .84, .03, photograph(), sheetOf(spec.back, { w: 512, h: 384, size: 52, tone: '#d8c39a' }), '#8a6a45'));
  } else if (kind === 'slab') {
    const shape = new THREE.Shape([[-.5, .4], [.5, .4], [.5, -.4], [0, -.4], [-.06, -.1], [-.18, .06], [-.5, .14]].map(p => new THREE.Vector2(...p)));
    const stone = new THREE.Mesh(new THREE.ExtrudeGeometry(shape, { depth: .16, bevelEnabled: false }), new THREE.MeshLambertMaterial({ color: '#a9a299', flatShading: true }));
    stone.position.z = -.08; add(stone);
    const words = (text, x, y, w) => { const m = new THREE.Mesh(new THREE.PlaneGeometry(w, .2), new THREE.MeshLambertMaterial({ map: sheetOf([text], { w: 512, h: Math.round(512 * .2 / w), size: 110, tone: '#a9a299', stone: true }) })); m.position.set(x, y, .083); add(m); };
    words('RECEBIDO', .02, .25, .8); words('URA', .26, -.24, .34);
    const moss = new THREE.MeshLambertMaterial({ color: '#5e7f45', flatShading: true });
    for (const [x, y] of [[-.4, .11], [-.24, .04], [-.1, -.04], [-.04, -.2], [0, -.35]]) { const m = new THREE.Mesh(new THREE.DodecahedronGeometry(.055, 0), moss); m.position.set(x, y, -.05); add(m); }
  } else if (kind === 'net') {
    const cord = new THREE.MeshLambertMaterial({ color: '#cbb88f' });
    for (let i = 0; i < 5; i++) { const roll = new THREE.Mesh(new THREE.TorusGeometry(.36 - i * .045, .07, 5, 12), cord); roll.position.z = (i - 2) * .06; roll.scale.y = .62; add(roll); }
    const mesh = new THREE.LineSegments(new THREE.WireframeGeometry(new THREE.PlaneGeometry(.75, .5, 9, 6)), new THREE.LineBasicMaterial({ color: '#efe2bd' })); mesh.position.z = .15; add(mesh);
    const tag = panel(.3, .2, .012, sheetOf([spec.tag?.[0] ?? ''], { w: 384, h: 256, size: 96 }), sheetOf([spec.tag?.[1] ?? ''], { w: 384, h: 256, size: 120 })); tag.position.set(.3, -.1, .19); add(tag);
  } else if (kind === 'rock') {
    const stone = new THREE.Mesh(new THREE.DodecahedronGeometry(.56, 1), new THREE.MeshLambertMaterial({ color: '#8c8a94', flatShading: true })); stone.scale.set(1.1, .8, .5); add(stone);
    const ink = new THREE.MeshBasicMaterial({ color: '#3d3947' });
    for (let i = 0; i < 30; i++) { const cut = new THREE.Mesh(new THREE.BoxGeometry(.012, .09, .03), ink); cut.position.set(-.28 + (i % 10) * .045, .2 - Math.floor(i / 10) * .13, .285); cut.rotation.z = Math.sin(i * 9) * .15; add(cut); }
    const drop = new THREE.Mesh(new THREE.ConeGeometry(.075, .19, 6), new THREE.MeshBasicMaterial({ color: '#2f4d63' })); drop.position.set(.3, -.08, .27); drop.scale.z = .3; add(drop);
  } else if (kind === 'case') {
    const leather = add(new THREE.Mesh(new THREE.BoxGeometry(1, .66, .3), new THREE.MeshLambertMaterial({ color: '#7b4a30' }))); leather.position.y = 0;
    const rope = new THREE.MeshLambertMaterial({ color: '#dcc896' });
    for (const [w, h, x, y] of [[1.02, .035, 0, -.02], [.035, .68, 0, 0]]) { const r = new THREE.Mesh(new THREE.BoxGeometry(w, h, .33), rope); r.position.set(x, y, 0); add(r); }
    const knot = new THREE.Mesh(new THREE.DodecahedronGeometry(.06), rope); knot.position.set(0, -.02, .18); add(knot);
    const grip = new THREE.Mesh(new THREE.TorusGeometry(.13, .028, 6, 12, Math.PI), new THREE.MeshLambertMaterial({ color: '#4a2a1b' })); grip.position.y = .33; add(grip);
  } else if (kind === 'table') {
    const wood = '#8d6238', under = sheetOf(['Seixas  Marçal  Pires', 'Batista  Neves  Moura', '         Maura'], { w: 640, h: 320, size: 54, tone: '#a87a49' });
    add(panel(1.2, .6, .05, sheetOf([''], { w: 640, h: 320, tone: wood }), under, '#6d4826'));
    for (const [x, y] of [[-.53, .24], [.53, .24], [-.53, -.24], [.53, -.24]]) { const leg = new THREE.Mesh(new THREE.BoxGeometry(.06, .06, .34), flat(null, '#6d4826')); leg.position.set(x, y, -.19); add(leg); }
  } else if (kind === 'orange') {
    add(new THREE.Mesh(new THREE.IcosahedronGeometry(.36, 2), new THREE.MeshLambertMaterial({ color: '#f58a2c', flatShading: true })));
    const leaf = new THREE.Mesh(new THREE.ConeGeometry(.09, .3, 4), new THREE.MeshLambertMaterial({ color: '#4e8a3a' })); leaf.position.set(.08, .4, 0); leaf.rotation.z = -1; add(leaf);
  }
  return group;
}

// O objeto na mão: o dedo gira, e o que chama a atenção aparece quando fica de frente.
export class Held {
  constructor(renderer, spec) {
    this.renderer = renderer; this.spec = spec; this.object = build(spec);
    this.scene = new THREE.Scene(); this.scene.background = new THREE.Color('#1c1d3a');
    this.camera = new THREE.PerspectiveCamera(34, 1, .1, 20);
    const sun = new THREE.DirectionalLight('#fff0d4', 2.2); sun.position.set(1.4, 2, 4);
    this.scene.add(sun, new THREE.HemisphereLight('#ffffff', '#77708f', 1.7), this.object);
    this.yaw = -.35; this.pitch = .15; this.goal = null; this.moved = 0;
  }
  turn(dx, dy) { this.yaw += dx * .011; this.pitch = Math.max(-1.1, Math.min(1.1, this.pitch + dy * .009)); this.moved += Math.abs(dx) + Math.abs(dy); }
  // Onde cada ponto cai na tela, em pixels, ou null quando está virado para trás.
  draw(w, h, still) {
    if (!this.moved && !still) this.yaw = -.35 + Math.sin(performance.now() / 900) * .22;
    const { object, camera } = this;
    object.rotation.set(this.pitch, this.yaw, 0);
    camera.aspect = w / h; camera.position.set(0, w < h ? -.32 : 0, Math.max(3, 2.15 / Math.min(1, camera.aspect)));
    if (w >= h) camera.setViewOffset(w, h, w * .2, 0, w, h); else camera.clearViewOffset();
    camera.updateProjectionMatrix(); camera.updateMatrixWorld(); object.updateMatrixWorld(true);
    this.renderer.render(this.scene, camera);
    return (this.spec.spots ?? []).map(([x, y, side]) => {
      const n = new THREE.Vector3(0, 0, side).applyQuaternion(object.quaternion);
      if (n.z < .62) return null;
      const p = object.localToWorld(new THREE.Vector3(x, y, side * .1)).project(camera);
      return [(p.x + 1) / 2 * w, (1 - p.y) / 2 * h];
    });
  }
  free() { this.scene.traverse(n => { n.geometry?.dispose(); for (const m of [n.material].flat()) { m?.map?.dispose(); m?.dispose(); } }); }
}

// Consertos em SVG -----------------------------------------------------------
const NS = 'http://www.w3.org/2000/svg';
const svg = (tag, props = {}, ...children) => { const n = document.createElementNS(NS, tag); for (const [k, v] of Object.entries(props)) n.setAttribute(k, v); n.append(...children); return n; };
const at = (root, e) => { const m = root.getScreenCTM().inverse(); return [e.clientX * m.a + m.e, e.clientY * m.d + m.f]; };

// Remendar: cada fio solto precisa chegar ao nó do outro lado do rasgo. Devolve o desenho.
export function mend(progress, done) {
  const root = svg('svg', { viewBox: '0 0 320 330', class: 'craft', role: 'img', 'aria-label': 'Rede rasgada. Arraste cada fio solto até o nó do outro lado.' });
  const node = (c, r) => [22 + c * 46 + (r % 2 ? 23 : 0), 24 + r * 47];
  // O rasgo atravessa a malha na diagonal: estes fios soltaram.
  const torn = [[[2, 1], [3, 2]], [[3, 2], [2, 3]], [[3, 3], [3, 4]], [[3, 4], [3, 5]]];
  const key = (a, b) => `${a}-${b}`, open = new Map(torn.map(([a, b]) => [key(a, b), [a, b]]));
  for (let r = 0; r < 6; r++) for (let c = 0; c < 7; c++) for (const d of [0, 1]) {
    const a = [c, r], b = [c + (r % 2 ? d : d - 1), r + 1];
    if (b[0] < 0 || b[0] > 6 || open.has(key(a, b)) || open.has(key(b, a))) continue;
    const [x1, y1] = node(...a), [x2, y2] = node(...b);
    root.append(svg('line', { x1, y1, x2, y2, class: 'cord' }));
  }
  for (const [a, b] of open.values()) { const [x1, y1] = node(...a), [x2, y2] = node(...b); root.append(svg('circle', { cx: x2, cy: y2, r: 9, class: 'knot' }), svg('line', { x1, y1, x2: x1 + (x2 - x1) * .2, y2: y1 + 6, class: 'cord loose' })); }
  let left = open.size, held = null;
  for (const [a, b] of open.values()) {
    const [x1, y1] = node(...a), goal = node(...b), rest = [x1 + (goal[0] - x1) * .1 + 13, y1 + 15];
    const cord = svg('line', { x1, y1, x2: rest[0], y2: rest[1], class: 'cord loose' }), grip = svg('circle', { cx: rest[0], cy: rest[1], r: 22, class: 'grab' }), dot = svg('circle', { cx: rest[0], cy: rest[1], r: 8, class: 'end' });
    const move = ([x, y]) => { cord.setAttribute('x2', x); cord.setAttribute('y2', y); for (const n of [grip, dot]) { n.setAttribute('cx', x); n.setAttribute('cy', y); } };
    root.append(cord, dot, grip);
    grip.addEventListener('pointerdown', e => { held = e.pointerId; grip.setPointerCapture(held); e.preventDefault(); });
    grip.addEventListener('pointermove', e => { if (e.pointerId === held) move(at(root, e)); });
    grip.addEventListener('pointerup', e => {
      if (e.pointerId !== held) return;
      held = null;
      const p = at(root, e);
      if (Math.hypot(p[0] - goal[0], p[1] - goal[1]) > 26) return move(rest);
      move(goal); grip.remove(); cord.setAttribute('class', 'cord tied'); left -= 1; progress(left);
      if (!left) done();
    });
    grip.addEventListener('pointercancel', () => { held = null; move(rest); });
  }
  return root;
}

// Encaixar: arrastar o pedaço e girar com um toque até a frase da pedra se completar.
export function fitStone(progress, done) {
  const root = svg('svg', { viewBox: '0 0 320 380', class: 'craft', role: 'img', 'aria-label': 'Laje quebrada. Arraste o pedaço e toque nele para girar.' });
  const crack = [[0, 78], [96, 98], [132, 146], [150, 240]];
  const words = () => [svg('text', { x: 150, y: 62, class: 'cut' }), svg('text', { x: 58, y: 152, class: 'cut small' }), svg('text', { x: 150, y: 212, class: 'cut' })].map((t, i) => { t.textContent = ['RECEBIDO', 'da casa de', 'MAURA'][i]; return t; });
  const piece = (id, points) => svg('g', {}, svg('clipPath', { id }, svg('polygon', { points })), svg('polygon', { points, class: 'stone' }), svg('g', { 'clip-path': `url(#${id})` }, ...words()));
  const lower = piece('pedra-a', [...crack, [0, 240]].join(' ')), upper = piece('pedra-b', [[0, 0], [300, 0], [300, 240], ...[...crack].reverse()].join(' '));
  lower.setAttribute('transform', 'translate(10 125)');
  root.append(lower, upper);
  upper.setAttribute('class', 'move');
  let x = 24, y = -14, turn = 180, from = null, over = false;
  const place = () => upper.setAttribute('transform', `translate(${x} ${y}) rotate(${turn} 150 120)`);
  place();
  upper.addEventListener('pointerdown', e => { if (over) return; upper.setPointerCapture(e.pointerId); const p = at(root, e); from = { p, x, y, far: 0 }; e.preventDefault(); });
  upper.addEventListener('pointermove', e => { if (!from) return; const p = at(root, e); x = from.x + p[0] - from.p[0]; y = from.y + p[1] - from.p[1]; from.far = Math.max(from.far, Math.hypot(p[0] - from.p[0], p[1] - from.p[1])); place(); });
  upper.addEventListener('pointerup', () => {
    if (!from) return;
    if (from.far < 6) { turn = (turn + 90) % 360; x = from.x; y = from.y; progress('girou'); }
    from = null;
    if (turn === 0 && Math.hypot(x - 10, y - 125) < 24) { x = 10; y = 125; over = true; done(); }
    else { x = Math.max(-120, Math.min(140, x)); y = Math.max(-60, Math.min(230, y)); }
    place();
  });
  return root;
}
