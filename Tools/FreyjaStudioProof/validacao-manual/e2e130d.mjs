import { openBrowser, newPage, openAction, sleep, ART, api } from "./lib.mjs";
import { mkdirSync } from "node:fs"; mkdirSync(ART("130-pacotes"),{recursive:true});
const b = await openBrowser(); const page = await newPage(b); page.on("dialog", d => d.accept());
await page.goto("http://127.0.0.1:18009/avancado#acao");
await page.waitForFunction(() => document.querySelector("main")?.dataset.activeWorkspace === "action", null, { timeout: 20000 });
await page.waitForFunction(() => document.querySelectorAll("#actionTemplate option").length > 1, null, { timeout: 30000 });
await page.selectOption("#actionTemplate","Teste_130_pacote.tooluse"); await page.selectOption("#actionTemplatePhase","execute"); await page.selectOption("#actionTemplateMode","clip-prop");
await page.waitForFunction(() => !document.querySelector("#addActionTemplate").disabled, null, {timeout:60000});
await page.click("#addActionTemplate"); await sleep(2500); console.log("template:", await page.textContent("#actionTemplateStatus"));
await page.fill("#actionName","Teste 130 pacote (teste)"); await page.click("#saveAction"); await sleep(2500); console.log("save:", await page.textContent("#actionComposerStatus"));
await page.screenshot({path:ART("130-pacotes")+"/01-acao-com-clipe-de-pacote.png"});
const l=(await api("GET","/api/actions?limit=50")).json.items.find(i=>/Teste 130 pacote/.test(i.name)); console.log("ID",l?.id,"rev",l?.revision);
const imp=await api("POST",`/api/actions/${l.id}/import`,{revision:l.revision}); const rid=imp.json?.requestId; let s;
for(let i=0;i<30;i++){await sleep(2000); s=(await api("GET",`/api/actions/${l.id}/import/${rid}`)).json; if(s?.status&&s.status!=="pending")break;}
console.log("importação",imp.status,JSON.stringify(s).slice(0,160));
await b.close();
