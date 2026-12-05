import assert from "node:assert/strict";
import { test } from "node:test";
import { PUBLISH_POLL_INTERVAL_MS, buildPublishBody, nextPublishStep, publishFormDefaults, publishFormError, publishHttpStep } from "./action-publish-ui-state.js";

const REVISION = "a".repeat(64);

test("corpo mínimo é só a revisão; confirm vai quando é booleano (false no primeiro envio do painel)", () => {
  assert.deepEqual(buildPublishBody({ revision: REVISION }), { revision: REVISION });
  assert.deepEqual(buildPublishBody({ revision: REVISION, confirm: false }), { revision: REVISION, confirm: false });
  assert.deepEqual(buildPublishBody({ revision: REVISION, confirm: true }), { revision: REVISION, confirm: true });
});

test("capability só vai com at_slot; in_place descarta o texto", () => {
  const atSlot = buildPublishBody({ revision: REVISION, activityId: "studio_sentar", template: "at_slot", capability: "sit.bench", confirm: true });
  assert.deepEqual(atSlot, { revision: REVISION, activityId: "studio_sentar", template: "at_slot", capability: "sit.bench", confirm: true });
  const inPlace = buildPublishBody({ revision: REVISION, activityId: "studio_sentar", template: "in_place", capability: "sit.bench" });
  assert.deepEqual(inPlace, { revision: REVISION, activityId: "studio_sentar", template: "in_place" });
});

test("valores padrão: enviados > sugestões do Unity > inferência da ação", () => {
  const action = { name: "Sentar no banco", segments: [] };
  const suggested = { status: "needs_input", suggestions: { activityId: "studio_pescar_lago", template: "at_slot" } };
  assert.deepEqual(publishFormDefaults(suggested, {}, action), { activityId: "studio_pescar_lago", template: "at_slot", capability: "" });
  assert.deepEqual(publishFormDefaults(suggested, { activityId: "studio_outro", template: "in_place" }, action),
    { activityId: "studio_outro", template: "in_place", capability: "" });
  assert.deepEqual(publishFormDefaults({ status: "needs_input" }, {}, action), { activityId: "studio_sentar_no_banco", template: "in_place", capability: "" });
  assert.deepEqual(publishFormDefaults({}, {}, null), { activityId: "", template: "in_place", capability: "" });
});

test("validação do painel aponta o primeiro problema e aceita formulário válido", () => {
  assert.equal(publishFormError({ activityId: "studio_sentar", template: "in_place", capability: "" }), null);
  assert.equal(publishFormError({ activityId: "studio_sentar", template: "at_slot", capability: "sit.bench" }), null);
  assert.match(publishFormError({ activityId: "Sentar", template: "in_place" }), /studio_/);
  assert.match(publishFormError({ activityId: "studio_sentar", template: "sentado" }), /in_place ou at_slot/);
  assert.match(publishFormError({ activityId: "studio_sentar", template: "at_slot", capability: "" }), /Capability/);
  assert.match(publishFormError({ activityId: "studio_sentar", template: "at_slot", capability: "sem espaço" }), /Capability/);
});

test("pending e estágios em andamento continuam o polling com o rótulo do estágio", () => {
  assert.deepEqual(nextPublishStep({ status: "pending", stage: "importing" }), { kind: "wait", text: "Importando no Unity…" });
  assert.deepEqual(nextPublishStep({ status: "pending", stage: "publishing" }), { kind: "wait", text: "Publicando como atividade…" });
  assert.equal(PUBLISH_POLL_INTERVAL_MS, 700);
});

test("published, noop e falhas têm o texto pedido, com a revisão no status", () => {
  const revision = "ab12cd34ef56" + "0".repeat(52);
  assert.deepEqual(nextPublishStep({ status: "published", activityId: "studio_sentar_banco", revision }),
    { kind: "done", text: "Publicada: studio_sentar_banco · rev ab12cd34ef56" });
  assert.deepEqual(nextPublishStep({ status: "noop", revision }), { kind: "noop", text: "Já publicada nesta revisão · rev ab12cd34ef56" });
  const refused = nextPublishStep({ status: "refused", diagnostic: "play_mode: Saia do Play Mode para publicar a ação." });
  assert.equal(refused.kind, "error");
  assert.match(refused.text, /Play Mode/);
  assert.match(nextPublishStep({ status: "failed", diagnostic: "activity_id_in_use" }).text, /ID/);
  assert.match(nextPublishStep({ status: "expired" }).text, /prazo/);
});

test("needs_input -> planned -> published: o diff é texto, o painel abre com ele e a confirmação leva confirm:true", () => {
  const diff = "+ Assets/_Project/Studio/Activities/studio_pescar_lago.asset\n+ Assets/_Project/Studio/Recipes/studio_pescar_lago.json";
  const first = nextPublishStep({ status: "needs_input", suggestions: { activityId: "studio_pescar_lago", template: "in_place" } });
  assert.deepEqual(first, { kind: "form", mode: "needs_input", diff: null, text: "Faltam informações" });
  assert.deepEqual(buildPublishBody({ revision: REVISION, activityId: "studio_pescar_lago", template: "in_place", confirm: false }),
    { revision: REVISION, activityId: "studio_pescar_lago", template: "in_place", confirm: false });
  const planned = nextPublishStep({ status: "planned", diff });
  assert.deepEqual(planned, { kind: "form", mode: "planned", diff, text: "Pronta para confirmar" });
  assert.deepEqual(buildPublishBody({ revision: REVISION, activityId: "studio_pescar_lago", template: "in_place", confirm: true }),
    { revision: REVISION, activityId: "studio_pescar_lago", template: "in_place", confirm: true });
  assert.deepEqual(nextPublishStep({ status: "published", activityId: "studio_pescar_lago", revision: REVISION }).kind, "done");
});

test("diff que não é texto vira null (o painel não tenta renderizar objeto)", () => {
  assert.equal(nextPublishStep({ status: "planned", diff: { files: ["x"] } }).diff, null);
  assert.equal(nextPublishStep({ status: "planned" }).diff, null);
});

test("erros HTTP: 409 de revisão e 422 de catálogo usam a mensagem padrão; 422 de campo usa o texto do servidor", () => {
  assert.match(publishHttpStep(409, { field: "revision" }).text, /revisão atual/);
  assert.match(publishHttpStep(422, { field: "catalogGenerationId", error: "x" }).text, /obsoleta/);
  assert.deepEqual(publishHttpStep(422, { field: "activityId", error: "ID inválido." }), { kind: "error", text: "ID inválido." });
  assert.deepEqual(publishHttpStep(400, { field: "document", error: "Campos ausentes." }), { kind: "error", text: "Campos ausentes." });
  assert.equal(publishHttpStep(401, {}).kind, "auth");
  assert.equal(publishHttpStep(500, {}).kind, "error");
});
