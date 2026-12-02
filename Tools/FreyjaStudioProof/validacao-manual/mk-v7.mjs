import { api } from "./lib.mjs";
const src="00d01a44-e3a4-4ae1-804e-c5349822e788";
const dup=await api("POST",`/api/actions/${src}/duplicate`,{}); console.log("dup",dup.status, dup.json?.id);
const id=dup.json.id; let g=await api("GET","/api/actions/"+id);
const r=await api("POST",`/api/actions/${id}/templates`,{template:"Pegar_balde.tooluse",phase:"execute",mode:"clip-prop"},g.etag);
console.log("tpl",r.status, r.status===200?`v${r.json.schemaVersion} props=${r.json.props?.length} segs=${r.json.segments.length}`:JSON.stringify(r.json).slice(0,300));
if(r.status===200){ const d=r.json; console.log(JSON.stringify(d.events.map(e=>[e.type,e.propInstanceId?.slice(0,4),e.segmentId.slice(0,4),e.clipTimeSeconds])), d.revision.slice(0,12)); console.log("ID",id,"REV",d.revision); }
