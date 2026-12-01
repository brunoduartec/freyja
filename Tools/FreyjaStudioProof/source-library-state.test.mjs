import test from "node:test";
import assert from "node:assert/strict";
import { animationsForProfile, buildPreparationRequest, folderRowState, sourceCharacterProfiles } from "./source-library-state.js";

const maria = { guid: "a1a1a1a1a1a1a1a1a1a1a1a1a1a1a1a1", localFileId: "100" };
const ivo = { guid: "b2b2b2b2b2b2b2b2b2b2b2b2b2b2b2b2", localFileId: "200" };
const rigMaria = "a".repeat(64);
const rigIvo = "b".repeat(64);

const items = [
  { id: "a1a1a1a1a1a1a1a1a1a1a1a1a1a1a1a1:100", type: "model", status: "ready", name: "Maria",
    character: maria, characterName: "Maria", characterPath: "Assets/Chars/Maria.prefab", rigSignature: rigMaria },
  { id: "c3c3c3c3c3c3c3c3c3c3c3c3c3c3c3c3:1", type: "model", status: "not-prepared", name: "Joao", path: "Assets/Chars/Joao.prefab" },
  { id: "d4:1", type: "animation", status: "ready", name: "Wave", character: maria, characterName: "Maria", rigSignature: rigMaria },
  { id: "e5:1", type: "animation", status: "ready", name: "Sit", character: ivo, characterName: "Ivo", characterPath: "Assets/Ivo.prefab", rigSignature: rigIvo },
  { id: "f6:1", type: "animation", status: "not-prepared", name: "Run" },
];

test("modelo preparado vira perfil sem animação e não duplica quando animações o referenciam", () => {
  const onlyModel = sourceCharacterProfiles(items.filter(item => item.type === "model"));
  assert.equal(onlyModel.length, 1);
  assert.equal(onlyModel[0].name, "Maria");
  assert.equal(onlyModel[0].source, "model");
  assert.equal(onlyModel[0].characterIdentity, `${maria.guid}:${maria.localFileId}`);

  const all = sourceCharacterProfiles(items);
  assert.deepEqual(all.map(profile => [profile.name, profile.source]), [["Ivo", "animation"], ["Maria", "model"]]);
});

test("amostra ativa continua como fallback quando não há modelos", () => {
  const profiles = sourceCharacterProfiles([], { name: "Ivo", sourceAsset: ivo, rigSignature: rigIvo });
  assert.equal(profiles.length, 1);
  assert.equal(profiles[0].source, "sample");
  assert.equal(profiles[0].path, "Perfil da amostra ativa");
});

test("animações são filtradas pelo modelo e as de outro modelo são contadas à parte", () => {
  const [ivoProfile, mariaProfile] = sourceCharacterProfiles(items);
  const forMaria = animationsForProfile(items, mariaProfile);
  assert.deepEqual(forMaria.compatible.map(item => item.name), ["Wave"]);
  assert.deepEqual(forMaria.otherModel.map(item => item.name), ["Sit"]);
  assert.deepEqual(animationsForProfile(items, ivoProfile).compatible.map(item => item.name), ["Sit"]);
  assert.equal(animationsForProfile(items, null).compatible.length, 0);
});

test("estado da linha de pasta distingue não selecionada, vazia, com itens e inválida", () => {
  assert.equal(folderRowState("models", { path: "" }, items).state, "unselected");
  assert.equal(folderRowState("animationOutput", {}, items).text, "Escolha onde gravar o catálogo preparado.");
  assert.deepEqual(folderRowState("models", { path: "Assets/Chars" }, items),
    { state: "selected-with-items", count: 2, text: "2 encontrados · 1 pronto" });
  assert.equal(folderRowState("props", { path: "Assets/Props", diagnostic: "Nenhum recurso encontrado nesta pasta." }, items).state, "selected-empty");
  const invalid = folderRowState("models", { path: "Assets", diagnostic: "A raiz Assets é ampla demais para modelos; selecione uma pasta dedicada." }, items);
  assert.equal(invalid.state, "invalid");
  assert.match(invalid.text, /ampla demais/);
  assert.equal(folderRowState("propOutput", { path: "Assets/Out" }, items).state, "selected");
  assert.equal(folderRowState("props", { path: "Assets", diagnostic: "" }, items).state, "invalid", "raiz ampla sem diagnóstico antigo");
});

test("pedido de preparação envia o modelo somente quando há animações", () => {
  const [, mariaProfile] = sourceCharacterProfiles(items);
  assert.deepEqual(buildPreparationRequest([items[1]], null), { items: [{ id: items[1].id, type: "model" }] });
  assert.throws(() => buildPreparationRequest([items[4]], null), /modelo do personagem/);
  assert.deepEqual(buildPreparationRequest([items[4], items[1]], mariaProfile), {
    items: [{ id: items[4].id, type: "animation" }, { id: items[1].id, type: "model" }],
    characterId: `${maria.guid}:${maria.localFileId}`,
  });
});
