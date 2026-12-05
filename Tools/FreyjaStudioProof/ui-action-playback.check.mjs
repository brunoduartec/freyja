// Verificação de reprodução da ação na timeline (spec 129, T013) contra um Studio em execução.
// Uso: node ui-action-playback.check.mjs [url]
// Monta uma ação com dois clips preparados, espera a prévia carregar sozinha (sem botão), toca, usa a régua,
// Repetir, teclado e término; confere que a régua e a prévia (#time) ficam no mesmo instante. Apaga o que criou.
import { chromium } from "playwright-core";
import { openAdd, openDetails } from "./ui-action-panel.mjs";
import { existsSync, readFileSync } from "node:fs";
import { unlink } from "node:fs/promises";

const url = (process.argv[2] ?? "http://127.0.0.1:18009/avancado").replace(/#.*$/, "");
const origin = new URL(url).origin;
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const wanted = ["PickUp_Table", "Interact"];
const results = [];
const check = (name, ok, detail = "") => { results.push({ name, ok: Boolean(ok), detail }); console.log(`${ok ? "ok  " : "FAIL"} ${name}${detail ? " — " + detail : ""}`); };

const catalog = await (await fetch(new URL("/api/source-catalog", origin))).json();
const clips = wanted.map(name => catalog.items.find(item => item.type === "animation" && item.name === name && item.status === "ready" && !item.loop));
if (clips.some(clip => !clip)) {
  console.log("BLOQUEIO: faltam clips prontos e sem loop:", wanted.filter((_, i) => !clips[i]).join(", "));
  process.exit(2);
}

const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(new URL("./.env.studio", import.meta.url), "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
await context.addInitScript(value => { sessionStorage.setItem("freyja-studio-authoring", value); }, token);
const page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.message));
const created = [];

// Posição do cursor único (o primeiro playhead da timeline) em porcentagem da linha.
const playheadPercent = () => page.$eval("#timelineLanes .timeline-playhead", el => parseFloat(el.style.left));
const previewSeconds = () => page.$eval("#time", el => Number(el.value));
const previewMax = () => page.$eval("#time", el => Number(el.max));

try {
  await page.goto(url + "#acao");
  await page.waitForFunction(() => document.querySelector("main")?.dataset.activeWorkspace === "action", null, { timeout: 20000 });
  await page.waitForFunction(() => document.querySelectorAll("#actionClipPicker .clip-option").length > 1, null, { timeout: 20000 });

  check("botão 'Pré-visualizar sequência' removido", (await page.$("#previewSequence")) === null);
  await page.fill("#actionName", "Reproduzir 129");
  for (const clip of clips) {
    await openAdd(page, "clip");
    await page.fill("#actionClipPicker .clip-picker-search", clip.displayName ?? clip.name); await page.click(`#actionClipPicker .clip-option[data-id="${clip.id}"]`);
    await openAdd(page, "clip");
    await page.click("#addActionClip");
  }
  await page.waitForFunction(() => !document.querySelector("#timelinePlay").disabled, null, { timeout: 60000 });
  check("prévia carregou sozinha ao montar a ação, sem clique", !(await page.$eval("#timelinePlay", el => el.disabled)));
  check("controles de reprodução habilitados", !(await page.$eval("#timelineStop", el => el.disabled)) &&
    !(await page.$eval("#timelineRepeat", el => el.disabled)));

  // Tocar: o cursor e a prévia avançam juntos.
  const before = await playheadPercent();
  await page.click("#timelinePlay");
  await page.waitForTimeout(700);
  check("Reproduzir muda o rótulo para Pausar e avança o cursor", await page.textContent("#timelinePlay") === "Pausar" && (await playheadPercent()) > before,
    `${before.toFixed(2)}% → ${(await playheadPercent()).toFixed(2)}%`);
  await page.click("#timelinePlay");
  await page.waitForTimeout(150);
  check("Pausar volta o rótulo para Reproduzir", await page.textContent("#timelinePlay") === "Reproduzir");

  // Régua: clicar no meio leva cursor e prévia ao mesmo instante.
  // A régua é medida logo antes de cada clique: a linha de status da prévia pode mudar a altura da timeline.
  // Rola a régua para a vista (o autor também rola): fora da janela o clique não chega ao elemento.
  const rulerBox = async () => {
    await page.$eval("#timelineRuler", el => el.scrollIntoView({ block: "center" }));
    return page.$eval("#timelineRuler", el => { const r = el.getBoundingClientRect(); return { left: r.left, width: r.width, top: r.top, height: r.height }; });
  };
  let lanes = await rulerBox();
  await page.mouse.click(lanes.left + lanes.width * 0.5, lanes.top + lanes.height * 0.5);
  await page.waitForTimeout(150);
  const middle = await playheadPercent(), seconds = await previewSeconds(), max = await previewMax();
  check("clique na régua leva o cursor ao meio", Math.abs(middle - 50) < 1.5, `${middle.toFixed(2)}%`);
  check("régua e prévia no mesmo instante (cursor ≈ tempo da prévia)", Math.abs(middle - (seconds / max) * 100) < 1.5,
    `cursor ${middle.toFixed(2)}% · prévia ${seconds.toFixed(3)} de ${max.toFixed(3)} s`);

  // Arrastar: o cursor acompanha o ponteiro.
  lanes = await rulerBox();
  await page.mouse.move(lanes.left + lanes.width * 0.5, lanes.top + lanes.height * 0.5);
  await page.mouse.down();
  await page.mouse.move(lanes.left + lanes.width * 0.8, lanes.top + lanes.height * 0.5, { steps: 6 });
  await page.mouse.up();
  await page.waitForTimeout(100);
  check("arrastar na régua move o cursor", Math.abs((await playheadPercent()) - 80) < 2, `${(await playheadPercent()).toFixed(2)}%`);

  // Teclado: Home, End e espaço; o foco na timeline.
  await page.focus("#actionTimeline");
  await page.keyboard.press("Home");
  await page.waitForTimeout(80);
  check("Home leva ao início", (await playheadPercent()) < 1);
  await page.keyboard.press("End");
  await page.waitForTimeout(80);
  check("End leva ao fim", (await playheadPercent()) > 99);
  await page.keyboard.press("Space");
  await page.waitForTimeout(150);
  check("espaço inicia a reprodução a partir do fim (recomeça do início)", await page.textContent("#timelinePlay") === "Pausar");
  await page.waitForTimeout(400);
  await page.keyboard.press("Space");
  await page.waitForTimeout(100);
  check("espaço pausa", await page.textContent("#timelinePlay") === "Reproduzir");

  // Término simulado: sem Repetir, a prévia para no fim e o cursor fica lá.
  await page.keyboard.press("End");
  await page.waitForTimeout(80);
  await page.click("#timelinePlay");
  await page.waitForTimeout(200);
  check("tocar a partir do fim recomeça do início", (await playheadPercent()) < 50, `${(await playheadPercent()).toFixed(2)}%`);

  // Repetir: ligado, ao terminar recomeça sozinho.
  await page.click("#timelineRepeat");
  check("Repetir fica marcado", await page.getAttribute("#timelineRepeat", "aria-pressed") === "true");
  await page.click("#timelineStop");
  await page.click("#timelinePlay");
  await page.waitForTimeout(60);
  await page.keyboard.press("End");
  await page.waitForTimeout(250);
  check("com Repetir, ao terminar recomeça e continua tocando", await page.textContent("#timelinePlay") === "Pausar");
  await page.click("#timelinePlay");

  // Parar devolve ao início.
  await page.click("#timelineStop");
  await page.waitForTimeout(80);
  check("Parar volta ao início", (await playheadPercent()) < 1 && await page.textContent("#timelinePlay") === "Reproduzir");

  // Salvar e apagar o que criou.
  await page.click("#saveAction");
  await page.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Salvo"), null, { timeout: 20000 });
  const id = await page.inputValue("#actionIdInput");
  const saved = await (await fetch(new URL(`/api/actions/${id}`, origin), { headers: { Authorization: `Bearer ${token}` } })).json();
  created.push({ id, revision: saved.revision });
  check("nenhum erro de página", errors.length === 0, errors.join(" | "));
} catch (error) {
  check("execução do check", false, error.message);
} finally {
  for (const { id, revision } of created) {
    const removal = await fetch(new URL(`/api/actions/${id}`, origin), { method: "DELETE", headers: { "If-Match": `"${revision}"`, Authorization: `Bearer ${token}` } });
    console.log(`limpeza: ação de teste removida (${removal.status})`);
    for (const ext of [".json", ".json.meta"]) {
      await unlink(new URL(`../../Freyja/Assets/_Project/Studio/Actions/Definitions/${id}${ext}`, import.meta.url)).catch(() => {});
    }
  }
  await browser.close();
}

const failed = results.filter(item => !item.ok).length;
console.log(`\n${results.length - failed}/${results.length} verificações passaram`);
process.exit(failed ? 1 : 0);
