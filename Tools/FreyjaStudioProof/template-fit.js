// Conversão única template → ação (spec 129). Puro: sem DOM nem three.js.
// A mesma regra do ToolUseTemplate.AttachProp (Unity) e da tela Template; os vetores estão em template-fit.test.mjs
// e são repetidos no teste Edit Mode (T004).
import { PROP_MAX_INSTANCES } from "./action-event-state.js";

/**
 * O template guarda o ajuste em metros no referencial da mão (tamanho 1 = tamanho real do prop).
 * Ossos de rigs Mixamo têm escala ~100 em relação ao personagem; estas funções convertem entre
 * o template e o transform local do osso, dividindo/multiplicando pela escala relativa da mão.
 * O pivô é em metros do próprio prop: não se divide pela escala da mão.
 */
export function templateToFit(transform, handScale) {
  const scale = handScale > 0 ? handScale : 1;
  return {
    localPosition: transform.localPosition.map((value) => value / scale),
    localRotation: [...transform.localRotation],
    localScale: transform.localScale.map((value) => value / scale),
    localPivot: [...(transform.localPivot ?? [0, 0, 0])],
  };
}

export function boneLocalToTemplate(transform, handScale) {
  const scale = handScale > 0 ? handScale : 1;
  return {
    localPosition: transform.localPosition.map((value) => value * scale),
    localRotation: [...transform.localRotation],
    localScale: transform.localScale.map((value) => value * scale),
    localPivot: [...(transform.localPivot ?? [0, 0, 0])],
  };
}

/** Clip em loop só entra na fase Execução (tocado uma vez por iteração, spec 114/129). */
export function clipLoopAllowed(loop, phase) {
  return loop !== true || phase === "execute";
}

/** Origem gravada no segmento e no prop: referência ao template e à revisão copiada. */
export function createTemplateSource(template) {
  return { kind: "tooluse", templateId: template.id, revision: template.revision };
}

/** Compara a origem gravada com o template atual: "none" sem origem, "missing" se o template sumiu. */
export function templateSourceStatus(source, template) {
  if (!source) return "none";
  if (!template) return "missing";
  return template.revision === source.revision ? "current" : "changed";
}

/**
 * Escala da mão relativa ao personagem: escala mundial X do osso dividida pela do corpo (spec 129).
 * Mesma conta usada pela tela Template; o Studio mede na prévia já carregada.
 */
export function handScaleOf(boneWorldScaleX, bodyWorldScaleX) {
  return boneWorldScaleX / (bodyWorldScaleX || 1);
}

/**
 * Planeja "Adicionar template" na aba Ação. Puro: não lê a prévia nem a API.
 * mode: "clip-prop" (segmento + prop), "prop" (só o prop) ou "clip" (só o clip, usado na recusa de prop diferente).
 * Devolve { ok:false, message, offerClipOnly? } ou { ok:true, clip, prop, source }.
 */
export function planTemplateAddition({ template, animation, draftProp, draftProps, mode, phase, handScale }) {
  const wantsClip = mode !== "prop";
  const wantsProp = mode !== "clip";
  const source = createTemplateSource(template);
  if (wantsClip && !clipLoopAllowed(animation.loop, phase)) {
    return { ok: false, message: "Animação em loop só é aceita na fase Execução: ela toca uma vez por iteração." };
  }
  // Spec 119: cada instância tem uma mão. Template de outra mão entra como nova instância (até 3); a mesma mão
  // com o mesmo prop reaproveita a instância; a mesma mão com outro prop é recusada (oferta: só o clip).
  const existing = draftProps ?? (draftProp ? [draftProp] : []);
  const propId = `${template.prop.guid}:${template.prop.localFileId}`;
  const handName = template.hand === "LeftHand" ? "esquerda" : "direita";
  let instance = null;
  if (wantsProp) {
    const sameHand = existing.find((item) => item.anchor?.semanticId === template.hand);
    if (sameHand && `${sameHand.asset.guid}:${sameHand.asset.localFileId}` !== propId) {
      return {
        ok: false, offerClipOnly: true,
        message: `A mão ${handName} já tem outro prop nesta ação: use só o clip deste template ou escolha outra mão.`,
      };
    }
    if (!sameHand && existing.length >= PROP_MAX_INSTANCES) {
      return { ok: false, offerClipOnly: true, message: `A ação já tem ${PROP_MAX_INSTANCES} props: use só o clip deste template.` };
    }
    instance = sameHand ? { replaceId: sameHand.id } : { newInstance: existing.length > 0 };
  }
  const nodePath = animation.bones?.find((bone) => bone.semanticId === template.hand)?.nodePath;
  if (wantsProp && !nodePath) return { ok: false, message: "A animação deste template não tem a mão escolhida." };
  const prop = wantsProp ? {
    asset: { guid: template.prop.guid, localFileId: template.prop.localFileId },
    anchor: { semanticId: template.hand, nodePath },
    fit: templateToFit(template, handScale),
    source,
  } : null;
  return { ok: true, clip: wantsClip ? { phase } : null, prop, source, instance };
}

/** "Manter": a cópia continua como está e passa a ser a revisão atual do template (spec 129, T006). */
export function keepTemplateSource(source, template) {
  return { ...source, revision: template.revision };
}

/**
 * Escala da mão do rig, exportada pelo catálogo do Unity (spec 129, T007). null se o modelo não tiver o campo
 * (catálogo antigo): nesse caso o navegador usa a medição da prévia como reserva.
 */
export function catalogHandScale(items, character, hand) {
  const model = (items ?? []).find((item) => item.type === "model" && item.status === "ready" &&
    item.guid === character?.guid && item.localFileId === character?.localFileId);
  const value = hand === "LeftHand" ? model?.leftHandScale : model?.handScale;
  return Number(value) > 0 ? Number(value) : null;
}
