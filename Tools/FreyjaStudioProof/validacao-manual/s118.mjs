// Validação manual da spec 118 (velocidade, trecho e transição). Não commitar.
// Itens 15 a 19. Ações de teste com prefixo "ZZ118 "; a ação real nunca é alterada nem apagada.
import { openBrowser, newPage, shot, Log, sleep, api, ORIGIN } from "./lib.mjs";
import { randomUUID } from "node:crypto";
import { readdirSync } from "node:fs";

const SPEC = "118-timing";
const log = new Log(SPEC);
const REAL = "a6d89b19-2376-4715-9bde-2bd8d20c3964";
const BASE_NAME = "ZZ118 base";
const V5_NAME = "ZZ118 v5";
const DEFS = "/Users/bruno.duartec/Documents/Projects/Freyja/Freyja/Assets/_Project/Studio/Actions/Definitions";

const created = [];
const dialogs = [];
let browser, page;
const errorsAll = [];

const step = async (id, title, fn) => {
  try { await fn(); }
  catch (e) { log.item(id, title, "FALHOU", "exceção: " + e.message.split("\n")[0]); }
};
const T = sel => page.$eval(sel, el => el.textContent.trim()).catch(() => "(ausente)");
const blockAt = i => page.locator('.timeline-track[data-lane="animation"] button.timeline-clip').nth(i).textContent().then(t => t.trim()).catch(() => "(ausente)");
const setField = (label, value) => page.$eval(`input[aria-label="${label}"]`, (el, v) => { el.value = String(v); el.dispatchEvent(new Event("change")); }, value);
const waitDuration = (text, timeout = 8000) => page.waitForFunction(t => document.querySelector("#sequenceDuration").textContent === t, text, { timeout }).then(() => true, () => false);
const waitStatusPrefix = (prefix, timeout = 15000) => page.waitForFunction(t => document.querySelector("#actionComposerStatus").textContent.startsWith(t), prefix, { timeout }).then(() => true, () => false);

// Abre uma ação da biblioteca numa página nova (sem rascunho herdado).
const openFromLibrary = async (name) => {
  if (page) await page.close().catch(() => {});
  page = await newPage(browser);
  page.on("dialog", async d => { dialogs.push(d.message()); await d.accept(); });
  await page.goto(ORIGIN + "/avancado#acao");
  await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "action", null, { timeout: 20000 });
  await page.waitForFunction(() => document.querySelectorAll("#actionClip option").length > 1, null, { timeout: 20000 });
  await page.fill("#actionLibraryQuery", name);
  await page.locator(".action-library-item", { hasText: name }).first().getByRole("button", { name: `Abrir ${name}` }).click();
  await waitStatusPrefix("Ação aberta");
  return page;
};

// Documento v4 de teste: mesma estrutura da ação real (Entrada PickUp_Table, Execução Interact until_stop 5 s, Saída FishingThrow01, prop com attach 0 s e detach 2 s).
const makeDoc = (catalog, real, name) => {
  const clipOf = n => catalog.items.find(i => i.type === "animation" && i.name === n && i.status === "ready");
  const picks = [[clipOf("PickUp_Table"), "enter"], [clipOf("Interact"), "execute"], [clipOf("FishingThrow01"), "exit"]];
  if (picks.some(([c]) => !c)) throw new Error("faltam clips no catálogo");
  const segments = picks.map(([clip, phase]) => ({ id: randomUUID(), clip: { guid: clip.sourceAsset.guid, localFileId: clip.sourceAsset.localFileId },
    durationSeconds: clip.durationSeconds, playback: "once", speed: 1, phase }));
  const propId = randomUUID();
  const exec = segments[1].id;
  return {
    schemaVersion: 4, id: randomUUID(), name, catalogGenerationId: catalog.generationId,
    rig: { ...clipOf("Interact").character, signature: clipOf("Interact").rigSignature },
    segments,
    prop: { id: propId, asset: real.prop.asset, anchor: real.prop.anchor, fit: real.prop.fit },
    events: [
      { id: randomUUID(), propInstanceId: propId, type: "attach", segmentId: exec, localTimeSeconds: 0 },
      { id: randomUUID(), propInstanceId: propId, type: "detach", segmentId: exec, localTimeSeconds: 2 },
    ],
    repeat: { mode: "until_stop", count: null, stop: { maxWaitSeconds: 5, onDeadline: "cut_to_exit" } },
  };
};

const realBefore = await api("GET", `/api/actions/${REAL}`);
const realRevisionBefore = realBefore.json?.revision;
const catalog = await (await fetch(ORIGIN + "/api/source-catalog")).json();
browser = await openBrowser();

try {
  // ---------- Preparação ----------
  const baseDoc = makeDoc(catalog, realBefore.json, BASE_NAME);
  const baseRes = await api("POST", "/api/actions", baseDoc);
  if (baseRes.status !== 201) throw new Error("falha ao criar ZZ118 base: " + baseRes.status + " " + JSON.stringify(baseRes.json).slice(0, 200));
  created.push(baseRes.json.id);
  // Duplicata: mesmo conteúdo com novos IDs, nome ZZ118 v5 (trabalho sempre nesta).
  const v5Res = await api("POST", "/api/actions", makeDoc(catalog, realBefore.json, V5_NAME));
  if (v5Res.status !== 201) throw new Error("falha ao criar ZZ118 v5: " + v5Res.status + " " + JSON.stringify(v5Res.json).slice(0, 200));
  created.push(v5Res.json.id);
  const v5Id = v5Res.json.id;
  console.log("preparação ok: base", baseRes.json.id, "v5", v5Id);

  // ---------- Item 15: conversão para v5 ----------
  await step("15", "Conversão para v5 pela UI mostra a prévia dos eventos e deixa a ação em v5", async () => {
    await openFromLibrary(V5_NAME);
    const convertVisible = await page.isVisible("#convertActionV5");
    await shot(page, SPEC, "15a-v4-antes-da-conversao", { fullPage: true });
    dialogs.length = 0;
    await page.click("#convertActionV5");
    await sleep(1500);
    const preview = dialogs.join(" || ");
    const speedInputs = await page.$$eval('input[aria-label^="Velocidade de"]', els => els.length);
    const hiddenAfter = await page.getAttribute("#convertActionV5", "hidden");
    const status = await T("#actionComposerStatus");
    await shot(page, SPEC, "15b-acao-em-v5", { fullPage: true });
    const previewOk = /anexar em 0\.000 s do segmento 2/.test(preview) && /soltar em 2\.000 s do segmento 2/.test(preview);
    log.item("15", "Conversão para v5 pela UI mostra a prévia dos eventos e deixa a ação em v5",
      convertVisible && previewOk && speedInputs === 3 ? "PASSOU" : "FALHOU",
      `botão de conversão visível antes: ${convertVisible}; prévia (diálogo nativo, capturado antes de confirmar): "${preview.replace(/\n/g, " / ")}"; campos de velocidade após conversão: ${speedInputs}; botão oculto depois: ${hiddenAfter}; status: "${status}". Observação: o diálogo nativo (window.confirm) não aparece na captura de tela; o texto foi lido pelo evento de diálogo antes de aceitar.`,
      ["15a-v4-antes-da-conversao.png", "15b-acao-em-v5.png"]);
  });

  // ---------- Item 16: velocidade 2x e trecho 0,2 s ----------
  await step("16", "Velocidade 2× em Interact e trecho de 0,2 s em FishingThrow01 (duração e bloco)", async () => {
    await setField("Velocidade de Interact", 2);
    const d2 = await waitDuration("3.133 s");
    const dur2 = await T("#sequenceDuration");
    const blk2 = await blockAt(1);
    await shot(page, SPEC, "16a-velocidade-2x", { fullPage: true });
    await page.click("#saveAction"); await waitStatusPrefix("Salvo");
    const save1 = await T("#actionComposerStatus");

    await setField("Início do trecho (s) de FishingThrow01", 0.2);
    const d3 = await waitDuration("2.933 s");
    const dur3 = await T("#sequenceDuration");
    const blk3 = await blockAt(2);
    await shot(page, SPEC, "16b-trecho-0-2s", { fullPage: true });
    await page.click("#saveAction"); await waitStatusPrefix("Salvo");
    const save2 = await T("#actionComposerStatus");
    await shot(page, SPEC, "16c-salvo-apos-trecho", { fullPage: true });

    const ok = d2 && d3 && /1\.000 s/.test(blk2) && /1\.100 s/.test(blk3) && save1.startsWith("Salvo") && save2.startsWith("Salvo");
    log.item("16", "Velocidade 2× em Interact e trecho de 0,2 s em FishingThrow01 (duração e bloco)", ok ? "PASSOU" : "FALHOU",
      `Velocidade 2× (Interact, 2,000 s do clip): duração total lida "${dur2}" (esperado 3,133 s); bloco de Interact "${blk2}" (esperado 1,000 s, duração 2,000/2). Salvo: "${save1}". Trecho 0,2 s em FishingThrow01 (1,300 s do clip): duração total lida "${dur3}" (esperado 2,933 s = 0,833 + 1,000 + 1,100); bloco de FishingThrow01 "${blk3}" (esperado 1,100 s = 1,300 − 0,2). Salvo: "${save2}".`,
      ["16a-velocidade-2x.png", "16b-trecho-0-2s.png", "16c-salvo-apos-trecho.png"]);
  });

  // ---------- Item 17: evento fora do trecho ----------
  await step("17", "Evento fora do trecho torna a ação inválida e o salvar é recusado", async () => {
    // Início do trecho de Interact em 0,5 s: o evento de anexar (0 s do clip) fica fora do trecho.
    await setField("Início do trecho (s) de Interact", 0.5);
    await sleep(800);
    const warn = await T("#actionComposerStatus");
    await shot(page, SPEC, "17a-evento-fora-do-trecho", { fullPage: true });
    const saveEnabled = await page.isEnabled("#saveAction");
    let saveMsg = "(botão desabilitado; sem chamada à API)";
    if (saveEnabled) {
      await page.click("#saveAction"); await sleep(1500);
      saveMsg = await T("#actionComposerStatus");
    }
    await shot(page, SPEC, "17b-recusa-ao-salvar", { fullPage: true });
    const ok = /Evento fora do trecho/.test(warn) && (!saveEnabled || /Evento fora do trecho/.test(saveMsg));
    log.item("17", "Evento fora do trecho torna a ação inválida e o salvar é recusado", ok ? "PASSOU" : "FALHOU",
      `aviso ao mover o início do trecho de Interact para 0,5 s: "${warn}"; botão Salvar habilitado: ${saveEnabled}; resposta ao salvar: "${saveMsg}". Rascunho não salvo (a API mantém a revisão anterior).`,
      ["17a-evento-fora-do-trecho.png", "17b-recusa-ao-salvar.png"]);
  });

  // ---------- Item 18: crossfade pela API ----------
  await step("18", "Crossfade é recusado pela API (adiado para o backlog)", async () => {
    const cur = await api("GET", `/api/actions/${v5Id}`);
    const etag = cur.etag;
    const strip = d => { const { status, etag: e, resultStatus, revision, ...rest } = d; return rest; };
    const results = [];
    for (const idx of [1, 2]) {
      const doc = strip(cur.json);
      doc.segments[idx].transitionIn = { kind: "crossfade", durationSeconds: 0.2 };
      const r = await api("PUT", `/api/actions/${v5Id}`, doc, etag);
      results.push(`segmento ${idx + 1} (${idx === 1 ? "Execução" : "Saída"}): HTTP ${r.status}, ${JSON.stringify(r.json).slice(0, 260)}`);
    }
    const after = await api("GET", `/api/actions/${v5Id}`);
    const unchanged = after.json?.revision === cur.json?.revision;
    const refused = results.every(s => /HTTP 4\d\d/.test(s));
    const adiado = results.some(s => /adiado|Crossfade/i.test(s));
    log.item("18", "Crossfade é recusado pela API (adiado para o backlog)", refused && adiado && unchanged ? "PASSOU" : "FALHOU",
      results.join(" | ") + ` · revisão da ação inalterada: ${unchanged}. Observação: a UI não tem controle de crossfade; testado só por PUT com If-Match.`);
  });

  // ---------- Item 19: prévia ----------
  await step("19", "Prévia da ação v5: tempo máximo e dois instantes", async () => {
    await openFromLibrary(V5_NAME);
    await page.waitForFunction(() => !document.querySelector("#timelinePlay").disabled, null, { timeout: 60000 });
    await sleep(800);
    const max = Number(await page.$eval("#time", el => el.max));
    await page.click("#timelinePlay");
    const read = async () => Number(await page.$eval("#time", el => el.value));
    const instants = [];
    for (const [target, name] of [[1.2, "19a-instante-1-2s"], [2.5, "19b-instante-2-5s"]]) {
      const t0 = Date.now();
      while ((await read()) < target && Date.now() - t0 < 20000) await sleep(100);
      await page.click("#timelinePlay"); // pausa
      await sleep(600);
      const t = await read();
      await shot(page, SPEC, name, { fullPage: true });
      instants.push(`${t.toFixed(3)} s (${name}.png)`);
      await page.click("#timelinePlay"); // retoma
    }
    await page.click("#timelinePlay").catch(() => {}); // pausa final
    const okMax = Math.abs(max - 2.933) <= 0.001;
    log.item("19", "Prévia da ação v5: tempo máximo e dois instantes", okMax ? "PASSOU" : "FALHOU",
      `tempo máximo da prévia (#time.max, janela padrão de 3 iterações): ${max} s (esperado 2,933 s). Decomposição: 0,833 (entrada) + 3 × 1,000 (Interact a 2×) + 1,100 (saída) = ${(0.8333 + 3 + 1.1).toFixed(3)} s. Instantes lidos: ${instants.join(", ")}.`,
      ["19a-instante-1-2s.png", "19b-instante-2-5s.png"]);
  });

  // Diagnóstico complementar do item 19: janela da prévia em 1 iteração.
  await step("19c", "Prévia com janela de 1 iteração: tempo máximo", async () => {
    await openFromLibrary(V5_NAME);
    await page.fill("#previewIterations", "1");
    await page.$eval("#previewIterations", el => el.dispatchEvent(new Event("change", { bubbles: true })));
    await sleep(500);
    await page.click("#actionComposerStatus").catch(() => {});
    await page.waitForFunction(() => !document.querySelector("#timelinePlay").disabled, null, { timeout: 60000 });
    await sleep(1200);
    const max = Number(await page.$eval("#time", el => el.max));
    await shot(page, SPEC, "19c-janela-1-iteracao", { fullPage: true });
    log.item("19c", "Prévia com janela de 1 iteração: tempo máximo", Math.abs(max - 2.933) <= 0.001 ? "PASSOU" : "FALHOU",
      `tempo máximo com "Janela do preview" = 1: ${max} s (esperado 2,933 s). Diagnóstico complementar do 19, não substitui o resultado do 19.`,
      ["19c-janela-1-iteracao.png"]);
  });
} finally {
  // ---------- Limpeza ----------
  for (const id of created) {
    const g = await api("GET", `/api/actions/${id}`);
    if (g.status === 200) {
      const r = await api("DELETE", `/api/actions/${id}`, undefined, `"${g.json.revision}"`);
      console.log("limpeza", id, "status", r.status);
    }
  }
  const list = await api("GET", "/api/actions?limit=100");
  const leftovers = (list.json?.items ?? []).filter(i => i.name.startsWith("ZZ118 ")).map(i => i.id);
  for (const id of leftovers) {
    const g = await api("GET", `/api/actions/${id}`);
    const r = await api("DELETE", `/api/actions/${id}`, undefined, `"${g.json.revision}"`);
    console.log("limpeza extra", id, "status", r.status);
  }
  const realAfter = await api("GET", `/api/actions/${REAL}`);
  console.log("ação real revisão antes/depois igual:", realAfter.json?.revision === realRevisionBefore, "status", realAfter.status);
  console.log("Definitions:", readdirSync(DEFS).sort().join(", "));
  if (browser) await browser.close().catch(() => {});
}
