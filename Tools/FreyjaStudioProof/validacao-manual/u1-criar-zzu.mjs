// U1/U2 (temporário): cria ações de teste "ZZU vara" e "ZZU balde" pela UI com o template existente (não altera o template).
import { openBrowser, newPage, openAction, sleep, api, ORIGIN } from "./lib.mjs";
const browser = await openBrowser();
const out = {};
for (const [label, tpl] of [["vara", "Pescar_com_vara.tooluse"], ["balde", "Pegar_balde.tooluse"]]) {
  const page = await newPage(browser);
  await openAction(page);
  const name = `ZZU ${label}`;
  await page.fill("#actionName", name);
  await page.selectOption("#actionTemplate", tpl);
  await page.selectOption("#actionTemplatePhase", "execute");
  await page.selectOption("#actionTemplateMode", "clip-prop");
  await sleep(300);
  await page.click("#addActionTemplate");
  await sleep(2500);
  await page.click("#saveAction");
  await sleep(3000);
  const id = await page.$eval("#actionIdInput", el => el.value);
  const status = await page.$eval("#actionComposerStatus", el => el.textContent.trim()).catch(() => "");
  const got = await api("GET", `/api/actions/${id}`);
  out[label] = { id, status: got.status, revision: got.json?.revision, name, saveStatus: status, errors: page.errors };
  await page.close();
}
console.log(JSON.stringify(out, null, 2));
await browser.close();
