// Personagens: o andar e o parado do Nilo são transportados para o esqueleto de cada morador.
import * as THREE from 'three';
import { clone } from '../vendor/SkeletonUtils.js';
import { free, ground, walkable } from './layout.mjs';

const PAIRS = {
  Hips: 'Hips', Spine: 'Spine', Chest: 'Spine1', UpperChest: 'Spine2', Neck: 'Neck', Head: 'Head',
  ...Object.fromEntries(['Left', 'Right'].flatMap(s => [
    [`${s}_Shoulder`, `${s}Shoulder`], [`${s}_UpperArm`, `${s}Arm`], [`${s}_LowerArm`, `${s}ForeArm`], [`${s}_Hand`, `${s}Hand`],
    [`${s}_UpperLeg`, `${s}UpLeg`], [`${s}_LowerLeg`, `${s}Leg`], [`${s}_Foot`, `${s}Foot`], [`${s}_Toes`, `${s}ToeBase`],
  ])),
};
const HEIGHTS = { nilo: 1.72, lara: 1.68, breno: 1.76, tomas: 1.25, duda: 1.35, caio: 1.6, artur: 1.8, joaquim: 1.68, dalva: 1.58, elisa: 1.55, teresa: 1.58,
  marinheiro: .66, vulto: .68 }; // a malha destes dois vem encolhida dentro do esqueleto: na tela dão 1,72 m
const skinOf = root => { let skin; root.traverse(n => { if (n.isSkinnedMesh) skin = n; }); return skin; };
const plain = name => PAIRS[name] ?? name.replace(/^mixamorig:?/, '');
// Os clipes foram feitos com os braços abertos: aqui eles descem para junto do corpo.
const DROP = { Left: new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(0, 0, 1), -.5), Right: new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(0, 0, 1), .5) };
const bindOf = skin => new Map(skin.skeleton.bones.map((bone, i) => {
  const q = new THREE.Quaternion();
  skin.skeleton.boneInverses[i].clone().invert().decompose(new THREE.Vector3(), q, new THREE.Vector3());
  return [plain(bone.name), q];
}));

// Amostra um clipe do Nilo: rotação de cada osso no mundo, relativa à pose de repouso.
export function sampleClip(gltf, pattern, frames) {
  const root = clone(gltf.scene), skin = skinOf(root), bind = bindOf(skin);
  const clip = gltf.animations.find(a => pattern.test(a.name));
  const mixer = new THREE.AnimationMixer(root);
  mixer.clipAction(clip).play();
  const poses = [];
  for (let f = 0; f <= frames; f++) {
    mixer.setTime(Math.min(clip.duration * f / frames, clip.duration - 1e-4));
    root.updateMatrixWorld(true);
    const pose = new Map();
    for (const bone of skin.skeleton.bones) {
      const target = PAIRS[bone.name];
      if (target) pose.set(target, bone.getWorldQuaternion(new THREE.Quaternion()).multiply(bind.get(plain(bone.name)).clone().invert()));
    }
    for (const side of ['Left', 'Right']) for (const part of ['Arm', 'ForeArm', 'Hand']) {
      pose.get(side + part).premultiply(DROP[side]);
    }
    poses.push(pose);
  }
  return { poses, duration: clip.duration };
}

function carry(root, sample, name) {
  const skin = skinOf(root), bind = bindOf(skin), tracks = new Map();
  root.updateMatrixWorld(true);
  const bones = skin.skeleton.bones, set = new Set(bones);
  const tops = bones.filter(b => !set.has(b.parent));
  const times = sample.poses.map((_, i) => sample.duration * i / (sample.poses.length - 1));
  for (const pose of sample.poses) {
    const visit = (bone, parent) => {
      const key = plain(bone.name), rest = bind.get(key);
      const delta = pose.get(key);
      const restParent = set.has(bone.parent) ? bind.get(plain(bone.parent.name)) : parent;
      const world = delta ? delta.clone().multiply(rest) : parent.clone().multiply(restParent.clone().invert().multiply(rest));
      const local = parent.clone().invert().multiply(world);
      if (!tracks.has(bone.name)) tracks.set(bone.name, []);
      tracks.get(bone.name).push(...local.toArray());
      bone.children.forEach(child => { if (set.has(child)) visit(child, world); });
    };
    for (const top of tops) visit(top, top.parent.getWorldQuaternion(new THREE.Quaternion()));
  }
  return new THREE.AnimationClip(name, sample.duration, [...tracks].map(([bone, values]) => new THREE.QuaternionKeyframeTrack(`${bone}.quaternion`, times, values)));
}

export class Actor {
  constructor(id, gltf, samples) {
    this.id = id;
    this.tall = HEIGHTS[id] ?? 1.7;
    this.body = clone(gltf.scene);
    this.group = new THREE.Group();
    this.group.add(this.body);
    this.mixer = new THREE.AnimationMixer(this.body);
    const own = pattern => gltf.animations.find(a => pattern.test(a.name));
    const idle = samples ? carry(this.body, samples.idle, 'idle') : own(/idle/i), walk = samples ? carry(this.body, samples.walk, 'walk') : own(/walk/i) ?? own(/run/i);
    const box = new THREE.Box3().setFromObject(this.body);
    this.body.scale.multiplyScalar(this.tall / (box.max.y - box.min.y));
    this.body.position.y = -box.min.y * this.body.scale.y;
    this.body.traverse(n => { n.frustumCulled = false; });
    this.bones = {};
    this.body.traverse(n => { if (n.isBone) this.bones[plain(n.name)] = n; });
    this.rest = new Map();
    this.jolt = 0;
    this.fury = 0;
    this.idle = this.mixer.clipAction(idle);
    this.walk = this.mixer.clipAction(walk);
    this.idle.play();
    this.walk.play();
    this.idle.time = Math.random() * idle.duration;
    this.pace = 0;
    this.speed = 0;
    this.yaw = 0;
  }
  get x() { return this.group.position.x; }
  get z() { return this.group.position.z; }
  turn(yaw) { this.yaw = yaw; this.group.rotation.y = yaw; }
  place(x, z) { this.group.position.set(x, ground(x, z), z); }
  face(yaw, dt) {
    const d = Math.atan2(Math.sin(yaw - this.yaw), Math.cos(yaw - this.yaw));
    this.yaw += d * Math.min(1, dt * 10);
    this.group.rotation.y = this.yaw;
  }
  lookAt(x, z, dt) { this.face(Math.atan2(x - this.x, z - this.z), dt); }
  // Anda deslizando nas paredes. Devolve quanto andou.
  step(dx, dz) {
    const { x, z } = this;
    if (walkable(x + dx, z + dz)) this.place(x + dx, z + dz);
    else if (walkable(x + dx, z)) this.place(x + dx, z);
    else if (walkable(x, z + dz)) this.place(x, z + dz);
    return Math.hypot(this.x - x, this.z - z);
  }
  animate(dt) {
    this.pace += (this.speed - this.pace) * Math.min(1, dt * 9);
    const w = Math.min(1, this.pace / 1.1);
    this.walk.setEffectiveWeight(w);
    this.idle.setEffectiveWeight(1 - w);
    this.walk.timeScale = Math.max(.6, this.pace / 1.75);
    // O mixer só regrava osso que mudou: devolve antes a pose que o contorcer mexeu.
    for (const [bone, pose] of this.rest) bone.quaternion.copy(pose);
    this.rest.clear();
    this.mixer.update(dt);
    this.jolt = Math.max(0, this.jolt - dt);
    if (this.jolt || this.fury || this.bent) this.contort(dt);
  }
  // Corpo que falha: tranco curto (jolt), grito com a cabeça para trás e os braços abertos (fury).
  contort() {
    this.bent = Boolean(this.jolt || this.fury);
    const wild = Math.max(this.fury, this.jolt ? .8 : 0), shake = k => (Math.random() - .5) * k * wild;
    this.body.rotation.set(shake(.1), shake(.22), shake(.12));
    if (!this.bent) return;
    this.group.updateMatrixWorld(true);
    const ahead = new THREE.Vector3(Math.sin(this.yaw), 0, Math.cos(this.yaw)), side = new THREE.Vector3(ahead.z, 0, -ahead.x);
    this.bend('Head', side, -.4 * this.fury + shake(.4));
    this.bend('Head', ahead, (this.jolt ? .75 : 0) + shake(.5));
    this.bend('LeftArm', ahead, 1.1 * this.fury + shake(.4));
    this.bend('RightArm', ahead, -1.1 * this.fury + shake(.4));
  }
  bend(name, axis, angle) {
    const bone = this.bones[name];
    if (!bone) return;
    if (!this.rest.has(bone)) this.rest.set(bone, bone.quaternion.clone());
    const parent = bone.parent.getWorldQuaternion(new THREE.Quaternion());
    const turn = new THREE.Quaternion().setFromAxisAngle(axis, angle);
    bone.quaternion.premultiply(parent.clone().invert().multiply(turn).multiply(parent));
    bone.updateMatrixWorld(true);
  }
  // Corpo caído de costas. Devolve onde fica o peito.
  fall() {
    this.fallen = true;
    this.group.rotation.set(-Math.PI / 2, this.yaw, 0, 'YXZ');
    this.group.position.y = ground(this.x, this.z) + .16;
    return [this.x - Math.sin(this.yaw) * 1.15, this.z - Math.cos(this.yaw) * 1.15];
  }
}

// Morador: passeia perto do posto e para quando Nilo chega.
export class Resident extends Actor {
  constructor(id, gltf, samples, post) {
    super(id, gltf, samples);
    this.post = post;
    this.place(...post);
    this.wait = 2 + Math.random() * 8;
    this.odd = false;   // quem está possuído não passeia nem se vira para Nilo
    this.stage = 0;     // quanto a possessão já aparece no corpo
    this.nextJolt = 3;
    this.goal = null;
    this.turn(Math.random() * 6);
  }
  update(dt, player, busy) {
    const near = Math.hypot(player.x - this.x, player.z - this.z);
    this.speed = 0;
    if (this.odd && this.stage && (this.nextJolt -= dt) < 0) {
      this.jolt = .18 + this.stage * .16;
      this.nextJolt = (this.stage > 1 ? 1.4 : 3) + Math.random() * 2.5;
    }
    if (near < 4.5 || busy || this.odd) {
      this.goal = null;
      if (near < 4.5 && (busy || !this.odd)) this.lookAt(player.x, player.z, dt * .6);
    } else if (this.goal) {
      const dx = this.goal[0] - this.x, dz = this.goal[1] - this.z, d = Math.hypot(dx, dz);
      const moved = d > .15 ? this.step(dx / d * dt, dz / d * dt) : 0;
      if (moved < dt * .3) this.goal = null;
      else { this.speed = 1; this.face(Math.atan2(dx, dz), dt); }
    } else if ((this.wait -= dt) < 0) {
      this.wait = 5 + Math.random() * 9;
      const a = Math.random() * 7;
      this.goal = free(this.post[0] + Math.cos(a) * 2.2, this.post[1] + Math.sin(a) * 2.2);
    }
    if (near < 40) this.animate(dt);
  }
}

// Lara e Breno seguem o rastro de Nilo.
export class Companion extends Actor {
  constructor(id, gltf, samples, lag) { super(id, gltf, samples); this.lag = lag; }
  update(dt, player, trail) {
    const goal = trail[Math.max(0, trail.length - 1 - Math.round(this.lag / .25))] ?? [player.x, player.z];
    const dx = goal[0] - this.x, dz = goal[1] - this.z, d = Math.hypot(dx, dz);
    this.speed = 0;
    if (d > 14) this.place(...goal);
    else if (d > .3 && Math.hypot(player.x - this.x, player.z - this.z) > this.lag * .7) {
      this.speed = Math.min(5, .9 + d * 1.6);
      const k = Math.min(d, this.speed * dt) / d;
      this.place(this.x + dx * k, this.z + dz * k);
      this.face(Math.atan2(dx, dz), dt);
    }
    this.animate(dt);
  }
}

// Lagarto arisco: foge de quem corre, cansa depois de três sustos.
export class Lizard {
  constructor(gltf) {
    this.group = new THREE.Group();
    this.body = clone(gltf.scene);
    const box = new THREE.Box3().setFromObject(this.body), size = box.getSize(new THREE.Vector3());
    this.body.scale.multiplyScalar(1.15 / Math.max(size.x, size.z));
    this.body.position.y = -box.min.y * this.body.scale.y;
    this.group.add(this.body);
    skinOf(this.body).frustumCulled = false;
    this.mixer = new THREE.AnimationMixer(this.body);
    this.mixer.clipAction(gltf.animations[0]).play();
    this.group.visible = false;
    this.scares = 0;
    this.goal = null;
  }
  get x() { return this.group.position.x; }
  get z() { return this.group.position.z; }
  appear([x, z]) {
    const spot = free(x, z, .4);
    this.group.position.set(spot[0], ground(...spot), spot[1]);
    this.group.visible = true;
    this.home = spot;
    this.goal = null;
    this.scares = 0;
  }
  // bait: onde Nilo deixou a fruta. Sem ela, o lagarto foge de qualquer um; com ela, vem comer se houver distância.
  // Devolve true no instante em que se assusta.
  update(dt, player, speed, bait = null) {
    const near = Math.hypot(player.x - this.x, player.z - this.z);
    let scared = false;
    this.eating = Boolean(bait) && Math.hypot(bait[0] - this.x, bait[1] - this.z) < .7;
    if (!this.goal && near < 4.6 && (this.eating || bait ? speed > 2.6 : true)) {
      const away = Math.atan2(this.z - player.z, this.x - player.x);
      for (const turn of [0, .5, -.5, 1, -1, 1.6, -1.6, 2.3]) {
        const goal = [this.x + Math.cos(away + turn) * 6, this.z + Math.sin(away + turn) * 6];
        const clear = [.25, .5, .75, 1].every(k => walkable(this.x + (goal[0] - this.x) * k, this.z + (goal[1] - this.z) * k, .4));
        if (clear && Math.hypot(goal[0] - this.home[0], goal[1] - this.home[1]) < 13) { this.goal = goal; break; }
      }
      if (this.goal) { this.scares += 1; scared = true; this.wary = 2.5; }
    }
    this.wary = Math.max(0, (this.wary ?? 0) - dt);
    if (bait && !this.goal && !this.eating && !this.wary && Math.hypot(player.x - bait[0], player.z - bait[1]) > 3.2) {
      const dx = bait[0] - this.x, dz = bait[1] - this.z, d = Math.hypot(dx, dz), k = Math.min(1, 2.4 * dt / d), x = this.x + dx * k, z = this.z + dz * k;
      this.group.position.set(x, ground(x, z), z);
      this.group.rotation.y = Math.atan2(dx, dz);
      this.mixer.update(dt * 1.2);
      return false;
    }
    if (this.goal) {
      const dx = this.goal[0] - this.x, dz = this.goal[1] - this.z, d = Math.hypot(dx, dz), k = Math.min(1, 7.5 * dt / Math.max(d, .001));
      const x = this.x + dx * k, z = this.z + dz * k;
      this.group.position.set(x, ground(x, z), z);
      this.group.rotation.y = Math.atan2(dx, dz);
      if (d < .1) this.goal = null;
    }
    this.mixer.update(this.goal ? dt * 3 : dt * .35);
    return scared;
  }
}
