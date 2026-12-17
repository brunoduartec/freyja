import assert from "node:assert/strict";
import { spawn } from "node:child_process";
import { createHash } from "node:crypto";
import { chmod, copyFile, mkdir, mkdtemp, readFile, readdir, rename, rm, symlink, writeFile } from "node:fs/promises";
import { createServer as createTcpServer } from "node:net";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { after, before, test } from "node:test";
import { deflateSync } from "node:zlib";
import { absoluteTimeAt } from "./action-lifecycle-state.js";

const sourceDirectory = dirname(fileURLToPath(import.meta.url));
let fixtureRoot;
let previewRoot;
let dataRoot;
let bridgeRoot;
let port;
let service;
let serviceOutput = "";

const asset = (guid, localFileId) => ({ guid, localFileId });
const sha256 = (value) => createHash("sha256").update(value).digest("hex");

function makeManifest(includeLeftHand = true) {
  const characterBytes = Buffer.from("character preview fixture");
  const propBytes = Buffer.from("bucket preview fixture");
  const manifest = {
    schemaVersion: 1,
    generationId: "099-contract-test-generation",
    exporter: { name: "UnityGLTF", version: "2.25.1" },
    character: { id: "ivo", name: "Ivo", sourceAsset: asset("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "1001"), previewPath: "ivo.glb" },
    clips: [{ id: "clip-id", name: "Test clip", sourceAsset: asset("bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "1002"), exportedName: "Test clip", durationSeconds: 1 }],
    bones: [
      { id: "right-hand", name: "Mão direita", semanticId: "RightHand", nodePath: "Ivo/Rig/RightHand" },
      ...(includeLeftHand ? [{ id: "left-hand", name: "Mão esquerda", semanticId: "LeftHand", nodePath: "Ivo/Rig/LeftHand" }] : []),
    ],
    props: [{ id: "bucket", name: "Balde", sourceAsset: asset("cccccccccccccccccccccccccccccccc", "1003"), previewPath: "bucket.glb" }],
    integrity: { algorithm: "SHA-256", manifestPayload: "", characterGlb: "", propGlb: "", generation: "" },
  };
  const characterHash = sha256(characterBytes);
  const propHash = sha256(propBytes);
  const provisional = JSON.stringify(manifest, null, 2) + "\n";
  const unsignedPayload = provisional.replace(/,\s*"integrity"\s*:\s*\{[^{}]*\}\s*(?=\})/s, "");
  const payloadHash = sha256(Buffer.from(unsignedPayload));
  Object.assign(manifest.integrity, {
    manifestPayload: payloadHash,
    characterGlb: characterHash,
    propGlb: propHash,
    generation: sha256(Buffer.from(manifest.generationId + "\n" + characterHash + "\n" + propHash + "\n" + payloadHash)),
  });
  return { manifest, characterBytes, propBytes };
}

async function writeManifest(includeLeftHand = true) {
  const { manifest, characterBytes, propBytes } = makeManifest(includeLeftHand);
  await writeFile(join(previewRoot, "manifest.json"), JSON.stringify(manifest, null, 2) + "\n");
  await writeFile(join(previewRoot, "ivo.glb"), characterBytes);
  await writeFile(join(previewRoot, "bucket.glb"), propBytes);
  return manifest;
}

async function writeFishGeneration(generationId, compatibleGenerations = []) {
  const fixture = makeManifest();
  const { manifest, characterBytes, propBytes } = fixture;
  manifest.generationId = generationId;
  manifest.compatibleGenerations = compatibleGenerations;
  manifest.character.name = "Ivo " + generationId;
  manifest.clips[0].name = "Fishing clip " + generationId;
  manifest.clips[0].exportedName = manifest.clips[0].name;
  manifest.props[0].name = "Rod " + generationId;
  manifest.character.previewPath = "generations/fish/" + generationId + "/ivo.glb";
  manifest.props[0].previewPath = "generations/fish/" + generationId + "/bucket.glb";
  const integrity = manifest.integrity;
  delete manifest.integrity;
  manifest.integrity = integrity;
  const characterHash = sha256(characterBytes);
  const propHash = sha256(propBytes);
  const provisional = JSON.stringify(manifest, null, 2) + "\n";
  const unsignedPayload = provisional.replace(/,\s*\"integrity\"\s*:\s*\{[^{}]*\}\s*(?=\})/s, "");
  const payloadHash = sha256(Buffer.from(unsignedPayload));
  Object.assign(manifest.integrity, {
    manifestPayload: payloadHash,
    characterGlb: characterHash,
    propGlb: propHash,
    generation: sha256(Buffer.from(generationId + "\n" + characterHash + "\n" + propHash + "\n" + payloadHash)),
  });
  const directory = join(previewRoot, "generations", "fish", generationId);
  await mkdir(directory, { recursive: true });
  await writeFile(join(directory, "manifest.json"), JSON.stringify(manifest, null, 2) + "\n");
  await writeFile(join(directory, "ivo.glb"), characterBytes);
  await writeFile(join(directory, "bucket.glb"), propBytes);
  return { manifest, directory };
}

async function allocatePort() {
  const server = createTcpServer();
  await new Promise((resolve) => server.listen(0, "127.0.0.1", resolve));
  const address = server.address();
  await new Promise((resolve, reject) => server.close((error) => error ? reject(error) : resolve()));
  return address.port;
}

// Substituto do renderizador headless nos testes: o modo (ok, slow, fail) e o PNG vêm de arquivos do fixture.
const captureRunnerStub = `import { readFile, writeFile } from "node:fs/promises";
const base = new URL(".", import.meta.url);
const read = (name, fallback) => readFile(new URL(name, base), "utf8").then(value => value.trim(), () => fallback);
export async function renderAttachment() { throw new Error("stub: WebGL indisponível"); }
export async function renderAction(origin, payload) {
  await writeFile(new URL("runner-last.json", base), JSON.stringify(payload));
  const mode = await read("runner-mode.txt", "ok");
  if (mode === "fail") throw new Error("stub: WebGL indisponível");
  if (mode === "slow") await new Promise(resolve => setTimeout(resolve, 1500));
  return { pngBase64: await read("runner-png.txt", ""), camera: { position: [0, 1, 2], target: [0, 1, 0], fov: 30 } };
}
`;

async function startService() {
  serviceOutput = "";
  service = spawn(process.execPath, [join(fixtureRoot, "server.mjs")], {
    cwd: fixtureRoot,
    env: { ...process.env, PORT: String(port), STUDIO_AGENT_TOKEN: "test-fixture-token", STUDIO_WORKSPACE: fixtureRoot, STUDIO_BRIDGE_ROOT: bridgeRoot,
      STUDIO_RECIPES_PATH: join(fixtureRoot, "unity", "execution", "recipes.json"),
      STUDIO_IMPORTED_ACTIONS_ROOT: join(fixtureRoot, "unity", "actions"),
      STUDIO_TIMING_CAPABILITIES_PATH: join(fixtureRoot, "timing-capabilities.json") },
    stdio: ["ignore", "pipe", "pipe"],
  });
  service.stdout.on("data", (chunk) => { serviceOutput += chunk.toString(); });
  service.stderr.on("data", (chunk) => { serviceOutput += chunk.toString(); });
  for (let attempt = 0; attempt < 50; attempt += 1) {
    if (service.exitCode !== null) throw new Error("StudioProof saiu ao iniciar: " + serviceOutput);
    try {
      const response = await fetch(`http://127.0.0.1:${port}/api/manifest`);
      if (response.ok) return;
    } catch {}
    await new Promise((resolve) => setTimeout(resolve, 40));
  }
  throw new Error("StudioProof não iniciou: " + serviceOutput);
}

async function stopService() {
  if (!service || service.exitCode !== null) return;
  const exited = new Promise((resolve) => service.once("exit", resolve));
  service.kill("SIGTERM");
  await exited;
  service = null;
}

function makeDocument(manifest, semanticId = "RightHand", nodePath = "Ivo/Rig/RightHand") {
  return {
    schemaVersion: 1,
    id: "ivo-water-bucket-proof",
    generationId: manifest.generationId,
    character: { ...manifest.character.sourceAsset },
    clip: { ...manifest.clips[0].sourceAsset, id: manifest.clips[0].id },
    prop: { ...manifest.props[0].sourceAsset, id: manifest.props[0].id },
    bone: { semanticId, nodePath },
    baselineTransform: { localPosition: [0, 0, 0], localRotation: [0, 0, 0, 1], localScale: [1, 1, 1] },
    localPosition: [0, 0, 0],
    localRotation: [0, 0, 0, 1],
    localScale: [1, 1, 1],
    revision: "",
  };
}

async function putDocument(document, etagHeaders) {
  return fetch(`http://127.0.0.1:${port}/api/document`, {
    method: "PUT",
    headers: { authorization: "Bearer test-fixture-token", "Content-Type": "application/json", ...etagHeaders },
    body: JSON.stringify(document),
  });
}

function crc32(value) {
  let crc = 0xffffffff;
  for (const byte of value) {
    crc ^= byte;
    for (let bit = 0; bit < 8; bit += 1) crc = (crc >>> 1) ^ (-(crc & 1) & 0xedb88320);
  }
  return (crc ^ 0xffffffff) >>> 0;
}

function pngChunk(type, data) {
  const name = Buffer.from(type);
  const length = Buffer.alloc(4);
  length.writeUInt32BE(data.length);
  const checksum = Buffer.alloc(4);
  checksum.writeUInt32BE(crc32(Buffer.concat([name, data])));
  return Buffer.concat([length, name, data, checksum]);
}

function makePng(width, height) {
  const signature = Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]);
  const header = Buffer.alloc(13);
  header.writeUInt32BE(width, 0);
  header.writeUInt32BE(height, 4);
  header[8] = 8;
  header[9] = 6;
  const pixels = deflateSync(Buffer.alloc((width * 4 + 1) * height));
  return Buffer.concat([signature, pngChunk("IHDR", header), pngChunk("IDAT", pixels), pngChunk("IEND", Buffer.alloc(0))]);
}

async function createSavedDocument() {
  const manifest = await writeManifest(true);
  await rm(join(dataRoot, "attachment.json"), { force: true });
  const created = await putDocument(makeDocument(manifest), { "If-None-Match": "*" });
  assert.equal(created.status, 200);
  return { manifest, document: await created.json(), etag: created.headers.get("ETag") };
}

async function requestCapture(document, manifest, png = makePng(320, 320), overrides = {}, sampleId = "collect_water") {
  return fetch(`http://127.0.0.1:${port}/api/captures?sample=${encodeURIComponent(sampleId)}`, {
    method: "POST",
    headers: { authorization: "Bearer test-fixture-token", "Content-Type": "application/json" },
    body: JSON.stringify({
      schemaVersion: 1,
      origin: "saved",
      document,
      generationId: manifest.generationId,
      clipId: manifest.clips[0].id,
      timeSeconds: 0.25,
      cameraPreset: "detail",
      camera: { position: [0, 1, 2], target: [0, 1, 0], fov: 35 },
      width: 320,
      height: 320,
      pngBase64: png.toString("base64"),
      ...overrides,
    }),
  });
}

before(async () => {
  fixtureRoot = await mkdtemp(join(tmpdir(), "freyja-studio-proof-test-"));
  previewRoot = join(fixtureRoot, "previews");
  dataRoot = join(fixtureRoot, "data");
  bridgeRoot = join(fixtureRoot, "bridge");
  await mkdir(previewRoot, { recursive: true });
  await mkdir(dataRoot, { recursive: true });
  // Espelho mínimo do projeto Unity para a guarda de exclusão (spec 117): receitas e assets importados.
  await mkdir(join(fixtureRoot, "unity", "execution"), { recursive: true });
  await mkdir(join(fixtureRoot, "unity", "actions", "Definitions"), { recursive: true });
  await writeFile(join(fixtureRoot, "unity", "execution", "recipes.json"), JSON.stringify({ schemaVersion: 1, recipes: [] }));
  await copyFile(join(sourceDirectory, "server.mjs"), join(fixtureRoot, "server.mjs"));
  await copyFile(join(sourceDirectory, "tool-templates.mjs"), join(fixtureRoot, "tool-templates.mjs"));
  await copyFile(join(sourceDirectory, "tool-categories.mjs"), join(fixtureRoot, "tool-categories.mjs"));
  await copyFile(join(sourceDirectory, "category-fit.js"), join(fixtureRoot, "category-fit.js"));
  await copyFile(join(sourceDirectory, "routine-day-service.mjs"), join(fixtureRoot, "routine-day-service.mjs"));
  await copyFile(join(sourceDirectory, "animation-folders-service.mjs"), join(fixtureRoot, "animation-folders-service.mjs"));
  await copyFile(join(sourceDirectory, "prop-size.js"), join(fixtureRoot, "prop-size.js"));
  await copyFile(join(sourceDirectory, "action-lifecycle-state.js"), join(fixtureRoot, "action-lifecycle-state.js"));
  await copyFile(join(sourceDirectory, "action-timing-state.js"), join(fixtureRoot, "action-timing-state.js"));
  await copyFile(join(sourceDirectory, "action-scene-prep.js"), join(fixtureRoot, "action-scene-prep.js"));
  await copyFile(join(sourceDirectory, "action-event-state.js"), join(fixtureRoot, "action-event-state.js"));
  await copyFile(join(sourceDirectory, "action-goto.js"), join(fixtureRoot, "action-goto.js"));
  await copyFile(join(sourceDirectory, "action-catalog-compat.js"), join(fixtureRoot, "action-catalog-compat.js"));
  await copyFile(join(sourceDirectory, "action-publish-state.js"), join(fixtureRoot, "action-publish-state.js"));
  await copyFile(join(sourceDirectory, "template-action.js"), join(fixtureRoot, "template-action.js"));
  await copyFile(join(sourceDirectory, "template-fit.js"), join(fixtureRoot, "template-fit.js"));
  await copyFile(join(sourceDirectory, "interaction-profile.js"), join(fixtureRoot, "interaction-profile.js"));
  await copyFile(join(sourceDirectory, "interaction-frame.js"), join(fixtureRoot, "interaction-frame.js"));
  await copyFile(join(sourceDirectory, "interaction-profile-service.mjs"), join(fixtureRoot, "interaction-profile-service.mjs"));
  await copyFile(join(sourceDirectory, "storage-status.mjs"), join(fixtureRoot, "storage-status.mjs"));
  // Spec 133 (T004): página de pontos de interação servida pelo mesmo serviço (staticFiles); spec 155 (adendo): publicação.
  for (const name of ["interaction.html", "interaction.css", "interaction.js", "interaction-editor-state.js", "interaction-editor-view.js", "interaction-playback.js", "interaction-visual.js", "interaction-publish-state.js", "interaction-publish-ui-state.js"]) {
    await copyFile(join(sourceDirectory, name), join(fixtureRoot, name));
  }
  await writeFile(join(fixtureRoot, "capture-runner.mjs"), captureRunnerStub);
  await writeManifest();
  port = await allocatePort();
  await startService();
});

test("seleção de pasta exige credencial e mantém o estado pendente no bridge isolado", async () => {
  const url = `http://127.0.0.1:${port}/api/source-folders/select`;
  const unauthorized = await fetch(url, { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ category: "props" }) });
  assert.equal(unauthorized.status, 403);

  const created = await fetch(url, {
    method: "POST",
    headers: { Authorization: "Bearer test-fixture-token", "Content-Type": "application/json" },
    body: JSON.stringify({ category: "props" }),
  });
  assert.equal(created.status, 202);
  const request = await created.json();
  assert.match(request.requestId, /^[0-9a-f-]{36}$/i);
  assert.equal(request.status, "pending");

  const pending = await fetch(`${url}/${request.requestId}`, { headers: { Authorization: "Bearer test-fixture-token" } });
  assert.deepEqual(await pending.json(), { requestId: request.requestId, status: "pending" });
  const savedRequest = JSON.parse(await readFile(join(bridgeRoot, "folder-selection-request.json"), "utf8"));
  assert.equal(savedRequest.category, "props");

  const badCategory = await fetch(url, {
    method: "POST",
    headers: { Authorization: "Bearer test-fixture-token", "Content-Type": "application/json" },
    body: JSON.stringify({ category: "anything" }),
  });
  assert.equal(badCategory.status, 400);

  const requestPath = join(bridgeRoot, "folder-selection-request.json");
  const responsePath = join(bridgeRoot, "folder-selection-response.json");
  await writeFile(responsePath, JSON.stringify({ requestId: request.requestId, status: "selected" }));
  await rm(requestPath, { force: true });
  const outputFolder = await fetch(url, {
    method: "POST",
    headers: { Authorization: "Bearer test-fixture-token", "Content-Type": "application/json" },
    body: JSON.stringify({ category: "animationOutput" }),
  });
  assert.equal(outputFolder.status, 202);
  assert.equal(JSON.parse(await readFile(requestPath, "utf8")).category, "animationOutput");
  await rm(requestPath, { force: true });
});

test("preparação seletiva valida identidade, exige credencial e consulta resultado no bridge", async () => {
  await rm(join(bridgeRoot, "folder-selection-request.json"), { force: true });
  const clipId = "dddddddddddddddddddddddddddddddd:5004";
  const propId = "eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee:5005";
  await writeFile(join(previewRoot, "source-catalog.json"), JSON.stringify({
    schemaVersion: 1,
    generationId: "11111111111111111111111111111111",
    folders: { animations: { path: "Assets/_Project/Art/Characters/Residents/Moradores060/IvoBatista" }, props: { path: "Assets/_Project/Art/Props/Gameplay/CollectWater" } },
    items: [
      { id: clipId, type: "animation", name: "PickUp", status: "not-prepared" },
      { id: propId, type: "prop", name: "WaterBucket", status: "failed" },
    ],
  }));
  const url = `http://127.0.0.1:${port}/api/source-preparation`;
  const characterId = "abababababababababababababababab:100100";
  const body = { items: [{ id: clipId, type: "animation" }, { id: propId, type: "prop" }], characterId };
  const unauthorized = await fetch(url, { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) });
  assert.equal(unauthorized.status, 403);

  const created = await fetch(url, {
    method: "POST",
    headers: { Authorization: "Bearer test-fixture-token", "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
  assert.equal(created.status, 202);
  const request = await created.json();
  assert.equal(request.status, "pending");
  const saved = JSON.parse(await readFile(join(bridgeRoot, "source-preparation-request.json"), "utf8"));
  assert.deepEqual(saved.items, body.items);
  assert.equal(saved.characterId, characterId);

  const statusUrl = `${url}/${request.requestId}`;
  const unauthorizedStatus = await fetch(statusUrl);
  assert.equal(unauthorizedStatus.status, 403);
  const pending = await fetch(statusUrl, { headers: { Authorization: "Bearer test-fixture-token" } });
  assert.deepEqual(await pending.json(), { requestId: request.requestId, status: "pending" });

  const completed = { requestId: request.requestId, status: "completed", items: body.items.map(item => ({ ...item, status: "ready" })) };
  await writeFile(join(bridgeRoot, "source-preparation-response.json"), JSON.stringify(completed));
  const finished = await fetch(statusUrl, { headers: { Authorization: "Bearer test-fixture-token" } });
  assert.deepEqual(await finished.json(), completed);

  const invalid = await fetch(url, {
    method: "POST",
    headers: { Authorization: "Bearer test-fixture-token", "Content-Type": "application/json" },
    body: JSON.stringify({ items: [{ id: "../../secret", type: "prop" }] }),
  });
  assert.equal(invalid.status, 400);

  await rm(join(bridgeRoot, "source-preparation-request.json"), { force: true });
  await rm(join(bridgeRoot, "source-preparation-response.json"), { force: true });
  const concurrentRequests = await Promise.all([body, { items: [{ id: propId, type: "prop" }] }].map(payload => fetch(url, {
    method: "POST",
    headers: { Authorization: "Bearer test-fixture-token", "Content-Type": "application/json" },
    body: JSON.stringify(payload),
  })));
  assert.deepEqual(concurrentRequests.map(response => response.status).sort(), [202, 409]);

  await rm(join(bridgeRoot, "source-preparation-request.json"), { force: true });
  await rm(join(bridgeRoot, "source-preparation-response.json"), { force: true });
  await writeFile(join(previewRoot, "source-catalog.json"), JSON.stringify({
    schemaVersion: 1,
    generationId: "11111111111111111111111111111111",
    folders: { animations: { path: "Assets/_Project/Art/Animations" }, props: { path: "Assets" } },
    items: [{ id: propId, type: "prop", name: "WaterBucket", status: "not-prepared" }],
  }));
  const broadProps = await fetch(url, {
    method: "POST",
    headers: { Authorization: "Bearer test-fixture-token", "Content-Type": "application/json" },
    body: JSON.stringify({ items: [{ id: propId, type: "prop" }] }),
  });
  assert.equal(broadProps.status, 422);
});

test("status de autoria informa se a credencial enviada é aceita sem expor a chave", async () => {
  const url = `http://127.0.0.1:${port}/api/authoring-status`;
  const anonymous = await fetch(url);
  assert.equal(anonymous.status, 200);
  assert.deepEqual(await anonymous.json(), { configured: true, authorized: false });
  const wrong = await fetch(url, { headers: { Authorization: "Bearer errada" } });
  assert.equal((await wrong.json()).authorized, false);
  const valid = await fetch(url, { headers: { Authorization: "Bearer test-fixture-token" } });
  const body = await valid.json();
  assert.deepEqual(body, { configured: true, authorized: true });
  assert.equal(valid.headers.get("cache-control"), "no-store");
});

test("pasta de modelos usa a ponte e a seleção pendente pode ser cancelada sem alterar a pasta anterior", async () => {
  const requestPath = join(bridgeRoot, "folder-selection-request.json");
  const responsePath = join(bridgeRoot, "folder-selection-response.json");
  await rm(requestPath, { force: true });
  await rm(responsePath, { force: true });
  await rm(join(bridgeRoot, "source-preparation-request.json"), { force: true });
  const url = `http://127.0.0.1:${port}/api/source-folders/select`;
  const auth = { Authorization: "Bearer test-fixture-token", "Content-Type": "application/json" };
  const created = await fetch(url, { method: "POST", headers: auth, body: JSON.stringify({ category: "models" }) });
  assert.equal(created.status, 202);
  const { requestId } = await created.json();
  assert.equal(JSON.parse(await readFile(requestPath, "utf8")).category, "models");

  assert.equal((await fetch(`${url}/${requestId}`, { method: "DELETE" })).status, 403);
  assert.equal((await fetch(`${url}/not-a-uuid`, { method: "DELETE", headers: auth })).status, 400);
  const cancelled = await fetch(`${url}/${requestId}`, { method: "DELETE", headers: auth });
  assert.equal(cancelled.status, 200);
  assert.equal((await cancelled.json()).status, "cancelled");
  await assert.rejects(readFile(requestPath, "utf8"));
  const status = await fetch(`${url}/${requestId}`, { headers: auth });
  assert.equal((await status.json()).status, "cancelled");
  assert.equal((await fetch(`${url}/${requestId}`, { method: "DELETE", headers: auth })).status, 404);

  const next = await fetch(url, { method: "POST", headers: auth, body: JSON.stringify({ category: "animations" }) });
  assert.equal(next.status, 202, "uma seleção cancelada não bloqueia a próxima");
  const nextRequest = await next.json();
  const selected = { requestId: nextRequest.requestId, status: "selected", folder: { path: "Assets/Chars", guid: "c".repeat(32) } };
  await writeFile(responsePath, JSON.stringify(selected));
  await rm(requestPath, { force: true });
  assert.equal((await fetch(`${url}/${nextRequest.requestId}`, { method: "DELETE", headers: auth })).status, 404);
  assert.deepEqual(JSON.parse(await readFile(responsePath, "utf8")), selected, "cancelar depois de concluir preserva o resultado");
  await rm(responsePath, { force: true });
});

test("preparação de modelos e animações exige modelo pronto e permite repreparar para outro modelo", async () => {
  const requestPath = join(bridgeRoot, "source-preparation-request.json");
  const responsePath = join(bridgeRoot, "source-preparation-response.json");
  await rm(join(bridgeRoot, "folder-selection-request.json"), { force: true });
  const readyModel = "a1a1a1a1a1a1a1a1a1a1a1a1a1a1a1a1:400";
  const pendingModel = "b2b2b2b2b2b2b2b2b2b2b2b2b2b2b2b2:400";
  const otherCharacter = { guid: "c3c3c3c3c3c3c3c3c3c3c3c3c3c3c3c3", localFileId: "400" };
  const preparedClip = "d4d4d4d4d4d4d4d4d4d4d4d4d4d4d4d4:7400000";
  const freshClip = "e5e5e5e5e5e5e5e5e5e5e5e5e5e5e5e5:7400000";
  const catalog = {
    schemaVersion: 1, generationId: "33333333333333333333333333333333",
    folders: { models: { path: "Assets/_Project/Art/Characters" }, animations: { path: "Assets/_Project/Art/Animations" }, props: { path: "Assets/_Project/Art/Props" } },
    items: [
      { id: readyModel, type: "model", name: "Maria", status: "ready" },
      { id: pendingModel, type: "model", name: "Joao", status: "not-prepared" },
      { id: preparedClip, type: "animation", name: "Wave", status: "ready", character: otherCharacter },
      { id: freshClip, type: "animation", name: "Sit", status: "not-prepared" },
    ],
  };
  await writeFile(join(previewRoot, "source-catalog.json"), JSON.stringify(catalog));
  const url = `http://127.0.0.1:${port}/api/source-preparation`;
  const post = body => fetch(url, { method: "POST", headers: { Authorization: "Bearer test-fixture-token", "Content-Type": "application/json" }, body: JSON.stringify(body) });
  const clear = async () => { await rm(requestPath, { force: true }); await rm(responsePath, { force: true }); };
  await clear();

  assert.equal((await post({ items: [{ id: freshClip, type: "animation" }] })).status, 400, "animação sem modelo");
  assert.equal((await post({ items: [{ id: freshClip, type: "animation" }], characterId: "../x" })).status, 400);
  const notReady = await post({ items: [{ id: freshClip, type: "animation" }], characterId: pendingModel });
  assert.equal(notReady.status, 422, await notReady.clone().text());
  assert.equal((await post({ items: [{ id: preparedClip, type: "animation" }], characterId: `${otherCharacter.guid}:${otherCharacter.localFileId}` })).status, 409);

  const model = await post({ items: [{ id: pendingModel, type: "model" }] });
  assert.equal(model.status, 202, "modelo pode ser preparado sem characterId");
  assert.equal(JSON.parse(await readFile(requestPath, "utf8")).characterId, undefined);
  await clear();

  const reprepare = await post({ items: [{ id: preparedClip, type: "animation" }, { id: freshClip, type: "animation" }], characterId: readyModel });
  assert.equal(reprepare.status, 202, await reprepare.clone().text());
  const saved = JSON.parse(await readFile(requestPath, "utf8"));
  assert.equal(saved.characterId, readyModel);
  assert.deepEqual(saved.items.map(item => item.id), [preparedClip, freshClip]);
  await clear();

  catalog.folders.models.path = "Assets";
  await writeFile(join(previewRoot, "source-catalog.json"), JSON.stringify(catalog));
  assert.equal((await post({ items: [{ id: pendingModel, type: "model" }] })).status, 422, "pasta de modelos ampla demais");
  await clear();
});

after(async () => {
  await stopService();
  if (fixtureRoot) await rm(fixtureRoot, { recursive: true, force: true });
});

test("salva mão, detecta conflito concorrente e reabre o encaixe após reiniciar", async () => {
  const manifestResponse = await fetch(`http://127.0.0.1:${port}/api/manifest`);
  assert.equal(manifestResponse.status, 200);
  const manifest = await manifestResponse.json();
  assert.deepEqual(manifest.bones.map((bone) => bone.semanticId), ["RightHand", "LeftHand"]);

  const initial = makeDocument(manifest);
  const created = await putDocument(initial, { "If-None-Match": "*" });
  assert.equal(created.status, 200);
  const saved = await created.json();
  const initialEtag = created.headers.get("ETag");
  assert.ok(initialEtag);

  const rightUpdate = { ...saved, localPosition: [0.01, 0.02, 0.03] };
  const leftUpdate = {
    ...saved,
    bone: { semanticId: "LeftHand", nodePath: "Ivo/Rig/LeftHand" },
    localPosition: [-0.01, 0.02, 0.03],
  };
  const competingWrites = await Promise.all([
    putDocument(rightUpdate, { "If-Match": initialEtag }),
    putDocument(leftUpdate, { "If-Match": initialEtag }),
  ]);
  assert.deepEqual(competingWrites.map((response) => response.status).sort(), [200, 409]);
  const winnerIndex = competingWrites.findIndex((response) => response.status === 200);
  let winner = await competingWrites[winnerIndex].json();
  let winnerEtag = competingWrites[winnerIndex].headers.get("ETag");
  assert.ok(winnerEtag);

  if (winner.bone.semanticId !== "LeftHand") {
    const leftSaved = await putDocument(leftUpdate, { "If-Match": winnerEtag });
    assert.equal(leftSaved.status, 200, "a mão esquerda publicada no manifesto precisa ser gravável");
    winner = await leftSaved.json();
    winnerEtag = leftSaved.headers.get("ETag");
  }
  assert.equal(winner.bone.semanticId, "LeftHand");
  assert.deepEqual(winner.localPosition, leftUpdate.localPosition);

  const mismatch = {
    ...winner,
    bone: { semanticId: "LeftHand", nodePath: "Ivo/Rig/RightHand" },
  };
  const mismatchedWrite = await putDocument(mismatch, { "If-Match": winnerEtag });
  assert.equal(mismatchedWrite.status, 409, "semanticId e nodePath devem representar a mesma mão do manifesto");

  const unsupported = { ...winner, bone: { semanticId: "UnknownHand", nodePath: "Ivo/Rig/Other" } };
  const unsupportedWrite = await putDocument(unsupported, { "If-Match": winnerEtag });
  assert.equal(unsupportedWrite.status, 400);

  await stopService();
  await startService();
  const reopened = await fetch(`http://127.0.0.1:${port}/api/document`);
  assert.equal(reopened.status, 200);
  assert.equal(reopened.headers.get("ETag"), winnerEtag);
  const reopenedDocument = await reopened.json();
  assert.deepEqual(reopenedDocument.bone, winner.bone);
  assert.deepEqual(reopenedDocument.localPosition, winner.localPosition);

  const storedBeforeMissingHand = await readFile(join(dataRoot, "attachment.json"), "utf8");
  await writeManifest(false);
  const missingHandWrite = await putDocument(
    { ...reopenedDocument, bone: { semanticId: "LeftHand", nodePath: "Ivo/Rig/LeftHand" } },
    { "If-Match": reopened.headers.get("ETag") },
  );
  assert.equal(missingHandWrite.status, 409, "a mão precisa constar no manifesto atual");
  assert.equal(await readFile(join(dataRoot, "attachment.json"), "utf8"), storedBeforeMissingHand);
});

test("documentos e ETags das amostras de pesca e água são independentes", async () => {
  await rm(join(dataRoot, "attachment.json"), { force: true });
  await rm(join(dataRoot, "attachment-fish.json"), { force: true });
  const waterManifest = await writeManifest();
  const fishRoot = join(previewRoot, "generations", "fish");
  await mkdir(fishRoot, { recursive: true });
  const fish = makeManifest();
  fish.manifest.generationId = "fish-contract-test-generation";
  const characterHash = sha256(fish.characterBytes);
  const propHash = sha256(fish.propBytes);
  const provisional = JSON.stringify(fish.manifest, null, 2) + "\n";
  const unsignedPayload = provisional.replace(/,\s*"integrity"\s*:\s*\{[^{}]*\}\s*(?=\})/s, "");
  const payloadHash = sha256(Buffer.from(unsignedPayload));
  Object.assign(fish.manifest.integrity, {
    manifestPayload: payloadHash,
    characterGlb: characterHash,
    propGlb: propHash,
    generation: sha256(Buffer.from(fish.manifest.generationId + "\n" + characterHash + "\n" + propHash + "\n" + payloadHash)),
  });
  await writeFile(join(fishRoot, "manifest.json"), JSON.stringify(fish.manifest, null, 2) + "\n");
  await writeFile(join(fishRoot, "ivo.glb"), fish.characterBytes);
  await writeFile(join(fishRoot, "bucket.glb"), fish.propBytes);
  await writeFile(join(previewRoot, "catalog.json"), JSON.stringify({
    samples: [{
      id: "fish",
      manifestPath: "generations/fish/manifest.json",
      documentPath: "data/attachment-fish.json",
      available: true,
      diagnostics: [],
    }],
  }));

  const fishResponse = await fetch(`http://127.0.0.1:${port}/api/manifest?sample=fish`);
  assert.equal(fishResponse.status, 200);
  const fishManifest = await fishResponse.json();
  assert.equal(fishManifest.generationId, "fish-contract-test-generation");

  const waterDocument = makeDocument(waterManifest);
  const fishDocument = { ...makeDocument(fishManifest), id: "ivo-fishing-rod" };
  const waterSaved = await putDocument(waterDocument, { "If-None-Match": "*" });
  const fishSaved = await fetch(`http://127.0.0.1:${port}/api/document?sample=fish`, {
    method: "PUT",
    headers: { authorization: "Bearer test-fixture-token", "Content-Type": "application/json", "If-None-Match": "*" },
    body: JSON.stringify(fishDocument),
  });
  assert.equal(waterSaved.status, 200);
  assert.equal(fishSaved.status, 200);
  const fishPersistedDocument = await fishSaved.json();
  const fishCapture = await requestCapture(fishPersistedDocument, fishManifest, makePng(320, 320), {}, "fish");
  assert.equal(fishCapture.status, 201);
  assert.equal((await fishCapture.json()).document.revision, fishPersistedDocument.revision);
  await writeFile(join(dataRoot, "unity-application-status.json"), JSON.stringify({
    schemaVersion: 1,
    observedAtUtc: new Date().toISOString(),
    status: "applied",
    destination: {
      globalObjectId: "GlobalObjectId_V1-scene-test",
      scenePath: "Assets/_Project/Scenes/Ilha_Principal.unity",
      npcId: "world_ivo",
      activityId: "collect_water",
    },
    applications: [{
      schemaVersion: 1,
      sampleId: "fish",
      observedAtUtc: new Date().toISOString(),
      status: "applied",
      destination: {
        globalObjectId: "GlobalObjectId_V1-scene-test",
        scenePath: "Assets/_Project/Scenes/Ilha_Principal.unity",
        npcId: "world_ivo",
        activityId: "fish",
      },
      document: {
        id: fishPersistedDocument.id,
        revision: fishPersistedDocument.revision,
        generationId: fishPersistedDocument.generationId,
      },
      appliedRevision: fishPersistedDocument.revision,
      currentStateHash: "fish-state",
      appliedStateHash: "fish-state",
    }],
  }));
  const fishApplication = await fetch(`http://127.0.0.1:${port}/api/unity-application?sample=fish`);
  assert.equal((await fishApplication.json()).status, "applied");
  const waterEtag = waterSaved.headers.get("ETag");
  const fishEtag = fishSaved.headers.get("ETag");
  assert.notEqual(waterEtag, fishEtag);

  const fishRead = await fetch(`http://127.0.0.1:${port}/api/document?sample=fish`, {
    headers: { "If-None-Match": fishEtag },
  });
  const waterRead = await fetch(`http://127.0.0.1:${port}/api/document?sample=collect_water`);
  assert.equal(fishRead.status, 304);
  assert.equal(waterRead.status, 200);
  assert.equal((await waterRead.json()).id, "ivo-water-bucket-proof");
  await writeFile(join(previewRoot, "catalog.json"), JSON.stringify({
    samples: [{
      id: "fish",
      manifestPath: "generations/fish/manifest.json",
      documentPath: "data/attachment-fish.json",
      available: false,
      diagnostics: ["Prévia de pesca pendente de autorização."],
    }],
  }));
  const unavailable = await fetch(`http://127.0.0.1:${port}/api/manifest?sample=fish`);
  assert.equal(unavailable.status, 422);
  assert.match((await unavailable.json()).error, /Prévia de pesca pendente/);
});

test("pesca preserva identidades compatíveis entre gerações e isola referências inválidas da água", async () => {
  await rm(join(dataRoot, "attachment.json"), { force: true });
  await rm(join(dataRoot, "attachment-fish.json"), { force: true });
  const waterManifest = await writeManifest();
  const waterSaved = await putDocument(makeDocument(waterManifest), { "If-None-Match": "*" });
  assert.equal(waterSaved.status, 200);
  const original = await writeFishGeneration("fish-generation-original");
  const writeCatalog = async (generationId) => writeFile(join(previewRoot, "catalog.json"), JSON.stringify({
    schemaVersion: 1,
    samples: [
      { id: "collect_water", name: "Coleta de água", manifestPath: "manifest.json", documentPath: "data/attachment.json", available: true, diagnostics: [] },
      { id: "fish", name: "Pesca", manifestPath: "generations/fish/" + generationId + "/manifest.json", documentPath: "data/attachment-fish.json", available: true, diagnostics: [] },
    ],
  }));
  await writeCatalog(original.manifest.generationId);
  const originalDocument = { ...makeDocument(original.manifest), id: "ivo-fishing-rod" };
  const saved = await fetch(`http://127.0.0.1:${port}/api/document?sample=fish`, {
    method: "PUT",
    headers: { authorization: "Bearer test-fixture-token", "Content-Type": "application/json", "If-None-Match": "*" },
    body: JSON.stringify(originalDocument),
  });
  assert.equal(saved.status, 200, await saved.clone().text());
  const savedDocument = await saved.json();
  assert.equal(savedDocument.generationId, original.manifest.generationId);
  const managedOriginal = await managed("documents", "POST", { sampleId: "fish", document: originalDocument });
  assert.equal(managedOriginal.status, 201);
  const managedFish = await managedOriginal.json();

  const failedGeneration = join(previewRoot, "generations", "fish", "failed-publication");
  await mkdir(failedGeneration, { recursive: true });
  await writeFile(join(failedGeneration, "manifest.json"), "{incomplete");
  const afterFailedPublication = await fetch(`http://127.0.0.1:${port}/api/manifest?sample=fish`);
  assert.equal(afterFailedPublication.status, 200);
  assert.equal((await afterFailedPublication.json()).generationId, original.manifest.generationId);
  await rm(failedGeneration, { recursive: true, force: true });

  const renamed = await writeFishGeneration("fish-generation-renamed", [original.manifest.generationId]);
  await writeCatalog(renamed.manifest.generationId);
  const reopened = await fetch(`http://127.0.0.1:${port}/api/document?sample=fish`);
  assert.equal(reopened.status, 200);
  const renamedDocument = await reopened.json();
  const renamedManifest = await (await fetch(`http://127.0.0.1:${port}/api/manifest?sample=fish`)).json();
  assert.equal(renamedManifest.character.name, "Ivo fish-generation-renamed");
  assert.equal(renamedManifest.clips[0].name, "Fishing clip fish-generation-renamed");
  assert.equal(renamedDocument.character.guid, savedDocument.character.guid);
  assert.equal(renamedDocument.clip.id, savedDocument.clip.id);
  assert.equal(renamedDocument.generationId, renamed.manifest.generationId);
  const managedPath = "documents/" + managedFish.id;
  const managedReopen = await managed(managedPath, "GET", undefined, {
    "If-None-Match": managedOriginal.headers.get("etag"),
  });
  assert.equal(managedReopen.status, 200);
  const managedCurrent = await managedReopen.json();
  assert.equal(managedCurrent.generationId, renamed.manifest.generationId);
  assert.equal((await managed(managedPath + "/export?revision=" + managedFish.revision)).status, 409);
  const managedResave = await managed(managedPath, "PUT", managedCurrent, {
    "If-Match": managedReopen.headers.get("etag"),
  });
  assert.equal(managedResave.status, 200);
  const managedAfter = await managedResave.json();
  assert.equal((await managed(managedPath + "/export?revision=" + managedAfter.revision)).status, 200);

  renamedDocument.localPosition = [0.1, 0, 0];
  const migrated = await fetch(`http://127.0.0.1:${port}/api/document?sample=fish`, {
    method: "PUT",
    headers: { authorization: "Bearer test-fixture-token", "Content-Type": "application/json", "If-Match": reopened.headers.get("ETag") },
    body: JSON.stringify(renamedDocument),
  });
  assert.equal(migrated.status, 200);
  assert.equal((await migrated.json()).generationId, renamed.manifest.generationId);
  await readFile(join(original.directory, "manifest.json"));

  await writeFile(join(renamed.directory, "bucket.glb"), "broken fish preview");
  const invalidFish = await fetch(`http://127.0.0.1:${port}/api/manifest?sample=fish`);
  assert.equal(invalidFish.status, 422);
  assert.equal((await fetch(`http://127.0.0.1:${port}/api/manifest?sample=collect_water`)).status, 200);
  assert.equal((await fetch(`http://127.0.0.1:${port}/api/document?sample=collect_water`)).status, 200);
  assert.equal(waterManifest.generationId, "099-contract-test-generation");
});

test("GET /api/document usa ETag condicional e /api/unity-application só confirma estado atual", async () => {
  const { document, etag } = await createSavedDocument();
  const unchanged = await fetch(`http://127.0.0.1:${port}/api/document`, {
    headers: { "If-None-Match": etag },
  });
  assert.equal(unchanged.status, 304);
  assert.equal(unchanged.headers.get("Cache-Control"), "no-store");

  const statusPath = join(dataRoot, "unity-application-status.json");
  const snapshot = {
    schemaVersion: 1,
    sessionId: "unity-test-session",
    observedAtUtc: new Date().toISOString(),
    status: "applied",
    destination: {
      globalObjectId: "GlobalObjectId_V1-scene-test",
      scenePath: "Assets/_Project/Scenes/Ilha_Principal.unity",
      npcId: "world_ivo",
      activityId: "collect_water",
    },
    sceneDirty: false,
    document: { id: document.id, revision: document.revision, generationId: document.generationId },
    appliedRevision: document.revision,
    currentStateHash: "state-a",
    appliedStateHash: "state-a",
    reasonCode: "",
  };
  await writeFile(statusPath, JSON.stringify(snapshot));
  const current = await fetch(`http://127.0.0.1:${port}/api/unity-application`);
  assert.equal(current.status, 200);
  assert.equal(current.headers.get("Cache-Control"), "no-store");
  assert.equal((await current.json()).status, "applied");

  snapshot.appliedStateHash = "state-b";
  await writeFile(statusPath, JSON.stringify(snapshot));
  const changedState = await fetch(`http://127.0.0.1:${port}/api/unity-application`);
  assert.equal((await changedState.json()).status, "not_applied");
  snapshot.appliedStateHash = "state-a";

  snapshot.destination.globalObjectId = "";
  await writeFile(statusPath, JSON.stringify(snapshot));
  const missingDestination = await fetch(`http://127.0.0.1:${port}/api/unity-application`);
  assert.equal((await missingDestination.json()).status, "unavailable");
  snapshot.destination.globalObjectId = "GlobalObjectId_V1-scene-test";

  snapshot.status = "unavailable";
  snapshot.reasonCode = "play_mode";
  await writeFile(statusPath, JSON.stringify(snapshot));
  const playing = await fetch(`http://127.0.0.1:${port}/api/unity-application`);
  assert.equal((await playing.json()).reasonCode, "play_mode");
  snapshot.status = "applied";
  snapshot.reasonCode = "";

  snapshot.document.revision = "older-revision";
  await writeFile(statusPath, JSON.stringify(snapshot));
  const stale = await fetch(`http://127.0.0.1:${port}/api/unity-application`);
  const staleStatus = await stale.json();
  assert.equal(staleStatus.status, "not_applied");
  assert.equal(staleStatus.reasonCode, "saved_document_mismatch");

  snapshot.observedAtUtc = new Date(Date.now() - 6000).toISOString();
  await writeFile(statusPath, JSON.stringify(snapshot));
  const expired = await fetch(`http://127.0.0.1:${port}/api/unity-application`);
  assert.equal((await expired.json()).status, "unavailable");
});

test("POST /api/captures grava PNG reproduzível e metadados para revisão salva", async () => {
  const { manifest, document } = await createSavedDocument();
  const png = makePng(320, 320);
  const firstResponse = await requestCapture(document, manifest, png);
  assert.equal(firstResponse.status, 201);
  const first = await firstResponse.json();
  assert.match(first.pngPath, /^captures\/[0-9a-f-]+\.png$/i);
  assert.match(first.metadataPath, /^captures\/[0-9a-f-]+\.json$/i);
  assert.equal(first.width, 320);
  assert.equal(first.height, 320);
  assert.equal(first.origin, "saved");

  const storedPng = await readFile(join(previewRoot, first.pngPath));
  const storedMetadata = JSON.parse(await readFile(join(previewRoot, first.metadataPath), "utf8"));
  assert.deepEqual(storedPng, png);
  assert.equal(storedMetadata.sha256, sha256(png));
  assert.equal(storedMetadata.document.revision, document.revision);

  const repeated = await requestCapture(document, manifest, png);
  assert.equal(repeated.status, 201);
  assert.equal((await repeated.json()).sha256, first.sha256);
});

test("POST /api/captures rejeita PNG inválido, dimensão divergente e revisão obsoleta", async () => {
  const { manifest, document, etag } = await createSavedDocument();
  const invalidSignature = await requestCapture(document, manifest, Buffer.from("not a PNG"));
  assert.equal(invalidSignature.status, 400);

  const dimensionMismatch = await requestCapture(document, manifest, makePng(320, 320), { width: 640 });
  assert.equal(dimensionMismatch.status, 400);

  const changed = { ...document, localPosition: [0.01, 0.02, 0.03] };
  const savedChange = await putDocument(changed, { "If-Match": etag });
  assert.equal(savedChange.status, 200);
  const stale = await requestCapture(document, manifest, makePng(320, 320));
  assert.equal(stale.status, 409);
});

test("POST /api/captures aceita rascunho e rejeita geração, área e payload excessivos", async () => {
  const { manifest, document } = await createSavedDocument();
  const draft = { ...document, localPosition: [0.15, 0.2, 0.25] };
  const draftResponse = await requestCapture(draft, manifest, makePng(320, 320), { origin: "draft" });
  assert.equal(draftResponse.status, 201);
  const draftCapture = await draftResponse.json();
  assert.equal(draftCapture.origin, "draft");
  assert.match(draftCapture.draftHash, /^[0-9a-f]{64}$/);

  const staleGeneration = await requestCapture(document, manifest, makePng(320, 320), { generationId: "old-generation" });
  assert.equal(staleGeneration.status, 409);

  const tooManyPixels = makePng(1920, 1080);
  const pixelLimit = await requestCapture(document, manifest, tooManyPixels, { width: 1920, height: 1080 });
  assert.equal(pixelLimit.status, 400);

  const oversized = Buffer.alloc(8 * 1024 * 1024 + 1).toString("base64");
  const payloadLimit = await requestCapture(document, manifest, makePng(320, 320), { pngBase64: oversized });
  assert.equal(payloadLimit.status, 413);
});

async function managed(path, method = "GET", body, headers = {}) {
  return fetch(`http://127.0.0.1:${port}/api/authoring/${path}`, {
    method,
    headers: { authorization: "Bearer test-fixture-token", "content-type": "application/json", ...headers },
    ...(body ? { body: JSON.stringify(body) } : {}),
  });
}

test("documentos R5 isolam IDs e conferem ETag na gravação e revisão na exportação", async () => {
  const manifest = await writeManifest();
  const document = makeDocument(manifest);
  assert.equal((await managed("documents", "POST", { document })).status, 400);
  const create = () => managed("documents", "POST", { sampleId: "collect_water", document });
  const created = await Promise.all([create(), create()]);
  assert.deepEqual(created.map(response => response.status), [201, 201]);
  const [a, b] = await Promise.all(created.map(response => response.json()));
  assert.notEqual(a.id, b.id);
  const update = (value, index, x) => managed("documents/" + value.id, "PUT",
    { ...value, localPosition: [x, 0, 0] }, { "if-match": created[index].headers.get("etag") });
  const results = await Promise.all([update(a, 0, .01), update(a, 0, .02), update(b, 1, .03)]);
  assert.deepEqual(results.slice(0, 2).map(response => response.status).sort(), [200, 409]);
  assert.equal(results[2].status, 200);
  const winning = await results.find(response => response.status === 200).json();
  const conflict = await results.find(response => response.status === 409).json();
  assert.equal(conflict.document.revision, winning.revision);
  const read = await managed("documents/" + a.id);
  assert.equal((await read.json()).revision, winning.revision);
  assert.equal((await managed("documents/" + a.id + "/export?revision=" + a.revision)).status, 409);
  const exported = await managed("documents/" + a.id + "/export?revision=" + winning.revision);
  assert.deepEqual(await exported.json(), winning);
  const capture = { id: a.id, origin: "saved", revision: winning.revision, generationId: manifest.generationId,
    timeSeconds: 0, clipId: document.clip.id, cameraPreset: "detail", width: 640, height: 480 };
  assert.equal((await managed("capture", "POST", { ...capture, revision: a.revision })).status, 409);
  assert.equal((await managed("capture", "POST", { ...capture, clipId: "missing" })).status, 409);
  assert.equal((await managed("capture", "POST", { ...capture, generationId: "old" })).status, 409);
  assert.equal((await managed("capture", "POST", { ...capture, timeSeconds: 100 })).status, 400);
  assert.equal((await managed("capture", "POST", capture)).status, 503);
});

test("salvar o encaixe sem mudança mantém revisão e ETag; mudança gera revisão nova (spec 122)", async () => {
  const manifest = await writeManifest();
  const created = await managed("documents", "POST", { sampleId: "collect_water", document: makeDocument(manifest) });
  assert.equal(created.status, 201);
  const original = await created.json();
  const etag = created.headers.get("etag");
  const same = await managed("documents/" + original.id, "PUT", original, { "if-match": etag });
  assert.equal(same.status, 200);
  assert.equal((await same.json()).revision, original.revision);
  assert.equal(same.headers.get("etag"), etag);
  const changed = await managed("documents/" + original.id, "PUT",
    { ...original, localPosition: [0.02, 0, 0] }, { "if-match": etag });
  assert.equal(changed.status, 200);
  assert.notEqual((await changed.json()).revision, original.revision);
  const stale = await managed("documents/" + original.id, "PUT", original, { "if-match": etag });
  assert.equal(stale.status, 409);
});

test("R5 recusa origem, agente sem credencial e arquivo que escapa da raiz", async () => {
  assert.equal((await managed("catalog", "GET", undefined, { authorization: "", "sec-fetch-site": "same-origin" })).status, 403);
  assert.equal((await fetch(`http://127.0.0.1:${port}/api/document`, { method: "PUT", body: "{}" })).status, 403);
  assert.equal((await fetch(`http://127.0.0.1:${port}/api/captures`, { method: "POST", body: "{}" })).status, 403);
  assert.equal((await managed("catalog", "GET", undefined, { origin: "https://example.test" })).status, 403);
  assert.equal((await managed("documents/example")).status, 400);
  const id = "d1111111-1111-4111-8111-111111111111";
  await symlink(join(fixtureRoot, "server.mjs"), join(dataRoot, "documents", id + ".json"));
  assert.equal((await managed("documents/" + id)).status, 400);
  assert.equal((await fetch(`http://127.0.0.1:${port}/server.mjs`)).status, 404);
  assert.equal((await fetch(`http://127.0.0.1:${port}/data/attachment.json`)).status, 404);
});

test("catálogo de pastas só serve prévias publicadas com hash válido", async () => {
  const id = "eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee:-123";
  const preview = Buffer.from("source-catalog-glb");
  const relative = "generations/sources/0123456789abcdef0123456789abcdef/prop.glb";
  await mkdir(join(previewRoot, "generations", "sources", "0123456789abcdef0123456789abcdef"), { recursive: true });
  await writeFile(join(previewRoot, relative), preview);
  const catalog = { schemaVersion: 1, generationId: "0123456789abcdef0123456789abcdef",
    folders: { animations: {}, props: {} },
    items: [{ id, type: "prop", status: "ready", previewPath: relative, hash: sha256(preview) }] };
  await writeFile(join(previewRoot, "source-catalog.json"), JSON.stringify(catalog));
  const source = await fetch(`http://127.0.0.1:${port}/api/source-catalog`);
  assert.equal(source.status, 200);
  assert.equal((await source.json()).items[0].id, id);
  const asset = await fetch(`http://127.0.0.1:${port}/api/preview/${relative}`);
  assert.equal(asset.status, 200);
  assert.deepEqual(Buffer.from(await asset.arrayBuffer()), preview);
  await writeFile(join(previewRoot, relative), "corrupted");
  assert.equal((await fetch(`http://127.0.0.1:${port}/api/preview/${relative}`)).status, 404);
  assert.equal((await fetch(`http://127.0.0.1:${port}/api/preview/../source-catalog.json`)).status, 404);
});

test("catálogo de objetos interativos: seção ausente vira lista vazia e seção malformada não derruba o catálogo", async () => {
  const base = { schemaVersion: 1, generationId: "0123456789abcdef0123456789abcdef", folders: { animations: {}, props: {} }, items: [] };
  const catalogPath = join(previewRoot, "source-catalog.json");
  const read = async () => (await fetch(`http://127.0.0.1:${port}/api/source-catalog`)).json();

  await writeFile(catalogPath, JSON.stringify(base));
  let body = await read();
  assert.deepEqual(body.interactionObjects, []);
  assert.equal(body.interactionObjectsDiagnostic, undefined);

  const bench = {
    prefabGuid: "3171e242cb0794fcba01f8d25888fa45", fileId: "6889978010082357576",
    displayPath: "Assets/_Project/Prefabs/SmartObjects085/BenchProvisional.prefab", name: "BenchProvisional",
    status: "ok", objectId: "dee7c10537c94b579a6ca56c6884f1a5", regionId: "Largo", scale: [1, 1, 1],
    bounds: { center: [0, 0.5, 0], size: [1, 1, 1] },
    slots: [{ slotId: "sit_left", activityIds: ["sit"],
      approach: { position: [-0.43, 0, 1.18], rotation: [0, 1, 0, 0] }, pose: { position: [-0.43, 0.4, 0], rotation: [0, 1, 0, 0] } }],
  };
  await writeFile(catalogPath, JSON.stringify({ ...base, interactionObjects: [bench] }));
  const source = await fetch(`http://127.0.0.1:${port}/api/source-catalog`);
  assert.equal(source.status, 200);
  body = await source.json();
  assert.deepEqual(body.interactionObjects, [bench]);
  assert.deepEqual(body.items, []);

  await writeFile(catalogPath, JSON.stringify({ ...base, interactionObjects: [{ prefabGuid: "curto" }] }));
  const malformed = await fetch(`http://127.0.0.1:${port}/api/source-catalog`);
  assert.equal(malformed.status, 200);
  body = await malformed.json();
  assert.deepEqual(body.interactionObjects, []);
  assert.match(body.interactionObjectsDiagnostic, /inválida/);
});

test("fonte preparada permite criar, reabrir e migrar encaixe mantendo identidade do rig", async () => {
  const original = await writeManifest();
  const character = await readFile(join(previewRoot, "ivo.glb"));
  const propFile = await readFile(join(previewRoot, "bucket.glb"));
  const clip = original.clips[0], prop = original.props[0];
  const clipId = clip.sourceAsset.guid + ":" + clip.sourceAsset.localFileId;
  const propId = prop.sourceAsset.guid + ":" + prop.sourceAsset.localFileId;
  const sourceGeneration = "11111111111111111111111111111111";
  const folder = join(previewRoot, "generations", "sources", sourceGeneration);
  await mkdir(folder, { recursive: true });
  await writeFile(join(folder, "ivo.glb"), character);
  await writeFile(join(folder, "prop.glb"), propFile);
  const itemPath = "generations/sources/" + sourceGeneration + "/";
  const catalog = { schemaVersion: 1, generationId: sourceGeneration, folders: {}, items: [
    { ...clip, id: clipId, type: "animation", status: "ready", character: original.character.sourceAsset, characterName: "IvoBatista",
      rigSignature: "a".repeat(64), bones: original.bones, previewPath: itemPath + "ivo.glb", hash: sha256(character) },
    { ...prop, id: propId, type: "prop", status: "ready", previewPath: itemPath + "prop.glb", hash: sha256(propFile),
      baselineTransform: { localPosition: [0,0,0], localRotation: [0,0,0,1], localScale: [1,1,1] } },
  ] };
  const catalogPath = join(previewRoot, "source-catalog.json");
  await writeFile(catalogPath, JSON.stringify(catalog));
  const source = await fetch(`http://127.0.0.1:${port}/api/source-manifest?clip=${encodeURIComponent(clipId)}&prop=${encodeURIComponent(propId)}`);
  assert.equal(source.status, 200);
  const manifest = await source.json();
  assert.equal(manifest.character.name, "IvoBatista");
  assert.equal(manifest.character.id, `character-${original.character.sourceAsset.guid}-${original.character.sourceAsset.localFileId}`.toLowerCase());
  assert.deepEqual(manifest.character.sourceAsset, original.character.sourceAsset);
  const document = { ...makeDocument(manifest), clip: { ...clip.sourceAsset, id: clipId },
    prop: { ...prop.sourceAsset, id: propId }, sourceCatalog: true, rigSignature: "a".repeat(64) };
  const saved = await managed("documents", "POST", { sampleId: "collect_water", document });
  assert.equal(saved.status, 201, await saved.clone().text());
  const created = await saved.json();
  assert.equal((await managed("documents/" + created.id)).status, 200);
  const applicationPath = join(dataRoot, "unity-application-status.json");
  const destinationState = {
    status: "applied", reasonCode: "", sceneDirty: true, overrideEnabled: true,
    appliedRevision: created.revision, currentStateHash: "source-state", appliedStateHash: "source-state",
    destination: { globalObjectId: "GlobalObjectId_V1-source", scenePath: "Assets/_Project/Scenes/Ilha_Principal.unity",
      sceneName: "Ilha_Principal", npcId: "world_ivo", activityId: "collect_water" },
  };
  await writeFile(applicationPath, JSON.stringify({ schemaVersion: 1, sampleId: "collect_water",
    observedAtUtc: new Date().toISOString(), destinationState, applications: [] }));
  const applied = await fetch(`http://127.0.0.1:${port}/api/unity-application?sample=collect_water&document=${created.id}`);
  assert.equal((await applied.json()).status, "applied");
  destinationState.appliedRevision = "older-revision";
  await writeFile(applicationPath, JSON.stringify({ schemaVersion: 1, sampleId: "collect_water",
    observedAtUtc: new Date().toISOString(), destinationState, applications: [] }));
  const staleApplication = await fetch(`http://127.0.0.1:${port}/api/unity-application?sample=collect_water&document=${created.id}`);
  assert.equal((await staleApplication.json()).status, "not_applied");
  catalog.generationId = "22222222222222222222222222222222";
  await writeFile(catalogPath, JSON.stringify(catalog));
  const reopened = await managed("documents/" + created.id);
  assert.equal(reopened.status, 200);
  assert.equal((await reopened.json()).generationId, catalog.generationId);
  catalog.items[0].rigSignature = "b".repeat(64);
  await writeFile(catalogPath, JSON.stringify(catalog));
  assert.equal((await managed("documents/" + created.id)).status, 409);
});

async function actionRequest(path = "", method = "GET", body, headers = {}) {
  return fetch(`http://127.0.0.1:${port}/api/actions${path}`, { method,
    headers: { authorization: "Bearer test-fixture-token", "content-type": "application/json", ...headers },
    ...(body === undefined ? {} : { body: JSON.stringify(body) }) });
}

test("ações v2 validam, preservam ordem e identidade e reabrem a revisão persistida", async () => {
  const rig = asset("1c7454b1464f64940a8585f7c956067e", "2265145618601765656");
  const signature = "33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48";
  const generationId = "89b4e81a9cf74efca72652905ff2dbc0";
  const clips = [
    asset("5e220a3c389264677988ae10c5482184", "2857599376137209812"),
    asset("6e220a3c389264677988ae10c5482184", "2857599376137209813"),
    asset("7e220a3c389264677988ae10c5482184", "2857599376137209814"),
  ];
  const durations = [0.8, 1.1, 0.9];
  const catalog = { schemaVersion: 1, generationId, items: clips.map((clip, index) => ({
    id: clip.guid + ":" + clip.localFileId, type: "animation", status: "ready", sourceAsset: clip,
    character: rig, rigSignature: signature, durationSeconds: durations[index],
  })) };
  await writeFile(join(previewRoot, "source-catalog.json"), JSON.stringify(catalog));
  const id = "eeeeeeee-eeee-4eee-8eee-eeeeeeeeeeee";
  const segments = clips.map((clip, index) => ({
    id: ["ffffffff-ffff-4fff-8fff-ffffffffffff", "11111111-1111-4111-8111-111111111111", "22222222-2222-4222-8222-222222222222"][index],
    clip, durationSeconds: durations[index], playback: "once", speed: 1,
  }));
  const draft = { schemaVersion: 2, id, name: "Sequência", catalogGenerationId: generationId,
    rig: { ...rig, signature }, segments };

  assert.equal((await actionRequest("/validate", "POST", draft)).status, 200);
  const createdResponse = await actionRequest("", "POST", draft);
  assert.equal(createdResponse.status, 201);
  const created = await createdResponse.json();
  const initialEtag = createdResponse.headers.get("etag");
  assert.equal(initialEtag, `"${created.revision}"`);
  assert.deepEqual(created.segments.map(segment => segment.id), segments.map(segment => segment.id));

  const reordered = { ...created, segments: [created.segments[2], created.segments[0], created.segments[1]] };
  const update = await actionRequest("/" + id, "PUT", reordered, { "if-match": initialEtag });
  assert.equal(update.status, 200);
  const saved = await update.json();
  assert.notEqual(saved.revision, created.revision);
  assert.deepEqual(saved.segments.map(segment => segment.id), [segments[2].id, segments[0].id, segments[1].id]);
  assert.equal(saved.segments[0].clip.guid, clips[2].guid);
  assert.equal((await actionRequest("/" + id + "/export?revision=" + created.revision)).status, 409);
  assert.deepEqual(await (await actionRequest("/" + id + "/export?revision=" + saved.revision)).json(), saved);

  const invalids = [
    { ...saved, segments: [] },
    { ...saved, segments: [...saved.segments, { ...saved.segments[0], id: "33333333-3333-4333-8333-333333333333" }] },
    { ...saved, segments: [saved.segments[0], { ...saved.segments[1], id: saved.segments[0].id }] },
    { ...saved, segments: [saved.segments[0], { ...saved.segments[1], clip: asset("a".repeat(32), "9") }] },
    { ...saved, segments: [saved.segments[0], { ...saved.segments[1], durationSeconds: 4 }] },
    { ...saved, rig: { ...saved.rig, signature: "b".repeat(64) } },
    { ...saved, schemaVersion: 1 },
  ];
  for (const invalid of invalids) {
    const response = await actionRequest("/" + id, "PUT", invalid, { "if-match": `"${saved.revision}"` });
    assert.equal(response.status, 422);
  }
  const reboundSegments = saved.segments.map(segment => ({ ...segment }));
  reboundSegments[0] = { ...reboundSegments[0], clip: clips[1], durationSeconds: durations[1] };
  const rebound = await actionRequest("/" + id, "PUT", { ...saved, segments: reboundSegments }, { "if-match": `"${saved.revision}"` });
  assert.equal(rebound.status, 422, "IDs existentes não podem migrar para outro clip");
  assert.deepEqual(await (await actionRequest("/" + id)).json(), saved);

  catalog.items[2].loop = true;
  await writeFile(join(previewRoot, "source-catalog.json"), JSON.stringify(catalog));
  assert.equal((await actionRequest("/validate", "POST", saved)).status, 422, "o catálogo valida também o último segmento");
  delete catalog.items[2].loop;
  await writeFile(join(previewRoot, "source-catalog.json"), JSON.stringify(catalog));

  const stale = await actionRequest("/" + id, "PUT", { ...saved, name: "Rascunho antigo" }, { "if-match": initialEtag });
  assert.equal(stale.status, 412);
  const conflict = await stale.json();
  assert.equal(conflict.revision, saved.revision);
  assert.deepEqual(conflict.document, saved);
  await stopService();
  await startService();
  const reopened = await actionRequest("/" + id);
  assert.equal(reopened.headers.get("etag"), `"${saved.revision}"`);
  assert.deepEqual(await reopened.json(), saved);
});

test("ações preservam identidade e dados em concorrência, reinício e falhas", async () => {
  const rig = asset("1c7454b1464f64940a8585f7c956067e", "2265145618601765656");
  const clip = asset("5e220a3c389264677988ae10c5482184", "2857599376137209812");
  const signature = "33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48";
  const generationId = "89b4e81a9cf74efca72652905ff2dbc0", durationSeconds = 0.8333333730697632;
  const catalog = { schemaVersion: 1, generationId, items: [{ id: clip.guid + ":" + clip.localFileId,
    type: "animation", status: "ready", sourceAsset: clip, character: rig, rigSignature: signature, durationSeconds }] };
  const catalogPath = join(previewRoot, "source-catalog.json");
  await writeFile(catalogPath, JSON.stringify(catalog));
  const draft = { schemaVersion: 1, id: "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa", name: "Pegar",
    catalogGenerationId: generationId, rig: { ...rig, signature }, segments: [{ id: "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb",
      clip, durationSeconds, playback: "once", speed: 1 }] };
  assert.equal((await actionRequest("/validate", "POST", draft)).status, 200);
  const creations = await Promise.all([actionRequest("", "POST", draft), actionRequest("", "POST", draft)]);
  assert.deepEqual(creations.map(r => r.status).sort(), [201, 409]);
  const createdResponse = creations.find(r => r.status === 201), created = await createdResponse.json();
  const etag = createdResponse.headers.get("etag");
  assert.equal(etag, `"${created.revision}"`);
  const independentId = "cccccccc-cccc-4ccc-8ccc-cccccccccccc";
  const independent = await actionRequest("", "POST", { ...draft, id: independentId });
  assert.equal(independent.status, 201);
  assert.equal((await actionRequest("/" + independentId)).status, 200);
  assert.equal((await actionRequest("/" + created.id, "PUT", created)).status, 428);
  const updates = await Promise.all(["Um", "Dois"].map(name => actionRequest("/" + created.id, "PUT", { ...created, name }, { "if-match": etag })));
  assert.deepEqual(updates.map(r => r.status).sort(), [200, 412]);
  const winning = await updates.find(r => r.status === 200).json();
  assert.equal(winning.segments[0].id, draft.segments[0].id);
  assert.equal((await actionRequest("/" + created.id + "/export?revision=" + created.revision)).status, 409);
  assert.deepEqual(await (await actionRequest("/" + created.id + "/export?revision=" + winning.revision)).json(), winning);
  await stopService(); await startService();
  assert.deepEqual(await (await actionRequest("/" + created.id)).json(), winning);
  const invalids = [
    { ...winning, schemaVersion: 3 }, { ...winning, props: [] },
    { ...winning, rig: { ...winning.rig, signature: "b".repeat(64) } },
    { ...winning, segments: [{ ...winning.segments[0], clip: asset("f".repeat(32), "1") }] },
    { ...winning, segments: [{ ...winning.segments[0], clip: asset(clip.guid, "9223372036854775808") }] },
    { ...winning, segments: [{ ...winning.segments[0], durationSeconds: 3 }] },
    { ...winning, catalogGenerationId: "b".repeat(32) },
    { ...winning, segments: [{ ...winning.segments[0], id: "cccccccc-cccc-4ccc-8ccc-cccccccccccc" }] },
  ];
  for (const invalid of invalids) assert.equal((await actionRequest("/" + created.id, "PUT", invalid, { "if-match": `"${winning.revision}"` })).status, 422);
  assert.deepEqual(await (await actionRequest("/" + created.id)).json(), winning);
  catalog.items[0].loop = true;
  await writeFile(catalogPath, JSON.stringify(catalog));
  assert.equal((await actionRequest("/validate", "POST", winning)).status, 422);
  catalog.items[0].loop = false;
  await writeFile(catalogPath, JSON.stringify(catalog));
  // Inject an actual write failure without adding a production-only fault switch.
  if (process.getuid?.() !== 0) {
    const directory = join(dataRoot, "actions");
    await chmod(directory, 0o555);
    try {
      assert.equal((await actionRequest("/" + created.id, "PUT", { ...winning, name: "Falha" }, { "if-match": `"${winning.revision}"` })).status, 500);
      assert.deepEqual(await (await actionRequest("/" + created.id)).json(), winning);
    } finally { await chmod(directory, 0o755); }
  }
  catalog.generationId = "b".repeat(32); await writeFile(catalogPath, JSON.stringify(catalog));
  assert.equal((await actionRequest("/" + created.id + "/export?revision=" + winning.revision)).status, 409);
  const file = join(dataRoot, "actions", created.id + ".json");
  await writeFile(file, JSON.stringify({ ...winning, name: "externo" }));
  assert.equal((await actionRequest("/" + created.id)).status, 409);
  assert.equal((await actionRequest("/" + created.id, "PUT", winning, { "if-match": `"${winning.revision}"` })).status, 409);
  const outsideId = "dddddddd-dddd-4ddd-8ddd-dddddddddddd";
  await symlink(join(fixtureRoot, "server.mjs"), join(dataRoot, "actions", outsideId + ".json"));
  assert.notEqual((await actionRequest("/" + outsideId)).status, 200);
  assert.equal((await actionRequest("", "POST", draft, { authorization: "" })).status, 403);
});

test("salvar e aplicar usa a revisão persistida, autentica o pedido e revalida conflitos", async () => {
  const manifest = await writeManifest();
  const createdResponse = await managed("documents", "POST", {
    sampleId: "collect_water", document: makeDocument(manifest),
  });
  assert.equal(createdResponse.status, 201);
  const saved = await createdResponse.json();
  const endpoint = "documents/" + saved.id + "/apply";

  const unauthorized = await fetch("http://127.0.0.1:" + port + "/api/authoring/" + endpoint, {
    method: "POST", headers: { "content-type": "application/json" },
    body: JSON.stringify({ documentId: saved.id, revision: saved.revision, sampleId: saved.sampleId }),
  });
  assert.equal(unauthorized.status, 403);
  assert.equal((await managed(endpoint, "POST", {
    documentId: saved.id, revision: "00000000-0000-4000-8000-000000000000", sampleId: saved.sampleId,
  })).status, 409);

  const first = await managed(endpoint, "POST", {
    documentId: saved.id, revision: saved.revision, sampleId: saved.sampleId,
  });
  assert.equal(first.status, 202);
  const request = await first.json();
  // A página acompanha a aplicação comparando documento, revisão e amostra com a resposta 202.
  assert.equal(request.documentId, saved.id);
  assert.equal(request.revision, saved.revision);
  assert.equal(request.sampleId, "collect_water");
  const requestPath = join(bridgeRoot, "attachment-apply-request.json");
  const responsePath = join(bridgeRoot, "attachment-apply-response.json");
  const bridgeRequest = JSON.parse(await readFile(requestPath, "utf8"));
  assert.deepEqual(Object.keys(bridgeRequest).sort(),
    ["choice", "createdAtUtc", "documentId", "expectedStateHash", "requestId", "revision", "sampleId", "status"].sort());
  assert.equal(bridgeRequest.documentId, saved.id);
  assert.equal(bridgeRequest.revision, saved.revision);
  assert.equal(bridgeRequest.sampleId, "collect_water");
  const pending = await managed("applications/" + request.requestId);
  assert.equal(pending.status, 200);
  assert.equal((await pending.json()).status, "pending");

  const currentStateHash = "a".repeat(64);
  await writeFile(responsePath, JSON.stringify({
    requestId: request.requestId, documentId: saved.id, revision: saved.revision,
    sampleId: "collect_water", status: "conflict", currentStateHash,
  }));
  await rm(requestPath, { force: true });
  const kept = await managed(endpoint, "POST", {
    documentId: saved.id, revision: saved.revision, sampleId: "collect_water",
    choice: "keep", expectedStateHash: currentStateHash,
  });
  assert.equal(kept.status, 200);
  assert.equal((await kept.json()).status, "kept");
  assert.equal((await readFile(responsePath, "utf8")).includes(currentStateHash), true);

  const staleConflict = await managed(endpoint, "POST", {
    documentId: saved.id, revision: saved.revision, sampleId: "collect_water",
    choice: "replace", expectedStateHash: "b".repeat(64),
  });
  assert.equal(staleConflict.status, 409);
  const replaced = await managed(endpoint, "POST", {
    documentId: saved.id, revision: saved.revision, sampleId: "collect_water",
    choice: "replace", expectedStateHash: currentStateHash,
  });
  assert.equal(replaced.status, 202);
  const replaceRequest = JSON.parse(await readFile(requestPath, "utf8"));
  assert.equal(replaceRequest.choice, "replace");
  assert.equal(replaceRequest.expectedStateHash, currentStateHash);
  assert.equal(replaceRequest.documentId, saved.id);
  assert.equal(replaceRequest.revision, saved.revision);
});

// Schema v3 (spec 109): sequência v2 com prop opcional e eventos attach/detach.
const v3 = {
  rig: asset("1c7454b1464f64940a8585f7c956067e", "2265145618601765656"),
  signature: "33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48",
  generationId: "89b4e81a9cf74efca72652905ff2dbc0",
  propAsset: asset("a9f6c24c6df9c4116935f548b73be357", "2304344848807131956"),
  anchor: { semanticId: "RightHand", nodePath: "IvoBatista/IvoBatistaRig/mixamorig:Hips/mixamorig:Spine/mixamorig:Spine1/mixamorig:Spine2/mixamorig:RightShoulder/mixamorig:RightArm/mixamorig:RightForeArm/mixamorig:RightHand" },
  fit: {
    localPosition: [-0.008573725644355039, 0.0032758753144814176, 0.005139662147735586],
    localRotation: [-0.6528224140890101, 0.49950522826170035, -0.5657408705574186, 0.06522798466270506],
    localScale: [0.015, 0.015, 0.015],
    localPivot: [0, 0, 0],
  },
  clips: [asset("5e220a3c389264677988ae10c5482184", "2857599376137209812"), asset("6e220a3c389264677988ae10c5482184", "2857599376137209813")],
  durations: [0.8, 1.1],
  segmentIds: ["b1111111-1111-4111-8111-111111111111", "b2222222-2222-4222-8222-222222222222"],
  propId: "c1111111-1111-4111-8111-111111111111",
  attachId: "d1111111-1111-4111-8111-111111111111",
  detachId: "d2222222-2222-4222-8222-222222222222",
  actionId: "a1111111-1111-4111-8111-111111111111",
};

function writeV3Catalog(overrides = {}) {
  const bones = [{ id: "right-hand", name: "Mão direita", semanticId: "RightHand", nodePath: v3.anchor.nodePath }];
  const items = [
    ...v3.clips.map((clip, index) => ({ id: clip.guid + ":" + clip.localFileId, type: "animation", status: "ready",
      sourceAsset: clip, character: v3.rig, rigSignature: v3.signature, durationSeconds: v3.durations[index], bones })),
    { id: v3.propAsset.guid + ":" + v3.propAsset.localFileId, type: "prop", status: "ready", sourceAsset: v3.propAsset },
  ];
  const catalog = { schemaVersion: 1, generationId: v3.generationId, items, ...overrides };
  return writeFile(join(previewRoot, "source-catalog.json"), JSON.stringify(catalog));
}

function v3Draft(overrides = {}) {
  const segments = v3.clips.map((clip, index) => ({ id: v3.segmentIds[index], clip, durationSeconds: v3.durations[index], playback: "once", speed: 1 }));
  return {
    schemaVersion: 3, id: v3.actionId, name: "Usar ferramenta", catalogGenerationId: v3.generationId,
    rig: { ...v3.rig, signature: v3.signature }, segments,
    prop: { id: v3.propId, asset: v3.propAsset, anchor: v3.anchor, fit: v3.fit },
    events: [
      { id: v3.attachId, propInstanceId: v3.propId, type: "attach", segmentId: v3.segmentIds[0], localTimeSeconds: 0.4 },
      { id: v3.detachId, propInstanceId: v3.propId, type: "detach", segmentId: v3.segmentIds[1], localTimeSeconds: 0.5 },
    ],
    ...overrides,
  };
}

test("ações v3 sem prop e com prop validam eventos, preservam identidade e reabrem após reinício", async () => {
  await writeV3Catalog();
  const withoutProp = { ...v3Draft({ prop: null, events: [], id: "a2222222-2222-4222-8222-222222222222" }) };
  const noPropResponse = await actionRequest("", "POST", withoutProp);
  assert.equal(noPropResponse.status, 201, await noPropResponse.clone().text());
  assert.equal((await noPropResponse.json()).prop, null);

  const draft = v3Draft();
  assert.equal((await actionRequest("/validate", "POST", draft)).status, 200);
  const createdResponse = await actionRequest("", "POST", draft);
  assert.equal(createdResponse.status, 201, await createdResponse.clone().text());
  const created = await createdResponse.json();
  assert.deepEqual(created.events.map(event => event.id), [v3.attachId, v3.detachId]);
  assert.equal(created.prop.id, v3.propId);
  assert.deepEqual(created.prop.asset, v3.propAsset);

  await stopService();
  await startService();
  const reopened = await actionRequest("/" + v3.actionId);
  assert.equal(reopened.headers.get("etag"), `"${created.revision}"`);
  assert.deepEqual(await reopened.json(), created);
  assert.deepEqual(await (await actionRequest("/" + v3.actionId + "/export?revision=" + created.revision)).json(), created);
});

test("ações v3 recusam prop e eventos inválidos sem substituir a última revisão válida", async () => {
  await writeV3Catalog();
  const base = v3Draft({ id: "a5555555-5555-4555-8555-555555555555" });
  const saved = await (await actionRequest("", "POST", base)).json();
  const attach = base.events[0], detach = base.events[1];
  const withEvents = (events) => ({ ...base, events });
  const invalidDocuments = {
    "dois props": { ...base, props: [base.prop, { ...base.prop, id: "c2222222-2222-4222-8222-222222222222" }] },
    "terceiro evento": withEvents([attach, detach, { ...attach, id: "d3333333-3333-4333-8333-333333333333", localTimeSeconds: 0.1 }]),
    "ID de evento repetido": withEvents([attach, { ...detach, id: attach.id }]),
    "detach antes de attach": withEvents([{ ...attach, segmentId: v3.segmentIds[1], localTimeSeconds: 0.5 }, { ...detach, segmentId: v3.segmentIds[0], localTimeSeconds: 0.2 }]),
    "tempo acima da duração": withEvents([{ ...attach, localTimeSeconds: 0.9 }, detach]),
    "tempo negativo": withEvents([{ ...attach, localTimeSeconds: -0.1 }, detach]),
    "segmento inexistente": withEvents([{ ...attach, segmentId: "e1111111-1111-4111-8111-111111111111" }, detach]),
    "colisão global na fronteira": withEvents([{ ...attach, localTimeSeconds: 0.8 }, { ...detach, localTimeSeconds: 0 }]),
    "instância divergente": withEvents([{ ...attach, propInstanceId: "c3333333-3333-4333-8333-333333333333" }, detach]),
    "sem detach": withEvents([attach]),
    "evento sem prop": { ...base, prop: null },
    "tipo desconhecido": withEvents([{ ...attach, type: "drop" }, detach]),
    "asset fora do catálogo": { ...base, prop: { ...base.prop, asset: asset("f".repeat(32), "1") } },
    "anchor fora do rig": { ...base, prop: { ...base.prop, anchor: { semanticId: "RightHand", nodePath: "Outro/Osso" } } },
    "anchor não humano de mão": { ...base, prop: { ...base.prop, anchor: { semanticId: "Head", nodePath: v3.anchor.nodePath } } },
    "escala não positiva": { ...base, prop: { ...base.prop, fit: { ...v3.fit, localScale: [0, 1, 1] } } },
    "quaternion nulo": { ...base, prop: { ...base.prop, fit: { ...v3.fit, localRotation: [0, 0, 0, 0] } } },
    "troca de identidade do prop": { ...base, prop: { ...base.prop, id: "c2222222-2222-4222-8222-222222222222" } },
  };
  for (const [label, invalid] of Object.entries(invalidDocuments)) {
    const response = await actionRequest("/validate", "POST", invalid);
    assert.equal(response.status, 422, `validação deve recusar: ${label}`);
    const update = await actionRequest("/" + base.id, "PUT", invalid, { "if-match": `"${saved.revision}"` });
    assert.equal(update.status, 422, `gravação deve recusar: ${label}`);
  }
  assert.deepEqual(await (await actionRequest("/" + base.id)).json(), saved);
});

test("ações v3 recalculam ordem global ao reordenar, rejeitam ETag obsoleto e aceitam ajuste válido", async () => {
  await writeV3Catalog();
  const base = v3Draft({ id: "a3333333-3333-4333-8333-333333333333" });
  const saved = await (await actionRequest("", "POST", base)).json();
  const reversed = { ...saved, segments: [saved.segments[1], saved.segments[0]] };
  const reorderRejected = await actionRequest("/" + base.id, "PUT", reversed, { "if-match": `"${saved.revision}"` });
  assert.equal(reorderRejected.status, 422, "reordenar não pode inverter attach e detach no tempo global");

  const stale = await actionRequest("/" + base.id, "PUT", { ...saved, name: "Antigo" }, { "if-match": `"${"0".repeat(64)}"` });
  assert.equal(stale.status, 412);
  assert.deepEqual((await stale.json()).document, saved);

  const adjusted = { ...saved, events: saved.events.map(event => event.type === "detach" ? { ...event, localTimeSeconds: 0.6 } : event) };
  const update = await actionRequest("/" + base.id, "PUT", adjusted, { "if-match": `"${saved.revision}"` });
  assert.equal(update.status, 200, await update.clone().text());
  const updated = await update.json();
  assert.notEqual(updated.revision, saved.revision);
  assert.deepEqual(updated.events.map(event => event.id), [v3.attachId, v3.detachId]);
  assert.equal(updated.prop.id, v3.propId);
});

test("ações v1 e v2 continuam sem campos de prop e não aceitam os campos v3", async () => {
  await writeV3Catalog();
  const v2 = { ...v3Draft({ id: "a4444444-4444-4444-8444-444444444444", schemaVersion: 2 }) };
  delete v2.prop;
  delete v2.events;
  assert.equal((await actionRequest("", "POST", v2)).status, 201);
  assert.equal((await actionRequest("/validate", "POST", { ...v2, prop: null })).status, 422, "v2 não aceita campo prop");
  assert.equal((await actionRequest("/validate", "POST", { ...v2, events: [] })).status, 422, "v2 não aceita campo events");
});

test("ação v2 sobe para v3 apenas por atualização explícita e não rebaixa", async () => {
  await writeV3Catalog();
  const id = "a6666666-6666-4666-8666-666666666666";
  const v2 = { ...v3Draft({ id, schemaVersion: 2 }) };
  delete v2.prop;
  delete v2.events;
  const createdV2 = await (await actionRequest("", "POST", v2)).json();
  const upgraded = { ...v3Draft({ id }), revision: undefined };
  delete upgraded.revision;
  const response = await actionRequest("/" + id, "PUT", upgraded, { "if-match": `"${createdV2.revision}"` });
  assert.equal(response.status, 200, await response.clone().text());
  const saved = await response.json();
  assert.equal(saved.schemaVersion, 3);
  assert.equal(saved.prop.id, v3.propId);
  const downgrade = await actionRequest("/" + id, "PUT", { ...v2 }, { "if-match": `"${saved.revision}"` });
  assert.equal(downgrade.status, 422, "v3 não volta a v2");
  assert.deepEqual(await (await actionRequest("/" + id)).json(), saved);
});

// Schema v4 (spec 114): fases enter/execute/exit por segmento e política de repetição.
const v4 = {
  rig: v3.rig,
  signature: v3.signature,
  generationId: v3.generationId,
  propAsset: v3.propAsset,
  anchor: v3.anchor,
  fit: v3.fit,
  clips: [
    asset("7e220a3c389264677988ae10c5482184", "2857599376137209814"),
    asset("8e220a3c389264677988ae10c5482184", "2857599376137209815"),
    asset("9e220a3c389264677988ae10c5482184", "2857599376137209816"),
    asset("ae220a3c389264677988ae10c5482184", "2857599376137209817"),
  ],
  durations: [0.8, 1.1, 0.9, 1.3],
  segmentIds: [
    "f1111111-1111-4111-8111-111111111111",
    "f2222222-2222-4222-8222-222222222222",
    "f3333333-3333-4333-8333-333333333333",
    "f4444444-4444-4444-8444-444444444444",
  ],
  propId: "c4444444-4444-4444-8444-444444444444",
  attachId: "e1111111-1111-4111-8111-111111111111",
  detachId: "e2222222-2222-4222-8222-222222222222",
  actionId: "b1111111-1111-4111-8111-111111111111",
};
// IDs de teste derivados de um número: formato UUID v4 válido e estável.
const uuidOf = (n) => `00000000-0000-4000-8000-0000000000${String(n).padStart(2, "0")}`;

async function writeV4Catalog() {
  const bones = [{ id: "right-hand", name: "Mão direita", semanticId: "RightHand", nodePath: v4.anchor.nodePath }];
  const items = [
    ...v4.clips.map((clip, index) => ({ id: clip.guid + ":" + clip.localFileId, type: "animation", status: "ready",
      sourceAsset: clip, character: v4.rig, rigSignature: v4.signature, durationSeconds: v4.durations[index], bones,
      exportedName: "Clip " + index, previewPath: "animations/clip-" + index + ".glb" })),
    { id: v4.propAsset.guid + ":" + v4.propAsset.localFileId, type: "prop", status: "ready", sourceAsset: v4.propAsset,
      previewPath: "props/bucket.glb" },
  ];
  return writeFile(join(previewRoot, "source-catalog.json"), JSON.stringify({ schemaVersion: 1, generationId: v4.generationId, items }));
}

// Fases: entrada, dois segmentos de execução e saída; prop anexado e removido dentro da mesma iteração.
function v4Draft(overrides = {}) {
  const phases = ["enter", "execute", "execute", "exit"];
  const segments = v4.clips.map((clip, index) => ({ id: v4.segmentIds[index], clip, durationSeconds: v4.durations[index], playback: "once", speed: 1, phase: phases[index] }));
  return {
    schemaVersion: 4, id: v4.actionId, name: "Varrer o cais", catalogGenerationId: v4.generationId,
    rig: { ...v4.rig, signature: v4.signature }, segments,
    prop: { id: v4.propId, asset: v4.propAsset, anchor: v4.anchor, fit: v4.fit },
    events: [
      { id: v4.attachId, propInstanceId: v4.propId, type: "attach", segmentId: v4.segmentIds[1], localTimeSeconds: 0.2 },
      { id: v4.detachId, propInstanceId: v4.propId, type: "detach", segmentId: v4.segmentIds[2], localTimeSeconds: 0.3 },
    ],
    repeat: { mode: "until_stop", count: null, stop: { maxWaitSeconds: 5, onDeadline: "cut_to_exit" } },
    ...overrides,
  };
}

test("ação v4 com entrada, execução em until_stop e saída valida, reabre após reinício e exporta igual", async () => {
  await writeV4Catalog();
  const draft = v4Draft({ id: uuidOf(2) });
  assert.equal((await actionRequest("/validate", "POST", draft)).status, 200);
  const createdResponse = await actionRequest("", "POST", draft);
  assert.equal(createdResponse.status, 201, await createdResponse.clone().text());
  const created = await createdResponse.json();
  assert.equal(created.schemaVersion, 4);
  assert.deepEqual(created.segments.map(segment => segment.phase), ["enter", "execute", "execute", "exit"]);
  assert.deepEqual(created.repeat, draft.repeat);

  await stopService();
  await startService();
  const reopened = await actionRequest("/" + draft.id);
  assert.deepEqual(await reopened.json(), created);
  assert.deepEqual(await (await actionRequest("/" + draft.id + "/export?revision=" + created.revision)).json(), created);
});

test("ação v4 aceita once e count sem fases artificiais quando só há execução", async () => {
  await writeV4Catalog();
  const onlyWork = v4Draft({
    id: uuidOf(3),
    segments: [{ ...v4Draft().segments[1], phase: "execute" }],
    prop: null, events: [], repeat: { mode: "once", count: null, stop: null },
  });
  assert.equal((await actionRequest("", "POST", onlyWork)).status, 201);
  const counted = { ...onlyWork, id: uuidOf(4), repeat: { mode: "count", count: 3, stop: null } };
  const response = await actionRequest("", "POST", counted);
  assert.equal(response.status, 201, await response.clone().text());
  assert.equal((await response.json()).repeat.count, 3);
});

test("ação v4 recusa fases, repetição e eventos inválidos sem substituir a última revisão válida", async () => {
  await writeV4Catalog();
  const base = v4Draft({ id: uuidOf(5) });
  const saved = await (await actionRequest("", "POST", base)).json();
  const [enter, work1, work2, exit] = base.segments;
  const attach = base.events[0], detach = base.events[1];
  const withSegments = (list) => ({ ...base, segments: list });
  const withPhases = (phases) => withSegments(base.segments.map((s, i) => ({ ...s, phase: phases[i] })));
  const withRepeat = (repeat) => ({ ...base, repeat });
  const withEvents = (events) => ({ ...base, events });
  const extraSegment = (n, phase) => ({ ...work1, id: uuidOf(n), clip: work1.clip, phase });
  const invalidDocuments = {
    "fase fora de ordem": withPhases(["enter", "exit", "execute", "execute"]),
    "execução vazia": withSegments([enter, exit].map((s, i) => ({ ...s, phase: ["enter", "exit"][i] }))),
    "sem fase": withSegments(base.segments.map(({ phase, ...rest }) => rest)),
    "fase desconhecida": withPhases(["enter", "loop", "execute", "exit"]),
    "sete segmentos": withSegments([...base.segments, extraSegment(41, "exit"), extraSegment(42, "exit"), extraSegment(43, "exit")]),
    "quatro segmentos de execução": withSegments([enter, work1, { ...work1, id: uuidOf(51) }, { ...work1, id: uuidOf(52) }, { ...work1, id: uuidOf(53) }, exit].map((s, i) => ({ ...s, phase: ["enter", "execute", "execute", "execute", "execute", "exit"][i] }))),
    "count zero": withRepeat({ mode: "count", count: 0, stop: null }),
    "count 101": withRepeat({ mode: "count", count: 101, stop: null }),
    "count com stop": withRepeat({ mode: "count", count: 3, stop: { maxWaitSeconds: 5, onDeadline: "cut_to_exit" } }),
    "modo desconhecido": withRepeat({ mode: "forever", count: null, stop: null }),
    "until_stop sem prazo": withRepeat({ mode: "until_stop", count: null, stop: null }),
    "prazo zero": withRepeat({ mode: "until_stop", count: null, stop: { maxWaitSeconds: 0, onDeadline: "cut_to_exit" } }),
    "prazo acima de 30 s": withRepeat({ mode: "until_stop", count: null, stop: { maxWaitSeconds: 31, onDeadline: "cut_to_exit" } }),
    "corte desconhecido": withRepeat({ mode: "until_stop", count: null, stop: { maxWaitSeconds: 5, onDeadline: "wait" } }),
    "repetição ausente": (() => { const { repeat, ...rest } = base; return rest; })(),
    "campo extra em repeat": withRepeat({ mode: "once", count: null, stop: null, speed: 2 }),
    "attach acumulado na execução": withEvents([attach]),
    "detach sem attach": withEvents([{ ...detach, localTimeSeconds: 0.5 }]),
    "attach na entrada e detach na execução": withEvents([{ ...attach, segmentId: enter.id, localTimeSeconds: 0.1 }, detach]),
    "prop sem detach na saída": withEvents([{ ...attach, segmentId: exit.id, localTimeSeconds: 0.1 }]),
    "attach repetido no mesmo estado": withEvents([attach, { ...attach, id: uuidOf(61), localTimeSeconds: 0.25 }, detach]),
    "tempo local repetido": withEvents([attach, { ...detach, segmentId: work1.id, localTimeSeconds: 0.2 }]),
    "evento de outro prop": withEvents([{ ...attach, propInstanceId: uuidOf(62) }, detach]),
  };
  for (const [label, invalid] of Object.entries(invalidDocuments)) {
    const response = await actionRequest("/validate", "POST", invalid);
    assert.equal(response.status, 422, `validação deve recusar: ${label}`);
    const update = await actionRequest("/" + base.id, "PUT", invalid, { "if-match": `"${saved.revision}"` });
    assert.equal(update.status, 422, `gravação deve recusar: ${label}`);
  }
  assert.deepEqual(await (await actionRequest("/" + base.id)).json(), saved);
});

test("ação v4 com prop anexado na entrada e removido na saída é válida", async () => {
  await writeV4Catalog();
  const held = v4Draft({
    id: uuidOf(6),
    events: [
      { id: v4.attachId, propInstanceId: v4.propId, type: "attach", segmentId: v4.segmentIds[0], localTimeSeconds: 0.1 },
      { id: v4.detachId, propInstanceId: v4.propId, type: "detach", segmentId: v4.segmentIds[3], localTimeSeconds: 0.5 },
    ],
  });
  const response = await actionRequest("", "POST", held);
  assert.equal(response.status, 201, await response.clone().text());
});

test("ação v3 sobe para v4 só por atualização explícita, sem fases implícitas, e não volta a v3", async () => {
  await writeV4Catalog();
  const id = uuidOf(7);
  // Mesmos segmentos e prop, em documento v3 (sem fase nem repetição).
  const v3Doc = {
    schemaVersion: 3, id, name: "Varrer o cais", catalogGenerationId: v4.generationId,
    rig: { ...v4.rig, signature: v4.signature },
    segments: [0, 1, 3].map(i => ({ id: v4.segmentIds[i], clip: v4.clips[i], durationSeconds: v4.durations[i], playback: "once", speed: 1 })),
    prop: { id: v4.propId, asset: v4.propAsset, anchor: v4.anchor, fit: v4.fit },
    events: [
      { id: v4.attachId, propInstanceId: v4.propId, type: "attach", segmentId: v4.segmentIds[1], localTimeSeconds: 0.2 },
      { id: v4.detachId, propInstanceId: v4.propId, type: "detach", segmentId: v4.segmentIds[1], localTimeSeconds: 0.9 },
    ],
  };
  assert.equal((await actionRequest("/validate", "POST", { ...v3Doc, repeat: { mode: "once", count: null, stop: null } })).status, 422, "v3 não aceita repeat");
  const v3Saved = await (await actionRequest("", "POST", v3Doc)).json();
  assert.equal(v3Saved.schemaVersion, 3);

  const upgraded = {
    ...v3Doc, schemaVersion: 4,
    segments: v3Doc.segments.map((s, i) => ({ ...s, phase: ["enter", "execute", "exit"][i] })),
    repeat: { mode: "until_stop", count: null, stop: { maxWaitSeconds: 5, onDeadline: "cut_to_exit" } },
  };
  const response = await actionRequest("/" + id, "PUT", upgraded, { "if-match": `"${v3Saved.revision}"` });
  assert.equal(response.status, 200, await response.clone().text());
  const saved = await response.json();
  assert.equal(saved.schemaVersion, 4);
  assert.equal(saved.prop.id, v4.propId);
  const downgrade = await actionRequest("/" + id, "PUT", v3Doc, { "if-match": `"${saved.revision}"` });
  assert.equal(downgrade.status, 422, "v4 não volta a v3");
  assert.deepEqual(await (await actionRequest("/" + id)).json(), saved);
});

test("ação v2 sem prop sobe direto para v4 ao ganhar fases, e não volta a v2", async () => {
  await writeV4Catalog();
  const id = uuidOf(8);
  const v2Doc = {
    schemaVersion: 2, id, name: "Pegar ferramenta", catalogGenerationId: v4.generationId,
    rig: { ...v4.rig, signature: v4.signature },
    segments: [0, 1].map(i => ({ id: v4.segmentIds[i], clip: v4.clips[i], durationSeconds: v4.durations[i], playback: "once", speed: 1 })),
  };
  const createdV2 = await (await actionRequest("", "POST", v2Doc)).json();
  const upgraded = {
    ...v2Doc, schemaVersion: 4,
    segments: v2Doc.segments.map((s, i) => ({ ...s, phase: ["enter", "execute"][i] })),
    prop: null, events: [], repeat: { mode: "count", count: 2, stop: null },
  };
  const response = await actionRequest("/" + id, "PUT", upgraded, { "if-match": `"${createdV2.revision}"` });
  assert.equal(response.status, 200, await response.clone().text());
  const saved = await response.json();
  assert.equal(saved.schemaVersion, 4);
  assert.deepEqual(saved.repeat, { mode: "count", count: 2, stop: null });
  assert.equal((await actionRequest("/" + id, "PUT", v2Doc, { "if-match": `"${saved.revision}"` })).status, 422, "v4 não volta a v2");
});

// MCP de ações (spec 116): listagem mínima, duplicação, captura por instante e pedido de importação pela ponte.
const actionPath = (id) => "/" + id;
const actionIdOf = (n) => uuidOf(n);
const bridgeRequestPath = () => join(bridgeRoot, "action-import-request.json");
// Testes de importação partem de uma ponte sem pedidos de outros fluxos (ex.: seleção de pasta pendente).
async function clearBridgeRequests() {
  for (const name of ["folder-selection", "source-preparation", "attachment-apply", "action-import"]) {
    await rm(join(bridgeRoot, name + "-request.json"), { force: true });
    await rm(join(bridgeRoot, name + "-response.json"), { force: true });
  }
}
const bridgeResponsePath = () => join(bridgeRoot, "action-import-response.json");
const runnerFile = (name) => join(fixtureRoot, name);

async function createActionForTest(n, overrides = {}) {
  const created = await actionRequest("", "POST", v4Draft({ id: actionIdOf(n), ...overrides }));
  assert.equal(created.status, 201, await created.clone().text());
  return created.json();
}

test("listagem de ações pagina com cursor, filtra por nome e expõe só campos essenciais", async () => {
  await writeV4Catalog();
  const ids = [actionIdOf(40), actionIdOf(41), actionIdOf(42)];
  await createActionForTest(40, { name: "Pescar lago" });
  await createActionForTest(41, { name: "Pescar rio" });
  await createActionForTest(42, { name: "Varrer cais" });
  assert.equal((await fetch(`http://127.0.0.1:${port}/api/actions`)).status, 403);
  for (const query of ["?limit=0", "?limit=51", "?limit=x", "?cursor=abc"]) {
    assert.equal((await actionRequest(query)).status, 400, query);
  }
  const listed = [];
  let cursor = "";
  for (let pages = 0; pages < 500; pages += 1) {
    const page = await (await actionRequest(`?limit=1&query=pescar${cursor ? "&cursor=" + cursor : ""}`)).json();
    assert.ok(page.items.length <= 1);
    listed.push(...page.items);
    if (!page.nextCursor) break;
    cursor = page.nextCursor;
  }
  const found = listed.filter(item => ids.includes(item.id)).map(item => item.id);
  assert.deepEqual(found.sort(), [ids[0], ids[1]].sort());
  assert.equal(new Set(listed.map(item => item.id)).size, listed.length, "sem repetição entre páginas");
  assert.ok(listed.every(item => item.name.toLowerCase().includes("pescar")));
  assert.deepEqual(Object.keys(listed[0]).sort(), ["id", "name", "repeatMode", "revision", "rig", "schemaVersion", "segmentCount", "stale", "staleReason", "updatedAt"]);
});

test("duplicar ação cria nova identidade e revisão a partir da revisão atual", async () => {
  await writeV4Catalog();
  const original = await createActionForTest(43, { name: "Original" });
  const duplicated = await actionRequest(actionPath(original.id) + "/duplicate", "POST", {});
  assert.equal(duplicated.status, 201, await duplicated.clone().text());
  const copy = await duplicated.json();
  assert.notEqual(copy.id, original.id);
  assert.notEqual(copy.revision, original.revision);
  assert.equal(copy.name, "Original (cópia)");
  assert.deepEqual(copy.segments.map(({ id, ...rest }) => rest), original.segments.map(({ id, ...rest }) => rest));
  assert.deepEqual(copy.prop.asset, original.prop.asset);
  assert.notEqual(copy.prop.id, original.prop.id);
  assert.equal((await actionRequest(actionPath(actionIdOf(99)) + "/duplicate", "POST", {})).status, 404);
  assert.equal((await actionRequest("/not-a-uuid/duplicate", "POST", {})).status, 400);
  assert.equal((await fetch(`http://127.0.0.1:${port}/api/actions${actionPath(original.id)}/duplicate`, { method: "POST" })).status, 403);
});

test("captura de ação valida revisão, instante, câmera e janela, e identifica o que foi renderizado", async () => {
  await writeV4Catalog();
  const action = await createActionForTest(44, { name: "Captura" });
  await writeFile(runnerFile("runner-mode.txt"), "ok");
  await writeFile(runnerFile("runner-png.txt"), makePng(640, 480).toString("base64"));
  const url = "/" + action.id + "/capture";
  const body = (overrides = {}) => ({ revision: action.revision, point: { phase: "execute", iteration: 1, localTime: 0.25 },
    iterationLimit: 3, cameraPreset: "context", width: 640, height: 480, ...overrides });

  assert.equal((await fetch(`http://127.0.0.1:${port}/api/actions${url}`, { method: "POST" })).status, 403);
  assert.equal((await actionRequest(url, "POST", body({ revision: "0".repeat(64) }))).status, 409);
  assert.equal((await actionRequest(url, "POST", body({ cameraPreset: "top" }))).status, 400);
  assert.equal((await actionRequest(url, "POST", body({ width: 200 }))).status, 400);
  assert.equal((await actionRequest(url, "POST", body({ timeSeconds: 0.5 }))).status, 400, "ponto e tempo são exclusivos");
  assert.equal((await actionRequest(url, "POST", body({ point: { phase: "execute", iteration: 3, localTime: 0 } }))).status, 422);
  assert.equal((await actionRequest(url, "POST", body({ point: { phase: "exit", localTime: 0 }, iterationLimit: undefined }))).status, 422);
  assert.equal((await actionRequest(url, "POST", body({ iterationLimit: undefined }))).status, 422, "until_stop exige janela");
  assert.equal((await actionRequest(url, "POST", body({ point: { phase: "execute", iteration: 0, localTime: 0 }, cameraPreset: "detail" }))).status, 201);

  const expected = absoluteTimeAt(action, { phase: "execute", iteration: 1, localTime: 0.25 }, { iterationLimit: 3 });
  const response = await actionRequest(url, "POST", body());
  assert.equal(response.status, 201, await response.clone().text());
  const captured = await response.json();
  assert.equal(captured.actionId, action.id);
  assert.equal(captured.revision, action.revision);
  assert.deepEqual(captured.point, { phase: "execute", iteration: 1, localTime: 0.25 });
  assert.equal(captured.resolved.phase, "execute");
  assert.equal(captured.resolved.iteration, 1);
  assert.ok(Math.abs(captured.timeSeconds - expected) < 1e-9);
  assert.equal(captured.cameraPreset, "context");
  assert.equal(captured.width, 640);
  assert.equal(captured.height, 480);
  assert.equal(Buffer.from(captured.pngBase64, "base64").subarray(0, 8).toString("hex"), "89504e470d0a1a0a");
  assert.ok(captured.pngPath.startsWith("captures/action-"));
  assert.ok(await readFile(join(previewRoot, captured.pngPath)));
  const sent = JSON.parse(await readFile(runnerFile("runner-last.json"), "utf8"));
  assert.equal(sent.items.length, 4, "um item de catálogo por segmento");
  assert.equal(sent.propPlan.previewPath, "props/bucket.glb");
  assert.equal(sent.propPlan.segments.length, 4);
  assert.equal(sent.iterationLimit, 3);
  assert.ok(Math.abs(sent.timeSeconds - expected) < 1e-9);
});

test("captura de ação recusa vista de detalhe sem prop, renderizador indisponível e captura concorrente", async () => {
  await writeV4Catalog();
  const onlyWork = await createActionForTest(45, { name: "Sem prop", prop: null, events: [],
    segments: [{ ...v4Draft().segments[1], phase: "execute" }], repeat: { mode: "once", count: null, stop: null } });
  const url = "/" + onlyWork.id + "/capture";
  const body = { revision: onlyWork.revision, point: { phase: "execute", iteration: 0, localTime: 0 }, cameraPreset: "detail", width: 640, height: 480 };
  assert.equal((await actionRequest(url, "POST", body)).status, 422, "detalhe exige prop");

  const action = await createActionForTest(46, { name: "Concorrência" });
  const capture = { revision: action.revision, point: { phase: "enter", localTime: 0 }, iterationLimit: 2, cameraPreset: "context", width: 640, height: 480 };
  await writeFile(runnerFile("runner-mode.txt"), "fail");
  assert.equal((await actionRequest("/" + action.id + "/capture", "POST", capture)).status, 503);
  await writeFile(runnerFile("runner-mode.txt"), "slow");
  const first = actionRequest("/" + action.id + "/capture", "POST", capture);
  await new Promise(resolve => setTimeout(resolve, 300));
  const second = await actionRequest("/" + action.id + "/capture", "POST", capture);
  assert.equal(second.status, 429);
  assert.equal((await first).status, 201);
  await writeFile(runnerFile("runner-mode.txt"), "ok");
});

test("pedido de importação grava a ação na ponte, consulta o resultado e recusa pedidos concorrentes", async () => {
  await writeV4Catalog();
  await clearBridgeRequests();
  const action = await createActionForTest(47, { name: "Importar" });
  const url = "/" + action.id + "/import";
  assert.equal((await fetch(`http://127.0.0.1:${port}/api/actions${url}`, { method: "POST" })).status, 403);
  assert.equal((await actionRequest(url, "POST", { revision: "0".repeat(64) })).status, 409, "revisão antiga");
  assert.equal((await actionRequest(url, "POST", { revision: action.revision, destinationPath: "../Fora.asset" })).status, 422);
  assert.equal((await actionRequest(url, "POST", { revision: action.revision, destinationPath: "Assets/Outro/x.asset" })).status, 422);

  const accepted = await actionRequest(url, "POST", { revision: action.revision });
  assert.equal(accepted.status, 202, await accepted.clone().text());
  const pending = await accepted.json();
  assert.match(pending.requestId, /^[0-9a-f-]{36}$/);
  assert.equal(pending.status, "pending");
  const request = JSON.parse(await readFile(bridgeRequestPath(), "utf8"));
  assert.equal(request.requestId, pending.requestId);
  assert.equal(request.actionId, action.id);
  assert.equal(request.revision, action.revision);
  assert.equal(request.destinationPath, `Assets/_Project/Studio/Actions/Definitions/${action.id}.asset`);
  assert.deepEqual(JSON.parse(request.documentJson), action);

  assert.equal((await actionRequest(url, "POST", { revision: action.revision })).status, 409, "um pedido por vez");
  const status = await (await actionRequest(url + "/" + pending.requestId)).json();
  assert.equal(status.status, "pending");
  assert.equal((await actionRequest(url + "/" + actionIdOf(98))).status, 404);

  await writeFile(bridgeResponsePath(), JSON.stringify({ requestId: pending.requestId, actionId: action.id,
    revision: action.revision, status: "applied", diagnostic: "ok", destinationPath: request.destinationPath }));
  const finished = await (await actionRequest(url + "/" + pending.requestId)).json();
  assert.equal(finished.status, "applied");
  await rm(bridgeRequestPath(), { force: true });
  await rm(bridgeResponsePath(), { force: true });
});

test("pedido de importação é recusado enquanto a ponte aplica encaixe e expira sem resposta do Unity", async () => {
  await writeV4Catalog();
  await clearBridgeRequests();
  const action = await createActionForTest(48, { name: "Ponte ocupada" });
  const applyRequest = join(bridgeRoot, "attachment-apply-request.json");
  await writeFile(applyRequest, JSON.stringify({ requestId: actionIdOf(97), documentId: actionIdOf(96), revision: action.revision,
    sampleId: "collect_water", choice: "apply", status: "pending", createdAtUtc: new Date().toISOString() }));
  assert.equal((await actionRequest("/" + action.id + "/import", "POST", { revision: action.revision })).status, 409);
  await rm(applyRequest, { force: true });

  const accepted = await (await actionRequest("/" + action.id + "/import", "POST", { revision: action.revision })).json();
  const stale = { ...JSON.parse(await readFile(bridgeRequestPath(), "utf8")), createdAtUtc: new Date(Date.now() - 4 * 60_000).toISOString() };
  await writeFile(bridgeRequestPath(), JSON.stringify(stale));
  const expired = await (await actionRequest("/" + action.id + "/import/" + accepted.requestId)).json();
  assert.equal(expired.status, "expired");
  assert.equal(await readFile(bridgeResponsePath(), "utf8").then(() => true, () => false), true);
  await rm(bridgeRequestPath(), { force: true });
  await rm(bridgeResponsePath(), { force: true });
});

// Spec 117 (T002, T003a): lista ampliada, duplicação com novas identidades e exclusão com guarda.
const actionsDirectory = () => join(dataRoot, "actions");
const recipesPath = () => join(fixtureRoot, "unity", "execution", "recipes.json");
const importedActionsRoot = () => join(fixtureRoot, "unity", "actions");
const actionFileNames = async () => (await readdir(actionsDirectory())).filter((name) => name.endsWith(".json"));

// Troca a geração do catálogo para tornar as ações existentes obsoletas.
async function writeCatalogGeneration(generationId) {
  const catalogPath = join(previewRoot, "source-catalog.json");
  const catalog = JSON.parse(await readFile(catalogPath, "utf8"));
  catalog.generationId = generationId;
  await writeFile(catalogPath, JSON.stringify(catalog));
}

test("listagem traz rig, modo de repetição, data e marca de obsolescência, e pagina por nome", async () => {
  await writeV4Catalog();
  const until = await createActionForTest(60, { name: "Lista até parar" });
  const counted = await createActionForTest(61, { name: "Lista contagem", prop: null, events: [], repeat: { mode: "count", count: 2, stop: null } });
  const once = await createActionForTest(62, { name: "Lista uma vez", prop: null, events: [], repeat: { mode: "once", count: null, stop: null } });
  const ids = [until.id, counted.id, once.id];
  const page = async (extra) => (await actionRequest("?query=lista" + extra)).json();

  const all = await page("&limit=50");
  const byId = Object.fromEntries(all.items.map((item) => [item.id, item]));
  assert.equal(byId[until.id].repeatMode, "until_stop");
  assert.equal(byId[counted.id].repeatMode, "count");
  assert.equal(byId[once.id].repeatMode, "once");
  assert.equal(byId[until.id].segmentCount, 4);
  assert.equal(byId[until.id].rig.guid, v4.rig.guid);
  assert.equal(byId[until.id].stale, false);
  assert.match(byId[until.id].updatedAt, /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}/);
  const names = all.items.map((item) => item.name);
  assert.deepEqual(names, [...names].sort((a, b) => a.localeCompare(b, "pt-BR")));

  const collected = [];
  let cursor = "";
  for (let pages = 0; pages < 20; pages += 1) {
    const result = await page("&limit=1" + (cursor ? "&cursor=" + encodeURIComponent(cursor) : ""));
    assert.ok(result.items.length <= 1);
    collected.push(...result.items.map((item) => item.id));
    if (!result.nextCursor) break;
    cursor = result.nextCursor;
  }
  assert.deepEqual(collected.filter((id) => ids.includes(id)).sort(), [...ids].sort());
  assert.equal(new Set(collected).size, collected.length, "sem repetição entre páginas");

  // Spec 131: nova geração com os mesmos ativos não deixa a ação obsoleta.
  await addRigItemToCatalog();
  await writeCatalogGeneration("e".repeat(32));
  const republished = await page("&limit=50");
  assert.ok(republished.items.filter((item) => ids.includes(item.id)).every((item) => item.stale === false && item.staleReason === null));
  await writeV4Catalog();
  await addRigItemToCatalog();
  assert.equal((await page("&limit=50")).items.find((item) => item.id === until.id).stale, false);
});

// Spec 131: o rig do catálogo é o item type "model" (rigSignature conferida pelo predicado).
async function addRigItemToCatalog(signature = v4.signature) {
  const path = join(previewRoot, "source-catalog.json");
  const catalog = JSON.parse(await readFile(path, "utf8"));
  catalog.items = catalog.items.filter(item => item.type !== "model");
  catalog.items.push({ id: v4.rig.guid + ":" + v4.rig.localFileId, type: "model", status: "ready", guid: v4.rig.guid,
    localFileId: v4.rig.localFileId, sourceAsset: v4.rig, name: "Ivo", rigSignature: signature });
  await writeFile(path, JSON.stringify(catalog));
}
const REPUBLISHED_GENERATION = "f".repeat(32);

test("spec 131: republicação do catálogo com os mesmos ativos mantém a ação válida, com a mesma revisão", async () => {
  await writeV4Catalog();
  await addRigItemToCatalog();
  const action = await createActionForTest(80, { name: "Republicação" });
  const before = await (await actionRequest("/" + action.id)).json();
  await writeCatalogGeneration(REPUBLISHED_GENERATION);

  const listed = await (await actionRequest("?query=Republicação&limit=50")).json();
  const item = listed.items.find((entry) => entry.id === action.id);
  assert.equal(item.stale, false);
  assert.equal(item.staleReason, null);

  const read = await actionRequest("/" + action.id);
  assert.equal(read.status, 200);
  assert.deepEqual(await read.json(), before, "o documento salvo não é reescrito");
  assert.equal(before.catalogGenerationId, v4.generationId, "a geração gravada continua a antiga");
  assert.equal((await actionRequest("/" + action.id + "/export?revision=" + before.revision)).status, 200);

  const saved = await actionRequest("/" + action.id, "PUT", before, { "if-match": `"${before.revision}"` });
  assert.equal(saved.status, 200, await saved.clone().text());
  assert.equal((await saved.json()).revision, before.revision, "salvar sem mudança mantém a revisão");

  const copied = await actionRequest("/" + action.id + "/duplicate", "POST", {});
  assert.equal(copied.status, 201, await copied.clone().text());
  assert.equal((await copied.json()).catalogGenerationId, v4.generationId);

  await writeFile(runnerFile("runner-mode.txt"), "ok");
  await writeFile(runnerFile("runner-png.txt"), makePng(640, 480).toString("base64"));
  const captured = await actionRequest("/" + action.id + "/capture", "POST", { revision: before.revision,
    point: { phase: "execute", iteration: 0, localTime: 0.1 }, iterationLimit: 2, cameraPreset: "context", width: 640, height: 480 });
  assert.equal(captured.status, 201, await captured.clone().text());
  assert.equal((await captured.json()).revision, before.revision);

  await clearBridgeRequests();
  const accepted = await actionRequest("/" + action.id + "/import", "POST", { revision: before.revision });
  assert.equal(accepted.status, 202, await accepted.clone().text());
  const bridged = JSON.parse(await readFile(bridgeRequestPath(), "utf8"));
  assert.equal(JSON.parse(bridged.documentJson).catalogGenerationId, v4.generationId);
  await clearBridgeRequests();
});

test("spec 131: clipe removido ou rig trocado deixa a ação obsoleta com o motivo em cada operação", async () => {
  await writeV4Catalog();
  await addRigItemToCatalog();
  const action = await createActionForTest(88, { name: "Motivo obsoleto" });
  const catalogPath = join(previewRoot, "source-catalog.json");
  const removed = v4.clips[0];
  const withoutClip = JSON.parse(await readFile(catalogPath, "utf8"));
  withoutClip.items = withoutClip.items.filter((item) => item.id !== removed.guid + ":" + removed.localFileId);
  await writeFile(catalogPath, JSON.stringify(withoutClip));
  await writeCatalogGeneration(REPUBLISHED_GENERATION);

  const listed = await (await actionRequest("?query=Motivo&limit=50")).json();
  const item = listed.items.find((entry) => entry.id === action.id);
  assert.equal(item.stale, true);
  assert.match(item.staleReason, /^Clipe do segmento 1 não existe mais no catálogo atual\.$/);

  const exported = await actionRequest("/" + action.id + "/export?revision=" + action.revision);
  assert.equal(exported.status, 409);
  assert.equal((await exported.json()).field, "segments[0].clip");
  const copy = await actionRequest("/" + action.id + "/duplicate", "POST", {});
  assert.equal(copy.status, 422);
  assert.equal((await copy.json()).field, "segments[0].clip");
  const capture = await actionRequest("/" + action.id + "/capture", "POST", { revision: action.revision,
    point: { phase: "execute", iteration: 0, localTime: 0.1 }, iterationLimit: 2, cameraPreset: "context", width: 640, height: 480 });
  assert.equal(capture.status, 409);
  assert.match((await capture.json()).error, /não existe mais/);
  const imported = await actionRequest("/" + action.id + "/import", "POST", { revision: action.revision });
  assert.equal(imported.status, 409);
  assert.equal((await imported.json()).field, "segments[0].clip");

  await writeV4Catalog();
  await addRigItemToCatalog("9".repeat(64));
  await writeCatalogGeneration(REPUBLISHED_GENERATION);
  const rigChanged = (await (await actionRequest("?query=Motivo&limit=50")).json()).items.find((entry) => entry.id === action.id);
  assert.equal(rigChanged.stale, true);
  assert.match(rigChanged.staleReason, /O rig mudou/);
  const rigCopy = await actionRequest("/" + action.id + "/duplicate", "POST", {});
  assert.equal(rigCopy.status, 422);
  assert.equal((await rigCopy.json()).field, "rig");

  await writeV4Catalog();
  await addRigItemToCatalog();
});

test("duplicar gera IDs novos de segmentos, prop e eventos, preserva vínculos, resolve conflito de nome e não grava cópia inválida", async () => {
  await writeV4Catalog();
  const original = await createActionForTest(63, { name: "Duplicar" });
  const snapshot = await (await actionRequest("/" + original.id)).json();

  const first = await actionRequest("/" + original.id + "/duplicate", "POST", {});
  assert.equal(first.status, 201, await first.clone().text());
  const copy = await first.json();
  assert.notEqual(copy.id, original.id);
  assert.equal(copy.name, "Duplicar (cópia)");
  const originalSegments = new Set(original.segments.map((segment) => segment.id));
  assert.ok(copy.segments.every((segment) => !originalSegments.has(segment.id)));
  assert.equal(new Set(copy.segments.map((segment) => segment.id)).size, copy.segments.length);
  assert.notEqual(copy.prop.id, original.prop.id);
  assert.deepEqual(copy.prop.asset, original.prop.asset);
  assert.ok(copy.events.every((event) => !original.events.some((item) => item.id === event.id)));
  assert.ok(copy.events.every((event) => event.propInstanceId === copy.prop.id));
  original.events.forEach((event, index) => {
    const segmentIndex = original.segments.findIndex((segment) => segment.id === event.segmentId);
    assert.equal(copy.events[index].segmentId, copy.segments[segmentIndex].id, "evento acompanha o segmento copiado");
    assert.equal(copy.events[index].type, event.type);
    assert.equal(copy.events[index].localTimeSeconds, event.localTimeSeconds);
  });
  assert.deepEqual(copy.segments.map(({ id, ...rest }) => rest), original.segments.map(({ id, ...rest }) => rest));

  const second = await (await actionRequest("/" + original.id + "/duplicate", "POST", {})).json();
  assert.equal(second.name, "Duplicar (cópia 2)");
  assert.deepEqual(await (await actionRequest("/" + original.id)).json(), snapshot, "original inalterada");

  const countBefore = (await actionFileNames()).length;
  await writeCatalogGeneration("e".repeat(32));
  assert.equal((await actionRequest("/" + original.id + "/duplicate", "POST", {})).status, 422);
  assert.equal((await actionFileNames()).length, countBefore, "cópia inválida não é gravada");
  await writeV4Catalog();
});

test("exclusão exige If-Match, recusa revisão antiga, publicada e importada, falha fechada sem conferência e remove JSON e .meta", async () => {
  await writeV4Catalog();
  const target = await createActionForTest(64, { name: "Excluir sem uso" });
  const published = await createActionForTest(65, { name: "Excluir publicada" });
  const imported = await createActionForTest(66, { name: "Excluir importada" });
  await writeFile(recipesPath(), JSON.stringify({ schemaVersion: 1, recipes: [{ id: "receita", source: { actionId: published.id, revision: published.revision } }] }));
  await writeFile(join(importedActionsRoot(), "Definitions", "Importada.asset"), `MonoBehaviour:\n  actionId: ${imported.id}\n`);
  const remove = (action, headers = {}) => actionRequest("/" + action.id, "DELETE", undefined, headers);
  const ifMatch = (action) => ({ "If-Match": '"' + action.revision + '"' });

  assert.equal((await remove(target)).status, 428, "sem If-Match");
  const stale = await remove(target, { "If-Match": '"' + "0".repeat(64) + '"' });
  assert.equal(stale.status, 412, "revisão antiga");
  assert.equal((await stale.json()).revision, target.revision);
  await writeFile(join(actionsDirectory(), target.id + ".json.meta"), "fileFormatVersion: 2\n");
  assert.equal((await remove(target, ifMatch(target))).status, 200, "sucesso");
  assert.equal((await actionRequest("/" + target.id)).status, 404);
  assert.ok(!(await actionFileNames()).includes(target.id + ".json"), "JSON removido");
  assert.equal(await readFile(join(actionsDirectory(), target.id + ".json.meta"), "utf8").catch(() => null), null, ".meta removido");
  const listedAfter = await (await actionRequest("?limit=50")).json();
  assert.ok(!listedAfter.items.some((item) => item.id === target.id), "listagem não mostra mais");

  const refusedPublished = await remove(published, ifMatch(published));
  assert.equal(refusedPublished.status, 409);
  assert.equal((await refusedPublished.json()).field, "published");
  const refusedImported = await remove(imported, ifMatch(imported));
  assert.equal(refusedImported.status, 409);
  assert.equal((await refusedImported.json()).field, "imported");
  assert.equal((await actionRequest("/" + published.id)).status, 200, "publicada continua existindo");
  assert.equal((await actionRequest("/" + imported.id)).status, 200, "importada continua existindo");

  const unverifiable = await createActionForTest(67, { name: "Excluir sem conferência" });
  const movedRecipes = recipesPath() + ".moved";
  await rename(recipesPath(), movedRecipes);
  assert.equal((await remove(unverifiable, ifMatch(unverifiable))).status, 503, "sem receitas legíveis recusa");
  await rename(movedRecipes, recipesPath());
  assert.equal((await actionRequest("/" + unverifiable.id)).status, 200);
});

// Spec 118 (v5): velocidade, trecho e transição. Capacidades vêm de um arquivo de fixture, lido a cada pedido.
async function writeTimingCapabilities({ enabled = [], generationId = v4.generationId, rigSignature = v4.signature } = {}) {
  const entry = (name) => ({ enabled: enabled.includes(name), evidence: enabled.includes(name) ? { measured: "teste" } : null });
  await writeFile(join(fixtureRoot, "timing-capabilities.json"), JSON.stringify({
    schemaVersion: 1, generationId, rigSignature,
    capabilities: { speed: entry("speed"), trim: entry("trim"), crossfade: entry("crossfade"), transfer: entry("transfer") },
  }));
}
// Base v5: mesmos segmentos da v4 (enter, execute, execute, exit), sem velocidade nem trecho, eventos em tempo de clip.
function v5Draft(overrides = {}) {
  const phases = ["enter", "execute", "execute", "exit"];
  const segments = v4.clips.map((clip, index) => ({
    id: v4.segmentIds[index], clip, durationSeconds: v4.durations[index], playback: "once", speed: 1, phase: phases[index],
    clipIn: 0, clipOut: v4.durations[index], transitionIn: { kind: "cut" },
  }));
  return {
    schemaVersion: 5, id: v4.actionId, name: "Varrer o cais", catalogGenerationId: v4.generationId,
    rig: { ...v4.rig, signature: v4.signature }, segments,
    prop: { id: v4.propId, asset: v4.propAsset, anchor: v4.anchor, fit: v4.fit },
    events: [
      { id: v4.attachId, propInstanceId: v4.propId, type: "attach", segmentId: v4.segmentIds[1], clipTimeSeconds: 0.2 },
      { id: v4.detachId, propInstanceId: v4.propId, type: "detach", segmentId: v4.segmentIds[2], clipTimeSeconds: 0.3 },
    ],
    repeat: { mode: "until_stop", count: null, stop: { maxWaitSeconds: 5, onDeadline: "cut_to_exit" } },
    ...overrides,
  };
}
const withSegment = (doc, index, patch) => ({ ...doc, segments: doc.segments.map((s, i) => (i === index ? { ...s, ...patch } : s)) });

// Spec 129: clip em loop só na fase Execução da v5; origem de template (source) opcional na v5, no segmento e no prop.
async function setCatalogLoop(index, loop) {
  const path = join(previewRoot, "source-catalog.json");
  const catalog = JSON.parse(await readFile(path, "utf8"));
  const clip = v4.clips[index];
  catalog.items.find(item => item.id === clip.guid + ":" + clip.localFileId).loop = loop;
  await writeFile(path, JSON.stringify(catalog));
}
const templateSource = (n) => ({ kind: "tooluse", templateId: uuidOf(n), revision: uuidOf(n + 1) });

test("clip em loop é aceito na fase Execução da v5 e recusado em Entrada, Saída e versões antigas", async () => {
  await writeV4Catalog();
  await writeTimingCapabilities({ enabled: [] });
  await setCatalogLoop(1, true);
  await setCatalogLoop(2, true);
  assert.equal((await actionRequest("/validate", "POST", v5Draft({ id: uuidOf(77) }))).status, 200, "loop na Execução aceito");
  assert.equal((await actionRequest("/validate", "POST", v4Draft({ id: uuidOf(78) }))).status, 422, "v4 não aceita loop");

  await setCatalogLoop(1, false);
  await setCatalogLoop(2, false);
  await setCatalogLoop(0, true);
  const refusedEnter = await actionRequest("/validate", "POST", v5Draft({ id: uuidOf(79) }));
  assert.equal(refusedEnter.status, 422);
  const enterBody = await refusedEnter.json();
  assert.equal(enterBody.field, "segments[0].clip");
  assert.match(enterBody.error, /Execução/);
  await setCatalogLoop(0, false);
});

test("origem de template é aceita na v5 no segmento e no prop, com forma estrita", async () => {
  await writeV4Catalog();
  await writeTimingCapabilities({ enabled: [] });
  const onSegment = withSegment(v5Draft({ id: uuidOf(90) }), 1, { source: templateSource(92) });
  assert.equal((await actionRequest("/validate", "POST", onSegment)).status, 200, "origem no segmento");
  const onProp = v5Draft({ id: uuidOf(94), prop: { id: v4.propId, asset: v4.propAsset, anchor: v4.anchor, fit: v4.fit, source: templateSource(95) } });
  assert.equal((await actionRequest("/validate", "POST", onProp)).status, 200, "origem no prop");
  const badKind = await actionRequest("/validate", "POST", withSegment(v5Draft({ id: uuidOf(97) }), 1, { source: { ...templateSource(98), kind: "outro" } }));
  assert.equal(badKind.status, 422);
  assert.equal((await badKind.json()).field, "segments[1].source.kind");
  const badId = await actionRequest("/validate", "POST", withSegment(v5Draft({ id: uuidOf(99) }), 1, { source: { ...templateSource(100), templateId: "x" } }));
  assert.equal(badId.status, 422);
  const extra = await actionRequest("/validate", "POST", withSegment(v5Draft({ id: uuidOf(101) }), 1, { source: { ...templateSource(102), extra: 1 } }));
  assert.equal(extra.status, 422);
  const inV4 = await actionRequest("/validate", "POST", withSegment(v4Draft({ id: uuidOf(103) }), 0, { source: templateSource(104) }));
  assert.equal(inV4.status, 422, "v4 não aceita origem");
});

// Spec 129 (T007): adicionar template à ação pela API usa a mesma regra da aba Ação; a escala vem do catálogo.
test("API de ação: adicionar template com clip e prop, só o prop e recusas de If-Match e escala ausente", async () => {
  await writeV4Catalog();
  await writeTimingCapabilities({ enabled: [] });
  const catalogPath = join(previewRoot, "source-catalog.json");
  const withModel = async (handScale) => {
    const catalog = JSON.parse(await readFile(catalogPath, "utf8"));
    catalog.items = catalog.items.filter(item => item.type !== "model");
    catalog.items.push({ id: v4.rig.guid + ":" + v4.rig.localFileId, type: "model", status: "ready", guid: v4.rig.guid,
      localFileId: v4.rig.localFileId, sourceAsset: v4.rig, name: "Ivo", ...(handScale ? { handScale, leftHandScale: handScale } : {}) });
    await writeFile(catalogPath, JSON.stringify(catalog));
  };
  await withModel(100.000015);
  const templatesDir = join(dataRoot, "templates");
  await mkdir(templatesDir, { recursive: true });
  const templateId = "7e129e00-0000-4000-8000-000000000129", templateRevision = "7e129e00-0000-4000-8000-000000000130";
  await writeFile(join(templatesDir, "Teste_api_129.tooluse"), JSON.stringify({
    schemaVersion: 1, kind: "freyja.tooluse", id: templateId, name: "Teste API 129", revision: templateRevision,
    animation: { guid: v4.clips[1].guid, localFileId: v4.clips[1].localFileId, name: "Clip 1" },
    prop: { guid: v4.propAsset.guid, localFileId: v4.propAsset.localFileId, name: "Balde", preparedScaleFactor: 1 },
    hand: "RightHand", localPosition: [0.5, 0.2, -0.1], localRotation: [0, 0, 0, 1], localScale: [1, 1, 1], localPivot: [0, 0, 0.1],
  }));
  const created = await actionRequest("", "POST", v5Draft({ id: "5e129e00-0000-4000-8000-000000000129", prop: null, events: [] }));
  assert.equal(created.status, 201, await created.clone().text());
  const etag = created.headers.get("etag");
  const id = "5e129e00-0000-4000-8000-000000000129";
  assert.equal((await actionRequest(`/${id}/templates`, "POST", { template: "Teste_api_129.tooluse", mode: "clip-prop", phase: "execute" })).status, 428, "If-Match obrigatório");
  const added = await actionRequest(`/${id}/templates`, "POST", { template: "Teste_api_129.tooluse", mode: "clip-prop", phase: "execute" }, { "if-match": etag });
  assert.equal(added.status, 200, await added.clone().text());
  const next = await added.json();
  const source = { kind: "tooluse", templateId, revision: templateRevision };
  const sourced = next.segments.filter(segment => segment.source);
  assert.equal(sourced.length, 1);
  assert.deepEqual(sourced[0].source, source);
  assert.equal(sourced[0].phase, "execute");
  assert.deepEqual(next.prop.source, source);
  assert.equal(next.events.length, 2, "attach e detach padrão");
  assert.ok(Math.abs(next.prop.fit.localPosition[0] - 0.5 / 100.000015) < 1e-6, "ajuste convertido pela escala do catálogo");
  assert.equal(next.revision.length, 64);

  await withModel(null);
  const missing = await actionRequest(`/${id}/templates`, "POST", { template: "Teste_api_129.tooluse", mode: "prop" }, { "if-match": `"${next.revision}"` });
  assert.equal(missing.status, 422);
  assert.equal((await missing.json()).code, "hand_scale_unavailable");
  await withModel(100.000015);
  const stale = await actionRequest(`/${id}/templates`, "POST", { template: "Teste_api_129.tooluse", mode: "prop" }, { "if-match": etag });
  assert.equal(stale.status, 412, "revisão obsoleta");
  await rm(join(templatesDir, "Teste_api_129.tooluse"), { force: true });
});

test("ação v5 com velocidade recusa sem capacidade aprovada e aceita com a capacidade aprovada", async () => {
  await writeV4Catalog();
  await writeTimingCapabilities({ enabled: [] });
  const fast = withSegment(v5Draft({ id: uuidOf(71) }), 1, { speed: 2, durationSeconds: v4.durations[1] / 2 });
  const refused = await actionRequest("", "POST", fast);
  assert.equal(refused.status, 422);
  const body = await refused.json();
  assert.equal(body.code, "unsupported_timing_capability");
  assert.equal(body.field, "segments[1].speed");

  await writeTimingCapabilities({ enabled: ["speed"] });
  const created = await actionRequest("", "POST", fast);
  assert.equal(created.status, 201, await created.clone().text());
  const saved = await created.json();
  assert.equal(saved.schemaVersion, 5);
  assert.equal(saved.segments[1].speed, 2);
  assert.ok(Math.abs(saved.segments[1].durationSeconds - v4.durations[1] / 2) < 1e-9);
});

test("ação v5 com trecho exige capacidade trim e recusa duração que não bate com o trecho", async () => {
  await writeV4Catalog();
  await writeTimingCapabilities({ enabled: [] });
  const trimmed = withSegment(v5Draft({ id: uuidOf(72) }), 3, { clipIn: 0.2, clipOut: 1.3, durationSeconds: 1.1 });
  const refused = await actionRequest("/validate", "POST", trimmed);
  assert.equal(refused.status, 422);
  assert.equal((await refused.json()).code, "unsupported_timing_capability");

  await writeTimingCapabilities({ enabled: ["trim"] });
  assert.equal((await actionRequest("/validate", "POST", trimmed)).status, 200);
  const wrongDuration = withSegment(trimmed, 3, { durationSeconds: 1.3 });
  const response = await actionRequest("/validate", "POST", wrongDuration);
  assert.equal(response.status, 422);
  assert.equal((await response.json()).field, "segments[3].durationSeconds");
});

test("ação v5 recusa evento fora do trecho com diagnóstico e não o descarta", async () => {
  await writeV4Catalog();
  await writeTimingCapabilities({ enabled: ["trim"] });
  // Trecho começa em 0,5 s do clip; o detach em 0,3 s fica fora.
  const cut = withSegment(v5Draft({ id: uuidOf(73) }), 2, { clipIn: 0.5, clipOut: v4.durations[2], durationSeconds: (v4.durations[2] - 0.5) });
  const response = await actionRequest("/validate", "POST", cut);
  assert.equal(response.status, 422);
  const body = await response.json();
  assert.equal(body.field, "events[1].clipTimeSeconds");
  assert.match(body.error, /fora do trecho/);
});

test("ação v5 valida velocidade fora de 0,25–4 e transição inválida sem capacidade", async () => {
  await writeV4Catalog();
  await writeTimingCapabilities({ enabled: ["speed", "crossfade"] });
  const tooFast = withSegment(v5Draft({ id: uuidOf(74) }), 1, { speed: 4.5, durationSeconds: v4.durations[1] / 4.5 });
  assert.equal((await actionRequest("/validate", "POST", tooFast)).status, 422);
  const emptyFade = withSegment(v5Draft({ id: uuidOf(75) }), 2, { transitionIn: { kind: "crossfade", durationSeconds: 0 } });
  assert.equal((await actionRequest("/validate", "POST", emptyFade)).status, 422);
  // Crossfade no primeiro segmento da fase de execução: recusado pela forma.
  const firstOfPhase = withSegment(v5Draft({ id: uuidOf(76) }), 1, { transitionIn: { kind: "crossfade", durationSeconds: 0.2 } });
  assert.equal((await actionRequest("/validate", "POST", firstOfPhase)).status, 422);
});

test("ação v5 com crossfade é recusada (backlog) e a regra de evento na janela continua na forma", async () => {
  await writeV4Catalog();
  const fade = withSegment(v5Draft({ id: uuidOf(77) }), 2, { transitionIn: { kind: "crossfade", durationSeconds: 0.2 } });
  await writeTimingCapabilities({ enabled: [] });
  const refused = await actionRequest("/validate", "POST", fade);
  assert.equal(refused.status, 422);
  assert.equal((await refused.json()).code, "unsupported_timing_capability");

  // Crossfade segue recusado mesmo com a capacidade no arquivo: o runtime de mistura é backlog.
  await writeTimingCapabilities({ enabled: ["crossfade"] });
  const adiado = await actionRequest("/validate", "POST", fade);
  assert.equal(adiado.status, 422);
  assert.equal((await adiado.json()).code, "unsupported_timing_capability");
  // Detach em 0,1 s do clip cai nos primeiros 0,2 s do segmento, dentro da janela de mistura.
  const inWindow = { ...fade, events: [fade.events[0], { ...fade.events[1], clipTimeSeconds: 0.1 }] };
  const response = await actionRequest("/validate", "POST", inWindow);
  assert.equal(response.status, 422);
  assert.match((await response.json()).error, /janela de crossfade/);
});

test("capacidade de outra geração ou rig não vale para a ação", async () => {
  await writeV4Catalog();
  await writeTimingCapabilities({ enabled: ["speed"], generationId: "0".repeat(32) });
  const fast = withSegment(v5Draft({ id: uuidOf(78) }), 1, { speed: 2, durationSeconds: v4.durations[1] / 2 });
  const response = await actionRequest("/validate", "POST", fast);
  assert.equal(response.status, 422);
  assert.equal((await response.json()).code, "unsupported_timing_capability");
});

test("ação v4 sobe para v5 por atualização explícita e não volta a v4", async () => {
  await writeV4Catalog();
  await writeTimingCapabilities({ enabled: [] });
  const id = uuidOf(79);
  const v4Doc = v4Draft({ id });
  const saved = await (await actionRequest("", "POST", v4Doc)).json();
  const v5Doc = v5Draft({ id, events: [
    { ...v4Doc.events[0], clipTimeSeconds: 0.2 },
    { ...v4Doc.events[1], clipTimeSeconds: 0.3 },
  ] }); // localTimeSeconds → clipTimeSeconds; os segmentos têm trecho inteiro e velocidade 1
  delete v5Doc.events.forEach((e) => delete e.localTimeSeconds);
  const upgraded = await actionRequest("/" + id, "PUT", v5Doc, { "if-match": `"${saved.revision}"` });
  assert.equal(upgraded.status, 200, await upgraded.clone().text());
  const current = await upgraded.json();
  assert.equal(current.schemaVersion, 5);
  const downgrade = await actionRequest("/" + id, "PUT", v4Doc, { "if-match": `"${current.revision}"` });
  assert.equal(downgrade.status, 422, "v5 não volta a v4");
});

// Spec 128 (schema v6): deslocamento "Ir até" ao lado de clips v5. Fixture de locais copiada para a prévia.
const gotoIds = { enter: v4.segmentIds[0], goto: "f5555555-5555-4555-8555-555555555555", work: v4.segmentIds[1], exit: v4.segmentIds[3] };
const gotoSegment = (destination, phase = "execute", previewSeconds = 3, id = gotoIds.goto) => ({ id, kind: "goto", phase, destination, previewSeconds });
function v6Draft(overrides = {}) {
  const clipSegment = (id, index, phase) => ({ id, clip: v4.clips[index], durationSeconds: v4.durations[index], playback: "once", speed: 1, phase,
    clipIn: 0, clipOut: v4.durations[index], transitionIn: { kind: "cut" } });
  return {
    schemaVersion: 6, id: uuidOf(81), name: "Buscar água", catalogGenerationId: v4.generationId,
    rig: { ...v4.rig, signature: v4.signature },
    segments: [clipSegment(gotoIds.enter, 0, "enter"), gotoSegment({ role: "delivery_target" }), clipSegment(gotoIds.work, 1, "execute"), clipSegment(gotoIds.exit, 3, "exit")],
    prop: { id: v4.propId, asset: v4.propAsset, anchor: v4.anchor, fit: v4.fit },
    events: [
      { id: v4.attachId, propInstanceId: v4.propId, type: "attach", segmentId: gotoIds.enter, clipTimeSeconds: 0.1 },
      { id: v4.detachId, propInstanceId: v4.propId, type: "detach", segmentId: gotoIds.exit, clipTimeSeconds: 0.2 },
    ],
    repeat: { mode: "once", count: null, stop: null },
    ...overrides,
  };
}
async function withLocations(present = true) {
  await writeV4Catalog();
  const target = join(previewRoot, "locations.json");
  if (present) await copyFile(join(sourceDirectory, "fixtures", "locations", "locations.json"), target);
  else await rm(target, { force: true });
}
async function putAction(document) {
  const current = await (await actionRequest("/" + document.id)).json();
  return actionRequest("/" + document.id, "PUT", document, { "if-match": '"' + current.revision + '"' });
}

test("ação v6 com deslocamento entre clips é criada, reaberta e exportada com a mesma revisão", async () => {
  await withLocations(true);
  const draft = v6Draft();
  assert.equal((await actionRequest("/validate", "POST", draft)).status, 200);
  const created = await actionRequest("", "POST", draft);
  assert.equal(created.status, 201, await created.clone().text());
  const body = await created.json();
  assert.equal(body.schemaVersion, 6);
  assert.equal(body.segments[1].kind, "goto");
  await stopService();
  await startService();
  assert.deepEqual(await (await actionRequest("/" + draft.id)).json(), body);
  assert.deepEqual(await (await actionRequest("/" + draft.id + "/export?revision=" + body.revision)).json(), body);
});

test("deslocamento recusa destino, gotos seguidos, loop, pose sem aproximação e região sem sujar a revisão", async () => {
  await withLocations(true);
  const base = v6Draft({ id: uuidOf(82) });
  const created = await createFrom(base);
  const cases = [
    [{ segments: [base.segments[0], gotoSegment({ role: "target" }, "execute", 3, "f6666666-6666-4666-8666-666666666666"), gotoSegment({ role: "target" }, "execute", 3, "f7777777-7777-4777-8777-777777777777"), base.segments[2], base.segments[3]] }, "segments[2]"],
    [{ repeat: { mode: "count", count: 2, stop: null } }, "segments[1].phase"],
    [{ segments: [base.segments[0], gotoSegment({ role: "pose" }), base.segments[2], base.segments[3]] }, "segments[1].destination"],
    [{ segments: [base.segments[0], gotoSegment({ location: "village_square" }), base.segments[2], base.segments[3]] }, "segments[1].destination.location"],
    [{ segments: [base.segments[0], gotoSegment({ location: "nao_existe" }), base.segments[2], base.segments[3]] }, "segments[1].destination.location"],
    [{ segments: [base.segments[0], gotoSegment({ role: "target" }, "execute", 40), base.segments[2], base.segments[3]] }, "segments[1].previewSeconds"],
    [{ events: [{ id: v4.attachId, propInstanceId: v4.propId, type: "attach", segmentId: gotoIds.goto, clipTimeSeconds: 0 }, base.events[1]] }, "events[0].segmentId"],
  ];
  for (const [change, field] of cases) {
    const response = await putAction({ ...base, ...change, revision: undefined });
    assert.equal(response.status, 422, field);
    assert.equal((await response.json()).field, field);
  }
  const stored = await (await actionRequest("/" + base.id)).json();
  assert.equal(stored.revision, created.revision);
  assert.equal(stored.schemaVersion, 6);
});

async function createFrom(draft) {
  const response = await actionRequest("", "POST", draft);
  assert.equal(response.status, 201, await response.clone().text());
  return response.json();
}

test("v5 sem deslocamento continua v5, deslocamento em v5 é recusado e 5→6 exige deslocamento", async () => {
  await withLocations(true);
  const clips = v6Draft().segments.filter((segment) => !segment.kind);
  const v5Plain = { ...v6Draft({ id: uuidOf(83) }), schemaVersion: 5, segments: clips, events: [], prop: null };
  const plainResponse = await actionRequest("", "POST", v5Plain);
  assert.equal(plainResponse.status, 201, await plainResponse.clone().text());
  const plain = await plainResponse.json();
  assert.equal(plain.schemaVersion, 5);
  const upgradeWithoutGoto = await putAction({ ...plain, schemaVersion: 6, revision: undefined });
  assert.equal(upgradeWithoutGoto.status, 422);
  const withGoto = v6Draft({ id: uuidOf(84), schemaVersion: 5 });
  assert.equal((await actionRequest("", "POST", withGoto)).status, 422);
});

test("GET /api/locations serve a lista exportada e responde 404 com aviso quando ela não existe", async () => {
  await withLocations(true);
  const present = await fetch(`http://127.0.0.1:${port}/api/locations`, { headers: { authorization: "Bearer test-fixture-token" } });
  assert.equal(present.status, 200);
  assert.ok((await present.json()).locations.some((location) => location.id === "pier_fishing_point"));
  await withLocations(false);
  const absent = await fetch(`http://127.0.0.1:${port}/api/locations`, { headers: { authorization: "Bearer test-fixture-token" } });
  assert.equal(absent.status, 404);
  assert.equal((await absent.json()).code, "locations_unavailable");
});

test("sem lista de locais o deslocamento por local é aceito (aviso no log) e a ação v6 não muda de revisão", async () => {
  await withLocations(false);
  const draft = v6Draft({ id: uuidOf(85), segments: [v6Draft().segments[0], gotoSegment({ location: "qualquer_coisa" }), v6Draft().segments[2], v6Draft().segments[3]] });
  const response = await actionRequest("", "POST", draft);
  assert.equal(response.status, 201, await response.clone().text());
  const body = await response.json();
  assert.equal(body.segments[1].destination.location, "qualquer_coisa");
  assert.equal(body.revision, (await (await actionRequest("/" + draft.id)).json()).revision);
});

test("v6 sem deslocamento é recusada na criação e volta à v5 quando o último deslocamento sai", async () => {
  await withLocations(true);
  const clips = v6Draft().segments.filter((segment) => !segment.kind);
  const bare = await actionRequest("", "POST", { ...v6Draft({ id: uuidOf(86), segments: clips, events: [], prop: null }) });
  assert.equal(bare.status, 422);
  assert.equal((await bare.json()).field, "schemaVersion");
  const withGoto = await createFrom(v6Draft({ id: uuidOf(87) }));
  const back = await putAction({ ...withGoto, schemaVersion: 5, segments: clips, events: [], prop: null, revision: undefined });
  assert.equal(back.status, 200, await back.clone().text());
  assert.equal((await back.json()).schemaVersion, 5);
});

const uid = (n) => "00000000-0000-4000-8000-" + String(n).padStart(12, "0");
// Spec 119 (schema v7): vários props por ação. Catálogo com osso da mão esquerda nos clips (destino de transfer).
const LEFT_ANCHOR = { semanticId: "LeftHand", nodePath: "Ivo/Rig/LeftHand" };
const PROP_A = "d1111111-1111-4111-8111-111111111111", PROP_B = "d2222222-2222-4222-8222-222222222222";
async function catalogWithLeftHand() {
  await writeV4Catalog();
  const path = join(previewRoot, "source-catalog.json");
  const catalog = JSON.parse(await readFile(path, "utf8"));
  for (const item of catalog.items.filter(entry => entry.type === "animation")) {
    item.bones = [...item.bones, { id: "left-hand", name: "Mão esquerda", semanticId: "LeftHand", nodePath: "Ivo/Rig/LeftHand" }];
  }
  await writeFile(path, JSON.stringify(catalog));
}
// Duas instâncias do mesmo prefab (mesmo asset): A na mão direita, B na esquerda; attach/detach na Execução.
const instanceA = (overrides = {}) => ({ id: PROP_A, asset: v4.propAsset, anchor: v4.anchor, fit: v4.fit, ...overrides });
const instanceB = (overrides = {}) => ({ id: PROP_B, asset: v4.propAsset, anchor: LEFT_ANCHOR, fit: v4.fit, ...overrides });
function v7Draft(overrides = {}) {
  const base = v5Draft({ id: uid(90) });
  const { prop, ...rest } = base;
  void prop;
  return {
    ...rest, schemaVersion: 7, props: [instanceA(), instanceB()],
    events: [
      { id: uid(91), propInstanceId: PROP_A, type: "attach", segmentId: v4.segmentIds[1], clipTimeSeconds: 0.2 },
      { id: uid(92), propInstanceId: PROP_A, type: "detach", segmentId: v4.segmentIds[2], clipTimeSeconds: 0.3 },
      { id: uid(93), propInstanceId: PROP_B, type: "attach", segmentId: v4.segmentIds[1], clipTimeSeconds: 0.5 },
      { id: uid(94), propInstanceId: PROP_B, type: "detach", segmentId: v4.segmentIds[2], clipTimeSeconds: 0.6 },
    ],
    ...overrides,
  };
}
const transferDraft = (overrides = {}) => v7Draft({
  id: uid(95), repeat: { mode: "once", count: null, stop: null },
  props: [instanceA(), instanceB({ anchor: v4.anchor })],
  events: [
    { id: uid(96), propInstanceId: PROP_A, type: "attach", segmentId: v4.segmentIds[1], clipTimeSeconds: 0.1 },
    { id: uid(97), propInstanceId: PROP_A, type: "transfer", segmentId: v4.segmentIds[2], clipTimeSeconds: 0.1, toAnchor: LEFT_ANCHOR, toFit: { ...v4.fit, localPosition: [0.05, 0, 0] } },
    { id: uid(98), propInstanceId: PROP_A, type: "detach", segmentId: v4.segmentIds[2], clipTimeSeconds: 0.2 },
    { id: uid(99), propInstanceId: PROP_B, type: "attach", segmentId: v4.segmentIds[2], clipTimeSeconds: 0.5 },
    { id: uid(100), propInstanceId: PROP_B, type: "detach", segmentId: v4.segmentIds[2], clipTimeSeconds: 0.7 },
  ],
  ...overrides,
});

test("v7 com duas instâncias do mesmo prefab é criada, reaberta e exportada com a mesma revisão", async () => {
  await catalogWithLeftHand();
  const draft = v7Draft();
  assert.equal((await actionRequest("/validate", "POST", draft)).status, 200);
  const created = await actionRequest("", "POST", draft);
  assert.equal(created.status, 201, await created.clone().text());
  const body = await created.json();
  assert.equal(body.schemaVersion, 7);
  assert.equal(body.prop, undefined, "v7 não grava o campo prop");
  assert.deepEqual(body.props.map(prop => prop.id), [PROP_A, PROP_B]);
  await stopService();
  await startService();
  assert.deepEqual(await (await actionRequest("/" + draft.id)).json(), body);
  assert.deepEqual(await (await actionRequest("/" + draft.id + "/export?revision=" + body.revision)).json(), body);
});

test("v7 recusa uma, quatro, IDs repetidos e a mesma mão no mesmo instante, com campo e motivo", async () => {
  await catalogWithLeftHand();
  const one = await actionRequest("", "POST", v7Draft({ id: uid(101), props: [instanceA()] }));
  assert.equal(one.status, 422);
  assert.equal((await one.json()).field, "props");
  const four = [instanceA(), instanceB(), instanceA({ id: uid(102) }), instanceA({ id: uid(103) })];
  assert.equal((await actionRequest("", "POST", v7Draft({ id: uid(104), props: four }))).status, 422);
  const repeated = await actionRequest("", "POST", v7Draft({ id: uid(105), props: [instanceA(), instanceB({ id: PROP_A })] }));
  assert.equal(repeated.status, 422);
  // B entra na mão direita enquanto A ainda está nela (A entra em ~1,0 s e sai em ~2,2 s): falha o attach de B.
  const sameHand = v7Draft({ id: uid(106), props: [instanceA(), instanceB({ anchor: v4.anchor })] });
  const refused = await actionRequest("", "POST", sameHand);
  assert.equal(refused.status, 422);
  const body = await refused.json();
  assert.match(body.error ?? body.message ?? JSON.stringify(body), /mesma mão|mesma m/);
  assert.equal(body.field, "events[2]");
});

test("v1 a v4 não aceitam o campo props; a v7 nasce ao adicionar a segunda instância à v5", async () => {
  await catalogWithLeftHand();
  const v4WithProps = { ...v4Draft({ id: uid(107) }), props: [instanceA(), instanceB()] };
  assert.equal((await actionRequest("", "POST", v4WithProps)).status, 422);
  const base = await createFrom(v5Draft({ id: uid(108), prop: instanceA(), events: v7Draft().events.filter(event => event.propInstanceId === PROP_A) }));
  const upgraded = await putAction({ ...v7Draft({ id: uid(108) }), revision: undefined, events: v7Draft().events });
  assert.equal(upgraded.status, 200, await upgraded.clone().text());
  assert.equal((await upgraded.json()).schemaVersion, 7);
  // A atual (prop de v5) precisa permanecer na v7: trocar o ID derruba a subida.
  const dropped = await putAction({ ...v7Draft({ id: uid(108) }), props: [instanceB(), instanceA({ id: uid(109) })], revision: undefined, events: [] });
  assert.equal(dropped.status, 422);
  assert.equal(base.schemaVersion, 5);
});

test("v7 volta à v5 só quando resta uma instância atual, e a v5 recusa a sua saída com duas", async () => {
  await catalogWithLeftHand();
  const created = await createFrom(v7Draft({ id: uid(110) }));
  const onlyA = await putAction({ ...created, schemaVersion: 5, props: undefined, prop: instanceA(), revision: undefined,
    events: created.events.filter(event => event.propInstanceId === PROP_A) });
  assert.equal(onlyA.status, 200, await onlyA.clone().text());
  assert.equal((await onlyA.json()).schemaVersion, 5);
  const created2 = await createFrom(v7Draft({ id: uid(111) }));
  const withoutInstance = await putAction({ ...created2, schemaVersion: 5, props: undefined, prop: instanceB({ id: uid(112) }), revision: undefined, events: [] });
  assert.equal(withoutInstance.status, 422);
});

test("transfer é recusado sem a capacidade aprovada e aceito com ela; mesma mão e destino inválido são recusados", async () => {
  await catalogWithLeftHand();
  await writeTimingCapabilities({ enabled: [] });
  const refused = await actionRequest("", "POST", transferDraft());
  assert.equal(refused.status, 422);
  const body = await refused.json();
  assert.equal(body.code, "unsupported_timing_capability");
  assert.equal(body.field, "events[1].type");
  await writeTimingCapabilities({ enabled: ["transfer"] });
  const accepted = await actionRequest("", "POST", transferDraft({ id: uid(113) }));
  assert.equal(accepted.status, 201, await accepted.clone().text());
  assert.equal((await accepted.json()).events[1].type, "transfer");
  const sameHand = transferDraft({ id: uid(114), events: transferDraft().events.map(event => event.type === "transfer" ? { ...event, toAnchor: v4.anchor } : event) });
  const sameHandResponse = await actionRequest("", "POST", sameHand);
  assert.equal(sameHandResponse.status, 422);
  assert.match(JSON.stringify(await sameHandResponse.json()), /outra mão/);
  const badBone = transferDraft({ id: uid(115), events: transferDraft().events.map(event => event.type === "transfer" ? { ...event, toAnchor: { semanticId: "LeftHand", nodePath: "Nao/Existe" } } : event) });
  const badBoneResponse = await actionRequest("", "POST", badBone);
  assert.equal(badBoneResponse.status, 422);
  assert.equal((await badBoneResponse.json()).field, "events[1].toAnchor");
  await writeTimingCapabilities({ enabled: [] });
});

test("v7 duplicada recebe IDs novos de instância e eventos, e segue válida", async () => {
  await catalogWithLeftHand();
  const created = await createFrom(v7Draft({ id: uid(116) }));
  const copy = await actionRequest("/" + created.id + "/duplicate", "POST", {});
  assert.equal(copy.status, 201, await copy.clone().text());
  const duplicate = await copy.json();
  assert.equal(duplicate.schemaVersion, 7);
  const ids = duplicate.props.map(prop => prop.id);
  assert.equal(ids.some(id => created.props.some(prop => prop.id === id)), false);
  assert.ok(duplicate.events.every(event => ids.includes(event.propInstanceId)));
});

test("v7 com deslocamento entre clips aceita as duas instâncias atravessando o trecho; sem deslocamento também vale", async () => {
  await withLocations(true);
  await catalogWithLeftHand();
  const goto = v6Draft({ id: uid(117) });
  const withGoto = { ...goto, schemaVersion: 7, prop: undefined, props: [instanceA(), instanceB()],
    events: [
      { id: uid(118), propInstanceId: PROP_A, type: "attach", segmentId: gotoIds.enter, clipTimeSeconds: 0.1 },
      { id: uid(119), propInstanceId: PROP_A, type: "detach", segmentId: gotoIds.exit, clipTimeSeconds: 0.2 },
      { id: uid(120), propInstanceId: PROP_B, type: "attach", segmentId: gotoIds.enter, clipTimeSeconds: 0.3 },
      { id: uid(121), propInstanceId: PROP_B, type: "detach", segmentId: gotoIds.exit, clipTimeSeconds: 0.4 },
    ] };
  const created = await actionRequest("", "POST", withGoto);
  assert.equal(created.status, 201, await created.clone().text());
  assert.equal((await created.json()).segments[1].kind, "goto");
  const plain = await actionRequest("", "POST", v7Draft({ id: uid(122) }));
  assert.equal(plain.status, 201);
});

test("v7 com clip de um prop e segundo prop em outra mão: template da 129 sobe a ação para v7 pela API", async () => {
  await catalogWithLeftHand();
  const catalogPath = join(previewRoot, "source-catalog.json");
  const catalog = JSON.parse(await readFile(catalogPath, "utf8"));
  catalog.items = catalog.items.filter(item => item.type !== "model");
  catalog.items.push({ id: v4.rig.guid + ":" + v4.rig.localFileId, type: "model", status: "ready", guid: v4.rig.guid,
    localFileId: v4.rig.localFileId, sourceAsset: v4.rig, name: "Ivo", handScale: 100, leftHandScale: 100 });
  await writeFile(catalogPath, JSON.stringify(catalog));
  const templatesDir = join(dataRoot, "templates");
  await mkdir(templatesDir, { recursive: true });
  const templateId = "7e119e00-0000-4000-8000-000000000119", templateRevision = "7e119e00-0000-4000-8000-000000000120";
  await writeFile(join(templatesDir, "Mao_esquerda_119.tooluse"), JSON.stringify({
    schemaVersion: 1, kind: "freyja.tooluse", id: templateId, name: "Balde esquerda", revision: templateRevision,
    animation: { guid: v4.clips[1].guid, localFileId: v4.clips[1].localFileId, name: "Clip 1" },
    prop: { guid: v4.propAsset.guid, localFileId: v4.propAsset.localFileId, name: "Balde", preparedScaleFactor: 1 },
    hand: "LeftHand", localPosition: [0.5, 0.2, -0.1], localRotation: [0, 0, 0, 1], localScale: [1, 1, 1], localPivot: [0, 0, 0.1],
  }));
  const id = uid(123);
  const base = await createFrom(v5Draft({ id, prop: instanceA(), events: v5Draft().events.map(event => ({ ...event, propInstanceId: PROP_A })) }));
  const added = await actionRequest(`/${id}/templates`, "POST", { template: "Mao_esquerda_119.tooluse", mode: "clip-prop", phase: "execute" },
    { "if-match": `"${base.revision}"` });
  assert.equal(added.status, 200, await added.clone().text());
  const next = await added.json();
  assert.equal(next.schemaVersion, 7);
  assert.equal(next.props.length, 2);
  assert.equal(next.props[1].anchor.semanticId, "LeftHand");
  assert.deepEqual(next.props[1].source, { kind: "tooluse", templateId, revision: templateRevision });
  assert.equal(next.props[0].id, PROP_A, "a instância atual mantém o ID");
  await rm(join(templatesDir, "Mao_esquerda_119.tooluse"), { force: true });
});

// Spec 132 (T004): /api/interaction-profiles segue o padrão das ações (credencial, If-Match, 412, 409, 428).
const interactionGuid = "0123456789abcdef0123456789abcdef";
// Revisão da ação = token texto publicado (hash), não inteiro.
const actionToken = "a".repeat(64);
const interactionUrl = (path = "") => `http://127.0.0.1:${port}/api/interaction-profiles${path}`;
async function interactionRequest(path = "", method = "GET", body, headers = {}) {
  return fetch(interactionUrl(path), { method,
    headers: { authorization: "Bearer test-fixture-token", "content-type": "application/json", ...headers },
    ...(body === undefined ? {} : { body: JSON.stringify(body) }) });
}
function interactionProfile(id = "banco-leste", overrides = {}) {
  return {
    id, name: "Banco da praça leste",
    object: { prefabGuid: interactionGuid, fileId: "100100000", displayPath: "Assets/_Project/Props/Bench.prefab", scale: [1, 1, 1] },
    slots: [{ slotId: "sentar-leste", activityIds: ["sit"], action: { id: "acao-sentar", revision: actionToken },
      approach: { position: [0, 0, -1], rotation: [0, 0, 0, 1] }, use: { position: [0, 0, 0], rotation: [0, 0, 0, 1] } }],
    ...overrides,
  };
}
// Catálogo exportado pelo Unity (preview): sem ele só a forma é validada; com ele, referências e capability.
async function writeInteractionCatalog(actions = { "acao-sentar": { revision: actionToken, capability: "sit" } }) {
  await writeFile(join(previewRoot, "interaction-catalog.json"),
    JSON.stringify({ prefabGuids: [interactionGuid], actions, activityCapabilities: { sit: "sit" } }));
}
const interactionApplicationsFile = () => join(previewRoot, "interaction-applications.json");
const interactionProfileFile = (id) => join(dataRoot, "Studio", "InteractionProfiles", id + ".json");

test("catálogo de interação: leitura com credencial, 403 sem ela, 404 quando ausente; página /interacao servida", async () => {
  await writeInteractionCatalog();
  const url = `http://127.0.0.1:${port}/api/interaction-catalog`;
  const ok = await fetch(url, { headers: { authorization: "Bearer test-fixture-token" } });
  assert.equal(ok.status, 200);
  assert.deepEqual((await ok.json()).prefabGuids, [interactionGuid]);
  assert.equal((await fetch(url)).status, 403);
  await rm(join(previewRoot, "interaction-catalog.json"), { force: true });
  const missing = await fetch(url, { headers: { authorization: "Bearer test-fixture-token" } });
  assert.equal(missing.status, 404);
  assert.equal((await missing.json()).code, "catalog_missing");
  const page = await fetch(`http://127.0.0.1:${port}/interacao`);
  assert.equal(page.status, 200);
  assert.match(await page.text(), /Pontos de interação/);
});

// Spec 152 (T004): GET do catálogo traz name das ações salvas e unpublished; ação ilegível não derruba o endpoint;
// o catálogo cru e a validação de perfil seguem sem name/unpublished.
const catalogoId = (n) => `00000000-0000-4000-8000-0000000002${String(n).padStart(2, "0")}`;
const saveCatalogAction = async (n, name) => {
  const created = await actionRequest("", "POST", v4Draft({ id: catalogoId(n), name }));
  assert.equal(created.status, 201, await created.clone().text());
  return created.json();
};
test("catálogo de interação traz nome das ações e lista as salvas não publicadas; ação ilegível é tolerada", async () => {
  await writeV4Catalog();
  const published = await saveCatalogAction(90, "Sentar no banco");
  const unpublishedLate = await saveCatalogAction(91, "Buscar Água");
  const unpublishedEarly = await saveCatalogAction(92, "Acender lampião");
  await writeFile(join(actionsDirectory(), catalogoId(93) + ".json"), "{ não é json");
  await writeFile(join(actionsDirectory(), catalogoId(94) + ".json"), "{ não é json");
  const catalogActions = {
    [published.id]: { revision: actionToken, capability: "sit" },
    [catalogoId(95)]: { revision: actionToken, capability: null },
    [catalogoId(93)]: { revision: actionToken, capability: "sit" },
  };
  await writeInteractionCatalog(catalogActions);
  const url = `http://127.0.0.1:${port}/api/interaction-catalog`;
  const response = await fetch(url, { headers: { authorization: "Bearer test-fixture-token" } });
  assert.equal(response.status, 200);
  const body = await response.json();
  assert.equal(body.actions[published.id].name, "Sentar no banco");
  assert.equal(body.actions[published.id].capability, "sit");
  assert.deepEqual(body.actions[catalogoId(95)], { revision: actionToken, capability: null }, "sem documento: só id/revisão/capability");
  assert.deepEqual(body.actions[catalogoId(93)], { revision: actionToken, capability: "sit" }, "ilegível: segue sem nome");
  assert.deepEqual(body.prefabGuids, [interactionGuid]);
  const listed = body.unpublished.filter((item) => [unpublishedLate.id, unpublishedEarly.id, published.id, catalogoId(94)].includes(item.id));
  assert.deepEqual(listed, [{ id: unpublishedEarly.id, name: "Acender lampião" }, { id: unpublishedLate.id, name: "Buscar Água" }], "não publicadas por nome, sem a publicada nem a ilegível");
  assert.ok(!body.unpublished.some((item) => item.id === catalogoId(93)), "ação ilegível fora da lista de não publicadas");
  const raw = JSON.parse(await readFile(join(previewRoot, "interaction-catalog.json"), "utf8"));
  assert.equal(raw.actions[published.id].name, undefined, "catálogo cru sem name");
  assert.equal(raw.unpublished, undefined, "catálogo cru sem unpublished");
  // Validação de perfil lê o catálogo cru: a ação com id e revisão válidos entra sem name.
  const slots = interactionProfile().slots.map((slot) => ({ ...slot, action: { id: published.id, revision: actionToken } }));
  const created = await interactionRequest("", "POST", interactionProfile("banco-com-nome", { slots }));
  assert.equal(created.status, 201, await created.clone().text());
  const stored = await (await interactionRequest("/banco-com-nome")).json();
  assert.deepEqual(stored.slots[0].action, { id: published.id, revision: actionToken }, "perfil guarda só id e revisão");
  await rm(join(previewRoot, "interaction-catalog.json"), { force: true });
  await rm(join(actionsDirectory(), catalogoId(93) + ".json"), { force: true });
  await rm(join(actionsDirectory(), catalogoId(94) + ".json"), { force: true });
});

test("perfil de interação: criar, reabrir e exportar mantém referências, slotId, pontos e revisão", async () => {
  await writeInteractionCatalog();
  await rm(interactionApplicationsFile(), { force: true });
  const created = await interactionRequest("", "POST", interactionProfile("banco-criar"));
  assert.equal(created.status, 201, await created.clone().text());
  assert.equal(created.headers.get("ETag"), '"1"');
  const doc = await created.json();
  assert.equal(doc.revision, 1);
  assert.equal(doc.schemaVersion, 1);

  const reopened = await interactionRequest("/banco-criar");
  assert.equal(reopened.status, 200);
  assert.equal(reopened.headers.get("ETag"), '"1"');
  const stored = await reopened.json();
  assert.deepEqual(stored.object, interactionProfile().object);
  assert.deepEqual(stored.slots, interactionProfile().slots);
  assert.equal(stored.slots[0].slotId, "sentar-leste");
  assert.deepEqual(stored.slots[0].action, { id: "acao-sentar", revision: actionToken });

  const listed = await (await interactionRequest("")).json();
  assert.ok(listed.items.some((item) => item.id === "banco-criar" && item.revision === 1 && item.slotCount === 1));
  assert.deepEqual(listed.storage, { persistent: null }, "spec 153: fora do Docker não há exigência de persistência");

  const exported = await interactionRequest("/banco-criar/export");
  assert.equal(exported.status, 200);
  const body = await exported.json();
  assert.equal(body.referential, "unity-left-handed-z-forward");
  assert.equal(body.revision, 1);
  assert.deepEqual(body.profile.slots, stored.slots);
  assert.deepEqual(body.threePreview.slots[0].approach.position, [0, 0, -1], "z alterado no preview (espelho em X mantém Z)");
  assert.equal((await interactionRequest("/banco-criar/export?revision=9")).status, 409, "revisão pedida diferente");
});

test("perfil de interação: inválido devolve diagnóstico por campo e não grava nada", async () => {
  await writeInteractionCatalog();
  const broken = interactionProfile("banco-invalido", {
    name: "",
    object: { prefabGuid: interactionGuid, fileId: "100100000", displayPath: "Assets/Bench.prefab", scale: [1, 2, 1] },
  });
  broken.slots[0].approach.rotation = [0, 0, 0, 2];
  broken.slots[0].activityIds = ["tocar-flauta"];

  const validated = await interactionRequest("/validate", "POST", broken);
  assert.equal(validated.status, 422);
  const diagnostic = await validated.json();
  assert.equal(diagnostic.valid, false);
  const byPath = Object.fromEntries(diagnostic.errors.map((error) => [error.path, error.code]));
  assert.equal(byPath["name"], "invalid_name");
  assert.equal(byPath["object.scale"], "scale_unsupported");
  assert.equal(byPath["slots[0].approach.rotation"], "quaternion_not_normalized");
  assert.equal(byPath["slots[0].activityIds[0]"], "reference_missing");

  const refused = await interactionRequest("", "POST", broken);
  assert.equal(refused.status, 422);
  assert.ok((await refused.json()).errors.length >= 4);
  assert.equal((await interactionRequest("/banco-invalido")).status, 404, "nada gravado");
  assert.equal(await readFile(interactionProfileFile("banco-invalido"), "utf8").catch(() => null), null);

  const valid = await interactionRequest("/validate", "POST", interactionProfile("banco-valido-so-teste"));
  assert.equal(valid.status, 200);
  assert.equal((await interactionRequest("/banco-valido-so-teste")).status, 404, "validar não grava");
});

test("perfil de interação: referência a ação ou capability fora do catálogo é recusada", async () => {
  await writeInteractionCatalog({ "acao-sentar": { revision: "b".repeat(64), capability: "sit" } });
  const stale = await interactionRequest("/validate", "POST", interactionProfile("banco-ref"));
  assert.equal(stale.status, 422);
  assert.equal((await stale.json()).errors[0].code, "reference_stale");
  await writeInteractionCatalog({});
  const missing = await interactionRequest("", "POST", interactionProfile("banco-ref"));
  assert.equal(missing.status, 422);
  assert.equal((await missing.json()).errors.find((error) => error.path === "slots[0].action.id").code, "reference_missing");
  await writeInteractionCatalog();
});

test("perfil de interação: atualização exige If-Match, recusa revisão obsoleta e mantém o primeiro intacto", async () => {
  await writeInteractionCatalog();
  const created = await interactionRequest("", "POST", interactionProfile("banco-revisao"));
  assert.equal(created.status, 201);
  const update = (name, headers) => interactionRequest("/banco-revisao", "PUT", { ...interactionProfile("banco-revisao"), name }, headers);

  assert.equal((await update("Sem header")).status, 428, "sem If-Match");
  assert.equal((await update("Formato ruim", { "If-Match": "abc" })).status, 400);

  const [first, second] = await Promise.all([
    update("Primeira gravação", { "If-Match": '"1"' }),
    update("Segunda gravação", { "If-Match": '"1"' }),
  ]);
  assert.deepEqual([first.status, second.status].sort(), [200, 412]);
  const conflict = first.status === 412 ? first : second;
  const winner = first.status === 200 ? first : second;
  const conflictBody = await conflict.json();
  assert.equal(conflictBody.currentRevision, 2);
  assert.equal(conflictBody.field, "If-Match");
  assert.equal(conflict.headers.get("ETag"), '"2"');
  // 412 traz o perfil atual do servidor (paridade com /api/actions): o cliente reconcilia sem reler.
  assert.equal(conflictBody.document.id, "banco-revisao");
  assert.equal(conflictBody.document.revision, 2);
  assert.equal(conflictBody.document.name, (await winner.json()).name);

  const stored = await (await interactionRequest("/banco-revisao")).json();
  assert.equal(stored.revision, 2);
  assert.equal(stored.name, conflictBody.document.name, "a primeira gravação permanece intacta");
  const stale = await update("Com revisão antiga", { "If-Match": '"1"' });
  assert.equal(stale.status, 412);
  assert.deepEqual((await stale.json()).document, stored, "documento de conflito é o perfil atual gravado");
  assert.equal((await update("Com revisão atual", { "If-Match": '"2"' })).status, 200);
});

test("perfil de interação: exclusão é bloqueada por dependências com lista e só sai com If-Match atual", async () => {
  await writeInteractionCatalog();
  await writeFile(interactionApplicationsFile(), JSON.stringify([{ profileId: "banco-usado", scene: "Ilha_Principal" }]));
  assert.equal((await interactionRequest("", "POST", interactionProfile("banco-usado"))).status, 201);
  const remove = (headers) => interactionRequest("/banco-usado", "DELETE", undefined, headers);

  assert.equal((await remove()).status, 428, "exclusão sem If-Match");
  assert.equal((await remove({ "If-Match": '"9"' })).status, 412, "revisão antiga");
  const blocked = await remove({ "If-Match": '"1"' });
  assert.equal(blocked.status, 409);
  const blockedBody = await blocked.json();
  assert.equal(blockedBody.dependencies.length, 1);
  assert.equal(blockedBody.dependencies[0].scene, "Ilha_Principal");
  assert.equal((await interactionRequest("/banco-usado")).status, 200, "continua existindo");

  await rm(interactionApplicationsFile(), { force: true });
  assert.equal((await remove({ "If-Match": '"1"' })).status, 503, "sem lista de aplicações a exclusão é recusada");
  await writeFile(interactionApplicationsFile(), "[]");
  assert.equal((await remove({ "If-Match": '"1"' })).status, 200);
  assert.equal((await interactionRequest("/banco-usado")).status, 404);
  assert.equal((await remove({ "If-Match": '"1"' })).status, 404);
  await rm(interactionApplicationsFile(), { force: true });
});

test("perfil de interação: exige credencial, id válido e operação conhecida", async () => {
  const anonymous = await fetch(interactionUrl(""));
  assert.equal(anonymous.status, 403);
  assert.equal((await interactionRequest("/ID%20Ruim")).status, 400);
  assert.equal((await interactionRequest("/banco-nao-existe")).status, 404);
  assert.equal((await interactionRequest("/banco-nao-existe/outra", "GET")).status, 404);
});

// Spec 132 (T009): pedido de aplicação pela ponte. O Unity responde por arquivo; sem resposta o pedido fica pendente.
const applyRequestFile = () => join(bridgeRoot, "interaction-apply-request.json");
const applyResponseFile = () => join(bridgeRoot, "interaction-apply-response.json");
const applyPrefab = "Assets/_Project/Prefabs/SmartObjects085/BenchProvisional.prefab";
const applyHash = "a".repeat(64);
async function clearApplyBridge() {
  await rm(applyRequestFile(), { force: true });
  await rm(applyResponseFile(), { force: true });
}
async function createApplyProfile(id) {
  await writeInteractionCatalog();
  const created = await interactionRequest("", "POST", interactionProfile(id));
  assert.equal(created.status, 201);
}
const applyRequest = (id, headers, body) => interactionRequest(`/${id}/apply-request`, "POST", body, headers);

test("pedido de aplicação: prévia fica pendente com revisão, um por vez, e não altera o perfil", async () => {
  await clearApplyBridge();
  await createApplyProfile("banco-pedido");
  const body = { dryRun: true, destinationPath: applyPrefab };
  assert.equal((await applyRequest("banco-pedido", {}, body)).status, 428, "If-Match obrigatório");
  const first = await applyRequest("banco-pedido", { "If-Match": '"1"' }, body);
  assert.equal(first.status, 202, await first.clone().text());
  const accepted = await first.json();
  assert.equal(accepted.status, "pending");
  assert.equal(accepted.revision, 1);

  const stored = JSON.parse(await readFile(applyRequestFile(), "utf8"));
  assert.equal(stored.requestId, accepted.requestId);
  assert.equal(stored.profile.id, "banco-pedido", "o documento do perfil segue no pedido");
  assert.equal(stored.revision, 1);
  assert.equal(stored.dryRun, true);
  assert.equal("expectedDestinationHash" in stored, false, "prévia não leva hash");

  // Unity fechado: nenhuma resposta, o estado continua pendente e o segundo pedido é recusado.
  const pending = await (await interactionRequest("/banco-pedido/apply-request")).json();
  assert.equal(pending.status, "pending");
  assert.equal(pending.requestId, accepted.requestId);
  const second = await applyRequest("banco-pedido", { "If-Match": '"1"' }, body);
  assert.equal(second.status, 409);
  assert.equal((await second.json()).code, "apply_pending");
  assert.equal((await interactionRequest("/banco-pedido")).headers.get("ETag"), '"1"', "perfil intacto");
  await clearApplyBridge();
});

test("pedido de aplicação: resposta do Unity aparece no GET e libera a aplicação com hash", async () => {
  await clearApplyBridge();
  await createApplyProfile("banco-resposta");
  const accepted = await (await applyRequest("banco-resposta", { "If-Match": '"1"' }, { dryRun: true, destinationPath: applyPrefab })).json();
  // Simula o Unity: grava a resposta, depois consome (apaga) o pedido.
  await mkdir(bridgeRoot, { recursive: true });
  await writeFile(applyResponseFile(), JSON.stringify({ requestId: accepted.requestId, profileId: "banco-resposta", revision: 1,
    dryRun: true, status: "update", reason: "projection_changed", diff: "Slot sentar-leste: create", errors: [], destinationHash: applyHash }));
  await rm(applyRequestFile(), { force: true });

  const result = await (await interactionRequest("/banco-resposta/apply-request")).json();
  assert.equal(result.status, "update");
  assert.equal(result.requestId, accepted.requestId);
  assert.equal(result.destinationHash, applyHash);

  const apply = await applyRequest("banco-resposta", { "If-Match": '"1"' }, { dryRun: false, destinationPath: applyPrefab, expectedDestinationHash: applyHash });
  assert.equal(apply.status, 202, await apply.clone().text());
  const stored = JSON.parse(await readFile(applyRequestFile(), "utf8"));
  assert.equal(stored.dryRun, false);
  assert.equal(stored.expectedDestinationHash, applyHash);
  await clearApplyBridge();
});

test("pedido de aplicação: destino, campos, hash e revisão são conferidos antes de gravar", async () => {
  await clearApplyBridge();
  await createApplyProfile("banco-validacao");
  const headers = { "If-Match": '"1"' };
  const bad = await applyRequest("banco-validacao", headers, { dryRun: "sim", destinationPath: "../fora.prefab", extra: 1 });
  assert.equal(bad.status, 422);
  const codes = Object.fromEntries((await bad.json()).errors.map((error) => [error.path, error.code]));
  assert.equal(codes.dryRun, "invalid_dry_run");
  assert.equal(codes.destinationPath, "invalid_destination");
  assert.equal(codes.extra, "unknown_field");
  assert.equal(await readFile(applyRequestFile(), "utf8").catch(() => null), null, "nada gravado");

  const noHash = await applyRequest("banco-validacao", headers, { dryRun: false, destinationPath: applyPrefab });
  assert.equal(noHash.status, 422);
  assert.equal((await noHash.json()).errors[0].code, "hash_required");

  const stale = await applyRequest("banco-validacao", { "If-Match": '"9"' }, { dryRun: true, destinationPath: applyPrefab });
  assert.equal(stale.status, 412);
  assert.equal((await stale.json()).currentRevision, 1);
  assert.equal((await interactionRequest("/banco-validacao/apply-request")).status, 404, "sem pedido nem resultado");
  assert.equal((await applyRequest("banco-inexistente", headers, { dryRun: true, destinationPath: applyPrefab })).status, 404);
});

test("pedido de aplicação: exige credencial do serviço", async () => {
  const anonymous = await fetch(interactionUrl("/banco-validacao/apply-request"), { method: "POST",
    headers: { "content-type": "application/json", "If-Match": '"1"' }, body: "{}" });
  assert.equal(anonymous.status, 403);
});
