import { openBrowser, newPage, ORIGIN, sleep, ART } from "./lib.mjs";
import { mkdirSync } from "node:fs";
mkdirSync(ART("nova-acao"),{recursive:true});
const b = await openBrowser(); const page = await newPage(b);
await page.goto(ORIGIN+"/avancado?action=00d01a44-e3a4-4ae1-804e-c5349822e788#acao");
await page.waitForFunction(() => !document.querySelector("#timelinePlay")?.disabled && parseFloat(document.querySelector("#sequenceDuration")?.textContent) > 0, null, {timeout:60000}).catch(()=>console.log("sem play"));
await page.click("#timelinePlay");
for (const [i,t] of [[1,1500],[2,1500],[3,1500]]) { await sleep(t); await page.screenshot({path:ART("nova-acao")+`/0${i}.png`}); console.log(i, await page.textContent("#timeLabel")); }
await b.close();
