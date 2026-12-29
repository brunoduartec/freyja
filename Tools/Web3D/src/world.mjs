// Cenário: relevo, mar, casas, plantas, luz do dia.
import * as THREE from 'three';
import { HOUSES, PATHS, PIER, PLACES, colliders, ground, height, hits } from './layout.mjs';

const lambert = (color, extra) => new THREE.MeshLambertMaterial({ color, flatShading: true, ...extra });
const random = (seed => () => { seed = (seed * 16807) % 2147483647; return seed / 2147483647; })(4821);

export function flatten(object, { shadow = true } = {}) {
  object.traverse(node => {
    if (!node.isMesh) return;
    node.castShadow = shadow;
    node.receiveShadow = true;
    const old = node.material;
    if (old.map) { old.map.magFilter = THREE.NearestFilter; old.map.needsUpdate = true; }
    node.material = new THREE.MeshLambertMaterial({ map: old.map ?? null, color: old.color, transparent: false });
  });
  return object;
}

function pathDistance(x, z) {
  let best = 99;
  for (const line of PATHS) for (let i = 1; i < line.length; i++) {
    const [ax, az] = line[i - 1], [bx, bz] = line[i], dx = bx - ax, dz = bz - az;
    const t = Math.min(1, Math.max(0, ((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz)));
    best = Math.min(best, Math.hypot(x - ax - t * dx, z - az - t * dz));
  }
  return best;
}
const GARDENS = [[-33, -17, 3.2, 3.2], [32.6, -21, 2.6, 2.4]];
const inGarden = (x, z) => GARDENS.some(([gx, gz, w, d]) => Math.abs(x - gx) < w && Math.abs(z - gz) < d);

export function tint(x, z) {
  const h = height(x, z);
  const wobble = .5 + .5 * Math.sin(x * 1.3 + Math.sin(z * .9) * 2) * Math.sin(z * 1.1);
  if (h < .1) return ['#5fa8a3', '#c9b27c'][+(h > -.5)];
  if (h < .75) return wobble > .5 ? '#e8cf95' : '#dfc388';
  if (Math.hypot(x, z) < 6.6) return wobble > .45 ? '#c9b08c' : '#b99f7c';
  if (inGarden(x, z)) return '#6d4a35';
  if (h > 3.9) return wobble > .5 ? '#8d8a80' : '#7b796f';
  const path = pathDistance(x, z);
  if (path < 1.25 + wobble * .5) return wobble > .5 ? '#cfb286' : '#c2a477';
  return ['#6f9c4b', '#7dab52', '#8bb65a'][Math.floor(wobble * 2.99)];
}

function terrain() {
  const geometry = new THREE.PlaneGeometry(116, 92, 92, 74).rotateX(-Math.PI / 2).toNonIndexed();
  const p = geometry.attributes.position;
  for (let i = 0; i < p.count; i++) p.setY(i, height(p.getX(i), p.getZ(i)));
  const colors = new Float32Array(p.count * 3), color = new THREE.Color();
  for (let i = 0; i < p.count; i += 3) {
    const x = (p.getX(i) + p.getX(i + 1) + p.getX(i + 2)) / 3, z = (p.getZ(i) + p.getZ(i + 1) + p.getZ(i + 2)) / 3;
    color.set(tint(x, z));
    for (let k = 0; k < 3; k++) color.toArray(colors, (i + k) * 3);
  }
  geometry.setAttribute('color', new THREE.BufferAttribute(colors, 3));
  geometry.computeVertexNormals();
  const mesh = new THREE.Mesh(geometry, new THREE.MeshLambertMaterial({ vertexColors: true }));
  mesh.receiveShadow = true;
  return mesh;
}

// Cópias de um modelo leve numa única chamada de desenho por material.
function scatter(scene, source, spots, scale) {
  source.updateMatrixWorld(true);
  const base = new THREE.Box3().setFromObject(source), size = base.getSize(new THREE.Vector3());
  source.traverse(node => {
    if (!node.isMesh) return;
    const mesh = new THREE.InstancedMesh(node.geometry, node.material, spots.length);
    const m = new THREE.Matrix4(), q = new THREE.Quaternion(), up = new THREE.Vector3(0, 1, 0);
    spots.forEach(([x, z, s = 1, turn = x * 7], i) => {
      const k = scale * s / size.y;
      m.compose(new THREE.Vector3(x, height(x, z) - .1 - base.min.y * k, z), q.setFromAxisAngle(up, turn), new THREE.Vector3(k, k, k)).multiply(node.matrixWorld);
      mesh.setMatrixAt(i, m);
    });
    mesh.castShadow = true;
    mesh.receiveShadow = true;
    mesh.frustumCulled = false;
    scene.add(mesh);
  });
}

function bits(scene) {
  const taken = (x, z) => hits(x, z, .9) || Object.values(PLACES).some(p => Math.hypot(p[0] - x, p[1] - z) < 1.6);
  const pick = (count, ok) => {
    const list = [];
    for (let i = 0; i < count * 30 && list.length < count; i++) {
      const x = (random() - .5) * 92, z = (random() - .5) * 72;
      if (ok(x, z, height(x, z)) && !taken(x, z)) list.push([x, z, .7 + random() * .6]);
    }
    return list;
  };
  const wild = (x, z, h) => h > .95 && h < 3.9 && pathDistance(x, z) > 2.1 && Math.hypot(x, z) > 7.4 && !inGarden(x, z);
  const instanced = (geometry, material, spots, place) => {
    const mesh = new THREE.InstancedMesh(geometry, material, spots.length), o = new THREE.Object3D();
    spots.forEach((spot, i) => { place(o, spot, i); o.updateMatrix(); mesh.setMatrixAt(i, o.matrix); });
    mesh.receiveShadow = true;
    mesh.frustumCulled = false;
    scene.add(mesh);
    return mesh;
  };
  const tuft = new THREE.ConeGeometry(.16, .5, 3, 1).translate(0, .2, 0);
  const grass = instanced(tuft, lambert('#ffffff'), pick(620, wild), (o, [x, z, s]) => {
    o.position.set(x, height(x, z), z); o.rotation.set(.2, x * 9, .15); o.scale.setScalar(s);
  });
  ['#5f8f3f', '#76a748', '#93bb57'].forEach((c, k) => { for (let i = k; i < 620 && i < grass.count; i += 3) grass.setColorAt(i, new THREE.Color(c)); });
  const petals = ['#f4e3ff', '#f7b7c8', '#ffd766', '#ffffff'];
  const flowers = instanced(new THREE.OctahedronGeometry(.085), lambert('#ffffff'), pick(240, wild), (o, [x, z, s]) => {
    o.position.set(x, height(x, z) + .3 * s, z); o.rotation.set(0, x, 0); o.scale.setScalar(s);
  });
  for (let i = 0; i < flowers.count; i++) flowers.setColorAt(i, new THREE.Color(petals[i % 4]));
  const rocks = pick(46, (x, z, h) => h > -.4 && h < .5 && Math.abs(x - 6) > 4 && !(x > 24 && z > 12)).concat(pick(26, (x, z, h) => h > 3.6));
  instanced(new THREE.DodecahedronGeometry(.8), lambert('#8f8a80'), rocks, (o, [x, z, s]) => {
    o.position.set(x, height(x, z) + .1, z); o.rotation.set(x, z, 0); o.scale.set(s, s * .75, s * 1.1);
  }).castShadow = true;
  // Hortas: canteiros com folhas.
  const beds = GARDENS.flatMap(([gx, gz, w, d]) => {
    const list = [];
    for (let x = -w + .5; x < w; x += .8) for (let z = -d + .5; z < d; z += 1.1) list.push([gx + x, gz + z, 1]);
    return list;
  });
  instanced(new THREE.IcosahedronGeometry(.26, 0), lambert('#4f9a4a'), beds, (o, [x, z]) => {
    o.position.set(x, height(x, z) + .14, z); o.rotation.set(0, x * 5, 0); o.scale.set(1, .7, 1);
  });
  const far = pick(34, (x, z, h) => wild(x, z, h) && Math.hypot(x, z) > 17 && z < 27);
  far.forEach(([x, z]) => colliders.push({ x, z, r: .28, h: 0 }));
  return far;
}

function props(scene) {
  const add = (geometry, color, x, y, z, turn = 0) => {
    const mesh = new THREE.Mesh(geometry, lambert(color));
    mesh.position.set(x, y, z);
    mesh.rotation.y = turn;
    mesh.castShadow = mesh.receiveShadow = true;
    scene.add(mesh);
    return mesh;
  };
  const cy = height(26.5, -10.5);
  add(new THREE.CylinderGeometry(1.5, 1.65, 1, 10, 1, true), '#a59a86', 26.5, cy + .45, -10.5).material.side = THREE.DoubleSide;
  add(new THREE.CylinderGeometry(1.4, 1.4, .05, 10), '#2f6f86', 26.5, cy + .65, -10.5);
  for (const s of [-1, 1]) add(new THREE.BoxGeometry(.16, 2.4, .16), '#6b4a34', 26.5 + s * 1.35, cy + 1.2, -10.5);
  add(new THREE.ConeGeometry(2.1, .9, 4), '#b4553c', 26.5, cy + 2.8, -10.5, Math.PI / 4);
  // Escadaria até a horta da encosta.
  for (let i = 0; i < 9; i++) {
    const t = i / 8, x = -22.2 - t * 4.8, z = -5.2 - t * 4.4;
    add(new THREE.BoxGeometry(2.4, .5, .62), i % 2 ? '#b3a995' : '#a59b88', x, height(x, z) - .12, z, Math.atan2(4.8, 4.4) );
  }
  const by = height(23, -18.2);
  add(new THREE.BoxGeometry(1.8, .12, .5), '#8a5d3c', 23, by + .5, -18.2);
  for (const s of [-1, 1]) add(new THREE.BoxGeometry(.14, .5, .42), '#6b4a34', 23 + s * .7, by + .22, -18.2);
  // Quadro de avisos do galpão e caixas do cais.
  add(new THREE.BoxGeometry(1.7, 1.1, .1), '#7a5236', -11.6, height(-11.6, 24.6) + 1.35, 24.6);
  add(new THREE.BoxGeometry(.5, .6, .03), '#f1e4c4', -11.8, height(-11.6, 24.6) + 1.4, 24.67);
  for (const s of [-.7, .7]) add(new THREE.BoxGeometry(.1, 1.8, .1), '#6b4a34', -11.6 + s, height(-11.6, 24.6) + .7, 24.55);
  for (const [x, z, s] of [[-5.6, 25.2, .8], [-5.1, 26.1, .6], [1.4, 27.2, .8], [10.9, 26, .7]]) {
    add(new THREE.BoxGeometry(s, s, s), '#a0713f', x, height(x, z) + s / 2 - .05, z, x);
    colliders.push({ x, z, r: s * .6, h: 0 });
  }
}

function sea() {
  const uniforms = THREE.UniformsUtils.merge([THREE.UniformsLib.fog, { time: { value: 0 }, light: { value: new THREE.Color('#fff') } }]);
  const material = new THREE.ShaderMaterial({
    uniforms, fog: true,
    vertexShader: `varying vec3 w;
      #include <fog_pars_vertex>
      void main(){ vec4 p = modelMatrix * vec4(position,1.); w = p.xyz; vec4 mvPosition = viewMatrix * p; gl_Position = projectionMatrix * mvPosition;
        #include <fog_vertex>
      }`,
    fragmentShader: `uniform float time; uniform vec3 light; varying vec3 w;
      #include <fog_pars_fragment>
      void main(){
        vec2 q = floor(w.xz * 2.5) / 2.5;
        float d = length(q / vec2(45.,35.));
        float a = sin(q.x*.7 + time*.8 + sin(q.y*.5 + time*.3)*1.6) * sin(q.y*.9 - time*.6);
        vec3 c = mix(vec3(.24,.66,.68), vec3(.10,.38,.58), smoothstep(1.02, 1.5, d));
        c = mix(c, c*1.22 + .04, step(.55, a));
        float foam = step(.72, sin(d*70. - time*1.1 + sin(q.x*1.7)*.8)) * (1. - smoothstep(1.03, 1.13, d));
        c = mix(c, vec3(.95,.98,.95), foam * .7);
        gl_FragColor = vec4(c * light, 1.);
        #include <colorspace_fragment>
        #include <fog_fragment>
      }`,
  });
  const mesh = new THREE.Mesh(new THREE.PlaneGeometry(420, 420).rotateX(-Math.PI / 2), material);
  return mesh;
}

const SKY = [
  [0, '#f6c9a8', '#ffe2bd', '#7e8fb5', 2.3], [.18, '#9fd3ea', '#fff3dc', '#8fa7b8', 2.9], [.6, '#8ccbe8', '#fff1d2', '#93a9b4', 3],
  [.85, '#f3b07c', '#ffc27a', '#7d7fa6', 2.5], [1, '#7a4f86', '#ff8a5c', '#5a5288', 1.7], [1.25, '#1d2148', '#7f8fd0', '#2b3166', .8],
].map(([t, sky, sun, fill, power]) => ({ t, sky: new THREE.Color(sky), sun: new THREE.Color(sun), fill: new THREE.Color(fill), power }));

export class World {
  constructor(scene, model) {
    this.scene = scene;
    scene.fog = new THREE.Fog('#9fd3ea', 38, 120);
    scene.background = new THREE.Color('#9fd3ea');
    this.ambient = new THREE.HemisphereLight('#ffffff', '#8b7f63', 1.5);
    this.sun = new THREE.DirectionalLight('#ffffff', 2.6);
    this.sun.castShadow = true;
    this.sun.shadow.mapSize.set(1024, 1024);
    Object.assign(this.sun.shadow.camera, { left: -20, right: 20, top: 20, bottom: -20, near: 1, far: 90 });
    this.sun.shadow.normalBias = .06;
    this.sea = sea();
    scene.add(this.ambient, this.sun, this.sun.target, this.sea, terrain());
    this.time = 0;
    this.shown = null;

    for (const [name, x, z, q, s] of HOUSES) {
      const house = model(name).clone();
      house.scale.setScalar(s);
      house.position.set(x, height(x, z) - .12, z);
      house.rotation.y = q * Math.PI / 2;
      scene.add(house);
    }
    const put = (name, x, y, z, size, turn = 0) => {
      const object = model(name).clone(), box = new THREE.Box3().setFromObject(object), d = box.getSize(new THREE.Vector3());
      const group = new THREE.Group();
      object.position.sub(new THREE.Vector3((box.min.x + box.max.x) / 2, box.min.y, (box.min.z + box.max.z) / 2));
      group.add(object);
      group.scale.setScalar(size / Math.max(d.x, d.z));
      group.position.set(x, y, z);
      group.rotation.y = turn;
      scene.add(group);
      return group;
    };
    put('chafariz', 0, height(0, 0) - .05, 0, 4);
    // Dois trechos de píer: o tabuleiro fica na altura em que se anda.
    for (const z of [35, 45]) {
      const pier = put('pier', 6, 0, z, 10);
      pier.position.y = PIER.y - new THREE.Box3().setFromObject(pier.children[0]).getSize(new THREE.Vector3()).y + .42;
    }
    this.boats = [put('bote', 9.6, .05, 42, 5, 1.5), put('barco', 2, 0, 46, 6, 1.7)];
    put('bote', 33.5, height(33.5, 19) - .05, 19, 4.4, .7).rotation.z = .14;
    colliders.push({ x: 33.5, z: 19, r: 1.4, h: 0 });
    props(scene);
    const trees = bits(scene);
    scatter(scene, model('pine'), trees.filter((_, i) => i % 3), 4.6);
    scatter(scene, model('cypress'), trees.filter((_, i) => !(i % 3)), 5.2);
  }

  // moment: 0 amanhecer, 1 pôr do sol, 1.25 noite.
  update(dt, moment, focus) {
    this.time += dt;
    this.sea.material.uniforms.time.value = this.time;
    this.sea.position.y = Math.sin(this.time * .7) * .05;
    this.boats.forEach((boat, i) => { boat.position.y = Math.sin(this.time * .9 + i * 2) * .07; boat.rotation.z = Math.sin(this.time * .7 + i) * .04; });
    this.shown = this.shown === null ? moment : this.shown + (moment - this.shown) * Math.min(1, dt * 1.2);
    const t = this.shown, k = Math.max(1, SKY.findIndex(s => s.t >= t)), a = SKY[k - 1], b = SKY[k], f = Math.min(1, Math.max(0, (t - a.t) / (b.t - a.t)));
    this.scene.background.copy(a.sky).lerp(b.sky, f);
    this.scene.fog.color.copy(this.scene.background);
    this.sun.color.copy(a.sun).lerp(b.sun, f);
    this.ambient.color.copy(a.fill).lerp(b.fill, f).lerp(new THREE.Color('#ffffff'), .35);
    this.sun.intensity = a.power + (b.power - a.power) * f;
    this.ambient.intensity = .7 + this.sun.intensity * .42;
    this.sea.material.uniforms.light.value.copy(this.sun.color).multiplyScalar(.35 + this.sun.intensity * .23);
    const angle = -.95 + Math.min(1, t) * 1.9;
    this.sun.target.position.set(Math.round(focus.x), 0, Math.round(focus.z));
    this.sun.position.copy(this.sun.target.position).add(new THREE.Vector3(Math.sin(angle) * -34, 12 + Math.cos(angle) * 26, 20));
  }
}
export { ground };
