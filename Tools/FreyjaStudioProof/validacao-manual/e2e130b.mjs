import { api, sleep } from "./lib.mjs";
const c=(await api("GET","/api/source-catalog")).json; const an=c.items.filter(i=>i.type==="animation");
const pick=(re)=>an.find(i=>re.test(i.displayName||i.name)&&i.state==="not-prepared");
const chosen=[pick(/Fishing 01 · Begin|Fishing01.*Begin/i), pick(/Idle 01/i), an.find(i=>/Quaternius/.test(i.package)&&i.state==="not-prepared")].filter(Boolean);
console.log(chosen.map(i=>`${i.package} | ${i.displayName||i.name} | ${i.durationSeconds}`));
const p=await api("POST","/api/animations/prepare",{ids:chosen.map(i=>i.id)}); console.log("POST",p.status,JSON.stringify(p.json).slice(0,200));
const rid=p.json.requestId; let st;
for(let i=0;i<60;i++){ await sleep(2000); st=(await api("GET","/api/animations/prepare/"+rid)).json; if(st.status&&st.status!=="running") break; }
console.log("lote",JSON.stringify(st));
const c2=(await api("GET","/api/source-catalog")).json.items.filter(i=>i.type==="animation"&&i.state==="ready"); console.log("prontos agora",c2.length, c2.map(i=>i.displayName||i.name).join("; "));
