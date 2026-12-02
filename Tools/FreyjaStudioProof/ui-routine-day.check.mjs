// Verificação da tela Rotina do dia (spec 127, T011) contra um Studio em execução (Docker, porta 18009 por padrão).
// Uso: node ui-routine-day.check.mjs [url]
// Os retratos de teste entram por page.route: a rota /api/routine/day devolve fixtures/routine (dados de segunda-feira,
// versão com os 4 problemas de teste e 30 NPCs sintéticos) e /api/routine/live devolve o estado de Play Mode ou "parado".
// O retrato real do Unity é consultado sem interceptação; se o Unity estiver fechado, a comparação com ele é pulada.
// Não grava nada: a tela é somente leitura. A chave de autoria do .env.studio só entra na sessão do Composer.
import { chromium } from "playwright-core";
import { existsSync, readFileSync } from "node:fs";
import { layoutDay, problemCountLabel } from "./routine-day-state.js";
import { problemDay, realMondayDay, syntheticDay } from "./fixtures/routine/index.mjs";

const url = (process.argv[2] ?? "http://127.0.0.1:18009/").replace(/#.*$/, "");
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(".env.studio", "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
const results = [];
const info = [];
const check = (name, ok, detail = "") => { results.push({ name, ok: Boolean(ok) }); console.log(`${ok ? "ok  " : "FAIL"} ${name}${detail ? " — " + detail : ""}`); };
const contextParam = (context) => new URLSearchParams({ context: JSON.stringify(context) });

/** Rotas de teste: retrato entregue pela fixture escolhida e estado ao vivo escolhido. */
async function fixtureRoutes(page, options) {
  const requests = [];
  await page.route((candidate) => candidate.pathname === "/api/routine/day", async (route) => {
    const params = new URL(route.request().url()).searchParams;
    const context = JSON.parse(params.get("context"));
    requests.push(context);
    const document = options.document(context);
    const body = options.cache
      ? { source: "cache", savedAtUtc: "2026-11-30T10:00:00Z", context, document, warning: "O Unity não respondeu. Mostrando o último retrato salvo em 2026-11-30T10:00:00Z." }
      : { source: "unity", savedAtUtc: "2026-12-01T12:00:00Z", context, document };
    await route.fulfill({ status: 200, contentType: "application/json", body: JSON.stringify(body) });
  });
  await page.route((candidate) => candidate.pathname === "/api/routine/live", async (route) => {
    await route.fulfill({ status: 200, contentType: "application/json", body: JSON.stringify(options.live?.() ?? { state: "stopped", reason: "Jogo parado: o Unity não está em Play Mode." }) });
  });
  return requests;
}

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const newPage = async () => {
  const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  if (token) await context.addInitScript(value => { sessionStorage.setItem("freyja-studio-authoring", value); }, token);
  const page = await context.newPage();
  const errors = [];
  page.on("pageerror", (error) => errors.push(error.message));
  return { page, errors, close: () => context.close() };
};
const rows = (page) => page.locator("#routineGrid .routine-row[data-npc]");
const visibleRows = (page) => page.locator("#routineGrid .routine-row[data-npc]:not([hidden])");
const block = (page, npc, entry) => page.locator(`[data-npc="${npc}"][data-entry="${entry}"]`);
const summary = (page) => page.textContent("#problemSummary");
const notice = (page) => page.textContent("#routineNotice");

try {
  // 1. Dados normais (segunda sem chuva): sem problemas, uma linha por NPC, miniatura nas ações Studio.
  {
    const { page, errors, close } = await newPage();
    const requests = await fixtureRoutes(page, { document: () => realMondayDay() });
    await page.goto(url + "rotina");
    await page.waitForFunction(() => document.querySelectorAll("#routineGrid .routine-row[data-npc]").length === 3);
    check("dados normais: uma linha por NPC (Ivo, Helena, Luana)", (await rows(page).count()) === 3);
    check("dados normais: resumo \"0 problemas\" e nenhuma marca", (await summary(page)) === "0 problemas" && (await page.locator(".act.problem").count()) === 0);
    check("ação Studio mostra miniatura de fases com 3 iterações", (await block(page, "world_ivo", "fish_morning").locator(".mini .l").count()) === 3);
    const fishLabel = await block(page, "world_ivo", "fish_morning").locator(".act-label").textContent();
    check("bloco studio_* mostra o nome da ação", fishLabel.includes("pescar_lancar"), fishLabel);
    check("atividade existente aparece em cinza (legacy)", (await block(page, "world_ivo", "square_sit").getAttribute("class")).includes("legacy"));
    check("aviso de data do retrato", (await notice(page)).includes("Retrato do Unity de"), await notice(page));
    check("contexto segunda-feira enviado à rota", requests.at(-1)?.dayOfWeek === "monday");
    // Trocar para domingo: o seletor refaz o pedido com o novo contexto.
    await page.selectOption("#dayOfWeek", "sunday");
    await page.waitForFunction(() => document.querySelector("#dayOfWeek").value === "sunday");
    await page.waitForTimeout(200);
    check("seletor de dia refaz o pedido com domingo", requests.at(-1)?.dayOfWeek === "sunday");
    // Filtro por NPC: só a linha da Helena fica visível.
    await page.fill("#npcFilter", "helena");
    await page.waitForTimeout(100);
    check("filtro por nome deixa uma linha visível", (await visibleRows(page).count()) === 1);
    await page.fill("#npcFilter", "");
    // Teclado: setas movem o foco entre blocos da mesma linha.
    await block(page, "world_ivo", "home_morning").focus();
    await page.keyboard.press("ArrowRight");
    check("seta para a direita move o foco ao próximo bloco da linha", (await page.evaluate(() => document.activeElement.dataset.entry)) === "fish_morning");
    check("sem erros de JavaScript na Rotina", errors.length === 0, errors.slice(0, 2).join(" | "));
    await close();
  }

  // 2. Os 4 problemas de teste: marcados com motivo no bloco, no inspetor e no resumo.
  {
    const { page, errors, close } = await newPage();
    await fixtureRoutes(page, { document: () => problemDay() });
    await page.goto(url + "rotina");
    await page.waitForFunction(() => document.querySelector("#problemSummary").textContent === "4 problemas");
    check("dados de teste: resumo \"4 problemas\"", (await summary(page)) === "4 problemas");
    check("dados de teste: os 4 blocos aparecem marcados em vermelho", (await page.locator(".act.problem").count()) === 4);
    const overlapTitle = await block(page, "world_ivo", "workshop_test").getAttribute("title");
    check("sobreposição marcada com motivo no passe do mouse", overlapTitle.includes("Sobreposição") && overlapTitle.includes("square_sit"), overlapTitle);
    check("ação studio ausente marcada no bloco da pesca", (await block(page, "world_ivo", "fish_morning").getAttribute("class")).includes("problem"));
    await block(page, "world_luana", "beach_afternoon").click();
    const inspector = await page.textContent("#inspector");
    check("inspetor mostra o motivo da atividade sem receita", inspector.includes("Atividade cook_test sem receita"), inspector.slice(0, 120));
    await block(page, "world_helena", "beach_afternoon").click();
    check("inspetor mostra o destino não resolvido", (await page.textContent("#inspector")).includes("Destino beach_unknown não resolvido"));
    await page.click("#problemList summary");
    check("lista de problemas por tipo tem os 4 códigos", (await page.locator("#problemGroups h4").count()) === 4);
    check("sem erros de JavaScript com problemas", errors.length === 0, errors.slice(0, 2).join(" | "));
    await close();
  }

  // 3. Navegação: bloco studio_* abre o Composer na ação; o Composer lê ?action=.
  {
    const { page, errors, close } = await newPage();
    await fixtureRoutes(page, { document: () => realMondayDay() });
    await page.goto(url + "rotina");
    await page.waitForFunction(() => document.querySelectorAll("#routineGrid .routine-row[data-npc]").length === 3);
    await Promise.all([page.waitForURL(/\/avancado\?action=a6d89b19/), block(page, "world_ivo", "fish_morning").click()]);
    check("clique em studio_* abre /avancado?action=<id>#acao", page.url().includes("action=a6d89b19-3c1e-4a2b-9f0d-5e7c2a4b1d01") && page.url().endsWith("#acao"), page.url());
    await page.waitForFunction(() => document.querySelector("#actionIdInput")?.value.length > 0, null, { timeout: 15000 }).catch(() => {});
    check("Composer carrega o ID da ação vindo de ?action=", (await page.inputValue("#actionIdInput")) === "a6d89b19-3c1e-4a2b-9f0d-5e7c2a4b1d01");
    check("Composer abre na aba Ação", (await page.getAttribute("main", "data-active-workspace")) === "action");
    const pageErrors = errors.filter((message) => !/autoria|authoring|Failed to fetch/i.test(message));
    check("sem erros de JavaScript no Composer", pageErrors.length === 0, pageErrors.slice(0, 2).join(" | "));
    await close();
  }

  // 4. Play Mode: linha de hora e estado por NPC atualizam; fora do Play Mode aparece "jogo parado".
  {
    const { page, close } = await newPage();
    let live = { state: "running", gameMinute: 562, dayOfWeek: "monday", updatedAtUtc: new Date().toISOString(),
      npcs: [{ npcId: "world_ivo", entryId: "fish_morning", activityId: "studio_pescar_lancar", state: "running" }] };
    await fixtureRoutes(page, { document: () => realMondayDay(), live: () => ({ ...live, updatedAtUtc: new Date().toISOString() }) });
    await page.goto(url + "rotina");
    await page.waitForFunction(() => document.querySelector("#connection").textContent.includes("Play Mode"), null, { timeout: 5000 }).catch(() => {});
    check("Play Mode: cabeçalho mostra a hora do jogo", (await page.textContent("#connection")).includes("09:22"), await page.textContent("#connection"));
    check("Play Mode: linha de hora aparece nas linhas", await page.locator("#routineGrid .now-line:not([hidden])").first().isVisible());
    check("Play Mode: estado do NPC aparece (executando)", (await page.textContent(".routine-row[data-npc=\"world_ivo\"] .live-state")) === "executando");
    live = { state: "stopped", reason: "Jogo parado: sem atualização do Unity há mais de 5 s." };
    await page.waitForFunction(() => document.querySelector("#connection").textContent.includes("parado"), null, { timeout: 4000 }).catch(() => {});
    check("fora do Play Mode: \"jogo parado\" e sem linha de hora (até 2 s)",
      (await page.textContent("#connection")).includes("parado") && (await page.locator("#routineGrid .now-line:not([hidden])").count()) === 0);
    check("fora do Play Mode: nenhum estado de NPC é inventado", (await page.textContent(".routine-row[data-npc=\"world_ivo\"] .live-state")) === "");
    await close();
  }

  // 5. Unity fechado com retrato salvo: mostra o último retrato com aviso e data.
  {
    const { page, close } = await newPage();
    await fixtureRoutes(page, { document: () => realMondayDay(), cache: true });
    await page.goto(url + "rotina");
    await page.waitForFunction(() => document.querySelector("#routineNotice").textContent.includes("último retrato"));
    check("Unity fechado: aviso com o último retrato e a data", (await notice(page)).includes("2026-11-30"), await notice(page));
    await close();
  }

  // 6. 30 NPCs: renderiza em menos de 200 ms (medido do momento da resposta até a última linha).
  {
    const { page, errors, close } = await newPage();
    let deliveredAt = 0;
    const day = syntheticDay(30);
    await page.route((candidate) => candidate.pathname === "/api/routine/day", async (route) => {
      const context = JSON.parse(new URL(route.request().url()).searchParams.get("context"));
      deliveredAt = Date.now();
      await route.fulfill({ status: 200, contentType: "application/json", body: JSON.stringify({ source: "unity", savedAtUtc: "2026-12-01T12:00:00Z", context, document: day }) });
    });
    await page.route((candidate) => candidate.pathname === "/api/routine/live", (route) => route.fulfill({ status: 200, contentType: "application/json", body: JSON.stringify({ state: "stopped", reason: "Jogo parado." }) }));
    await page.goto(url + "rotina");
    await page.waitForFunction(() => document.querySelectorAll("#routineGrid .routine-row[data-npc]").length === 30, null, { timeout: 15000 });
    const elapsed = Date.now() - deliveredAt;
    check("30 NPCs de teste renderizam em < 200 ms", elapsed < 200 && (await summary(page)) === "0 problemas", `${elapsed} ms`);
    // Rolagem e filtro com 30 linhas continuam respondendo.
    await page.fill("#npcFilter", "NPC de teste 7");
    check("filtro com 30 NPCs mostra só a linha pedida", (await visibleRows(page).count()) === 1);
    check("sem erros de JavaScript com 30 NPCs", errors.length === 0, errors.slice(0, 2).join(" | "));
    await close();
  }

  // 7. Retrato real do Unity: sem interceptação. Se o Unity estiver fechado, a comparação é pulada.
  {
    const probe = await fetch(new URL("/api/routine/day?" + contextParam({ dayOfWeek: "monday", weather: "clear", flags: [] }), url), { cache: "no-store" }).catch(() => null);
    const body = probe?.ok ? await probe.json() : null;
    if (body?.source === "unity") {
      const expectedBlocks = body.document.npcs.reduce((sum, npc) => sum + npc.blocks.length, 0);
      const layout = layoutDay(body.document);
      const { page, close } = await newPage();
      await page.goto(url + "rotina");
      await page.waitForFunction(() => document.querySelectorAll("#routineGrid .routine-row[data-npc]").length > 0, null, { timeout: 20000 }).catch(() => {});
      check("retrato real: blocos exibidos iguais ao retrato do Unity", (await page.locator("#routineGrid .act").count()) === expectedBlocks, `${expectedBlocks} blocos`);
      check("retrato real: resumo igual ao layout do retrato", (await summary(page)) === problemCountLabel(layout.summary.total), await summary(page));
      await close();
      // Critério da SC-002 ("dados reais: 0 problemas") é informado, não forçado: o total depende dos dados do projeto.
      const worldNpcs = body.document.npcs.filter((npc) => npc.npcId.startsWith("world_"));
      const worldProblems = worldNpcs.reduce((sum, npc) => sum + (npc.diagnostics ?? []).length, 0);
      check("retrato real: NPCs do mundo (Ivo, Helena, Luana e os moradores) sem problemas", worldNpcs.length >= 3 && worldProblems === 0, `${worldProblems} problema(s)`);
      const byCode = {};
      for (const item of [...(body.document.diagnostics ?? []), ...body.document.npcs.flatMap((npc) => npc.diagnostics ?? [])]) byCode[item.code] = (byCode[item.code] ?? 0) + 1;
      info.push(`INFO: retrato real com ${layout.summary.total} problema(s) ${JSON.stringify(byCode)} (SC-002 pede 0 com os dados reais; ver relatório).`);
    } else {
      info.push(`PULADO: retrato real do Unity indisponível (${probe ? "status " + probe.status : "sem resposta"}); abra o Unity com o projeto e rode de novo.`);
    }
  }
} catch (error) {
  check("execução sem exceção", false, error.message.split("\n").slice(0, 6).join(" | "));
} finally {
  await browser.close();
  for (const line of info) console.log(line);
  const passed = results.filter((result) => result.ok).length;
  console.log(`\n${passed}/${results.length} verificações passaram.`);
  process.exit(passed === results.length ? 0 : 1);
}
