import { openBrowser, newPage, shot, Log, sleep, api, ORIGIN } from "./lib.mjs";
const SPEC = "117-biblioteca";
const log = new Log(SPEC);
const browser = await openBrowser();
let page;
const fresh = async () => { const ctx = page ? null : null; page = await newPage(browser); };
const txt = sel => page.$eval(sel, el => el.textContent.trim()).catch(() => "(ausente)");
const vis = sel => page.$eval(sel, el => el.open === true).catch(() => false);
const listItems = () => page.$$eval("#actionLibraryList li", els => els.map(e => e.textContent));
const openLib = async () => { await page.goto(ORIGIN + "/avancado#acao"); await page.waitForFunction(() => document.querySelectorAll("#actionLibraryList li").length > 0, null, { timeout: 20000 }); await sleep(800); };
const stamp = (await api("GET", "/api/actions?limit=50")).json.items.find(i => i.name.startsWith("ZZ lib 117"))?.name.split(" ")[3];
const realId = "a6d89b19-2376-4715-9bde-2bd8d20c3964";

// 9. Excluir uma cópia pela UI
if (process.env.SKIP9 !== "1") { await fresh(); await openLib();
const before = (await listItems()).length;
const copyRow = page.locator("#actionLibraryList li", { hasText: `ZZ lib 117 ${stamp} 03` }).first();
await copyRow.locator("button", { hasText: "Excluir" }).click(); await sleep(800);
const dialogOpen = await vis("#actionDeleteDialog");
await shot(page, SPEC, "09a-confirmacao-excluir");
const dlgText = await txt("#actionDeleteDialog");
await page.locator("#actionDeleteDialog [data-choice='delete']").click(); await sleep(1500);
const after = (await listItems()).length; const copyStill = (await listItems()).some(t => t.includes(`ZZ lib 117 ${stamp} 03`) && t.includes('(cópia)'));
await shot(page, SPEC, "09b-lista-depois-excluir");
log.item("9a", "Excluir cópia pela UI pede confirmação e remove da lista", dialogOpen && !copyStill ? "PASSOU" : "FALHOU",
  `diálogo: "${dlgText.replace(/\n+/g, " / ").slice(0, 220)}"; itens antes ${before}, depois ${after}; cópia ainda na lista: ${copyStill}`, ["09a-confirmacao-excluir.png", "09b-lista-depois-excluir.png"]);

// 9b. Tentar excluir a ação real
await fresh(); await openLib();
await page.locator("#actionLibraryList li", { hasText: "Pescar: lançar a vara" }).first().locator("button", { hasText: "Excluir" }).click(); await sleep(800);
const d2 = await vis("#actionDeleteDialog");
if (d2) { await page.locator("#actionDeleteDialog [data-choice='delete']").click(); await sleep(2000); }
const msg = await txt("#actionLibraryStatus");
await shot(page, SPEC, "09c-recusa-excluir-real");
const still = await api("GET", `/api/actions/${realId}`);
log.item("9b", "Excluir a ação real é recusado e nada é apagado", still.status === 200 && (d2 ? msg.length > 0 : true) ? "PASSOU" : "FALHOU",
  `diálogo abriu: ${d2}; mensagem: "${msg}"; API ainda retorna a real: ${still.status}; erro de página: ${page.errors.length}`, ["09c-recusa-excluir-real.png"]);

}
// 10. Rascunho: alterar nome e abrir outra
const scenario = async (choice) => {
  await fresh(); await openLib();
  await page.locator("#actionLibraryList li", { hasText: `ZZ lib 117 ${stamp} 04` }).first().locator("button", { hasText: "Abrir" }).click(); await sleep(1500);
  await page.fill("#actionName", "RASCUNHO NAO SALVO"); await sleep(300);
  await page.locator("#actionLibraryList li", { hasText: `ZZ lib 117 ${stamp} 05` }).first().locator("button", { hasText: "Abrir" }).click(); await sleep(1000);
  const dlg = await vis("#leaveDialog");
  const dlgText = dlg ? (await txt("#leaveDialog")).replace(/\n+/g, " / ") : "";
  if (dlg) await shot(page, SPEC, `10-dialogo-${choice}`);
  if (dlg) await page.locator(`#leaveDialog [data-choice='${choice}']`).click(); await sleep(1800);
  const nameNow = await page.$eval("#actionName", el => el.value);
  return { dlg, dlgText, nameNow };
};
const rC = await scenario("stay");
log.item("10a", "Diálogo de rascunho aparece ao abrir outra ação (Continuar = ficar)", rC.dlg && rC.nameNow === "RASCUNHO NAO SALVO" ? "PASSOU" : "FALHOU",
  `texto: "${rC.dlgText.slice(0, 220)}"; nome após Continuar: "${rC.nameNow}"`, ["10-dialogo-stay.png"]);
const rD = await scenario("discard");
log.item("10b", "Descartar abre a outra ação e perde a alteração", rD.dlg && !rD.nameNow.includes("RASCUNHO") ? "PASSOU" : "FALHOU", `nome após Descartar: "${rD.nameNow}"`, ["10-dialogo-discard.png"]);
const rS = await scenario("save");
const s04 = (await api("GET", `/api/actions?limit=50`)).json.items.find(i => i.name === "RASCUNHO NAO SALVO");
log.item("10c", "Salvar grava a alteração e depois abre a outra", rS.dlg && s04 ? "PASSOU" : "FALHOU",
  `nome na API após Salvar: "${s04?.name}"; nome aberto (outra ação): "${rS.nameNow}"`, ["10-dialogo-save.png"]);
// Restaura o nome da ação 04 para não deixar o rascunho de teste
const r04 = (await api("GET", `/api/actions?limit=50`)).json.items.find(i => i.name === "RASCUNHO NAO SALVO");
if (r04) { const g = await api("GET", `/api/actions/${r04.id}`); const { status, etag, resultStatus, ...d } = g.json; delete d.revision; await api("PUT", `/api/actions/${r04.id}`, { ...d, name: `ZZ lib 117 ${stamp} 04` }, g.etag); }
await browser.close();
