import { api } from "./lib.mjs";
import { connectMcp } from "../mcp-connect.mjs";
const tools = (await api("GET", "/api/tools")).json;
console.log("anims:", tools.animations.map(a => a.name).join(", "));
console.log("props:", tools.props.map(a => a.name).join(", "));
const fish = tools.animations.find(a => a.name === "Fishing01_Loop"); const rod = tools.props.find(p => p.name === "FishingRod");
const t = (await api("GET", "/api/templates/Pescar_com_vara.tooluse")).json;
console.log("template doc keys:", Object.keys(t.document), JSON.stringify(t.document.localPosition), JSON.stringify(t.document.localScale), JSON.stringify(t.document.localPivot ?? null));
const { client } = await connectMcp();
const list = await client.listTools();
for (const n of ["add_template_to_action", "capture_action", "update_action"]) { const x = list.tools.find(t => t.name === n); console.log(n, JSON.stringify(x.inputSchema).slice(0, 700)); }
await client.close();
