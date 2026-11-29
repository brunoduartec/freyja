import assert from "node:assert/strict";
import { spawn } from "node:child_process";
import { createHash } from "node:crypto";
import { copyFile, mkdir, mkdtemp, readFile, rm, writeFile } from "node:fs/promises";
import { createServer as createTcpServer } from "node:net";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { after, before, test } from "node:test";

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
    clips: [{ id: "clip-id", name: "Test clip", sourceAsset: asset("bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "1002"), exportedName: "Test clip" }],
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
