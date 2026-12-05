// Re-baseline de ações (spec 131, T005) contra o Studio em execução (Docker, /avancado).
// Uso: node ui-action-rebaseline.check.mjs [url]
// Cria uma ação v4 com um clipe real do catálogo e a abre na biblioteca. Como o catálogo real não pode ser
// regenerado no check, o navegador recebe por page.route um /api/source-catalog com geração nova e (a) os mesmos
// ativos: a ação aparece sem "Referência obsoleta", abre e salvar sem mudança mantém a revisão; (b) sem o clipe
// usado: a ação aparece obsoleta com o motivo do segmento. O campo `stale`/`staleReason` da lista é calculado com o
// mesmo predicado do servidor (action-catalog-compat.js) sobre o catálogo servido. Ao fim apaga a ação criada.
// A chave vem de STUDIO_AGENT_TOKEN ou de .env.studio; nunca é impressa.
import { chromium } from "playwright-core";
import { openAdd, openDetails } from "./ui-action-panel.mjs";
import { removeTestActions } from "./check-cleanup.mjs";
import { catalogCompatibility } from "./action-catalog-compat.js";
import { existsSync, readFileSync } from "node:fs";
import { randomUUID } from "node:crypto";

const url = (process.argv[2] ?? "http://127.0.0.1:18009/avancado").replace(/#.*$/, "");
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(".env.studio", "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
const results = [];
const check = (name, ok, detail = "") => { results.push({ ok: Boolean(ok) }); console.log(`${ok ? "ok  " : "FAIL"} ${name}${detail ? " — " + detail : ""}`); };
const api = (path, init = {}) => fetch(new URL(path, url), { ...init, headers: { authorization: "Bearer " + token, ...(init.headers ?? {}) } });
const json = async (path) => (await api(path)).json();

// Cenários de catálogo servido ao navegador: "same" troca só a geração; "removed" também tira o clipe da ação.
let scenario = { generation: null, removeClipId: null };
const servedCatalog = (real) => {
  const catalog = { ...real, generationId: scenario.generation, items: real.items.filter(item => item.id !== scenario.removeClipId) };
  return catalog;
};

const real = await json("/api/source-catalog");
const model = real.items.find(item => item.type === "model" && item.status === "ready");
const clip = real.items.find(item => item.type === "animation" && item.status === "ready" && item.loop !== true &&
  item.character?.guid === model?.guid && item.character?.localFileId === model?.localFileId && item.rigSignature === model?.rigSignature);
check("catálogo real tem rig e clipe pronto para o check", Boolean(model && clip), model && clip ? "" : "nenhum par rig/clipe encontrado");
if (!model || !clip) process.exit(1);

// Ação v4 mínima com um segmento de clipe real (sem prop): a geração gravada é a atual do catálogo real.
const name = "Rebaseline 131 check " + randomUUID().slice(0, 8);
const draft = {
  schemaVersion: 4, id: randomUUID(), name, catalogGenerationId: real.generationId,
  rig: { guid: model.guid, localFileId: model.localFileId, signature: model.rigSignature },
  segments: [{ id: randomUUID(), clip: { guid: clip.guid, localFileId: clip.localFileId }, durationSeconds: clip.durationSeconds,
    playback: "once", speed: 1, phase: "execute" }],
  prop: null, events: [], repeat: { mode: "once", count: null, stop: null },
};
const created = await api("/api/actions", { method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify(draft) });
check("ação de teste criada pela API", created.status === 201, `status ${created.status}`);
if (created.status !== 201) process.exit(1);
const saved = await created.json();
const createdIds = [saved.id];

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
await context.addInitScript(value => { sessionStorage.setItem("freyja-studio-authoring", value); }, token);
const page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.message));

// Mock: catálogo servido com a geração do cenário; a lista recebe stale/staleReason do predicado do servidor.
await page.route(target => new URL(target).pathname === "/api/source-catalog", async route => {
  if (route.request().method() !== "GET") return route.continue();
  const response = await route.fetch();
  await route.fulfill({ response, json: servedCatalog(await response.json()) });
});
await page.route(target => new URL(target).pathname === "/api/actions", async route => {
  if (route.request().method() !== "GET") return route.continue();
  const response = await route.fetch();
  const body = await response.json();
  const document = await json("/api/actions/" + saved.id);
  const compat = catalogCompatibility(document, servedCatalog(real));
  body.items = body.items.map(item => (item.id === saved.id
    ? { ...item, stale: !compat.compatible, staleReason: compat.compatible ? null : compat.reason } : item));
  await route.fulfill({ response, json: body });
});

async function openLibrary() {
  await page.goto(url + "#acao");
  await page.waitForFunction(() => document.querySelector("main")?.dataset.activeWorkspace === "action", null, { timeout: 20000 });
  await openDetails(page, "actionOpen");
  await page.fill("#actionLibraryQuery", name);
  await page.waitForSelector(`#actionLibraryList li[data-action-id="${saved.id}"]`, { timeout: 20000 });
}

// Cenário 1: geração nova com os mesmos ativos.
scenario = { generation: "e".repeat(32), removeClipId: null };
await openLibrary();
const row = page.locator(`#actionLibraryList li[data-action-id="${saved.id}"]`);
check("geração nova com os mesmos ativos: ação não aparece como obsoleta",
  (await row.locator(".action-library-stale").count()) === 0);
await row.getByRole("button", { name: `Abrir ${name}` }).click();
await page.waitForFunction(() => document.querySelector("#actionComposerStatus")?.textContent.startsWith("Ação aberta"), null, { timeout: 20000 })
  .catch(() => {});
const opened = await page.textContent("#actionComposerStatus");
check("ação abre na geração nova", opened.startsWith("Ação aberta"), opened.slice(0, 120));
check("nome da ação aberto confere", (await page.inputValue("#actionName")) === name);
await page.click("#saveAction");
await page.waitForFunction(() => document.querySelector("#actionComposerStatus")?.textContent.startsWith("Salvo"), null, { timeout: 30000 })
  .catch(() => {});
const savedStatus = await page.textContent("#actionComposerStatus");
const expectedPrefix = `revisão ${saved.revision.slice(0, 12)}`;
check("salvar sem mudança mantém a mesma revisão", savedStatus.includes(expectedPrefix), savedStatus.slice(0, 120));
const afterSave = await json("/api/actions/" + saved.id);
check("documento gravado mantém a revisão e a geração antiga", afterSave.revision === saved.revision && afterSave.catalogGenerationId === saved.catalogGenerationId);

// Cenário 2: o clipe usado sai do catálogo: obsoleta com o motivo do segmento.
scenario = { generation: "d".repeat(32), removeClipId: clip.id };
await openLibrary();
const staleRow = page.locator(`#actionLibraryList li[data-action-id="${saved.id}"]`);
const staleText = await staleRow.locator(".action-library-stale").textContent().catch(() => "");
check("clipe removido: ação aparece obsoleta com o motivo do segmento",
  /Referência obsoleta: Clipe do segmento 1 não existe mais no catálogo atual\./.test(staleText), staleText.slice(0, 160));

for (const line of await removeTestActions(new URL(url).origin, token, createdIds)) console.log("limpeza:", line);
check("sem erros de página", errors.length === 0, errors.join(" | "));
await browser.close();
const failed = results.filter(r => !r.ok).length;
console.log(`\n${results.length - failed}/${results.length} verificações passaram.`);
process.exit(failed ? 1 : 0);
