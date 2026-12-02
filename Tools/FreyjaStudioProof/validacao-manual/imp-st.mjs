import { api, sleep } from "./lib.mjs";
const id="f61fdfbd-536d-43c3-af72-6f35fd361500"; const rid="239ae40e-41b0-4ffa-882a-5a422cd71f53";
const s=(await api("GET",`/api/actions/${id}/import/${rid}`)).json; console.log(JSON.stringify(s).slice(0,400));
