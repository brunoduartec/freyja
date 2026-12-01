import test from "node:test";
import assert from "node:assert/strict";
import { canonicalAction, hasReadyResources, isActionDirty, nextWorkspaceForKey, resolveWorkspace, workspaceFromHash } from "./workspace-state.js";

test("área inicial: hash válido, depois valor salvo, depois padrão por recursos prontos", () => {
  assert.equal(resolveWorkspace({ hash: "#acao", stored: "library" }), "action");
  assert.equal(resolveWorkspace({ hash: "#ENCAIXE" }), "attachment");
  assert.equal(resolveWorkspace({ hash: "#inexistente", stored: "action" }), "action");
  assert.equal(resolveWorkspace({ hash: "", stored: "lixo", hasReadyResources: true }), "attachment");
  assert.equal(resolveWorkspace({ hasReadyResources: false }), "library");
  assert.equal(workspaceFromHash("#biblioteca"), "library");
  assert.equal(workspaceFromHash(""), null);
});

test("recursos prontos exigem animação e prop prontos", () => {
  assert.equal(hasReadyResources([{ type: "animation", status: "ready" }]), false);
  assert.equal(hasReadyResources([{ type: "animation", status: "ready" }, { type: "prop", status: "not-prepared" }]), false);
  assert.equal(hasReadyResources([{ type: "animation", status: "ready" }, { type: "prop", status: "ready" }]), true);
});

const clipA = { guid: "a".repeat(32), localFileId: "1" };
const clipB = { guid: "b".repeat(32), localFileId: "2" };
const draft = () => ({ id: "x", name: "Pegar balde", segments: [{ id: "s1", clip: clipA, durationSeconds: 1 }, { id: "s2", clip: clipB, durationSeconds: 2 }] });

test("ação suja: sem rascunho, sem snapshot, igual, reordenada e renomeada", () => {
  assert.equal(isActionDirty(null, null), false);
  assert.equal(isActionDirty({ name: "Nova ação", segments: [] }, null), false);
  assert.equal(isActionDirty(draft(), null), true);
  const snapshot = canonicalAction(draft());
  assert.equal(isActionDirty(draft(), snapshot), false);
  const reordered = draft(); reordered.segments.reverse();
  assert.equal(isActionDirty(reordered, snapshot), true);
  const renamed = { ...draft(), name: "Pegar balde e sair" };
  assert.equal(isActionDirty(renamed, snapshot), true);
  const spaces = { ...draft(), name: "  Pegar balde  " };
  assert.equal(isActionDirty(spaces, snapshot), false, "espaços nas pontas não contam");
});

test("teclado percorre as abas em ciclo e vai às pontas", () => {
  assert.equal(nextWorkspaceForKey("library", "ArrowRight"), "attachment");
  assert.equal(nextWorkspaceForKey("action", "ArrowRight"), "library");
  assert.equal(nextWorkspaceForKey("library", "ArrowLeft"), "action");
  assert.equal(nextWorkspaceForKey("attachment", "Home"), "library");
  assert.equal(nextWorkspaceForKey("attachment", "End"), "action");
  assert.equal(nextWorkspaceForKey("attachment", "Tab"), null);
});
