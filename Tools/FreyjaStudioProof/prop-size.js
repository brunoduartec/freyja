// Limite de tamanho do prop nos templates (spec 125): o prop nunca fica maior que o personagem.
// Usado pela tela Template, pelo servidor e pelo painel de configurações; sem DOM nem three.js.

/** Diagonal da caixa do prop em metros (conservadora: cobre props inclinados dentro da caixa). */
export function propDiagonalMeters(dimensions) {
  if (!Array.isArray(dimensions) || dimensions.length !== 3 || !dimensions.every((value) => Number.isFinite(value) && value >= 0)) return 0;
  return Math.hypot(...dimensions);
}

/** Maior escala de template que mantém o prop ≤ altura do personagem. Sem dados, não limita. */
export function maxTemplateScale(dimensions, heightMeters) {
  const diagonal = propDiagonalMeters(dimensions);
  if (!(diagonal > 0) || !(Number.isFinite(heightMeters) && heightMeters > 0)) return Infinity;
  return heightMeters / diagonal;
}

/** Escala uniforme travada no limite: devolve [s, s, s]. */
export function clampTemplateScale(scale, max) {
  const values = Array.isArray(scale) ? scale : [scale, scale, scale];
  const current = Math.max(...values.map(Number));
  const uniform = Number.isFinite(max) ? Math.min(current, max) : current;
  return [uniform, uniform, uniform];
}

/** Tamanho final do prop e porcentagem da altura do personagem, para mostrar ao autor. */
export function propSizeReport(dimensions, scale, heightMeters) {
  const values = Array.isArray(scale) ? scale : [scale, scale, scale];
  const meters = propDiagonalMeters(dimensions) * Math.max(...values.map(Number));
  return { meters, percent: heightMeters > 0 ? (meters / heightMeters) * 100 : NaN };
}
