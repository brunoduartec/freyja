// Spec 238: mede rotas e o caminho de cada lance na malha salva, sem gerar waypoints. Uso: sed "s|__SAIDA__|<abs>.json|" rotas.cs > tmp.cs; unity command script.eval --file tmp.cs (Edit Mode).
var raiz = GameObject.Find("Ilha v3 — teste").transform;
var rede = raiz.GetComponentsInChildren<Freyja.Prototype.IslandWaypointNetwork>(true).First();
var propriedade = new SerializedObject(rede).FindProperty("navigation");
var dados = (UnityEngine.AI.NavMeshData)propriedade.objectReferenceValue;
UnityEngine.AI.NavMesh.RemoveAllNavMeshData();
var instancia = UnityEngine.AI.NavMesh.AddNavMeshData(dados);
var setup = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("IslandWaypointSetup")).First(t => t != null);
var est = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
var measure = setup.GetMethod("Measure", est);
int walkable = System.Convert.ToInt32(setup.GetField("Walkable", est).GetValue(null));
var terreno = raiz.Find("Terreno v3 (heightmap)").GetComponent<Terrain>();
var pontos = new System.Collections.Generic.Dictionary<string, Vector3>();
var grupos = new System.Collections.Generic.Dictionary<string, string>();
foreach (var g in new[] { "Destinos principais", "Acessos", "Áreas isoladas" })
    foreach (Transform p in rede.transform.Find(g)) { pontos[p.name] = p.position; grupos[p.name] = g; }
var rotas = new Newtonsoft.Json.Linq.JArray();
int completas = 0;
foreach (var de in pontos.Keys)
    foreach (var para in new[] { "Largo", "Praia", "Cais" })
    {
        if (de == para || !pontos.ContainsKey(para)) continue;
        var r = measure.Invoke(null, new object[] { de, pontos[de], para, pontos[para], terreno });
        var status = (string)r.GetType().GetField("status").GetValue(r);
        var comp = (float)r.GetType().GetField("length").GetValue(r);
        if (status == "PathComplete") completas++;
        rotas.Add(new Newtonsoft.Json.Linq.JObject { ["de"] = de, ["para"] = para, ["grupo"] = grupos[de], ["status"] = status, ["m"] = System.Math.Round(comp, 2) });
    }
var lances = new (string n, float ax, float ay, float az, float bx, float by, float bz)[] {
    ("rota_fundos 6",411,19.3f,36.5f,412.5f,22.6f,42.5f), ("rota_fundos 1",384.5f,13.9f,25,384.5f,18.2f,32), ("rota_fundos 3",398.5f,17,32.5f,399.5f,19.1f,36),
    ("igreja_ruina 0",405.5f,11.2f,16,405.5f,14.4f,24), ("largo_norte 1",394.9f,7.4f,5.8f,393.9f,8.6f,7.4f), ("largo_norte 2",393.9f,8.6f,7.4f,389,10.8f,8.5f),
    ("largo_norte 6",378,13.4f,19.5f,375.5f,15.3f,23.5f), ("trilha_oeste 3",356,11,6,359,14.9f,15.9f), ("trilha_leste 0",429.8f,14.4f,38.4f,414.5f,24,45.5f),
    ("largo_igreja 1",405.5f,6.9f,5,405.5f,11.2f,16) };
var ls = new Newtonsoft.Json.Linq.JArray();
foreach (var l in lances)
{
    var a = new Vector3(l.ax, l.ay, l.az); var b = new Vector3(l.bx, l.by, l.bz);
    var o = new Newtonsoft.Json.Linq.JObject { ["lance"] = l.n, ["reta_m"] = System.Math.Round(new Vector2(b.x - a.x, b.z - a.z).magnitude, 2) };
    if (!UnityEngine.AI.NavMesh.SamplePosition(a, out var ha, 1.5f, walkable) || !UnityEngine.AI.NavMesh.SamplePosition(b, out var hb, 1.5f, walkable)) { o["status"] = "extremo fora da malha"; ls.Add(o); continue; }
    var path = new UnityEngine.AI.NavMeshPath(); UnityEngine.AI.NavMesh.CalculatePath(ha.position, hb.position, walkable, path);
    float len = 0, max = 0;
    var eixo = new Vector2(b.x - a.x, b.z - a.z);
    for (int i = 1; i < path.corners.Length; i++)
    {
        var p = path.corners[i - 1]; var q = path.corners[i]; len += Vector3.Distance(p, q);
        for (int k = 0; k <= 20; k++)
        {
            var s = Vector3.Lerp(p, q, k / 20f); var v = new Vector2(s.x - a.x, s.z - a.z);
            var t = Mathf.Clamp01(Vector2.Dot(v, eixo) / eixo.sqrMagnitude); max = Mathf.Max(max, (v - eixo * t).magnitude);
        }
    }
    o["status"] = path.status.ToString(); o["caminho_m"] = System.Math.Round(len, 2); o["max_do_eixo_m"] = System.Math.Round(max, 2);
    ls.Add(o);
}
var rel = new Newtonsoft.Json.Linq.JObject { ["pontos"] = pontos.Count, ["rotas_completas"] = completas, ["rotas"] = rotas, ["lances"] = ls };
System.IO.File.WriteAllText("__SAIDA__", rel.ToString());
instancia.Remove();
foreach (var n in Object.FindObjectsByType<Freyja.Prototype.IslandWaypointNetwork>(FindObjectsSortMode.None)) if (n.enabled) { n.enabled = false; n.enabled = true; }
return $"pontos={pontos.Count} rotas={rotas.Count} completas={completas} :: " + ls.ToString(Newtonsoft.Json.Formatting.None);
