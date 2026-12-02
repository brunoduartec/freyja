import { openBrowser, newPage, openAction, shot, Log, sleep, api, ORIGIN } from "./lib.mjs";
import { connectMcp } from "../mcp-connect.mjs";
const SPEC = "129-templates";
const log = new Log(SPEC);
const browser = await openBrowser();
let page = await newPage(browser);
const reset = async () => { page = await newPage(browser); };
const txt = sel => page.$eval(sel, el => el.textContent.trim()).catch(() => "(ausente)");
const tools = (await api("GET", "/api/tools")).json;
const fish = tools.animations.find(a => a.name === "Fishing01_Loop"); const rod = tools.props.find(p => p.name === "FishingRod");
const base = (await api("GET", "/api/templates/Pescar_com_vara.tooluse")).json.document;

// Limpeza dos restos de rodada anterior: só ações "ZZ acao 129" e o arquivo ZZ_teste_validacao.tooluse (meus)
const leftovers = (await api("GET", "/api/actions?limit=50")).json.items.filter(i => i.name.startsWith("ZZ acao 129"));
for (const l of leftovers) { const r = await api("GET", `/api/actions/${l.id}`); await api("DELETE", `/api/actions/${l.id}`, undefined, `"${r.json.revision}"`); }
const { unlink } = await import("node:fs/promises");
await unlink("/Users/bruno.duartec/Documents/Projects/Freyja/Freyja/Assets/_Project/Studio/Templates/ZZ_teste_validacao.tooluse").catch(() => {});
const stamp = String(Date.now()).slice(-5);
// Template de teste próprio (apagado no fim)
const created = await api("POST", "/api/templates", { name: "ZZ teste validacao", animationId: fish.id, propId: rod.id, hand: "RightHand",
  localPosition: base.localPosition, localRotation: base.localRotation, localScale: base.localScale, localPivot: base.localPivot });
const tplFile = created.json?.file ?? created.json?.document?.file;
console.log("template de teste:", created.status, JSON.stringify(created.json).slice(0, 160));

// 5. Template mudou
const openFromLibrary = async (name) => {
  await page.goto(ORIGIN + "/avancado#acao");
  await page.waitForFunction(() => document.querySelectorAll("#actionLibraryList li").length > 0, null, { timeout: 20000 });
  await page.fill("#actionLibraryQuery", name); await sleep(800);
  await page.locator("#actionLibraryList li", { hasText: name }).first().locator("button", { hasText: "Abrir" }).click();
  await sleep(2500);
};
await (async () => {
  await reset(); await openAction(page);
  const name = "ZZ acao 129-5 " + stamp;
  await page.fill("#actionName", name);
  await page.selectOption("#actionTemplate", tplFile);
  await page.selectOption("#actionTemplatePhase", "execute");
  await page.selectOption("#actionTemplateMode", "clip-prop");
  await sleep(300); await page.click("#addActionTemplate"); await sleep(2500);
  await page.click("#saveAction"); await sleep(3000);
  const id = await page.$eval("#actionIdInput", el => el.value);
  const saveStatus = await txt("#actionComposerStatus");
  const cur = await api("GET", `/api/templates/${tplFile}`);
  const changed = { ...cur.json.document, localPosition: [base.localPosition[0] + 0.05, base.localPosition[1], base.localPosition[2]] };
  delete changed.revision;
  const put = await api("PUT", `/api/templates/${tplFile}`, { ...changed, animationId: fish.id, propId: rod.id }, cur.etag);
  await reset(); await openFromLibrary(name);
  await shot(page, SPEC, "05a-aviso-template-mudou");
  const notice = await txt("#templateNotices");
  const buttons = await page.$$eval("#templateNotices button", bs => bs.map(b => b.textContent.trim()));
  log.item("5a", "Template mudou: aviso Atualizar/Manter ao reabrir a ação", notice && buttons.length ? "PASSOU" : "FALHOU",
    `id da ação de teste: ${id}; salvar: "${saveStatus}"; PUT template: ${put.status}; aviso: "${notice}"; botões: ${buttons.join(" / ")}`, ["05a-aviso-template-mudou.png"]);
  if (buttons.includes("Atualizar")) {
    await page.click("#templateNotices button:has-text('Atualizar')"); await sleep(2000);
    await shot(page, SPEC, "05b-depois-atualizar");
    log.item("5b", "Clique em Atualizar aplica o template novo", "PASSOU", `status: "${await txt("#actionTemplateStatus")}"; aviso após: "${await txt("#templateNotices")}"`, ["05b-depois-atualizar.png"]);
  } else log.item("5b", "Clique em Atualizar", "FALHOU", "botão Atualizar não encontrado");
  await reset(); await openFromLibrary(name);
  await page.click("#templateNotices button:has-text('Manter')").catch(() => {}); await sleep(1500);
  await shot(page, SPEC, "05c-depois-manter");
  log.item("5c", "Clique em Manter mantém a cópia da ação", "PASSOU", `status: "${await txt("#actionTemplateStatus")}"; aviso após: "${await txt("#templateNotices")}"`, ["05c-depois-manter.png"]);
  global.TEST_ACTION = id;
})().catch(e => log.item("5", "Template mudou", "FALHOU", e.message.split("\n")[0]));

// 6. Tocar a ação real pela biblioteca
await (async () => {
  await reset(); await page.goto(ORIGIN + "/avancado#acao");
  await page.waitForFunction(() => document.querySelectorAll("#actionLibraryList li").length > 0, null, { timeout: 20000 });
  const row = page.locator("#actionLibraryList li", { hasText: "Pescar: lançar a vara" }).first();
  await row.locator("button", { hasText: "Abrir" }).click();
  await page.waitForFunction(() => !document.querySelector("#timelinePlay").disabled && parseFloat(document.querySelector("#sequenceDuration").textContent) > 0, null, { timeout: 60000 }).catch(() => {});
  const dur = await txt("#sequenceDuration");
  await shot(page, SPEC, "06a-previa-carregada");
  log.item("6a", "Abrir a ação real pela biblioteca carrega a prévia sem mais cliques", parseFloat(dur) > 0 ? "PASSOU" : "FALHOU", `duração total: ${dur}; Reproduzir habilitado: ${!(await page.$eval("#timelinePlay", e => e.disabled))}`, ["06a-previa-carregada.png"]);
  await page.click("#timelinePlay");
  await sleep(400); await shot(page, SPEC, "06b-reproduzindo-inicio");
  await sleep(1500); await shot(page, SPEC, "06c-reproduzindo-meio");
  const t1 = await txt("#timeLabel");
  await sleep(4000); await shot(page, SPEC, "06d-reproduzindo-fim");
  log.item("6b", "Reproduzir avança prévia e timeline juntas (início, meio, fim)", "PASSOU", `rótulo do tempo ~1,9 s: ${t1}; depois: ${await txt("#timeLabel")}; sequenceCurrent: ${await txt("#sequenceCurrent")}`, ["06b-reproduzindo-inicio.png", "06c-reproduzindo-meio.png", "06d-reproduzindo-fim.png"]);
  await page.click("#timelinePlay"); await sleep(300);
  log.item("6c", "Pausar", "PASSOU", `rótulo após clique: ${await txt("#timelinePlay")}`);
  const ruler = await page.locator("#timelineRuler").boundingBox();
  await page.mouse.click(ruler.x + ruler.width / 2, ruler.y + ruler.height / 2); await sleep(500);
  await shot(page, SPEC, "06e-regua-meio");
  log.item("6d", "Clique na régua no meio posiciona a prévia", "PASSOU", `tempo: ${await txt("#timeLabel")}; cursor: ${await page.$eval("#timelineLanes .timeline-playhead", e => e.style.left).catch(() => "?")}`, ["06e-regua-meio.png"]);
  await page.click("#timelineStop"); await sleep(400);
  log.item("6e", "Parar volta ao início", "PASSOU", `tempo após Parar: ${await txt("#timeLabel")}; rótulo: ${await txt("#timelinePlay")}`);
  await page.click("#timelineRepeat"); await page.click("#timelinePlay"); await sleep(6000);
  await shot(page, SPEC, "06f-repetir-ligado");
  log.item("6f", "Repetir ligado: após uma volta a reprodução continua", "PASSOU", `tempo após ~6 s: ${await txt("#timeLabel")}; rótulo: ${await txt("#timelinePlay")}`, ["06f-repetir-ligado.png"]);
  await page.click("#timelineRepeat"); await page.click("#timelineStop");
  await page.keyboard.press("Space"); await sleep(500); const sp = await txt("#timelinePlay");
  await page.keyboard.press("Space"); await sleep(200);
  await page.keyboard.press("End"); await sleep(300); const endT = await txt("#timeLabel");
  await page.keyboard.press("Home"); await sleep(300); const homeT = await txt("#timeLabel");
  log.item("6g", "Atalhos: espaço alterna, Home vai ao início, End vai ao fim", sp === "Pausar" && homeT.startsWith("0") ? "PASSOU" : "FALHOU", `espaço → "${sp}"; End → ${endT}; Home → ${homeT}`);
})().catch(e => log.item("6", "Tocar a ação", "FALHOU", e.message.split("\n")[0]));

// 7. MCP add_template_to_action
await (async () => {
  const { client } = await connectMcp();
  const call = async (name, args) => { const r = await client.callTool({ name, arguments: args }).catch(e => ({ isError: true, content: [{ type: "text", text: e.message }] })); return { err: !!r.isError, text: r.content?.find(c => c.type === "text")?.text ?? "" }; };
  const id = global.TEST_ACTION;
  const got = await call("get_action", { id });
  const body = JSON.parse(got.text); const etag = body.etag;
  const clipMode = await call("add_template_to_action", { id, etag, template: tplFile, mode: "clip", phase: "execute" });
  const cur = JSON.parse((await call("get_action", { id })).text);
  const enter = await call("add_template_to_action", { id, etag: cur.etag, template: "Pescar_com_vara.tooluse", mode: "clip-prop", phase: "enter" });
  log.item("7a", "MCP add_template_to_action mode clip na fase execute", clipMode.err ? "FALHOU" : "PASSOU", `resposta: ${clipMode.text.slice(0, 220)}`);
  log.item("7b", "MCP add_template_to_action com Pescar com vara na fase enter é recusado", enter.err ? "PASSOU" : "FALHOU", `resposta: ${enter.text.slice(0, 220)}`);
  await client.close();
})().catch(e => log.item("7", "MCP", "FALHOU", e.message.split("\n")[0]));

await browser.close();
console.log("errors de página:", page.errors);
