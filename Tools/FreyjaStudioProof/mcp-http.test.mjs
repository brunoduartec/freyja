import assert from "node:assert/strict";
import { spawn } from "node:child_process";
import { request as httpRequest, createServer as createTcpServer } from "node:http";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { after, test } from "node:test";
import { Client } from "@modelcontextprotocol/sdk/client/index.js";
import { StreamableHTTPClientTransport } from "@modelcontextprotocol/sdk/client/streamableHttp.js";
import { LATEST_PROTOCOL_VERSION } from "@modelcontextprotocol/sdk/types.js";

// Transporte Streamable HTTP do adaptador MCP (spec 116, FR-000), servidor real em porta livre.
const here = dirname(fileURLToPath(import.meta.url));
const token = "http-test-token";
const running = [];

async function freePort() {
  const probe = createTcpServer();
  await new Promise(resolve => probe.listen(0, "127.0.0.1", resolve));
  const { port } = probe.address();
  await new Promise(resolve => probe.close(resolve));
  return port;
}

async function startServer(env = {}) {
  const port = await freePort();
  const child = spawn(process.execPath, [join(here, "mcp-server.mjs")], {
    env: { ...process.env, MCP_TRANSPORT: "http", MCP_PORT: String(port), MCP_BIND: "127.0.0.1",
      STUDIO_URL: "http://127.0.0.1:9", STUDIO_AGENT_TOKEN: token, ...env },
    stdio: ["ignore", "ignore", "pipe"],
  });
  let stderr = "";
  child.stderr.on("data", chunk => { stderr += chunk; });
  const base = `http://127.0.0.1:${port}`;
  for (let attempt = 0; attempt < 100; attempt += 1) {
    if (child.exitCode !== null) throw new Error("MCP saiu: " + stderr);
    try { if ((await fetch(base + "/health")).ok) break; } catch {}
    await new Promise(resolve => setTimeout(resolve, 50));
  }
  const server = { base, port, child };
  running.push(server);
  return server;
}

// Requisição crua, para controlar Host e Origin (o fetch não deixa trocar Host).
function raw({ port, method = "POST", path = "/mcp", headers = {}, body }) {
  return new Promise((resolve, reject) => {
    const req = httpRequest({ host: "127.0.0.1", port, method, path, headers }, res => {
      let data = "";
      res.on("data", chunk => { data += chunk; });
      res.on("end", () => resolve({ status: res.statusCode, headers: res.headers, body: data }));
    });
    req.on("error", reject);
    if (body !== undefined) req.write(typeof body === "string" ? body : JSON.stringify(body));
    req.end();
  });
}

const initialize = {
  jsonrpc: "2.0", id: 1, method: "initialize",
  params: { protocolVersion: LATEST_PROTOCOL_VERSION, capabilities: {}, clientInfo: { name: "http-test", version: "1.0.0" } },
};
const jsonHeaders = (extra = {}) => ({ "content-type": "application/json", accept: "application/json, text/event-stream", ...extra });

after(() => { for (const server of running) server.child.kill("SIGTERM"); });

test("health responde sem credencial e sem dados sensíveis", async () => {
  const { base } = await startServer();
  const response = await fetch(base + "/health");
  assert.equal(response.status, 200);
  const body = await response.json();
  assert.equal(body.status, "ok");
  assert.ok(!JSON.stringify(body).includes(token));
});

test("sem Bearer ou com Bearer errado a requisição é recusada com 401", async () => {
  const { port } = await startServer();
  assert.equal((await raw({ port, headers: jsonHeaders(), body: initialize })).status, 401);
  assert.equal((await raw({ port, headers: jsonHeaders({ authorization: "Bearer errado" }), body: initialize })).status, 401);
  assert.equal((await raw({ port, headers: jsonHeaders({ authorization: "Basic " + token }), body: initialize })).status, 401);
  assert.equal((await raw({ port, headers: jsonHeaders({ authorization: "Bearer " + token + "x" }), body: initialize })).status, 401);
});

test("Host ou Origin fora de loopback são recusados com 403 mesmo com credencial válida", async () => {
  const { port } = await startServer();
  const auth = { authorization: "Bearer " + token };
  assert.equal((await raw({ port, headers: jsonHeaders({ ...auth, host: "evil.example:" + port }), body: initialize })).status, 403);
  assert.equal((await raw({ port, headers: jsonHeaders({ ...auth, origin: "https://evil.example" }), body: initialize })).status, 403);
  assert.equal((await raw({ port, headers: jsonHeaders({ ...auth, origin: "null" }), body: initialize })).status, 403);
});

test("initialize e tools/list funcionam por HTTP com o cliente SDK e expõem as 21 ferramentas", async () => {
  const { base } = await startServer();
  const transport = new StreamableHTTPClientTransport(new URL(base + "/mcp"), {
    requestInit: { headers: { authorization: "Bearer " + token } },
  });
  const client = new Client({ name: "http-test", version: "1.0.0" });
  await client.connect(transport);
  const { tools } = await client.listTools();
  assert.equal(tools.length, 21);
  assert.ok(tools.some(tool => tool.name === "capture_action"));
  await client.close();
});

test("sessão desconhecida é recusada com 404 e o limite de sessões devolve 503", async () => {
  const { port } = await startServer({ MCP_MAX_SESSIONS: "1" });
  const auth = { authorization: "Bearer " + token };
  const unknown = await raw({ port, headers: jsonHeaders({ ...auth, "mcp-session-id": "00000000-0000-4000-8000-000000000000" }),
    body: { jsonrpc: "2.0", id: 2, method: "tools/list", params: {} } });
  assert.equal(unknown.status, 404);

  const first = await raw({ port, headers: jsonHeaders(auth), body: initialize });
  assert.equal(first.status, 200, first.body);
  assert.ok(first.headers["mcp-session-id"]);
  const second = await raw({ port, headers: jsonHeaders(auth), body: initialize });
  assert.equal(second.status, 503);
});

test("GET /mcp sem sessão e rotas desconhecidas não expõem o adaptador", async () => {
  const { port } = await startServer();
  assert.equal((await raw({ port, method: "GET", path: "/outra", headers: { authorization: "Bearer " + token } })).status, 404);
  assert.equal((await raw({ port, method: "GET", path: "/mcp", headers: { authorization: "Bearer " + token } })).status, 400);
});
