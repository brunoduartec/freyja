using System;
using System.Linq;
using UnityEngine;
// Reposiciona a câmera de detalhe sobre a vara (renderers do prop) nos dois personagens e devolve posições para conferência.
var t = GameObject.Find("Ivo_Template"); var a = GameObject.Find("Ivo_Acao");
if (t == null || a == null) return "ERRO: atores de teste ausentes";
Bounds Bnd(GameObject g)
{
    var rs = g.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && r.gameObject.name != "" && (r.transform.root != null)).ToArray();
    var rod = rs.Where(r => r.name.IndexOf("rod", StringComparison.OrdinalIgnoreCase) >= 0 || r.name.IndexOf("vara", StringComparison.OrdinalIgnoreCase) >= 0 || r.name.IndexOf("fish", StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
    var use = rod.Length > 0 ? rod : rs;
    var b = use[0].bounds; foreach (var r in use) b.Encapsulate(r.bounds); return b;
}
var bt = Bnd(t); var ba = Bnd(a);
var cam = GameObject.Find("U1 Camera Detalhe");
var c = bt.center;
var offsetA = ba.center - bt.center;
cam.transform.position = c + new Vector3(0.0f, 0.1f, 0.9f);
cam.transform.LookAt(c);
return $"detalhe centro template={bt.center} extensao={bt.size} · acao={ba.center} extensao={ba.size} · deslocamento centros={offsetA} · cam={cam.transform.position}";
