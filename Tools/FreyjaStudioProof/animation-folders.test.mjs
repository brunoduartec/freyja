// Pastas de animação e lote de preparação no servidor real (spec 130, T006), com um Unity simulado pela ponte.
import assert from "node:assert/strict";
import { spawn } from "node:child_process";
import { copyFile, mkdir, mkdtemp, readFile, rm, writeFile } from "node:fs/promises";
import { createServer } from "node:net";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { after, before, test } from "node:test";

const sourceDirectory = dirname(fileURLToPath(import.meta.url));
const TOKEN = "folders-test-token";
const KNOWN = "Assets/ThirdParty/Kevin Iglesias/Human Basic Motions FREE";
const TOOLS = "Assets/_Project/Art/Animations/Tools";
let workspace;
let bridge;
let service;
let port;
let output = "";
let fixture;
let unity = null;

const base = () => `http://127.0.0.1:${port}`;
const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
const authHeaders = { Authorization: "Bearer " + TOKEN, "Content-Type": "application/json" };
const readBridge = (name) => readFile(join(bridge, name), "utf8").then((text) => JSON.parse(text), () => null);

function freePort() {
  return new Promise((resolve, reject) => {
    const probe = createServer();
    probe.once("error", reject);
    probe.listen(0, "127.0.0.1", () => { const { port: value } = probe.address(); probe.close(() => resolve(value)); });
  });
}

/**
 * Unity simulado: responde cada pedido de pastas com `respond(request)`, ou acompanha um lote
 * escrevendo `progress(request)` no arquivo de resposta. Sem `respond`, fica silencioso (Unity fechado).
 */
function fakeUnity({ folders = null, batch = null } = {}) {
  const seen = [];
  let stopped = false;
  const loop = (async () => {
    while (!stopped) {
      const request = await readBridge("animation-folders-request.json");
      if (folders && request && !seen.includes(request.requestId)) {
        seen.push(request.requestId);
        await writeFile(join(bridge, "animation-folders-response.json"), JSON.stringify(folders(request)));
      }
      const batchRequest = await readBridge("animation-prepare-batch-request.json");
      if (batch && batchRequest && !seen.includes(batchRequest.requestId)) {
        seen.push(batchRequest.requestId);
        for (const step of batch(batchRequest)) {
          await sleep(step.delayMs ?? 30);
          if (stopped) break;
          await writeFile(join(bridge, "animation-prepare-batch-response.json"), JSON.stringify(step.response));
        }
      }
      await sleep(15);
    }
  })();
  return { seen, stop: async () => { stopped = true; await loop; } };
}

before(async () => {
  workspace = await mkdtemp(join(tmpdir(), "animation-folders-"));
  bridge = join(workspace, "bridge");
  await mkdir(join(workspace, "previews"), { recursive: true });
  await mkdir(bridge, { recursive: true });
  await copyFile(join(sourceDirectory, "fixtures/animations/source-catalog.json"), join(workspace, "previews/source-catalog.json"));
  fixture = JSON.parse(await readFile(join(sourceDirectory, "fixtures/animations/source-catalog.json"), "utf8"));
  port = await freePort();
  service = spawn(process.execPath, [join(sourceDirectory, "server.mjs")], {
    cwd: sourceDirectory,
    env: { ...process.env, PORT: String(port), STUDIO_BIND: "127.0.0.1", STUDIO_WORKSPACE: workspace, STUDIO_BRIDGE_ROOT: bridge,
      STUDIO_FOLDER_TIMEOUT_MS: "500", STUDIO_BATCH_STALE_MS: "400", STUDIO_AGENT_TOKEN: TOKEN },
    stdio: ["ignore", "pipe", "pipe"],
  });
  service.stdout.on("data", (chunk) => { output += chunk; });
  service.stderr.on("data", (chunk) => { output += chunk; });
  for (let attempt = 0; attempt < 60; attempt += 1) {
    if (service.exitCode !== null) throw new Error("Servidor saiu ao iniciar: " + output);
    try { if ((await fetch(`${base()}/api/authoring-status`)).ok) return; } catch { /* aguardando */ }
    await sleep(100);
  }
  throw new Error("Servidor não respondeu: " + output);
});

after(async () => {
  await unity?.stop();
  service?.kill();
  if (workspace) await rm(workspace, { recursive: true, force: true });
});

const unityFolders = (request) => ({
  requestId: request.requestId, status: "ok", diagnostic: "", observedAtUtc: "2026-12-02T12:00:00Z",
  animationFolders: (request.animationFolders ?? [
    { path: TOOLS, enabled: true, label: "Projeto · Tools" },
    { path: KNOWN, enabled: false, label: "Kevin Iglesias · Basic Motions" },
  ]).map((folder) => ({ ...folder, guid: folder.path.length.toString(16).padStart(32, "0"), diagnostic: folder.path === KNOWN ? "Pasta não encontrada." : "" })),
  suggestions: [{ path: "Assets/Kevin Iglesias/Human Animations", label: "Kevin Iglesias · Human Animations · Fishing", fbxCount: 9 }],
});

test("GET sem Unity devolve a última lista em cache com aviso e as sugestões conhecidas", async () => {
  const response = await fetch(`${base()}/api/source-folders`);
  assert.equal(response.status, 200);
  const body = await response.json();
  assert.equal(body.stale, true);
  assert.equal(body.source, "cache");
  assert.match(body.warning, /Unity fechado/);
  assert.equal(body.animationFolders[0].path, TOOLS, "padrão sem arquivo: só a pasta de Tools");
  assert.deepEqual(body.knownSuggestions.map((item) => item.path), [KNOWN, "Assets/Kevin Iglesias/Human Animations"]);
  assert.equal(await readBridge("animation-folders-request.json"), null, "o pedido sem resposta é retirado da ponte");
});

test("GET com Unity lê as pastas sem alterar a configuração e grava o cache", async () => {
  unity = fakeUnity({ folders: unityFolders });
  const response = await fetch(`${base()}/api/source-folders`);
  const body = await response.json();
  assert.equal(body.source, "unity");
  assert.equal(body.stale, false);
  assert.equal(body.animationFolders.length, 2);
  assert.equal(body.animationFolders[1].diagnostic, "Pasta não encontrada.", "diagnóstico por pasta chega à API");
  assert.equal(body.suggestions[0].fbxCount, 9);
  assert.equal(unity.seen.length, 1, "um pedido de leitura passou pela ponte");
  const sent = await readBridge("animation-folders-request.json");
  assert.equal(sent.query, true, "leitura não substitui a lista");
  assert.equal(sent.animationFolders, undefined);
  await unity.stop();
  unity = null;
  const offline = await (await fetch(`${base()}/api/source-folders`)).json();
  assert.equal(offline.source, "cache");
  assert.equal(offline.animationFolders.length, 2, "a última lista do Unity fica em cache");
});

test("PUT envia a lista completa ao Unity e devolve a lista aplicada", async () => {
  unity = fakeUnity({ folders: unityFolders });
  const payload = [{ path: TOOLS, enabled: true, label: "Projeto · Tools" }, { path: KNOWN, enabled: true, label: "Kevin Iglesias · Basic Motions" }];
  const response = await fetch(`${base()}/api/source-folders/animations`, { method: "PUT", headers: authHeaders, body: JSON.stringify({ animationFolders: payload }) });
  assert.equal(response.status, 200, await response.clone().text());
  const body = await response.json();
  assert.equal(body.source, "unity");
  assert.deepEqual(body.animationFolders.map((folder) => folder.enabled), [true, true]);
  await unity.stop();
  unity = null;
});

test("PUT aceita só lista de pastas dentro de Assets; caminho amplo, relativo ou repetido é recusado", async () => {
  const send = (animationFolders) => fetch(`${base()}/api/source-folders/animations`, { method: "PUT", headers: authHeaders, body: JSON.stringify({ animationFolders }) });
  const broad = await send([{ path: "Assets", enabled: true, label: "Tudo" }]);
  assert.equal(broad.status, 422);
  assert.equal((await broad.json()).code, "invalid_path");
  const traversal = await send([{ path: "Assets/../Packages/x", enabled: true }]);
  assert.equal(traversal.status, 422);
  const outside = await send([{ path: "Packages/x", enabled: true }]);
  assert.equal(outside.status, 422);
  const repeated = await send([{ path: TOOLS, enabled: true }, { path: TOOLS + "/", enabled: false }]);
  assert.equal(repeated.status, 422);
  assert.equal((await repeated.json()).code, "duplicate");
  const notList = await fetch(`${base()}/api/source-folders/animations`, { method: "PUT", headers: authHeaders, body: JSON.stringify({ animationFolders: "x" }) });
  assert.equal(notList.status, 400);
  const tooMany = await send(Array.from({ length: 21 }, (_, index) => ({ path: `Assets/Pacote${index}`, enabled: true })));
  assert.equal(tooMany.status, 400);
});

test("PUT sem credencial de autoria é recusado antes de tocar na ponte", async () => {
  const before = await readBridge("animation-folders-request.json");
  const response = await fetch(`${base()}/api/source-folders/animations`, { method: "PUT", headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ animationFolders: [] }) });
  assert.equal(response.status, 403);
  assert.deepEqual(await readBridge("animation-folders-request.json"), before, "nenhum pedido novo chegou à ponte");
});

test("Unity recusa a troca: 422 com diagnóstico e a lista anterior", async () => {
  unity = fakeUnity({ folders: (request) => ({ requestId: request.requestId, status: "refused", diagnostic: "Pasta bloqueada no Unity.", observedAtUtc: "2026-12-02T12:01:00Z" }) });
  try {
    const response = await fetch(`${base()}/api/source-folders/animations`, { method: "PUT", headers: authHeaders,
      body: JSON.stringify({ animationFolders: [{ path: "Assets/Outra", enabled: true }] }) });
    assert.equal(response.status, 422);
    const body = await response.json();
    assert.equal(body.code, "refused");
    assert.match(body.error, /bloqueada/);
    assert.ok(Array.isArray(body.animationFolders));
  } finally {
    await unity.stop();
    unity = null;
  }
});

test("PUT sem Unity: 503 claro e a ponte fica livre para o próximo pedido", async () => {
  const response = await fetch(`${base()}/api/source-folders/animations`, { method: "PUT", headers: authHeaders,
    body: JSON.stringify({ animationFolders: [{ path: TOOLS, enabled: true }] }) });
  assert.equal(response.status, 503);
  assert.equal((await response.json()).code, "unity_unavailable");
  assert.equal(await readBridge("animation-folders-request.json"), null, "o pedido sem resposta é retirado da ponte");
});

const batchIds = () => {
  const animations = fixture.items.filter((item) => item.type === "animation");
  return {
    ready: animations.find((item) => item.state === "ready").id,
    notPrepared: animations.filter((item) => item.state === "not-prepared").slice(0, 3).map((item) => item.id),
    incompatible: animations.find((item) => item.state === "incompatible").id,
  };
};

test("lote: ids inválidos, prontos e incompatíveis são tratados antes da ponte", async () => {
  const ids = batchIds();
  const post = (body) => fetch(`${base()}/api/animations/prepare`, { method: "POST", headers: authHeaders, body: JSON.stringify(body) });
  assert.equal((await post({ ids: [] })).status, 400);
  assert.equal((await post({ ids: ["nao-e-id"] })).status, 400);
  assert.equal((await post({ ids: [ids.notPrepared[0], ids.notPrepared[0]] })).status, 400);
  assert.equal((await post({ ids: ["f".repeat(32) + ":999"] })).status, 404);
  const incompatible = await post({ ids: [ids.incompatible] });
  assert.equal(incompatible.status, 422);
  assert.match((await incompatible.json()).error, /não pode ser preparada/);
  const onlyReady = await post({ ids: [ids.ready] });
  assert.equal(onlyReady.status, 409);
  assert.equal(await readBridge("animation-prepare-batch-request.json"), null);
});

test("lote: progresso, pedido único por vez e cancelamento", async () => {
  const ids = batchIds();
  unity = fakeUnity({
    batch: (request) => [
      { delayMs: 150, response: { requestId: request.requestId, status: "running", total: request.ids.length, done: 1, failed: [], updatedAtUtc: new Date().toISOString() } },
    ],
  });
  const started = await fetch(`${base()}/api/animations/prepare`, { method: "POST", headers: authHeaders,
    body: JSON.stringify({ ids: [ids.ready, ...ids.notPrepared] }) });
  assert.equal(started.status, 202, await started.clone().text());
  const accepted = await started.json();
  assert.equal(accepted.total, ids.notPrepared.length);
  assert.deepEqual(accepted.skipped, [{ id: ids.ready, reason: "já preparada" }]);
  const sent = await readBridge("animation-prepare-batch-request.json");
  assert.deepEqual(sent.ids, ids.notPrepared, "só o que precisa de preparação vai para o Unity");

  const second = await fetch(`${base()}/api/animations/prepare`, { method: "POST", headers: authHeaders, body: JSON.stringify({ ids: [ids.notPrepared[0]] }) });
  assert.equal(second.status, 409, "um lote por vez");

  const progress = await fetch(`${base()}/api/animations/prepare/${accepted.requestId}`);
  assert.equal(progress.status, 200);
  assert.equal((await progress.json()).status, "running");

  const cancelled = await fetch(`${base()}/api/animations/prepare/${accepted.requestId}`, { method: "DELETE", headers: authHeaders });
  assert.equal(cancelled.status, 202);
  const cancelFile = await readBridge("animation-prepare-batch-cancel.json");
  assert.equal(cancelFile.requestId, accepted.requestId, "o cancelamento chega à ponte");
  // O Unity para entre dois clipes e responde "cancelled" (simulado aqui). Antes, o simulador para de gravar.
  await unity.stop();
  unity = null;
  await writeFile(join(bridge, "animation-prepare-batch-response.json"), JSON.stringify({ requestId: accepted.requestId, status: "cancelled",
    total: ids.notPrepared.length, done: 1, failed: [], updatedAtUtc: new Date().toISOString() }));
  const finalState = await (await fetch(`${base()}/api/animations/prepare/${accepted.requestId}`)).json();
  assert.equal(finalState.status, "cancelled");
});

test("lote concluído: o Unity grava done com falhas por clipe", async () => {
  const ids = batchIds();
  unity = fakeUnity({
    batch: (request) => [
      { delayMs: 20, response: { requestId: request.requestId, status: "done", total: request.ids.length, done: request.ids.length - 1,
        failed: [{ id: request.ids[0], reason: "Clipe sem Avatar." }], updatedAtUtc: new Date().toISOString() } },
    ],
  });
  const started = await (await fetch(`${base()}/api/animations/prepare`, { method: "POST", headers: authHeaders,
    body: JSON.stringify({ ids: ids.notPrepared }) })).json();
  let final = null;
  for (let attempt = 0; attempt < 40 && !final; attempt += 1) {
    const body = await (await fetch(`${base()}/api/animations/prepare/${started.requestId}`)).json();
    if (body.status !== "running") final = body;
    else await sleep(50);
  }
  assert.equal(final.status, "done");
  assert.equal(final.failed[0].id, ids.notPrepared[0]);
  await unity.stop();
  unity = null;
});

test("lote sem Unity: depois do prazo vira failed com instrução, e o cancelamento de lote inexistente é 404", async () => {
  const ids = batchIds();
  const started = await (await fetch(`${base()}/api/animations/prepare`, { method: "POST", headers: authHeaders,
    body: JSON.stringify({ ids: [ids.notPrepared[1]] }) })).json();
  await sleep(450);
  const failed = await (await fetch(`${base()}/api/animations/prepare/${started.requestId}`)).json();
  assert.equal(failed.status, "failed");
  assert.match(failed.diagnostic, /Unity/);
  const unknown = await fetch(`${base()}/api/animations/prepare/00000000-0000-4000-8000-000000000000`, { method: "DELETE", headers: authHeaders });
  assert.equal(unknown.status, 404);
  const malformed = await fetch(`${base()}/api/animations/prepare/nao-uuid`);
  assert.equal(malformed.status, 400);
});
