// Spec 194: percurso a pé na casa de Raul e Nina Marçal da v3 com o CharacterController do jogador (Play Mode).
var panel = UnityEngine.Object.FindAnyObjectByType<Freyja.Prototype.IslandInterfacePanels>();
if (panel) { try { panel.GetType().GetMethod("Close", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public).Invoke(panel, new object[]{true}); } catch {} await System.Threading.Tasks.Task.Delay(1500); }
var h = GameObject.Find("Ilha v3 — teste/Lotes/Marçal (Raul)/Construção — Casa_Marcal_Raul_194").transform;
var pl = GameObject.Find("PlayerPrototype"); var cc = pl.GetComponent<CharacterController>();
Vector3 W(float x, float y) => h.TransformPoint(new Vector3(x, 0, y));
var route = new (string n, float x, float y)[] {
 ("diante da porta",2.7f,-1.6f),("sob a varanda",2.7f,-0.6f),("porta",2.7f,0.3f),("entre a folha e a mesa",2.6f,1.4f),("diante da estante",0.85f,1.3f),
 ("atrás da cadeira",1.0f,3.3f),("entre mesa e fogão",3.8f,3.3f),("diante do fogão",4.1f,2.75f),("diante da pia",4.1f,1.57f),("frente da mesa",2.3f,1.5f),
 ("fundo da sala",3.5f,3.6f),("lado da escada",0.6f,3.6f),("pé da escada",0.6f,4.85f),("sobe",4.85f,4.85f),
 ("circulação",4.85f,4.0f),("porta de Nina",4.05f,3.95f),("quarto de Nina",3.9f,3.0f),("diante da caixa com cadeado",3.2f,2.6f),("meio do quarto",3.9f,1.2f),
 ("diante da mesinha",3.33f,1.0f),("porta da varanda",4.5f,0.3f),("varanda",4.5f,-0.4f),("varanda diante do varal",3.1f,-0.3f),("diante das cadeiras",1.15f,-0.32f),
 ("varanda",4.5f,-0.4f),("porta da varanda",4.5f,0.3f),("meio do quarto",3.9f,1.2f),("quarto de Nina",3.9f,3.0f),("porta de Nina",4.05f,3.95f),
 ("circulação",3.6f,4.0f),("porta de Raul",3.0f,4.0f),("quarto de Raul",2.0f,4.0f),("diante do baú",1.35f,2.85f),("pés da cama",1.6f,2.3f),("diante do macacão",2.0f,1.0f),
 ("quarto de Raul",2.0f,3.6f),("porta do armário",0.45f,4.0f),("armário (só se vê da porta: deve barrar, como nas casas anteriores)",0.45f,4.9f),("porta do armário",0.45f,4.0f),
 ("VÃO DA ESCADA (deve barrar)",2.0f,4.9f),("porta de Raul",3.0f,4.0f),("circulação",4.85f,4.0f),("topo da escada",4.85f,4.85f),
 ("desce",0.6f,4.85f),("lado da escada",0.6f,3.6f),("atrás da cadeira",1.0f,3.3f),("diante da estante",0.85f,1.3f),("entre a folha e a mesa",2.6f,1.4f),("porta",2.7f,0.3f),("sai",2.7f,-1.6f),
 ("canto esquerdo da frente",-0.7f,-1.8f),("lado esquerdo",-0.7f,6.1f),("fundos",6.1f,6.1f),("lado direito",6.1f,-1.8f),("volta à porta",2.7f,-1.8f) };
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
