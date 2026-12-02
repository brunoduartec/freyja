import { openBrowser, newPage, ORIGIN, sleep } from "./lib.mjs";
const b = await openBrowser(); const page = await newPage(b);
const msgs=[]; page.on("console",m=>msgs.push(m.type()+": "+m.text())); page.on("response",r=>{if(r.status()>=400)msgs.push("HTTP "+r.status()+" "+r.url())});
await page.goto(ORIGIN+"/avancado?action=a6d89b19-2376-4715-9bde-2bd8d20c3964#acao"); await sleep(6000);
console.log(msgs.join("\n")); console.log(await page.evaluate(()=>[...document.querySelectorAll("[id*=rop],[id*=status],[role=status]")].map(e=>e.id+": "+e.textContent.trim().slice(0,150)).join("\n")));
await b.close();
