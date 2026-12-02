import assert from "node:assert/strict";
import { test } from "node:test";
import { problemDay, realMondayDay, syntheticDay } from "./fixtures/routine/index.mjs";
import { actionPhases, blockAt, filterNpcs, layoutDay, liveMarkerPercent, liveNpcStatus, problemCountLabel, span, summarizeProblems } from "./routine-day-state.js";

const close = (actual, expected, message) => assert.ok(Math.abs(actual - expected) < 1e-9, `${message}: ${actual} != ${expected}`);

test("span converte minutos do dia em posição e largura na régua de 24 h", () => {
  const block = span(450, 660);
  close(block.left, 450 / 1440 * 100, "left");
  close(block.width, 210 / 1440 * 100, "width");
  assert.deepEqual(span(-5, 2000), { left: 0, width: 100 }, "fora do intervalo é cortado");
});

test("miniatura das fases: entrada e saída fixas, janela de 3 iterações para até a agenda", () => {
  const phases = actionPhases({ enterSeconds: 0.833, iterationSeconds: 2.0, exitSeconds: 0.867, repeat: "until_stop" });
  const total = 0.833 + 3 * 2.0 + 0.867;
  close(phases.enter, 0.833 / total, "entrada");
  close(phases.exit, 0.867 / total, "saída");
  assert.equal(phases.iterations.length, 3);
  close(phases.iterations.reduce((sum, value) => sum + value, phases.enter + phases.exit), 1, "soma das frações");
  const counted = actionPhases({ enterSeconds: 1, iterationSeconds: 1, exitSeconds: 1, repeat: 5 });
  assert.equal(counted.iterations.length, 5);
  assert.equal(actionPhases(null), null);
});

test("dados reais de segunda sem chuva: 3 NPCs, blocos proporcionais e nenhum problema", () => {
  const layout = layoutDay(realMondayDay());
  assert.equal(layout.npcs.length, 3);
  assert.equal(layout.summary.total, 0);
  assert.deepEqual(layout.problems, []);
  const ivo = layout.npcs.find((npc) => npc.npcId === "world_ivo");
  const fish = ivo.blocks.find((block) => block.id === "fish_morning");
  assert.equal(fish.kind, "studio");
  assert.equal(fish.phases.iterations.length, 3, "janela de 3 iterações");
  assert.equal(ivo.tracks, 1, "sem sobreposição, uma faixa");
  assert.equal(blockAt(ivo, 500).id, "fish_morning");
  assert.equal(blockAt(ivo, 0).activityId, "idle");
});

test("os 4 problemas de teste aparecem agrupados e marcados no bloco certo", () => {
  const layout = layoutDay(problemDay());
  const codes = layout.problems.map((problem) => problem.code).sort();
  assert.deepEqual(codes, ["overlap", "recipe_missing", "studio_action_missing", "target_unresolved"]);
  assert.equal(layout.summary.total, 4);
  assert.equal(problemCountLabel(layout.summary.total), "4 problemas");
  const ivo = layout.npcs.find((npc) => npc.npcId === "world_ivo");
  assert.equal(ivo.blocks.find((block) => block.id === "workshop_test").kind, "problem");
  assert.equal(ivo.blocks.find((block) => block.id === "fish_morning").kind, "problem", "ação ausente marca o bloco studio");
  assert.ok(ivo.tracks >= 2, "bloco sobreposto ganha faixa própria");
  assert.equal(summarizeProblems(layout.problems).byCode.find((item) => item.code === "overlap").label, "Sobreposição");
});

test("buraco no dia aparece como região na linha do NPC e conta como problema", () => {
  const day = realMondayDay();
  day.npcs[1].diagnostics.push({ code: "gap", start: 1140, end: 1200, message: "Sem atividade entre 19h e 20h." });
  const layout = layoutDay(day);
  const helena = layout.npcs.find((npc) => npc.npcId === "world_helena");
  assert.equal(helena.gaps.length, 1);
  assert.equal(layout.summary.byCode[0].code, "gap");
});

test("diagnósticos globais e o contexto do retrato entram no resumo", () => {
  const day = realMondayDay();
  day.diagnostics.push({ code: "loader", message: "Arquivo de override ignorado." });
  assert.equal(layoutDay(day).summary.total, 1);
});

test("30 NPCs de teste: layout em menos de 200 ms, sem travar", () => {
  const day = syntheticDay(30);
  const started = performance.now();
  const layout = layoutDay(day);
  const elapsed = performance.now() - started;
  assert.equal(layout.npcs.length, 30);
  assert.equal(layout.summary.total, 0);
  assert.ok(elapsed < 200, `layout levou ${elapsed.toFixed(1)} ms`);
});

test("filtro por nome ignora acento e maiúsculas", () => {
  const layout = layoutDay(realMondayDay());
  assert.deepEqual(filterNpcs(layout.npcs, "HELENA").map((npc) => npc.npcId), ["world_helena"]);
  assert.deepEqual(filterNpcs(layout.npcs, "ana").map((npc) => npc.npcId), ["world_luana"]);
  assert.equal(filterNpcs(layout.npcs, "").length, 3);
});

test("estado ao vivo: fora do Play Mode é 'jogo parado'; atividade diferente do plano aparece como divergente", () => {
  const layout = layoutDay(realMondayDay());
  const ivo = layout.npcs.find((npc) => npc.npcId === "world_ivo");
  assert.equal(liveNpcStatus(ivo, { state: "stopped" }).label, "jogo parado");
  const live = { state: "running", gameMinute: 562, npcs: [{ npcId: "world_ivo", entryId: "square_sit", activityId: "sit", state: "running" }] };
  const status = liveNpcStatus(ivo, live);
  assert.equal(status.state, "divergent", "o plano às 562 é fish_morning");
  assert.equal(liveNpcStatus(ivo, { ...live, npcs: [{ npcId: "world_ivo", entryId: "fish_morning", state: "failed" }] }).state, "failed");
  assert.equal(liveMarkerPercent(live), 562 / 1440 * 100);
  assert.equal(liveMarkerPercent({ state: "stopped" }), null);
});
