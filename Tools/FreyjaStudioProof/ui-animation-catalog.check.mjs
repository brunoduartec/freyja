// Verificação do catálogo com todas as animações (spec 130, T011) contra um Studio em execução.
// Uso: node ui-animation-catalog.check.mjs [origem]   (padrão: http://127.0.0.1:18009)
// A fixture de 150 clipes entra por page.route (/api/source-catalog, /api/tools), e a ponte de pastas e de lote
// é simulada no navegador: nada é gravado no Unity. A chave de autoria vem de STUDIO_AGENT_TOKEN ou de .env.studio e não é impressa.
import { chromium } from "playwright-core";
import { existsSync, readFileSync } from "node:fs";
import { randomUUID } from "node:crypto";
import { toolLibrary } from "./tool-templates.mjs";

const origin = (process.argv[2] ?? "http://127.0.0.1:18009").replace(/\/+$/, "");
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(new URL("./.env.studio", import.meta.url), "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
const fixture = JSON.parse(readFileSync(new URL("./fixtures/animations/source-catalog.json", import.meta.url), "utf8"));
const library = toolLibrary(fixture);
const results = [];
const check = (name, ok, detail = "") => { results.push({ name, ok: Boolean(ok) }); console.log(`${ok ? "ok  " : "FAIL"} ${name}${detail ? " — " + detail : ""}`); };

const readyInteract = library.catalog.find((clip) => clip.name === "Interact");
const readyNoLoop = library.catalog.find((clip) => clip.state === "ready" && !clip.loop);
const readyLoop = library.catalog.find((clip) => clip.state === "ready" && clip.loop);
const incompatible = library.catalog.find((clip) => clip.state === "incompatible");

/** Estado simulado da ponte: pastas, lote e Unity fechado. Nada chega ao Unity real. */
function bridge(unityClosedAtStart) {
  const state = {
    unityClosed: unityClosedAtStart, folderPuts: [], prepares: [],
    folders: fixture.animationFolders.slice(0, 2),
    suggestion: { path: "Assets/Kevin Iglesias/Human Animations", label: "Kevin Iglesias · Human Animations · Fishing", fbxCount: 9 },
    batch: null,
  };
  const folderPayload = () => ({
    animationFolders: state.folders, suggestions: [state.suggestion], knownSuggestions: [],
    source: state.unityClosed ? "cache" : "unity", stale: state.unityClosed,
    warning: state.unityClosed ? "Unity fechado: mostrando a última lista conhecida." : undefined,
    diagnostic: state.unityClosed ? "O Unity não respondeu." : "", observedAtUtc: "2026-12-02T12:00:00Z",
  });
  const route = async (page) => {
    await page.route(/\/api\/source-catalog$/, (r) => r.fulfill({ json: fixture }));
    await page.route(/\/api\/tools$/, (r) => r.fulfill({ json: library }));
    await page.route(/\/api\/source-folders$/, (r) => r.fulfill({ json: folderPayload() }));
    await page.route(/\/api\/source-folders\/animations$/, async (r) => {
      const body = r.request().postDataJSON();
      state.folderPuts.push(body);
      state.folders = body.animationFolders.map((folder) => ({ ...folder, guid: "", diagnostic: "" }));
      await r.fulfill({ json: folderPayload() });
    });
    await page.route(/\/api\/animations\/prepare(\/[^/?]+)?$/, async (r) => {
      const method = r.request().method();
      const id = r.request().url().split("/").pop();
      if (method === "POST") {
        const body = r.request().postDataJSON();
        const requestId = randomUUID();
        state.prepares.push(body.ids);
        state.batch = { requestId, total: body.ids.length, done: 0, cancelled: false };
        return r.fulfill({ status: 202, json: { requestId, status: "running", total: body.ids.length, done: 0, failed: [], skipped: [] } });
      }
      if (method === "DELETE") {
        if (state.batch) state.batch.cancelled = true;
        return r.fulfill({ status: 202, json: { requestId: id, status: "running", cancelRequested: true } });
      }
      if (state.unityClosed) {
        return r.fulfill({ json: { requestId: id, status: "failed", total: 0, done: 0, failed: [],
          diagnostic: "O Unity não respondeu ao lote. Abra o projeto no Unity e tente de novo." } });
      }
      const batch = state.batch;
      if (batch && !batch.cancelled && batch.done < batch.total) batch.done = Math.min(batch.total, batch.done + 25);
      const status = batch?.cancelled ? "cancelled" : batch && batch.done >= batch.total ? "done" : "running";
      return r.fulfill({ json: { requestId: id, status, total: batch?.total ?? 0, done: batch?.done ?? 0, failed: [] } });
    });
  };
  return { state, route };
}

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const errors = [];

async function openPage(path, { unityClosed = false } = {}) {
  const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  await context.addInitScript((value) => { sessionStorage.setItem("freyja-studio-authoring", value); }, token ?? "");
  const page = await context.newPage();
  page.on("pageerror", (error) => errors.push(error.message));
  const sim = bridge(unityClosed);
  await sim.route(page);
  await page.goto(origin + path, { waitUntil: "domcontentloaded" });
  return { context, page, sim };
}

const summary = (page, prefix) => page.textContent(`#${prefix}-count`);
const hidden = (page, id) => page.$eval(`#${id}`, (el) => el.value);

try {
  if (!token) throw new Error("Defina STUDIO_AGENT_TOKEN ou .env.studio para o check de lote.");

  // ---------------- Template Editor (/) ----------------
  const tpl = await openPage("/");
  const p = tpl.page;
  await p.waitForFunction(() => document.querySelector("#tpl-clip-count")?.textContent?.includes("de 150"), null, { timeout: 30000 });
  const first = await summary(p, "tpl-clip");
  check("Template Editor lista os 150 clipes do catálogo", first.includes("150 de 150"), first);
  check("contagem por estado no resumo (44 prontas, 97 não preparadas, 6 incompatíveis, 3 ignoradas)",
    /44 prontas · 97 não preparadas · 6 incompatíveis · 3 ignoradas/.test(first), first);
  const rendered = await p.$$eval("#animationPicker .clip-option", (nodes) => nodes.length);
  check("janela de itens: no máximo 60 linhas no DOM", rendered > 0 && rendered <= 60, `${rendered} opções renderizadas`);

  const timing = await p.evaluate(() => {
    const input = document.querySelector("#tpl-clip-search");
    const t0 = performance.now();
    input.value = "fishing";
    input.dispatchEvent(new Event("input"));
    return performance.now() - t0;
  });
  check("busca responde em menos de 100 ms", timing < 100, `${timing.toFixed(1)} ms`);
  check("busca por 'fishing' acha 11 clipes (9 de pesca e 2 de Tools)", (await summary(p, "tpl-clip")).includes("11 de 150"));
  await p.fill("#tpl-clip-search", "");
  await p.selectOption('#animationPicker [data-filter="group"]', "Work/Fishing");
  check("filtro de grupo Work/Fishing: 9 clipes", (await summary(p, "tpl-clip")).includes("9 de 150"));
  await p.selectOption('#animationPicker [data-filter="group"]', "");

  await p.fill("#tpl-clip-search", "Interact");
  await p.click(`#animationPicker .clip-option[data-id="${readyInteract.id}"]`);
  check("clipe pronto escolhido grava o id no campo da animação", (await hidden(p, "animation")) === readyInteract.id);
  await p.fill("#tpl-clip-search", "");
  await p.selectOption('#animationPicker [data-filter="state"]', "not-prepared");
  check("seleção persiste ao filtrar: o clipe escolhido fica pinado fora do filtro",
    Boolean(await p.$(`#animationPicker .clip-option.pinned[data-id="${readyInteract.id}"]`)));
  check("o campo da animação continua com o clipe escolhido", (await hidden(p, "animation")) === readyInteract.id);
  await p.selectOption('#animationPicker [data-filter="state"]', "");

  await p.fill("#tpl-clip-search", incompatible.displayName.split(" ")[0]);
  const incompatibleNode = await p.$(`#animationPicker .clip-option[data-id="${incompatible.id}"]`);
  // aria-disabled faz o Playwright esperar um clique habilitado; forçado, o clique chega ao seletor, que deve recusá-lo.
  await incompatibleNode.click({ force: true });
  const disabled = await incompatibleNode.getAttribute("aria-disabled");
  const refusal = await p.textContent(".clip-picker-status");
  check("clipe incompatível visível, com aria-disabled e motivo", disabled === "true" && /Incompatível/.test(refusal), refusal);
  check("clipe incompatível não é selecionado", (await hidden(p, "animation")) === readyInteract.id);
  await p.fill("#tpl-clip-search", "");

  await p.selectOption('#animationPicker [data-filter="state"]', "ready");
  await p.focus("#tpl-clip-search");
  await p.keyboard.press("ArrowDown");
  await p.keyboard.press("ArrowDown");
  const activeId = await p.getAttribute("#tpl-clip-search", "aria-activedescendant");
  const expectedId = activeId ? await (await p.$(`#${activeId}`)).getAttribute("data-id") : null;
  await p.keyboard.press("Enter");
  check("teclado: setas movem a opção ativa e Enter escolhe", Boolean(expectedId) && (await hidden(p, "animation")) === expectedId);
  await p.fill("#tpl-clip-search", "xyzinexistente");
  check("busca sem resultado mostra mensagem", (await p.textContent("#animationPicker .clip-picker-empty")).includes("Nenhuma"));
  await p.keyboard.press("Escape");
  check("Esc limpa a busca", (await p.inputValue("#tpl-clip-search")) === "");
  check("combobox ligado à lista e ao rótulo", (await p.getAttribute("#tpl-clip-search", "aria-controls")) === "tpl-clip-list" &&
    (await p.getAttribute("#tpl-clip-list", "role")) === "listbox");
  await p.selectOption('#animationPicker [data-filter="state"]', "");

  await p.selectOption('#animationPicker [data-filter="state"]', "not-prepared");
  const visibleButton = await p.textContent('#animationPicker [data-action="prepare-visible"]');
  check("botão 'Preparar visíveis' conta os não preparados", /Preparar visíveis \(97\)/.test(visibleButton), visibleButton);
  await p.click('#animationPicker [data-action="prepare-visible"]');
  await p.waitForSelector('#animationPicker [data-action="cancel"]:not([hidden])', { timeout: 10000 });
  check("lote: progresso aparece e o botão de cancelar fica visível", await p.isVisible(".clip-picker-progress"));
  await p.waitForFunction(() => /de 97/.test(document.querySelector(".clip-picker-status")?.textContent ?? ""), null, { timeout: 15000 });
  check("lote: o status mostra progresso de 97 clipes", /de 97/.test(await p.textContent(".clip-picker-status")));
  await p.click('#animationPicker [data-action="cancel"]');
  await p.waitForFunction(() => /cancelado/.test(document.querySelector(".clip-picker-status")?.textContent ?? ""), null, { timeout: 15000 });
  check("lote: cancelamento encerra com mensagem de cancelado", /cancelado/.test(await p.textContent(".clip-picker-status")));
  check("lote: pedido enviado com os 97 ids não preparados", tpl.sim.state.prepares.length === 1 && tpl.sim.state.prepares[0].length === 97,
    `${tpl.sim.state.prepares[0]?.length ?? 0} ids`);
  await tpl.context.close();

  // Unity fechado no Template Editor
  const closed = await openPage("/", { unityClosed: true });
  await closed.page.waitForFunction(() => document.querySelector("#tpl-clip-count")?.textContent?.includes("de 150"), null, { timeout: 30000 });
  await closed.page.selectOption('#animationPicker [data-filter="state"]', "not-prepared");
  await closed.page.waitForSelector('#animationPicker [data-action="prepare-visible"]:not([disabled])', { timeout: 10000 });
  await closed.page.click('#animationPicker [data-action="prepare-visible"]');
  await closed.page.waitForFunction(() => /não respondeu|não concluído/.test(document.querySelector(".clip-picker-status")?.textContent ?? ""), null, { timeout: 20000 });
  check("Unity fechado: lote falha com instrução clara, sem travar o seletor",
    /Unity/.test(await closed.page.textContent(".clip-picker-status")), await closed.page.textContent(".clip-picker-status"));
  await closed.page.selectOption('#animationPicker [data-filter="state"]', "");
  check("Unity fechado: a lista continua visível com os 150 clipes", (await summary(closed.page, "tpl-clip")).includes("150 de 150"));
  await closed.context.close();

  // ---------------- Composer (/avancado, aba Ação) ----------------
  const comp = await openPage("/avancado");
  const c = comp.page;
  await c.waitForFunction(() => document.querySelector("#act-clip-count")?.textContent?.includes("de 150"), null, { timeout: 30000 });
  check("Composer (Ação) lista os 150 clipes no seletor de clip", (await summary(c, "act-clip")).includes("150 de 150"));
  await c.fill("#act-clip-search", readyNoLoop.displayName);
  await c.click(`#actionClipPicker .clip-option[data-id="${readyNoLoop.id}"]`);
  check("Composer: clipe pronto e sem loop é escolhido em #actionClip", (await hidden(c, "actionClip")) === readyNoLoop.id);
  check("Composer: botão de adicionar o clipe fica habilitado", await c.isEnabled("#addActionClip"));
  await c.fill("#act-clip-search", "");
  // No Composer, clipe em loop é "incompatível" (sequências não aceitam loop): fica visível, com o motivo.
  await c.fill("#act-clip-search", readyLoop.displayName);
  await (await c.$(`#actionClipPicker .clip-option[data-id="${readyLoop.id}"]`)).click({ force: true });
  const loopStatus = await c.textContent("#actionClipPicker .clip-picker-status");
  check("Composer: clipe em loop visível, não selecionável, com o motivo",
    (await hidden(c, "actionClip")) === readyNoLoop.id && /loop/i.test(loopStatus), loopStatus);
  await c.fill("#act-clip-search", incompatible.displayName.split(" ")[0]);
  await (await c.$(`#actionClipPicker .clip-option[data-id="${incompatible.id}"]`)).click({ force: true });
  const incompatibleStatus = await c.textContent("#actionClipPicker .clip-picker-status");
  check("Composer: incompatível não é escolhido e mostra o motivo",
    (await hidden(c, "actionClip")) === readyNoLoop.id && /Incompatível/.test(incompatibleStatus), incompatibleStatus);
  await c.fill("#act-clip-search", "");

  // Configurações: pastas de animação (lista, adicionar com confirmação, salvar pela API).
  await c.click("#studioSettingsButton");
  await c.waitForFunction(() => document.getElementById("studioSettings")?.open === true, null, { timeout: 15000 });
  await c.waitForFunction(() => document.querySelectorAll("#animationFoldersPanel .folder-row").length === 2, null, { timeout: 15000 });
  check("Configurações lista as pastas de animação lidas do Unity", (await c.$$("#animationFoldersPanel .folder-row")).length === 2);
  await c.fill('#animationFoldersPanel .folder-add input[name="path"]', "Assets");
  await c.click('#animationFoldersPanel .folder-add button[type="submit"]');
  check("pasta ampla demais é recusada no painel", (await c.textContent("#animationFoldersPanel .folder-error")).includes("Caminho inválido"));
  await c.click('#animationFoldersPanel .folder-suggestion [data-action="suggest"]');
  await c.click('#animationFoldersPanel .folder-suggestion [data-action="confirm-suggest"]');
  check("sugestão só entra depois de confirmada", (await c.$$("#animationFoldersPanel .folder-row")).length === 3);
  await c.click('#animationFoldersPanel [data-action="save"]');
  await c.waitForFunction(() => /Pastas salvas/.test(document.querySelector("#animationFoldersPanel .folders-status")?.textContent ?? ""), null, { timeout: 15000 });
  check("salvar envia a lista completa (3 pastas) pela API", comp.sim.state.folderPuts.at(-1)?.animationFolders.length === 3);
  await c.keyboard.press("Escape");
  await comp.context.close();

  // Unity fechado: o diálogo mostra a última lista com aviso
  const compClosed = await openPage("/avancado", { unityClosed: true });
  await compClosed.page.click("#studioSettingsButton");
  await compClosed.page.waitForFunction(() => /Unity fechado/.test(document.querySelector("#animationFoldersPanel .folders-status")?.textContent ?? ""), null, { timeout: 20000 });
  const closedStatus = await compClosed.page.textContent("#animationFoldersPanel .folders-status");
  check("Composer com Unity fechado mostra a última lista com aviso", /Unity fechado/.test(closedStatus), closedStatus);
  await compClosed.context.close();
} catch (error) {
  console.log("ERRO: " + error.message);
  results.push({ name: "execução", ok: false });
} finally {
  await browser.close();
}

const relevant = errors.filter((message) => !/ResizeObserver|Failed to load resource/.test(message));
check("sem erros de página (pageerror)", relevant.length === 0, relevant.slice(0, 3).join(" | "));
const failed = results.filter((entry) => !entry.ok);
console.log(`\n${results.length - failed.length} de ${results.length} verificações passaram.`);
process.exit(failed.length ? 1 : 0);
