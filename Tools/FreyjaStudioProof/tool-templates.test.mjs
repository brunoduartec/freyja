import assert from "node:assert/strict";
import { mkdtemp, readFile, readdir, rm } from "node:fs/promises";
import { tmpdir } from "node:os";
import { join } from "node:path";
import test from "node:test";
import { TemplateStore, buildTemplate, templateFileName, toolLibrary } from "./tool-templates.mjs";
import { canSave, emptyDraft, isDirty, savePayload } from "./tool-template-state.js";

const ivo = { guid: "1c7454b1464f64940a8585f7c956067e", localFileId: "2265145618601765656" };
const bones = [{ semanticId: "RightHand", nodePath: "Ivo/Hand.R" }, { semanticId: "LeftHand", nodePath: "Ivo/Hand.L" }];
const catalog = {
  generationId: "a".repeat(32),
  items: [
    { type: "model", status: "ready", id: `${ivo.guid}:${ivo.localFileId}`, ...ivo, name: "IvoBatista", previewPath: "m.glb",
      path: "Assets/_Project/Art/Characters/Residents/Moradores060/IvoBatista/IvoBatista.prefab" },
    { type: "animation", status: "ready", id: "b".repeat(32) + ":7400000", guid: "b".repeat(32), localFileId: "7400000",
      name: "PickUp_Table", path: "Assets/_Project/Art/Animations/Tools/PickUp_Table.anim", previewPath: "a.glb",
      exportedName: "PickUp_Table", durationSeconds: 0.8, character: ivo, bones },
    { type: "animation", status: "ready", id: "c".repeat(32) + ":7400000", guid: "c".repeat(32), localFileId: "7400000",
      name: "Other", path: "Assets/_Project/Art/Animations/Tools/Other.anim", previewPath: "o.glb",
      character: { guid: "d".repeat(32), localFileId: "1" }, bones },
    { type: "prop", status: "ready", id: "e".repeat(32) + ":100", guid: "e".repeat(32), localFileId: "100",
      name: "WaterBucket", path: "Assets/_Project/Art/Props/Tools/WaterBucket.prefab", previewPath: "p.glb", preparedScaleFactor: 1.5 },
    { type: "prop", status: "ready", id: "f".repeat(32) + ":100", guid: "f".repeat(32), localFileId: "100",
      name: "Outside", path: "Assets/_Project/Art/Props/Gameplay/Outside.prefab", previewPath: "x.glb" },
    { type: "prop", status: "not-prepared", id: "9".repeat(32) + ":100", guid: "9".repeat(32), localFileId: "100",
      name: "Rod", path: "Assets/_Project/Art/Props/Tools/Rod.prefab" },
  ],
};

test("biblioteca mostra só Ivo e as pastas fixas", () => {
  const library = toolLibrary(catalog);
  assert.equal(library.character.name, "IvoBatista");
  assert.deepEqual(library.animations.map((item) => item.name), ["PickUp_Table"]);
  assert.deepEqual(library.props.map((item) => item.name), ["WaterBucket"]);
  assert.deepEqual(library.pending.map((item) => item.name), ["Rod"]);
});

test("nome de arquivo sem acentos e estável", () => {
  assert.equal(templateFileName("Carregar balde (água)"), "Carregar_balde_agua.tooluse");
  assert.throws(() => templateFileName("   "), /nome/);
});

test("template guarda referências Unity, mão e quaternion normalizado", () => {
  const library = toolLibrary(catalog);
  const draft = { ...emptyDraft(library), name: "Balde", localRotation: [0, 0, 0, 2], localScale: [2, 2, 2] };
  const document = buildTemplate(savePayload(draft), library);
  assert.equal(document.kind, "freyja.tooluse");
  assert.equal(document.animation.localFileId, "7400000");
  assert.equal(document.prop.preparedScaleFactor, 1.5);
  assert.equal(document.hand, "RightHand");
  assert.deepEqual(document.localRotation, [0, 0, 0, 1]);
  assert.throws(() => buildTemplate({ ...savePayload(draft), propId: "f".repeat(32) + ":100" }, library), /prop/);
  assert.throws(() => buildTemplate({ ...savePayload(draft), localScale: [0, 1, 1] }, library), /positivo/);
});

test("salvar, reabrir e regravar com ETag", async () => {
  const root = await mkdtemp(join(tmpdir(), "tooluse-"));
  try {
    const store = new TemplateStore(root);
    const library = toolLibrary(catalog);
    const draft = { ...emptyDraft(library), name: "Pegar balde", localPosition: [0.01, 0.02, 0.03] };
    const created = await store.save(savePayload(draft), library);
    assert.equal(created.file, "Pegar_balde.tooluse");
    await assert.rejects(store.save(savePayload(draft), library), /Já existe/);
    const reopened = await store.read(created.file);
    assert.deepEqual(reopened.document.localPosition, [0.01, 0.02, 0.03]);
    assert.equal(reopened.document.animationId, library.animations[0].id);
    const updated = await store.save({ ...savePayload(draft), hand: "LeftHand" }, library, { file: created.file, ifMatch: reopened.etag });
    assert.equal(updated.document.id, created.document.id);
    assert.notEqual(updated.document.revision, created.document.revision);
    await assert.rejects(store.save(savePayload(draft), library, { file: created.file, ifMatch: reopened.etag }), /mudou/);
    assert.deepEqual((await store.list()).map((item) => item.hand), ["LeftHand"]);
    assert.deepEqual(await readdir(root), ["Pegar_balde.tooluse"]);
    assert.match(await readFile(join(root, created.file), "utf8"), /"kind": "freyja.tooluse"/);
    await assert.rejects(store.read("../escape.tooluse"), /inválido/);
  } finally {
    await rm(root, { recursive: true, force: true });
  }
});

test("estado da tela detecta alteração e bloqueia salvar sem nome", () => {
  const library = toolLibrary(catalog);
  const draft = emptyDraft(library);
  assert.equal(canSave(draft, library), "Dê um nome ao template.");
  draft.name = "X";
  assert.equal(canSave(draft, library), "");
  const saved = structuredClone(draft);
  assert.equal(isDirty(draft, saved), false);
  draft.localScale = [1.2, 1.2, 1.2];
  assert.equal(isDirty(draft, saved), true);
});

test("template em metros converte para o osso com escala 100 e volta", async () => {
  const { templateToBoneLocal, boneLocalToTemplate } = await import("./tool-template-state.js");
  const template = { localPosition: [0.05, -0.02, 0.1], localRotation: [0, 0, 0, 1], localScale: [1, 1, 1] };
  const bone = templateToBoneLocal(template, 100);
  assert.deepEqual(bone.localScale, [0.01, 0.01, 0.01]);
  assert.deepEqual(bone.localPosition, [0.0005, -0.0002, 0.001]);
  assert.deepEqual(boneLocalToTemplate(bone, 100).localScale, [1, 1, 1]);
});
