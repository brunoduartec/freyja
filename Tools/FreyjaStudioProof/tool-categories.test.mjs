import assert from "node:assert/strict";
import { mkdtemp, readFile, readdir, rm } from "node:fs/promises";
import { tmpdir } from "node:os";
import { join } from "node:path";
import test from "node:test";
import { categoryFromFit, composeFit, objectFromFit } from "./category-fit.js";
import { CategoryStore } from "./tool-categories.mjs";
import { TemplateStore, toolLibrary } from "./tool-templates.mjs";

const ivo = { guid: "1c7454b1464f64940a8585f7c956067e", localFileId: "2265145618601765656" };
const bones = [{ semanticId: "RightHand", nodePath: "Ivo/Hand.R" }, { semanticId: "LeftHand", nodePath: "Ivo/Hand.L" }];
const animation = { type: "animation", status: "ready", id: "b".repeat(32) + ":7400000", guid: "b".repeat(32), localFileId: "7400000",
  name: "PickUp_Table", path: "Assets/_Project/Art/Animations/Tools/PickUp_Table.anim", previewPath: "a.glb", durationSeconds: 0.8, character: ivo, bones };
const prop = (letter, name) => ({ type: "prop", status: "ready", id: letter.repeat(32) + ":100", guid: letter.repeat(32), localFileId: "100",
  name, path: `Assets/_Project/Art/Props/Tools/${name}.prefab`, previewPath: "p.glb", preparedDimensionsMeters: [0.15, 0.14, 0.2] });
const library = toolLibrary({ referenceCharacterHeightMeters: 1.77, items: [
  { type: "model", status: "ready", id: `${ivo.guid}:${ivo.localFileId}`, ...ivo, name: "IvoBatista", previewPath: "m.glb",
    path: "Assets/_Project/Art/Characters/Residents/Moradores060/IvoBatista/IvoBatista.prefab" },
  animation, prop("e", "Balde"), prop("f", "Cesto"), prop("9", "Teste")] });
const object = (letter, label, extra = {}) => ({ propId: letter.repeat(32) + ":100", label, point: [0, 0.2, 0.1], rotation: [0, 0, 0, 1], scale: 1, ...extra });
const category = () => ({ name: "Alça", hand: "LeftHand", position: [0.02, 0.3, 0.01], rotation: [0.3, 0.1, 0.2, Math.sqrt(0.86)],
  templates: [{ key: "pegar", label: "Pegar", animationId: animation.id }],
  objects: [object("e", "Balde", { rotation: [0.7071068, 0, 0, 0.7071068], scale: 1.5 }), object("f", "Cesto")] });
const close = (actual, expected, tolerance = 1e-5) => actual.forEach((value, i) => assert.ok(Math.abs(value - expected[i]) < tolerance, `${actual} != ${expected}`));

test("compor e decompor voltam ao mesmo valor", () => {
  const c = category(), o = c.objects[0];
  const fit = composeFit(c, o);
  close(categoryFromFit(fit, o).position, c.position);
  close(categoryFromFit(fit, o).rotation, c.rotation);
  close(objectFromFit(fit, c).point, o.point);
  close(objectFromFit(fit, c).rotation, o.rotation);
});

test("categoria: propaga (R1), isola o objeto (R2), aceita objeto novo (R3) e poupa os feitos à mão (R5)", async (t) => {
  const root = await mkdtemp(join(tmpdir(), "categoria-"));
  t.after(() => rm(root, { recursive: true, force: true }));
  const templates = new TemplateStore(root), store = new CategoryStore(templates);
  await templates.save({ name: "Feito à mão", animationId: animation.id, propId: library.props[0].id, hand: "LeftHand",
    localPosition: [0, 0, 0], localRotation: [0, 0, 0, 1], localScale: [1, 1, 1] }, library);
  const read = async (name) => JSON.parse(await readFile(join(root, name), "utf8"));
  const manual = await readFile(join(root, "Feito_a_mao.tooluse"), "utf8");

  const first = await store.save("alca", category(), library);
  assert.deepEqual(first.generated.sort(), ["Alca_Pegar_Balde.tooluse", "Alca_Pegar_Cesto.tooluse"]);
  const bucket = await read("Alca_Pegar_Balde.tooluse"), basket = await read("Alca_Pegar_Cesto.tooluse");

  await assert.rejects(store.save("alca", category(), library), { status: 409 });
  const moved = category(); moved.position = [0.1, 0.3, 0.01];
  const second = await store.save("alca", moved, library, { ifMatch: first.etag });
  assert.notDeepEqual((await read("Alca_Pegar_Balde.tooluse")).localPosition, bucket.localPosition);
  assert.notDeepEqual((await read("Alca_Pegar_Cesto.tooluse")).localPosition, basket.localPosition);
  assert.equal((await read("Alca_Pegar_Balde.tooluse")).id, bucket.id);

  const before = await read("Alca_Pegar_Balde.tooluse");
  moved.objects[1].point = [0, 0.4, 0];
  moved.objects.push(object("9", "Teste"));
  const third = await store.save("alca", moved, library, { ifMatch: second.etag });
  assert.deepEqual(await read("Alca_Pegar_Balde.tooluse"), before);
  assert.ok(third.generated.includes("Alca_Pegar_Teste.tooluse"));

  moved.objects.pop();
  moved.objects[0].scale = 40;
  await assert.rejects(store.save("alca", moved, library, { ifMatch: third.etag }), { field: "localScale" });
  assert.ok((await readdir(root)).includes("Alca_Pegar_Teste.tooluse"), "falha não muda o disco");
  moved.objects[0].scale = 1.5;
  await store.save("alca", moved, library, { ifMatch: third.etag });
  assert.ok(!(await readdir(root)).includes("Alca_Pegar_Teste.tooluse"));
  assert.equal(await readFile(join(root, "Feito_a_mao.tooluse"), "utf8"), manual);

  const { etag } = await templates.read("Alca_Pegar_Balde.tooluse");
  await assert.rejects(templates.save({}, library, { file: "Alca_Pegar_Balde.tooluse", ifMatch: etag }), { status: 409 });
});
