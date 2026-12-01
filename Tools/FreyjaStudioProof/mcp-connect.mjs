// Conexão dos smokes MCP: HTTP no serviço permanente (padrão) ou stdio via `docker compose run`.
// A credencial sai do .env.studio local e nunca é impressa.
import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { Client } from "@modelcontextprotocol/sdk/client/index.js";
import { StdioClientTransport } from "@modelcontextprotocol/sdk/client/stdio.js";
import { StreamableHTTPClientTransport } from "@modelcontextprotocol/sdk/client/streamableHttp.js";

const dir = dirname(fileURLToPath(import.meta.url));
const env = readFileSync(join(dir, ".env.studio"), "utf8");
const token = env.match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
if (!token) throw new Error("STUDIO_AGENT_TOKEN ausente em .env.studio");

export const transportMode = process.argv.includes("--transport=stdio") ? "stdio" : "http";

export async function connectMcp(mode = transportMode) {
  const transport = mode === "stdio"
    ? new StdioClientTransport({
      command: "docker",
      args: ["compose", "--env-file", join(dir, ".env.studio"), "-f", join(dir, "compose.yaml"), "run", "-q", "--rm", "-T", "-e", "MCP_TRANSPORT=stdio", "mcp"],
      stderr: "ignore",
    })
    : new StreamableHTTPClientTransport(new URL(`http://127.0.0.1:${env.match(/^STUDIO_MCP_HOST_PORT=(.*)$/m)?.[1]?.trim() || 18010}/mcp`), {
      requestInit: { headers: { authorization: "Bearer " + token } },
    });
  const client = new Client({ name: "freyja-smoke", version: "1.0.0" });
  await client.connect(transport);
  return { client, mode };
}
