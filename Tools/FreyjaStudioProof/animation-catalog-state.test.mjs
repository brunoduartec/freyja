import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { test } from "node:test";
import {
  cleanDisplayName, countStates, filter, filterOptions, foldText, groupBy, normalize, search, stateOf, windowOf, withPinned,
} from "./animation-catalog-state.js";

const here = dirname(fileURLToPath(import.meta.url));
const fixture = JSON.parse(await readFile(join(here, "fixtures/animations/source-catalog.json"), "utf8"));
const animations = () => normalize(fixture.items);

const item = (patch) => ({
  type: "animation", id: "a".repeat(32) + ":" + (patch.localFileId ?? "1"), guid: "a".repeat(32), localFileId: "1",
  name: "Clip", path: "Assets/X/Clip.anim", status: "ready", durationSeconds: 1, loop: false, package: "Pacote", group: "", ...patch,
});

test("fixture tem 150 clipes com os estados e pacotes do pedido", () => {
  const list = animations();
  assert.equal(list.length, 150);
  assert.equal(countStates(list).ready, 44);
  assert.equal(countStates(list).incompatible, 6);
  assert.equal(countStates(list).ignored, 3);
  assert.deepEqual(filterOptions(list).packages.sort(), [
    "Kevin Iglesias · Basic Motions", "Kevin Iglesias · Human Animations · Fishing", "Projeto · Tools",
  ].sort());
});

test("foldText remove acentos e caixa", () => {
  assert.equal(foldText("Caminhada Áspera"), "caminhada aspera");
  assert.equal(foldText(null), "");
});

test("cleanDisplayName converte os nomes de importação", () => {
  assert.equal(cleanDisplayName("HumanF@Fishing01 - Begin"), "Fishing 01 · Begin");
  assert.equal(cleanDisplayName("Human@Idle01-Idle02"), "Idle 01 · Idle 02");
  assert.equal(cleanDisplayName("Interact"), "Interact");
  assert.equal(cleanDisplayName(""), "");
});

test("stateOf usa o campo state e cai para status em catálogos antigos", () => {
  assert.equal(stateOf({ state: "incompatible", status: "ready" }), "incompatible");
  assert.equal(stateOf({ status: "ready" }), "ready");
  assert.equal(stateOf({ status: "failed" }), "not-prepared");
});

test("normalize remove duplicatas por id, ignora outros tipos e ordena de forma estável", () => {
  const list = normalize([
    item({ id: "b".repeat(32) + ":2", name: "Zeta", package: "P2", group: "G", displayName: "Zeta" }),
    item({ id: "b".repeat(32) + ":2", name: "Duplicado", package: "P2", group: "G" }),
    { type: "model", id: "c".repeat(32) + ":3", name: "Modelo" },
    item({ id: "b".repeat(32) + ":1", name: "Alfa", package: "P1", group: "", displayName: "Alfa" }),
    item({ id: "b".repeat(32) + ":0", name: "Alfa", package: "P1", group: "", displayName: "Alfa" }),
  ]);
  assert.deepEqual(list.map((entry) => entry.id.slice(-2)), [":0", ":1", ":2"]);
  assert.equal(list[2].name, "Zeta");
});

test("normalize aceita catálogo antigo sem os campos novos", () => {
  const [entry] = normalize([item({ name: "HumanF@Fishing01 - Begin", status: "not-prepared", package: undefined, group: undefined, displayName: undefined })]);
  assert.equal(entry.state, "not-prepared");
  assert.equal(entry.package, "Sem pacote");
  assert.equal(entry.displayName, "Fishing 01 · Begin");
});

test("busca sem acento por nome, nome de exibição, pacote e grupo", () => {
  const list = animations();
  const fishing = search(list, "pesca");
  assert.equal(fishing.length, 0, "a fixture usa 'Fishing' em inglês");
  assert.ok(search(list, "fishing").length >= 9);
  const fishing01 = search(list, "FISHING 01").map((entry) => entry.displayName);
  assert.ok(["Fishing 01 · Begin", "Fishing 01 · Loop", "Fishing 01 · Stop"].every((name) => fishing01.includes(name)));
  assert.equal(search(list, "basic motions").length, 128 + 3);
  assert.equal(search(list, "Work/Fishing").length, 9);
  assert.equal(search(list, "Idle 01 Basic").length > 0, true);
  assert.equal(search(list, "   ").length, 150);
  assert.equal(search(list, "xyzinexistente").length, 0);
  const accented = [item({ id: "d".repeat(32) + ":1", name: "Acenado", displayName: "Caminhada Áspera", package: "Pacote" })];
  assert.equal(search(normalize(accented), "caminhada aspera").length, 1);
});

test("filtros por grupo, estado, loop, duração e compatibilidade", () => {
  const list = animations();
  assert.ok(filter(list, { group: "Idle" }).every((entry) => entry.group === "Idle"));
  assert.equal(filter(list, { group: "Work/Fishing" }).length, 9);
  assert.equal(filter(list, { group: "Work" }).length, 27, "Work (Basic Motions) + Work/Fishing entram pelo prefixo");
  assert.equal(filter(list, { state: "ready" }).length, 44);
  assert.equal(filter(list, { state: ["ready", "incompatible"] }).length, 50);
  assert.ok(filter(list, { loop: "loop" }).every((entry) => entry.loop));
  assert.ok(filter(list, { loop: "once" }).every((entry) => !entry.loop));
  assert.ok(filter(list, { minDuration: 2, maxDuration: 3 }).every((entry) => entry.durationSeconds >= 2 && entry.durationSeconds <= 3));
  const compatible = filter(list, { compatibleOnly: true });
  assert.equal(compatible.length, 150 - 6 - 3);
  assert.ok(compatible.every((entry) => entry.state !== "incompatible" && entry.state !== "ignored"));
});

test("agrupamento pacote → grupo preserva a ordem e conta os itens", () => {
  const groups = groupBy(animations());
  assert.deepEqual(groups.map((entry) => entry.package), [
    "Kevin Iglesias · Basic Motions", "Kevin Iglesias · Human Animations · Fishing", "Projeto · Tools",
  ]);
  assert.equal(groups.reduce((total, entry) => total + entry.count, 0), 150);
  const basic = groups[0];
  assert.deepEqual(basic.groups.map((entry) => entry.group), ["Fall", "Hands", "Idle", "Ignorados", "Locomotion", "ObjectGrip", "Sit", "Work"]);
});

test("janela limita o número de itens e informa a posição", () => {
  const list = animations();
  const first = windowOf(list, 0, 50);
  assert.equal(first.items.length, 50);
  assert.equal(first.total, 150);
  assert.equal(first.hasPrevious, false);
  assert.equal(first.hasMore, true);
  const last = windowOf(list, 140, 50);
  assert.equal(last.items.length, 10);
  assert.equal(last.hasMore, false);
  assert.equal(windowOf(list, 9999, 50).items.length, 0);
});

test("item selecionado fora do filtro fica pinado no topo", () => {
  const list = animations();
  const selected = list.find((entry) => entry.state === "incompatible");
  const filtered = filter(list, { state: "ready" });
  const shown = withPinned(filtered, list, selected.id);
  assert.equal(shown[0].item.id, selected.id);
  assert.equal(shown[0].pinned, true);
  assert.equal(shown.filter((entry) => entry.pinned).length, 1);
  const inside = withPinned(filtered, list, filtered[0].id);
  assert.equal(inside.some((entry) => entry.pinned), false);
  assert.equal(withPinned(filtered, list, "").length, filtered.length);
});

test("150 itens: busca e filtros respondem em menos de 100 ms", () => {
  const list = animations();
  const started = performance.now();
  for (const query of ["fishing", "idle", "basic", "xyz", "ready"]) {
    const found = search(list, query);
    filter(found, { state: "ready", compatibleOnly: true });
    groupBy(found);
  }
  const elapsed = performance.now() - started;
  assert.ok(elapsed < 100, `levou ${elapsed.toFixed(1)} ms`);
});

test("aviso de altura de raiz (spec 150) passa do catálogo sem mudar estado nem seleção", () => {
  const [warned, ok] = normalize([
    item({ id: "b".repeat(32) + ":10", name: "Death01", status: "ready", state: "ready", heightClass: "perde-altura", heightWarning: "perde ~81 cm de altura; o personagem pula nos cortes" }),
    item({ id: "b".repeat(32) + ":11", name: "Idle_Loop", status: "ready", state: "ready" }),
  ]);
  assert.equal(warned.warning, "perde ~81 cm de altura; o personagem pula nos cortes");
  assert.equal(warned.heightClass, "perde-altura");
  assert.equal(warned.state, "ready");
  assert.equal(ok.warning, "");
  assert.equal(ok.heightClass, "");
  assert.equal(ok.state, "ready");
});

test("catálogo antigo, sem os campos de altura, continua válido", () => {
  const [legacy] = normalize([item({ id: "c".repeat(32) + ":1", name: "Clip", status: "ready" })]);
  assert.equal(legacy.warning, "");
  assert.equal(legacy.heightClass, "");
});
