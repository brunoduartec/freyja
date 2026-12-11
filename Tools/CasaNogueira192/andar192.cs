// Spec 192: percurso a pé na casa dos Nogueira da v3 com o CharacterController do jogador (Play Mode).
var panel = UnityEngine.Object.FindAnyObjectByType<Freyja.Prototype.IslandInterfacePanels>();
if (panel) { try { panel.GetType().GetMethod("Close", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public).Invoke(panel, new object[]{true}); } catch {} await System.Threading.Tasks.Task.Delay(1500); }
var h = GameObject.Find("Ilha v3 — teste/Lotes/Nogueira/Construção — Casa_Nogueira_192").transform;
var pl = GameObject.Find("PlayerPrototype"); var cc = pl.GetComponent<CharacterController>();
Vector3 W(float x, float y) => h.TransformPoint(new Vector3(x, 0, y));
var route = new (string n, float x, float y)[] {
 ("diante da porta",2.7f,-1.2f),("porta",2.7f,0.3f),("sala",2.7f,1.3f),("diante do aparador",1.05f,1.15f),("sala",2.7f,2.0f),
 ("diante da pia",4.2f,2.4f),("diante do fogão",4.1f,3.95f),("diante do cesto de pão",4.4f,4.7f),("atrás da mesa",2.3f,4.5f),("diante do sofá",1.35f,4.35f),
 ("pé da escada",1.0f,5.9f),("pé da escada",0.55f,6.65f),("sobe",4.8f,6.65f),("circulação",4.8f,5.0f),("porta de Rita",4.3f,4.95f),("quarto de Rita",3.4f,4.95f),
 ("diante da mesa de Rita",3.5f,4.65f),("entre cama e mesa",2.0f,4.8f),("diante dos cadernos",0.8f,4.4f),("porta do armário",0.45f,5.95f),("armário (só se vê da porta: deve barrar, como nas casas anteriores)",0.45f,6.75f),("porta do armário",0.45f,5.95f),
 ("VÃO DA ESCADA (deve barrar)",2.0f,6.75f),("quarto de Rita",2.0f,4.8f),("porta de Rita",4.3f,4.95f),("circulação",4.8f,4.95f),("circulação",4.8f,3.95f),
 ("porta do casal",4.8f,3.55f),("quarto do casal",4.5f,3.0f),("diante do despertador",3.7f,2.95f),("pés da cama",4.2f,1.2f),("frente do quarto",1.0f,1.0f),("diante do guarda-roupa",0.85f,2.6f),
 ("frente do quarto",1.0f,1.0f),("quarto do casal",4.5f,2.9f),("porta do casal",4.8f,3.55f),("circulação",4.8f,5.5f),("topo da escada",4.8f,6.65f),
 ("desce",0.55f,6.65f),("pé da escada",0.9f,5.8f),("atrás da mesa",2.3f,4.6f),("entre mesa e pia",3.5f,3.2f),("sala",2.7f,1.5f),("porta",2.7f,0.3f),("sai",2.7f,-1.2f),
 ("canto esquerdo da frente",-0.45f,-1.2f),("lado esquerdo",-0.45f,7.6f),("fundos",5.85f,7.6f),("lado direito (padaria)",5.85f,-1.2f),("volta à porta",2.7f,-1.2f) };
var s0 = W(route[0].x, route[0].y); if (Physics.Raycast(s0 + Vector3.up * 30, Vector3.down, out var g0, 60f, ~0, QueryTriggerInteraction.Ignore)) s0 = g0.point + Vector3.up * 0.1f;
cc.enabled = false; pl.transform.position = s0; cc.enabled = true; Physics.SyncTransforms();
var sb = new System.Text.StringBuilder(); int fails = 0;
foreach (var (n, x, y) in route) {
  var target = new Vector3(x, 0, y);
  for (int i = 0; i < 900; i++) { var lp = h.InverseTransformPoint(pl.transform.position); var d = target - new Vector3(lp.x, 0, lp.z); if (d.magnitude < 0.08f) break; cc.Move(h.TransformDirection(d.normalized) * 2f / 60f + Vector3.down * 0.15f); }
  var e = h.InverseTransformPoint(pl.transform.position); bool ok = new Vector2(e.x - x, e.z - y).magnitude < 0.15f; if (!ok && !n.Contains("deve")) fails++;
  sb.Append($"{n} ({x},{y}): alt {e.y:F2} {(ok ? "ok" : $"PAROU em ({e.x:F2},{e.z:F2})")}\n");
}
return (fails == 0 ? "PASSOU" : $"FALHOU em {fails}") + "\n" + sb;
