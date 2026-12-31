// O interior da casa de Artur e Rosa: dois cômodos sem teto, vistos de cima, longe da ilha.
import * as THREE from 'three';
import { ROOM } from './layout.mjs';

export function interior() {
  const group = new THREE.Group();
  group.position.set(ROOM.x, 0, ROOM.z);
  const paint = new Map(), mat = color => paint.get(color) ?? paint.set(color, new THREE.MeshLambertMaterial({ color, flatShading: true })).get(color);
  const put = (geometry, color, x, y, z, turn = 0) => {
    const mesh = new THREE.Mesh(geometry, mat(color));
    mesh.position.set(x, y, z); mesh.rotation.y = turn; mesh.castShadow = mesh.receiveShadow = true;
    group.add(mesh);
    return mesh;
  };
  const box = (w, h, d, color, x, y, z, turn) => put(new THREE.BoxGeometry(w, h, d), color, x, y + h / 2, z, turn);
  const { hw, hd, wall } = ROOM, high = 2.5;
  // Chão de tábuas, paredes caiadas com rodapé azul e a frente aberta para a câmera.
  for (let i = 0; i < 12; i++) box(hw * 2, .1, hd / 6 - .02, ['#a5754a', '#9b6c43', '#ad7d52'][i % 3], 0, -.1, -hd + (i + .5) * hd / 6);
  box(hw * 2 + .4, .3, .2, '#5b3f2b', 0, -.3, hd + .1);
  const side = (w, d, x, z) => { box(w, high, d, '#e2cfae', x, 0, z); box(w + .03, .5, d + .03, '#5f8fa0', x, 0, z); box(w + .08, .1, d + .08, '#6d4a30', x, high, z); };
  side(hw * 2 + .4, .2, 0, -hd - .1);
  side(.2, hd * 2, hw + .1, 0);
  side(.2, 2.9, -hw - .1, -1.55); side(.2, .9, -hw - .1, 2.55); // a porta fica no vão
  side(.16, hd - .7, wall, -(hd + .7) / 2);
  box(.12, .06, 2, '#3a2a20', -hw - .05, 0, 1.05);
  box(1.2, .03, 1.5, '#8b3f46', -hw + .95, 0, 1.05); // tapete da entrada
  box(.08, 2, .85, '#7a4a2d', -hw + .1, 0, -.2, .15);
  // Janelas: a claridade do lado de fora.
  for (const x of [-.3, 3.6]) { box(1.25, 1, .06, '#6d4a30', x, 1.1, -hd + .02); const glass = put(new THREE.PlaneGeometry(1.08, .84), '#ffffff', x, 1.6, -hd + .07); glass.material = new THREE.MeshBasicMaterial({ color: '#cfeaf0' }); glass.castShadow = false; box(.05, .84, .05, '#6d4a30', x, 1.18, -hd + .09); }
  // Cozinha: fogão a lenha, pia e a prateleira com a lata.
  box(1, .9, .75, '#8d8177', -4.9, 0, -2.55); box(1.06, .07, .8, '#4a4148', -4.9, .9, -2.55); box(.3, 1.6, .3, '#8d8177', -4.9, .97, -2.75);
  box(.34, .3, .04, '#ff9b4a', -4.9, .3, -2.16);
  put(new THREE.CylinderGeometry(.2, .17, .24, 8), '#3e4a5c', -4.75, 1.09, -2.45);
  box(1.7, .85, .65, '#7f5836', -3.3, 0, -2.6); box(1.78, .07, .7, '#c7b79a', -3.3, .85, -2.6);
  box(1.3, .06, .28, '#6d4a30', -3.3, 1.5, -2.85);
  for (const [x, c] of [[-3.75, '#c9694a'], [-3.5, '#e8dcc0'], [-3.25, '#5f8fa0'], [-2.95, '#d8a84a']]) put(new THREE.CylinderGeometry(.09, .08, .2, 7), c, x, 1.66, -2.85);
  // Mesa posta para quatro.
  box(1.7, .08, 1, '#8d6238', -2.5, .72, .35);
  for (const [x, z] of [[-.75, -.4], [.75, -.4], [-.75, .4], [.75, .4]]) box(.08, .72, .08, '#6d4826', -2.5 + x, 0, .35 + z);
  for (const [x, z] of [[-.45, -.28], [.45, -.28], [-.45, .28], [.45, .28]]) put(new THREE.CylinderGeometry(.15, .11, .04, 9), '#efe6d2', -2.5 + x, .82, .35 + z);
  put(new THREE.IcosahedronGeometry(.17, 0), '#c98b4a', -2.5, .92, .35);
  for (const [x, z, t] of [[-3.1, -.5, 0], [-1.9, -.5, 0], [-3.1, 1.2, Math.PI], [-1.9, 1.2, Math.PI]]) { box(.42, .06, .42, '#7a5231', x, .44, z); for (const [a, b] of [[-.17, -.17], [.17, -.17], [-.17, .17], [.17, .17]]) box(.05, .44, .05, '#6d4826', x + a, 0, z + b); box(.42, .5, .05, '#7a5231', x, .5, z - .19 * Math.cos(t)); }
  // Banco de Rosa com a rede, debaixo da janela.
  box(1.5, .42, .5, '#7f5836', -.3, 0, -2.45); box(1.56, .06, .56, '#a0713f', -.3, .42, -2.45);
  // Quarto: cama do casal, escrivaninha de Artur, baú e a cama de Caio.
  box(1.5, .35, 2, '#6d4826', 4.6, 0, -1.9); box(1.4, .2, 1.9, '#efe6d2', 4.6, .35, -1.9); box(1.44, .1, 1.2, '#5f8fa0', 4.6, .5, -1.5); box(1.5, .95, .08, '#6d4826', 4.6, 0, -2.92);
  for (const x of [4.25, 4.95]) box(.5, .13, .34, '#ffffff', x, .55, -2.62);
  box(1.1, .5, .6, '#7a4632', 4.6, 0, .75); box(1.16, .1, .66, '#8f5a3c', 4.6, .5, .75);
  box(1.15, .07, .6, '#8d6238', 2.7, .76, -2.62); for (const x of [2.2, 3.2]) box(.07, .76, .5, '#6d4826', x, 0, -2.62);
  box(.45, .05, .32, '#7a4632', 2.55, .83, -2.62); put(new THREE.CylinderGeometry(.05, .05, .12, 6), '#2c2550', 3.05, .89, -2.62);
  put(new THREE.CylinderGeometry(.26, .2, .42, 8, 1, true), '#c69a5b', 2.7, .21, -2.05).material = new THREE.MeshLambertMaterial({ color: '#c69a5b', side: THREE.DoubleSide, flatShading: true });
  box(1.9, .3, .85, '#6d4826', 3.6, 0, 2.35); box(1.8, .16, .78, '#efe6d2', 3.6, .3, 2.35); box(1.15, .08, .8, '#c9694a', 3.9, .44, 2.35);
  return group;
}
