// Contrato de POST/GET /api/actions/:id/publish (spec 155, T006) com respondedor falso da ponte do Unity.
// O servidor sobe com raiz temporária (nada do projeto Unity é tocado); o respondedor escreve as respostas
// de import e de publicação na pasta da ponte, no lugar do Editor.
import assert from "node:assert/strict";
import { spawn } from "node:child_process";
import { mkdir, mkdtemp, readFile, rm, writeFile } from "node:fs/promises";
import { createServer as createTcpServer } from "node:net";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { after, before, test } from "node:test";

const sourceDirectory = dirname(fileURLToPath(import.meta.url));
const token = "publish-contract-token";
const actionId = "00000000-0000-4000-8000-000000000155";
const rig = { guid: "1c7454b1464f64940a8585f7c956067e", localFileId: "2265145618601765656" };
const signature = "33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48";
const clip = { guid: "7e220a3c389264677988ae10c5482184", localFileId: "2857599376137209814" };
const generationId = "89b4e81a9cf74efca72652905ff2dbc0";
const TTL_MS = 3000;

let root;
let bridgeRoot;
let port;
let service;
let output = "";
let revision;
let publishReply = null; // null = Unity silencioso (não responde a publicação); senão função(pedido) -> resposta
let importReply = null; // null = import aplicado; senão corpo da resposta de import (ex.: recusa)
let timer;

const bridgePath = (name) => join(bridgeRoot, name + ".json");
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

// Respondedor falso: o "Editor" aplica todo import e responde a publicação conforme `publishReply`.
async function answerBridge() {
  const importRequest = await readJson(bridgePath("action-import-request"));
  if (importRequest?.status === "pending") {
    const existing = await readJson(bridgePath("action-import-response"));
    if (existing?.requestId !== importRequest.requestId) {
      await writeJson(bridgePath("action-import-response"), { requestId: importRequest.requestId, actionId, revision: importRequest.revision,
        destinationPath: importRequest.destinationPath, status: "applied", ...(importReply ?? {}) });
    }
  }
  const publishRequest = await readJson(bridgePath("action-publish-request"));
  if (publishRequest?.status === "pending" && publishReply) {
    const existing = await readJson(bridgePath("action-publish-response"));
    if (existing?.requestId !== publishRequest.requestId) {
      await writeJson(bridgePath("action-publish-response"), { requestId: publishRequest.requestId, actionId, revision: publishRequest.revision,
        ...publishReply(publishRequest) });
    }
  }
}

async function clearBridge() {
  for (const name of ["folder-selection", "source-preparation", "attachment-apply", "action-import", "action-publish"]) {
    await rm(bridgePath(name + "-request"), { force: true });
    await rm(bridgePath(name + "-response"), { force: true });
  }
}

function publishRequest(body, method = "POST", path = "/" + actionId + "/publish") {
  return fetch(`http://127.0.0.1:${port}/api/actions${path}`, { method,
    headers: { authorization: "Bearer " + token, "content-type": "application/json" },
    ...(body === undefined ? {} : { body: JSON.stringify(body) }) });
}

async function startService() {
  service = spawn(process.execPath, [join(sourceDirectory, "server.mjs")], {
    cwd: sourceDirectory,
    env: { ...process.env, PORT: String(port), STUDIO_AGENT_TOKEN: token, STUDIO_WORKSPACE: root, STUDIO_BRIDGE_ROOT: bridgeRoot,
      STUDIO_RECIPES_PATH: join(root, "unity", "recipes.json"), STUDIO_IMPORTED_ACTIONS_ROOT: join(root, "unity", "actions"),
      STUDIO_TIMING_CAPABILITIES_PATH: join(root, "timing-capabilities.json"), STUDIO_ACTION_PUBLISH_TTL_MS: String(TTL_MS) },
    stdio: ["ignore", "pipe", "pipe"],
  });
  service.stdout.on("data", chunk => { output += chunk; });
  service.stderr.on("data", chunk => { output += chunk; });
  for (let attempt = 0; attempt < 100; attempt += 1) {
    if (service.exitCode !== null) throw new Error("Servidor saiu ao iniciar: " + output);
    try {
      if ((await fetch(`http://127.0.0.1:${port}/api/actions`, { headers: { authorization: "Bearer " + token } })).ok) return;
    } catch {}
    await sleep(40);
  }
  throw new Error("Servidor não iniciou: " + output);
}

// Espera o job sair de "pending" (ou de "stage" qualquer) e devolve o estado final.
async function waitPublish(publishId, timeoutMs = 8000) {
  const deadline = Date.now() + timeoutMs;
  for (;;) {
    const response = await publishRequest(undefined, "GET", "/" + actionId + "/publish/" + publishId);
    assert.equal(response.status, 200, await response.clone().text());
    const state = await response.json();
    if (state.status !== "pending") return state;
    if (Date.now() > deadline) throw new Error("Publicação não terminou: " + JSON.stringify(state));
    await sleep(50);
  }
}

async function startPublish(body) {
  const accepted = await publishRequest(body);
  assert.equal(accepted.status, 202, await accepted.clone().text());
  const json = await accepted.json();
  assert.equal(json.stage, "importing");
  assert.equal(json.actionId, actionId);
  assert.equal(json.revision, revision);
  return json.publishId;
}

before(async () => {
  root = await mkdtemp(join(tmpdir(), "freyja-publish-contract-"));
  bridgeRoot = join(root, "bridge");
  await mkdir(join(root, "previews"), { recursive: true });
  await mkdir(join(root, "unity", "actions"), { recursive: true });
  await mkdir(bridgeRoot, { recursive: true });
  await writeFile(join(root, "unity", "recipes.json"), JSON.stringify({ schemaVersion: 1, recipes: [] }));
  const bones = [];
  await writeFile(join(root, "previews", "source-catalog.json"), JSON.stringify({ schemaVersion: 1, generationId, items: [
    { id: clip.guid + ":" + clip.localFileId, type: "animation", status: "ready", sourceAsset: clip, character: rig,
      rigSignature: signature, durationSeconds: 1, bones, exportedName: "Varrer", previewPath: "animations/varrer.glb" },
  ] }));
  port = await allocatePort();
  await startService();
  const draft = { schemaVersion: 1, id: actionId, name: "Pescar no lago", catalogGenerationId: generationId,
    rig: { ...rig, signature }, segments: [{ id: "f1111111-1111-4111-8111-111111111111", clip, durationSeconds: 1, playback: "once", speed: 1 }] };
  const created = await fetch(`http://127.0.0.1:${port}/api/actions`, { method: "POST",
    headers: { authorization: "Bearer " + token, "content-type": "application/json" }, body: JSON.stringify(draft) });
  assert.equal(created.status, 201, await created.clone().text());
  revision = (await created.json()).revision;
  timer = setInterval(() => { answerBridge().catch(() => {}); }, 40);
});

after(async () => {
  clearInterval(timer);
  if (service && service.exitCode === null) {
    service.kill();
    await new Promise(resolve => service.once("exit", resolve));
  }
  if (root) await rm(root, { recursive: true, force: true });
});

test("publicação com sucesso importa, grava o pedido e devolve published com o ID", async () => {
  await clearBridge();
  publishReply = () => ({ status: "published", activityId: "studio_pescar_lago", diagnostic: null });
  const publishId = await startPublish({ revision, activityId: "studio_pescar_lago", template: "in_place", confirm: true });
  const state = await waitPublish(publishId);
  assert.equal(state.status, "published");
  assert.equal(state.stage, "done");
  assert.equal(state.activityId, "studio_pescar_lago");
  assert.equal(state.message, null);
  const sent = await readJson(bridgePath("action-publish-request"));
  assert.deepEqual({ actionId: sent.actionId, revision: sent.revision, activityId: sent.activityId, template: sent.template,
    capability: sent.capability, confirm: sent.confirm }, { actionId, revision, activityId: "studio_pescar_lago", template: "in_place", capability: null, confirm: true });
  assert.equal(sent.status, "pending");
  assert.ok(sent.requestId && sent.createdAtUtc);
  assert.equal((await readJson(bridgePath("action-import-response"))).status, "applied");
});

test("primeira publicação sem campos devolve needs_input com sugestões e sem mensagem de falha", async () => {
  await clearBridge();
  publishReply = () => ({ status: "needs_input", suggestions: { activityId: "studio_pescar_lago", template: "in_place" } });
  const state = await waitPublish(await startPublish({ revision }));
  assert.equal(state.status, "needs_input");
  assert.equal(state.stage, "needs_input");
  assert.deepEqual(state.suggestions, { activityId: "studio_pescar_lago", template: "in_place" });
  assert.equal(state.message, null);
});

test("confirm falso devolve planned com diff em texto para confirmação", async () => {
  await clearBridge();
  const diff = "+ Assets/_Project/Studio/Activities/studio_pescar_lago.asset\n+ Assets/_Project/Studio/Recipes/studio_pescar_lago.json";
  publishReply = () => ({ status: "planned", diff });
  const state = await waitPublish(await startPublish({ revision, activityId: "studio_pescar_lago", template: "in_place", confirm: false }));
  assert.equal(state.status, "planned");
  assert.equal(state.stage, "planned");
  assert.equal(state.diff, diff);
  assert.equal(state.message, null);
  assert.equal((await readJson(bridgePath("action-publish-request"))).confirm, false);
});

test("recusa do Unity devolve refused com diagnóstico e mensagem clara de Play Mode", async () => {
  await clearBridge();
  publishReply = () => ({ status: "refused", diagnostic: "play_mode: Saia do Play Mode para publicar a ação." });
  const state = await waitPublish(await startPublish({ revision, activityId: "studio_pescar_lago", template: "in_place", confirm: true }));
  assert.equal(state.status, "refused");
  assert.equal(state.stage, "failed");
  assert.equal(state.diagnostic, "play_mode: Saia do Play Mode para publicar a ação.");
  assert.match(state.message, /Play Mode/);
});

test("ID já usado no Unity devolve falha com mensagem para escolher outro ID", async () => {
  await clearBridge();
  publishReply = () => ({ status: "failed", diagnostic: "activity_id_in_use" });
  const state = await waitPublish(await startPublish({ revision, activityId: "studio_pescar_lago", template: "in_place", confirm: true }));
  assert.equal(state.status, "failed");
  assert.match(state.message, /outro ID/);
});

test("import recusado pela ponte encerra o job sem pedido de publicação", async () => {
  await clearBridge();
  publishReply = () => { throw new Error("não deve publicar"); };
  importReply = { status: "refused", diagnostic: "loader_refused" };
  try {
    const state = await waitPublish(await startPublish({ revision }));
    assert.equal(state.status, "refused");
    assert.equal(state.stage, "failed");
    assert.match(state.message, /carregador/);
    assert.equal(await readJson(bridgePath("action-publish-request")), null);
  } finally {
    importReply = null;
  }
});

test("expiração sem resposta do Unity devolve expired, grava a resposta e tira o pedido da ponte", async () => {
  await clearBridge();
  publishReply = null;
  const publishId = await startPublish({ revision, activityId: "studio_pescar_lago", template: "in_place", confirm: true });
  // Unity ocupado enquanto o job espera a publicação: outro POST é recusado.
  const busy = await publishRequest({ revision, activityId: "studio_outro_id", template: "in_place", confirm: true });
  assert.equal(busy.status, 409);
  const state = await waitPublish(publishId, TTL_MS + 6000);
  assert.equal(state.status, "expired");
  assert.equal(state.stage, "failed");
  assert.equal(state.message, "O Unity Editor não confirmou a publicação dentro do prazo.");
  assert.equal((await readJson(bridgePath("action-publish-response"))).status, "expired");
  assert.equal(await readJson(bridgePath("action-publish-request")), null);
});

test("Unity ocupado com outro pedido pendente da ponte recusa a publicação com 409", async () => {
  await clearBridge();
  publishReply = () => ({ status: "published", activityId: "studio_pescar_lago" });
  await writeJson(bridgePath("folder-selection-request"), { requestId: "00000000-0000-4000-8000-000000000199", status: "pending",
    createdAtUtc: new Date().toISOString() });
  const response = await publishRequest({ revision, activityId: "studio_pescar_lago", template: "in_place", confirm: true });
  assert.equal(response.status, 409);
  assert.match((await response.json()).error, /processando outra solicitação/);
  await clearBridge();
});

test("revisão divergente recebe 409 e campos inválidos recebem 422 sem criar job", async () => {
  await clearBridge();
  publishReply = () => ({ status: "published", activityId: "studio_pescar_lago" });
  const stale = await publishRequest({ revision: "a".repeat(64), activityId: "studio_pescar_lago", template: "in_place" });
  assert.equal(stale.status, 409);
  assert.equal((await stale.json()).field, "revision");
  assert.equal(await readJson(bridgePath("action-import-request")), null);

  for (const body of [
    { revision, activityId: "Pescar" },
    { revision, activityId: "studio_ab" },
    { revision, template: "meio" },
    { revision, capability: "sentar" },
    { revision, template: "in_place", capability: "sentar" },
    { revision, confirm: "sim" },
    { revision, rota: [] },
  ]) {
    const response = await publishRequest(body);
    assert.ok(response.status === 422 || response.status === 400, JSON.stringify(body) + " -> " + response.status);
  }
  assert.equal(await readJson(bridgePath("action-import-request")), null);
});
