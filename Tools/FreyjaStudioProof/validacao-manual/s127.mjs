import { chromium } from "playwright-core";
import { readFileSync, existsSync } from "node:fs";
import { problemDay } from "../fixtures/routine/index.mjs";
const token = readFileSync(".env.studio","utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)[1].trim();
const exe = ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome","/usr/bin/chromium"].find(existsSync);
const b = await chromium.launch({executablePath:exe,headless:true});
const out="../../Artifacts/validacao-manual/127-rotina/";
async function shot(name, mock){
  const c = await b.newContext({viewport:{width:1440,height:900}});
  await c.addInitScript(v=>sessionStorage.setItem("freyja-studio-authoring",v),token);
  const p = await c.newPage();
  if(mock) await p.route(u=>u.pathname==="/api/routine/day", r=>r.fulfill({status:200,contentType:"application/json",body:JSON.stringify({source:"unity",savedAtUtc:new Date().toISOString(),context:{dayOfWeek:"monday",weather:"clear",flags:[]},document:problemDay()})}));
  await p.goto("http://127.0.0.1:18009/rotina"); await p.waitForTimeout(4000);
  await p.screenshot({path:out+name}); await c.close();
}
await shot(process.argv[2]);
await b.close();
