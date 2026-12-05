import assert from "node:assert/strict";
import { test } from "node:test";
import { INTERACTION_PUBLISH_STAGES, interactionPublishMessage, interactionStageLabel } from "./interaction-publish-state.js";

test("rótulos de cada estágio existem e estágio desconhecido vira vazio", () => {
  for (const stage of INTERACTION_PUBLISH_STAGES) assert.ok(interactionStageLabel(stage).length > 0, stage);
  assert.equal(interactionStageLabel("previewing"), "Conferindo o prefab (prévia)…");
  assert.equal(interactionStageLabel("applying"), "Aplicando no prefab…");
  assert.equal(interactionStageLabel("inexistente"), "");
});

test("mensagens pt-BR para os códigos pedidos pela spec", () => {
  assert.match(interactionPublishMessage("play_mode"), /Play Mode/);
  assert.match(interactionPublishMessage("expired"), /prazo/);
  assert.match(interactionPublishMessage("revision_conflict"), /Releia o perfil/);
  assert.match(interactionPublishMessage("apply_pending"), /pendente/);
  assert.match(interactionPublishMessage("destination_required"), /\.prefab/);
  assert.match(interactionPublishMessage("destination_changed"), /Hash divergente/);
  assert.match(interactionPublishMessage("invalid_profile"), /inválido/);
});

test("código desconhecido ou vazio usa a mensagem padrão, sem vazar o código", () => {
  const fallback = interactionPublishMessage("nao_existe");
  assert.equal(fallback, interactionPublishMessage(undefined));
  assert.equal(fallback, "Não foi possível publicar o ponto. Verifique o Console do Unity.");
  assert.ok(!fallback.includes("nao_existe"));
});
