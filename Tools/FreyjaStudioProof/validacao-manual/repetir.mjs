import { api } from "./lib.mjs";
const id="00d01a44-e3a4-4ae1-804e-c5349822e788";
const g=await api("GET","/api/actions/"+id); const d=g.json; delete d.revision;
d.repeat={mode:"until_stop",count:null,stop:{maxWaitSeconds:5,onDeadline:"cut_to_exit"}};
const r=await api("PUT","/api/actions/"+id,d,g.etag); console.log(r.status, r.status===200?r.json.revision:JSON.stringify(r.json));
