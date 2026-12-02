// Smoke das ferramentas de ação pelo serviço mcp do Docker (stdio, cliente SDK real).
// Cria duas ações de teste em Studio/Actions/Definitions e as apaga ao final com delete_action (spec 117).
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
const reference = payload(await call("get_action", { id: "00d01a44-e3a4-4ae1-804e-c5349822e788" }));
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

// Spec 129 (T007): adicionar template pelo MCP. A ação de referência é v4; convertemos a cópia para v5 (sem prop)
// e adicionamos o clip "Pescar com vara" (loop) na Execução, pelo mesmo caminho da aba Ação.
const templateId = randomUUID();
const v5Copy = { ...current, id: templateId, name: "Smoke MCP 129 template", schemaVersion: 5, prop: null, events: [],
  segments: current.segments.map(segment => ({ ...segment, phase: segment.phase ?? "execute", speed: 1, clipIn: 0, clipOut: segment.durationSeconds, transitionIn: { kind: "cut" } })) };
const made = payload(await call("create_action", { document: v5Copy }));
check("criar cópia v5 sem prop para o template", made.status === 201, `status ${made.status}`);
const madeEtag = payload(await call("get_action", { id: templateId })).etag;
const before = payload(await call("get_action", { id: templateId })).segments.length;
const added = payload(await call("add_template_to_action", { id: templateId, etag: madeEtag, template: "Pescar_com_vara.tooluse", mode: "clip", phase: "execute" }));
check("adicionar template (clip na Execução) pelo MCP", added.status === 200 && added.segments.length === before + 1 && added.segments.some(s => s.source?.kind === "tooluse"),
  added.error ? added.error : `segmentos ${before} → ${added.segments?.length}`);
const etagNow = payload(await call("get_action", { id: templateId })).etag;
const refusedPhase = payload(await call("add_template_to_action", { id: templateId, etag: etagNow, template: "Pescar_com_vara.tooluse", mode: "clip", phase: "enter" }));
check("loop fora da Execução é recusado pelo MCP com motivo", refusedPhase.status === 422 && /Execução/.test(refusedPhase.error ?? ""), refusedPhase.error ?? `status ${refusedPhase.status}`);
const cleanEtag = payload(await call("get_action", { id: templateId })).etag;
const removedTemplate = payload(await call("delete_action", { id: templateId, etag: cleanEtag }));
check("apagar ação do template de teste", removedTemplate.status === 200, `status ${removedTemplate.status}`);

// Spec 128 (T008): deslocamento "Ir até" pelo MCP (schema v6; sem ferramenta nova). Clips da referência, goto entre eles.
const clipOf = (segment, phase) => ({ ...segment, phase, speed: 1, clipIn: 0, clipOut: segment.durationSeconds, transitionIn: { kind: "cut" } });
const gotoStepId = randomUUID();
const gotoId128 = randomUUID();
const { revision: _rev128, ...gotoBase } = current;
const gotoDoc = { ...gotoBase, id: gotoId128, name: "Smoke MCP 128 deslocamento", schemaVersion: 6, prop: null, events: [],
  repeat: { mode: "once", count: null, stop: null },
  segments: [clipOf(current.segments[0], "execute"), { id: gotoStepId, kind: "goto", phase: "execute", destination: { role: "delivery_target" }, previewSeconds: 3 }, clipOf(current.segments[1], "execute")] };
const gotoCreate = payload(await call("create_action", { document: gotoDoc }));
check("criar ação v6 com deslocamento pelo MCP", gotoCreate.status === 201 && gotoCreate.schemaVersion === 6, `status ${gotoCreate.status}`);
const gotoAdjacent = payload(await call("validate_action", { document: { ...gotoDoc, id: randomUUID(), segments: [gotoDoc.segments[0], gotoDoc.segments[1], { ...gotoDoc.segments[1], id: randomUUID() }] } }));
check("dois deslocamentos seguidos recusados pelo MCP com campo", gotoAdjacent.status === 422 && gotoAdjacent.field === "segments[2]", `campo ${gotoAdjacent.field}`);
const gotoUnknown = payload(await call("validate_action", { document: { ...gotoDoc, id: randomUUID(), segments: [gotoDoc.segments[0], { ...gotoDoc.segments[1], destination: { location: "nao_existe_128" } }, gotoDoc.segments[2]] } }));
check("local inexistente recusado pelo MCP com campo", gotoUnknown.status === 422 && /destination/.test(gotoUnknown.field ?? ""), `campo ${gotoUnknown.field}`);
const gotoCapture = payload(await call("capture_action", { id: gotoId128, revision: gotoCreate.revision, point: { phase: "execute", localTime: current.segments[0].durationSeconds + 1 }, cameraPreset: "context", width: 320, height: 320 }));
check("captura num instante dentro do deslocamento", gotoCapture.status === 201, `status ${gotoCapture.status}${gotoCapture.error ? " · " + gotoCapture.error : ""}`);
const gotoEtag = payload(await call("get_action", { id: gotoId128 })).etag;
const gotoRemoved = payload(await call("delete_action", { id: gotoId128, etag: gotoEtag }));
check("apagar ação do deslocamento de teste", gotoRemoved.status === 200, `status ${gotoRemoved.status}`);

// Guarda de exclusão (spec 117): a ação real é publicada e importada, então a exclusão precisa ser recusada.
const realEtag = payload(await call("get_action", { id: "00d01a44-e3a4-4ae1-804e-c5349822e788" })).etag;
const refused = payload(await call("delete_action", { id: "00d01a44-e3a4-4ae1-804e-c5349822e788", etag: realEtag }));
check("excluir ação publicada e importada é recusado (409)", refused.status === 409 && refused.field === "published", `campo ${refused.field}`);

// Limpeza: as ações deste smoke são apagadas pelo próprio MCP com a revisão atual.
for (const [label, target] of [["cópia", duplicated.id], ["original", newId]]) {
  const etag = payload(await call("get_action", { id: target })).etag;
  const removed = payload(await call("delete_action", { id: target, etag }));
  check(`apagar ${label} de teste`, removed.status === 200 && removed.deleted === true, `status ${removed.status}`);
}
const remaining = payload(await call("list_actions", { query: "Smoke MCP 116", limit: 50 }));
check("listagem não mostra mais as ações de teste", !remaining.items.some(item => item.id === newId || item.id === duplicated.id));

await client.close();
const failed = results.filter(result => !result.ok).length;
console.log(`${results.length - failed}/${results.length} verificações ok`);
process.exit(failed ? 1 : 0);
