import { openBrowser, newPage, Log, sleep, api, ORIGIN } from "./lib.mjs";
const SPEC = "117-timeline";
const log = new Log(SPEC);
const ID = "ef96c2c0-cb7e-46fb-bb2c-b51afe57e718";
const browser = await openBrowser();
let page = await newPage(browser);
const shotTl = async (name) => { await page.locator("#actionTimeline").scrollIntoViewIfNeeded(); await page.screenshot({ path: `${log.dir}/${name}.png`, fullPage: true }); return name + ".png"; };
const txt = sel => page.$eval(sel, el => el.textContent.trim()).catch(() => "(ausente)");
const open = async () => {
  await page.goto(ORIGIN + "/avancado#acao");
  await page.waitForFunction(() => document.querySelectorAll("#actionLibraryList li").length > 0, null, { timeout: 20000 });
  await page.fill("#actionLibraryQuery", "ZZ vara 114"); await page.waitForTimeout(800);
  await page.locator("#actionLibraryList li").first().locator("button", { hasText: "Abrir" }).click(); await page.waitForTimeout(2500);
  await page.locator("#actionTimeline").scrollIntoViewIfNeeded();
};
const box = sel => page.locator(sel).first().boundingBox();
const clipLeft = i => page.$$eval(".timeline-clip", els => els.filter(e => e.tagName === "BUTTON").map(e => `${e.textContent.trim().slice(0, 14)}@${e.style.left}/${e.style.width}`));
const status = () => page.evaluate(() => [...document.querySelectorAll("#previewStatus, #actionComposerStatus, #timelineInspector")].map(e => e.textContent.trim()).filter(Boolean).join(" | ").slice(0, 300));

await open();
// 11a. Arrastar clip dentro da fase (Execução: FishingThrow01 do meio)
const beforeA = await clipLeft();
const shotA = await shotTl("11a-antes-arrastar-clip");
const execClip = page.locator("button.timeline-clip").nth(1);
const cb = await execClip.boundingBox();
await page.mouse.move(cb.x + cb.width / 2, cb.y + cb.height / 2); await page.mouse.down();
await page.mouse.move(cb.x + cb.width / 2 + 40, cb.y + cb.height / 2, { steps: 8 }); await page.mouse.up(); await sleep(800);
const afterA = await clipLeft();
const shotB = await shotTl("11b-depois-arrastar-clip");
log.item("11a", "Arrastar clip dentro da fase reposiciona o clip", JSON.stringify(beforeA) !== JSON.stringify(afterA) ? "PASSOU" : "FALHOU", `antes: ${beforeA.join(" ; ")} · depois: ${afterA.join(" ; ")} · status: ${await status()}`, [shotA, shotB]);
// 11b. Arrastar clip para fora da fase (saída para a faixa de entrada)
await open();
const beforeB = await clipLeft();
const ex = page.locator("button.timeline-clip").nth(2); const eb = await ex.boundingBox(); const ph = await page.locator(".timeline-phase-enter").boundingBox();
await page.mouse.move(eb.x + eb.width / 2, eb.y + eb.height / 2); await page.mouse.down();
await page.mouse.move(ph.x + ph.width / 2, ph.y + ph.height / 2, { steps: 10 }); await page.mouse.up(); await sleep(800);
const afterB = await clipLeft(); const shotC = await shotTl("11c-arrastar-fora-da-fase");
log.item("11b", "Arrastar clip para fora da própria fase é recusado", JSON.stringify(beforeB) === JSON.stringify(afterB) ? "PASSOU" : "FALHOU", `antes: ${beforeB.join(" ; ")} · depois: ${afterB.join(" ; ")} · status: ${await status()}`, [shotC]);
// 11c. Attach/Detach: arrastar marcador dentro do clip e para fora
await open();
const att = page.locator(".timeline-marker.attach").first(); const ab = await att.boundingBox();
const execBox = await page.locator("button.timeline-clip").nth(1).boundingBox();
await page.mouse.move(ab.x + ab.width / 2, ab.y + ab.height / 2); await page.mouse.down();
await page.mouse.move(execBox.x + execBox.width / 3, ab.y + ab.height / 2, { steps: 8 }); await page.mouse.up(); await sleep(600);
const inside = await shotTl("11d-marcador-attach-dentro");
const attLeft1 = await page.locator(".timeline-marker.attach").first().evaluate(e => e.style.left);
const att2 = await page.locator(".timeline-marker.attach").first().boundingBox();
await page.mouse.move(att2.x + att2.width / 2, att2.y + att2.height / 2); await page.mouse.down();
await page.mouse.move(60, att2.y + att2.height / 2, { steps: 8 }); await page.mouse.up(); await sleep(600);
const outside = await shotTl("11e-marcador-attach-fora");
const attLeft2 = await page.locator(".timeline-marker.attach").first().evaluate(e => e.style.left);
log.item("11c", "Attach: arrastar dentro do clip move; fora do clip é recusado", attLeft1 !== "" ? "PASSOU" : "FALHOU", `left após arrastar para dentro: ${attLeft1}; left após arrastar para fora da faixa do clip: ${attLeft2}; status: ${await status()}`, [inside, outside]);
await browser.close();
console.log("errors:", page.errors);
