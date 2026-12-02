import { api } from "./lib.mjs";
const cat=(await api("GET","/api/source-catalog")).json; const g=await api("GET","/api/actions/00d01a44-e3a4-4ae1-804e-c5349822e788"); const d=g.json; delete d.revision; d.catalogGenerationId=cat.generationId;
const r=await api("PUT","/api/actions/00d01a44-e3a4-4ae1-804e-c5349822e788",d,g.etag); console.log(r.status, r.status===200?r.json.revision.slice(0,12):JSON.stringify(r.json).slice(0,300));
