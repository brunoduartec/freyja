import { api } from "./lib.mjs";
const l=(await api("GET","/api/actions?limit=50")).json.items;
for(const i of l){ if(!/\(teste\)/.test(i.name)) continue; const g=await api("GET","/api/actions/"+i.id); const d=await api("DELETE","/api/actions/"+i.id,undefined,g.etag); console.log(i.name,d.status); }
const cur=(await api("GET","/api/actions/00d01a44-e3a4-4ae1-804e-c5349822e788")); console.log("real rev",cur.json.revision.slice(0,12),"gen",cur.json.catalogGenerationId.slice(0,8));
