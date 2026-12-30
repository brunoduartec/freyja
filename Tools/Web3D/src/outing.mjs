// Saída de um suspeito: ele anda sozinho até um lugar, faz algo que não faria na frente dos outros e volta.
// Nilo precisa acompanhar de longe. Sem DOM e sem three.js: `actor` só tem x, z, place, face e speed.
import { PLACES, free, route } from './layout.mjs';

export const NOTICE = 3.6;  // mais perto que isto, a pessoa percebe
export const SIGHT = 11;    // daqui dá para ver o que ela faz
const STAY = 24, LOOK = 1.4, GO = 1.9, BACK = 2.4;

export class Outing {
  constructor(id, actor, to, home = [actor.x, actor.z]) {
    this.id = id;
    this.actor = actor;
    this.home = home;
    this.path = route([actor.x, actor.z], free(...PLACES[to], .5));
    this.phase = 'go';
    this.time = this.look = this.walked = 0;
    this.armed = false; // quem já estava ao lado na saída tem tempo de se afastar
  }
  get out() { return this.phase !== 'done'; }
  get open() { return this.phase === 'go' || this.phase === 'act'; }

  walk(dt, speed) {
    const { actor } = this;
    let left = speed * dt;
    while (left > 0 && this.path.length) {
      const [x, z] = this.path[0], dx = x - actor.x, dz = z - actor.z, d = Math.hypot(dx, dz);
      if (d <= left) { actor.place(x, z); this.path.shift(); left -= d; this.walked += d; continue; }
      actor.place(actor.x + dx / d * left, actor.z + dz / d * left);
      actor.face(Math.atan2(dx, dz), dt);
      this.walked += left;
      left = 0;
    }
    actor.speed = this.path.length ? speed : 0;
    return !this.path.length;
  }
  leave() {
    this.phase = 'back';
    this.path = route([this.actor.x, this.actor.z], this.home);
  }
  // Devolve 'noticed', 'arrived', 'seen' ou 'missed' no instante em que acontece.
  update(dt, player) {
    const { actor } = this, far = Math.hypot(player.x - actor.x, player.z - actor.z);
    if (this.phase === 'back') { if (this.walk(dt, BACK)) this.phase = 'done'; return null; }
    if (!this.open) return null;
    if (far > NOTICE + 1.2 || this.walked > 9) this.armed = true;
    if (this.armed && far < NOTICE) { this.leave(); return 'noticed'; }
    if (this.phase === 'go') {
      if (!this.walk(dt, GO)) return null;
      this.phase = 'act';
      return 'arrived';
    }
    actor.speed = 0;
    this.time += dt;
    if (far < SIGHT) this.look += dt;
    if (this.look > LOOK) { this.leave(); return 'seen'; }
    if (this.time > STAY) { this.leave(); return 'missed'; }
    return null;
  }
}
