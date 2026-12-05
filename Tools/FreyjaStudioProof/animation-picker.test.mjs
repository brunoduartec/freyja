// Spec 150 (T005): exibição do aviso de altura de raiz no seletor de animações (helper puro, sem DOM).
import assert from "node:assert/strict";
import { test } from "node:test";
import { warningMarkup } from "./animation-picker.js";
import { normalize } from "./animation-catalog-state.js";

const clip = (patch) => ({
  type: "animation", id: "d".repeat(32) + ":1", guid: "d".repeat(32), localFileId: "1",
  name: "Death01", path: "Assets/X/Death01.anim", status: "ready", durationSeconds: 2, loop: false, package: "Pacote", group: "", ...patch,
});

test("clip com aviso mostra o texto no seletor, com escape", () => {
  const [record] = normalize([clip({ heightWarning: "perde ~81 cm <b>de altura</b>" })]);
  const html = warningMarkup(record);
  assert.equal(html, '<span class="picker-warning">perde ~81 cm &lt;b&gt;de altura&lt;/b&gt;</span>');
});

test("clip ok (sem aviso) não mostra nada", () => {
  const [record] = normalize([clip({ id: "d".repeat(32) + ":2", name: "Idle_Loop" })]);
  assert.equal(warningMarkup(record), "");
  assert.equal(warningMarkup(undefined), "");
});

test("aviso não muda o estado do clip, que continua selecionável", () => {
  const [record] = normalize([clip({ heightWarning: "arco de locomoção: a altura vem do jogo", heightClass: "arco" })]);
  assert.equal(record.state, "ready");
  assert.equal(record.warning, "arco de locomoção: a altura vem do jogo");
});
