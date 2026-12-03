// Contrato do perfil de interação v1 (spec 132, FR-001/FR-002). Função pura: mesma validação para API, MCP e testes.
import { test } from "node:test";
import assert from "node:assert/strict";
import {
  INTERACTION_PROFILE_SCHEMA_VERSION, POSITION_TOLERANCE_M, ROTATION_TOLERANCE_DEG,
  convertTransform, newSlotId, quaternionAngleDegrees, quaternionMultiply, rotateVector,
  transformPoint, unityToThreePosition, unityToThreeRotation, validateInteractionProfile,
} from "./interaction-profile.js";

const GUID = "0123456789abcdef0123456789abcdef";
const OTHER_GUID = "fedcba9876543210fedcba9876543210";
const IDENTITY = [0, 0, 0, 1];
// Revisão da ação = token texto publicado (hash), não inteiro.
const ACTION_TOKEN = "a".repeat(64);
const OTHER_ACTION_TOKEN = "b".repeat(64);

// Catálogo injetado: prefabs conhecidos, ações publicadas (id, revisão, capability) e a capability de cada atividade.
const catalog = {
  prefabGuids: [GUID],
  actions: { bench_sit_action: { revision: ACTION_TOKEN, capability: "sit" } },
  activityCapabilities: { village_bench_rest: "sit", fish_at_pier: "fish" },
};

function validProfile(overrides = {}) {
  return {
    schemaVersion: 1,
    id: "npc_world_bench_east",
    name: "Banco leste da praça",
    revision: 1,
    object: { prefabGuid: GUID, fileId: "100100000", displayPath: "Assets/_Project/Prefabs/Bench.prefab" },
    slots: [
      {
        slotId: "seat_main",
        activityIds: ["village_bench_rest"],
        action: { id: "bench_sit_action", revision: ACTION_TOKEN },
        approach: { position: [0, 0, 0.9], rotation: IDENTITY },
        use: { position: [0, 0.45, 0], rotation: IDENTITY },
      },
    ],
    ...overrides,
  };
}

function withSlot(patch) {
  const profile = validProfile();
  profile.slots[0] = { ...profile.slots[0], ...patch };
  return profile;
}

function fieldsOf(result) {
  return result.errors.map((error) => error.path);
}

function codeAt(result, path) {
  return result.errors.find((error) => error.path === path)?.code;
}

test("schema v1: perfil válido passa sem erros e com diagnóstico vazio", () => {
  assert.equal(INTERACTION_PROFILE_SCHEMA_VERSION, 1);
  const result = validateInteractionProfile(validProfile(), { catalog });
  assert.deepEqual(result, { valid: true, errors: [] });
});

test("referência ausente: prefab desconhecido e ação não publicada, cada um com o campo", () => {
  const noPrefab = validateInteractionProfile(validProfile({ object: { prefabGuid: OTHER_GUID, fileId: "100100000", displayPath: "Assets/X.prefab" } }), { catalog });
  assert.equal(noPrefab.valid, false);
  assert.equal(codeAt(noPrefab, "object.prefabGuid"), "reference_missing");

  const noAction = validateInteractionProfile(withSlot({ action: { id: "nao_publicada", revision: ACTION_TOKEN } }), { catalog });
  assert.equal(codeAt(noAction, "slots[0].action.id"), "reference_missing");
});

test("ação com revisão (token) diferente da publicada é recusada no campo da revisão", () => {
  const stale = validateInteractionProfile(withSlot({ action: { id: "bench_sit_action", revision: OTHER_ACTION_TOKEN } }), { catalog });
  assert.equal(codeAt(stale, "slots[0].action.revision"), "reference_stale");
});

test("ação com revisão (token) igual à publicada é aceita", () => {
  const same = validateInteractionProfile(withSlot({ action: { id: "bench_sit_action", revision: ACTION_TOKEN } }), { catalog });
  assert.deepEqual(same, { valid: true, errors: [] });
});

test("revisão da ação inteira (formato antigo) ou vazia é recusada como slot incompleto", () => {
  for (const revision of [3, "", "   ", null]) {
    const result = validateInteractionProfile(withSlot({ action: { id: "bench_sit_action", revision } }), { catalog });
    assert.equal(codeAt(result, "slots[0].action"), "slot_incomplete", `revisão ${JSON.stringify(revision)}`);
  }
});

test("escala só uniforme e positiva; não uniforme, negativa ou zero são recusadas", () => {
  const uniform = validateInteractionProfile(validProfile({ object: { ...validProfile().object, scale: [2, 2, 2] } }), { catalog });
  assert.equal(uniform.valid, true);
  for (const scale of [[1, 2, 1], [-1, -1, -1], [0, 0, 0], [1, 1]]) {
    const result = validateInteractionProfile(validProfile({ object: { ...validProfile().object, scale } }), { catalog });
    assert.equal(codeAt(result, "object.scale"), "scale_unsupported", `escala ${JSON.stringify(scale)}`);
  }
});

test("slot incompleto: sem activityIds, sem approach ou sem use", () => {
  const noActivities = validateInteractionProfile(withSlot({ activityIds: [] }), { catalog });
  assert.equal(codeAt(noActivities, "slots[0].activityIds"), "slot_incomplete");

  const profile = validProfile();
  delete profile.slots[0].approach;
  const noApproach = validateInteractionProfile(profile, { catalog });
  assert.equal(codeAt(noApproach, "slots[0].approach"), "slot_incomplete");

  const noUse = validateInteractionProfile(withSlot({ use: { position: [0, 0, 0] } }), { catalog });
  assert.equal(codeAt(noUse, "slots[0].use.rotation"), "slot_incomplete");
});

test("capability incompatível: atividade do slot que a ação não atende", () => {
  const result = validateInteractionProfile(withSlot({ activityIds: ["fish_at_pier"] }), { catalog });
  assert.equal(result.valid, false);
  assert.equal(codeAt(result, "slots[0].activityIds[0]"), "capability_mismatch");
});

test("quaternion não normalizado é recusado no campo exato", () => {
  const result = validateInteractionProfile(withSlot({ use: { position: [0, 0.45, 0], rotation: [0, 0, 0, 2] } }), { catalog });
  assert.equal(codeAt(result, "slots[0].use.rotation"), "quaternion_not_normalized");
});

test("slotId duplicado é recusado no segundo slot", () => {
  const profile = validProfile();
  profile.slots.push({ ...profile.slots[0], activityIds: ["village_bench_rest"] });
  const result = validateInteractionProfile(profile, { catalog });
  assert.equal(codeAt(result, "slots[1].slotId"), "slot_duplicate");
});

test("label do slot é opcional: ausente segue válido; texto de 1 a 60 caracteres após trim é aceito", () => {
  assert.equal(validateInteractionProfile(validProfile(), { catalog }).valid, true, "sem label");
  assert.equal(validateInteractionProfile(withSlot({ label: "Sentar no banco" }), { catalog }).valid, true);
  assert.equal(validateInteractionProfile(withSlot({ label: "  Banco leste  " }), { catalog }).valid, true, "trim só para medir");
  assert.equal(validateInteractionProfile(withSlot({ label: "x".repeat(60) }), { catalog }).valid, true, "limite de 60");
});

test("label inválido (vazio após trim, acima de 60, não texto ou null) é recusado em slots[0].label", () => {
  for (const label of ["", "   ", "x".repeat(61), 42, null]) {
    const result = validateInteractionProfile(withSlot({ label }), { catalog });
    assert.equal(result.valid, false, JSON.stringify(label));
    assert.equal(codeAt(result, "slots[0].label"), "label_invalid", JSON.stringify(label));
  }
});

test("campos fora do schema (ex.: ocupação transitória) são recusados", () => {
  const result = validateInteractionProfile(withSlot({ occupiedBy: "npc_01" }), { catalog });
  assert.equal(codeAt(result, "slots[0].occupiedBy"), "unknown_field");
});

test("diagnóstico lista todos os campos com problema, não só o primeiro", () => {
  const result = validateInteractionProfile(validProfile({ name: "", revision: 0, object: { prefabGuid: "curto", fileId: "x", displayPath: "Bench" } }), { catalog });
  assert.equal(result.valid, false);
  for (const path of ["name", "revision", "object.prefabGuid", "object.fileId", "object.displayPath"]) {
    assert.ok(fieldsOf(result).includes(path), `falta diagnóstico em ${path}`);
  }
  for (const error of result.errors) {
    assert.equal(typeof error.code, "string");
    assert.equal(typeof error.message, "string");
    assert.ok(error.message.length > 0);
  }
});

test("sem catálogo, só a forma é checada (referências ficam para quem tem a lista)", () => {
  assert.equal(validateInteractionProfile(withSlot({ action: { id: "nao_publicada", revision: ACTION_TOKEN } })).valid, true);
});

test("IDs estáveis: newSlotId gera ids distintos e respeita o padrão, sem depender da posição", () => {
  const existing = new Set();
  for (let i = 0; i < 50; i += 1) {
    const id = newSlotId(existing);
    assert.match(id, /^slot_[a-f0-9]{8}$/);
    assert.equal(existing.has(id), false);
    existing.add(id);
  }
});

// --- Referencial: Unity (mão esquerda, +Z frente) ↔ Three.js (mão direita), espelho em X (interaction-frame.js) ----

const NPC_FRAME_TOLERANCE = `posição ${POSITION_TOLERANCE_M} m, rotação ${ROTATION_TOLERANCE_DEG}°`;
const deg = (value) => (value * Math.PI) / 180;
const yaw = (degrees) => [0, Math.sin(deg(degrees) / 2), 0, Math.cos(deg(degrees) / 2)];
const distance = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);

test("conversão de referencial é uma involução: ida e volta devolve o valor original", () => {
  const position = [1.25, -0.5, 3.75];
  assert.deepEqual(unityToThreePosition(unityToThreePosition(position)), position);
  const rotation = quaternionMultiply(yaw(37), [0.2, 0.1, -0.3, 0.9273618495495703]);
  const back = unityToThreeRotation(unityToThreeRotation(rotation));
  rotation.forEach((value, i) => assert.ok(Math.abs(value - back[i]) < 1e-12));
});

test(`duas instâncias transladadas e rotacionadas: ponto de uso coincide entre referenciais (${NPC_FRAME_TOLERANCE})`, () => {
  // Mesmo objeto (mesmo ponto local de uso e de aproximação), duas instâncias em lugares diferentes da ilha.
  const local = { approach: [0.35, 0, 0.9], use: [-0.2, 0.45, 0.1] };
  const instances = [
    { position: [10, 0, 5], rotation: IDENTITY, scale: 1 },
    { position: [-3.2, 0.5, 12.4], rotation: yaw(37), scale: 2.5 },
  ];
  for (const instance of instances) {
    for (const key of ["approach", "use"]) {
      const unityWorld = transformPoint(instance, local[key]);
      const threeInstance = convertTransform(instance);
      const threeLocal = unityToThreePosition(local[key]);
      const threeWorld = transformPoint(threeInstance, threeLocal);
      assert.ok(distance(threeWorld, unityToThreePosition(unityWorld)) <= POSITION_TOLERANCE_M, `${key} fora de ${POSITION_TOLERANCE_M} m`);
    }
  }
});

test(`orientação do uso coincide entre referenciais (${NPC_FRAME_TOLERANCE})`, () => {
  const instance = { position: [-3.2, 0.5, 12.4], rotation: yaw(37), scale: 2.5 };
  const useRotationLocal = yaw(-90);
  const unityWorldRotation = quaternionMultiply(instance.rotation, useRotationLocal);
  const threeWorldRotation = quaternionMultiply(convertTransform(instance).rotation, unityToThreeRotation(useRotationLocal));
  assert.ok(quaternionAngleDegrees(unityToThreeRotation(unityWorldRotation), threeWorldRotation) <= ROTATION_TOLERANCE_DEG);
});

test("frente: +Z da Unity continua +Z no Three.js (espelho em X) e a rotação preserva essa relação em instâncias rotacionadas", () => {
  const forwardUnity = rotateVector(yaw(37), [0, 0, 1]);
  const forwardThree = rotateVector(convertTransform({ position: [0, 0, 0], rotation: yaw(37), scale: 1 }).rotation, [0, 0, 1]);
  // Mesma direção física: o vetor Unity espelhado em X coincide com o vetor Three no referencial convertido.
  assert.ok(distance([-forwardUnity[0], forwardUnity[1], forwardUnity[2]], forwardThree) < 1e-9);
});

test("quaternionAngleDegrees mede o ângulo real entre rotações e trata q e -q como a mesma rotação", () => {
  assert.ok(Math.abs(quaternionAngleDegrees(yaw(30), yaw(30))) < 1e-9);
  assert.ok(Math.abs(quaternionAngleDegrees(yaw(0), yaw(90)) - 90) < 1e-6);
  assert.ok(Math.abs(quaternionAngleDegrees(IDENTITY, [0, 0, 0, -1])) < 1e-6);
});
