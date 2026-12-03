// Malha do objeto interativo (spec 133, T005b): leitura do campo opcional visual, URL servível e publicação no servidor.
import { test } from "node:test";
import assert from "node:assert/strict";
import { publishedVisualOf, visualOf, visualUrlOf } from "./interaction-visual.js";

const visualRecord = (visual) => ({ prefabGuid: "a".repeat(32), fileId: "100100000", displayPath: "Banco", status: "ok", slots: [], visual });
const OK_VISUAL = { glb: "interaction/banco-leste.glb", localPosition: [0.5, 0, 0], localRotation: [0, 0, 0, 1] };

test("sem visual no catálogo: status absent com motivo (só bounds)", () => {
  const result = visualOf(visualRecord(undefined));
  assert.equal(result.status, "absent");
  assert.match(result.reason, /só bounds/);
});

test("visual válido sai no referencial Three.js (posição com X espelhado, quaternion como no interaction-frame)", () => {
  const result = visualOf(visualRecord({ ...OK_VISUAL, localPosition: [0.5, 0.2, -1], localRotation: [0, 0.7071068, 0, 0.7071068] }));
  assert.equal(result.status, "ok");
  assert.equal(result.glb, OK_VISUAL.glb);
  assert.deepEqual(result.position, [-0.5, 0.2, -1]);
  assert.deepEqual(result.rotation, [0, -0.7071068, 0, 0.7071068]);
});

test("caminho do GLB inseguro ou fora da raiz de previews é recusado", () => {
  for (const glb of ["/abs/banco.glb", "../fora.glb", "a/../../b.glb", "banco.gltf", "a b.glb", 42]) {
    assert.equal(visualOf(visualRecord({ ...OK_VISUAL, glb })).status, "invalid", String(glb));
  }
});

test("glb vazio (string nula do JsonUtility) conta como visual ausente", () => {
  assert.equal(visualOf(visualRecord({ ...OK_VISUAL, glb: "" })).status, "absent");
});

test("transform local inválido (dimensão errada ou valor não finito) é recusado", () => {
  assert.equal(visualOf(visualRecord({ ...OK_VISUAL, localPosition: [0, 0] })).status, "invalid");
  assert.equal(visualOf(visualRecord({ ...OK_VISUAL, localRotation: [0, 0, 0, NaN] })).status, "invalid");
});

test("URL servível: um segmento codificado por barra, na rota /api/preview/", () => {
  assert.equal(visualUrlOf("interaction/banco leste.glb"), "/api/preview/interaction/banco%20leste.glb");
});

test("publicação: só o visual declarado no catálogo válido é servido (caminho desconhecido não)", () => {
  const objects = [visualRecord(OK_VISUAL), visualRecord(undefined)];
  assert.equal(publishedVisualOf(objects, OK_VISUAL.glb), objects[0]);
  assert.equal(publishedVisualOf(objects, "interaction/outro.glb"), null);
  assert.equal(publishedVisualOf(objects, "../segredo.glb"), null);
  assert.equal(publishedVisualOf(undefined, OK_VISUAL.glb), null);
});

test("publicação: visual declarado mas inválido não é servido", () => {
  const objects = [visualRecord({ ...OK_VISUAL, localPosition: [1] })];
  assert.equal(publishedVisualOf(objects, OK_VISUAL.glb), null);
});
