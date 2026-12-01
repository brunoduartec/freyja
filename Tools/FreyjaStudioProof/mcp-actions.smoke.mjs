// Smoke das ferramentas de ação pelo serviço mcp do Docker (stdio, cliente SDK real).
// Cria duas ações de teste em Studio/Actions/Definitions: a limpeza é manual (não há ferramenta de exclusão).
import { randomUUID } from "node:crypto";
import { connectMcp } from "./mcp-connect.mjs";

// Padrão: HTTP no serviço mcp de pé (docker compose up -d). Use --transport=stdio para o modo sob demanda.
const { client, mode } = await connectMcp();
console.log("transporte:", mode);

const results = [];
const check = (name, ok, detail = "") => { results.push({ name, ok }); console.log((ok ? "ok    " : "FALHA ") + name + (detail ? " · " + detail : "")); };
const payload = result => JSON.parse(result.content.find(item => item.type === "text").text);
const call = (name, args) => client.callTool({ name, arguments: args }).catch(error => ({ isError: true, content: [{ type: "text", text: error.message }] }));

// Modelo: a ação de referência da 115 (v4, prop, until_stop), lida pelo próprio MCP.
const reference = payload(await call("get_action", { id: "a6d89b19-2376-4715-9bde-2bd8d20c3964" }));
const { status: _s, etag: _e, resultStatus: _r, ...referenceDocument } = reference;
const newId = randomUUID();

const created = await call("create_action", { document: { ...referenceDocument, id: newId, name: "Smoke MCP 116" } });
const createdBody = payload(created);
check("criar ação v4 pelo MCP", !created.isError && createdBody.status === 201, `status ${createdBody.status}`);

const readBack = payload(await call("get_action", { id: newId }));
check("ler a ação criada", readBack.id === newId && readBack.name === "Smoke MCP 116", `revisão ${String(readBack.revision).slice(0, 12)}`);

const currentEtag = payload(await call("get_action", { id: newId })).etag;
const { status: _s2, etag: _e2, resultStatus: _r2, ...current } = readBack;
const updated = await call("update_action", { id: newId, etag: currentEtag, document: { ...current, name: "Smoke MCP 116 atualizada" } });
const updatedBody = payload(updated);
check("atualizar com ETag atual", !updated.isError && updatedBody.status === 200, `status ${updatedBody.status}`);

const stale = await call("update_action", { id: newId, etag: currentEtag, document: { ...current, name: "Conflito" } });
const staleBody = payload(stale);
check("conflito com ETag obsoleta recusado", stale.isError === true && staleBody.code === "stale_etag", `código ${staleBody.code}`);

const invalid = await call("validate_action", { document: { ...referenceDocument, id: randomUUID(), schemaVersion: 9 } });
const invalidBody = payload(invalid);
check("entrada inválida recusada com campo", invalid.isError === true && invalidBody.field === "schemaVersion", `código ${invalidBody.code}`);

const duplicated = payload(await call("duplicate_action", { id: newId }));
check("duplicar ação", duplicated.status === 201 && duplicated.id !== newId && duplicated.name === "Smoke MCP 116 atualizada (cópia)", `id ${String(duplicated.id).slice(0, 8)}`);

const exported = payload(await call("export_action", { id: newId, revision: updatedBody.revision }));
check("exportar revisão atual", exported.id === newId && exported.revision === updatedBody.revision);

const listed = payload(await call("list_actions", { query: "Smoke MCP 116", limit: 50 }));
check("listar encontra as ações de teste", listed.items.some(item => item.id === newId) && listed.items.some(item => item.id === duplicated.id));

console.log("\nCriadas nesta execução (limpeza manual):", newId, duplicated.id);
await client.close();
const failed = results.filter(result => !result.ok).length;
console.log(`${results.length - failed}/${results.length} verificações ok`);
process.exit(failed ? 1 : 0);
