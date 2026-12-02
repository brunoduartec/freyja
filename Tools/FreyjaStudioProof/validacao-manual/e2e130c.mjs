import { api, sleep, randomUUID } from "./lib.mjs";
const cat=(await api("GET","/api/source-catalog")).json;
const rod=cat.items.find(i=>i.type==="prop"&&/Rod/i.test(i.name)); const model=cat.items.find(i=>i.type==="model");
const clipBegin=cat.items.find(i=>i.type==="animation"&&/Fishing 01 · Begin/.test(i.displayName||i.name)&&i.state==="ready");
const clipIdle=cat.items.find(i=>i.type==="animation"&&/Idle 01/.test(i.displayName||i.name)&&i.state==="ready");
console.log("clips",!!clipBegin,!!clipIdle,"prop",rod?.name);
const base=(await api("GET","/api/templates/Pescar_com_vara.tooluse")).json.document;
// template com o clipe do pacote
const t=await api("POST","/api/templates",{name:"Teste 130 pacote",animationId:`${clipBegin.guid}:${clipBegin.localFileId}`,propId:`${base.prop.guid}:${base.prop.localFileId}`,hand:"RightHand",localPosition:base.localPosition,localRotation:base.localRotation,localScale:base.localScale,localPivot:base.localPivot});
const tfile="Teste_130_pacote.tooluse"; console.log("template",t.status);
const real0=(await api("GET","/api/actions/00d01a44-e3a4-4ae1-804e-c5349822e788")).json;
const doc={schemaVersion:4,id:randomUUID(),name:"Teste 130 pacotes (teste)",repeat:{mode:"once",count:null,stop:null},catalogGenerationId:cat.generationId,rig:real0.rig,segments:[{id:randomUUID(),clip:{...clipIdle.sourceAsset},durationSeconds:clipIdle.durationSeconds,playback:"once",speed:1,phase:"execute"}]};
const c=await api("POST","/api/actions",doc); console.log("ação com clipe do pacote",c.status,c.status===201?"v"+c.json.schemaVersion:JSON.stringify(c.json).slice(0,300));
if(c.status!==201) process.exit(0);
const id=c.json.id; let g=await api("GET","/api/actions/"+id);
const add=await api("POST",`/api/actions/${id}/templates`,{template:tfile,phase:"execute",mode:"clip-prop"},g.etag); console.log("template na ação",add.status, add.status===200?`v${add.json.schemaVersion} ${add.json.segments.length} segs`:JSON.stringify(add.json).slice(0,300));
g=await api("GET","/api/actions/"+id);
const imp=await api("POST",`/api/actions/${id}/import`,{revision:g.json.revision}); const rid=imp.json?.requestId; let s;
for(let i=0;i<30;i++){await sleep(2000); s=(await api("GET",`/api/actions/${id}/import/${rid}`)).json; if(s?.status&&s.status!=="pending")break;}
console.log("importação",imp.status,JSON.stringify(s).slice(0,200));
console.log("ID",id,"TEMPLATE",tfile);
