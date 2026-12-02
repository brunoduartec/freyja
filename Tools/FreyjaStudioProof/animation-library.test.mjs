// toolLibrary com metadados de pacote e estado (spec 130, T008). Catálogo antigo continua igual.
import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { test } from "node:test";
import { toolLibrary } from "./tool-templates.mjs";

const here = dirname(fileURLToPath(import.meta.url));
const fixture = JSON.parse(await readFile(join(here, "fixtures/animations/source-catalog.json"), "utf8"));

test("toolLibrary do catálogo novo: usáveis são os prontos do personagem; catalog traz os 150 clipes com estado", () => {
  const library = toolLibrary(fixture);
  assert.equal(library.catalog.length, 150);
  assert.equal(library.animations.length, 44, "44 clipes prontos (40 de Basic Motions + 4 de Tools)");
  assert.ok(library.animations.every((clip) => clip.package && clip.displayName), "clipe usável traz pacote e nome de exibição");
  const states = library.catalog.reduce((counts, clip) => ({ ...counts, [clip.state]: (counts[clip.state] ?? 0) + 1 }), {});
  assert.deepEqual(states, { ready: 44, "not-prepared": 97, incompatible: 6, ignored: 3 });
  const incompatible = library.catalog.find((clip) => clip.state === "incompatible");
  assert.match(incompatible.diagnostic, /\S/, "incompatível traz o motivo");
  const fishing = library.catalog.find((clip) => clip.package.includes("Fishing"));
  assert.equal(fishing.group, "Work/Fishing");
  assert.equal(fishing.displayName, "Fishing 01 · Begin", "nome de exibição vem do catálogo");
  assert.equal(library.catalog.some((clip) => clip.bones), false, "a lista do seletor não carrega ossos");
});

test("usáveis não duplicam os clipes do seletor e não dependem de pasta fixa", () => {
  const library = toolLibrary(fixture);
  const usable = new Set(library.animations.map((clip) => clip.id));
  assert.equal(library.catalog.filter((clip) => usable.has(clip.id)).length, library.animations.length);
  assert.ok(library.animations.some((clip) => clip.package === "Kevin Iglesias · Basic Motions"), "clipe de pacote entra fora da pasta Tools");
});

test("catálogo antigo (sem package/state): usáveis seguem a pasta de Tools, como antes", () => {
  const legacy = structuredClone(fixture);
  legacy.items = legacy.items.map(({ package: _p, group: _g, displayName: _d, state: _s, diagnostic: _x, ...rest }) => rest);
  const library = toolLibrary(legacy);
  const toolsNames = fixture.items.filter((item) => item.type === "animation" && item.package === "Projeto · Tools" && item.state === "ready")
    .map((item) => item.name).sort();
  assert.equal(library.animations.length, 4, "só os 4 clipes da pasta Tools");
  assert.deepEqual(library.animations.map((clip) => clip.name).sort(), toolsNames);
  assert.ok(library.catalog.every((clip) => ["ready", "not-prepared"].includes(clip.state)), "estado derivado do status");
  assert.ok(library.catalog.every((clip) => clip.package === ""), "sem pacote no catálogo antigo fica vazio");
});

test("sem personagem pronto, a regra de rig não restringe (igual ao comportamento anterior) e o catálogo continua completo", () => {
  const noCharacter = structuredClone(fixture);
  noCharacter.items = noCharacter.items.filter((item) => item.type !== "model");
  const library = toolLibrary(noCharacter);
  assert.equal(library.character, null);
  assert.equal(library.animations.length, 44);
  assert.equal(library.catalog.length, 150);
});
