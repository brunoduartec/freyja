// Verificação do ciclo de vida (spec 114, T011/T014) contra um Studio em execução.
// Uso: node ui-action-lifecycle.check.mjs [url]
// Monta uma ação v4 com entrada (PickUp_Table), execução (Interact, com prop FishingRod anexado no
// início e solto no fim da iteração) e saída (FishingThrow01), em repetição até o término.
// Confere fase/iteração na prévia, pedido de término, cancelamento simulado, salvar/reabrir e recusa
// de prazo inválido sem substituir a revisão salva. Apaga as ações de teste ao final.
import { chromium } from "playwright-core";
import { openAdd, openDetails } from "./ui-action-panel.mjs";
import { removeTestActions } from "./check-cleanup.mjs";
import { existsSync, readFileSync, unlinkSync } from "node:fs";
import { createHash } from "node:crypto";
import { join } from "node:path";

const url = (process.argv[2] ?? "http://127.0.0.1:18009/").replace(/#.*$/, "");
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(".env.studio", "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
const results = [];
const check = (name, ok, detail = "") => { results.push({ name, ok: Boolean(ok), detail }); console.log(`${ok ? "ok  " : "FAIL"} ${name}${detail ? " — " + detail : ""}`); };
const created = [];

const catalog = await (await fetch(new URL("/api/source-catalog", url))).json();
const names = ["PickUp_Table", "Interact", "FishingThrow01"];
const clips = names.map(name => catalog.items.find(item => item.type === "animation" && item.name === name && item.status === "ready"));
const prop = catalog.items.find(item => item.type === "prop" && item.name === "FishingRod" && item.status === "ready");
if (clips.some(clip => !clip) || !prop) {
  console.log("BLOQUEIO: faltam clips (PickUp_Table, Interact, FishingThrow01) ou o prop FishingRod prontos na geração atual.");
  process.exit(2);
}
const [enter, work, exit] = clips.map(clip => clip.durationSeconds);
const definitions = join(process.cwd(), "..", "..", "Freyja", "Assets", "_Project", "Studio", "Actions", "Definitions");

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
await context.addInitScript(value => { sessionStorage.setItem("freyja-studio-authoring", value); }, token);
const page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.message));

const seek = async (t) => {
  await page.$eval("#time", (el, value) => { el.step = "any"; el.value = String(value); el.dispatchEvent(new Event("input", { bubbles: true })); }, t);
  await page.waitForTimeout(250);
  return { label: await page.textContent("#sequenceCurrent"), prop: await page.textContent("#propState") };
};
const phases = () => page.locator("#sequenceSegments select").evaluateAll(list => list.map(select => select.value));

await page.goto(url + "#acao");
await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "action");
await page.waitForFunction(() => document.querySelectorAll("#actionClipPicker .clip-option").length > 1, null, { timeout: 20000 });

// Montagem: três segmentos com fases contíguas, repetição até o término e prop FishingRod.
await page.fill("#actionName", "Ciclo de vida 114 teste");
for (const clip of clips) { await openAdd(page, "clip"); await page.fill("#actionClipPicker .clip-picker-search", clip.displayName ?? clip.name); await page.click(`#actionClipPicker .clip-option[data-id="${clip.id}"]`); await page.click("#addActionClip"); }
await page.locator("#sequenceSegments select").nth(0).selectOption("enter");
await page.locator("#sequenceSegments select").nth(1).selectOption("execute");
await page.locator("#sequenceSegments select").nth(2).selectOption("exit");
await openDetails(page, "groupRepeat");
await page.selectOption("#repeatMode", "until_stop");
await page.waitForTimeout(150);
check("fases atribuídas", JSON.stringify(await phases()) === JSON.stringify(["enter", "execute", "exit"]), (await phases()).join(","));
await openDetails(page, "groupProps");
await page.selectOption("#actionProp", prop.id);
await openDetails(page, "groupProps");
await page.dispatchEvent("#actionProp", "change");
await page.waitForTimeout(150);
// Attach no início da execução e detach no fim dela: cada iteração termina com o prop solto.
await openDetails(page, "groupProps");
await page.selectOption("#attachSegment", { index: 1 });
await openDetails(page, "groupProps");
await page.fill("#attachTime", "0");
await openDetails(page, "groupProps");
await page.dispatchEvent("#attachTime", "change");
await openDetails(page, "groupProps");
await page.selectOption("#detachSegment", { index: 1 });
await openDetails(page, "groupProps");
await page.fill("#detachTime", String(work));
await openDetails(page, "groupProps");
await page.dispatchEvent("#detachTime", "change");
await page.waitForTimeout(150);

await page.waitForFunction(() => !document.querySelector("#timelinePlay").disabled, null, { timeout: 60000 });
await page.waitForFunction(() => !document.querySelector("#timelinePlay").disabled, null, { timeout: 60000 });
// Spec 145: "Pedir término" é recalculado pelo cursor da prévia; um seek no início leva o cursor a redesenhar.
await seek(0);
check("botão de término habilitado em until_stop", await page.isEnabled("#requestStop"));

const atEnter = await seek(enter / 2);
check("entrada identificada na prévia", atEnter.label.startsWith("Entrada"), atEnter.label);
const middle = await seek(enter + work * 1.5);
check("execução mostra iteração 2 do trecho", middle.label.startsWith("Execução · iteração 2"), middle.label);
check("prop anexado no meio da execução", middle.prop === "Anexado", middle.prop);
const boundary = await seek(enter + work);
check("início da 2ª iteração reanexa o prop (attach no início do trecho)", boundary.prop === "Anexado" && boundary.label.startsWith("Execução · iteração 2"), `${boundary.label} · ${boundary.prop}`);

// Pedido de término no meio da 2ª iteração: a saída começa no fim dela (folga de 5 s).
await seek(enter + work + work / 2);
await page.click("#requestStop");
await page.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Término pedido"), null, { timeout: 5000 });
check("após o pedido, o botão de término é desabilitado", await page.isDisabled("#requestStop"));
const afterStop = await seek(enter + 2 * work + exit / 2);
check("término conclui a iteração e toca a saída", afterStop.label.startsWith("Saída"), afterStop.label);
check("saída solta o prop", afterStop.prop === "Solto", afterStop.prop);

// Cancelamento simulado: prop oculto e pose inicial a partir do instante.
await page.$eval("#time", el => { el.value = "0"; el.dispatchEvent(new Event("input", { bubbles: true })); });
await page.waitForTimeout(150);
const beforeCancel = await seek(enter + work / 2);
check("sem cancelamento a prévia volta ao trecho normal", beforeCancel.label.startsWith("Execução"), beforeCancel.label);
await page.click("#simulateCancel");
await page.waitForTimeout(150);
const cancelled = await seek(enter + work / 2);
check("cancelamento simulado oculta o prop e mostra o estado limpo", cancelled.label.startsWith("Cancelado") && cancelled.prop === "Oculto", `${cancelled.label} · ${cancelled.prop}`);

// Salvar, reabrir e conferir fases, repetição e prop.
await page.click("#saveAction");
await page.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Salvo"), null, { timeout: 20000 })
  .catch(async () => check("salvar ação v4", false, await page.textContent("#actionComposerStatus")));
const id = await page.inputValue("#actionIdInput");
if (id) created.push(id);
const savedPath = join(definitions, id + ".json");
const savedText = existsSync(savedPath) ? readFileSync(savedPath, "utf8") : "";
const saved = savedText ? JSON.parse(savedText) : null;
check("arquivo salvo é schema v4 com fases e repetição", saved?.schemaVersion === 4 && saved.repeat?.mode === "until_stop" &&
  JSON.stringify(saved.segments.map(s => s.phase)) === JSON.stringify(["enter", "execute", "exit"]), JSON.stringify(saved?.repeat));

await page.reload();
await page.waitForFunction(() => document.querySelectorAll("#actionClipPicker .clip-option").length > 1, null, { timeout: 20000 });
// "Abrir por ID" é o caminho avançado (spec 117): o bloco começa fechado.
await page.evaluate(() => { document.getElementById("actionAdvanced").open = true; });
await openDetails(page, "actionOpen"); await openDetails(page, "actionAdvanced");
await page.fill("#actionIdInput", id);
await openDetails(page, "actionOpen"); await openDetails(page, "actionAdvanced");
await page.click("#loadAction");
await page.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Ação aberta"), null, { timeout: 20000 });
check("reabrir preserva fases e repetição", JSON.stringify(await phases()) === JSON.stringify(["enter", "execute", "exit"]) &&
  (await page.inputValue("#repeatMode")) === "until_stop");

// Prazo inválido é recusado com o campo indicado, sem substituir a revisão salva.
await openDetails(page, "groupRepeat");
await page.selectOption("#repeatMode", "until_stop");
await openDetails(page, "groupRepeat");
await page.fill("#repeatMaxWait", "0");
await openDetails(page, "groupRepeat");
await page.dispatchEvent("#repeatMaxWait", "change");
await page.waitForTimeout(150);
const before = createHash("sha256").update(readFileSync(savedPath, "utf8")).digest("hex");
await page.click("#saveAction");
await page.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.includes("Campo:"), null, { timeout: 20000 }).catch(() => {});
const rejection = await page.textContent("#actionComposerStatus");
check("prazo zero é recusado com o campo do término", rejection.includes("repeat.stop.maxWaitSeconds"), rejection);
const after = createHash("sha256").update(readFileSync(savedPath, "utf8")).digest("hex");
check("a revisão salva não muda após a recusa", before === after);

check("sem erros de página", errors.length === 0, errors.join(" | "));
await browser.close();

// Limpeza: remove somente as ações criadas por esta verificação.
for (const line of await removeTestActions(new URL(url).origin, token, created)) console.log("limpeza:", line);
const failed = results.filter(r => !r.ok).length;
console.log(`\n${results.length - failed}/${results.length} verificações passaram. Ações de teste: ${created.filter(Boolean).join(", ")}`);
process.exit(failed ? 1 : 0);
