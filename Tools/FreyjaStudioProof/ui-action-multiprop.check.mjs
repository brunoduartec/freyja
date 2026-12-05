// Verificação de vários props (spec 119, T005/T006) contra o Studio em execução (Docker, /avancado).
// Uso: node ui-action-multiprop.check.mjs [url]
// Monta "Buscar água e pescar" pelos templates Pegar_balde (mão esquerda) e Pescar_com_vara (mão direita),
// salva em v7, reabre pelo ID, confere a lista de instâncias, o seek, a repetição sem acúmulo e as recusas
// da API (4ª instância, IDs repetidos, v1–v4 com props, mesma mão). Ao fim apaga a ação criada.
// A chave vem de STUDIO_AGENT_TOKEN ou de .env.studio; nunca é impressa.
import { chromium } from "playwright-core";
import { openAdd, openDetails } from "./ui-action-panel.mjs";
import { removeTestActions } from "./check-cleanup.mjs";
import { existsSync, readFileSync } from "node:fs";

const url = (process.argv[2] ?? "http://127.0.0.1:18009/avancado").replace(/#.*$/, "");
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(".env.studio", "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
const results = [];
const check = (name, ok, detail = "") => { results.push({ ok: Boolean(ok) }); console.log(`${ok ? "ok  " : "FAIL"} ${name}${detail ? " — " + detail : ""}`); };
const api = (path, init = {}) => fetch(new URL(path, url), { ...init, headers: { authorization: "Bearer " + token, ...(init.headers ?? {}) } });
const json = async (path) => (await api(path)).json();

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
await context.addInitScript(value => { sessionStorage.setItem("freyja-studio-authoring", value); }, token);
const page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.message));
const createdIds = [];

await page.goto(url + "#acao");
await page.waitForFunction(() => document.querySelector("main")?.dataset.activeWorkspace === "action", null, { timeout: 20000 });
await page.waitForFunction(() => document.querySelectorAll("#actionTemplate option").length > 1, null, { timeout: 30000 });

// Montagem: balde (mão esquerda, clip enter) e vara (mão direita, clip execute em loop).
await page.fill("#actionName", "Buscar água e pescar");
await openAdd(page, "template");
await page.selectOption("#actionTemplate", "Pegar_balde.tooluse");
await page.waitForFunction(() => !document.querySelector("#addActionTemplate").disabled, null, { timeout: 20000 });
await openAdd(page, "template");
await page.selectOption("#actionTemplatePhase", "enter");
await openAdd(page, "template");
await page.click("#addActionTemplate");
await page.waitForFunction(() => document.querySelectorAll("#propInstanceList li").length === 1, null, { timeout: 20000 });
check("primeiro template vira a primeira instância (mão esquerda)",
  /mão esquerda/.test(await page.textContent("#propInstanceList li:nth-child(1)")));

await openAdd(page, "template");
await page.selectOption("#actionTemplate", "Pescar_com_vara.tooluse");
await page.waitForFunction(() => !document.querySelector("#addActionTemplate").disabled, null, { timeout: 20000 });
await openAdd(page, "template");
await page.selectOption("#actionTemplatePhase", "execute");
await openAdd(page, "template");
await page.click("#addActionTemplate");
await page.waitForFunction(() => document.querySelectorAll("#propInstanceList li").length === 2, null, { timeout: 20000 });
check("segunda instância sobe para v7 sem confirmação (rodapé e sem aviso)",
  (await page.locator("#propV7Confirm").count()) === 0 && (await page.textContent("#actionVersion")) === "Documento v7",
  await page.textContent("#actionVersion"));
const titles = await page.$$eval("#propInstanceList li", items => items.map(item => item.textContent));
check("lista com duas instâncias, uma por mão", /mão esquerda/.test(titles[0]) && /mão direita/.test(titles[1]), titles.join(" | ").slice(0, 200));
await openDetails(page, "groupProps");
check("aviso de várias instâncias aparece no formulário de prop", await page.isVisible("#propMultiNote"));

// Salvar em v7 e conferir o documento gravado.
await page.click("#saveAction");
await page.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Salvo"), null, { timeout: 30000 })
  .catch(() => {});
const status = await page.textContent("#actionComposerStatus");
check("salva a ação", status.startsWith("Salvo"), status.slice(0, 160));
const actionId = await page.inputValue("#actionIdInput");
createdIds.push(actionId);
const saved = await json("/api/actions/" + actionId);
check("documento gravado em v7 com props[2] e sem prop",
  saved.schemaVersion === 7 && saved.props?.length === 2 && saved.prop === undefined, `v${saved.schemaVersion}, props=${saved.props?.length}`);
check("eventos apontam para as instâncias salvas",
  saved.events.length >= 4 && saved.events.every(event => saved.props.some(prop => prop.id === event.propInstanceId)));

// Reabrir pelo ID na mesma página: a lista volta com as duas instâncias.
await page.reload();
await page.waitForFunction(() => document.querySelectorAll("#actionTemplate option").length > 1, null, { timeout: 30000 });
await page.evaluate(() => { document.getElementById("actionAdvanced").open = true; });
await openDetails(page, "actionOpen"); await openDetails(page, "actionAdvanced");
await page.fill("#actionIdInput", actionId);
await openDetails(page, "actionOpen"); await openDetails(page, "actionAdvanced");
await page.click("#loadAction");
await page.waitForFunction(() => document.querySelectorAll("#propInstanceList li").length === 2, null, { timeout: 20000 })
  .catch(() => {});
check("reabrir mostra as duas instâncias", (await page.$$("#propInstanceList li")).length === 2);

// Seek: o slider de tempo leva o mapa de instâncias ao instante pedido; voltar ao mesmo instante não acumula.
await page.waitForFunction(() => /anexad/.test(document.querySelector("#propState").textContent), null, { timeout: 30000 })
  .catch(() => {});
const duration = Number(await page.getAttribute("#time", "max"));
const seek = async (value) => { await page.$eval("#time", (el, v) => { el.value = String(v); el.dispatchEvent(new Event("input", { bubbles: true })); }, value); await page.waitForTimeout(150); };
await seek(0);
const atStart = await page.textContent("#propState");
const seen = new Set();
for (let i = 0; i <= 10; i += 1) { await seek((duration * i) / 10); seen.add(await page.textContent("#propState")); }
await seek(0);
const backAtStart = await page.textContent("#propState");
// Balde (0 a 0,833 s) e vara (depois) se revezam: a contagem é 0 ou 1 de 2 em toda a linha do tempo, nunca 2 (acúmulo).
check("seek: contagem de anexados nunca acumula e volta ao início com o mesmo estado",
  atStart === backAtStart && [...seen].every(label => /^[01] de 2 anexados$/.test(label)) && seen.size >= 1,
  `início=${atStart}; visto=${[...seen].join(" / ")}`);
for (let i = 0; i < 3; i += 1) { await seek(duration / 2); await seek(0); }
check("repetir o seek não acumula estado", await page.textContent("#propState") === atStart);

// Remover a segunda instância volta a ação a uma instância (v5 ou v6, sem props).
await openDetails(page, "groupProps");
await page.click("#propInstanceList li:nth-child(2) button[data-prop-action='remove']");
await page.click("#saveAction");
await page.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Salvo"), null, { timeout: 30000 })
  .catch(() => {});
const afterRemove = await json("/api/actions/" + actionId);
check("remover até restar uma volta a ação à v5/v6 com prop único",
  (afterRemove.schemaVersion === 5 || afterRemove.schemaVersion === 6) && afterRemove.prop && afterRemove.props === undefined,
  `v${afterRemove.schemaVersion}`);

// Recusas pela API (mesma regra da aba Ação): 4 instâncias, IDs repetidos, v4 com props, mesma mão com prop diferente.
const withProps = async (document) => (await api("/api/actions/validate", { method: "POST",
  headers: { "content-type": "application/json" }, body: JSON.stringify(document) })).status;
const base = { ...saved, id: crypto.randomUUID(), revision: undefined };
const [first, second] = saved.props;
const extra = (n) => ({ ...first, id: crypto.randomUUID(), fit: first.fit, asset: n });
const four = [first, second, extra(first.asset), extra(first.asset)];
check("recusa 4ª instância", await withProps({ ...base, props: four }) === 422);
check("recusa IDs de instância repetidos", await withProps({ ...base, props: [first, { ...second, id: first.id }] }) === 422);
check("recusa props em v4", await withProps({ ...base, schemaVersion: 4, props: [first, second], prop: undefined }) === 422);
check("recusa a mesma mão com prop diferente",
  await withProps({ ...base, props: [first, { ...second, anchor: first.anchor, asset: { guid: "0".repeat(32), localFileId: "1" } }] }) === 422);

// Limpeza: apaga a ação criada pelo check (só as que ele gravou).
for (const line of await removeTestActions(new URL(url).origin, token, createdIds)) console.log("limpeza:", line);
check("sem erros de página", errors.length === 0, errors.join(" | "));
await browser.close();
const failed = results.filter(r => !r.ok).length;
console.log(`\n${results.length - failed}/${results.length} verificações passaram.`);
process.exit(failed ? 1 : 0);
