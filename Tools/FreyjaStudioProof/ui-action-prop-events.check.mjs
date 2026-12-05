// Verificação de prop e eventos na página (spec 109, T010) contra um Studio em execução.
// Uso: node ui-action-prop-events.check.mjs [url]
// Monta uma ação com o prop FishingRod (attach/detach em segmentos), salva pela página,
// reabre pelo ID, confere os valores e tenta uma transição inválida sem alterar a revisão salva.
import { chromium } from "playwright-core";
import { openAdd, openDetails } from "./ui-action-panel.mjs";
import { removeTestActions } from "./check-cleanup.mjs";
import { existsSync, readFileSync } from "node:fs";

const url = (process.argv[2] ?? "http://127.0.0.1:18009/").replace(/#.*$/, "");
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const wanted = ["PickUp_Table", "Interact"];
const results = [];
const check = (name, ok, detail = "") => { results.push({ name, ok: Boolean(ok), detail }); console.log(`${ok ? "ok  " : "FAIL"} ${name}${detail ? " — " + detail : ""}`); };

const catalog = await (await fetch(new URL("/api/source-catalog", url))).json();
const clips = wanted.map(name => catalog.items.find(item => item.type === "animation" && item.name === name && item.status === "ready"));
const prop = catalog.items.find(item => item.type === "prop" && item.name === "FishingRod" && item.status === "ready");
if (clips.some(clip => !clip) || !prop) {
  console.log("BLOQUEIO: faltam clips ou o prop FishingRod prontos:", [...wanted, prop ? "" : "FishingRod"].filter((_, i) => i >= wanted.length ? !prop : !clips[i]).join(", "));
  process.exit(2);
}

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(".env.studio", "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
await context.addInitScript(value => { sessionStorage.setItem("freyja-studio-authoring", value); }, token);
const page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.message));
await page.goto(url + "#acao");
await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "action");
await page.waitForFunction(() => document.querySelectorAll("#actionClipPicker .clip-option").length > 1, null, { timeout: 20000 });

// Rótulos acessíveis: cada controle do bloco tem label associado.
const labelled = await page.$$eval("#actionPropFieldset select, #actionPropFieldset input", els => els.every(el => el.id &&
  (document.querySelector(`label[for="${el.id}"]`) || el.closest("label"))));
check("controles de prop e eventos têm rótulo", labelled);

await page.fill("#actionName", "Pegar com ferramenta 109");
for (const clip of clips) {
  await openAdd(page, "clip");
  await page.fill("#actionClipPicker .clip-picker-search", clip.displayName ?? clip.name); await page.click(`#actionClipPicker .clip-option[data-id="${clip.id}"]`);
  await openAdd(page, "clip");
  await page.click("#addActionClip");
}
check("prop só fica disponível com segmentos", !(await page.$eval("#actionProp", el => el.disabled)));
await openDetails(page, "groupProps");
await page.selectOption("#actionProp", prop.id);
await page.waitForFunction(() => !document.querySelector("#actionAnchor").disabled, null, { timeout: 5000 });
check("anchor de mão disponível para o prop", await page.$eval("#actionAnchor", el => el.options.length >= 1 && el.value.startsWith("RightHand|")));

await openDetails(page, "groupProps");
await page.focus("#actionProp");
await page.keyboard.press("Tab");
check("teclado: foco vai do prop para a âncora", await page.evaluate(() => document.activeElement?.id) === "actionAnchor");

const segmentIds = await page.$$eval("#attachSegment option", options => options.map(option => option.value));
await openDetails(page, "groupProps");
await page.selectOption("#attachSegment", segmentIds[0]);
await openDetails(page, "groupProps");
await page.fill("#attachTime", "0.2");
await openDetails(page, "groupProps");
await page.selectOption("#detachSegment", segmentIds[1]);
await openDetails(page, "groupProps");
await page.fill("#detachTime", "0.5");

await page.click("#saveAction");
await page.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Salvo"), null, { timeout: 20000 })
  .catch(() => {});
const savedStatus = await page.textContent("#actionComposerStatus");
check("salva com prop e eventos", savedStatus.startsWith("Salvo"), savedStatus);
const actionId = await page.inputValue("#actionIdInput");
const saved = await (await fetch(new URL("/api/actions/" + actionId, url), { headers: await authHeaders() })).json();
check("documento salvo é v3 com o prop", saved.schemaVersion === 3 && saved.prop?.asset?.guid === prop.sourceAsset.guid);
check("eventos salvos com IDs e tempos locais",
  saved.events?.length === 2 && saved.events.find(e => e.type === "attach")?.localTimeSeconds === 0.2 &&
  saved.events.find(e => e.type === "detach")?.localTimeSeconds === 0.5);

// Reabre pelo ID na mesma página e compara os valores.
await page.reload();
await page.waitForFunction(() => document.querySelectorAll("#actionClipPicker .clip-option").length > 1, null, { timeout: 20000 });
// "Abrir por ID" é o caminho avançado (spec 117): o bloco começa fechado.
await page.evaluate(() => { document.getElementById("actionAdvanced").open = true; });
await openDetails(page, "actionOpen"); await openDetails(page, "actionAdvanced");
await page.fill("#actionIdInput", actionId);
await openDetails(page, "actionOpen"); await openDetails(page, "actionAdvanced");
await page.click("#loadAction");
await page.waitForFunction(() => document.querySelector("#actionProp").value !== "", null, { timeout: 20000 }).catch(async () => {
  console.log("diagnostico reabrir: status=" + await page.textContent("#actionComposerStatus") + " | id=" + await page.inputValue("#actionIdInput") + " | prop=" + await page.inputValue("#actionProp"));
});
check("reabrir mantém o prop", await page.inputValue("#actionProp") === prop.id);
check("reabrir mantém os tempos dos eventos", await page.inputValue("#attachTime") === "0.2" && await page.inputValue("#detachTime") === "0.5");

// Transição inválida (detach antes de attach): a página mostra o diagnóstico e a revisão salva não muda.
const revisionBefore = (await (await fetch(new URL("/api/actions/" + actionId, url), { headers: await authHeaders() })).json()).revision;
await openDetails(page, "groupProps");
await page.selectOption("#detachSegment", segmentIds[0]);
await openDetails(page, "groupProps");
await page.fill("#detachTime", "0.1");
await page.click("#saveAction");
await page.waitForFunction(() => /attach|detach|Campo/i.test(document.querySelector("#actionComposerStatus").textContent), null, { timeout: 20000 })
  .catch(() => {});
const invalidStatus = await page.textContent("#actionComposerStatus");
check("transição inválida mostra diagnóstico", /attach|detach|Campo/i.test(invalidStatus), invalidStatus);
const revisionAfter = (await (await fetch(new URL("/api/actions/" + actionId, url), { headers: await authHeaders() })).json()).revision;
check("revisão salva permanece após recusa", revisionBefore === revisionAfter);

// Remover o prop volta a salvar a ação como v3 sem prop, sem eventos.
await openDetails(page, "groupProps");
await page.selectOption("#detachSegment", segmentIds[1]);
await openDetails(page, "groupProps");
await page.fill("#detachTime", "0.5");
await openDetails(page, "groupProps");
await page.selectOption("#actionProp", "");
check("sem prop desabilita o encaixe", await page.$eval("#actionAnchor", el => el.disabled));

check("sem erros de página", errors.length === 0, errors.join(" | "));
await removeTestActions(new URL(url).origin, token, [typeof actionId === "string" ? actionId : null]).then(lines => lines.forEach(line => console.log("limpeza:", line))).catch(() => {});
await browser.close();
console.log(`\nAção de teste criada: ${actionId} (apagar do Studio/Actions/Definitions ao final)`);
const failed = results.filter(r => !r.ok).length;
console.log(`${results.length - failed}/${results.length} verificações passaram.`);
process.exit(failed ? 1 : 0);

// Credencial lida do ambiente ou de .env.studio; nunca impressa.
async function authHeaders() {
  const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(".env.studio", "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
  return { authorization: "Bearer " + token };
}
