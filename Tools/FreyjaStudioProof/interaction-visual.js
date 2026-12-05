// Malha do objeto interativo (spec 133, T005b). Browser-safe e puro (sem node:* e sem DOM).
// Campo opcional do catálogo exportado pelo Unity: interactionObjects[].visual = { glb, localPosition[3], localRotation[4] },
// onde o transform é o do visual no referencial local do objeto (Unity). Sem o campo, a tela mostra só os bounds e um aviso.
// Caminho do GLB: relativo à raiz de previews/, sem barra inicial nem "..", servido pela rota existente /api/preview/.
import { unityToThreePosition, unityToThreeRotation } from "./interaction-frame.js";

const SAFE_GLB_PATH = /^(?!\/)(?!.*(?:^|\/)\.\.(?:\/|$))[A-Za-z0-9_.\-/]+\.glb$/;
const isVector = (value, length) => Array.isArray(value) && value.length === length && value.every(Number.isFinite);

/**
 * Visual de um objeto do catálogo. Devolve { status: "ok", glb, position[3], rotation[4] } (já no Three.js),
 * { status: "absent", reason } quando o catálogo não traz o campo, ou { status: "invalid", reason }.
 */
export function visualOf(record) {
  const visual = record?.visual;
  // JsonUtility do Unity grava string nula como "": sem GLB servível o campo conta como ausente.
  if (visual === undefined || visual === null || visual.glb === "" || visual.glb == null) {
    return { status: "absent", reason: "Catálogo sem visual.glb: a malha do objeto não aparece (só bounds). Exporte o visual pelo Unity." };
  }
  if (typeof visual.glb !== "string" || !SAFE_GLB_PATH.test(visual.glb)) {
    return { status: "invalid", reason: "visual.glb precisa ser um caminho relativo a previews/, terminado em .glb." };
  }
  if (!isVector(visual.localPosition, 3) || !isVector(visual.localRotation, 4)) {
    return { status: "invalid", reason: "visual.localPosition (3 números) e visual.localRotation (4 números) são obrigatórios." };
  }
  return {
    status: "ok",
    glb: visual.glb,
    position: unityToThreePosition(visual.localPosition),
    rotation: unityToThreeRotation(visual.localRotation),
  };
}

/** Caminho do GLB na rota /api/preview/ (um segmento codificado por barra). */
export function visualUrlOf(glb) {
  return "/api/preview/" + glb.split("/").map(encodeURIComponent).join("/");
}

/**
 * Servidor: o objeto do catálogo que declara `requested` como visual.glb válido, ou null.
 * Só caminhos declarados no catálogo são servidos; `hash` (opcional, SHA-256 do arquivo) é conferido pelo chamador.
 */
export function publishedVisualOf(objects, requested) {
  if (typeof requested !== "string" || !SAFE_GLB_PATH.test(requested)) return null;
  const record = (Array.isArray(objects) ? objects : []).find((entry) => entry?.visual?.glb === requested && visualOf(entry).status === "ok");
  return record ?? null;
}
