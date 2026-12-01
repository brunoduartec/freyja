// Verificação de velocidade e trecho por segmento (spec 118, T006/T007) contra um Studio em execução.
// Uso: node ui-segment-timing.check.mjs [url]
// Cria pela API uma ação v4 com enter/execute/exit reais, converte para v5 pela UI, edita velocidade e trecho,
// confere a duração total e o tempo máximo da prévia, a recusa de valor inválido e a recusa de salvamento
// enquanto a capacidade `speed`/`trim` estiver desabilitada. Apaga a ação de teste ao final.
import { chromium } from "playwright-core";
import { existsSync, readFileSync } from "node:fs";
import { randomUUID } from "node:crypto";

const url = (process.argv[2] ?? "http://127.0.0.1:18009/avancado").replace(/#.*$/, "");
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(".env.studio", "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
const results = [];
const check = (name, ok, detail = "") => { results.push({ name, ok: Boolean(ok) }); console.log(`${ok ? "ok  " : "FAIL"} ${name}${detail ? " — " + detail : ""}`); };
const api = (path, options = {}) => fetch(new URL("/api/actions" + path, url), { ...options,
  headers: { authorization: "Bearer " + token, "content-type": "application/json", ...(options.headers ?? {}) } });

const catalog = await (await fetch(new URL("/api/source-catalog", url))).json();
const clipNamed = (name) => catalog.items.find(item => item.type === "animation" && item.name === name && item.status === "ready");
const pick = clipNamed("PickUp_Table"), interact = clipNamed("Interact"), throwing = clipNamed("FishingThrow01");
if (!pick || !interact || !throwing) {
  console.log("BLOQUEIO: faltam os clips PickUp_Table, Interact ou FishingThrow01 prontos na geração atual.");
  process.exit(2);
}
const segment = (clip, phase) => ({ id: randomUUID(), clip: { guid: clip.sourceAsset.guid, localFileId: clip.sourceAsset.localFileId },
  durationSeconds: clip.durationSeconds, playback: "once", speed: 1, phase });
const document = {
  schemaVersion: 4, id: randomUUID(), name: "Velocidade 118 teste", catalogGenerationId: catalog.generationId,
  rig: { ...interact.character, signature: interact.rigSignature },
  segments: [segment(pick, "enter"), segment(interact, "execute"), segment(throwing, "exit")],
  prop: null, events: [], repeat: { mode: "once", count: null, stop: null },
};
const createdResponse = await api("", { method: "POST", body: JSON.stringify(document) });
if (createdResponse.status !== 201) {
  console.log("FALHA ao criar a ação de teste: " + createdResponse.status + " " + await createdResponse.text());
  process.exit(1);
}
const created = await createdResponse.json();

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
await context.addInitScript(value => { sessionStorage.setItem("freyja-studio-authoring", value); }, token);
const page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.message));
page.on("dialog", dialog => dialog.accept());

const status = () => page.textContent("#actionComposerStatus");
const waitStatus = (prefix) => page.waitForFunction(text => document.querySelector("#actionComposerStatus").textContent.startsWith(text), prefix, { timeout: 15000 });
// Campo numérico: o change precisa ser disparado após definir o valor (é o que a UI escuta).
const setField = (label, value) => page.$eval(`input[aria-label="${label}"]`, (el, v) => { el.value = String(v); el.dispatchEvent(new Event("change")); }, value);
const readField = (label) => page.$eval(`input[aria-label="${label}"]`, el => Number(el.value));

try {
  await page.goto(url + "#acao");
  await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "action");
  await page.fill("#actionLibraryQuery", created.name);
  await page.locator(".action-library-item", { hasText: created.name }).first().getByRole("button", { name: `Abrir ${created.name}` }).click();
  await waitStatus("Ação aberta");

  check("ação v4 abre com botão de conversão visível", await page.isVisible("#convertActionV5"));
  await page.click("#convertActionV5");
  await page.waitForSelector('input[aria-label^="Velocidade de"]', { timeout: 15000 });
  const speedFields = await page.$$('input[aria-label^="Velocidade de"]');
  check("conversão para v5 mostra velocidade por segmento", speedFields.length === 3, `${speedFields.length} campos`);

  const executeLabel = `Velocidade de ${interact.name}`;
  const exitLabel = `Início do trecho (s) de ${throwing.name}`;
  const exitEndLabel = `Fim do trecho (s) de ${throwing.name}`;
  await setField(executeLabel, 2);
  await page.waitForFunction(() => document.querySelector("#sequenceDuration").textContent === "3.133 s");
  check("velocidade 2 em Interact (2,0 s) reduz a duração total para 3,133 s", (await page.textContent("#sequenceDuration")) === "3.133 s");

  await setField(exitLabel, 0.2);
  await page.waitForFunction(() => document.querySelector("#sequenceDuration").textContent === "2.933 s");
  check("trecho de 0,2 s em FishingThrow01 leva a total a 2,933 s", (await page.textContent("#sequenceDuration")) === "2.933 s");

  const blockText = await page.locator('.timeline-track[data-lane="animation"] button.timeline-clip').nth(2).textContent();
  check("bloco da timeline usa a duração efetiva (1,100 s)", /1\.100 s/.test(blockText), blockText?.trim());

  await setField(`Velocidade de ${interact.name}`, 5);
  await waitStatus("Velocidade deve estar");
  check("velocidade 5 é recusada com mensagem e volta ao valor anterior", (await readField(executeLabel)) === 2 && /Velocidade deve estar/.test(await status()));
  await setField(`Velocidade de ${interact.name}`, 2);
  await page.waitForFunction(() => document.querySelector("#sequenceDuration").textContent === "2.933 s");

  await page.click("#previewSequence");
  await page.waitForFunction(() => Number(document.querySelector("#time").max) > 2.9, null, { timeout: 30000 }).catch(() => {});
  const previewMax = Number(await page.$eval("#time", el => el.max));
  check("prévia usa a duração efetiva (tempo máximo 2,933 s)", Math.abs(previewMax - 2.933) < 0.001, `max=${previewMax}`);

  await page.click("#saveAction");
  await waitStatus("Velocidade ou trecho não aprovados").catch(() => {});
  const saveStatus = await status();
  check("salvar é recusado enquanto speed/trim estão desabilitados, com mensagem clara",
    /Velocidade ou trecho não aprovados/.test(saveStatus), saveStatus.slice(0, 120));

  check("nenhum erro de página durante o fluxo", errors.length === 0, errors.join(" | "));
  void exitEndLabel;
} catch (error) {
  check("fluxo completo sem exceção", false, error.message);
} finally {
  await browser.close();
  const current = await (await api("/" + created.id)).json();
  const removed = await api("/" + created.id, { method: "DELETE", headers: { "if-match": `"${current.revision}"` } });
  check("ação de teste removida pela rota DELETE", removed.status === 200 || removed.status === 204, `status ${removed.status}`);
}
const failed = results.filter(item => !item.ok).length;
console.log(`\n${results.length - failed}/${results.length} verificações ok`);
process.exit(failed ? 1 : 0);
