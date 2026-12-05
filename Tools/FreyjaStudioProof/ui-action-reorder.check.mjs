// Verificação da reordenação livre no compositor (spec 151, T005) contra um Studio em execução.
// Uso: node ui-action-reorder.check.mjs [url]
// Cria pela API uma ação v5: entrada (PickUp_Table), três clips em Execução (Interact, Idle_Rail_Loop em loop, Consume) e saída (FishingThrow01). Abre pela busca da biblioteca e confere:
// Subir o 3º clip de Execução até o topo ⇒ fase Entrada; Descer até o fim ⇒ Saída; o clip em loop subido até
// a fronteira com a Entrada é recusado com a mensagem de loop, junto ao item da lista. Apaga a ação ao final.
import { chromium } from "playwright-core";
import { openDetails } from "./ui-action-panel.mjs";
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

const catalog = await (await fetch(new URL("/api/source-catalog", url))).json();
const clipNamed = (name) => catalog.items.find(item => item.type === "animation" && item.name === name && item.status === "ready");
const names = { enter: "Armature|PickUp_Table", a: "Armature|Interact", c: "Armature|Consume", loop: "Armature|Idle_Rail_Loop", exit: "FishingThrow01" };
const clips = Object.fromEntries(Object.entries(names).map(([key, name]) => [key, clipNamed(name)]));
const missing = Object.entries(names).filter(([key]) => !clips[key]).map(([, name]) => name);
if (missing.length) {
  console.log("BLOQUEIO: faltam clips prontos na geração atual: " + missing.join(", ") + ".");
  process.exit(2);
}
if (clips.loop.loop !== true) {
  console.log("BLOQUEIO: Idle_Rail_Loop não está marcado como loop no catálogo.");
  process.exit(2);
}

// v5: trecho inteiro (clipIn 0 até a duração do clip), corte de entrada e velocidade 1.
const segment = (clip, phase) => ({ id: randomUUID(), clip: { guid: clip.sourceAsset.guid, localFileId: clip.sourceAsset.localFileId },
  durationSeconds: clip.durationSeconds, playback: "once", speed: 1, phase, clipIn: 0, clipOut: clip.durationSeconds, transitionIn: { kind: "cut" } });
const segs = { enter: segment(clips.enter, "enter"), a: segment(clips.a, "execute"),
  loop: segment(clips.loop, "execute"), c: segment(clips.c, "execute"), exit: segment(clips.exit, "exit") };
const document = {
  schemaVersion: 5, id: randomUUID(), name: "Reordenação 151 teste", catalogGenerationId: catalog.generationId,
  rig: { ...clips.a.character, signature: clips.a.rigSignature },
  segments: [segs.enter, segs.a, segs.loop, segs.c, segs.exit],
  prop: null,
  events: [],
  repeat: { mode: "until_stop", count: null, stop: { maxWaitSeconds: 5, onDeadline: "cut_to_exit" } },
};
const createdResponse = await api("", { method: "POST", body: JSON.stringify(document) });
if (createdResponse.status !== 201) {
  console.log("FALHA ao criar a ação de teste: " + createdResponse.status + " " + await createdResponse.text());
  process.exit(1);
}
const original = await createdResponse.json();

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
await context.addInitScript(value => { sessionStorage.setItem("freyja-studio-authoring", value); }, token);
const page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.stack ?? error.message));

const status = () => page.textContent("#actionComposerStatus");
const waitStatus = (prefix) => page.waitForFunction(text => document.querySelector("#actionComposerStatus").textContent.startsWith(text), prefix, { timeout: 15000 });
// Ordem pelos nomes dos clips, na lista de segmentos (a ordem que o autor vê).
const listOrder = () => page.$$eval("#sequenceSegments > li.sequence-segment", items => items.map(item => item.querySelector("strong")?.textContent ?? ""));
const phaseOf = (name) => page.$eval(`#sequenceSegments > li.sequence-segment:has(strong:text-is("${name}")) select`, el => el.value);
const moveButton = (name, direction) => page.getByRole("button", { name: `Mover ${name} para ${direction}` });
const clipSelector = (id) => `.timeline-track[data-lane="animation"] button.timeline-clip[data-segment-id="${id}"]`;

try {
  await page.goto(url + "#acao");
  await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "action");
  await page.waitForSelector("#actionLibraryList .action-library-item", { timeout: 20000 }).catch(() => {});
  await openDetails(page, "actionOpen");
  await page.fill("#actionLibraryQuery", document.name);
  const row = () => page.locator(".action-library-item", { hasText: document.name }).first();
  await row().waitFor({ timeout: 15000 });
  await row().getByRole("button", { name: `Abrir ${document.name}` }).click();
  await waitStatus("Ação aberta");
  check("ação de teste abre pela busca", (await page.inputValue("#actionName")) === document.name);
  const initial = await listOrder();
  check("ordem inicial com cinco segmentos", initial.length === 5, initial.join(" | "));

  // 1. Subir o 3º clip de Execução (Consume) até o topo: a fase segue a posição e vira Entrada.
  for (let step = 0; step < 3; step += 1) {
    await moveButton("Armature|Consume", "cima").click();
    await page.waitForTimeout(250);
  }
  const top = await listOrder();
  check("Subir até o topo leva Consume à primeira posição", top[0] === "Armature|Consume", top.join(" | "));
  check("Consume no topo vira Entrada", (await phaseOf("Armature|Consume")) === "enter", await phaseOf("Armature|Consume").catch(() => "?"));
  check("aviso de fase nova ao subir", /fase agora é Entrada/i.test(await status()), await status());

  // 2. Descer Consume até o fim: vira Saída.
  for (let step = 0; step < 4; step += 1) {
    await moveButton("Armature|Consume", "baixo").click();
    await page.waitForTimeout(250);
  }
  const bottom = await listOrder();
  check("Descer até o fim leva Consume à última posição", bottom[bottom.length - 1] === "Armature|Consume", bottom.join(" | "));
  check("Consume no fim vira Saída", (await phaseOf("Armature|Consume")) === "exit", await phaseOf("Armature|Consume").catch(() => "?"));
  check("Descer no fim não move mais (botão desabilitado)", await moveButton("Armature|Consume", "baixo").isDisabled());

  // 3. Clip em loop solto no topo (pela timeline, teclado) é recusado com a razão, junto ao item da lista.
  const order = await listOrder();
  const loopIndex = order.indexOf("Armature|Idle_Rail_Loop");
  const loopId = document.segments[2].id;
  const consumeId = document.segments[3].id;
  const firstId = document.segments[0].id;
  // Até a posição 2 (logo abaixo do segmento de Entrada) o loop segue em Execução; o passo seguinte cruza a fronteira.
  for (let step = 1; step < loopIndex; step += 1) {
    await page.focus(clipSelector(loopId));
    await page.keyboard.press("ArrowLeft");
    await page.waitForTimeout(300);
  }
  const afterMoves = await listOrder();
  check("clip em loop abaixo da Entrada continua em Execução", afterMoves[1] === "Armature|Idle_Rail_Loop" && (await phaseOf("Armature|Idle_Rail_Loop")) === "execute", afterMoves.join(" | "));
  await page.focus(clipSelector(loopId));
  await page.keyboard.press("ArrowLeft");
  await page.waitForTimeout(300);
  const refusal = await status();
  check("clip em loop no topo é recusado com a mensagem de loop", (await listOrder())[1] === "Armature|Idle_Rail_Loop" && refusal.includes("só é aceita na fase Execução"), refusal);
  const refusedItem = page.locator(`#sequenceSegments > li.sequence-segment[data-segment-id="${loopId}"]`);
  check("item recusado recebe a classe refused e alerta no próprio item", (await refusedItem.getAttribute("class")).includes("refused") &&
    (await refusedItem.locator('[role="alert"]').innerText()).includes("só é aceita na fase Execução"));

  // 4. Arrasto na timeline (mesma operação de Subir/Descer): a prévia mostra a fase resultante ou a recusa, e soltar aplica.
  const dragTo = async (id, targetId) => {
    await page.locator(clipSelector(id)).scrollIntoViewIfNeeded();
    const from = await page.locator(clipSelector(id)).boundingBox();
    await page.locator(clipSelector(targetId)).scrollIntoViewIfNeeded();
    const to = await page.locator(clipSelector(targetId)).boundingBox();
    await page.mouse.move(from.x + from.width / 2, from.y + from.height / 2);
    await page.mouse.down();
    await page.mouse.move(to.x + to.width / 2 + 2, from.y + from.height / 2, { steps: 12 });
    const during = { status: await status(), refused: await page.$eval(clipSelector(id), el => el.classList.contains("refused")) };
    await page.mouse.up();
    await page.waitForTimeout(400);
    return during;
  };
  const dragConsume = await dragTo(consumeId, firstId);
  check("arrasto mostra a fase resultante antes de soltar", dragConsume.status.includes("Soltar aqui: vira Entrada"), dragConsume.status);
  check("arrasto válido não marca o clip como recusado", dragConsume.refused === false);
  check("soltar no topo aplica a fase Entrada", (await listOrder())[0] === "Armature|Consume" && (await phaseOf("Armature|Consume")) === "enter", (await listOrder()).join(" | "));
  const dragLoop = await dragTo(loopId, consumeId);
  check("arrasto do loop para antes da Entrada mostra a recusa", dragLoop.status.includes("só é aceita na fase Execução"), dragLoop.status);
  check("arrasto recusado marca o clip com refused", dragLoop.refused === true);
  check("ao soltar a recusa, a classe refused sai e a ordem fica", !(await page.$eval(clipSelector(loopId), el => el.classList.contains("refused"))) && (await listOrder())[0] === "Armature|Consume" && (await listOrder())[1] === "Armature|PickUp_Table");
} catch (error) {
  check("execução sem exceção", false, error.message.replace(/\x1b\[[0-9;]*m/g, "").split("\n").slice(0, 20).join(" | ") + " | estado: " + await page.textContent("#actionComposerStatus").catch(() => "?"));
} finally {
  check("sem erros de JavaScript na página", errors.length === 0, errors.slice(0, 2).join(" | "));
  await browser.close();
  // Limpeza: apaga a ação de teste pela própria rota DELETE, com a revisão atual.
  const current = await (await api("/" + original.id)).json();
  const removed = await api("/" + original.id, { method: "DELETE", headers: { "if-match": `"${current.revision}"` } });
  check(`apagar ação de teste ${original.id.slice(0, 8)}`, removed.status === 200, `status ${removed.status}`);
  const passed = results.filter(result => result.ok).length;
  console.log(`\n${passed}/${results.length} verificações passaram.`);
  process.exit(passed === results.length ? 0 : 1);
}
