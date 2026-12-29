// Sons da ilha. Só começam depois do primeiro toque, como o navegador exige.
const FILES = ['grito', 'grito-longe', 'galo', 'galo-errado', 'tensao', 'impacto', 'drone', 'mar'];
const KEY = 'freyja3d-som';
let ctx = null, out = null, loops = {}, on = true;
const clips = new Map();
try { on = localStorage.getItem(KEY) !== 'nao'; } catch { /* sem armazenamento */ }

export function wake() {
  if (ctx) { ctx.resume(); return; }
  try { ctx = new AudioContext(); } catch { return; }
  out = ctx.createGain();
  out.gain.value = on ? 1 : 0;
  out.connect(ctx.destination);
  for (const name of FILES) {
    fetch(`audio/${name}.mp3`).then(r => r.arrayBuffer()).then(b => ctx.decodeAudioData(b)).then(clip => {
      clips.set(name, clip);
      if (name === 'mar' || name === 'drone') {
        const source = ctx.createBufferSource(), gain = ctx.createGain();
        Object.assign(source, { buffer: clip, loop: true });
        gain.gain.value = loops[name]?.want ?? 0;
        source.connect(gain).connect(out);
        source.start();
        loops[name] = { gain };
      }
    }).catch(() => { /* sem este som, o jogo segue */ });
  }
}
export function play(name, volume = 1, rate = 1) {
  const clip = clips.get(name);
  if (!ctx || !clip) return;
  const source = ctx.createBufferSource(), gain = ctx.createGain();
  source.buffer = clip;
  source.playbackRate.value = rate;
  gain.gain.value = volume;
  source.connect(gain).connect(out);
  source.start();
}
export function loop(name, volume) {
  if (loops[name]?.gain) loops[name].gain.gain.setTargetAtTime(volume, ctx.currentTime, 1.2);
  else loops[name] = { want: volume };
}
export const enabled = () => on;
export function toggle() {
  on = !on;
  try { localStorage.setItem(KEY, on ? 'sim' : 'nao'); } catch { /* sem armazenamento */ }
  if (out) out.gain.value = on ? 1 : 0;
  return on;
}
document.addEventListener('visibilitychange', () => { if (ctx) document.hidden ? ctx.suspend() : ctx.resume(); });
