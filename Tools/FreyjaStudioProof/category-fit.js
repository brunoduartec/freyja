// Categoria de pega (spec 219). Puro: sem DOM nem three.js. Coordenadas Unity, em metros no referencial da mão.
// categoria: pose da alça na mão (position, rotation). objeto: ponto de pega g e orientação G no prop, tamanho s.
// Prop na mão: R = c_R · G⁻¹ ; p = c_p − R·(s ⊙ g) ; pivô = g (mesma conta do ToolUseTemplate.AttachProp).

const multiply = ([ax, ay, az, aw], [bx, by, bz, bw]) => [
  aw * bx + ax * bw + ay * bz - az * by,
  aw * by - ax * bz + ay * bw + az * bx,
  aw * bz + ax * by - ay * bx + az * bw,
  aw * bw - ax * bx - ay * by - az * bz,
];
const invert = ([x, y, z, w]) => [-x, -y, -z, w];
const normalize = (q) => { const length = Math.hypot(...q) || 1; return q.map((value) => value / length); };
const rotate = (q, [x, y, z]) => multiply(multiply(q, [x, y, z, 0]), invert(q)).slice(0, 3);

export function composeFit(category, object) {
  const rotation = normalize(multiply(normalize(category.rotation), invert(normalize(object.rotation))));
  const offset = rotate(rotation, object.point.map((value) => value * object.scale));
  return {
    localPosition: category.position.map((value, i) => value - offset[i]),
    localRotation: rotation,
    localScale: [object.scale, object.scale, object.scale],
    localPivot: [...object.point],
  };
}

/** Ajuste na prévia mexendo na categoria: o objeto fica como está. */
export function categoryFromFit(fit, object) {
  const rotation = normalize(fit.localRotation);
  const offset = rotate(rotation, object.point.map((value) => value * fit.localScale[0]));
  return {
    position: fit.localPosition.map((value, i) => value + offset[i]),
    rotation: normalize(multiply(rotation, normalize(object.rotation))),
  };
}

/** Ajuste na prévia mexendo no objeto: a categoria fica como está. */
export function objectFromFit(fit, category) {
  const rotation = normalize(fit.localRotation);
  const scale = fit.localScale[0];
  const local = rotate(invert(rotation), category.position.map((value, i) => value - fit.localPosition[i]));
  return {
    point: local.map((value) => value / scale),
    rotation: normalize(multiply(invert(rotation), normalize(category.rotation))),
    scale,
  };
}
