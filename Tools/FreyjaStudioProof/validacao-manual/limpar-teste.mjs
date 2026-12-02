import { api } from "./lib.mjs";
const l=(await api("GET","/api/actions?limit=50")).json.items;
for(const i of l){ if(!/\(teste\)/.test(i.name)) continue; const g=await api("GET","/api/actions/"+i.id); const d=await api("DELETE","/api/actions/"+i.id,undefined,g.etag); console.log(i.id.slice(0,8),d.status); }
