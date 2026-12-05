import test from "node:test";
import assert from "node:assert/strict";
import { boundaryStep, endHeight, hipHeightTrack, parseGlb, sequenceReport, startHeight } from "./glb-hip-height.mjs";

// GLB mínimo: rig escala 100 > Hips com trilha de translação (z em metros/100).
function makeGlb(zValues) {
  const times = zValues.map((_, i) => i / 10);
  const bin = Buffer.alloc(times.length * 4 + zValues.length * 12);
  times.forEach((time, i) => bin.writeFloatLE(time, i * 4));
  zValues.forEach((z, i) => bin.writeFloatLE(z, times.length * 4 + i * 12 + 8));
  const json = {
    nodes: [{ name: "rig", scale: [100, 100, 100], children: [1] }, { name: "mixamorig:Hips" }],
    animations: [{ channels: [{ sampler: 0, target: { node: 1, path: "translation" } }], samplers: [{ input: 0, output: 1 }] }],
    accessors: [{ bufferView: 0, count: times.length, type: "SCALAR" }, { bufferView: 1, count: zValues.length, type: "VEC3" }],
    bufferViews: [{ byteOffset: 0 }, { byteOffset: times.length * 4 }],
  };
  const jsonBuffer = Buffer.from(JSON.stringify(json));
  const padded = Buffer.concat([jsonBuffer, Buffer.alloc((4 - (jsonBuffer.length % 4)) % 4, 0x20)]);
  const header = Buffer.alloc(20);
  header.writeUInt32LE(0x46546c67, 0);
  header.writeUInt32LE(2, 4);
  header.writeUInt32LE(20 + padded.length + 8 + bin.length, 8);
  header.writeUInt32LE(padded.length, 12);
  header.writeUInt32LE(0x4e4f534a, 16);
  const binHeader = Buffer.alloc(8);
  binHeader.writeUInt32LE(bin.length, 0);
  binHeader.writeUInt32LE(0x004e4942, 4);
  return Buffer.concat([header, padded, binHeader, bin]);
}

test("altura usa a escala dos ancestrais", () => {
  const track = hipHeightTrack(parseGlb(makeGlb([0.0093, 0.0085])));
  assert.ok(Math.abs(startHeight(track) - 0.93) < 1e-4);
  assert.ok(Math.abs(endHeight(track) - 0.85) < 1e-4);
  assert.equal(track.samples.length, 2);
});

test("degrau no corte e relatório da sequência", () => {
  const enter = hipHeightTrack(parseGlb(makeGlb([0.0093, 0.0085])));
  const idle = hipHeightTrack(parseGlb(makeGlb([0.006, 0.006])));
  const exit = hipHeightTrack(parseGlb(makeGlb([0.006, 0.0068])));
  assert.ok(Math.abs(boundaryStep(enter, idle) + 0.25) < 1e-3);
  const [first, second] = sequenceReport([enter, idle, exit]);
  assert.ok(Math.abs(first.step + 0.25) < 1e-3);
  assert.ok(Math.abs(second.step) < 1e-3);
});

test("GLB sem Hips ou sem animação falha com mensagem clara", () => {
  assert.throws(() => parseGlb(Buffer.from("nao-glb-nao-glb-nao-glb")), /GLB/);
});
