import { openBrowser, newPage, openAction, ORIGIN } from "./lib.mjs";
const browser = await openBrowser();
const page = await newPage(browser);
await openAction(page);
const info = await page.evaluate(() => {
  const q = id => { const el = document.getElementById(id); return el ? { tag: el.tagName, opts: el.tagName === "SELECT" ? [...el.options].map(o => [o.value.slice(0,8), o.textContent]) : undefined, text: el.textContent.trim().slice(0,200), disabled: el.disabled, hidden: el.closest("[hidden]") !== null } : null; };
  return ["actionTemplate","actionTemplateMode","actionTemplatePhase","addActionTemplate","offerClipOnly","actionTemplateStatus","templateNotices","editTemplateLink","actionTemplateFieldset","actionLibraryList","actionLibraryMore","actionLibraryQuery","timelinePlay","sequenceDuration","sequenceCurrent","actionName"].reduce((a,id)=>(a[id]=q(id),a),{});
});
console.log(JSON.stringify(info, null, 1));
await browser.close();
