import assert from "node:assert/strict";
import { test } from "node:test";
import { ACTIVITY_ID_PATTERN, PUBLISH_STAGES, publishFailureMessage, slugActivityId, stageLabel, suggestTemplate } from "./action-publish-state.js";

test("slug de ID tira acento, minúsculas e separadores, e segue o padrão studio_", () => {
  assert.equal(slugActivityId("Pescar no Lago"), "studio_pescar_no_lago");
  assert.equal(slugActivityId("  Varrer   o cais!! "), "studio_varrer_o_cais");
  assert.equal(slugActivityId("Ação de bênção"), "studio_acao_de_bencao");
  assert.equal(slugActivityId("Ilha-2 (teste)"), "studio_ilha_2_teste");
});

test("nome vazio ou sem letras usa studio_acao e sigla curta ganha sufixo", () => {
  assert.equal(slugActivityId(""), "studio_acao");
  assert.equal(slugActivityId(undefined), "studio_acao");
  assert.equal(slugActivityId("!!! ???"), "studio_acao");
  assert.equal(slugActivityId("a"), "studio_acao_a");
  assert.equal(slugActivityId("ab"), "studio_acao_ab");
});

test("nome longo é truncado em 40 caracteres após o prefixo, sem sobrar separador no fim", () => {
  const long = slugActivityId("Varrer o cais de madeira da ilha depois da chuva forte da tarde");
  assert.ok(ACTIVITY_ID_PATTERN.test(long), long);
  assert.ok(long.slice("studio_".length).length <= 40);
  assert.ok(!long.endsWith("_"));
  const cut = slugActivityId("a".repeat(60));
  assert.equal(cut, "studio_" + "a".repeat(40));
});

test("todo slug gerado casa com o padrão de ID de atividade", () => {
  for (const name of ["Pescar", "Coleta de água", "x y z", "Ação 3", "🙂🙂🙂 tudo", "Ç".repeat(50)]) {
    assert.ok(ACTIVITY_ID_PATTERN.test(slugActivityId(name)), name);
  }
  assert.equal(ACTIVITY_ID_PATTERN.test("studio_ab"), false);
  assert.equal(ACTIVITY_ID_PATTERN.test("Studio_abc"), false);
});

test("modelo sugerido é at_slot só com deslocamento para aproximação do slot", () => {
  const goto = (role) => ({ kind: "goto", destination: { role } });
  assert.equal(suggestTemplate({ segments: [{ id: "a" }, goto("approach")] }), "at_slot");
  assert.equal(suggestTemplate({ segments: [goto("target"), goto("pose")] }), "in_place");
  assert.equal(suggestTemplate({ segments: [{ id: "a" }] }), "in_place");
  assert.equal(suggestTemplate({ segments: [{ kind: "clip", destination: { role: "approach" } }] }), "in_place");
  assert.equal(suggestTemplate(null), "in_place");
});

test("rótulos pt-BR para cada estágio e vazio para desconhecido", () => {
  assert.deepEqual(PUBLISH_STAGES, ["importing", "publishing", "done", "failed", "needs_input", "planned"]);
  assert.equal(stageLabel("importing"), "Importando no Unity…");
  assert.equal(stageLabel("publishing"), "Publicando como atividade…");
  for (const stage of PUBLISH_STAGES) assert.ok(stageLabel(stage).length > 0, stage);
  assert.equal(stageLabel("inexistente"), "");
});

test("mensagens de falha cobrem Play Mode, expiração, ID em uso, edição manual, recusa do carregador, revisão e obsolescência", () => {
  assert.match(publishFailureMessage("refused", "play_mode"), /Play Mode/);
  assert.match(publishFailureMessage("expired"), /prazo/);
  assert.match(publishFailureMessage("failed", "activity_id_in_use"), /ID/);
  assert.match(publishFailureMessage("failed", "recipe_manually_edited"), /editada à mão/);
  assert.match(publishFailureMessage("refused", "loader_refused"), /carregador/);
  assert.match(publishFailureMessage("refused", "loader_refused: Assets/x.json inválido"), /carregador/);
  assert.match(publishFailureMessage("refused", "play_mode: Saia do Play Mode para publicar a ação."), /Play Mode/);
  assert.match(publishFailureMessage("refused", "compiling: O Unity está compilando scripts."), /compilando/);
  assert.match(publishFailureMessage("refused", "revision_mismatch: A revisão pedida não é a importada."), /Recarregue/);
  assert.match(publishFailureMessage(409, "revision"), /revisão|mudou/);
  assert.match(publishFailureMessage(422), /obsoleta/);
  assert.equal(typeof publishFailureMessage("failed", "desconhecido"), "string");
  assert.notEqual(publishFailureMessage("failed", "play_mode"), publishFailureMessage("failed", "loader_refused"));
});
