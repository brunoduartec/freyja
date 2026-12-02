import { api } from "./lib.mjs";
const id="00d01a44-e3a4-4ae1-804e-c5349822e788";
const g=await api("GET","/api/actions/"+id); const d=g.json;
const exec=d.segments[1];
const det=d.events.find(e=>e.type==="detach"); det.segmentId=exec.id; det.clipTimeSeconds=exec.durationSeconds;
delete d.revision;
const r=await api("PUT","/api/actions/"+id,d,g.etag); console.log(r.status, r.status!==200?JSON.stringify(r.json):r.json.revision.slice(0,12));
