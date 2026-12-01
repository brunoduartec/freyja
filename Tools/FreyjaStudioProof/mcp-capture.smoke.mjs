// T013/T014: captura de ação pelo MCP (HTTP) em três instantes × duas câmeras, correção de um evento e nova captura
// com os mesmos parâmetros. Cria uma ação de teste em Studio/Actions/Definitions; a limpeza é manual.
import { createHash, randomUUID } from "node:crypto";
import { mkdirSync, writeFileSync } from "node:fs";
import { connectMcp } from "./mcp-connect.mjs";

const { client, mode } = await connectMcp();
const results = [];
const check = (name, ok, detail = "") => { results.push(ok); console.log((ok ? "ok    " : "FALHA ") + name + (detail ? " · " + detail : "")); };
const payload = result => JSON.parse(result.content.find(item => item.type === "text").text);
const image = result => result.content.find(item => item.type === "image");
const call = (name, args) => client.callTool({ name, arguments: args }).catch(error => ({ isError: true, content: [{ type: "text", text: error.message }] }));
const evidence = "/tmp/freyja-evidence/mcp-capture";
mkdirSync(evidence, { recursive: true });

const reference = payload(await call("get_action", { id: "a6d89b19-2376-4715-9bde-2bd8d20c3964" }));
const { status: _s, etag: _e, resultStatus: _r, ...doc } = reference;
const id = randomUUID();
const created = payload(await call("create_action", { document: { ...doc, id, name: "Captura MCP 116 (teste)" } }));
check(`${mode}: ação de teste criada`, created.status === 201, created.revision.slice(0, 12));

const instants = [
  { label: "entrada", point: { phase: "enter", localTime: 0.2 } },
  { label: "iteracao2", point: { phase: "execute", iteration: 1, localTime: 0.5 } },
  { label: "saida", point: { phase: "exit", localTime: 0.1 } },
];
const cameras = ["context", "detail"];
const hashes = {};
for (const instant of instants) {
  for (const cameraPreset of cameras) {
    const response = await call("capture_action", { id, revision: created.revision, point: instant.point, iterationLimit: 2,
      cameraPreset, width: 640, height: 480 });
    const meta = payload(response);
    const png = image(response);
    const name = `${instant.label}-${cameraPreset}`;
    check(`captura ${name}`, !response.isError && png?.mimeType === "image/png" && meta.resolved?.phase === instant.point.phase,
      `fase ${meta.resolved?.phase}, iteração ${meta.resolved?.iteration}, t=${meta.timeSeconds?.toFixed(3)} s`);
    if (png) {
      writeFileSync(`${evidence}/${name}-antes.png`, Buffer.from(png.data, "base64"));
      hashes[name] = createHash("sha256").update(png.data).digest("hex");
    }
  }
}

// Correção: o attach (início da execução, 0,00 s) passa para 0,05 s; o instante 0,02 s da iteração 0 mostra a diferença.
const probe = { phase: "execute", iteration: 0, localTime: 0.02 };
const before = image(await call("capture_action", { id, revision: created.revision, point: probe, iterationLimit: 2,
  cameraPreset: "detail", width: 640, height: 480 }));
const beforeHash = before ? createHash("sha256").update(before.data).digest("hex") : null;
const current = payload(await call("get_action", { id }));
const { status: _s2, etag, resultStatus: _r2, ...base } = current;
const events = base.events.map(event => event.type === "attach" ? { ...event, localTimeSeconds: event.localTimeSeconds + 0.05 } : event);
const updated = payload(await call("update_action", { id, etag, document: { ...base, events } }));
check("correção do evento salva com ETag", updated.status === 200 && updated.revision !== created.revision, `nova revisão ${updated.revision.slice(0, 12)}`);

const again = await call("capture_action", { id, revision: created.revision, point: instants[1].point, iterationLimit: 2,
  cameraPreset: "detail", width: 640, height: 480 });
check("captura com revisão antiga recusada", again.isError === true && payload(again).code === "stale_revision_or_generation");

for (const cameraPreset of cameras) {
  const response = await call("capture_action", { id, revision: updated.revision, point: probe, iterationLimit: 2,
    cameraPreset, width: 640, height: 480 });
  const png = image(response);
  const name = `iteracao0-0,02s-${cameraPreset}`;
  check(`nova captura ${name} após correção`, !response.isError && png?.mimeType === "image/png");
  if (png && cameraPreset === "detail") {
    writeFileSync(`${evidence}/${name}-depois.png`, Buffer.from(png.data, "base64"));
    check("detalhe muda após a correção do attach", createHash("sha256").update(png.data).digest("hex") !== beforeHash);
  }
}

console.log("\nAção de teste (limpeza manual):", id);
await client.close();
const failed = results.filter(ok => !ok).length;
console.log(`${results.length - failed}/${results.length} verificações ok`);
process.exit(failed ? 1 : 0);
