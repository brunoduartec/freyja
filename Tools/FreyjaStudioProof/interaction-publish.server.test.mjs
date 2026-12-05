// Contrato de POST/GET /api/interaction-profiles/:id/publish (spec 155, adendo Pontos) com respondedor falso da ponte
// interaction-apply-*. O servidor sobe com raiz temporária (nada do projeto Unity é tocado). Também confere que todo
// módulo importado pela tela /interacao responde 200 pelo mapa de estáticos.
import assert from "node:assert/strict";
import { spawn } from "node:child_process";
import { mkdir, mkdtemp, readFile, rm, writeFile } from "node:fs/promises";
import { createServer as createTcpServer } from "node:net";
import { tmpdir } from "node:os";
import { dirname, join, posix } from "node:path";
import { fileURLToPath } from "node:url";
import { after, before, test } from "node:test";

const sourceDirectory = dirname(fileURLToPath(import.meta.url));
const token = "interaction-publish-token";
const TTL_MS = 2000;
const prefab = "Assets/_Project/Prefabs/SmartObjects085/BenchProvisional.prefab";
const hashA = "a".repeat(64);
const hashB = "b".repeat(64);
const actionToken = "c".repeat(64);
const prefabGuid = "0123456789abcdef0123456789abcdef";

let root;
let bridgeRoot;
let previewRoot;
let port;
let service;
let output = "";
let timer;
// Respondedores: função(pedido) -> corpo da resposta; null = Unity silencioso (não responde).
let dryReply = null;
let applyReply = null;
const seen = [];

const bridgePath = (name) => join(bridgeRoot, "interaction-apply-" + name + ".json");
const readJson = async (path) => { try { return JSON.parse(await readFile(path, "utf8")); } catch { return null; } };
const writeJson = (path, value) => writeFile(path, JSON.stringify(value));
const sleep = (ms) => new Promise(resolve => setTimeout(resolve, ms));

async function allocatePort() {
  const server = createTcpServer();
  await new Promise(resolve => server.listen(0, "127.0.0.1", resolve));
  const { port: allocated } = server.address();
  await new Promise(resolve => server.close(resolve));
  return allocated;
}

// Respondedor falso: responde o pedido pendente (dry-run ou apply) conforme o respondedor da vez e tira o pedido da ponte.
async function answerBridge() {
  const request = await readJson(bridgePath("request"));
  if (!request?.requestId) return;
  const existing = await readJson(bridgePath("response"));
  if (existing?.requestId === request.requestId) return;
  const reply = request.dryRun ? dryReply : applyReply;
  if (!reply) return;
  seen.push(request);
  await writeJson(bridgePath("response"), { requestId: request.requestId, profileId: request.profileId, revision: request.revision,
    dryRun: request.dryRun, destinationPath: request.destinationPath, errors: [], ...reply(request) });
  await rm(bridgePath("request"), { force: true });
}

// Limpa a ponte e silencia o respondedor: cada teste liga só o que precisa.
async function clearBridge() {
  await rm(bridgePath("request"), { force: true });
  await rm(bridgePath("response"), { force: true });
  seen.length = 0;
  dryReply = null;
  applyReply = null;
}

async function apiRequest(path, method = "GET", body, headers = {}, authorized = true) {
  return fetch(`http://127.0.0.1:${port}/api/interaction-profiles${path}`, { method,
    headers: { ...(authorized ? { authorization: "Bearer " + token } : {}), "content-type": "application/json", ...headers },
    ...(body === undefined ? {} : { body: JSON.stringify(body) }) });
}

function profile(id) {
  return {
    id, name: "Banco da praça",
    object: { prefabGuid, fileId: "100100000", displayPath: "Assets/_Project/Props/Bench.prefab", scale: [1, 1, 1] },
    slots: [{ slotId: "sentar-leste", activityIds: ["sit"], action: { id: "acao-sentar", revision: actionToken },
      approach: { position: [0, 0, -1], rotation: [0, 0, 0, 1] }, use: { position: [0, 0, 0], rotation: [0, 0, 0, 1] } }],
  };
}

async function createProfile(id) {
  const created = await apiRequest("", "POST", profile(id));
  assert.equal(created.status, 201, await created.clone().text());
  return (await created.json()).revision;
}

const publish = (id, body) => apiRequest(`/${id}/publish`, "POST", body);

async function waitPublish(id, publishId, timeoutMs = 12000) {
  const deadline = Date.now() + timeoutMs;
  for (;;) {
    const response = await apiRequest(`/${id}/publish/${publishId}`);
    assert.equal(response.status, 200, await response.clone().text());
    const state = await response.json();
    if (state.status !== "pending") return state;
    if (Date.now() > deadline) throw new Error("Publicação não terminou: " + JSON.stringify(state));
    await sleep(40);
  }
}

async function startPublish(id, body) {
  const accepted = await publish(id, body);
  assert.equal(accepted.status, 202, await accepted.clone().text());
  const json = await accepted.json();
  assert.equal(json.stage, "previewing");
  return json.publishId;
}

const dryUpdate = (hash = hashA) => () => ({ status: "update", reason: "projection_changed", diff: "Slot sentar-leste: create", destinationHash: hash });
const applyOk = (hash = hashA) => () => ({ status: "applied", reason: "applied", diff: "Slot sentar-leste: create", destinationHash: hash });

before(async () => {
  root = await mkdtemp(join(tmpdir(), "freyja-interaction-publish-"));
  bridgeRoot = join(root, "bridge");
  previewRoot = join(root, "previews");
  await mkdir(previewRoot, { recursive: true });
  await mkdir(bridgeRoot, { recursive: true });
  await mkdir(join(root, "unity", "actions"), { recursive: true });
  await writeFile(join(root, "unity", "recipes.json"), JSON.stringify({ schemaVersion: 1, recipes: [] }));
  port = await allocatePort();
  service = spawn(process.execPath, [join(sourceDirectory, "server.mjs")], {
    cwd: sourceDirectory,
    env: { ...process.env, PORT: String(port), STUDIO_AGENT_TOKEN: token, STUDIO_WORKSPACE: root, STUDIO_BRIDGE_ROOT: bridgeRoot,
      STUDIO_PREVIEW_ROOT: previewRoot, STUDIO_DATA_ROOT: join(root, "data"),
      STUDIO_RECIPES_PATH: join(root, "unity", "recipes.json"), STUDIO_IMPORTED_ACTIONS_ROOT: join(root, "unity", "actions"),
      STUDIO_TIMING_CAPABILITIES_PATH: join(root, "timing-capabilities.json"), STUDIO_INTERACTION_PUBLISH_TTL_MS: String(TTL_MS) },
    stdio: ["ignore", "pipe", "pipe"],
  });
  service.stdout.on("data", chunk => { output += chunk; });
  service.stderr.on("data", chunk => { output += chunk; });
  for (let attempt = 0; attempt < 100; attempt += 1) {
    if (service.exitCode !== null) throw new Error("Servidor saiu ao iniciar: " + output);
    try {
      if ((await fetch(`http://127.0.0.1:${port}/interacao`)).ok) break;
    } catch {}
    await sleep(40);
  }
  timer = setInterval(() => { answerBridge().catch(() => {}); }, 30);
});

after(async () => {
  clearInterval(timer);
  if (service && service.exitCode === null) {
    service.kill();
    await new Promise(resolve => service.once("exit", resolve));
  }
  if (root) await rm(root, { recursive: true, force: true });
});

test("publicação com destino informado: prévia, aplicação com o hash lido e resultado applied", async () => {
  await clearBridge();
  const revision = await createProfile("banco-applied");
  dryReply = dryUpdate(hashA);
  applyReply = applyOk(hashA);
  const state = await waitPublish("banco-applied", await startPublish("banco-applied", { revision, destinationPath: prefab }));
  assert.equal(state.status, "applied");
  assert.equal(state.stage, "done");
  assert.equal(state.message, null);
  assert.equal(state.destinationPath, prefab);
  assert.equal(state.revision, revision);
  assert.match(state.diff, /sentar-leste/);
  assert.deepEqual(seen.map(request => request.dryRun), [true, false]);
  assert.equal(seen[1].expectedDestinationHash, hashA, "a aplicação usa o hash da prévia");
  assert.equal(seen[1].destinationPath, prefab);
});

test("prefab sem diferença: a prévia diz update, a aplicação confirma noop", async () => {
  await clearBridge();
  const revision = await createProfile("banco-noop");
  dryReply = () => ({ status: "noop", reason: "same_revision", diff: null, destinationHash: hashA });
  applyReply = () => ({ status: "noop", reason: "same_revision", diff: null, destinationHash: hashA });
  const state = await waitPublish("banco-noop", await startPublish("banco-noop", { revision, destinationPath: prefab }));
  assert.equal(state.status, "noop");
  assert.equal(state.stage, "done");
  assert.equal(state.message, null);
});

test("Play Mode recusa na prévia: resultado refused com mensagem e sem aplicação", async () => {
  await clearBridge();
  const revision = await createProfile("banco-play");
  dryReply = () => ({ status: "refused", reason: "play_mode", diff: null, destinationHash: null });
  applyReply = () => { throw new Error("não deve aplicar"); };
  const state = await waitPublish("banco-play", await startPublish("banco-play", { revision, destinationPath: prefab }));
  assert.equal(state.status, "refused");
  assert.equal(state.stage, "failed");
  assert.equal(state.reason, "play_mode");
  assert.match(state.message, /Play Mode/);
  assert.deepEqual(seen.map(request => request.dryRun), [true]);
});

test("sem destino informado e sem registro: 422 destination_required pedindo o prefab, nada enviado", async () => {
  await clearBridge();
  await rm(join(previewRoot, "interaction-applications.json"), { force: true });
  const revision = await createProfile("banco-sem-registro");
  const response = await publish("banco-sem-registro", { revision });
  assert.equal(response.status, 422);
  const body = await response.json();
  assert.equal(body.code, "destination_required");
  assert.equal(body.field, "destinationPath");
  assert.match(body.error, /\.prefab/);
  assert.equal(await readJson(bridgePath("request")), null);
});

test("sem destino informado, o prefab do registro de aplicações é usado (o mais recente)", async () => {
  await clearBridge();
  const older = "Assets/_Project/Prefabs/Antigo.prefab";
  await writeFile(join(previewRoot, "interaction-applications.json"), JSON.stringify([
    { profileId: "banco-registro", revision: 1, prefab: older, appliedUtc: "2026-01-01T00:00:00.0000000Z" },
    { profileId: "banco-registro", revision: 2, prefab, appliedUtc: "2026-02-01T00:00:00.0000000Z" },
    { profileId: "outro", revision: 1, prefab: "Assets/Outro.prefab", appliedUtc: "2026-03-01T00:00:00.0000000Z" },
  ]));
  const revision = await createProfile("banco-registro");
  dryReply = dryUpdate(hashA);
  applyReply = applyOk(hashA);
  const accepted = await publish("banco-registro", { revision });
  assert.equal(accepted.status, 202, await accepted.clone().text());
  const state = await waitPublish("banco-registro", (await accepted.json()).publishId);
  assert.equal(state.status, "applied");
  assert.equal(state.destinationPath, prefab);
  await rm(join(previewRoot, "interaction-applications.json"), { force: true });
});

test("revisão desatualizada recebe 412 com a revisão atual e não cria job", async () => {
  await clearBridge();
  const revision = await createProfile("banco-412");
  const response = await publish("banco-412", { revision: revision + 5, destinationPath: prefab });
  assert.equal(response.status, 412);
  const body = await response.json();
  assert.equal(body.code, "revision_conflict");
  assert.equal(body.currentRevision, revision);
  assert.equal(response.headers.get("ETag"), '"' + revision + '"');
  assert.equal(await readJson(bridgePath("request")), null);
});

test("pedido de aplicação pendente na ponte recebe 409 apply_pending sem job", async () => {
  await clearBridge();
  const revision = await createProfile("banco-409");
  await writeJson(bridgePath("request"), { requestId: "00000000-0000-4000-8000-000000000409", profileId: "outro", revision: 1,
    dryRun: true, destinationPath: prefab, status: "pending", createdAtUtc: new Date().toISOString() });
  const response = await publish("banco-409", { revision, destinationPath: prefab });
  assert.equal(response.status, 409);
  assert.equal((await response.json()).code, "apply_pending");
  await clearBridge();
});

test("Unity silencioso até o TTL: expired, resposta gravada e pedido tirado da ponte", async () => {
  await clearBridge();
  const revision = await createProfile("banco-expira");
  dryReply = null;
  const publishId = await startPublish("banco-expira", { revision, destinationPath: prefab });
  // Um segundo POST enquanto o job espera o Unity é recusado.
  const busy = await publish("banco-expira", { revision, destinationPath: prefab });
  assert.equal(busy.status, 409);
  assert.equal((await busy.json()).code, "publish_in_progress");
  const state = await waitPublish("banco-expira", publishId, TTL_MS + 6000);
  assert.equal(state.status, "expired");
  assert.equal(state.stage, "failed");
  assert.match(state.message, /prazo/);
  assert.equal((await readJson(bridgePath("response"))).status, "expired");
  assert.equal(await readJson(bridgePath("request")), null);
});

test("divergência de hash: o Unity recusa com diff e o job não força a aplicação", async () => {
  await clearBridge();
  const revision = await createProfile("banco-hash");
  dryReply = dryUpdate(hashA);
  const diff = "Destino editado depois do dry-run; nada foi gravado. Diff atualizado:\nSlot sentar-leste: update";
  applyReply = () => ({ status: "blocked_manual_edit", reason: "destination_changed", diff, destinationHash: hashB });
  const state = await waitPublish("banco-hash", await startPublish("banco-hash", { revision, destinationPath: prefab }));
  assert.equal(state.status, "refused");
  assert.equal(state.stage, "failed");
  assert.equal(state.reason, "destination_changed");
  assert.equal(state.diff, diff);
  assert.match(state.message, /Hash divergente/);
  assert.equal(seen.length, 2);
  assert.equal(seen[1].dryRun, false);
  assert.equal(seen[1].expectedDestinationHash, hashA, "a aplicação segue com o hash da prévia, sem ser trocado pelo servidor");
});

test("GET de publicação desconhecida recebe 404 e o ID é validado", async () => {
  const unknown = await apiRequest("/banco-expira/publish/00000000-0000-4000-8000-00000000ffff");
  assert.equal(unknown.status, 404);
  assert.equal((await apiRequest("/banco-expira/publish/nao-e-id")).status, 400);
});

test("corpo com campos extras ou revisão inválida recebe 422 e publicação exige credencial", async () => {
  const revision = await createProfile("banco-validacao");
  const extra = await publish("banco-validacao", { revision, confirm: true });
  assert.equal(extra.status, 422);
  assert.equal((await extra.json()).errors[0].path, "confirm");
  const badRevision = await publish("banco-validacao", { revision: "1" });
  assert.equal(badRevision.status, 422);
  const badDestination = await publish("banco-validacao", { revision, destinationPath: "../fora.prefab" });
  assert.equal(badDestination.status, 422);
  assert.equal((await badDestination.json()).errors[0].path, "destinationPath");
  const anonymous = await apiRequest("/banco-validacao/publish", "POST", { revision }, {}, false);
  assert.equal(anonymous.status, 403);
});

test("telas: todo módulo importado por interaction.js e app.js (em cadeia) responde 200 pelo mapa de estáticos", async () => {
  const pending = ["interaction.js", "app.js"];
  const seenModules = new Set();
  while (pending.length) {
    const name = pending.shift();
    if (seenModules.has(name)) continue;
    seenModules.add(name);
    const source = await readFile(join(sourceDirectory, name), "utf8");
    for (const match of source.matchAll(/from "(\.\/[^"]+)"/g)) {
      const specifier = match[1].split("?")[0];
      pending.push(posix.normalize(specifier.slice(2)));
    }
  }
  seenModules.delete("interaction.js");
  seenModules.delete("app.js");
  assert.ok(seenModules.has("interaction-publish-ui-state.js"), "a tela importa o módulo de publicação");
  assert.ok(seenModules.has("interaction-publish-state.js"), "o módulo de publicação importa os textos");
  const failures = [];
  for (const name of [...seenModules, "interaction.js", "app.js"]) {
    const response = await fetch(`http://127.0.0.1:${port}/${name}`);
    if (response.status !== 200) failures.push(`${name} -> ${response.status}`);
  }
  assert.deepEqual(failures, [], "módulos sem entrada na lista de estáticos");
});
