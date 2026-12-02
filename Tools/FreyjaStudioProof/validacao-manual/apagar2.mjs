import { api } from "./lib.mjs";
const id="b9665fdd-700c-4db8-85a7-d762db94b180"; const g=await api("GET","/api/actions/"+id);
console.log((await api("DELETE","/api/actions/"+id,undefined,g.etag)).status);
