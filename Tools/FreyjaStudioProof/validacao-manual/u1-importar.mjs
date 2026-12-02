import { api, sleep } from "./lib.mjs";
const [id, rev] = process.argv.slice(2);
const r = await api("POST", `/api/actions/${id}/import`, { revision: rev });
const rid = r.json?.requestId;
let st = r.status;
for (let i = 0; i < 30 && rid; i++) {
  await sleep(2000);
  const g = await api("GET", `/api/actions/${id}/import/${rid}`);
  st = g.json?.status;
  if (st && st !== "pending") break;
}
console.log(id, "post", r.status, "final", st);
