// T004e: as ferramentas de encaixe pelo serviço mcp (HTTP por padrão; --transport=stdio para o modo sob demanda).
// Cobre leitura, validação e captura de rascunho (sem gravar encaixe). Criar, atualizar e exportar
// encaixe são cobertos pelos testes de rota do server.test.mjs.
import { mkdirSync, writeFileSync } from "node:fs";
import { connectMcp } from "./mcp-connect.mjs";

const { client, mode } = await connectMcp();
const results = [];
const check = (name, ok, detail = "") => { results.push(ok); console.log((ok ? "ok    " : "FALHA ") + name + (detail ? " · " + detail : "")); };
const parse = result => JSON.parse(result.content.find(item => item.type === "text").text);
const call = (name, args) => client.callTool({ name, arguments: args }).catch(error => ({ isError: true, content: [{ type: "text", text: error.message }] }));

const { tools } = await client.listTools();
const expected = ["search_catalog", "search_assets", "inspect_sample", "get_attachment", "validate_attachment",
  "create_attachment", "update_attachment", "export_attachment", "capture_attachment"];
check(`${mode}: nove ferramentas de encaixe listadas`, expected.every(name => tools.some(tool => tool.name === name)), `${tools.length} no total`);

const catalog = parse(await call("search_catalog", {}));
check(`${mode}: search_catalog`, catalog.status === 200 && catalog.samples.length > 0);
const assets = parse(await call("search_assets", { query: "Punch" }));
check(`${mode}: search_assets`, assets.status === 200);
const inspected = parse(await call("inspect_sample", { sampleId: "collect_water" }));
check(`${mode}: inspect_sample`, inspected.status === 200 && inspected.manifest);
const missing = parse(await call("get_attachment", { id: "00000000-0000-4000-8000-000000000000" }));
check(`${mode}: get_attachment inexistente recusado`, missing.status === 404 && missing.code === "not_found");

const manifest = inspected.manifest;
const selection = { sampleId: "collect_water", generationId: manifest.generationId, clipId: manifest.clips[0].id,
  propId: manifest.props[0].id, hand: "RightHand" };
const validated = parse(await call("validate_attachment", selection));
check(`${mode}: validate_attachment sem gravar`, validated.status === 200 && validated.valid === true);

const image = await call("capture_attachment", { origin: "draft", sampleId: "collect_water", generationId: manifest.generationId,
  draft: { clipId: manifest.clips[0].id, propId: manifest.props[0].id, hand: "RightHand" }, clipId: manifest.clips[0].id,
  timeSeconds: 0.4, cameraPreset: "detail", width: 640, height: 480 });
const png = image.content?.find(item => item.type === "image");
check(`${mode}: capture_attachment devolve image/png`, !image.isError && png?.mimeType === "image/png");
if (png) {
  mkdirSync("/tmp/freyja-evidence", { recursive: true });
  writeFileSync(`/tmp/freyja-evidence/mcp-attachment-${mode}.png`, Buffer.from(png.data, "base64"));
}

await client.close();
const failed = results.filter(ok => !ok).length;
console.log(`${results.length - failed}/${results.length} verificações ok`);
process.exit(failed ? 1 : 0);
