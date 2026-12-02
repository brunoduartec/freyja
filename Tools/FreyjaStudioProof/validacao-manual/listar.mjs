import { api } from "./lib.mjs";
const l=(await api("GET","/api/actions?limit=50")).json.items; for(const i of l){console.log(i.id.slice(0,8),i.name,i.schemaVersion);}
