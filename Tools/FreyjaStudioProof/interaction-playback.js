// Reprodução da ação no ponto de uso (spec 133, T005). Lógica pura: a tela (interaction.js) carrega o PreviewScene.
// Mesma preparação do Composer: itens por segmento (sequenceItemsOf), trecho/velocidade, ciclo e props (scenePrepOf).
// Regras de negócio que ficam aqui: alinhamento do personagem no ponto de uso e aviso de personagem de referência.
// Não escreve no perfil: nenhuma função deste módulo altera o slot recebido. Browser-safe.
import { scenePrepOf, sequenceItemsOf } from "./action-scene-prep.js";
import { propInstancesOf } from "./template-action.js";
import { unityToThreePosition, unityToThreeRotation } from "./interaction-frame.js";
import { hasFullPose } from "./interaction-editor-view.js";

export class InteractionPlaybackError extends Error {
  constructor(code, message) {
    super(message);
    this.name = "InteractionPlaybackError";
    this.code = code;
  }
}

// Ciclo de repetição do Composer por padrão (lifecycleWindow: 3 iterações).
export const PLAYBACK_ITERATION_LIMIT = 3;

/** Identidade `guid:localFileId` (igual ao id de item do catálogo). */
export const identityKey = (ref) => `${ref?.guid}:${ref?.localFileId}`;

/**
 * Alinhamento do personagem: a raiz do rig fica no ponto de uso (posição e quaternion em Three.js). Pose incompleta → null.
 * Só leitura: o slot não muda, e seek/play não usam outra fonte, por isso não deslocam o ponto.
 */
export function alignmentOf(slot) {
  if (!hasFullPose(slot?.use)) return null;
  return {
    position: unityToThreePosition(slot.use.position),
    quaternion: unityToThreeRotation(slot.use.rotation),
  };
}

/** Rig da ação (identidade do personagem que as ações usam). Documento sem rig → null. */
export function actionRigOf(doc) {
  if (!doc?.rig?.guid || doc.rig.localFileId === undefined) return null;
  return { guid: doc.rig.guid, localFileId: doc.rig.localFileId };
}

/**
 * Itens do preview e preparação da ação, a partir do documento e dos itens do catálogo (source catalog).
 * Lança InteractionPlaybackError com o motivo (clip ausente ou não pronto, clip de outro rig, prop sem prévia).
 * Cada chamada devolve planos novos: um plano por instância de prop, sem duplicar nada entre chamadas.
 */
export function playbackPlanOf(doc, catalogItems, { iterationLimit = PLAYBACK_ITERATION_LIMIT } = {}) {
  const items = Array.isArray(catalogItems) ? catalogItems : [];
  if (!doc?.segments?.length) throw new InteractionPlaybackError("action_empty", "A ação não tem segmentos para reproduzir.");
  const rig = actionRigOf(doc);
  if (!rig) throw new InteractionPlaybackError("action_rig_missing", "A ação não informa o rig.");

  const clipItemOf = (segment) => {
    const clip = items.find((item) => item.type === "animation" && item.id === identityKey(segment.clip));
    if (!clip) throw new InteractionPlaybackError("clip_missing", `Clip ${identityKey(segment.clip)} não está no catálogo da geração atual.`);
    if (clip.status !== "ready") throw new InteractionPlaybackError("clip_not_ready", `Clip "${clip.name ?? clip.id}" não está pronto.`);
    if (clip.character?.guid !== rig.guid || clip.character?.localFileId !== rig.localFileId || clip.rigSignature !== doc.rig.signature) {
      throw new InteractionPlaybackError("clip_other_rig", `Clip "${clip.name ?? clip.id}" não pertence ao rig da ação.`);
    }
    return clip;
  };

  const propPreviewPathOf = (instance) => {
    const prop = items.find((item) => item.type === "prop" && item.id === identityKey(instance.asset));
    if (!prop?.previewPath || prop.status !== "ready") {
      throw new InteractionPlaybackError("prop_missing", "O prop da ação não tem prévia publicada na geração atual.");
    }
    return prop.previewPath;
  };

  const timingItems = sequenceItemsOf(doc, clipItemOf);
  const prep = scenePrepOf(doc, { items: timingItems, propPreviewPathOf, iterationLimit });
  return { rig, items: timingItems, prep, propCount: propInstancesOf(doc).length };
}

/**
 * Aviso do personagem de referência. A troca não altera o perfil; o preview usa o rig da ação, então um personagem
 * diferente gera alerta de proporção/aproximação (alerta de autoria, não colisão). Sem escolha ou sem rig: null.
 */
export function referenceCharacterNotice({ selectedModel, actionRig } = {}) {
  if (!selectedModel) return null;
  if (!actionRig) return "Sem ação carregada: a proporção e a aproximação do personagem não podem ser conferidas.";
  const same = selectedModel.guid === actionRig.guid && selectedModel.localFileId === actionRig.localFileId;
  if (same) return null;
  return "Alerta de autoria: o personagem de referência não é o rig da ação. A reprodução usa o rig da ação; " +
    "confira proporção e aproximação. O perfil não mudou.";
}

/** Rótulo do tempo do scrub: segundos com duas casas (vírgula decimal). */
export function scrubLabel(seconds, duration) {
  const format = (value) => (Number.isFinite(value) ? value : 0).toFixed(2).replace(".", ",");
  return `${format(seconds)} / ${format(duration)} s`;
}
