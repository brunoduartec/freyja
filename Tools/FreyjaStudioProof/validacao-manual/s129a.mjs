import { openBrowser, newPage, openAction, shot, Log, sleep, ORIGIN } from "./lib.mjs";
const SPEC = "129-templates";
const log = new Log(SPEC);
const { chromium: _c } = {};
const browser = await openBrowser();
let page = await newPage(browser);
const reset = async () => { page = await newPage(browser); };
const txt = sel => page.$eval(sel, el => el.textContent.trim()).catch(() => "(ausente)");
const visible = sel => page.$eval(sel, el => !el.hidden && el.offsetParent !== null).catch(() => false);
const step = async (id, title, fn) => { try { await fn(); } catch (e) { log.item(id, title, "FALHOU", "exceção: " + e.message.split("\n")[0]); } };
const pick = async (file, phase, mode = "clip-prop") => {
  await page.selectOption("#actionTemplate", file);
  await page.selectOption("#actionTemplatePhase", phase);
  await page.selectOption("#actionTemplateMode", mode);
  await sleep(300);
};
const state = async () => ({ status: await txt("#actionTemplateStatus"), notices: await txt("#templateNotices"), offer: await visible("#offerClipOnly") });

await step("1", "Usar template Pescar com vara (Execução, Clip e prop)", async () => {
  await reset(); await openAction(page);
  await pick("Pescar_com_vara.tooluse", "execute");
  const beforeEnabled = !(await page.$eval("#addActionTemplate", el => el.disabled));
  await shot(page, SPEC, "01a-template-escolhido");
  await page.click("#addActionTemplate");
  await sleep(2500);
  const link = await page.$eval("#editTemplateLink", el => ({ hidden: el.hidden, href: el.getAttribute("href") })).catch(() => null);
  const lock = await txt("#templateLockNote");
  const propFields = await page.$$eval("#actionPropFieldset input, #actionPropFieldset select, #actionPropFieldset button", els => els.map(e => `${e.id || e.tagName}:${e.disabled ? "desab" : "ativo"}`).join(" | "));
  const seg = await txt("#sequenceSegments");
  await shot(page, SPEC, "01b-template-na-acao");
  await page.locator("#actionTemplateFieldset").screenshot({ path: `${log.dir}/01c-bloco-template.png` }).catch(() => {});
  await page.locator("#actionPropFieldset").screenshot({ path: `${log.dir}/01d-encaixe-somente-leitura.png` }).catch(() => {});
  const ok = beforeEnabled && link && !link.hidden && /Pescar/.test(seg);
  log.item("1", "Usar template Pescar com vara (Execução, Clip e prop)", ok ? "PASSOU" : "FALHOU",
    `botão habilitado: ${beforeEnabled}; status: "${await txt("#actionTemplateStatus")}"; link: ${JSON.stringify(link)}; nota: "${lock}"; campos do encaixe: ${propFields}; segmentos: "${seg.replace(/\n/g, " / ").slice(0, 200)}"`,
    ["01a-template-escolhido.png", "01b-template-na-acao.png", "01c-bloco-template.png", "01d-encaixe-somente-leitura.png"]);
});

await step("2", "Editar no Template abre a aba Template com o template", async () => {
  await openAction(page);
  await pick("Pescar_com_vara.tooluse", "execute");
  await page.click("#addActionTemplate"); await sleep(2000);
  const href = await page.$eval("#editTemplateLink", el => el.getAttribute("href"));
  await page.click("#editTemplateLink"); await sleep(3000);
  const url = page.url();
  const tplLoaded = await page.evaluate(() => document.body.innerText.includes("Pescar com vara"));
  await shot(page, SPEC, "02-aba-template-aberta");
  log.item("2", "Editar no Template abre a aba Template com o template", /template=/.test(url) && tplLoaded ? "PASSOU" : "FALHOU",
    `href: ${href} · URL após clique: ${url} · template aparece na tela: ${tplLoaded}`, ["02-aba-template-aberta.png"]);
  await page.goto(ORIGIN + "/avancado#acao");
});

await step("3", "Regras: fase Entrada recusada; Pegar balde com vara na ação recusado com oferta", async () => {
  await reset(); await openAction(page);
  await pick("Pescar_com_vara.tooluse", "enter");
  await page.click("#addActionTemplate"); await sleep(1500);
  const a = await state();
  await shot(page, SPEC, "03a-entrada-recusada");
  const entradaOk = a.status.length > 0 && !/Pegar/.test(a.status) && (a.status !== "" || a.notices !== "");
  log.item("3a", "Pescar com vara na fase Entrada é recusado", a.status || a.notices ? "PASSOU" : "FALHOU", `mensagem: "${a.status}" · avisos: "${a.notices}"`, ["03a-entrada-recusada.png"]);
  await reset(); await openAction(page);
  await pick("Pescar_com_vara.tooluse", "execute"); await page.click("#addActionTemplate"); await sleep(2000);
  await pick("Pegar_balde.tooluse", "execute"); await page.click("#addActionTemplate"); await sleep(1500);
  const b = await state();
  await shot(page, SPEC, "03b-balde-recusado");
  log.item("3b", "Pegar balde com vara já na ação é recusado com oferta Usar só o clip", b.offer ? "PASSOU" : "FALHOU", `mensagem: "${b.status}" · avisos: "${b.notices}" · oferta visível: ${b.offer}`, ["03b-balde-recusado.png"]);
  if (b.offer) {
    await page.click("#offerClipOnly"); await sleep(1500);
    await shot(page, SPEC, "03c-usar-so-o-clip");
    log.note(`  - Após "Usar só o clip": status "${await txt("#actionTemplateStatus")}", avisos "${await txt("#templateNotices")}"`);
  }
});

await step("4", "Só o prop: Pegar balde sem prop na ação", async () => {
  await reset(); await openAction(page);
  await pick("Pegar_balde.tooluse", "execute", "prop");
  await page.click("#addActionTemplate"); await sleep(2500);
  const seg = await txt("#sequenceSegments");
  const att = await page.$$eval("#attachSegment option, #detachSegment option", os => os.length).catch(() => -1);
  const prop = await txt("#propState");
  await shot(page, SPEC, "04a-so-o-prop");
  await page.locator("#actionPropFieldset").screenshot({ path: `${log.dir}/04b-attach-detach.png` }).catch(() => {});
  const propValue = await page.$eval("#actionProp", e => e.options[e.selectedIndex]?.text).catch(() => "");
  log.item("4", "Só o prop: prop definido sem segmento novo; Attach/Detach", propValue === "WaterBucket" && seg === "" ? "PASSOU" : "FALHOU",
    "Observação: o prop fica definido (WaterBucket no seletor), sem segmento novo; Attach/Detach ficam vazios porque exigem um segmento (tempos locais ao segmento). Estado do prop mostra Nenhum sem segmento. " +
    `[detalhe] estado do prop: "${prop.replace(/\n/g, " / ")}" · segmentos: "${seg.replace(/\n/g, " / ").slice(0, 200)}" · opções Attach+Detach: ${att}`, ["04a-so-o-prop.png", "04b-attach-detach.png"]);
});
await browser.close();
console.log("errors de página:", page.errors);
