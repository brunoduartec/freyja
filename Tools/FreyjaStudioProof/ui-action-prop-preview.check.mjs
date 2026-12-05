// Verificação do estado do prop na prévia da sequência (spec 109, T015) contra um Studio em execução.
// Uso: node ui-action-prop-preview.check.mjs [url]
// Monta uma ação com prop FishingRod (attach em 0,2 s do 1º segmento; detach em 0,5 s do 2º),
// pré-visualiza e busca em ordem direta e inversa. Confere o estado do prop, o estado visual do canvas
// e a regressão de uma ação sem prop. Apaga as ações de teste ao final.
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
const clips = ["PickUp_Table", "Interact"].map(name => catalog.items.find(item => item.type === "animation" && item.name === name && item.status === "ready"));
const prop = catalog.items.find(item => item.type === "prop" && item.name === "FishingRod" && item.status === "ready");
if (clips.some(clip => !clip) || !prop) {
  console.log("BLOQUEIO: faltam clips ou o prop FishingRod prontos na geração atual.");
  process.exit(2);
}
const [d1, d2] = clips.map(clip => clip.durationSeconds);
const total = d1 + d2;
const attachGlobal = 0.2;
const detachGlobal = d1 + 0.5;

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
await context.addInitScript(value => { sessionStorage.setItem("freyja-studio-authoring", value); }, token);
const page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.message));
await page.goto(url + "#acao");
await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "action");
await page.waitForFunction(() => document.querySelectorAll("#actionClipPicker .clip-option").length > 1, null, { timeout: 20000 });

// Ação sem prop: a prévia continua a da 08.2 e o estado do prop fica "Sem prop".
await page.fill("#actionName", "Sequência sem prop 109");
for (const clip of clips) { await openAdd(page, "clip"); await page.fill("#actionClipPicker .clip-picker-search", clip.displayName ?? clip.name); await page.click(`#actionClipPicker .clip-option[data-id="${clip.id}"]`); await page.click("#addActionClip"); }
await page.waitForFunction(() => !document.querySelector("#timelinePlay").disabled, null, { timeout: 60000 });
await page.waitForFunction(() => document.querySelector("#previewStatus").textContent.startsWith("Prévia pronta"), null, { timeout: 30000 })
  .catch(async () => { console.log("diagnostico previa sem prop: " + await page.textContent("#actionComposerStatus") + " | " + errors.join(" | ")); });
await page.$eval("#time", el => { el.step = "any"; });
await page.$eval("#time", el => { el.value = "1"; el.dispatchEvent(new Event("input", { bubbles: true })); });
await page.waitForTimeout(300);
check("sem prop: estado do prop não se aplica", (await page.textContent("#propState")) === "Sem prop", await page.textContent("#propState"));
await page.click("#restoreActionPreview");
await page.waitForTimeout(300);
await page.click("#saveAction").catch(() => {});
await page.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Salvo"), null, { timeout: 20000 }).catch(() => {});
const plainId = await page.inputValue("#actionIdInput");
if (plainId) created.push(plainId);

// Nova ação com prop: attach no 1º segmento, detach no 2º.
await page.reload();
await page.waitForFunction(() => document.querySelectorAll("#actionClipPicker .clip-option").length > 1, null, { timeout: 20000 });
await page.fill("#actionName", "Pegar com prop 109");
for (const clip of clips) { await openAdd(page, "clip"); await page.fill("#actionClipPicker .clip-picker-search", clip.displayName ?? clip.name); await page.click(`#actionClipPicker .clip-option[data-id="${clip.id}"]`); await page.click("#addActionClip"); }
await openDetails(page, "groupProps");
await page.selectOption("#actionProp", prop.id);
await page.waitForFunction(() => !document.querySelector("#actionAnchor").disabled, null, { timeout: 5000 });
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
await page.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Salvo"), null, { timeout: 20000 });
const actionId = await page.inputValue("#actionIdInput");
created.push(actionId);

await page.waitForFunction(() => !document.querySelector("#timelinePlay").disabled, null, { timeout: 60000 });
await page.waitForFunction(() => document.querySelector("#previewStatus").textContent.startsWith("Prévia pronta"), null, { timeout: 30000 })
  .catch(async () => { console.log("diagnostico previa com prop: " + await page.textContent("#actionComposerStatus") + " | " + errors.join(" | ")); });
check("prévia com prop pronta", await page.textContent("#propState") !== "Nenhum");
await page.$eval("#time", el => { el.step = "any"; });

const seek = async t => {
  await page.$eval("#time", (el, value) => { el.value = String(value); el.dispatchEvent(new Event("input", { bubbles: true })); }, t);
  await page.waitForTimeout(400);
  const canvas = await page.locator("#viewport canvas").first().screenshot();
  return {
    prop: await page.textContent("#propState"),
    segment: (await page.textContent("#sequenceCurrent")).split(" ")[0],
    hash: createHash("sha1").update(canvas).digest("hex").slice(0, 12),
  };
};
const points = [
  ["início", 0, "Solto · antes do attach"],
  ["antes do attach", attachGlobal - 0.01, "Solto · antes do attach"],
  ["attach exato", attachGlobal, "Anexado"],
  ["entre eventos", (attachGlobal + detachGlobal) / 2, "Anexado"],
  ["antes do detach", detachGlobal - 0.01, "Anexado"],
  ["detach exato", detachGlobal, "Solto"],
  ["depois do detach", detachGlobal + 0.1, "Solto"],
  ["fim", total, "Solto"],
];
const forward = {};
for (const [name, t, expected] of points) {
  const r = await seek(t);
  forward[name] = r;
  check(`estado em ${name}`, r.prop === expected, `t=${t.toFixed(3)} · ${r.prop} (esperado ${expected})`);
}
let sameInReverse = true;
for (const [name, t] of [...points].reverse()) {
  const r = await seek(t);
  const same = r.prop === forward[name].prop && r.hash === forward[name].hash;
  if (!same) sameInReverse = false;
  check(`busca inversa ${name} reproduz o mesmo estado`, same, `${r.prop} · pose ${r.hash} ${same ? "=" : "≠"} ${forward[name].hash}`);
}
check("anexado e solto têm imagens diferentes", forward["entre eventos"].hash !== forward["depois do detach"].hash);
check("busca inversa idêntica ao caminho direto", sameInReverse);

// Reproduzir do início cruza os eventos sem duplicar: o estado acompanha o tempo.
await page.$eval("#time", el => { el.value = "0"; el.dispatchEvent(new Event("input", { bubbles: true })); });
await page.waitForTimeout(200);
await page.click("#playbackToggle");
await page.waitForTimeout(Math.ceil((total + 0.6) * 1000));
check("reprodução termina com prop solto", (await page.textContent("#propState")) === "Solto", await page.textContent("#propState"));
if ((await page.textContent("#playbackToggle")) === "Pausar") await page.click("#playbackToggle");

check("sem erros de página", errors.length === 0, errors.join(" | "));
await browser.close();

// Limpeza das ações de teste: remove apenas os arquivos criados por esta verificação.
const definitions = join(process.cwd(), "..", "..", "Freyja", "Assets", "_Project", "Studio", "Actions", "Definitions");
for (const line of await removeTestActions(new URL(url).origin, token, created)) console.log("limpeza:", line);
const failed = results.filter(r => !r.ok).length;
console.log(`\n${results.length - failed}/${results.length} verificações passaram. Ações de teste: ${created.filter(Boolean).join(", ")}`);
process.exit(failed ? 1 : 0);
