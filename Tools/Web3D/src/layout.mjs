// Planta da ilha de teste, em metros. x cresce para leste e z para o sul (o cais).
export const PLACES = {
  'Galpão do cais': [-9, 26], 'Cais': [6, 34], 'Sala comunitária': [0, -13.5], 'Casa dos Marçal (B1)': [17, 4],
  'Horta da encosta': [-29, -15], 'Enseada': [31, 21], 'Janela da escola': [-9.6, -8.4], 'Sala de aula': [-14.4, -8.4],
  'Escadaria': [-21, -4], 'Largo': [0, 4.6], 'Cisterna': [24, -9], 'Banco da horta': [23, -17],
  'Horta das casas altas': [29, -19], 'Casa dos Batista': [-17, 9.5],
};
export const FRUIT = [4.8, -9.6]; // caixote de laranjas na porta da venda
export const LIZARD = { 'horta': 'Horta da encosta', 'cisterna': 'Cisterna', 'horta das casas altas': 'Horta das casas altas' };
// Quem tem posto certo na história do dia. Os demais saem da posição do caso.
const POSTS = {
  1: { artur: [3.2, 28.5], ivo: [-23.5, -5.5], caio: [9.5, 27], rosa: [20, 6], joaquim: [7.6, 25.2], nuno: [-5.5, 26.5], rita: [2.6, -11.4] },
  2: { artur: [3.2, 28.5], ivo: [-23.5, -5.5], luana: [-7, -6.5], sara: [-17, -6.5], dalva: [-4.5, 6.5], joaquim: [27, 18] },
  3: { artur: [3.2, 28.5], ivo: [9, 27.5], luana: [-14, 10.5], helena: [-20, 10.5], joaquim: [27, 18] },
};
// modelo, x, z, giro em quartos de volta (0 = porta para o sul), escala, largura e fundo da colisão
export const HOUSES = [
  ['h03', -9, 21, 0, 7.4], ['h05', 0, -18.5, 0, 7.6], ['h09', 17, -1, 0, 7.4], ['h10', -12, -13.5, 0, 8.4],
  ['h02', -17, 5, 0, 6.8], ['h04', 11, -23, 0, 11], ['h08', 30, 3, 3, 6.6], ['h05', -30, 6, 1, 7.4],
  ['h02', 13, 14, 2, 6.6], ['h08', -28, 17, 1, 6.6], ['h09', 24, 13, 3, 7.2], ['h10', 9.5, -8, 3, 6.8],
];
const FOOT = { h02: [1, .8], h03: [1, .72], h04: [.86, .72], h05: [.93, .7], h08: [1, .72], h09: [.92, .75], h10: [1, .75] };
export const PIER = { x0: 4.7, x1: 7.3, z0: 29, z1: 51, y: 1.25 };

export const colliders = [
  ...HOUSES.map(([m, x, z, q, s]) => {
    const [w, d] = FOOT[m];
    return q % 2 ? { x, z, hw: d * s / 2, hd: w * s / 2, h: 6 } : { x, z, hw: w * s / 2, hd: d * s / 2, h: 6 };
  }),
  { x: 0, z: 0, r: 2.1, h: .9 }, { x: 26.5, z: -10.5, r: 1.5, h: 1 },
];

// A casa de Artur e Rosa por dentro fica longe da ilha, no mesmo mundo. Medidas em metros a partir do centro.
export const ROOM = { x: 300, z: 0, hw: 5.6, hd: 3, wall: 1.5, door: [17, 2.5], outside: [17, 3.7], entry: [-4.6, 1.05] };
const FURNITURE = [[-4.1, -2.6, 1.7, .4], [-2.5, .35, .95, .6], [-.3, -2.45, .8, .3], [4.6, -1.9, .78, 1.05], [4.6, .75, .6, .36], [2.7, -2.55, .6, .35], [3.6, 2.35, .98, .45], [ROOM.wall, -1.85, .08, 1.15]];
export const indoors = x => x > 200;
const roomFor = (x, z, radius) => {
  const a = x - ROOM.x, b = z - ROOM.z, r = Math.min(radius, .24);
  return Math.abs(a) < ROOM.hw - r && Math.abs(b) < ROOM.hd - r && !FURNITURE.some(([fx, fz, hw, hd]) => Math.abs(a - fx) < hw + r && Math.abs(b - fz) < hd + r);
};
// Portas das outras moradias: trancadas, com uma frase. Ficam de fora galpão, sala, escola, venda e a casa que abre.
export const DOORS = HOUSES.map(([m, x, z, q, s], i) => ({ i, x: x + [0, 1, 0, -1][q] * (FOOT[m][1] * s / 2 + .5), z: z + [1, 0, -1, 0][q] * (FOOT[m][1] * s / 2 + .5) })).filter(d => ![0, 1, 2, 3, 11].includes(d.i));

const smooth = (a, b, v) => { const t = Math.min(1, Math.max(0, (v - a) / (b - a))); return t * t * (3 - 2 * t); };
export function height(x, z) {
  const angle = Math.atan2(z / 35, x / 45);
  const edge = Math.hypot(x / 45, z / 35) + .035 * Math.sin(angle * 5 + 1) + .025 * Math.sin(angle * 9);
  const cove = .22 * Math.exp(-((x - 38) ** 2 + (z - 26) ** 2) / 60);
  let h = -2.2 + 3.7 * smooth(1.08, .84, edge + cove);
  h += 2.1 * smooth(-22, -27, x) * smooth(-3, -9, z) * smooth(1, .86, edge);
  h += 1.4 * smooth(-14, -20, z) * smooth(17, 23, x) * smooth(1, .86, edge);
  h += 7 * smooth(-26, -34, z) * smooth(1.08, .9, edge) * (.75 + .25 * Math.sin(x * .33));
  return h;
}
export const onPier = (x, z) => x > PIER.x0 && x < PIER.x1 && z > PIER.z0 && z < PIER.z1;
export const ground = (x, z) => indoors(x) ? 0 : onPier(x, z) ? Math.max(PIER.y, height(x, z)) : height(x, z);

export function hits(x, z, radius = .35) {
  return colliders.find(c => c.r
    ? Math.hypot(x - c.x, z - c.z) < c.r + radius
    : Math.abs(x - c.x) < c.hw + radius && Math.abs(z - c.z) < c.hd + radius);
}
export function walkable(x, z, radius = .35) {
  if (indoors(x)) return roomFor(x, z, radius);
  const h = ground(x, z);
  return h > .3 && h < 5.2 && !hits(x, z, radius);
}
// Ponto livre mais perto do pedido, em espiral.
export function free(x, z, radius = .5, taken = []) {
  for (let i = 0; i < 400; i++) {
    const r = .28 * Math.sqrt(i) * 1.6, a = i * 2.4;
    const px = x + r * Math.cos(a), pz = z + r * Math.sin(a);
    if (walkable(px, pz, radius) && taken.every(t => Math.hypot(t[0] - px, t[1] - pz) > 2)) return [px, pz];
  }
  return [0, 6];
}
// Caminho a pé entre dois pontos, em passos de um metro, desviando das casas. Vazio se não houver.
export function route(from, to) {
  const cell = ([x, z]) => { const near = free(x, z, .4); return [Math.round(near[0]), Math.round(near[1])]; };
  const ok = (x, z) => walkable(x, z, .4), a = cell(from), b = cell(to), id = (x, z) => `${x},${z}`;
  const came = new Map([[id(...a), null]]), queue = [a];
  for (let i = 0; i < queue.length; i++) {
    const [x, z] = queue[i];
    if (x === b[0] && z === b[1]) {
      const path = [to];
      for (let at = queue[i]; at; at = came.get(id(...at))) path.unshift(at);
      return path;
    }
    for (const [dx, dz] of [[1, 0], [-1, 0], [0, 1], [0, -1], [1, 1], [1, -1], [-1, 1], [-1, -1]]) {
      const next = [x + dx, z + dz];
      if (came.has(id(...next)) || (!ok(...next) && id(...next) !== id(...b)) || (dx && dz && (!ok(x + dx, z) || !ok(x, z + dz)))) continue;
      came.set(id(...next), [x, z]);
      queue.push(next);
    }
  }
  return [];
}
export function postings(data, dayNumber) {
  const taken = Object.values(PLACES).map(p => [...p]);
  return Object.fromEntries(data.characters.map(c => {
    const want = POSTS[dayNumber]?.[c.id] ?? [(c.position.x - .5) * 78, (c.position.y - .5) * 56];
    const spot = free(want[0], want[1], .6, taken);
    taken.push(spot);
    return [c.id, spot];
  }));
}
export const PATHS = [
  [[6, 30], [5, 22], [2, 8], [0, 0], [0, -14]], [[5, 24], [-9, 26]], [[0, 2], [-8, 9], [-17, 9.5], [-26, 11]],
  [[0, -4], [-12, -8.5], [-21, -4], [-26, -9], [-29, -15]], [[0, 3], [10, 5], [17, 4], [25, 6]],
  [[2, -8], [14, -10], [24, -9], [24, -16], [29, -19]], [[2, -10], [11, -17]], [[5, 22], [18, 20], [31, 21]],
];
