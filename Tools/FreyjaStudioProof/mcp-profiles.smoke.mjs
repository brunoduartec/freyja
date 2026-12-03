// Smoke da spec 134 (T002/T003): perfil de interação de ponta a ponta pelo MCP real (stdio), contra um servidor próprio com
// dados temporários (STUDIO_DATA_ROOT) e os previews reais do projeto. Cria, valida, captura (Chrome), edita com ETag e confere o 412.
// Não pede aplicação no Unity (a ponte é do projeto real). Sai com 2 quando faltam previews/Chrome (bloqueio, não falha).
// Uso: node mcp-profiles.smoke.mjs [pastaDeEvidencias]
import { spawn } from "node:child_process";
import { existsSync, mkdirSync, readFileSync, writeFileSync } from "node:fs";
import { mkdtemp, rm, realpath } from "node:fs/promises";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { Client } from "@modelcontextprotocol/sdk/client/index.js";
import { StdioClientTransport } from "@modelcontextprotocol/sdk/client/stdio.js";

const here = dirname(fileURLToPath(import.meta.url));
const evidence = process.argv[2] ?? null;
const port = process.env.STUDIO_SMOKE_PORT ?? "18144";
const TOKEN = "smoke-134-" + Math.random().toString(16).slice(2);
const previews = join(here, "previews");
if (!existsSync(join(previews, "source-catalog.json")) || !existsSync(join(previews, "interaction-catalog.json"))) {
  console.log("Bloqueio: previews/source-catalog.json ou interaction-catalog.json ausentes (exporte pelo Unity).");
  process.exit(2);
}
const results = [];
const check = (name, ok, detail = "") => { results.push(Boolean(ok)); console.log((ok ? "ok    " : "FALHA ") + name + (detail ? " · " + detail : "")); };

const dataRoot = await mkdtemp(join(await realpath(tmpdir()), "freyja-134-smoke-"));
const server = spawn(process.execPath, [join(here, "server.mjs")], { cwd: here, stdio: "ignore",
  env: { ...process.env, PORT: port, STUDIO_AGENT_TOKEN: TOKEN, STUDIO_DATA_ROOT: dataRoot } });
let client;
try {
  for (let attempt = 0; attempt < 40; attempt += 1) {
    if (await fetch(`http://127.0.0.1:${port}/`).then(() => true, () => false)) break;
    await new Promise(resolve => setTimeout(resolve, 250));
  }
  client = new Client({ name: "smoke-134", version: "1.0.0" });
  await client.connect(new StdioClientTransport({ command: process.execPath, args: [join(here, "mcp-server.mjs")], stderr: "ignore",
    env: { ...process.env, STUDIO_URL: `http://127.0.0.1:${port}`, STUDIO_AGENT_TOKEN: TOKEN } }));
  const payload = result => JSON.parse(result.content.find(item => item.type === "text").text);
  const image = result => result.content.find(item => item.type === "image");
  const call = (name, args) => client.callTool({ name, arguments: args }).catch(error => ({ isError: true, content: [{ type: "text", text: error.message }] }));
  if (evidence) mkdirSync(evidence, { recursive: true });

  const objects = payload(await call("search_interaction_objects", { query: "bench" }));
  const bench = objects.items?.[0];
  check("agente encontra o banco no catálogo do Unity", Boolean(bench) && bench.slots.length >= 1, bench ? `${bench.name}, slots ${bench.slots.join(",")}` : JSON.stringify(objects));
  if (!bench) throw new Error("Sem banco no catálogo.");
  const interaction = payload(await call("get_interaction_catalog", {}));
  const actionId = Object.keys(interaction.actions).find(id => interaction.actions[id].capability === "sit");
  check("catálogo de interação traz uma ação com capability sit", Boolean(actionId), actionId);
  const source = JSON.parse(readFileSync(join(previews, "source-catalog.json"), "utf8")).interactionObjects.find(entry => entry.prefabGuid === bench.prefabGuid);
  const slots = source.slots.map(slot => ({
    slotId: slot.slotId, activityIds: ["studio_sentar_banco"], action: { id: actionId, revision: String(interaction.actions[actionId].revision) },
    approach: { position: slot.approach.position, rotation: slot.approach.rotation }, use: { position: slot.pose.position, rotation: slot.pose.rotation },
  }));
  const document = { schemaVersion: 1, id: "smoke-banco", name: "Banco (smoke 134)",
    object: { prefabGuid: source.prefabGuid, fileId: source.fileId, displayPath: source.displayPath }, slots };

  const validated = payload(await call("validate_interaction_profile", { document }));
  check("validação sem gravar", validated.valid === true, JSON.stringify(validated.errors ?? []));
  const created = payload(await call("create_interaction_profile", { document }));
  check("perfil criado pelo MCP na revisão 1", created.status === 201 && created.revision === 1, `etag ${created.etag}`);
  const listed = payload(await call("list_interaction_profiles", { query: "smoke" }));
  check("lista mostra o perfil criado", listed.items?.some(item => item.id === "smoke-banco"));

  for (const [label, args] of [["contexto", { cameraPreset: "context", timeSeconds: 0 }], ["slot em 3 s", { cameraPreset: "slot", timeSeconds: 3 }]]) {
    const response = await call("capture_interaction_profile", { id: "smoke-banco", revision: 1, slotId: slots[0].slotId, width: 960, height: 640, ...args });
    const meta = payload(response);
    check(`captura ${label}`, !response.isError && image(response)?.mimeType === "image/png" && meta.profileRevision === 1 && meta.slotId === slots[0].slotId &&
      /^[a-f0-9]{32}$/.test(meta.catalogGenerationId) && meta.timeSeconds === args.timeSeconds,
      response.isError ? JSON.stringify(meta) : `malha ${meta.meshShown ? "sim" : "não"}, frente ${JSON.stringify(meta.useFront?.map(v => +v.toFixed(2)))}, dentro ${meta.facesInsideObject}`);
    if (evidence && image(response)) writeFileSync(join(evidence, `perfil-${label.replace(/\W+/g, "-")}.png`), Buffer.from(image(response).data, "base64"));
  }
  const unknownSlot = await call("capture_interaction_profile", { id: "smoke-banco", revision: 1, slotId: "nao_existe", width: 640, height: 480 });
  check("slot inexistente: erro por campo, sem imagem", unknownSlot.isError && payload(unknownSlot).field === "slotId" && !image(unknownSlot));
  const late = await call("capture_interaction_profile", { id: "smoke-banco", revision: 1, slotId: slots[0].slotId, width: 640, height: 480, timeSeconds: 600 });
  check("instante fora da ação: erro claro", late.isError && /janela|tempo/i.test(JSON.stringify(payload(late))), JSON.stringify(payload(late)).slice(0, 120));

  // Edição: o agente muda o ponto de uso em 5 cm; uma segunda gravação com a mesma ETag recebe 412 com o documento atual.
  const current = payload(await call("get_interaction_profile", { id: "smoke-banco" }));
  const { status: _s, etag, resultStatus: _r, revision: _v, ...edited } = current;
  edited.slots = edited.slots.map((slot, index) => index === 0 ? { ...slot, use: { ...slot.use, position: [slot.use.position[0] + 0.05, slot.use.position[1], slot.use.position[2]] } } : slot);
  const updated = payload(await call("update_interaction_profile", { id: "smoke-banco", etag, document: edited }));
  check("edição com ETag atual sobe para a revisão 2", updated.status === 200 && updated.revision === 2);
  const conflict = await call("update_interaction_profile", { id: "smoke-banco", etag, document: edited });
  check("segunda gravação com a ETag antiga: 412 com o documento atual", conflict.isError && payload(conflict).code === "stale_etag" && payload(conflict).document?.revision === 2);
  const stale = await call("capture_interaction_profile", { id: "smoke-banco", revision: 1, slotId: slots[0].slotId, width: 640, height: 480 });
  check("captura da revisão antiga é recusada", stale.isError && payload(stale).currentRevision === 2);
  const exported = payload(await call("export_interaction_profile", { id: "smoke-banco", revision: 2 }));
  check("exportação da revisão atual", exported.status === 200 && exported.revision === 2);
} catch (error) {
  check("execução sem exceção", false, error.message);
} finally {
  await client?.close();
  server.kill();
  await rm(dataRoot, { recursive: true, force: true });
}
const failed = results.filter(ok => !ok).length;
console.log(`${results.length - failed}/${results.length} verificações ok`);
process.exit(failed ? 1 : 0);
