import { openBrowser, newPage, ORIGIN, sleep } from "./lib.mjs";
const b = await openBrowser(); const p = await newPage(b);
await p.goto(ORIGIN + "/avancado#acao");
await p.waitForFunction(() => document.querySelectorAll("#actionLibraryList li").length > 0, null, { timeout: 20000 });
await p.fill("#actionLibraryQuery", "ZZ vara 114"); await sleep(800);
await p.locator("#actionLibraryList li").first().locator("button", { hasText: "Abrir" }).click(); await sleep(3000);
const info = await p.evaluate(() => {
  const lanes = document.getElementById("timelineLanes");
  const els = [...lanes.querySelectorAll("*")].slice(0, 80).map(e => `${e.tagName}.${[...e.classList].join(".")}${e.dataset.segment ? " seg=" + e.dataset.segment : ""}${e.dataset.kind ? " kind=" + e.dataset.kind : ""}${e.dataset.marker ? " marker=" + e.dataset.marker : ""} ${e.getAttribute("role") ?? ""} ${e.tabIndex >= 0 ? "tab" : ""} ${e.textContent.trim().slice(0, 30)}`);
  return { lanes: els, ruler: document.getElementById("timelineRuler")?.innerHTML.slice(0, 300), inspector: document.getElementById("timelineInspector")?.innerText.slice(0, 300), sectionTop: document.getElementById("actionTimeline")?.getBoundingClientRect().top, sectionH: document.getElementById("actionTimeline")?.getBoundingClientRect().height };
});
console.log(JSON.stringify(info, null, 1).slice(0, 6000));
await b.close();
