// Spec 238: Nilo anda encostado por fora de cada muro (contornando as quinas) e empurra de frente dos dois lados.
if (!EditorApplication.isPlaying) return "fora do Play Mode";
var repo = System.IO.Directory.GetParent(Application.dataPath).Parent.FullName;
var j = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(repo + "/Source/Blender/Escadas/muros.json"));
var nilo = Object.FindObjectsByType<Freyja.Prototype.CaisCameraRig>(FindObjectsSortMode.None)[0].Target;
var ctl = nilo.GetComponent<Freyja.Prototype.CaisPlayerController>();
var olhar = new GameObject("olhar 238").transform; var camAntes = ctl.CameraTransform; var antes = ctl.ControlEnabled; var posAntes = nilo.position; var rotAntes = nilo.rotation;
var priv = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var paineis = Object.FindFirstObjectByType<Freyja.Prototype.IslandInterfacePanels>();
if (paineis) typeof(Freyja.Prototype.IslandInterfacePanels).GetMethod("Close", priv).Invoke(paineis, new object[] { true });
ctl.CameraTransform = olhar; ctl.ControlEnabled = true;
const float dt = 1f / 60f;
var rel = new System.Text.StringBuilder();
// __ANTIGOS__ = true troca, só neste Play Mode, os muros de pedra pelos Wall_2m de antes (comparação).
var grupoMuros = GameObject.Find("Ilha v3 — teste").transform.Find("Muros de arrimo");
if (__ANTIGOS__) { var cenas = j["muros"].Select(m => (string)m["cena"]).ToArray(); foreach (Transform w in grupoMuros) { if (w.name.StartsWith("Muro de pedra ")) w.gameObject.SetActive(false); else if (cenas.Contains(w.name)) w.gameObject.SetActive(true); } Physics.SyncTransforms(); }
System.Func<Vector3, Vector3, string> junto = (p, dir) => string.Join(",", Physics.OverlapSphere(p + Vector3.up * 0.6f + dir.normalized * 0.4f, 0.35f, ~0, QueryTriggerInteraction.Ignore).Where(c => !c.transform.IsChildOf(nilo)).Select(c => c.transform.parent ? c.transform.parent.name + "/" + c.name : c.name).Distinct());
System.Func<Vector3, float> chao = p => { foreach (var h in Physics.RaycastAll(new Vector3(p.x, p.y, p.z), Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) if (!h.transform.IsChildOf(nilo)) return h.point.y; return p.y - 12f; };
System.Action<Vector3, Vector3, int, bool> anda = (de, dir, n, correr) => { olhar.rotation = Quaternion.LookRotation(dir); for (int k = 0; k < n; k++) { ctl.SetMoveInput(Vector2.up); ctl.SetTraversalInput(correr, false); ctl.Tick(dt); } ctl.SetMoveInput(Vector2.zero); };
System.Action<Vector3, float> poe = (p, alto) => { ctl.ResetTo(new Vector3(p.x, chao(new Vector3(p.x, alto, p.z)) + 0.05f, p.z), Quaternion.identity); Physics.SyncTransforms(); for (int k = 0; k < 30; k++) ctl.Tick(dt); };
try
{
    foreach (var m in j["muros"])
    {
        var plato = (float)m["plato"];
        foreach (var t in m["trechos"])
        {
            var a = new Vector3((float)t["inicio"][0], 0, (float)t["inicio"][1]); var b = new Vector3((float)t["fim"][0], 0, (float)t["fim"][1]);
            var nv = new Vector3((float)t["normal"][0], 0, (float)t["normal"][1]); var u = (b - a).normalized; var L = (b - a).magnitude;
            foreach (var correr in new[] { false, true })
            foreach (var volta in new[] { false, true })
            {
                var sentido = volta ? -u : u; var ini = (volta ? b - u * 0.5f : a + u * 0.5f) + nv * 0.75f;
                poe(ini, plato + 0.3f);
                olhar.rotation = Quaternion.LookRotation(sentido - nv * 0.4f);
                int parado = 0, k = 0; float s = 0; var travou = ""; var cruzou = false;
                while (k++ < 1500)
                {
                    ctl.SetMoveInput(Vector2.up); ctl.SetTraversalInput(correr, false); var p0 = nilo.position; ctl.Tick(dt);
                    s = Vector3.Dot(Vector3.ProjectOnPlane(nilo.position - a, Vector3.up), u);
                    if (s > 0.3f && s < L - 0.3f && Vector3.Dot(Vector3.ProjectOnPlane(nilo.position - a, Vector3.up), nv) < 0f) cruzou = true;
                    if (volta ? s < 0.5f : s > L - 0.5f) break;
                    parado = Vector3.ProjectOnPlane(nilo.position - p0, Vector3.up).magnitude < 3f * dt * 0.3f ? parado + 1 : 0;
                    if (parado > 45) { travou = " TRAVOU " + nilo.position.ToString("0.00") + " " + junto(nilo.position, sentido); break; }
                }
                ctl.SetMoveInput(Vector2.zero);
                var ok = volta ? s < 0.5f : s > L - 0.5f;
                if (!ok || cruzou) rel.AppendLine($"ao longo {m["id"]} {t["id"]} {(volta ? "volta" : "ida")} {(correr ? "corre" : "anda")}: s={s:0.0}/{L:0.0}{travou}{(cruzou ? " CRUZOU" : "")}");
            }
            foreach (var lado in new[] { 1f, -1f })
            foreach (var f in new[] { 0.15f, 0.35f, 0.5f, 0.65f, 0.85f })
            {
                var q = a + u * (L * f); poe(q + nv * lado * 1.2f, plato + (lado > 0 ? 0.3f : 2f));
                var y0 = nilo.position.y;
                anda(nilo.position, -nv * lado, 90, true);
                var d = Vector3.Dot(Vector3.ProjectOnPlane(nilo.position - a, Vector3.up), nv) * lado;
                var sf = Vector3.Dot(Vector3.ProjectOnPlane(nilo.position - a, Vector3.up), u);
                if (d < 0.1f && sf > 0.3f && sf < L - 0.3f) rel.AppendLine($"de frente {m["id"]} {t["id"]} {(lado > 0 ? "de fora" : "de dentro")} f={f}: passou (y {y0:0.00}->{nilo.position.y:0.00}, {nilo.position:0.00})");
            }
        }
        // Quinas: de um trecho ao seguinte, por fora do pilar.
        var ts = m["trechos"].ToList();
        for (int i = 0; i + 1 < ts.Count; i++)
        foreach (var correr in new[] { false, true })
        {
            System.Func<Newtonsoft.Json.Linq.JToken, string, Vector3> v = (t, c) => new Vector3((float)t[c][0], 0, (float)t[c][1]);
            var canto = v(ts[i], "fim"); var n1 = v(ts[i], "normal"); var n2 = v(ts[i + 1], "normal");
            var u1 = (canto - v(ts[i], "inicio")).normalized; var u2 = (v(ts[i + 1], "fim") - canto).normalized;
            var rota = new[] { canto - u1 * 1.5f + n1 * 0.55f, canto + (n1 + n2) * 0.7f, canto + u2 * 1.5f + n2 * 0.55f };
            poe(rota[0], plato + 0.3f);
            int alvo = 1, k = 0, parado = 0;
            while (alvo < rota.Length && k++ < 900)
            {
                var falta = Vector3.ProjectOnPlane(rota[alvo] - nilo.position, Vector3.up); if (falta.magnitude < 0.25f) { alvo++; continue; }
                olhar.rotation = Quaternion.LookRotation(falta); ctl.SetMoveInput(Vector2.up); ctl.SetTraversalInput(correr, false); var p0 = nilo.position; ctl.Tick(dt);
                parado = Vector3.ProjectOnPlane(nilo.position - p0, Vector3.up).magnitude < 3f * dt * 0.3f ? parado + 1 : 0; if (parado > 45) break;
            }
            ctl.SetMoveInput(Vector2.zero);
            rel.AppendLine($"quina {m["id"]} {ts[i]["id"]}-{ts[i + 1]["id"]} {(correr ? "corre" : "anda")}: {(alvo >= rota.Length ? "ok" : "NAO em " + nilo.position.ToString("0.00") + " " + junto(nilo.position, rota[System.Math.Min(alvo, 2)] - nilo.position))}");
        }
    }
}
finally { ctl.CameraTransform = camAntes; ctl.ControlEnabled = antes; ctl.ResetTo(posAntes, rotAntes); Object.DestroyImmediate(olhar.gameObject); }
return rel.ToString();
