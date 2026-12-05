// Spec 149: altura do quadril (mixamorig:Hips) de um clip GLB de preview, sem three.
// Altura = translação local do Hips no eixo vertical do rig × escala acumulada dos ancestrais.
import { readFileSync } from "node:fs";

const HIPS = "mixamorig:Hips";
const COMPONENTS = { SCALAR: 1, VEC3: 3, VEC4: 4 };

export function parseGlb(buffer) {
  const view = new DataView(buffer.buffer, buffer.byteOffset, buffer.byteLength);
  if (view.getUint32(0, true) !== 0x46546c67) throw new Error("Arquivo não é GLB.");
  const jsonLength = view.getUint32(12, true);
  const json = JSON.parse(buffer.subarray(20, 20 + jsonLength).toString("utf8"));
  const binStart = 20 + jsonLength + 8;
  return { json, bin: buffer.subarray(binStart) };
}

function readAccessor({ json, bin }, index) {
  const accessor = json.accessors[index];
  const view = json.bufferViews[accessor.bufferView];
  const size = COMPONENTS[accessor.type];
  const start = bin.byteOffset + (view.byteOffset ?? 0) + (accessor.byteOffset ?? 0);
  const floats = new Float32Array(bin.buffer.slice(start, start + accessor.count * size * 4));
  return Array.from({ length: accessor.count }, (_, i) => Array.from(floats.subarray(i * size, i * size + size)));
}

function ancestorScale(json, nodeIndex) {
  const parents = new Map();
  json.nodes.forEach((node, index) => (node.children ?? []).forEach((child) => parents.set(child, index)));
  let scale = 1;
  for (let at = parents.get(nodeIndex); at !== undefined; at = parents.get(at)) scale *= json.nodes[at].scale?.[0] ?? 1;
  return scale;
}

// Retorna { duration, samples: [{ time, height }] } da altura do quadril, em metros.
export function hipHeightTrack(glb) {
  const { json } = glb;
  const nodeIndex = json.nodes.findIndex((node) => node.name === HIPS);
  if (nodeIndex < 0) throw new Error(`Nó ${HIPS} não encontrado.`);
  const animation = json.animations?.[0];
  const channel = animation?.channels.find((item) => item.target.node === nodeIndex && item.target.path === "translation");
  if (!channel) throw new Error("Clip sem trilha de translação do quadril.");
  const sampler = animation.samplers[channel.sampler];
  const times = readAccessor(glb, sampler.input).map((item) => item[0]);
  const values = readAccessor(glb, sampler.output);
  const scale = ancestorScale(json, nodeIndex);
  // Eixo vertical do rig exportado: Z local do Hips (rig com rotação de -90° em X).
  const samples = times.map((time, i) => ({ time, height: values[i][2] * scale }));
  return { duration: times.at(-1) ?? 0, samples };
}

export function hipHeightOfFile(path) {
  return hipHeightTrack(parseGlb(readFileSync(path)));
}

export const startHeight = (track) => track.samples[0].height;
export const endHeight = (track) => track.samples.at(-1).height;

// Degrau (m) no corte entre o fim de um clip e o início do próximo; positivo = sobe.
export function boundaryStep(previous, next) {
  return startHeight(next) - endHeight(previous);
}

// Relatório de uma sequência de clips: degraus em cada corte, em ordem.
export function sequenceReport(tracks) {
  return tracks.slice(1).map((track, i) => ({ from: i, to: i + 1, step: boundaryStep(tracks[i], track) }));
}

if (import.meta.url === `file://${process.argv[1]}`) {
  const tracks = process.argv.slice(2).map(hipHeightOfFile);
  tracks.forEach((track, i) => console.log(`clip ${i}: início ${startHeight(track).toFixed(3)} m · fim ${endHeight(track).toFixed(3)} m`));
  for (const cut of sequenceReport(tracks)) console.log(`corte ${cut.from}→${cut.to}: ${(cut.step * 100).toFixed(1)} cm`);
}
