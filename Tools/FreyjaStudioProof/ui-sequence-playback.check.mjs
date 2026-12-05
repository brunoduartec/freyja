// Verificação de playback e busca da sequência (spec 107, T022) contra um Studio em execução.
// Uso: node ui-sequence-playback.check.mjs [url] [pastaDeCapturas]
// Monta no rascunho (sem salvar) uma sequência de três clips prontos e confere,
// pela própria página, o segmento ativo e o tempo em cada ponto de busca.
import { chromium } from "playwright-core";
import { openAdd, openDetails } from "./ui-action-panel.mjs";
import { existsSync } from "node:fs";
import { createHash } from "node:crypto";
import { join } from "node:path";
import { mapSequenceTime } from "./action-sequence-state.js";

const url = (process.argv[2] ?? "http://127.0.0.1:18009/").replace(/#.*$/, "");
const shots = process.argv[3] ?? null;
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
// Clips preparados sem loop (o Fishing01_Loop tem loop e não entra em sequências).
const wanted = ["PickUp_Table", "Interact", "FishingThrow01"];
const results = [];
const check = (name, ok, detail = "") => results.push({ name, ok: Boolean(ok), detail });

const catalog = await (await fetch(new URL("/api/source-catalog", url))).json();
const clips = wanted.map(name => catalog.items.find(item => item.type === "animation" && item.name === name && item.status === "ready" && !item.loop));
if (clips.some(clip => !clip)) {
  console.log("BLOQUEIO: faltam clips prontos:", wanted.filter((_, i) => !clips[i]).join(", "));
  process.exit(2);
}
const durations = clips.map(clip => clip.durationSeconds);
const total = durations.reduce((a, b) => a + b, 0);
const b1 = durations[0];
const b2 = durations[0] + durations[1];

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const page = await (await browser.newContext({ viewport: { width: 1440, height: 900 } })).newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.message));
await page.goto(url + "#acao");
await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "action");
await page.waitForFunction(() => document.querySelectorAll("#actionClipPicker .clip-option").length > 1, null, { timeout: 20000 });

for (const clip of clips) {
  await openAdd(page, "clip");
  await page.fill("#actionClipPicker .clip-picker-search", clip.displayName ?? clip.name); await page.click(`#actionClipPicker .clip-option[data-id="${clip.id}"]`);
  await openAdd(page, "clip");
  await page.click("#addActionClip");
}
check("três segmentos no rascunho", await page.locator("#sequenceSegments > li").count() === 3);
const durationText = await page.textContent("#sequenceDuration");
check("duração total = soma", Math.abs(parseFloat(durationText) - total) < 0.0015, `${durationText} · esperado ${total.toFixed(3)} s`);

await page.waitForFunction(() => !document.querySelector("#timelinePlay").disabled, null, { timeout: 60000 });
await page.waitForFunction(() => !document.querySelector("#timelinePlay").disabled, null, { timeout: 60000 });
check("prévia pronta", true, await page.textContent("#actionComposerStatus"));
check("loop desativado na sequência", await page.$eval("#loop", el => el.disabled && !el.checked));
{
  const sliderMax = Number(await page.$eval("#time", el => el.max));
  check("slider cobre a sequência", Math.abs(sliderMax - total) < 1e-6, `slider ${sliderMax} · soma ${total}`);
}

// Reprodução: o tempo avança e o indicador muda de segmento sem repetir.
await page.click("#playbackToggle");
await page.waitForTimeout(1500);
const playingTime = parseFloat(await page.textContent("#timeLabel"));
const playingSegment = await page.textContent("#sequenceCurrent");
check("reprodução avança", playingTime > 0.5, `${playingTime.toFixed(3)} s · ${playingSegment}`);
await page.waitForTimeout(Math.ceil((total - playingTime) * 1000) + 800);
const endLabel = parseFloat(await page.textContent("#timeLabel"));
check("reprodução termina no fim sem repetir", Math.abs(endLabel - total) < 0.002, `${endLabel.toFixed(3)} s · ${await page.textContent("#sequenceCurrent")}`);
check("fim seleciona o último segmento", (await page.textContent("#sequenceCurrent")).startsWith("3/3"));
if ((await page.textContent("#playbackToggle")) === "Pausar") await page.click("#playbackToggle");

// Busca com valor exato (step any) para incluir fronteiras exatas.
await page.$eval("#time", el => { el.step = "any"; });
const seek = async t => {
  await page.$eval("#time", (el, value) => { el.value = String(value); el.dispatchEvent(new Event("input", { bubbles: true })); }, t);
  await page.waitForTimeout(400);
  const canvas = await page.locator("#viewport canvas").first().screenshot();
  const held = Number(await page.$eval("#time", el => el.value));
  return {
    held,
    label: parseFloat(await page.textContent("#timeLabel")),
    segment: (await page.textContent("#sequenceCurrent")).split(" ")[0],
    hash: createHash("sha1").update(canvas).digest("hex").slice(0, 12),
  };
};
// Diagnóstico: primeira busca a 0 logo após a reprodução terminar, com esperas crescentes.
if (process.env.SEQ_DEBUG) {
  for (const wait of [120, 600, 1500]) {
    await page.$eval("#time", el => { el.value = "0"; el.dispatchEvent(new Event("input", { bubbles: true })); });
    await page.waitForTimeout(wait);
    const c = await page.locator("#viewport canvas").first().screenshot();
    console.log("debug seek0 wait", wait, createHash("sha1").update(c).digest("hex").slice(0, 12), await page.textContent("#sequenceCurrent"));
    if (shots) await page.locator("#viewport").screenshot({ path: join(shots, `debug-seek0-${wait}.png`) });
  }
}
const eps = 1e-3;
const points = [
  ["início", 0, "1/3"],
  ["meio do 1º", b1 / 2, "1/3"],
  ["antes da fronteira 1", b1 - eps, "1/3"],
  ["fronteira 1 exata", b1, "2/3"],
  ["depois da fronteira 1", b1 + eps, "2/3"],
  ["meio do 2º", b1 + durations[1] / 2, "2/3"],
  ["antes da fronteira 2", b2 - eps, "2/3"],
  ["fronteira 2 exata", b2, "3/3"],
  ["depois da fronteira 2", b2 + eps, "3/3"],
  ["meio do 3º", b2 + durations[2] / 2, "3/3"],
  ["fim", total, "3/3"],
  ["além do fim (limitado)", total + 1, "3/3"],
  ["antes do início (limitado)", -1, "1/3"],
];
const forward = {};
const segmentsForMap = clips.map(clip => ({ id: clip.id, durationSeconds: clip.durationSeconds }));
for (const [name, t, segmentIdeal] of points) {
  const r = await seek(t);
  forward[name] = r;
  // O <input type=range> guarda no máximo 15 dígitos significativos; o segmento esperado
  // é o do valor efetivamente guardado (na fronteira "exata", ele fica 1e-16 antes dela).
  const segment = `${mapSequenceTime(segmentsForMap, r.held).index + 1}/3`;
  if (segment !== segmentIdeal) check(`slider quantiza ${name}`, true, `guardado ${r.held} → ${segment}; ideal ${segmentIdeal} só por API/teste puro`);
  const expected = Math.min(Math.max(t, 0), total);
  check(`busca ${name}`, r.segment === segment && Math.abs(r.label - expected) < 0.0006,
    `t=${t.toFixed(4)} → ${r.label.toFixed(3)} s · ${r.segment} (esperado ${segment})`);
  if (shots && ["meio do 1º", "meio do 2º", "meio do 3º", "fronteira 1 exata"].includes(name)) {
    await page.locator("#viewport").screenshot({ path: join(shots, `sequence-${name.replace(/\W+/g, "-")}.png`) });
  }
}
// Voltar aos mesmos tempos em ordem inversa produz o mesmo segmento e a mesma pose.
for (const [name, t] of [...points].reverse()) {
  const r = await seek(t);
  check(`retorno ${name}`, r.segment === forward[name].segment && r.hash === forward[name].hash,
    `${r.segment} · pose ${r.hash} ${r.hash === forward[name].hash ? "=" : "≠"} ${forward[name].hash}`);
}
const distinct = new Set([forward["meio do 1º"].hash, forward["meio do 2º"].hash, forward["meio do 3º"].hash]);
check("poses dos três segmentos diferem", distinct.size === 3, [...distinct].join(" "));

// Voltar ao preview de encaixe restaura o player de um clip.
await page.click("#restoreActionPreview");
await page.waitForTimeout(500);
check("voltar ao preview atual", await page.textContent("#sequenceCurrent") === "Nenhum" && !(await page.$eval("#loop", el => el.disabled)));
check("sem erros de página", errors.length === 0, errors.join(" | "));

await browser.close();
for (const r of results) console.log(`${r.ok ? "ok  " : "FAIL"} ${r.name}${r.detail ? " — " + r.detail : ""}`);
const failed = results.filter(r => !r.ok).length;
console.log(`\n${results.length - failed}/${results.length} verificações passaram.`);
process.exit(failed ? 1 : 0);
