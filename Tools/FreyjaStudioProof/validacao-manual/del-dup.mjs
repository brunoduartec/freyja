import { api } from "./lib.mjs";
const id="0950fd76-f843-4651-80b4-051896575ef7"; const g=await api("GET","/api/actions/"+id); if(g.status===200){ const d=await api("DELETE","/api/actions/"+id,undefined,g.etag); console.log(d.status);} else console.log(g.status);
