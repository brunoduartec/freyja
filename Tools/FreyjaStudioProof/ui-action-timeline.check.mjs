// Verificação da biblioteca e da timeline de ações (spec 117, T010) contra um Studio em execução.
// Uso: node ui-action-timeline.check.mjs [url]
// Cria pela API uma ação v4 (entrada, dois trechos de execução, saída, prop FishingRod anexado no 1º trecho),
// abre pela busca da biblioteca, duplica, confere a reordenação por teclado e por arrastar, a fase que segue a
// posição (spec 151), o marcador (numérico e arrastado), o botão Parar e a integridade dos eventos. Apaga as duas ações ao final.
import { chromium } from "playwright-core";
import { openAdd, openDetails } from "./ui-action-panel.mjs";
import { existsSync, readFileSync } from "node:fs";
import { randomUUID } from "node:crypto";

const url = (process.argv[2] ?? "http://127.0.0.1:18009/").replace(/#.*$/, "");
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(".env.studio", "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
const results = [];
const check = (name, ok, detail = "") => { results.push({ name, ok: Boolean(ok) }); console.log(`${ok ? "ok  " : "FAIL"} ${name}${detail ? " — " + detail : ""}`); };
const api = (path, options = {}) => fetch(new URL("/api/actions" + path, url), { ...options,
  headers: { authorization: "Bearer " + token, "content-type": "application/json", ...(options.headers ?? {}) } });

// Documento v4 montado a partir do catálogo publicado na geração atual.
const catalog = await (await fetch(new URL("/api/source-catalog", url))).json();
const clipNamed = (name) => catalog.items.find(item => item.type === "animation" && item.name === name && item.status === "ready");
const pick = clipNamed("PickUp_Table"), interact = clipNamed("Interact"), throwing = clipNamed("FishingThrow01");
const prop = catalog.items.find(item => item.type === "prop" && item.name === "FishingRod" && item.status === "ready");
if (!pick || !interact || !throwing || !prop) {
  console.log("BLOQUEIO: faltam clips (PickUp_Table, Interact, FishingThrow01) ou o prop FishingRod prontos na geração atual.");
  process.exit(2);
}
const anchorBone = interact.bones.find(bone => bone.semanticId === "RightHand");
const segment = (clip, phase) => ({ id: randomUUID(), clip: { guid: clip.sourceAsset.guid, localFileId: clip.sourceAsset.localFileId },
  durationSeconds: clip.durationSeconds, playback: "once", speed: 1, phase });
const propId = randomUUID();
const firstExecute = segment(interact, "execute");
const document = {
  schemaVersion: 4, id: randomUUID(), name: "Timeline 117 teste", catalogGenerationId: catalog.generationId,
  rig: { ...interact.character, signature: interact.rigSignature },
  segments: [segment(pick, "enter"), firstExecute, segment(pick, "execute"), segment(throwing, "exit")],
  prop: { id: propId, asset: { guid: prop.sourceAsset.guid, localFileId: prop.sourceAsset.localFileId },
    anchor: { semanticId: "RightHand", nodePath: anchorBone.nodePath },
    fit: { localPosition: [0, 0, 0], localRotation: [0, 0, 0, 1], localScale: [1, 1, 1], localPivot: [0, 0, 0] } },
  events: [
    { id: randomUUID(), propInstanceId: propId, type: "attach", segmentId: firstExecute.id, localTimeSeconds: 0.2 },
    { id: randomUUID(), propInstanceId: propId, type: "detach", segmentId: firstExecute.id, localTimeSeconds: 1.5 },
  ],
  repeat: { mode: "until_stop", count: null, stop: { maxWaitSeconds: 5, onDeadline: "cut_to_exit" } },
};
const createdResponse = await api("", { method: "POST", body: JSON.stringify(document) });
if (createdResponse.status !== 201) {
  console.log("FALHA ao criar a ação de teste: " + createdResponse.status + " " + await createdResponse.text());
  process.exit(1);
}
const original = await createdResponse.json();
let copyId = null;

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
await context.addInitScript(value => { sessionStorage.setItem("freyja-studio-authoring", value); }, token);
const page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.stack ?? error.message));

const status = () => page.textContent("#actionComposerStatus");
const waitStatus = (prefix) => page.waitForFunction(text => document.querySelector("#actionComposerStatus").textContent.startsWith(text), prefix, { timeout: 15000 });
const order = () => page.$$eval('.timeline-track[data-lane="animation"] button.timeline-clip[data-segment-id]', els => els.map(el => el.dataset.segmentId));
const center = async (selector) => { const box = await page.locator(selector).boundingBox(); return { x: box.x + box.width / 2, y: box.y + box.height / 2, box }; };
const clipSelector = (id) => `.timeline-track[data-lane="animation"] button.timeline-clip[data-segment-id="${id}"]`;
// A cópia tem IDs de evento novos: o attach editável é achado pelo tipo, não pelo ID da original.
const attachSelector = `.timeline-track[data-lane="events"] button.timeline-marker.attach:not(.faded)`;

try {
  await page.goto(url + "#acao");
  await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "action");
  await page.waitForSelector("#actionLibraryList .action-library-item", { timeout: 20000 }).catch(() => {});

  // Lista e busca: encontrar a ação pelo nome em 2 interações (preencher a busca e abrir).
  await openDetails(page, "actionOpen");
  await page.fill("#actionLibraryQuery", document.name);
  const row = () => page.locator(".action-library-item", { hasText: document.name }).first();
  await row().waitFor({ timeout: 15000 });
  await row().getByRole("button", { name: `Abrir ${document.name}` }).click();
  await waitStatus("Ação aberta");
  check("busca por nome encontra a ação e abre em 2 interações", (await page.inputValue("#actionName")) === document.name);
  check("timeline mostra as quatro faixas", (await page.locator("#timelineLanes .timeline-row").count()) === 4);

  // Duplicar: a cópia é aberta, tem nome próprio e a original fica intacta.
  await row().getByRole("button", { name: `Duplicar ${document.name}` }).click();
  // Espera a troca de ID (a cópia abre); a mensagem anterior "Ação aberta" não serve de sinal.
  await page.waitForFunction(id => document.querySelector("#actionIdInput").value !== id, original.id, { timeout: 15000 });
  await waitStatus("Ação aberta");
  copyId = await page.inputValue("#actionIdInput");
  check("duplicar cria cópia com nome (cópia) e ID novo", (await page.inputValue("#actionName")) === document.name + " (cópia)" && copyId !== original.id);
  const originalNow = await (await api("/" + original.id)).json();
  check("duplicar não altera a original", originalNow.revision === original.revision);

  // Teclado e arrastar: mesma operação, mesma ordem final.
  const start = await order();
  check("cópia abre com quatro clips na ordem da sequência", start.length === 4, start.join(","));
  await page.focus(clipSelector(start[1]));
  await page.keyboard.press("ArrowRight");
  await page.waitForTimeout(300);
  const byKeyboard = await order();
  check("teclado move clip de execução para a direita", byKeyboard[2] === start[1] && byKeyboard[1] === start[2], byKeyboard.join(","));
  await page.keyboard.press("ArrowLeft");
  await page.waitForTimeout(200);
  check("teclado desfaz a ordem", JSON.stringify(await order()) === JSON.stringify(start));

  // Spec 151: a fase segue a posição. Entrada movida para o meio da Execução vira Execução (não é recusada).
  await page.focus(clipSelector(start[0]));
  await page.keyboard.press("ArrowRight");
  await page.waitForTimeout(300);
  check("entrada movida para o meio da execução vira Execução e avisa", JSON.stringify(await order()) === JSON.stringify([start[1], start[0], start[2], start[3]]) && (await status()).includes("A fase agora é Execução"), await status());
  await page.keyboard.press("ArrowLeft");
  await page.waitForTimeout(300);
  check("voltar ao topo restaura a ordem e a fase Entrada", JSON.stringify(await order()) === JSON.stringify(start) && (await status()).includes("A fase agora é Entrada"), await status());

  const from = await center(clipSelector(start[1]));
  const to = await center(clipSelector(start[2]));
  await page.mouse.move(from.x, from.y);
  await page.mouse.down();
  await page.mouse.move(to.x + 4, from.y, { steps: 12 });
  await page.mouse.up();
  await page.waitForTimeout(300);
  check("arrastar produz a mesma ordem que o teclado", JSON.stringify(await order()) === JSON.stringify(byKeyboard), (await order()).join(","));

  // Marcador: valor digitado no inspetor (fora do segmento é recusado; dentro, gravado em 1 ms).
  await page.click(attachSelector);
  const input = page.locator("#timelineInspector input[type=number]");
  await input.fill("9");
  await input.dispatchEvent("change");
  await waitStatus("Fora do segmento");
  check("marcador fora do segmento é recusado com explicação", (await status()).includes("Fora do segmento"));
  await input.fill("0.5");
  await input.dispatchEvent("change");
  await waitStatus("Marcador movido");
  check("marcador digitado grava o tempo local", (await page.inputValue("#timelineInspector input[type=number]")) === "0.500");

  // Marcador arrastado: solto fora do clip é recusado; solto dentro grava.
  const attachAt = await center(attachSelector);
  const track = await page.locator('.timeline-track[data-lane="events"]').boundingBox();
  await page.mouse.move(attachAt.x, attachAt.y);
  await page.mouse.down();
  await page.mouse.move(track.x + 2, attachAt.y, { steps: 8 });
  await page.mouse.up();
  await waitStatus("Recusado");
  check("marcador arrastado para fora do clip é recusado", (await status()).startsWith("Recusado"));
  const clipCentre = await center(clipSelector(start[1]));
  const markerNow = await center(attachSelector);
  await page.mouse.move(markerNow.x, markerNow.y);
  await page.mouse.down();
  await page.mouse.move(clipCentre.x, markerNow.y, { steps: 8 });
  await page.mouse.up();
  await waitStatus("Marcador movido");
  check("marcador arrastado para dentro do clip é gravado", (await status()).startsWith("Marcador movido"));

  // Parar: volta ao início, pausa e mantém o rascunho.
  await page.waitForFunction(() => !document.querySelector("#timelinePlay").disabled, null, { timeout: 60000 });
  await page.waitForTimeout(400);
  await page.click("#timelineStop");
  await waitStatus("Parado no início");
  const playheadLeft = await page.$eval('.timeline-track[data-lane="phase"] .timeline-playhead', el => el.style.left);
  check("Parar volta o playhead ao início e mantém o rascunho", playheadLeft === "0%" && (await page.inputValue("#actionName")) === document.name + " (cópia)", playheadLeft);

  // Eventos preservados depois de reordenar, duplicar e mover: dois marcadores editáveis e quatro clips.
  const editableMarkers = await page.locator('.timeline-track[data-lane="events"] button.timeline-marker:not(.faded)').count();
  check("eventos preservados após reordenar, duplicar e mover (attach e detach)", editableMarkers === 2 && (await order()).length === 4, `${editableMarkers} marcadores`);
} catch (error) {
  check("execução sem exceção", false, error.message.replace(/\x1b\[[0-9;]*m/g, "").split("\n").slice(0, 20).join(" | ") + " | estado: " + await page.textContent("#actionComposerStatus").catch(() => "?") + " | id: " + await page.inputValue("#actionIdInput").catch(() => "?"));
} finally {
  check("sem erros de JavaScript na página", errors.length === 0, errors.slice(0, 2).join(" | "));
  await browser.close();
  // Limpeza: apaga as ações de teste pela própria rota DELETE, com a revisão atual.
  for (const id of [...new Set([copyId, original.id].filter(Boolean))]) {
    const current = await (await api("/" + id)).json();
    const removed = await api("/" + id, { method: "DELETE", headers: { "if-match": `"${current.revision}"` } });
    check(`apagar ação de teste ${id.slice(0, 8)}`, removed.status === 200, `status ${removed.status}`);
  }
  const passed = results.filter(result => result.ok).length;
  console.log(`\n${passed}/${results.length} verificações passaram.`);
  process.exit(passed === results.length ? 0 : 1);
}
