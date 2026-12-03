// Perfil de interação v1 (spec 132, FR-001/FR-002): intenção de autoria por slot, sem ocupação transitória.
// Função pura: a mesma validação serve à API (service), ao MCP e aos testes. Erros são { path, code, message }.
// Referencial do perfil: posição e quaternion locais ao SmartObject, frente +Z no Unity (mão esquerda).
// Three.js usa mão direita: a conversão espelha o eixo Z (position [x,y,-z]; quaternion [-x,-y,z,w]),
// então a frente Unity +Z vira -Z no preview. A conversão é involutiva (ida e volta é a mesma função).
import { randomBytes } from "node:crypto";

export const INTERACTION_PROFILE_SCHEMA_VERSION = 1;
// Tolerâncias iniciais (FR-002): a calibrar em Edit/Play Mode; registradas aqui para os testes e o diagnóstico.
export const POSITION_TOLERANCE_M = 0.005;
export const ROTATION_TOLERANCE_DEG = 1;
export const QUATERNION_NORMAL_EPSILON = 1e-3;
export const UNIFORM_SCALE_EPSILON = 1e-6;

export const PROFILE_ID_PATTERN = /^[a-z0-9][a-z0-9_-]{1,63}$/;
export const PREFAB_GUID_PATTERN = /^[a-f0-9]{32}$/;
const FILE_ID_PATTERN = /^-?\d+$/;
const SLOT_ID_PATTERN = /^[A-Za-z][A-Za-z0-9_-]{2,63}$/;

const TOP_FIELDS = ["schemaVersion", "id", "name", "revision", "object", "slots"];
const OBJECT_FIELDS = ["prefabGuid", "fileId", "displayPath", "scale"];
const SLOT_FIELDS = ["slotId", "activityIds", "action", "approach", "use"];

const isFiniteNumber = (value) => typeof value === "number" && Number.isFinite(value);
const isPlainObject = (value) => value !== null && typeof value === "object" && !Array.isArray(value);
// Revisão da ação = token texto publicado (hash da receita/catálogo), não inteiro.
const isActionRevision = (value) => typeof value === "string" && value.trim() !== "";

function fail(errors, path, code, message) {
  errors.push({ path, code, message });
}

function checkUnknownFields(value, allowed, base, errors) {
  for (const key of Object.keys(value)) {
    if (!allowed.includes(key)) fail(errors, base ? `${base}.${key}` : key, "unknown_field", `Campo "${key}" não existe no perfil v1.`);
  }
}

/** Pose local ({ position[3], rotation[4] }): forma, números finitos e quaternion normalizado. */
function checkPose(pose, base, errors) {
  if (!isPlainObject(pose)) {
    fail(errors, base, "slot_incomplete", "Informe position [x, y, z] e rotation [x, y, z, w].");
    return;
  }
  checkUnknownFields(pose, ["position", "rotation"], base, errors);
  const positionOk = Array.isArray(pose.position) && pose.position.length === 3 && pose.position.every(isFiniteNumber);
  const rotationOk = Array.isArray(pose.rotation) && pose.rotation.length === 4 && pose.rotation.every(isFiniteNumber);
  if (!positionOk) fail(errors, `${base}.position`, "slot_incomplete", "Posição local precisa de três números finitos.");
  if (!rotationOk) fail(errors, `${base}.rotation`, "slot_incomplete", "Rotação local precisa de quatro números finitos (quaternion).");
  if (rotationOk) {
    const length = Math.hypot(...pose.rotation);
    if (Math.abs(length - 1) > QUATERNION_NORMAL_EPSILON) {
      fail(errors, `${base}.rotation`, "quaternion_not_normalized", `Quaternion com norma ${length.toFixed(4)}; normalize para 1.`);
    }
  }
}

function checkObject(object, catalog, errors) {
  if (!isPlainObject(object)) {
    fail(errors, "object", "invalid_type", "Objeto interativo obrigatório (prefabGuid, fileId, displayPath).");
    return;
  }
  checkUnknownFields(object, OBJECT_FIELDS, "object", errors);
  if (typeof object.prefabGuid !== "string" || !PREFAB_GUID_PATTERN.test(object.prefabGuid)) {
    fail(errors, "object.prefabGuid", "invalid_guid", "GUID do prefab: 32 caracteres hexadecimais minúsculos.");
  } else if (catalog && !catalog.prefabGuids.includes(object.prefabGuid)) {
    fail(errors, "object.prefabGuid", "reference_missing", "Prefab não encontrado no catálogo de objetos interativos.");
  }
  if (typeof object.fileId !== "string" || !FILE_ID_PATTERN.test(object.fileId)) {
    fail(errors, "object.fileId", "invalid_file_id", "fileID do Unity: texto com dígitos (ex.: 100100000).");
  }
  if (typeof object.displayPath !== "string" || !object.displayPath.startsWith("Assets/") || object.displayPath.length > 200) {
    fail(errors, "object.displayPath", "invalid_display_path", "Caminho de exibição dentro de Assets/.");
  }
  if (object.scale !== undefined) {
    const scale = object.scale;
    const valid = Array.isArray(scale) && scale.length === 3 && scale.every(isFiniteNumber);
    if (!valid) {
      fail(errors, "object.scale", "scale_unsupported", "Escala precisa de três números.");
    } else if (scale.some((value) => value <= 0)) {
      fail(errors, "object.scale", "scale_unsupported", "Escala precisa ser positiva; espelhamento e zero não são suportados.");
    } else if (Math.max(...scale) - Math.min(...scale) > UNIFORM_SCALE_EPSILON * Math.max(...scale)) {
      fail(errors, "object.scale", "scale_unsupported", "Só escala uniforme é suportada (x, y e z iguais).");
    }
  }
}

function checkSlots(slots, catalog, errors) {
  if (!Array.isArray(slots) || slots.length === 0) {
    fail(errors, "slots", "slots_required", "Informe ao menos um slot.");
    return;
  }
  const seen = new Set();
  slots.forEach((slot, index) => {
    const base = `slots[${index}]`;
    if (!isPlainObject(slot)) {
      fail(errors, base, "slot_incomplete", "Slot precisa ser um objeto.");
      return;
    }
    checkUnknownFields(slot, SLOT_FIELDS, base, errors);
    if (typeof slot.slotId !== "string" || !SLOT_ID_PATTERN.test(slot.slotId)) {
      fail(errors, `${base}.slotId`, "slot_incomplete", "slotId obrigatório: letras, números, _ ou -, 3 a 64 caracteres.");
    } else if (seen.has(slot.slotId)) {
      fail(errors, `${base}.slotId`, "slot_duplicate", `slotId "${slot.slotId}" já usado neste perfil.`);
    } else {
      seen.add(slot.slotId);
    }

    const activityIds = Array.isArray(slot.activityIds) && slot.activityIds.length > 0 && slot.activityIds.every((id) => typeof id === "string" && id)
      ? slot.activityIds
      : null;
    if (!activityIds) fail(errors, `${base}.activityIds`, "slot_incomplete", "Informe ao menos uma atividade (texto).");

    let action = null;
    if (!isPlainObject(slot.action) || typeof slot.action.id !== "string" || !isActionRevision(slot.action.revision)) {
      fail(errors, `${base}.action`, "slot_incomplete", "Ação publicada: id e revision (token texto não vazio).");
    } else {
      action = slot.action;
      checkUnknownFields(action, ["id", "revision"], `${base}.action`, errors);
      if (catalog) {
        const published = catalog.actions[action.id];
        if (!published) {
          fail(errors, `${base}.action.id`, "reference_missing", `Ação "${action.id}" não está publicada.`);
          action = null;
        } else if (published.revision == null || String(published.revision) !== action.revision) {
          fail(errors, `${base}.action.revision`, "reference_stale", `Revisão ${action.revision} difere da publicada (${published.revision ?? "ausente"}).`);
        }
      }
    }

    if (activityIds && catalog && action) {
      const published = catalog.actions[action.id];
      activityIds.forEach((activity, position) => {
        const capability = catalog.activityCapabilities[activity];
        if (capability === undefined) {
          fail(errors, `${base}.activityIds[${position}]`, "reference_missing", `Atividade "${activity}" não existe no catálogo.`);
        } else if (published && capability !== published.capability) {
          fail(errors, `${base}.activityIds[${position}]`, "capability_mismatch",
            `Atividade "${activity}" pede "${capability}", mas a ação publicada entrega "${published.capability}".`);
        }
      });
    }

    checkPose(slot.approach, `${base}.approach`, errors);
    checkPose(slot.use, `${base}.use`, errors);
  });
}

/**
 * Valida um perfil v1. `catalog` opcional: { prefabGuids: [], actions: { [id]: { revision (token texto), capability } },
 * activityCapabilities: { [activityId]: capability } }. Sem catálogo, só a forma é checada.
 * Devolve { valid, errors } com todos os campos problemáticos, não só o primeiro.
 */
export function validateInteractionProfile(profile, { catalog = null } = {}) {
  const errors = [];
  if (!isPlainObject(profile)) {
    fail(errors, "", "invalid_type", "O perfil precisa ser um objeto JSON.");
    return { valid: false, errors };
  }
  checkUnknownFields(profile, TOP_FIELDS, "", errors);
  if (profile.schemaVersion !== INTERACTION_PROFILE_SCHEMA_VERSION) {
    fail(errors, "schemaVersion", "schema_version", `schemaVersion deve ser ${INTERACTION_PROFILE_SCHEMA_VERSION}.`);
  }
  if (typeof profile.id !== "string" || !PROFILE_ID_PATTERN.test(profile.id)) {
    fail(errors, "id", "invalid_id", "id: minúsculas, números, _ ou -, 2 a 64 caracteres.");
  }
  if (typeof profile.name !== "string" || !profile.name.trim() || profile.name.length > 80) {
    fail(errors, "name", "invalid_name", "Nome obrigatório, de 1 a 80 caracteres.");
  }
  if (!Number.isInteger(profile.revision) || profile.revision < 1) {
    fail(errors, "revision", "invalid_revision", "revision: inteiro a partir de 1.");
  }
  checkObject(profile.object, catalog, errors);
  checkSlots(profile.slots, catalog, errors);
  return { valid: errors.length === 0, errors };
}

/** Pontos de referencial: Unity → Three.js e de volta (a mesma função, por ser espelhamento em Z). */
// `0 - v` em vez de `-v`: evita -0 em coordenadas nulas (comparações e JSON ficam iguais).
const flip = (value) => 0 - value;

export function unityToThreePosition([x, y, z]) {
  return [x, y, flip(z)];
}

export function unityToThreeRotation([x, y, z, w]) {
  return [flip(x), flip(y), z, w];
}

/** Transformação de objeto ({ position, rotation, scale }) convertida para o referencial Three.js. */
export function convertTransform({ position, rotation, scale = 1 }) {
  return { position: unityToThreePosition(position), rotation: unityToThreeRotation(rotation), scale };
}

/** Produto de quaternions [x, y, z, w] (a × b). */
export function quaternionMultiply(a, b) {
  const [ax, ay, az, aw] = a;
  const [bx, by, bz, bw] = b;
  return [
    aw * bx + ax * bw + ay * bz - az * by,
    aw * by - ax * bz + ay * bw + az * bx,
    aw * bz + ax * by - ay * bx + az * bw,
    aw * bw - ax * bx - ay * by - az * bz,
  ];
}

/** Rotaciona um vetor por um quaternion unitário: q v q*. */
export function rotateVector(q, [vx, vy, vz]) {
  const [x, y, z, w] = q;
  const [px, py, pz] = quaternionMultiply(quaternionMultiply(q, [vx, vy, vz, 0]), [-x, -y, -z, w]);
  return [px, py, pz];
}

/** Ponto local → mundo para uma transformação com escala uniforme. */
export function transformPoint({ position, rotation, scale = 1 }, local) {
  const rotated = rotateVector(rotation, local.map((value) => value * scale));
  return [position[0] + rotated[0], position[1] + rotated[1], position[2] + rotated[2]];
}

/** Ângulo entre rotações, em graus. q e -q são a mesma rotação. */
export function quaternionAngleDegrees(a, b) {
  const dot = Math.abs(a.reduce((sum, value, i) => sum + value * b[i], 0));
  return (2 * Math.acos(Math.min(1, dot)) * 180) / Math.PI;
}

/** Gera um slotId estável e único entre os existentes (não depende da posição do slot na lista). */
export function newSlotId(existing = new Set()) {
  let id;
  do {
    id = `slot_${randomBytes(4).toString("hex")}`;
  } while (existing.has(id));
  return id;
}
