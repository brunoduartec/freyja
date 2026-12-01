import assert from "node:assert/strict";
import test from "node:test";
import { boneLocalToTemplate, draftFromTemplate, emptyDraft, isDirty, savePayload, templateToBoneLocal } from "./tool-template-state.js";

const document = {
  id: "11111111-2222-4333-8444-555555555555",
  name: "Balde",
  animationId: "a".repeat(32) + ":1",
  propId: "b".repeat(32) + ":2",
  hand: "RightHand",
  localPosition: [0.01, 0.02, 0.03],
  localRotation: [0, 0, 0, 1],
  localScale: [1.2, 1.2, 1.2],
  localPivot: [0.05, -0.1, 0.2],
};

test("pivô sobrevive a draftFromTemplate e savePayload", () => {
  const draft = draftFromTemplate("Balde.tooluse", '"etag"', document);
  assert.deepEqual(draft.localPivot, [0.05, -0.1, 0.2]);
  assert.deepEqual(savePayload(draft).localPivot, [0.05, -0.1, 0.2]);
});

test("pivô padrão é zero e entra no payload", () => {
  const draft = emptyDraft({ animations: [], props: [] });
  assert.deepEqual(draft.localPivot, [0, 0, 0]);
  assert.deepEqual(savePayload({ ...draft, name: "X" }).localPivot, [0, 0, 0]);
});

test("documento sem localPivot lê como zeros", () => {
  const { localPivot, ...legacy } = document;
  const draft = draftFromTemplate("Balde.tooluse", '"etag"', legacy);
  assert.deepEqual(draft.localPivot, [0, 0, 0]);
});

test("conversões de hand space não alteram o pivô", () => {
  const transform = { localPosition: [0.5, 0, 0], localRotation: [0, 0, 0, 1], localScale: [1, 1, 1], localPivot: [0.05, -0.1, 0.2] };
  const bone = templateToBoneLocal(transform, 100);
  assert.deepEqual(bone.localPivot, [0.05, -0.1, 0.2]);
  assert.deepEqual(boneLocalToTemplate(bone, 100).localPivot, [0.05, -0.1, 0.2]);
  assert.deepEqual(bone.localPosition, [0.005, 0, 0]);
});

test("isDirty detecta pivô sem template salvo e com template salvo", () => {
  const library = { animations: [{ id: "a", bones: [{ semanticId: "RightHand" }] }], props: [{ id: "p" }] };
  const draft = { ...emptyDraft(library), name: "" };
  assert.equal(isDirty(draft, null), false);
  draft.localPivot = [0, 0, 0.01];
  assert.equal(isDirty(draft, null), true);
  const saved = structuredClone(draft);
  saved.localPivot = [0, 0, 0];
  assert.equal(isDirty(draft, saved), true);
  assert.equal(isDirty(draft, structuredClone(draft)), false);
});
