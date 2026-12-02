// Validação manual da spec 114 (ciclo de vida da ação), itens 20 a 24. Não commitar.
// Usa lib.mjs (login, captura, API) e check-cleanup.mjs (limpeza das ações ZZ114 criadas por esta execução).
import { openBrowser, newPage, openAction, Log, sleep, api, ORIGIN, ART, TOKEN, randomUUID } from "./lib.mjs";
import { removeTestActions } from "../check-cleanup.mjs";
import { createHash } from "node:crypto";
import { readFileSync, readdirSync } from "node:fs";

const SPEC = "114-ciclo";
const log = new Log(SPEC);
const created = [];
const browser = await openBrowser();

// Catálogo atual: clips e prop (nada é fixo; a geração é lida agora).
const catalog = (await api("GET", "/api/source-catalog")).json;
const pickClip = name => catalog.items.find(i => i.type === "animation" && i.name === name && i.status === "ready");
const clips = ["PickUp_Table", "Interact", "FishingThrow01"].map(pickClip);
const propItem = catalog.items.find(i => i.type === "prop" && i.name === "FishingRod" && i.status === "ready");
if (clips.some(c => !c) || !propItem) { console.log("BLOQUEIO: clips/prop ausentes na geração atual"); process.exit(2); }
const [ENTER, WORK, EXIT] = clips.map(c => c.durationSeconds);
// Linha do tempo esperada: entrada [0, ENTER); iteração k da execução em [ENTER+(k-1)*WORK, ENTER+k*WORK); saída depois.
const iterStart = k => ENTER + (k - 1) * WORK;

const txt = (page, sel) => page.$eval(sel, el => el.textContent.trim()).catch(() => "(ausente)");
const seek = async (page, t) => {
  await page.$eval("#time", (el, value) => { el.step = "any"; el.value = String(value); el.dispatchEvent(new Event("input", { bubbles: true })); }, t);
  await sleep(250);
  return { label: await txt(page, "#sequenceCurrent"), prop: await txt(page, "#propState"), status: await txt(page, "#actionComposerStatus") };
};
// Procura o primeiro instante em que o rótulo começa com `prefix`, varrendo de `from` a `to`.
const firstAt = async (page, prefix, from, to, step = 0.05) => {
  for (let t = from; t <= to + 1e-9; t += step) {
    const s = await seek(page, Number(t.toFixed(3)));
    if (s.label.startsWith(prefix)) return Number(t.toFixed(3));
  }
  return null;
};
const snap = async (page, name) => page.screenshot({ path: `${ART(SPEC)}/${name}.png`, fullPage: true });
const hash = buf => createHash("sha256").update(buf).digest("hex").slice(0, 16);
const step = async (id, title, fn) => { try { await fn(); } catch (e) { log.item(id, title, "FALHOU", "exceção: " + e.message.split("\n")[0]); } };
const pick = async (page, file, phase, mode) => {
  await page.selectOption("#actionTemplate", file);
  await page.selectOption("#actionTemplatePhase", phase);
  await page.selectOption("#actionTemplateMode", mode);
  await sleep(300);
};
const waitPlayable = page => page.waitForFunction(() => !document.querySelector("#timelinePlay").disabled, null, { timeout: 60000 });
// Diálogos: só aceita a confirmação de conversão para v5 (escolha do autor exigida pelo template); qualquer outro é recusado e registrado.
const dialogs = [];
const acceptConversion = page => page.on("dialog", async d => {
  dialogs.push(d.message());
  if (/Converter a ação para a v5/.test(d.message())) await d.accept(); else await d.dismiss();
});
// "Abrir por ID" fica dentro de #actionAdvanced, que começa fechado.
const openAdvanced = page => page.evaluate(() => { document.getElementById("actionAdvanced").open = true; });

// Monta a ação ZZ114 ciclo no rascunho (sem salvar): Entrada PickUp_Table, Execução Interact em
// repetição até o término (prazo informado), Saída FishingThrow01; prop FishingRod pelo template "Só o prop".
async function buildDraft(name, maxWait = null) {
  const page = await newPage(browser);
  acceptConversion(page);
  await openAction(page);
  await page.fill("#actionName", name);
  for (const clip of clips) { await page.selectOption("#actionClip", clip.id); await page.click("#addActionClip"); }
  await page.locator("#sequenceSegments select").nth(0).selectOption("enter");
  await page.locator("#sequenceSegments select").nth(1).selectOption("execute");
  await page.locator("#sequenceSegments select").nth(2).selectOption("exit");
  await page.selectOption("#repeatMode", "until_stop");
  await sleep(150);
  await pick(page, "Pescar_com_vara.tooluse", "execute", "prop");
  await page.click("#addActionTemplate"); await sleep(1500);
  const tplStatus = await txt(page, "#actionTemplateStatus");
  if (!(await page.$eval("#attachSegment", el => el.options.length > 0).catch(() => false)))
    throw new Error("prop não entrou na ação (status do template: " + tplStatus + ")");
  await page.selectOption("#attachSegment", { index: 1 });
  await page.fill("#attachTime", "0"); await page.dispatchEvent("#attachTime", "change");
  await page.selectOption("#detachSegment", { index: 1 });
  await page.fill("#detachTime", String(WORK)); await page.dispatchEvent("#detachTime", "change");
  if (maxWait !== null) { await page.fill("#repeatMaxWait", String(maxWait)); await page.dispatchEvent("#repeatMaxWait", "change"); }
  await sleep(200);
  await waitPlayable(page);
  return page;
}

// ---------- Item 20: término simulado ----------
await step("20", "Término simulado (prazo 5 s e prazo 0,5 s)", async () => {
  // Situação A: prazo 5 s, pedido no meio da 2ª iteração; a saída deve começar no fim dela (t = ENTER + 2·WORK).
  const a = await buildDraft("ZZ114 ciclo prazo 5");
  const tEnd2 = iterStart(3); // fim da 2ª iteração
  const mid2 = iterStart(2) + WORK / 2;
  const pre = await seek(a, iterStart(2) + 0.5);
  const iter2 = await seek(a, mid2);
  await snap(a, "20a-prazo5-iteracao2-antes-do-pedido");
  await a.click("#requestStop");
  await a.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Término pedido"), null, { timeout: 5000 });
  const statusA = await txt(a, "#actionComposerStatus");
  await snap(a, "20b-prazo5-pedido-registrado");
  const boundaryA = await firstAt(a, "Saída", mid2, mid2 + 3);
  const afterA = await seek(a, boundaryA + 0.1);
  await snap(a, "20c-prazo5-saida-apos-fim-da-iteracao");
  const iter3A = await seek(a, tEnd2 + 0.6);
  const okA = iter2.label.startsWith("Execução · iteração 2") && boundaryA !== null &&
    Math.abs(boundaryA - tEnd2) <= 0.15 && afterA.prop === "Solto" && iter3A.label.startsWith("Saída");
  log.item("20a", "Pedido com prazo 5 s: a saída começa no fim da 2ª iteração", okA ? "PASSOU" : "FALHOU",
    `iteração antes do pedido: "${iter2.label}" (prop "${iter2.prop}"); status após pedido: "${statusA}"; primeira Saída em ${boundaryA} s (esperado ≈ ${tEnd2.toFixed(3)} s); prop na saída: "${afterA.prop}"; Ini: "${pre.label}"`,
    ["20a-prazo5-iteracao2-antes-do-pedido.png", "20b-prazo5-pedido-registrado.png", "20c-prazo5-saida-apos-fim-da-iteracao.png"]);

  // Situação B: prazo 0,5 s, mesmo ponto de pedido; o corte deve ser imediato (ou no máximo o prazo).
  const b = await buildDraft("ZZ114 ciclo prazo 0,5", 0.5);
  const mid2b = iterStart(2) + WORK / 2;
  const iter2b = await seek(b, mid2b);
  await snap(b, "20d-prazo05-iteracao2-antes-do-pedido");
  const enabledB = await b.waitForFunction(() => !document.querySelector("#requestStop").disabled, null, { timeout: 5000 }).then(() => true, () => false);
  if (!enabledB) throw new Error(`"Pedir término" desabilitado no prazo 0,5 s · rótulo "${iter2b.label}" · status "${await txt(b, "#actionComposerStatus")}"`);
  await b.click("#requestStop", { timeout: 5000 });
  await b.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Término pedido"), null, { timeout: 5000 });
  const boundaryB = await firstAt(b, "Saída", mid2b, mid2b + 2);
  const afterB = await seek(b, boundaryB + 0.1);
  await snap(b, "20e-prazo05-corte-para-a-saida");
  const okB = iter2b.label.startsWith("Execução · iteração 2") && boundaryB !== null &&
    boundaryB - mid2b <= 0.5 + 0.05 && afterB.prop === "Solto";
  log.item("20b", "Pedido com prazo 0,5 s: corte para a saída", okB ? "PASSOU" : "FALHOU",
    `pedido em ${mid2b.toFixed(3)} s; primeira Saída em ${boundaryB} s (atraso ${boundaryB === null ? "?" : (boundaryB - mid2b).toFixed(3)} s; prazo 0,5 s); prop na saída: "${afterB.prop}"`,
    ["20d-prazo05-iteracao2-antes-do-pedido.png", "20e-prazo05-corte-para-a-saida.png"]);
  await a.context().close(); await b.context().close();
});

// ---------- Item 21: cancelamento simulado com o prop na mão ----------
await step("21", "Simular cancelamento com o prop na mão", async () => {
  const p = await buildDraft("ZZ114 cancelamento");
  const t = iterStart(1) + WORK / 2; // meio da 1ª iteração, prop anexado
  const before = await seek(p, t);
  await snap(p, "21a-antes-do-cancelamento");
  await p.click("#simulateCancel");
  await sleep(200);
  const after = await seek(p, t);
  const later = await seek(p, iterStart(2) + 0.5);
  await snap(p, "21b-cancelado-prop-oculto");
  const ok = before.prop === "Anexado" && after.label.startsWith("Cancelado") && after.prop === "Oculto" && later.label.startsWith("Cancelado");
  log.item("21", "Simular cancelamento com o prop na mão", ok ? "PASSOU" : "FALHOU",
    `antes: "${before.label}" / prop "${before.prop}"; depois: "${after.label}" / prop "${after.prop}"; em ${(iterStart(2) + 0.5).toFixed(2)} s: "${later.label}". Pose inicial conferida na imagem 21b.`,
    ["21a-antes-do-cancelamento.png", "21b-cancelado-prop-oculto.png"]);
  await p.context().close();
});

// ---------- Item 22: busca por fase e iteração ----------
await step("22", "Busca por fase e iteração, com retorno a um instante visitado", async () => {
  const p = await buildDraft("ZZ114 busca");
  const pts = [
    ["22a-entrada", ENTER / 2, "Entrada"],
    ["22b-execucao-iteracao1", iterStart(1) + WORK / 2, "Execução · iteração 1"],
    ["22c-execucao-iteracao3", iterStart(3) + WORK / 2, "Execução · iteração 3"],
    ["22d-saida", ENTER + 3 * WORK + EXIT / 2, "Saída"],
  ];
  const rows = [];
  const bufs = {};
  for (const [name, t, expect] of pts) {
    const s = await seek(p, Number(t.toFixed(3)));
    bufs[name] = await snap(p, name);
    rows.push({ name, expect, label: s.label, prop: s.prop, ok: s.label.startsWith(expect) });
  }
  const back = await seek(p, Number((iterStart(1) + WORK / 2).toFixed(3)));
  const backBuf = await snap(p, "22e-retorno-iteracao1");
  const sameAsFirstVisit = hash(bufs["22b-execucao-iteracao1"]) === hash(backBuf);
  const allOk = rows.every(r => r.ok) && back.label.startsWith("Execução · iteração 1") && sameAsFirstVisit;
  log.item("22", "Busca por fase e iteração, e retorno ao instante visitado", allOk ? "PASSOU" : "FALHOU",
    rows.map(r => `${r.name}: rótulo "${r.label}" (esperado ${r.expect}), prop "${r.prop}"`).join(" · ") +
    ` · retorno a 1ª iteração: "${back.label}", imagem igual à primeira visita: ${sameAsFirstVisit}`,
    ["22a-entrada.png", "22b-execucao-iteracao1.png", "22c-execucao-iteracao3.png", "22d-saida.png", "22e-retorno-iteracao1.png"]);
  await p.context().close();
});

// ---------- Item 23: conflito 412 entre duas sessões ----------
await step("23", "Conflito 412 entre duas páginas", async () => {
  const a = await buildDraft("ZZ114 conflito base");
  await a.click("#saveAction");
  await a.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Salvo"), null, { timeout: 20000 });
  const id = await a.inputValue("#actionIdInput");
  created.push(id);
  // Segunda página abre a mesma ação, antes de a primeira salvar a mudança.
  const b = await newPage(browser);
  await openAction(b); await openAdvanced(b);
  await b.fill("#actionIdInput", id); await b.click("#loadAction");
  await b.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Ação aberta"), null, { timeout: 20000 });
  // Primeira página altera o nome e salva.
  await a.fill("#actionName", "ZZ114 conflito A");
  await a.click("#saveAction");
  await a.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Salvo"), null, { timeout: 20000 });
  const statusA = await txt(a, "#actionComposerStatus");
  // Segunda página altera e salva com a revisão antiga.
  await b.fill("#actionName", "ZZ114 conflito B");
  await b.click("#saveAction");
  await b.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.includes("outra sessão"), null, { timeout: 20000 }).catch(() => {});
  const statusB = await txt(b, "#actionComposerStatus");
  const draftB = await b.inputValue("#actionName");
  await snap(a, "23a-primeira-pagina-salva");
  await snap(b, "23b-segunda-pagina-conflito-412");
  const remote = (await api("GET", `/api/actions/${id}`)).json;
  const ok = statusA.startsWith("Salvo") && /outra sessão/.test(statusB) && draftB === "ZZ114 conflito B" && remote?.name === "ZZ114 conflito A";
  log.item("23", "Conflito 412: segunda página recusa e mantém o rascunho", ok ? "PASSOU" : "FALHOU",
    `primeira página: "${statusA}"; segunda página: "${statusB}"; rascunho da segunda preservado: "${draftB}"; nome salvo no servidor: "${remote?.name}"`,
    ["23a-primeira-pagina-salva.png", "23b-segunda-pagina-conflito-412.png"]);
  await a.context().close(); await b.context().close();
});

// ---------- Item 24: compatibilidade v1, v2 e v3 ----------
await step("24", "Compatibilidade: abrir e salvar v1, v2 e v3 sem mexer nas fases", async () => {
  const rigOf = c => ({ guid: c.character.guid, localFileId: c.character.localFileId, signature: c.rigSignature });
  const segOf = (c, i) => ({ id: randomUUID(), clip: { guid: c.sourceAsset.guid, localFileId: c.sourceAsset.localFileId }, durationSeconds: c.durationSeconds, playback: "once", speed: 1 });
  const base = (version, name, list) => ({ schemaVersion: version, id: randomUUID(), name, catalogGenerationId: catalog.generationId, rig: rigOf(clips[0]), segments: list.map(segOf) });
  const v1 = base(1, "ZZ114 compat v1", [clips[0]]);
  const v2 = base(2, "ZZ114 compat v2", clips);
  const v3 = { ...base(3, "ZZ114 compat v3", clips), prop: {
    id: randomUUID(), asset: { guid: propItem.sourceAsset.guid, localFileId: propItem.sourceAsset.localFileId },
    anchor: { semanticId: "RightHand", nodePath: "IvoBatista/IvoBatistaRig/mixamorig:Hips/mixamorig:Spine/mixamorig:Spine1/mixamorig:Spine2/mixamorig:RightShoulder/mixamorig:RightArm/mixamorig:RightForeArm/mixamorig:RightHand" },
    fit: { localPosition: [-0.008573725644355039, 0.0032758753144814176, 0.005139662147735586], localRotation: [-0.6528224140890101, 0.49950522826170035, -0.5657408705574186, 0.06522798466270506], localScale: [0.015, 0.015, 0.015], localPivot: [0, 0, 0] },
  }, events: [] };
  v3.events = [
    { id: randomUUID(), propInstanceId: v3.prop.id, type: "attach", segmentId: v3.segments[0].id, localTimeSeconds: 0 },
    { id: randomUUID(), propInstanceId: v3.prop.id, type: "detach", segmentId: v3.segments[1].id, localTimeSeconds: 0.5 },
  ];
  for (const doc of [v1, v2, v3]) {
    const res = await api("POST", "/api/actions", doc);
    if (res.status !== 201) throw new Error(`POST ${doc.name} → ${res.status} ${JSON.stringify(res.json).slice(0, 200)}`);
    created.push(doc.id);
  }
  for (const [label, doc, n] of [["v1", v1, "1"], ["v2", v2, "2"], ["v3", v3, "3"]]) {
    const before = (await api("GET", `/api/actions/${doc.id}`)).json;
    const p = await newPage(browser);
    await openAction(p); await openAdvanced(p);
    await p.fill("#actionIdInput", doc.id); await p.click("#loadAction");
    await p.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Ação aberta"), null, { timeout: 20000 }).catch(() => {});
    const openStatus = await txt(p, "#actionComposerStatus");
    const phasesOpen = await p.$$eval("#sequenceSegments select", els => els.map(e => e.value)).catch(() => []);
    await snap(p, `24-${label}a-aberta`);
    const nameOpen = await p.inputValue("#actionName");
    if (await p.isDisabled("#saveAction")) await p.fill("#actionName", nameOpen + " UI");
    await p.click("#saveAction").catch(() => {});
    await p.waitForFunction(() => /^Salvo/.test(document.querySelector("#actionComposerStatus").textContent), null, { timeout: 20000 }).catch(() => {});
    const saveStatus = await txt(p, "#actionComposerStatus");
    await snap(p, `24-${label}b-salva`);
    const after = (await api("GET", `/api/actions/${doc.id}`)).json;
    const sameSchema = after?.schemaVersion === before?.schemaVersion;
    const sameSegments = JSON.stringify(after?.segments?.map(s => [s.id, s.clip.guid, s.phase ?? null])) === JSON.stringify(before?.segments?.map(s => [s.id, s.clip.guid, s.phase ?? null]));
    const ok = openStatus.startsWith("Ação aberta") && saveStatus.startsWith("Salvo") && sameSchema && sameSegments;
    log.item(`24-${label}`, `Abrir e salvar ${label} na UI sem mexer nas fases`, ok ? "PASSOU" : "FALHOU",
      `schemaVersion API antes: ${before?.schemaVersion}, depois: ${after?.schemaVersion}; segmentos iguais: ${sameSegments}; fases ao abrir: [${phasesOpen.join(", ")}]; status abrir: "${openStatus}"; status salvar: "${saveStatus}"`,
      [`24-${label}a-aberta.png`, `24-${label}b-salva.png`]);
    await p.context().close();
  }
});

// ---------- Limpeza ----------
const cleanup = await removeTestActions(ORIGIN, TOKEN, created);
for (const line of cleanup) console.log("limpeza:", line);
const remaining = (await api("GET", "/api/actions")).json;
const defs = readdirSync("/Users/bruno.duartec/Documents/Projects/Freyja/Freyja/Assets/_Project/Studio/Actions/Definitions/").sort();
console.log("ações restantes:", JSON.stringify((remaining?.items ?? remaining ?? []).map(a => ({ id: a.id, name: a.name }))));
console.log("Definitions:", defs.join(", "));
log.note(`\n## Limpeza\n- Ações criadas nesta execução: ${created.length}\n${cleanup.map(l => "  - " + l).join("\n")}\n- Ações restantes na API: ${JSON.stringify((remaining?.items ?? remaining ?? []).map(a => a.id))}\n- Definitions: ${defs.join(", ")}`);
await browser.close();
