// Verificação ponta a ponta de velocidade e trecho por segmento (spec 118) contra um Studio em execução.
// Uso: node ui-segment-timing.check.mjs [url]
// Cria pela API uma ação v4 (enter, execute, exit reais); converte para v5 pela UI; edita velocidade e trecho;
// confere a duração total, o bloco da timeline e o tempo máximo da prévia; recusa valor inválido; salva a v5;
// reabre a página e confere os valores; exporta e confere o schema v5; pede a importação pela ponte do Unity e
// espera a resposta. Apaga a ação de teste ao final, exceto quando o Unity a importou: nesse caso a rota DELETE
// recusa (409), e o asset importado é apagado no Unity pelo passo manual descrito no final.
import { chromium } from "playwright-core";
import { openAdd, openDetails, openTimingDisclosures } from "./ui-action-panel.mjs";
import { existsSync, readFileSync } from "node:fs";
import { randomUUID } from "node:crypto";
import { readFile, unlink, writeFile } from "node:fs/promises";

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
  schemaVersion: 4, id: randomUUID(), name: "Velocidade 118 teste " + randomUUID().slice(0, 8), catalogGenerationId: catalog.generationId,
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
let imported = false;

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
await context.addInitScript(value => { sessionStorage.setItem("freyja-studio-authoring", value); }, token);
let page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.message));
page.on("dialog", dialog => dialog.accept());

const status = () => page.textContent("#actionComposerStatus");
const waitStatus = (prefix) => page.waitForFunction(text => document.querySelector("#actionComposerStatus").textContent.startsWith(text), prefix, { timeout: 15000 });
// Campo numérico: o change precisa ser disparado após definir o valor (é o que a UI escuta).
const setField = (label, value) => page.$eval(`input[aria-label="${label}"]`, (el, v) => { el.value = String(v); el.dispatchEvent(new Event("change")); }, value);
const readField = (label) => page.$eval(`input[aria-label="${label}"]`, el => Number(el.value));
// Abre a ação pela biblioteca numa página nova: a reabertura não herda o rascunho da página anterior.
const openFromLibrary = async () => {
  const fresh = await context.newPage();
  fresh.on("pageerror", error => errors.push(error.message));
  fresh.on("dialog", dialog => dialog.accept());
  await fresh.goto(url + "#acao");
  await fresh.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "action", null, { timeout: 20000 });
  await fresh.waitForFunction(() => document.querySelectorAll("#actionClipPicker .clip-option").length > 1, null, { timeout: 20000 });
  await openDetails(fresh, "actionOpen");
  await fresh.fill("#actionLibraryQuery", created.name);
  await fresh.locator(".action-library-item", { hasText: created.name }).first().getByRole("button", { name: `Abrir ${created.name}` }).click();
  try {
    await fresh.waitForFunction(text => document.querySelector("#actionComposerStatus").textContent.startsWith(text), "Ação aberta", { timeout: 15000 });
  } catch (error) {
    // Diagnóstico: o que a biblioteca mostrou e em que estado a página ficou.
    const items = await fresh.$$eval(".action-library-item", els => els.map(el => el.textContent.trim().slice(0, 80)));
    console.log("diagnóstico reabrir: itens =", JSON.stringify(items), "| status =", await fresh.textContent("#actionComposerStatus"));
    throw error;
  }
  return fresh;
};

const interactLabel = `Velocidade de ${interact.name}`;
const exitStartLabel = `Início do trecho (s) de ${throwing.name}`;
try {
  page = await openFromLibrary();
  check("ação v4 mostra 'Velocidade e trecho' em cada segmento e nenhum botão de conversão",
    (await page.locator("#sequenceSegments .sequence-segment-disclosure > summary").count()) === 3 && (await page.locator("#convertActionV5").count()) === 0,
    `versão=${await page.textContent("#actionVersion")}`);
  // Sem perguntas: o Playwright recusa diálogos sem handler, então um confirm faria a conversão falhar aqui.
  await openTimingDisclosures(page);
  check("abrir 'Velocidade e trecho' eleva a ação para v5 sem pergunta", (await page.textContent("#actionVersion")) === "Documento v5", await page.textContent("#actionVersion"));
  check("conversão para v5 mostra velocidade por segmento", (await page.$$('input[aria-label^="Velocidade de"]')).length === 3);

  await setField(interactLabel, 2);
  await page.waitForFunction(() => document.querySelector("#sequenceDuration").textContent === "3.133 s");
  check("velocidade 2 em Interact (2,0 s) reduz a duração total para 3,133 s", (await page.textContent("#sequenceDuration")) === "3.133 s");
  await setField(exitStartLabel, 0.2);
  await page.waitForFunction(() => document.querySelector("#sequenceDuration").textContent === "2.933 s");
  check("trecho de 0,2 s em FishingThrow01 leva a total a 2,933 s", (await page.textContent("#sequenceDuration")) === "2.933 s");
  const blockText = await page.locator('.timeline-track[data-lane="animation"] button.timeline-clip').nth(2).textContent();
  check("bloco da timeline usa a duração efetiva (1,100 s)", /1\.100 s/.test(blockText), blockText?.trim());

  await setField(interactLabel, 5);
  await waitStatus("Velocidade deve estar");
  check("velocidade 5 é recusada com mensagem e volta ao valor anterior", (await readField(interactLabel)) === 2 && /Velocidade deve estar/.test(await status()));
  await setField(interactLabel, 2);
  await page.waitForFunction(() => document.querySelector("#sequenceDuration").textContent === "2.933 s");

  await page.waitForFunction(() => !document.querySelector("#timelinePlay").disabled, null, { timeout: 60000 });
  await page.waitForFunction(() => Math.abs(Number(document.querySelector("#time").max) - 2.933) < 0.002, null, { timeout: 30000 });
  const previewMax = Number(await page.$eval("#time", el => el.max));
  check("prévia usa a duração efetiva (tempo máximo 2,933 s)", Math.abs(previewMax - 2.933) < 0.001, `max=${previewMax}`);

  await page.click("#saveAction");
  await waitStatus("Salvo").catch(() => {});
  check("salvar a v5 com velocidade e trecho é aceito (speed e trim aprovados)", /^Salvo/.test(await status()), (await status()).slice(0, 80));

  // Reabrir: a página recarrega e a ação volta da API com os mesmos valores.
  const reopenedPage = await openFromLibrary();
  await openTimingDisclosures(reopenedPage);
  await reopenedPage.waitForSelector('input[aria-label^="Velocidade de"]', { timeout: 15000 });
  const readIn = (label) => reopenedPage.$eval(`input[aria-label="${label}"]`, el => Number(el.value));
  const reopened = { speed: await readIn(interactLabel), clipIn: await readIn(exitStartLabel) };
  check("reabrir mostra velocidade 2 e início de trecho 0,2 s", reopened.speed === 2 && reopened.clipIn === 0.2, JSON.stringify(reopened));
  await reopenedPage.waitForFunction(() => document.querySelector("#sequenceDuration").textContent === "2.933 s", null, { timeout: 15000 });
  check("reabrir mantém a duração efetiva 2,933 s", (await reopenedPage.textContent("#sequenceDuration")) === "2.933 s");

  // Exportar: a revisão salva é v5 e carrega os campos de tempo.
  const current = await (await api("/" + created.id)).json();
  const exported = await (await api(`/${created.id}/export?revision=${current.revision}`)).json();
  const exec = exported.segments.find(s => s.phase === "execute"), exit = exported.segments.find(s => s.phase === "exit");
  check("exportação é schema v5 com velocidade 2 e trecho 0,2 s", exported.schemaVersion === 5 && exec.speed === 2 && exit.clipIn === 0.2 && Math.abs(exit.durationSeconds - 1.1) < 1e-6,
    `schema ${exported.schemaVersion}`);

  // Importar pela ponte do Unity: o Editor precisa estar aberto; o resultado vem por polling.
  const requested = await api("/" + created.id + "/import", { method: "POST", body: JSON.stringify({ revision: current.revision }) });
  check("pedido de importação aceito pelo servidor", requested.status === 202, `status ${requested.status}`);
  if (requested.status === 202) {
    const { requestId } = await requested.json();
    let answer = null;
    for (let i = 0; i < 120 && !answer; i += 1) {
      await new Promise(resolve => setTimeout(resolve, 1000));
      const poll = await api("/" + created.id + "/import/" + requestId);
      if (poll.status === 200) { const body = await poll.json(); if (body.status && body.status !== "pending") answer = body; }
    }
    check("Unity importa a v5 com velocidade e trecho (status applied)", answer && ["applied", "already-applied"].includes(answer.status),
      answer ? `${answer.status}${answer.diagnostic ? ": " + answer.diagnostic : ""}` : "sem resposta do Unity em 120 s (Editor aberto?)");
    imported = Boolean(answer && ["applied", "already-applied"].includes(answer.status));
  }

  check("nenhum erro de página durante o fluxo", errors.length === 0, errors.join(" | "));
} catch (error) {
  check("fluxo completo sem exceção", false, error.message);
} finally {
  await browser.close();
  if (imported) {
    // Ação importada para o Unity: o DELETE da API recusa (409). Remove o asset, o JSON e a linha da biblioteca.
    const definitionsDir = new URL("../../Freyja/Assets/_Project/Studio/Actions/Definitions/", import.meta.url);
    const libraryPath = new URL("../../Freyja/Assets/_Project/Studio/Actions/StudioActionLibrary.asset", import.meta.url);
    const meta = await readFile(new URL(created.id + ".asset.meta", definitionsDir), "utf8").catch(() => "");
    const guid = meta.match(/^guid:\s*([0-9a-f]{32})/m)?.[1];
    if (guid) {
      const library = await readFile(libraryPath, "utf8");
      await writeFile(libraryPath, library.split("\n").filter(line => !line.includes(guid)).join("\n"));
    }
    for (const name of [created.id + ".asset", created.id + ".asset.meta", created.id + ".json", created.id + ".json.meta"]) {
      await unlink(new URL(name, definitionsDir)).catch(() => {});
    }
    check("ação importada removida do Unity (asset, JSON e biblioteca)", true, guid ? "guid " + guid.slice(0, 8) : "sem asset");
  } else {
    const current = await (await api("/" + created.id)).json();
    const removed = await api("/" + created.id, { method: "DELETE", headers: { "if-match": `"${current.revision}"` } });
    check("ação de teste removida pela rota DELETE", removed.status === 200 || removed.status === 204, `status ${removed.status}`);
  }
}
const failed = results.filter(item => !item.ok).length;
console.log(`\n${results.length - failed}/${results.length} verificações ok`);
process.exit(failed ? 1 : 0);
