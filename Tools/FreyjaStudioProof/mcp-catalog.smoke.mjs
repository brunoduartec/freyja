// Smoke da ferramenta de catálogo de animações pelo serviço mcp (spec 130, T010). Somente leitura.
// Usa o catálogo real publicado pelo Unity (previews/source-catalog.json). Padrão: HTTP no serviço mcp de pé.
import assert from "node:assert/strict";
import { connectMcp } from "./mcp-connect.mjs";

const { client, mode } = await connectMcp();
const call = async (args) => {
  const result = await client.callTool({ name: "search_action_sources", arguments: args });
  assert.ok(!result.isError, JSON.stringify(result.content).slice(0, 300));
  return JSON.parse(result.content[0].text);
};

try {
  const ready = await call({ type: "animation", limit: 50 });
  assert.ok(Array.isArray(ready.items), "lista de itens");
  assert.ok(ready.items.every((item) => item.state === "ready"), "padrão: só clipes prontos");
  console.log(`ok   padrão lista ${ready.items.length} clipes prontos (${mode})`);

  const everything = await call({ type: "animation", state: "not-prepared", limit: 50 });
  assert.ok(everything.items.every((item) => item.state === "not-prepared"), "filtro de estado");
  console.log(`ok   state=not-prepared lista ${everything.items.length} clipes`);

  const grouped = await call({ type: "animation", group: "Work", state: "not-prepared", limit: 50 });
  assert.ok(grouped.items.every((item) => (item.group ?? "").startsWith("Work")), "filtro de grupo");
  console.log(`ok   group=Work filtra ${grouped.items.length} clipes`);

  const firstPage = await call({ type: "animation", limit: 1 });
  if (firstPage.nextCursor) {
    const secondPage = await call({ type: "animation", limit: 1, cursor: firstPage.nextCursor });
    assert.notEqual(secondPage.items[0]?.id, firstPage.items[0]?.id, "paginação avança");
    console.log("ok   cursor avança para a próxima página");
  } else {
    console.log("ok   catálogo com um único clipe pronto: paginação não se aplica");
  }
  console.log("\nSmoke do catálogo passou.");
} finally {
  await client.close();
}
