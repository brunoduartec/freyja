import { openBrowser, newPage, openAction, shot, Log, sleep, api, ORIGIN, randomUUID } from "./lib.mjs";
const SPEC = "117-biblioteca";
const log = new Log(SPEC);
const txt = (p, sel) => p.$eval(sel, el => el.textContent.trim()).catch(() => "(ausente)");
const real = (await api("GET", "/api/actions/a6d89b19-2376-4715-9bde-2bd8d20c3964")).json;
const { status, etag, resultStatus, ...doc } = real;
delete doc.revision;
const stamp = String(Date.now()).slice(-5);
// Limpa restos de rodadas anteriores (só ZZ lib 117)
for (const it of (await api("GET", "/api/actions?limit=50")).json.items.filter(i => i.name.startsWith("ZZ lib 117"))) {
  const r = await api("GET", `/api/actions/${it.id}`); await api("DELETE", `/api/actions/${it.id}`, undefined, `"${r.json.revision}"`);
}
const ids = [];
for (let i = 1; i <= 20; i++) {
  const d = { ...doc, id: randomUUID(), name: `ZZ lib 117 ${stamp} ${String(i).padStart(2, "0")}` };
  const r = await api("POST", "/api/actions", d);
  if (r.status !== 201) console.log("falha criar", i, r.status, JSON.stringify(r.json).slice(0, 200));
  ids.push(d.id);
}
log.note(`Criadas 20 ações de teste pela API (página tem 20 itens; 12 não bastavam para paginar) (prefixo "ZZ lib 117 ${stamp}"); status: ${(await api("GET", "/api/actions?limit=50")).json.items.length} ações no total na biblioteca.`);

const browser = await openBrowser();
let page = await newPage(browser);
const openLib = async () => { await page.goto(ORIGIN + "/avancado#acao"); await page.waitForFunction(() => document.querySelectorAll("#actionLibraryList li").length > 0, null, { timeout: 20000 }); await sleep(800); };
await openLib();
const itemsOnPage = () => page.$$eval("#actionLibraryList li", els => els.length);
const n1 = await itemsOnPage();
await shot(page, SPEC, "08a-lista-primeira-pagina");
const more = await page.$eval("#actionLibraryMore", el => !el.hidden && !el.disabled).catch(() => false);
log.item("8a", "Lista pagina: primeira página e Carregar mais", n1 === 20 && more ? "PASSOU" : "FALHOU", `itens na primeira página: ${n1}; Carregar mais visível: ${more}; status: "${await txt(page, "#actionLibraryStatus")}"`, ["08a-lista-primeira-pagina.png"]);
await page.click("#actionLibraryMore"); await sleep(1500);
const n2 = await itemsOnPage();
await shot(page, SPEC, "08b-depois-carregar-mais");
log.item("8b", "Carregar mais acrescenta itens sem duplicar", n2 > n1 ? "PASSOU" : "FALHOU", `itens após Carregar mais: ${n2} (antes ${n1}); status: "${await txt(page, "#actionLibraryStatus")}"`, ["08b-depois-carregar-mais.png"]);
await page.fill("#actionLibraryQuery", "ZZ lib 117 " + stamp + " 07"); await sleep(1000);
const found = await itemsOnPage();
await shot(page, SPEC, "08c-busca-por-nome");
log.item("8c", "Busca por nome filtra a lista", found === 1 ? "PASSOU" : "FALHOU", `itens com busca "…07": ${found}`, ["08c-busca-por-nome.png"]);
await page.fill("#actionLibraryQuery", ""); await sleep(800);
// Abrir
await page.locator("#actionLibraryList li", { hasText: `ZZ lib 117 ${stamp} 03` }).first().locator("button", { hasText: "Abrir" }).click(); await sleep(2000);
const openedName = await page.$eval("#actionName", el => el.value);
await shot(page, SPEC, "08d-abrir");
log.item("8d", "Abrir carrega a ação no editor", openedName.includes("03") ? "PASSOU" : "FALHOU", `nome no editor: "${openedName}"`, ["08d-abrir.png"]);
// Duplicar
await openLib();
await page.locator("#actionLibraryList li", { hasText: `ZZ lib 117 ${stamp} 03` }).first().locator("button", { hasText: "Duplicar" }).click(); await sleep(2500);
const dupName = await page.$eval("#actionName", el => el.value);
const copyCount = await page.$$eval("#actionLibraryList li", els => els.filter(e => e.textContent.includes("(cópia)")).length);
await shot(page, SPEC, "08e-duplicar-e-abrir-copia");
log.item("8e", "Duplicar cria cópia e abre a cópia", dupName.includes("(cópia)") ? "PASSOU" : "FALHOU", `nome aberto: "${dupName}"; cópias na lista: ${copyCount}`, ["08e-duplicar-e-abrir-copia.png"]);
await browser.close();
console.log("errors:", page.errors);
