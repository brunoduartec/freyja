import { openBrowser, newPage, Log, sleep, ORIGIN } from "./lib.mjs";
const SPEC = "117-timeline";
const log = new Log(SPEC);
const browser = await openBrowser();
let page = await newPage(browser);
const status = () => page.$$eval("#previewStatus, #actionComposerStatus", els => els.map(e => e.textContent.trim()).filter(Boolean).join(" | ").slice(0, 300));
const open = async (w = 1440, h = 900) => {
  page = await newPage(browser, w, h);
  await page.goto(ORIGIN + "/avancado#acao");
  await page.waitForFunction(() => document.querySelectorAll("#actionLibraryList li").length > 0, null, { timeout: 20000 });
  await page.fill("#actionLibraryQuery", "ZZ vara 114"); await sleep(800);
  await page.locator("#actionLibraryList li").first().locator("button", { hasText: "Abrir" }).click(); await sleep(2500);
  await page.locator("#actionTimeline").scrollIntoViewIfNeeded();
};
const tl = async (name) => { await page.locator("#actionTimeline").scrollIntoViewIfNeeded(); await page.screenshot({ path: `${log.dir}/${name}.png`, fullPage: true }); return name + ".png"; };

// 11d. Marcador: campo numérico do inspetor
await open();
await page.locator(".timeline-marker.attach").first().click(); await sleep(500);
const inspInputs = await page.$$eval("#timelineInspector input, #timelineInspector select", els => els.map(e => `${e.id || e.name || e.type}=${e.value}`));
const inspText = (await page.$eval("#timelineInspector", e => e.innerText)).replace(/\n+/g, " / ").slice(0, 260);
const shotM = await tl("11f-inspetor-marcador");
log.item("11d", "Marcadores: valores exatos no inspetor (campo numérico)", inspInputs.length > 0 ? "PASSOU" : "FALHOU", `campos: ${inspInputs.join(", ") || "nenhum"}; texto do inspetor: "${inspText}"`, [shotM]);

// 12. Teclado: Tab até clip, setas reordenam
await open();
await page.locator("button.timeline-clip").first().focus();
await page.keyboard.press("Tab");
const focusedClip = await page.evaluate(() => document.activeElement?.className + " · " + document.activeElement?.textContent.slice(0, 22));
const lefts0 = await page.$$eval("button.timeline-clip", els => els.map(e => e.textContent.slice(0, 14) + "@" + e.style.left));
await page.keyboard.press("ArrowRight"); await sleep(500);
const shot12a = await tl("12a-setas-direita");
const lefts1 = await page.$$eval("button.timeline-clip", els => els.map(e => e.textContent.slice(0, 14) + "@" + e.style.left));
await page.keyboard.press("ArrowLeft"); await sleep(500);
const shot12b = await tl("12b-setas-esquerda");
const st12 = await status();
log.item("12", "Teclado: Tab foca clip e setas reordenam", lefts0.join() !== lefts1.join() ? "PASSOU" : "FALHOU",
  `foco com Tab: ${focusedClip}; antes: ${lefts0.join(" ; ")}; após →: ${lefts1.join(" ; ")}; status: ${st12}`, [shot12a, shot12b]);

// 13. Parar durante a reprodução
await open();
await page.locator("button.timeline-clip").nth(1).focus(); await page.keyboard.press("ArrowRight"); await sleep(300);
await page.click("#timelinePlay"); await sleep(1800);
const playingT = await page.$eval("#timeLabel", e => e.textContent.trim());
const shot13a = await tl("13a-reproduzindo-antes-parar");
await page.click("#timelineStop"); await sleep(600);
const stopT = await page.$eval("#timeLabel", e => e.textContent.trim());
const playLabel = await page.textContent("#timelinePlay");
const playheadLeft = await page.$eval("#timelineLanes .timeline-playhead", e => e.style.left).catch(() => "?");
const shot13b = await tl("13b-depois-parar");
const dirty = await status();
log.item("13", "Parar durante a reprodução: playhead ao início, prévia pausa, rascunho continua", stopT.startsWith("0.000") && playLabel.trim() === "Reproduzir" && dirty.length > 0 ? "PASSOU" : "FALHOU",
  `tempo ao reproduzir: ${playingT}; após Parar: ${stopT}; playhead: ${playheadLeft}; rótulo: ${playLabel}; status do rascunho: ${dirty}`, [shot13a, shot13b]);

// 14. Visual 1280x800 e 1600x1000
for (const [w, h, name] of [[1280, 800, "14a-1280x800"], [1600, 1000, "14b-1600x1000"]]) {
  await open(w, h);
  const r = await page.locator("#actionTimeline").boundingBox();
  await page.screenshot({ path: `${log.dir}/${name}.png`, fullPage: true });
  log.item(name.slice(0, 3), `Visual ${w}x${h} com a ação real/teste aberta`, r && r.width > 0 ? "PASSOU" : "FALHOU", `timeline: ${Math.round(r?.width)}x${Math.round(r?.height)} px; ver comparação com docs/freyja-studio/action-timeline-mockup.png na conclusão`, [name + ".png"]);
}
await browser.close();
console.log("errors:", page.errors);
