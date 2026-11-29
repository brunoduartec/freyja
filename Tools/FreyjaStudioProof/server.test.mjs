import assert from "node:assert/strict";
import { spawn } from "node:child_process";
import { createHash } from "node:crypto";
import { copyFile, mkdir, mkdtemp, readFile, rm, writeFile } from "node:fs/promises";
import { createServer as createTcpServer } from "node:net";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { after, before, test } from "node:test";
import { deflateSync } from "node:zlib";

const sourceDirectory = dirname(fileURLToPath(import.meta.url));
let fixtureRoot;
let previewRoot;
let dataRoot;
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

async function allocatePort() {
  const server = createTcpServer();
  await new Promise((resolve) => server.listen(0, "127.0.0.1", resolve));
  const address = server.address();
  await new Promise((resolve, reject) => server.close((error) => error ? reject(error) : resolve()));
  return address.port;
}

async function startService() {
  serviceOutput = "";
  service = spawn(process.execPath, [join(fixtureRoot, "server.mjs")], {
    cwd: fixtureRoot,
    env: { ...process.env, PORT: String(port) },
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
    headers: { "Content-Type": "application/json", ...etagHeaders },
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

async function requestCapture(document, manifest, png = makePng(320, 320), overrides = {}) {
  return fetch(`http://127.0.0.1:${port}/api/captures`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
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
  await mkdir(previewRoot, { recursive: true });
  await mkdir(dataRoot, { recursive: true });
  await copyFile(join(sourceDirectory, "server.mjs"), join(fixtureRoot, "server.mjs"));
  await writeManifest();
  port = await allocatePort();
  await startService();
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
