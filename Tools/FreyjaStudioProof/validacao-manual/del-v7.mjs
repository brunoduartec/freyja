import { api } from "./lib.mjs";
const id="36627e44-95a3-4957-864a-115b70260def"; const g=await api("GET","/api/actions/"+id); const d=await api("DELETE","/api/actions/"+id,undefined,g.etag); console.log(d.status,JSON.stringify(d.json));
