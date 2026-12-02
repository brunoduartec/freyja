import { api, sleep } from "./lib.mjs";
const ID="00d01a44-e3a4-4ae1-804e-c5349822e788";
const before=(await api("GET","/api/actions/"+ID)).json; const cat0=(await api("GET","/api/source-catalog")).json;
console.log("antes: rev",before.revision.slice(0,12),"geração ação",before.catalogGenerationId.slice(0,8),"catálogo",cat0.generationId.slice(0,8));
const pick=cat0.items.find(i=>i.type==="animation"&&i.state==="not-prepared"&&/Hands/.test(i.displayName||i.name))||cat0.items.find(i=>i.type==="animation"&&i.state==="not-prepared");
const p=await api("POST","/api/animations/prepare",{ids:[pick.id]}); const rid=p.json.requestId; let st;
for(let i=0;i<60;i++){await sleep(2000); st=(await api("GET","/api/animations/prepare/"+rid)).json; if(st.status!=="running")break;}
console.log("lote",st.status,st.done,"/",st.total,"clipe",pick.displayName||pick.name);
const cat1=(await api("GET","/api/source-catalog")).json; console.log("catálogo depois",cat1.generationId.slice(0,8),"(mudou:",cat1.generationId!==cat0.generationId,")");
const list=(await api("GET","/api/actions?limit=50")).json.items.find(i=>i.id===ID); console.log("lista: stale",list.stale,"reason",list.staleReason??"-");
const after=(await api("GET","/api/actions/"+ID)); console.log("GET",after.status,"revisão igual",after.json.revision===before.revision);
const dup=await api("POST",`/api/actions/${ID}/duplicate`,{}); console.log("duplicar",dup.status);
const exp=await api("GET",`/api/actions/${ID}/export?revision=${before.revision}`); console.log("exportar",exp.status);
const cap=await api("POST",`/api/actions/${ID}/capture`,{point:{phase:"enter",iteration:1,timeSeconds:0.5},cameraPreset:"context"}); console.log("capturar",cap.status,JSON.stringify(cap.json).slice(0,120));
const imp=await api("POST",`/api/actions/${ID}/import`,{revision:before.revision}); const r2=imp.json?.requestId; let s;
for(let i=0;i<30;i++){await sleep(2000); s=(await api("GET",`/api/actions/${ID}/import/${r2}`)).json; if(s?.status&&s.status!=="pending")break;}
console.log("importar",imp.status,s?.status,(s?.diagnostic||"").slice(0,100));
if(dup.status===201){ const g=await api("GET","/api/actions/"+dup.json.id); const d=await api("DELETE","/api/actions/"+dup.json.id,undefined,g.etag); console.log("cópia apagada",d.status); }
