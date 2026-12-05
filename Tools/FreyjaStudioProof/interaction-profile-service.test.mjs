// CRUD, revisão condicional (If-Match), escrita atômica, dependências e exportação do perfil de interação (spec 132, FR-003).
import { test, beforeEach, afterEach } from "node:test";
import assert from "node:assert/strict";
import { mkdtemp, readFile, readdir, rm, writeFile } from "node:fs/promises";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { InteractionProfileService } from "./interaction-profile-service.mjs";

const GUID = "0123456789abcdef0123456789abcdef";
const ACTION_TOKEN = "a".repeat(64);
const OTHER_ACTION_TOKEN = "b".repeat(64);
const catalog = {
  prefabGuids: [GUID],
  actions: { bench_sit_action: { revision: ACTION_TOKEN, capability: "sit" } },
  activityCapabilities: { village_bench_rest: "sit", fish_at_pier: "fish" },
};

let root;
let profilesDir;

beforeEach(async () => {
  root = await mkdtemp(join(tmpdir(), "interaction-profiles-"));
  profilesDir = join(root, "Studio", "InteractionProfiles");
});

afterEach(async () => {
  await rm(root, { recursive: true, force: true });
});

function profileInput(overrides = {}) {
  return {
    id: "npc_world_bench_east",
    name: "Banco leste da praça",
    object: { prefabGuid: GUID, fileId: "100100000", displayPath: "Assets/_Project/Prefabs/Bench.prefab" },
    slots: [
      {
        slotId: "seat_main",
        activityIds: ["village_bench_rest"],
        action: { id: "bench_sit_action", revision: ACTION_TOKEN },
        approach: { position: [0, 0, 0.9], rotation: [0, 0, 0, 1] },
        use: { position: [0, 0.45, 0], rotation: [0, 0, 0, 1] },
      },
    ],
    ...overrides,
  };
}

function makeService(options = {}) {
  return new InteractionProfileService({ root, catalog: async () => catalog, dependencyLookup: async () => [], ...options });
}

async function filesIn(dir) {
  return readdir(dir).catch((error) => (error.code === "ENOENT" ? [] : Promise.reject(error)));
}

async function rejection(promise) {
  try {
    await promise;
  } catch (error) {
    return error;
  }
  assert.fail("esperava erro");
}

test("criar recusa revisão de ação diferente da publicada (reference_stale)", async () => {
  const service = makeService();
  const error = await rejection(service.create(profileInput({
    slots: [{ ...profileInput().slots[0], action: { id: "bench_sit_action", revision: OTHER_ACTION_TOKEN } }],
  })));
  assert.ok(error.errors.some((item) => item.path === "slots[0].action.revision" && item.code === "reference_stale"));
  assert.deepEqual(await filesIn(profilesDir), []);
});

test("criar aceita revisão de ação igual à publicada", async () => {
  const service = makeService();
  const created = await service.create(profileInput());
  assert.deepEqual(created.slots[0].action, { id: "bench_sit_action", revision: ACTION_TOKEN });
});

test("criar, reabrir e manter referências, slotId, aproximação, pose e revisão", async () => {
  const service = makeService();
  const created = await service.create(profileInput());
  assert.equal(created.schemaVersion, 1);
  assert.equal(created.revision, 1);

  const reopened = await service.get("npc_world_bench_east");
  assert.deepEqual(reopened.object, profileInput().object);
  assert.equal(reopened.slots[0].slotId, "seat_main");
  assert.deepEqual(reopened.slots[0].action, { id: "bench_sit_action", revision: ACTION_TOKEN });
  assert.deepEqual(reopened.slots[0].approach.position, [0, 0, 0.9]);
  assert.deepEqual(reopened.slots[0].use.rotation, [0, 0, 0, 1]);
  assert.equal(reopened.revision, 1);

  const file = JSON.parse(await readFile(join(profilesDir, "npc_world_bench_east.json"), "utf8"));
  assert.deepEqual(file, reopened);
});

test("label do slot é gravado, reaberto e exportado sem alteração; documento sem label continua válido", async () => {
  const service = makeService();
  const input = profileInput();
  input.slots[0].label = "Sentar no banco leste";
  await service.create(input);
  const reopened = await service.get("npc_world_bench_east");
  assert.equal(reopened.slots[0].label, "Sentar no banco leste");
  const exported = await service.export("npc_world_bench_east");
  assert.equal(exported.profile.slots[0].label, "Sentar no banco leste");
  assert.equal(exported.threePreview.slots[0].label, undefined, "label não entra no preview");

  const plain = profileInput({ id: "banco_sem_label" });
  await service.create(plain);
  assert.equal((await service.get("banco_sem_label")).slots[0].label, undefined);

  const error = await rejection(service.create(profileInput({ id: "banco_label_vazio", slots: [{ ...profileInput().slots[0], label: "   " }] })));
  assert.equal(error.status, 422);
  assert.equal(error.errors[0].path, "slots[0].label");
  assert.equal(error.errors[0].code, "label_invalid");
});

test("criar com id já existente recusa com 409 e não altera o arquivo", async () => {
  const service = makeService();
  await service.create(profileInput());
  const before = await readFile(join(profilesDir, "npc_world_bench_east.json"), "utf8");
  const error = await rejection(service.create(profileInput({ name: "Outro" })));
  assert.equal(error.status, 409);
  assert.equal(await readFile(join(profilesDir, "npc_world_bench_east.json"), "utf8"), before);
});

test("perfil inválido não grava nada: 422 com diagnóstico por campo e sem arquivo", async () => {
  const service = makeService();
  const error = await rejection(service.create(profileInput({ object: { prefabGuid: "f".repeat(32), fileId: "1", displayPath: "Assets/X.prefab" } })));
  assert.equal(error.status, 422);
  assert.ok(error.errors.some((item) => item.path === "object.prefabGuid" && item.code === "reference_missing"));
  assert.deepEqual(await filesIn(profilesDir), []);
});

test("id com caminho ou caracteres fora do padrão é recusado antes de tocar o disco", async () => {
  const service = makeService();
  const error = await rejection(service.create(profileInput({ id: "../fora" })));
  assert.equal(error.status, 422);
  assert.equal(error.errors[0].path, "id");
  assert.deepEqual(await filesIn(root), []);
});

test("atualizar com If-Match da revisão atual incrementa a revisão", async () => {
  const service = makeService();
  await service.create(profileInput());
  const updated = await service.update("npc_world_bench_east", profileInput({ name: "Banco leste, revisado" }), 1);
  assert.equal(updated.revision, 2);
  assert.equal((await service.get("npc_world_bench_east")).name, "Banco leste, revisado");
});

test("duas gravações na mesma revisão: a segunda recebe 412 e a primeira permanece intacta", async () => {
  const service = makeService();
  await service.create(profileInput());
  const results = await Promise.allSettled([
    service.update("npc_world_bench_east", profileInput({ name: "Primeira" }), 1),
    service.update("npc_world_bench_east", profileInput({ name: "Segunda" }), 1),
  ]);
  const fulfilled = results.filter((item) => item.status === "fulfilled");
  const rejected = results.filter((item) => item.status === "rejected");
  assert.equal(fulfilled.length, 1);
  assert.equal(rejected.length, 1);
  assert.equal(rejected[0].reason.status, 412);
  assert.equal(rejected[0].reason.currentRevision, 2);
  const stored = await service.get("npc_world_bench_east");
  assert.equal(stored.revision, 2);
  assert.equal(stored.name, fulfilled[0].value.name);
});

test("If-Match antigo depois de outra gravação: 412 sem sobrescrever", async () => {
  const service = makeService();
  await service.create(profileInput());
  await service.update("npc_world_bench_east", profileInput({ name: "Nova" }), 1);
  const before = await readFile(join(profilesDir, "npc_world_bench_east.json"), "utf8");
  const error = await rejection(service.update("npc_world_bench_east", profileInput({ name: "Velha" }), 1));
  assert.equal(error.status, 412);
  assert.equal(await readFile(join(profilesDir, "npc_world_bench_east.json"), "utf8"), before);
});

test("atualizar sem If-Match recusa com 428", async () => {
  const service = makeService();
  await service.create(profileInput());
  const error = await rejection(service.update("npc_world_bench_east", profileInput(), undefined));
  assert.equal(error.status, 428);
});

test("atualização inválida não grava: arquivo byte a byte igual e sem temporários", async () => {
  const service = makeService();
  await service.create(profileInput());
  const before = await readFile(join(profilesDir, "npc_world_bench_east.json"), "utf8");
  const error = await rejection(service.update("npc_world_bench_east", profileInput({ slots: [{ ...profileInput().slots[0], activityIds: ["fish_at_pier"] }] }), 1));
  assert.equal(error.status, 422);
  assert.equal(error.errors[0].code, "capability_mismatch");
  assert.equal(await readFile(join(profilesDir, "npc_world_bench_east.json"), "utf8"), before);
  assert.deepEqual((await filesIn(profilesDir)).sort(), ["npc_world_bench_east.json"]);
});

test("escrita atômica: nenhum arquivo temporário sobra após gravar", async () => {
  const service = makeService();
  await service.create(profileInput());
  await service.update("npc_world_bench_east", profileInput({ name: "Y" }), 1);
  assert.deepEqual((await filesIn(profilesDir)).sort(), ["npc_world_bench_east.json"]);
});

test("um escritor por raiz: trava de escrita ativa recusa com 423 e não grava", async () => {
  const service = makeService();
  await service.create(profileInput());
  await writeFile(join(profilesDir, ".write.lock"), "outro-processo");
  const before = await readFile(join(profilesDir, "npc_world_bench_east.json"), "utf8");
  const error = await rejection(service.update("npc_world_bench_east", profileInput({ name: "Z" }), 1));
  assert.equal(error.status, 423);
  assert.equal(await readFile(join(profilesDir, "npc_world_bench_east.json"), "utf8"), before);
});

test("exclusão bloqueada por dependência no Unity, com a lista de quem referencia", async () => {
  const dependencies = [{ kind: "unity_application", scene: "Ilha_Principal", path: "Assets/_Project/Prefabs/Bench.prefab" }];
  const service = makeService({ dependencyLookup: async () => dependencies });
  await service.create(profileInput());
  const error = await rejection(service.remove("npc_world_bench_east"));
  assert.equal(error.status, 409);
  assert.deepEqual(error.dependencies, dependencies);
  assert.ok((await service.get("npc_world_bench_east")).id);
});

test("exclusão sem dependências remove o arquivo; detalhe depois dá 404", async () => {
  const service = makeService();
  await service.create(profileInput());
  await service.remove("npc_world_bench_east");
  assert.deepEqual(await filesIn(profilesDir), []);
  assert.equal((await rejection(service.get("npc_world_bench_east"))).status, 404);
});

test("listar devolve resumos ordenados e ignora temporários e trava", async () => {
  const service = makeService();
  await service.create(profileInput({ id: "poco_agua" }));
  await service.create(profileInput({ id: "banco_oeste" }));
  await writeFile(join(profilesDir, "banco_oeste.json.123.tmp"), "{}");
  await writeFile(join(profilesDir, ".write.lock"), "x");
  const list = await service.list();
  assert.deepEqual(list.map((item) => item.id), ["banco_oeste", "poco_agua"]);
  assert.equal(list[0].slotCount, 1);
  assert.equal(list[0].revision, 1);
});

test("exportar: perfil validado, referencial declarado e pontos convertidos para o preview Three.js", async () => {
  const service = makeService();
  await service.create(profileInput());
  const exported = await service.export("npc_world_bench_east");
  assert.equal(exported.referential, "unity-left-handed-z-forward");
  assert.equal(exported.profile.id, "npc_world_bench_east");
  assert.deepEqual(exported.threePreview.slots[0].approach.position, [0, 0, 0.9]);
  assert.deepEqual(exported.threePreview.slots[0].use.rotation, [0, 0, 0, 1]);
});

test("exportar perfil que ficou inválido (ex.: ação retirada do catálogo) recusa com 422", async () => {
  const service = makeService();
  await service.create(profileInput());
  const withoutAction = makeService({ catalog: async () => ({ ...catalog, actions: {} }) });
  const error = await rejection(withoutAction.export("npc_world_bench_east"));
  assert.equal(error.status, 422);
  assert.ok(error.errors.some((item) => item.code === "reference_missing"));
});
