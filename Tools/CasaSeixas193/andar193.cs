// Spec 193: percurso a pé na casa dos Seixas da v3 com o CharacterController do jogador (Play Mode).
var panel = UnityEngine.Object.FindAnyObjectByType<Freyja.Prototype.IslandInterfacePanels>();
if (panel) { try { panel.GetType().GetMethod("Close", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public).Invoke(panel, new object[]{true}); } catch {} await System.Threading.Tasks.Task.Delay(1500); }
var h = GameObject.Find("Ilha v3 — teste/Lotes/Seixas/Construção — Casa_Seixas_193").transform;
var pl = GameObject.Find("PlayerPrototype"); var cc = pl.GetComponent<CharacterController>();
Vector3 W(float x, float y) => h.TransformPoint(new Vector3(x, 0, y));
var route = new (string n, float x, float y)[] {
 ("diante da porta",2.7f,-1.2f),("porta",2.7f,0.3f),("entre a folha e a mesa",2.5f,1.4f),("sala",2.0f,1.4f),("diante do mapa das calhas",0.75f,1.6f),("diante das peças de calha",1.45f,3.3f),
 ("cozinha",3.6f,1.0f),("diante da pia",4.25f,1.0f),("diante do cesto de ovos",4.55f,3.0f),("porta do quintal",5.0f,2.7f),("quintal",6.4f,2.7f),("volta pela porta do quintal",4.6f,2.7f),
 ("diante do fogão",3.95f,3.45f),("atrás das peças de calha",2.3f,3.45f),("lado da caixa",0.6f,3.6f),("pé da escada",0.6f,4.85f),("sobe",4.85f,4.85f),
 ("circulação",4.85f,4.0f),("porta de Osvaldo",4.05f,3.95f),("quarto de Osvaldo",4.05f,3.0f),("diante da mesinha",3.2f,2.9f),("diante da estante",3.4f,0.95f),("pés da cama",4.6f,1.1f),
 ("porta de Osvaldo",4.05f,3.95f),("porta de Dalva",3.0f,4.0f),("quarto de Dalva",2.0f,4.0f),("pés da cama de Dalva",1.0f,2.6f),("diante do baú",2.05f,0.95f),
 ("porta do armário",0.45f,4.0f),("armário (só se vê da porta: deve barrar, como nas casas anteriores)",0.45f,4.9f),("porta do armário",0.45f,4.0f),
 ("VÃO DA ESCADA (deve barrar)",2.0f,4.9f),("porta de Dalva",3.0f,4.0f),("circulação",4.85f,4.0f),("topo da escada",4.85f,4.85f),
 ("desce",0.6f,4.85f),("lado da caixa",0.6f,3.6f),("sala",2.0f,1.4f),("entre a folha e a mesa",2.5f,1.4f),("porta",2.7f,0.3f),("sai",2.7f,-1.2f),
 ("canto esquerdo da frente",-0.6f,-1.2f),("lado esquerdo",-0.6f,6.2f),("fundos",6.5f,6.2f),("lado do quintal",6.5f,-1.2f),("volta à porta",2.7f,-1.2f) };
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
