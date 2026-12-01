// Conversão única template → ação (spec 129). Puro: sem DOM nem three.js.
// A mesma regra do ToolUseTemplate.AttachProp (Unity) e da tela Template; os vetores estão em template-fit.test.mjs
// e são repetidos no teste Edit Mode (T004).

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
