import { api } from "./lib.mjs";
const l=(await api("GET","/api/actions?limit=50")).json.items; console.log(JSON.stringify(l.map(i=>({n:i.name,stale:i.stale,v:i.schemaVersion}))));
const d=await api("POST","/api/actions/00d01a44-e3a4-4ae1-804e-c5349822e788/duplicate",{}); console.log(d.status,JSON.stringify(d.json).slice(0,300));
const cat=(await api("GET","/api/source-catalog")).json; const a=(await api("GET","/api/actions/00d01a44-e3a4-4ae1-804e-c5349822e788")).json; console.log("gen catálogo",cat.generationId,"gen ação",a.catalogGenerationId);
