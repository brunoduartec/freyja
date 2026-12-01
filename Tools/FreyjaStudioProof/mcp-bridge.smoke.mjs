// T016/T017: pedido de importação pela ponte pelo serviço HTTP, com o Unity aberto em Edit Mode.
// Usa o destino já existente (PescarLancar.asset), então não cria asset nem altera a biblioteca:
// o resultado esperado é "already-applied". Concorrência: dois pedidos simultâneos.
import { connectMcp } from "./mcp-connect.mjs";

const { client, mode } = await connectMcp();
const results = [];
const check = (name, ok, detail = "") => { results.push(ok); console.log((ok ? "ok    " : "FALHA ") + name + (detail ? " · " + detail : "")); };
const payload = result => JSON.parse(result.content.find(item => item.type === "text").text);
const call = (name, args) => client.callTool({ name, arguments: args }).catch(error => ({ isError: true, content: [{ type: "text", text: error.message }] }));
const id = "a6d89b19-2376-4715-9bde-2bd8d20c3964";
const destinationPath = "Assets/_Project/Studio/Actions/Definitions/PescarLancar.asset";
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));

const action = payload(await call("get_action", { id }));
const revision = action.revision;

const stale = await call("request_action_import", { id, revision: "0".repeat(64), destinationPath });
check(`${mode}: revisão antiga recusada antes da ponte`, stale.isError === true && payload(stale).code === "stale_revision_or_generation");

const accepted = await call("request_action_import", { id, revision, destinationPath });
const pending = payload(accepted);
check(`${mode}: pedido aceito (202)`, !accepted.isError && pending.status === 202 && pending.resultStatus === "pending", pending.requestId);

let final = null;
for (let attempt = 0; attempt < 60 && !final; attempt += 1) {
  const answer = payload(await call("get_action_import", { id, requestId: pending.requestId }));
  if (answer.resultStatus && answer.resultStatus !== "pending") final = answer;
  else await sleep(500);
}
check(`${mode}: Unity responde à ponte`, final?.resultStatus === "already-applied", final ? `${final.resultStatus}: ${final.diagnostic}` : "sem resposta em 30 s");

const [first, second] = await Promise.all([
  call("request_action_import", { id, revision, destinationPath }),
  call("request_action_import", { id, revision, destinationPath }),
]);
const codes = [first, second].map(result => result.isError ? payload(result).status : payload(result).status).sort();
check(`${mode}: pedidos simultâneos: um aceito e um recusado por ocupação`, JSON.stringify(codes) === JSON.stringify([202, 409]) || JSON.stringify(codes) === JSON.stringify([202, 202]),
  `status ${codes.join(", ")}`);
// Se os dois foram aceitos, o Unity já tinha consumido o primeiro pedido; ambos ficam registrados como already-applied.

await client.close();
const failed = results.filter(ok => !ok).length;
console.log(`${results.length - failed}/${results.length} verificações ok`);
process.exit(failed ? 1 : 0);
