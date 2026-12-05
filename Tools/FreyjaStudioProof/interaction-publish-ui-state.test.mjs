import assert from "node:assert/strict";
import { test } from "node:test";
import {
  INTERACTION_PUBLISH_POLL_INTERVAL_MS, destinationInputError, prefabFileName, publishBody, publishHttpStep, publishStep,
} from "./interaction-publish-ui-state.js";

const PREFAB = "Assets/_Project/Prefabs/SmartObjects085/BenchProvisional.prefab";

test("corpo do POST leva a revisão e só leva o destino quando foi digitado", () => {
  assert.deepEqual(publishBody({ revision: 3 }), { revision: 3 });
  assert.deepEqual(publishBody({ revision: 3, destinationPath: "  " }), { revision: 3 });
  assert.deepEqual(publishBody({ revision: 3, destinationPath: ` ${PREFAB} ` }), { revision: 3, destinationPath: PREFAB });
  assert.equal(INTERACTION_PUBLISH_POLL_INTERVAL_MS, 700);
});

test("caminho digitado segue a regra do servidor: .prefab em Assets/, sem .. nem barra invertida", () => {
  assert.equal(destinationInputError(PREFAB), null);
  assert.match(destinationInputError(""), /Informe/);
  assert.match(destinationInputError("Assets/Outro.asset"), /\.prefab/);
  assert.match(destinationInputError("Packages/Outro.prefab"), /Assets/);
  assert.match(destinationInputError("Assets/../fora.prefab"), /\.\./);
  assert.match(destinationInputError("Assets\\Outro.prefab"), /barra/);
});

test("nome do arquivo do prefab para a mensagem de aplicação", () => {
  assert.equal(prefabFileName(PREFAB), "BenchProvisional.prefab");
  assert.equal(prefabFileName("Solto.prefab"), "Solto.prefab");
  assert.equal(prefabFileName(null), "");
});

test("passo de espera mostra o estágio do servidor", () => {
  assert.deepEqual(publishStep({ status: "pending", stage: "previewing" }), { kind: "wait", text: "Conferindo o prefab (prévia)…", diff: null });
  assert.equal(publishStep({ status: "pending", stage: "applying" }).text, "Aplicando no prefab…");
  assert.equal(publishStep(null).kind, "wait");
});

test("applied vira 'Aplicado em <arquivo> · rev N' e traz o diff", () => {
  const step = publishStep({ status: "applied", stage: "done", revision: 4, destinationPath: PREFAB, diff: "Slot sentar-leste: update" });
  assert.deepEqual(step, { kind: "applied", text: "Aplicado em BenchProvisional.prefab · rev 4", diff: "Slot sentar-leste: update" });
});

test("noop vira 'Sem alterações no prefab'", () => {
  assert.deepEqual(publishStep({ status: "noop", stage: "done", revision: 4, diff: null }), { kind: "noop", text: "Sem alterações no prefab", diff: null });
});

test("refused por hash divergente mostra a mensagem pt-BR e o diff sem sobrescrever", () => {
  const diff = "Destino editado depois do dry-run; nada foi gravado.";
  const step = publishStep({ status: "refused", stage: "failed", reason: "destination_changed", message: "Hash divergente: …", diff });
  assert.equal(step.kind, "refused");
  assert.equal(step.text, "Hash divergente: …");
  assert.equal(step.diff, diff);
});

test("falha sem mensagem do servidor usa o texto do código; expirada é falha", () => {
  assert.match(publishStep({ status: "failed", stage: "failed", reason: "play_mode" }).text, /Play Mode/);
  const expired = publishStep({ status: "expired", stage: "failed", message: "O Unity Editor não respondeu dentro do prazo. Nada foi confirmado; publique de novo com o Unity aberto." });
  assert.equal(expired.kind, "failed");
  assert.match(expired.text, /prazo/);
});

test("respostas HTTP sem sucesso: 403 pede a chave; erro do servidor mostra o texto dele", () => {
  assert.match(publishHttpStep(403).text, /chave de autoria/);
  assert.equal(publishHttpStep(412, { error: "Revisão 1 desatualizada; a atual é 2. Releia o perfil." }).text,
    "Revisão 1 desatualizada; a atual é 2. Releia o perfil.");
  assert.match(publishHttpStep(409, { code: "apply_pending" }).text, /pendente/);
});
