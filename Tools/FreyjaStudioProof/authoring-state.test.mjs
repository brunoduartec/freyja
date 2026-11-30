import test from "node:test";
import assert from "node:assert/strict";
import { AuthoringValidationError, createAuthoringState, validateTransform } from "./authoring-state.js";

const documentFixture = () => ({
  schemaVersion: 1,
  id: "attachment-stable-id",
  revision: "revision-7",
  generationId: "generation-a",
  character: { guid: "character-guid", localFileId: "2265145618601765656" },
  clip: { guid: "clip-guid", localFileId: "2857599376137209812", id: "clip-id" },
  prop: { guid: "prop-guid", localFileId: "9157383773947639731", id: "bucket" },
  bone: { semanticId: "RightHand", nodePath: "Ivo/Rig/RightHand" },
  baselineTransform: {
    localPosition: [0.0000123456, -0.0007, 0],
    localRotation: [-0.7071067690849304, 0, 0, 0.7071067690849304],
    localScale: [0.009999999776482582, 0.009999999776482582, 0.009999999776482582],
  },
  localPosition: [0.0000123456, -0.0007, 0],
  localRotation: [-0.7071067811865475, 0, 0, 0.7071067811865476],
  localScale: [0.015, 0.015, 0.015],
});

const transformOf = (document) => ({
  localPosition: document.localPosition,
  localRotation: document.localRotation,
  localScale: document.localScale,
});

test("transform validation keeps vector dimensions, finite values and positive scale", () => {
  assert.deepEqual(validateTransform({
    localPosition: [1, -2, 3],
    localRotation: [0, 0, 0, 2],
    localScale: [0.25, 1, 3],
  }), {
    localPosition: [1, -2, 3],
    localRotation: [0, 0, 0, 1],
    localScale: [0.25, 1, 3],
    localPivot: [0, 0, 0],
  });
  assert.throws(() => validateTransform({ localPosition: [0, Number.NaN, 0], localRotation: [0, 0, 0, 1], localScale: [1, 1, 1] }), AuthoringValidationError);
  assert.throws(() => validateTransform({ localPosition: [0, 0], localRotation: [0, 0, 0, 1], localScale: [1, 1, 1] }), AuthoringValidationError);
  assert.throws(() => validateTransform({ localPosition: [0, 0, 0], localRotation: [0, 0, 0, 0], localScale: [1, 1, 1] }), AuthoringValidationError);
  assert.throws(() => validateTransform({ localPosition: [0, 0, 0], localRotation: [0, 0, 0, 1], localScale: [1, 0, 1] }), AuthoringValidationError);
  assert.throws(() => validateTransform({ localPosition: [0, 0, 0], localRotation: [0, 0, 0, 1], localScale: [1, 1, 1], localPivot: [0, Infinity, 0] }), AuthoringValidationError);
});

test("one transaction groups multiple updates into one undoable gesture", () => {
  const state = createAuthoringState(documentFixture(), { etag: '"revision-7"' });
  const before = state.getDraft();

  state.beginEdit("drag");
  state.updateDraft({ localPosition: [0.1, 0.2, 0.3] });
  state.updateDraft({ localPosition: [0.4, 0.5, 0.6], localScale: [0.02, 0.02, 0.02] });
  assert.equal(state.commitEdit(), true);

  assert.deepEqual(state.getDraft().localPosition, [0.4, 0.5, 0.6]);
  assert.equal(state.canUndo, true);
  assert.equal(state.undo(), true);
  assert.deepEqual(transformOf(state.getDraft()), transformOf(before));
  assert.equal(state.canRedo, true);
  assert.equal(state.redo(), true);
  assert.deepEqual(state.getDraft().localPosition, [0.4, 0.5, 0.6]);
  assert.deepEqual(state.getDraft().localScale, [0.02, 0.02, 0.02]);
});

test("reset restores the sample baseline as one reversible edit", () => {
  const state = createAuthoringState(documentFixture());
  const editedRotation = [0, 0.3826834323650898, 0, 0.9238795325112867];
  state.edit("manual adjustment", (draft) => ({
    ...draft,
    localPosition: [1, 2, 3],
    localRotation: editedRotation,
    localScale: [0.025, 0.025, 0.025],
  }));

  assert.equal(state.resetToBaseline(), true);
  assert.deepEqual(state.getDraft().localPosition, documentFixture().baselineTransform.localPosition);
  assert.deepEqual(state.getDraft().localRotation, documentFixture().baselineTransform.localRotation);
  assert.deepEqual(state.getDraft().localScale, documentFixture().baselineTransform.localScale);
  assert.equal(state.undo(), true);
  assert.deepEqual(state.getDraft().localRotation, editedRotation);
  assert.deepEqual(state.getDraft().localScale, [0.025, 0.025, 0.025]);
  assert.equal(state.redo(), true);
  assert.deepEqual(state.getDraft().localPosition, documentFixture().baselineTransform.localPosition);
});

test("draft snapshots preserve IDs, source revision and precise numeric values", () => {
  const saved = documentFixture();
  const state = createAuthoringState(saved, { etag: '"revision-7"' });
  const initial = state.getDraft();
  const rawQuaternion = [...saved.localRotation];

  assert.equal(state.origin, "saved");
  assert.equal(state.etag, '"revision-7"');
  assert.equal(state.isDirty, false);
  state.edit("position field", (draft) => ({ ...draft, localPosition: [0.0000123456, -0.00070001, 0.00000042] }));

  const draft = state.getDraft();
  assert.equal(draft.id, "attachment-stable-id");
  assert.equal(draft.generationId, "generation-a");
  assert.deepEqual(draft.clip, saved.clip);
  assert.deepEqual(draft.bone, saved.bone);
  assert.deepEqual(draft.localPosition, [0.0000123456, -0.00070001, 0.00000042]);
  assert.deepEqual(draft.localRotation, rawQuaternion);
  assert.deepEqual(state.getSavedSnapshot(), saved);
  assert.deepEqual(initial.localPosition, saved.localPosition);
  assert.equal(state.isDirty, true);
});

test("invalid draft update leaves the last valid transform untouched", () => {
  const state = createAuthoringState(documentFixture());
  const before = state.getDraft();

  state.beginEdit("invalid field value");
  assert.throws(() => state.updateDraft({ localScale: [0.02, -1, 0.02] }), AuthoringValidationError);
  assert.deepEqual(transformOf(state.getDraft()), transformOf(before));
  state.cancelEdit();
  assert.deepEqual(transformOf(state.getDraft()), transformOf(before));
});

test("saving updates the snapshot while keeping the session undo history", () => {
  const state = createAuthoringState(documentFixture(), { etag: '"revision-7"' });
  state.edit("position field", (draft) => ({ ...draft, localPosition: [0.1, 0.2, 0.3] }));
  const saved = { ...state.getDraft(), revision: "revision-8" };

  state.markSaved(saved, '"revision-8"');

  assert.equal(state.origin, "saved");
  assert.equal(state.etag, '"revision-8"');
  assert.equal(state.isDirty, false);
  assert.equal(state.canUndo, true);
  assert.equal(state.undo(), true);
  assert.deepEqual(state.getDraft().localPosition, documentFixture().localPosition);
  assert.equal(state.isDirty, true);
});

test("adopting an external revision resets the draft and session history", () => {
  const state = createAuthoringState(documentFixture(), { etag: '"revision-7"' });
  state.edit("position field", (draft) => ({ ...draft, localPosition: [0.1, 0.2, 0.3] }));
  const external = { ...documentFixture(), revision: "revision-8", localScale: [0.02, 0.02, 0.02] };

  state.acceptExternal(external, '"revision-8"');

  assert.deepEqual(state.getDraft(), external);
  assert.deepEqual(state.getSavedSnapshot(), external);
  assert.equal(state.etag, '"revision-8"');
  assert.equal(state.isDirty, false);
  assert.equal(state.canUndo, false);
});

test("rebasing keeps local attachment edits but updates the ETag and base revision", () => {
  const state = createAuthoringState(documentFixture(), { etag: '"revision-7"' });
  state.edit("position field", (draft) => ({ ...draft, localPosition: [0.1, 0.2, 0.3] }));
  const external = {
    ...documentFixture(),
    revision: "revision-8",
    generationId: "generation-b",
    baselineTransform: { localPosition: [1, 2, 3], localRotation: [0, 0, 0, 1], localScale: [1, 1, 1] },
    localScale: [0.02, 0.02, 0.02],
  };

  state.rebaseOn(external, '"revision-8"');

  assert.deepEqual(state.getDraft().localPosition, [0.1, 0.2, 0.3]);
  assert.deepEqual(state.getDraft().localScale, documentFixture().localScale);
  assert.equal(state.getDraft().revision, "revision-8");
  assert.equal(state.getDraft().generationId, "generation-b");
  assert.deepEqual(state.getDraft().baselineTransform, external.baselineTransform);
  assert.deepEqual(state.getSavedSnapshot(), external);
  assert.equal(state.etag, '"revision-8"');
  assert.equal(state.origin, "saved");
  assert.equal(state.isDirty, true);
  assert.equal(state.canUndo, true);
  assert.equal(state.undo(), true);
  assert.equal(state.getDraft().revision, "revision-8");
  assert.deepEqual(state.getDraft().localPosition, documentFixture().localPosition);
});
