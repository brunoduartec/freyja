// Estado puro da tela de templates de ferramenta (sem DOM nem three.js), para testes.

export const IDENTITY_TRANSFORM = Object.freeze({
  localPosition: [0, 0, 0],
  localRotation: [0, 0, 0, 1],
  localScale: [1, 1, 1],
  localPivot: [0, 0, 0],
});

const round = (value) => Math.round(value * 1e6) / 1e6;

export function emptyDraft(library) {
  return {
    file: null,
    etag: null,
    id: null,
    name: "",
    animationId: library?.animations?.[0]?.id ?? "",
    propId: library?.props?.[0]?.id ?? "",
    hand: "RightHand",
    ...structuredClone(IDENTITY_TRANSFORM),
  };
}

export function draftFromTemplate(file, etag, document) {
  return {
    file,
    etag,
    id: document.id,
    name: document.name,
    animationId: document.animationId,
    propId: document.propId,
    hand: document.hand,
    localPosition: [...document.localPosition],
    localRotation: [...document.localRotation],
    localScale: [...document.localScale],
    localPivot: [...(document.localPivot ?? [0, 0, 0])],
  };
}

/** Parte do rascunho que vai para o arquivo; usada para salvar e para detectar alteração. */
export function savePayload(draft) {
  return {
    id: draft.id ?? undefined,
    name: draft.name.trim(),
    animationId: draft.animationId,
    propId: draft.propId,
    hand: draft.hand,
    localPosition: draft.localPosition.map(round),
    localRotation: draft.localRotation.map(round),
    localScale: draft.localScale.map(round),
    localPivot: draft.localPivot.map(round),
  };
}

export function isDirty(draft, saved) {
  if (!saved) return Boolean(draft.name.trim()) || draft.localPosition.some(Boolean) ||
    draft.localScale.some((value) => value !== 1) || draft.localRotation[3] !== 1 ||
    draft.localPivot.some(Boolean);
  return JSON.stringify(savePayload(draft)) !== JSON.stringify(savePayload(saved));
}

/**
 * O template guarda o ajuste em metros no referencial da mão (tamanho 1 = tamanho real do prop).
 * Ossos de rigs Mixamo têm escala ~100 em relação ao personagem; estas funções convertem entre
 * o template e o transform local do osso, dividindo/multiplicando pela escala relativa da mão.
 */
export function templateToBoneLocal(transform, handScale) {
  const scale = handScale > 0 ? handScale : 1;
  return {
    localPosition: transform.localPosition.map((value) => value / scale),
    localRotation: [...transform.localRotation],
    localScale: transform.localScale.map((value) => value / scale),
    // O pivô é em metros do próprio prop, não do referencial da mão: não se divide pela escala.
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

/** Encontra o osso da mão escolhida na animação preparada. */
export function handBone(animation, hand) {
  const semantic = hand === "LeftHand" ? "LeftHand" : "RightHand";
  return animation?.bones?.find((bone) => bone.semanticId === semantic) ?? null;
}

export function canSave(draft, library) {
  if (!draft.name.trim()) return "Dê um nome ao template.";
  if (!library?.animations?.some((item) => item.id === draft.animationId)) return "Escolha uma animação.";
  if (!library?.props?.some((item) => item.id === draft.propId)) return "Escolha um prop.";
  const animation = library.animations.find((item) => item.id === draft.animationId);
  if (!handBone(animation, draft.hand)) return "Esta animação não tem a mão escolhida.";
  return "";
}
