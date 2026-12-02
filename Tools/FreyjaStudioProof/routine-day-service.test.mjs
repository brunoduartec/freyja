import assert from "node:assert/strict";
import { mkdtemp, readFile, rm, writeFile, mkdir } from "node:fs/promises";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { test } from "node:test";
import { createRoutineDayService, parseRoutineContext, RoutineError } from "./routine-day-service.mjs";

const context = { dayOfWeek: "monday", weather: "clear", flags: [] };
const contextText = JSON.stringify(context);
const document = (ctx) => ({ schemaVersion: 1, context: ctx, generatedAtUtc: "2026-12-01T12:00:00Z", dataHash: "abc", npcs: [] });
const fromRequest = (request) => ({ dayOfWeek: request.dayOfWeek, weather: request.weather, flags: request.flags });

async function fixtureDirs() {
  const root = await mkdtemp(join(tmpdir(), "routine-test-"));
  const bridge = join(root, "bridge");
  const cache = join(root, "previews", "schedule");
  await mkdir(bridge, { recursive: true });
  return { root, bridge, cache };
}

/** Simula o Unity: responde a cada pedido de dia com o reply indicado (ou ignora se null). */
function fakeUnity(bridge, reply) {
  let timer = null;
  let answered = 0;
  timer = setInterval(async () => {
    try {
      const request = JSON.parse(await readFile(join(bridge, "schedule-day-request.json"), "utf8"));
      if (reply === null) return;
      await writeFile(join(bridge, "schedule-day-response.json"), JSON.stringify({ requestId: request.requestId, ...reply(request) }));
      answered += 1;
    } catch { /* pedido ainda não gravado */ }
  }, 5);
  return { stop: () => clearInterval(timer), get answered() { return answered; } };
}

test("parseRoutineContext aceita o contexto válido e recusa valores fora do formato", () => {
  assert.deepEqual(parseRoutineContext(JSON.stringify({ dayOfWeek: "sunday", weather: "rain", flags: ["b", "a", "a"] })),
    { dayOfWeek: "sunday", weather: "rain", flags: ["a", "b"] });
  for (const bad of ["não é json", JSON.stringify({ dayOfWeek: "funday", weather: "clear", flags: [] }),
    JSON.stringify({ dayOfWeek: "monday", weather: "Chuva Forte", flags: [] }), JSON.stringify({ dayOfWeek: "monday", weather: "clear", flags: "x" })]) {
    assert.throws(() => parseRoutineContext(bad), (error) => error instanceof RoutineError && error.status === 400 && Array.isArray(error.accepted.dayOfWeek));
  }
});

test("day pede o retrato pela ponte, devolve o retrato do Unity e guarda cache com data", async () => {
  const dirs = await fixtureDirs();
  const seen = [];
  const unity = fakeUnity(dirs.bridge, (request) => { seen.push(request); return { status: "ok", day: document(fromRequest(request)) }; });
  try {
    const service = createRoutineDayService({ bridgeRoot: dirs.bridge, cacheRoot: dirs.cache, timeoutMs: 2000, pollMs: 10 });
    const result = await service.day(contextText);
    assert.equal(result.source, "unity");
    assert.deepEqual(result.context, context);
    assert.equal(result.document.dataHash, "abc");
    // Pedido achatado, como o Unity lê (dayOfWeek, weather, flags na raiz).
    assert.equal(seen[0].dayOfWeek, "monday");
    assert.equal(seen[0].weather, "clear");
    assert.deepEqual(seen[0].flags, []);
    assert.ok(seen[0].requestId && seen[0].createdAtUtc);
    assert.ok(result.savedAtUtc);
  } finally {
    unity.stop();
    await rm(dirs.root, { recursive: true, force: true });
  }
});

test("Unity fechado: devolve o último retrato salvo com data e aviso; sem cache, erro claro", async () => {
  const dirs = await fixtureDirs();
  const answering = fakeUnity(dirs.bridge, (request) => ({ status: "ok", day: document(fromRequest(request)) }));
  const service = createRoutineDayService({ bridgeRoot: dirs.bridge, cacheRoot: dirs.cache, timeoutMs: 1000, pollMs: 10 });
  try {
    await service.day(contextText);
  } finally {
    answering.stop();
  }
  try {
    const silent = fakeUnity(dirs.bridge, null);
    const fallback = createRoutineDayService({ bridgeRoot: dirs.bridge, cacheRoot: dirs.cache, timeoutMs: 150, pollMs: 10 });
    const cached = await fallback.day(contextText);
    silent.stop();
    assert.equal(cached.source, "cache");
    assert.match(cached.warning, /Unity não respondeu/);
    assert.ok(cached.savedAtUtc);
    const other = JSON.stringify({ dayOfWeek: "sunday", weather: "clear", flags: [] });
    await assert.rejects(fallback.day(other), (error) => error.status === 503 && /Abra o Unity/.test(error.message));
    // O pedido expirado sai da ponte para o Unity não responder depois.
    await assert.rejects(readFile(join(dirs.bridge, "schedule-day-request.json"), "utf8"), { code: "ENOENT" });
  } finally {
    await rm(dirs.root, { recursive: true, force: true });
  }
});

test("Unity recusa o contexto: erro 422 com o diagnóstico do resolvedor", async () => {
  const dirs = await fixtureDirs();
  const unity = fakeUnity(dirs.bridge, () => ({ status: "refused", diagnostic: "Clima desconhecido para o resolvedor." }));
  try {
    const service = createRoutineDayService({ bridgeRoot: dirs.bridge, cacheRoot: dirs.cache, timeoutMs: 2000, pollMs: 10 });
    await assert.rejects(service.day(contextText), (error) => error.status === 422 && /Clima desconhecido/.test(error.message));
  } finally {
    unity.stop();
    await rm(dirs.root, { recursive: true, force: true });
  }
});

test("estado ao vivo: ausente ou com mais de 5 s é jogo parado; recente traz hora e NPCs", async () => {
  const dirs = await fixtureDirs();
  try {
    let clock = Date.parse("2026-12-01T12:00:00Z");
    const service = createRoutineDayService({ bridgeRoot: dirs.bridge, cacheRoot: dirs.cache, now: () => clock });
    assert.equal((await service.live()).state, "stopped");
    const live = { gameMinute: 562, dayOfWeek: "monday", updatedAtUtc: new Date(clock).toISOString(),
      npcs: [{ npcId: "world_ivo", entryId: "fish_morning", activityId: "studio_pescar_lancar", state: "running" }] };
    await writeFile(join(dirs.bridge, "schedule-live.json"), JSON.stringify(live));
    const running = await service.live();
    assert.equal(running.state, "running");
    assert.equal(running.gameMinute, 562);
    clock += 5_001;
    assert.equal((await service.live()).state, "stopped");
  } finally {
    await rm(dirs.root, { recursive: true, force: true });
  }
});
