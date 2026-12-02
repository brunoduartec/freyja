import { api } from "./lib.mjs";
const id="a6d89b19-2376-4715-9bde-2bd8d20c3964";
const g=await api("GET","/api/actions/"+id); console.log("get",g.status,g.etag);
const d=await api("DELETE","/api/actions/"+id,undefined,g.etag); console.log("delete",d.status,JSON.stringify(d.json));
const l=await api("GET","/api/actions?limit=50"); console.log(JSON.stringify(l.json).slice(0,300));
