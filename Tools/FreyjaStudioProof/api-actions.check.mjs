// Verificação do contrato /api/actions v1/v2 contra um Studio em execução (spec 107, T032).
// Uso: node api-actions.check.mjs [url]   (credencial: STUDIO_AGENT_TOKEN ou .env.studio)
import { readFileSync, existsSync } from "node:fs";
import { randomUUID } from "node:crypto";

const base = (process.argv[2] ?? "http://127.0.0.1:18009/").replace(/\/?#.*$|\/$/, "");
const token = process.env.STUDIO_AGENT_TOKEN ?? (existsSync(".env.studio")
  ? readFileSync(".env.studio", "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim() : undefined);
if (!token) { console.log("BLOQUEIO: sem STUDIO_AGENT_TOKEN"); process.exit(2); }
const results = [];
const check = (name, ok, detail = "") => results.push({ name, ok: Boolean(ok), detail });
const api = async (method, path, body, headers = {}) => {
  const res = await fetch(base + path, {
    method,
    headers: { authorization: "Bearer " + token, "content-type": "application/json", ...headers },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  let json = null;
  try { json = await res.json(); } catch {}
  return { status: res.status, etag: res.headers.get("etag"), json };
};

const catalog = (await api("GET", "/api/source-catalog")).json;
const pick = name => catalog.items.find(i => i.type === "animation" && i.status === "ready" && i.name === name);
const clips = ["Armature|PickUp_Table", "Armature|Interact", "Armature|Punch_Jab"].map(pick);
if (clips.some(c => !c)) { console.log("BLOQUEIO: clips prontos ausentes"); process.exit(2); }
const rig = { ...clips[0].character, signature: clips[0].rigSignature };
const segment = clip => ({ id: randomUUID(), clip: { ...clip.sourceAsset }, durationSeconds: clip.durationSeconds, playback: "once", speed: 1 });
const stamp = new Date().toISOString().slice(0, 19);
const doc = {
  schemaVersion: 2, id: randomUUID(), name: `Validação 107 T032 ${stamp}`,
  catalogGenerationId: catalog.generationId, rig, segments: clips.map(segment),
};

const created = await api("POST", "/api/actions", doc);
check("POST v2 três segmentos → 201", created.status === 201 && created.etag, `${created.status} ${created.etag ?? ""}`);
const read = await api("GET", `/api/actions/${doc.id}`);
check("GET reabre ordem e IDs", read.status === 200 &&
  read.json.segments.map(s => s.id).join() === doc.segments.map(s => s.id).join() && read.etag === created.etag);
const reordered = { ...read.json, segments: [read.json.segments[2], read.json.segments[0], read.json.segments[1]] };
delete reordered.revision;
const put = await api("PUT", `/api/actions/${doc.id}`, reordered, { "if-match": created.etag });
check("PUT reordena com If-Match → 200 e nova revisão", put.status === 200 && put.etag !== created.etag, `${put.status}`);
const stale = await api("PUT", `/api/actions/${doc.id}`, { ...reordered, name: reordered.name + " (stale)" }, { "if-match": created.etag });
check("PUT com ETag obsoleto → 412", stale.status === 412, `${stale.status}`);
const noMatch = await api("PUT", `/api/actions/${doc.id}`, reordered);
check("PUT sem If-Match → 428", noMatch.status === 428, `${noMatch.status}`);
const after = await api("GET", `/api/actions/${doc.id}`);
check("conflito não sobrescreve a revisão válida", after.etag === put.etag &&
  after.json.segments.map(s => s.id).join() === reordered.segments.map(s => s.id).join() && !after.json.name.endsWith("(stale)"));
const revision = after.json.revision;
const exported = await api("GET", `/api/actions/${doc.id}/export?revision=${encodeURIComponent(revision)}`);
check("export da revisão atual → 200", exported.status === 200, `${exported.status}`);
const oldExport = await api("GET", `/api/actions/${doc.id}/export?revision=${encodeURIComponent(JSON.parse(created.etag))}`);
check("export de revisão antiga → 409", oldExport.status === 409, `${oldExport.status}`);

const invalid = async (name, mutate) => {
  const d = structuredClone(doc); d.id = randomUUID(); mutate(d);
  const v = await api("POST", "/api/actions/validate", d);
  const c = await api("POST", "/api/actions", d);
  const g = await api("GET", `/api/actions/${d.id}`);
  check(`inválido: ${name} → 422 e nada gravado`, v.status === 422 && c.status === 422 && g.status === 404,
    `${v.status}/${c.status}/${g.status} ${v.json?.field ?? v.json?.error?.field ?? ""}`);
};
await invalid("ID de segmento duplicado", d => { d.segments[1].id = d.segments[0].id; });
await invalid("lista vazia", d => { d.segments = []; });
await invalid("quatro segmentos", d => { d.segments.push(segment(clips[0])); });
await invalid("referência inexistente", d => { d.segments[2].clip.localFileId = "123"; });
await invalid("duração divergente", d => { d.segments[1].durationSeconds = 1.5; });
await invalid("rig diferente", d => { d.rig.signature = "0".repeat(64); });
const dup = await api("POST", "/api/actions", { ...doc, name: "dup" });
check("POST com ID repetido → 409", dup.status === 409, `${dup.status}`);
const valid = await api("POST", "/api/actions/validate", { ...doc, id: randomUUID() });
check("validate de documento válido → 200", valid.status === 200 && valid.json?.valid === true, `${valid.status}`);

// Regressão v1: um segmento.
const v1 = {
  schemaVersion: 1, id: randomUUID(), name: `Validação 107 v1 ${stamp}`,
  catalogGenerationId: catalog.generationId, rig, segments: [segment(clips[0])],
};
const v1c = await api("POST", "/api/actions", v1);
const v1r = await api("GET", `/api/actions/${v1.id}`);
const v1body = { ...v1r.json, name: v1r.json?.name + " editada" }; delete v1body.revision;
const v1u = await api("PUT", `/api/actions/${v1.id}`, v1body, { "if-match": v1r.etag });
check("v1: criar, ler e atualizar", v1c.status === 201 && v1r.json?.schemaVersion === 1 && v1u.status === 200,
  `${v1c.status}/${v1r.status}/${v1u.status} ${JSON.stringify(v1c.json?.error ?? v1c.json?.errors ?? "").slice(0, 160)}`);

for (const r of results) console.log(`${r.ok ? "ok  " : "FAIL"} ${r.name}${r.detail ? " — " + r.detail : ""}`);
console.log(`\nAções criadas: v2 ${doc.id}, v1 ${v1.id}`);
const failed = results.filter(r => !r.ok).length;
console.log(`${results.length - failed}/${results.length} verificações passaram.`);
process.exit(failed ? 1 : 0);
