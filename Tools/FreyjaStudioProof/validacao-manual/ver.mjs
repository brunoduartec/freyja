import { api } from "./lib.mjs";
const d=(await api("GET","/api/actions/00d01a44-e3a4-4ae1-804e-c5349822e788")).json;
console.log(d.schemaVersion, d.repeat, JSON.stringify(d.segments.map(s=>({p:s.phase,d:s.durationSeconds,pb:s.playback,id:s.id.slice(0,4)}))), JSON.stringify(d.events.map(e=>({t:e.type,s:e.segmentId.slice(0,4),c:e.clipTimeSeconds}))));
