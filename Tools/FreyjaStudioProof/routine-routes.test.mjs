// Rotas da Rotina no servidor real (spec 127, T006): /api/routine/day, /api/routine/live e /rotina.
import assert from "node:assert/strict";
import { spawn } from "node:child_process";
import { mkdir, mkdtemp, readFile, readdir, rm, writeFile } from "node:fs/promises";
import { createServer } from "node:net";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { after, before, test } from "node:test";
import { realMondayDay } from "./fixtures/routine/index.mjs";

const sourceDirectory = dirname(fileURLToPath(import.meta.url));
const context = { dayOfWeek: "monday", weather: "clear", flags: [] };
const contextQuery = "context=" + encodeURIComponent(JSON.stringify(context));
let workspace;
let bridge;
let service;
let port;
let output = "";

function freePort() {
  return new Promise((resolve, reject) => {
    const probe = createServer();
    probe.once("error", reject);
    probe.listen(0, "127.0.0.1", () => { const { port: value } = probe.address(); probe.close(() => resolve(value)); });
  });
}

before(async () => {
  workspace = await mkdtemp(join(tmpdir(), "routine-routes-"));
  bridge = join(workspace, "bridge");
  await mkdir(join(workspace, "previews"), { recursive: true });
  await mkdir(bridge, { recursive: true });
  port = await freePort();
  service = spawn(process.execPath, [join(sourceDirectory, "server.mjs")], {
    cwd: sourceDirectory,
    env: { ...process.env, PORT: String(port), STUDIO_BIND: "127.0.0.1", STUDIO_WORKSPACE: workspace, STUDIO_BRIDGE_ROOT: bridge,
      STUDIO_ROUTINE_TIMEOUT_MS: "400", STUDIO_AGENT_TOKEN: "routine-test-token" },
    stdio: ["ignore", "pipe", "pipe"],
  });
  service.stdout.on("data", (chunk) => { output += chunk; });
  service.stderr.on("data", (chunk) => { output += chunk; });
  for (let attempt = 0; attempt < 60; attempt += 1) {
    if (service.exitCode !== null) throw new Error("Servidor saiu ao iniciar: " + output);
    try { if ((await fetch(`http://127.0.0.1:${port}/api/authoring-status`)).ok) return; } catch { /* aguardando */ }
    await new Promise((resolve) => setTimeout(resolve, 100));
  }
  throw new Error("Servidor não respondeu: " + output);
});

after(async () => {
  service?.kill();
  if (workspace) await rm(workspace, { recursive: true, force: true });
});

const base = () => `http://127.0.0.1:${port}`;

test("/rotina e os arquivos da tela são servidos", async () => {
  const page = await fetch(base() + "/rotina");
  assert.equal(page.status, 200);
  assert.match(await page.text(), /routine\.js/);
  for (const file of ["routine.js", "routine.css", "routine-day-state.js"]) {
    const response = await fetch(base() + "/" + file);
    assert.equal(response.status, 200, file);
  }
});

test("contexto inválido é recusado com a lista aceita", async () => {
  const response = await fetch(base() + "/api/routine/day?context=" + encodeURIComponent('{"dayOfWeek":"funday"}'));
  assert.equal(response.status, 400);
  const body = await response.json();
  assert.ok(body.accepted.dayOfWeek.includes("monday"));
});

test("sem Unity e sem cache: 503 com instrução clara", async () => {
  const response = await fetch(base() + "/api/routine/day?" + contextQuery);
  assert.equal(response.status, 503);
  assert.match((await response.json()).error, /Abra o Unity/);
});

test("com o Unity respondendo: retrato é devolvido e guardado em previews/schedule", async () => {
  const timer = setInterval(async () => {
    try {
      const request = JSON.parse(await readFile(join(bridge, "schedule-day-request.json"), "utf8"));
      await writeFile(join(bridge, "schedule-day-response.json"), JSON.stringify({ requestId: request.requestId, status: "ok", day: realMondayDay() }));
    } catch { /* pedido ainda não gravado */ }
  }, 20);
  try {
    const response = await fetch(base() + "/api/routine/day?" + contextQuery);
    assert.equal(response.status, 200);
    const body = await response.json();
    assert.equal(body.source, "unity");
    assert.equal(body.document.npcs.length, 3);
  } finally {
    clearInterval(timer);
  }
  const cached = await readdir(join(workspace, "previews", "schedule"));
  assert.equal(cached.length, 1);
});

test("Unity fechado depois de um retrato: devolve o último retrato com aviso", async () => {
  const response = await fetch(base() + "/api/routine/day?" + contextQuery);
  assert.equal(response.status, 200);
  const body = await response.json();
  assert.equal(body.source, "cache");
  assert.match(body.warning, /último retrato salvo/);
});

test("estado ao vivo ausente é jogo parado", async () => {
  const body = await (await fetch(base() + "/api/routine/live")).json();
  assert.equal(body.state, "stopped");
  assert.match(body.reason, /Jogo parado/);
});
