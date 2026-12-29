// Cenas curtas: véspera, grito sem volta e ataque. Cada cena é uma lista de momentos com hora marcada.
import * as THREE from 'three';
import { ground } from './layout.mjs';
import { play } from './sound.mjs';
import { AFTER } from './drama.mjs';

// kit: { scene, eye, aim, cut(), caption(text), black(on), shake(k), player, companions, residents }
const put = (v, x, up, z) => v.set(x, ground(x, z) + up, z);
export const SPOT = { killer: [-4.2, 7.4], victim: [3.6, 7.2] };

export function blood(scene, x, z) {
  const pool = new THREE.Mesh(new THREE.CircleGeometry(1, 14).rotateX(-Math.PI / 2), new THREE.MeshBasicMaterial({ color: '#4d1026', polygonOffset: true, polygonOffsetFactor: -4, polygonOffsetUnits: -4 }));
  pool.position.set(x, ground(x, z) + .05, z);
  pool.scale.setScalar(.05);
  scene.add(pool);
  return pool;
}
// Corre até perto de um ponto. Devolve a distância que falta.
function run(actor, [x, z], speed, dt, stop = .9) {
  const dx = x - actor.x, dz = z - actor.z, d = Math.hypot(dx, dz);
  actor.speed = 0;
  if (d > stop) {
    actor.speed = speed;
    actor.place(actor.x + dx / d * Math.min(speed * dt, d - stop), actor.z + dz / d * Math.min(speed * dt, d - stop));
    actor.turn(Math.atan2(dx, dz));
  }
  return d;
}

// Véspera: do barco, os três veem um marinheiro morrer no largo.
export function eve(kit, sailor, shade) {
  const { eye, aim } = kit, at = [2.6, 7];
  let pool;
  sailor.place(...at); sailor.turn(.25);
  shade.place(-7.5, -8.5); shade.group.visible = false;
  return {
    moment: 1.04, cast: [sailor, shade, kit.player, ...kit.companions], length: 18.6,
    beats: [
      [0, () => { kit.black(false); kit.caption('Véspera. Vocês atracam ao pôr do sol.'); }],
      [3.6, () => { kit.cut(); kit.caption('Marinheiro: «Durmam a bordo. Depois que o sol encosta no mar, aqui ninguém abre a porta.»'); }],
      [8, () => { play('grito', .9); kit.caption(''); kit.shake(.5); kit.cut(); shade.group.visible = true; }],
      [8.4, () => play('tensao', .8)],
      [11.1, () => { kit.black(true); play('impacto'); }],
      [12.7, () => { kit.black(false); kit.cut(); pool = blood(kit.scene, ...sailor.fall()); shade.group.visible = false; kit.caption('Atrás de uma porta trancada, alguém diz: «Foi o galo.»'); }],
      [17.4, () => { kit.black(true); kit.caption(''); }],
    ],
    tick(t, dt) {
      if (t < 3.6) { eye.set(7.1 - t * .1, 3.5, 39.6 - t * .5); aim.set(5.2, 2.3, 24); }
      else if (t < 8) { const k = (t - 3.6) * .12; put(eye, 4.1 - k, 1.7, 10 - k); put(aim, 2.6, 1.15, 7); }
      else if (t < 12.7) {
        put(eye, 4.3, 1.9, 10.2); put(aim, 1.2, 1.2, 2.6);
        sailor.turn(sailor.yaw + (Math.atan2(shade.x - sailor.x, shade.z - sailor.z) - sailor.yaw) * Math.min(1, dt * 6));
        if (t > 8.9) run(shade, t < 9.6 ? [-4.2, 3.4] : at, 7.4, dt);
      } else { put(eye, 5.4 + (t - 12.7) * .12, 3.7, 12.6); put(aim, 2.4, -.6, 7.4); pool.scale.setScalar(Math.min(1.15, .05 + (t - 12.7) * .3)); }
    },
    end() { pool?.removeFromParent(); sailor.group.removeFromParent(); shade.group.removeFromParent(); },
  };
}

// O grito: daqui não há volta.
export function scream(kit, one, name) {
  one.place(...SPOT.killer); one.turn(.5);
  return {
    moment: 1, cast: [one], length: 5.4, red: true,
    beats: [
      [0, () => { kit.black(false); kit.cut(); play('tensao', .9); kit.caption(`O sol toca o mar. ${name} para no meio do largo.`); }],
      [1.7, () => { one.fury = 1; play('grito'); kit.shake(.7); kit.caption(`${name} grita com duas vozes. O lagarto já não serve.`); }],
    ],
    tick(t) { const k = Math.max(0, 1.7 - t) * .5; put(eye(kit), one.x + 1.1 + k * .5, 1.35, one.z + 2 + k); put(kit.aim, one.x, 1.12, one.z); },
    end() {},
  };
}
const eye = kit => kit.eye;

export function attack(kit, one, victim, names) {
  let pool;
  one.place(...SPOT.killer); one.turn(Math.PI / 2);
  victim.place(...SPOT.victim); victim.turn(-Math.PI / 2);
  const [vx, vz] = SPOT.victim;
  return {
    moment: 1.04, cast: [one, victim], length: 16.4, red: true,
    beats: [
      [0, () => { kit.black(false); kit.cut(); one.fury = 1; play('grito', 1, .92); kit.shake(.7); kit.caption(''); }],
      [2.1, () => { kit.cut(); kit.caption(`${names[1]} não consegue correr.`); }],
      [4.6, () => { kit.black(true); play('impacto'); play('tensao', .7); kit.caption(''); one.fury = one.jolt = 0; one.odd = false; }],
      [6.4, () => { kit.black(false); kit.cut(); pool = blood(kit.scene, ...victim.fall()); one.place(vx - 1.5, vz + .3); one.turn(1.9); }],
      [10.4, () => { kit.cut(); one.turn(.4); kit.caption(AFTER[one.id]); }],
    ],
    tick(t, dt) {
      if (t < 2.1) { put(eye(kit), one.x + 1.9, 1.25, one.z + 1); put(kit.aim, one.x, 1.1, one.z); }
      else if (t < 6.4) {
        put(eye(kit), vx + 2.7, 1.75, vz + .8); put(kit.aim, vx - 6, .9, vz);
        if (t > 2.6) run(one, SPOT.victim, 4.6, dt);
      } else if (t < 10.4) { put(eye(kit), vx + .5, 4.2, vz + 7); put(kit.aim, vx + .2, .1, vz); one.speed = 0; }
      else { put(eye(kit), one.x + 1, 1.5, one.z + 2.5); put(kit.aim, one.x, .95, one.z); }
      if (pool) pool.scale.setScalar(Math.min(1.15, .05 + (t - 6.4) * .22));
    },
    end() { one.fury = 0; one.jolt = 0; if (!victim.fallen) { pool = blood(kit.scene, ...victim.fall()); one.place(vx - 1.5, vz + .3); one.turn(.4); } pool.scale.setScalar(1.15); return pool; },
  };
}
