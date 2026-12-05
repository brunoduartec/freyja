import assert from "node:assert/strict";
import { createServer } from "node:http";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { after, before, test } from "node:test";
import { Client } from "@modelcontextprotocol/sdk/client/index.js";
import { StdioClientTransport } from "@modelcontextprotocol/sdk/client/stdio.js";
import { deflateSync } from "node:zlib";

// Estúdio falso em loopback: registra cada chamada e responde conforme a rota. O adaptador real roda por stdio.
const here = dirname(fileURLToPath(import.meta.url));
const token = "mcp-test-token";
const revision = "a".repeat(64);
const id = "b1111111-1111-4111-8111-111111111111";
let calls = [];
let responder = () => ({ status: 200, body: {} });
let studio, client;

function png(width, height) {
  const chunk = (type, data) => {
    const length = Buffer.alloc(4); length.writeUInt32BE(data.length);
    return Buffer.concat([length, Buffer.from(type), data, Buffer.alloc(4)]);
  };
  const header = Buffer.alloc(13); header.writeUInt32BE(width, 0); header.writeUInt32BE(height, 4); header[8] = 8; header[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk("IHDR", header),
    chunk("IDAT", deflateSync(Buffer.alloc((width * 4 + 1) * height))), chunk("IEND", Buffer.alloc(0))]);
}

before(async () => {
  studio = createServer((req, res) => {
    let raw = "";
    req.on("data", chunk => { raw += chunk; });
    req.on("end", () => {
      const record = { method: req.method, url: req.url, auth: req.headers.authorization, ifMatch: req.headers["if-match"] ?? null,
        body: raw ? JSON.parse(raw) : null };
      calls.push(record);
      const answer = responder(record);
      res.writeHead(answer.status, { "content-type": "application/json", ...(answer.etag ? { etag: answer.etag } : {}) });
      res.end(JSON.stringify(answer.body));
    });
  });
  await new Promise(resolve => studio.listen(0, "127.0.0.1", resolve));
  const { port } = studio.address();
  const transport = new StdioClientTransport({ command: process.execPath, args: [join(here, "mcp-server.mjs")],
    env: { ...process.env, STUDIO_URL: `http://127.0.0.1:${port}`, STUDIO_AGENT_TOKEN: token }, stderr: "ignore" });
  client = new Client({ name: "mcp-server-test", version: "1.0.0" });
  await client.connect(transport);
});

after(async () => {
  await client?.close();
  await new Promise(resolve => studio?.close(resolve));
});

const text = result => JSON.parse(result.content.find(item => item.type === "text").text);
async function call(name, args) {
  calls = [];
  return client.callTool({ name, arguments: args }).catch(error => ({ isError: true, content: [{ type: "text", text: error.message }] }));
}

test("o adaptador expõe as 9 ferramentas de encaixe, as 12 de ação e as 11 de perfil de interação, com readOnlyHint correto", async () => {
  const { tools } = await client.listTools();
  const names = tools.map(tool => tool.name);
  for (const name of ["search_catalog", "search_assets", "inspect_sample", "get_attachment", "validate_attachment",
    "create_attachment", "update_attachment", "export_attachment", "capture_attachment"]) assert.ok(names.includes(name), name);
  const actions = ["search_action_sources", "list_actions", "get_action", "validate_action", "create_action", "update_action",
    "duplicate_action", "delete_action", "export_action", "capture_action", "request_action_import", "get_action_import"];
  for (const name of actions) assert.ok(names.includes(name), name);
  assert.ok(names.includes("add_template_to_action"), "adicionar template à ação (spec 129)");
  assert.equal(tools.length, 33);
  const readOnly = Object.fromEntries(tools.map(tool => [tool.name, tool.annotations.readOnlyHint]));
  assert.equal(readOnly.get_action, true);
  assert.equal(readOnly.list_actions, true);
  assert.equal(readOnly.export_action, true);
  assert.equal(readOnly.validate_action, true);
  assert.equal(readOnly.create_action, false);
  assert.equal(readOnly.capture_action, false);
  const profiles = ["search_interaction_objects", "get_interaction_catalog", "list_interaction_profiles", "get_interaction_profile",
    "validate_interaction_profile", "create_interaction_profile", "update_interaction_profile", "export_interaction_profile",
    "capture_interaction_profile", "request_interaction_apply", "get_interaction_apply"];
  for (const name of profiles) assert.ok(names.includes(name), name);
  assert.equal(readOnly.get_interaction_profile, true);
  assert.equal(readOnly.validate_interaction_profile, true);
  assert.equal(readOnly.create_interaction_profile, false);
  assert.equal(readOnly.request_interaction_apply, false);
  assert.ok(!names.some(name => /delete_interaction|import_interaction/.test(name)), "sem exclusão nem importação de perfil pelo MCP");
  assert.ok(tools.filter(tool => tool.name !== "delete_action").every(tool => tool.annotations.destructiveHint === false));
  assert.equal(tools.find(tool => tool.name === "delete_action").annotations.destructiveHint, true);
});

test("exclusão envia If-Match com a revisão atual e devolve a recusa por publicação", async () => {
  responder = () => ({ status: 409, body: { error: "Ação publicada como atividade.", field: "published" } });
  const result = await call("delete_action", { id, etag: revision });
  assert.equal(calls[0].method, "DELETE");
  assert.equal(calls[0].url, "/api/actions/" + id);
  assert.equal(calls[0].ifMatch, `"${revision}"`);
  assert.equal(result.isError, true);
  assert.equal(text(result).field, "published");
});

test("entrada inválida é recusada pelo schema e não chega ao estúdio", async () => {
  responder = () => ({ status: 200, body: {} });
  const badRevision = await call("capture_action", { id, revision: "xyz", cameraPreset: "context", width: 640, height: 480,
    point: { phase: "enter", localTime: 0 } });
  assert.equal(badRevision.isError, true);
  const badRequest = await call("get_action_import", { id, requestId: "não-é-uuid" });
  assert.equal(badRequest.isError, true);
  const badPage = await call("list_actions", { limit: 500 });
  assert.equal(badPage.isError, true);
  assert.equal(calls.length, 0, "nenhuma chamada ao estúdio");
});

test("listagem envia filtro e paginação à rota de ações e devolve o cursor", async () => {
  responder = () => ({ status: 200, body: { items: [{ id, name: "Pescar", revision, schemaVersion: 4, segmentCount: 4 }], nextCursor: "1" } });
  const result = await call("list_actions", { query: "Pescar", limit: 1, cursor: "WyJQZXNjYXIiLCJiMSJd" });
  assert.notEqual(result.isError, true);
  assert.equal(calls[0].method, "GET");
  assert.equal(calls[0].url, "/api/actions?query=Pescar&limit=1&cursor=WyJQZXNjYXIiLCJiMSJd");
  assert.equal(calls[0].auth, "Bearer " + token);
  assert.equal(text(result).nextCursor, "1");
});

test("atualização com ETag obsoleta devolve código estável e a revisão atual", async () => {
  responder = () => ({ status: 412, body: { error: "Revisão obsoleta.", field: "If-Match", revision } });
  const result = await call("update_action", { id, etag: revision, document: { name: "Nova" } });
  assert.equal(calls[0].method, "PUT");
  assert.equal(calls[0].ifMatch, `"${revision}"`, "ETag sem aspas recebe aspas");
  assert.equal(result.isError, true);
  assert.equal(text(result).code, "stale_etag");
  assert.equal(text(result).field, "If-Match");
});

test("criação inválida preserva o campo do erro do estúdio", async () => {
  responder = () => ({ status: 422, body: { error: "Animação ausente ou indisponível.", field: "segments[0].clip" } });
  const result = await call("create_action", { document: { schemaVersion: 4 } });
  assert.equal(calls[0].url, "/api/actions");
  assert.equal(result.isError, true);
  assert.equal(text(result).code, "invalid_reference");
  assert.equal(text(result).field, "segments[0].clip");
});

test("captura de ação devolve a imagem PNG e os metadados sem repetir o base64 no texto", async () => {
  const image = png(640, 480).toString("base64");
  responder = () => ({ status: 201, body: { actionId: id, revision, timeSeconds: 0.9, pngPath: "captures/x.png", pngBase64: image } });
  const result = await call("capture_action", { id, revision, point: { phase: "execute", iteration: 1, localTime: 0.25 },
    iterationLimit: 3, cameraPreset: "context", width: 640, height: 480 });
  assert.equal(calls[0].url, `/api/actions/${id}/capture`);
  assert.equal(calls[0].body.id, undefined, "o id vai na rota, não no corpo");
  assert.equal(calls[0].body.point.iteration, 1);
  const image0 = result.content.find(item => item.type === "image");
  assert.equal(image0.mimeType, "image/png");
  assert.equal(image0.data, image);
  assert.equal(text(result).pngBase64, undefined);
  assert.equal(text(result).pngPath, "captures/x.png");
});

test("captura ocupada e renderizador indisponível viram códigos específicos", async () => {
  responder = () => ({ status: 429, body: { error: "Já existe uma captura em andamento." } });
  let result = await call("capture_action", { id, revision, timeSeconds: 0.5, cameraPreset: "context", width: 640, height: 480 });
  assert.equal(text(result).code, "capture_busy");
  responder = () => ({ status: 503, body: { error: "Renderização indisponível" } });
  result = await call("capture_action", { id, revision, timeSeconds: 0.5, cameraPreset: "context", width: 640, height: 480 });
  assert.equal(text(result).code, "render_unavailable");
});

test("importação pede a ponte e consulta o resultado pela rota de ações", async () => {
  responder = () => ({ status: 202, body: { requestId: "c2222222-2222-4222-8222-222222222222", status: "pending" } });
  let result = await call("request_action_import", { id, revision });
  assert.equal(calls[0].url, `/api/actions/${id}/import`);
  assert.equal(text(result).status, 202);
  assert.equal(text(result).resultStatus, "pending");
  responder = () => ({ status: 200, body: { requestId: "c2222222-2222-4222-8222-222222222222", status: "applied" } });
  result = await call("get_action_import", { id, requestId: "c2222222-2222-4222-8222-222222222222" });
  assert.equal(calls[0].url, `/api/actions/${id}/import/c2222222-2222-4222-8222-222222222222`);
  assert.equal(text(result).resultStatus, "applied");
});

test("busca de fontes filtra prontos por tipo, pagina e resume os campos", async () => {
  const items = [
    { id: "x:1", type: "animation", name: "Pescar", path: "a.anim", status: "ready", durationSeconds: 1, rigSignature: "r", sourceAsset: { guid: "x", localFileId: "1" }, bones: [{ semanticId: "RightHand" }], previewPath: "p.glb", hash: "h" },
    { id: "x:2", type: "animation", name: "Pescar 2", path: "b.anim", status: "ready", durationSeconds: 2, rigSignature: "r", sourceAsset: { guid: "x", localFileId: "2" }, bones: [] },
    { id: "y:3", type: "prop", name: "Vara", path: "v.prefab", status: "ready", sourceAsset: { guid: "y", localFileId: "3" } },
    { id: "z:4", type: "animation", name: "Quebrado", path: "q.anim", status: "failed" },
  ];
  responder = () => ({ status: 200, body: { generationId: "g".repeat(32), items } });
  const first = text(await call("search_action_sources", { type: "animation", limit: 1 }));
  assert.equal(calls[0].url, "/api/authoring/sources");
  assert.equal(first.items.length, 1);
  assert.equal(first.nextCursor, "1");
  assert.equal(first.items[0].previewPath, undefined, "campos internos não entram no resumo");
  assert.ok(Array.isArray(first.items[0].bones));
  const second = text(await call("search_action_sources", { type: "animation", limit: 1, cursor: "1" }));
  assert.equal(second.items[0].id, "x:2");
  assert.equal(second.nextCursor, null);
  const props = text(await call("search_action_sources", { type: "prop", limit: 5 }));
  assert.deepEqual(props.items.map(item => item.id), ["y:3"]);
});

test("busca de fontes aceita grupo, estado e texto sem acento (spec 130)", async () => {
  const clip = (id, patch) => ({ id, type: "animation", path: `${id}.fbx`, durationSeconds: 1, loop: false,
    sourceAsset: { guid: id.slice(0, 1), localFileId: "1" }, ...patch });
  const items = [
    clip("a:1", { name: "HumanF@Fishing01 - Begin", displayName: "Fishing 01 · Begin", package: "Kevin Iglesias · Human Animations · Fishing",
      group: "Work/Fishing", status: "not-prepared", state: "not-prepared" }),
    clip("a:2", { name: "Caminhada", displayName: "Caminhada Áspera", package: "Kevin Iglesias · Basic Motions", group: "Locomotion",
      status: "ready", state: "ready", bones: [{ semanticId: "RightHand" }] }),
    clip("a:3", { name: "Dog_Sit", displayName: "Dog · Sit", package: "Projeto · Tools", group: "Animais", status: "incompatible",
      state: "incompatible", diagnostic: "Avatar não humanoide." }),
  ];
  responder = () => ({ status: 200, body: { generationId: "g".repeat(32), items } });
  const ids = (result) => text(result).items.map(item => item.id);
  assert.deepEqual(ids(await call("search_action_sources", {})), ["a:2"], "padrão: só prontos, como antes");
  assert.deepEqual(ids(await call("search_action_sources", { state: "not-prepared" })), ["a:1"]);
  assert.deepEqual(ids(await call("search_action_sources", { group: "Work/Fishing", state: "not-prepared" })), ["a:1"]);
  assert.deepEqual(ids(await call("search_action_sources", { query: "aspera", state: "ready" })), ["a:2"], "busca sem acento");
  assert.deepEqual(ids(await call("search_action_sources", { query: "fishing" , state: "not-prepared" })), ["a:1"]);
  const refused = text(await call("search_action_sources", { state: "incompatible" })).items[0];
  assert.equal(refused.state, "incompatible");
  assert.match(refused.diagnostic, /humanoide/);
  assert.equal(refused.package, "Projeto · Tools");
  const paged = text(await call("search_action_sources", { state: "not-prepared", limit: 1 }));
  assert.equal(paged.total, 1);
});

test("ferramentas de encaixe continuam chamando /api/authoring", async () => {
  responder = () => ({ status: 200, body: { samples: [] } });
  await call("search_catalog", {});
  assert.equal(calls[0].url, "/api/authoring/catalog");
});

// Spec 134: ferramentas de perfil de interação. O estúdio falso confere rota, método, If-Match e corpo; nenhuma regra mora no MCP.
test("criação de perfil delega a POST /api/interaction-profiles sem alterar o documento", async () => {
  const document = { schemaVersion: 1, id: "poco-teste", name: "Poço", object: { prefabGuid: "a".repeat(32), fileId: "1", displayPath: "P.prefab" }, slots: [] };
  responder = () => ({ status: 201, etag: '"1"', body: { ...document, revision: 1 } });
  const result = await call("create_interaction_profile", { document });
  assert.equal(calls[0].method, "POST");
  assert.equal(calls[0].url, "/api/interaction-profiles");
  assert.deepEqual(calls[0].body, document);
  assert.equal(text(result).etag, '"1"');
  assert.equal(text(result).revision, 1);
});

test("atualização de perfil envia If-Match com aspas e devolve o conflito 412 com o documento atual", async () => {
  responder = () => ({ status: 412, body: { error: "Revisão desatualizada.", field: "If-Match", currentRevision: 3, document: { id: "poco-teste", revision: 3 } } });
  const result = await call("update_interaction_profile", { id: "poco-teste", etag: "2", document: { id: "poco-teste" } });
  assert.equal(calls[0].method, "PUT");
  assert.equal(calls[0].url, "/api/interaction-profiles/poco-teste");
  assert.equal(calls[0].ifMatch, '"2"');
  assert.equal(result.isError, true);
  assert.equal(text(result).code, "stale_etag");
  assert.equal(text(result).currentRevision, 3);
  assert.equal(text(result).document.revision, 3);
});

test("validação de perfil preserva os erros por campo e não grava", async () => {
  responder = () => ({ status: 422, body: { valid: false, code: "invalid_profile", errors: [{ path: "slots[0].use", code: "required", message: "Falta o ponto de uso." }] } });
  const result = await call("validate_interaction_profile", { document: { schemaVersion: 1 } });
  assert.equal(calls[0].url, "/api/interaction-profiles/validate");
  assert.equal(text(result).errors[0].path, "slots[0].use");
  assert.equal(result.isError, true);
});

test("captura de perfil pede revisão, slot e instante e devolve a imagem com os metadados", async () => {
  const meta = { profileId: "poco-teste", profileRevision: 2, slotId: "s1", catalogGenerationId: "g".repeat(32), timeSeconds: 1.5, cameraPreset: "context", width: 320, height: 320 };
  responder = () => ({ status: 201, body: { ...meta, pngBase64: png(320, 320).toString("base64") } });
  const result = await call("capture_interaction_profile", { id: "poco-teste", revision: 2, slotId: "s1", timeSeconds: 1.5, width: 320, height: 320 });
  assert.equal(calls[0].url, "/api/interaction-profiles/poco-teste/capture");
  assert.deepEqual(calls[0].body, { revision: 2, slotId: "s1", timeSeconds: 1.5, cameraPreset: "context", width: 320, height: 320 });
  assert.equal(result.content.find(item => item.type === "image").mimeType, "image/png");
  assert.equal(text(result).profileRevision, 2);
  assert.equal(text(result).slotId, "s1");
  assert.equal(text(result).pngBase64, undefined, "o PNG vai como imagem, não como texto");
});

test("pedido de aplicação delega à ponte com If-Match e nunca importa", async () => {
  responder = () => ({ status: 202, body: { requestId: "r1", status: "pending" } });
  const result = await call("request_interaction_apply", { id: "poco-teste", etag: '"2"', dryRun: true, destinationPath: "Assets/X.prefab" });
  assert.equal(calls[0].url, "/api/interaction-profiles/poco-teste/apply-request");
  assert.equal(calls[0].ifMatch, '"2"');
  assert.deepEqual(calls[0].body, { dryRun: true, destinationPath: "Assets/X.prefab" });
  assert.equal(text(result).resultStatus, "pending");
});

test("busca de objetos cruza o catálogo do Unity com os perfis salvos e explica a ausência", async () => {
  responder = ({ url }) => url.startsWith("/api/authoring/sources")
    ? { status: 200, body: { generationId: "g".repeat(32), items: [], interactionObjects: [
      { prefabGuid: "a".repeat(32), fileId: "1", name: "BenchProvisional", displayPath: "A/Bench.prefab", status: "ok", slots: [{ slotId: "sit_left" }], visual: { glb: "x.glb" } }] } }
    : { status: 200, body: { items: [{ id: "banco", revision: 4, objectDisplayPath: "A/Bench.prefab" }] } };
  const found = text(await call("search_interaction_objects", { query: "bench" }));
  assert.equal(found.items[0].profiles[0].id, "banco");
  assert.deepEqual(found.items[0].slots, ["sit_left"]);
  assert.equal(found.items[0].hasVisual, true);
  const none = text(await call("search_interaction_objects", { query: "inexistente" }));
  assert.equal(none.total, 0);
  assert.match(none.diagnostic, /exporte pelo Unity/);
});

test("entrada inválida de perfil é recusada pelo schema e não chega ao estúdio", async () => {
  responder = () => ({ status: 200, body: {} });
  assert.equal((await call("get_interaction_profile", { id: "../x" })).isError, true);
  assert.equal((await call("capture_interaction_profile", { id: "banco", revision: 0, slotId: "s", width: 640, height: 480 })).isError, true);
  assert.equal((await call("update_interaction_profile", { id: "banco", etag: "abc", document: {} })).isError, true);
  assert.equal(calls.length, 0);
});
