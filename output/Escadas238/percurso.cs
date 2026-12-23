// Spec 238: Nilo sobe e desce cada lance, andando e correndo, pelo CharacterController real, em passos de 1/60 s
// chamados em sequência (a bateria não espera quadros). Uso em Play Mode:
// sed -e "s|__SAIDA__|<abs>.tsv|" -e "s@__FILTRO__@.@" percurso.cs > tmp.cs; unity command script.eval --file tmp.cs
if (!EditorApplication.isPlaying) return "fora do Play Mode";
var repo = System.IO.Directory.GetParent(Application.dataPath).Parent.FullName;
var dados = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(repo + "/Source/Blender/Escadas/lances.json"));
var caminhos = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(repo + "/specs/174-terreno-ilha-v3/layout.json"))["caminhos"];
var nilo = Object.FindObjectsByType<Freyja.Prototype.CaisCameraRig>(FindObjectsSortMode.None)[0].Target;
var ctl = nilo.GetComponent<Freyja.Prototype.CaisPlayerController>();
var corpo = ctl.Body;
var ilha = GameObject.Find("Ilha v3 — teste").transform;
var escadas = ilha.Find("Escadarias");

// Sondas no topo visível da pedra: só para os raios, criadas depois de cada caminhada para não entrar na física dela.
var pedras = escadas.Cast<Transform>().Where(t => t.gameObject.activeSelf && t.name.StartsWith("Escada de pedra "))
    .SelectMany(t => t.GetComponentsInChildren<MeshFilter>()).Where(m => m.transform.parent.name != "Muretas").ToArray();

var olhar = new GameObject("olhar 238").transform;
var camAntes = ctl.CameraTransform; var controleAntes = ctl.ControlEnabled; var posAntes = nilo.position; var rotAntes = nilo.rotation;
var rel = new System.Text.StringBuilder("lance\tsentido\tritmo\tfim\ttravou\tsola_min_cm\tsola_max_cm\tfora_10cm_pct\tsalto_max_cm\tsaltos\tno_ar_pct\tonde_pior\n");
const float dt = 1f / 60f;
try
{
    ctl.CameraTransform = olhar;
    var priv = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    var paineis = Object.FindFirstObjectByType<Freyja.Prototype.IslandInterfacePanels>();
    if (paineis) typeof(Freyja.Prototype.IslandInterfacePanels).GetMethod("Close", priv).Invoke(paineis, new object[] { true });
    ctl.ControlEnabled = true;
    // A escada do mirante entra como comparação.
    var centro = new Vector3(410f, 25.9f, 50f); var eixoM = Quaternion.Euler(0f, -18.52f, 0f) * Vector3.forward;
    var pm = centro - eixoM * 8f; var tm = centro - eixoM * 3.3f;
    var todos = new System.Collections.Generic.List<Newtonsoft.Json.Linq.JToken>(dados["lances"]);
    todos.Add(Newtonsoft.Json.Linq.JObject.Parse(System.FormattableString.Invariant($"{{\"nome\":\"mirante 0\",\"pe\":[{pm.x},22.74,{pm.z}],\"topo\":[{tm.x},25.9,{tm.z}]}}")));
    var campo = typeof(Freyja.Prototype.CaisPlayerController).GetField("stairRamps", priv);
    if (false) campo.SetValue(ctl, escadas.Cast<Transform>().Select(e => e.Find("Colisão — rampa")).Where(x => x && x.gameObject.activeInHierarchy).Select(x => x.GetComponent<MeshCollider>()).ToArray());
    // Saídas do acesso à Horta: do platô à entrada da ruína e à Horta, pelas quinas da malha de navegação.
    var rede = ilha.GetComponentsInChildren<Freyja.Prototype.IslandWaypointNetwork>(true).First();
    var malha = (UnityEngine.AI.NavMeshData)new SerializedObject(rede).FindProperty("navigation").objectReferenceValue;
    var instancia = UnityEngine.AI.NavMesh.AddNavMeshData(malha);
    var doPlato = new System.Collections.Generic.Dictionary<string, Vector3[]>();
    foreach (var (chave, destino) in new[] { ("plato ruina", new Vector3(403f, 24.3f, 42.5f)), ("plato horta", new Vector3(390f, 24.8f, 38.3f)) })
    {
        var caminho = new UnityEngine.AI.NavMeshPath();
        UnityEngine.AI.NavMesh.SamplePosition(new Vector3(407.2f, 24.2f, 43.9f), out var a0, 1.5f, 1); UnityEngine.AI.NavMesh.SamplePosition(destino, out var b0, 3f, 1);
        UnityEngine.AI.NavMesh.CalculatePath(a0.position, b0.position, 1, caminho);
        // Destino fora da malha (a entrada da ruína): Nilo anda em linha reta até lá.
        doPlato[chave + " 0"] = caminho.status == UnityEngine.AI.NavMeshPathStatus.PathComplete ? caminho.corners : new[] { a0.position, destino };
        todos.Add(Newtonsoft.Json.Linq.JObject.Parse("{\"nome\":\"" + chave + " 0\",\"pe\":[0,0,0],\"topo\":[0,0,0]}"));
    }
    instancia.Remove();
    foreach (var l in todos)
    {
        var solta = doPlato.ContainsKey((string)l["nome"]); var acesso = (string)l["nome"] == "acesso_horta 0";
        var mirante = (string)l["nome"] == "mirante 0";
        var nome = (string)l["nome"];
        if (!System.Text.RegularExpressions.Regex.IsMatch(nome, "__FILTRO__")) continue;
        if (!mirante && !solta && !escadas.Find("Escada de pedra " + nome)) continue;
        var pe = new Vector3((float)l["pe"][0], (float)l["pe"][1], (float)l["pe"][2]);
        var topo = new Vector3((float)l["topo"][0], (float)l["topo"][1], (float)l["topo"][2]);
        if (solta) { pe = doPlato[nome][0]; topo = doPlato[nome][doPlato[nome].Length - 1]; }
        var u = Vector3.ProjectOnPlane(topo - pe, Vector3.up).normalized;
        // Chega e sai pela direção do caminho vizinho, para passar pelas curvas e patamares.
        var partes = nome.Split(' '); var pts = mirante || solta || acesso ? new Newtonsoft.Json.Linq.JArray() : (Newtonsoft.Json.Linq.JArray)caminhos[partes[0]]; var i = int.Parse(partes[partes.Length - 1]);
        System.Func<int, Vector3> ponto = k => new Vector3((float)pts[k][0] + 400f, 0f, (float)pts[k][1]);
        // Alguns lances sobem contra a ordem dos pontos do caminho: o vizinho é o da ponta certa.
        int iPe = i, iTopo = i + 1;
        if (pts.Count > i + 1 && Vector3.Distance(ponto(i + 1), new Vector3(pe.x, 0f, pe.z)) < Vector3.Distance(ponto(i), new Vector3(pe.x, 0f, pe.z))) { iPe = i + 1; iTopo = i; }
        int k0 = 2 * iPe - iTopo, k1 = 2 * iTopo - iPe;
        var antes = k0 >= 0 && k0 < pts.Count ? Vector3.ProjectOnPlane(ponto(k0) - pe, Vector3.up).normalized : -u;
        var depois = k1 >= 0 && k1 < pts.Count ? Vector3.ProjectOnPlane(ponto(k1) - topo, Vector3.up).normalized : u;
        if (Vector3.Dot(antes, u) > 0.5f) antes = -u;
        if (Vector3.Dot(depois, u) < -0.5f) depois = u;
        var rota = new[] { pe + antes * 1.1f, pe, topo, topo + depois * 1.1f };
        // Do meio do piloto, pelo vão na mureta, até o platô.
        if (acesso) rota = new[] { new Vector3(412.08f, 21.95f, 40.76f), new Vector3(410.75f, 22.15f, 41.2f), pe, topo, topo + u * 1.1f };
        if (solta) rota = doPlato[nome];

        foreach (var subindo in new[] { true, false })
        foreach (var correndo in new[] { false, true })
        {
            var r = subindo ? rota : rota.Reverse().ToArray();
            var ini = r[0]; var y = ini.y;
            foreach (var h in Physics.RaycastAll(ini + Vector3.up * 1.5f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                if (!h.transform.IsChildOf(nilo)) { y = h.point.y; break; }
            ctl.ResetTo(new Vector3(ini.x, y + 0.05f, ini.z), Quaternion.LookRotation(Vector3.ProjectOnPlane(r[1] - ini, Vector3.up)));
            Physics.SyncTransforms();
            for (int k = 0; k < 20; k++) ctl.Tick(dt);

            var trilha = new System.Collections.Generic.List<(Vector3 p, bool chao)>();
            int alvo = 1, parado = 0, passos = 0; bool travou = false; var onde = "";
            var velocidade = 3f * (correndo ? 1.8f : 1f);
            while (alvo < r.Length && passos++ < 3600)
            {
                var falta = Vector3.ProjectOnPlane(r[alvo] - nilo.position, Vector3.up);
                if (falta.magnitude < 0.2f) { alvo++; continue; }
                olhar.rotation = Quaternion.LookRotation(falta);
                ctl.SetMoveInput(Vector2.up); ctl.SetTraversalInput(correndo, false);
                var de = nilo.position; ctl.Tick(dt);
                trilha.Add((nilo.position, corpo.isGrounded));
                var andou = Vector3.ProjectOnPlane(nilo.position - de, Vector3.up).magnitude;
                parado = andou < velocidade * dt * 0.35f ? parado + 1 : 0;
                if (parado > 45)
                {
                    travou = true;
                    var junto = Physics.OverlapSphere(nilo.position + Vector3.up * 0.6f + falta.normalized * 0.4f, 0.35f, ~0, QueryTriggerInteraction.Ignore)
                        .Where(c => !c.transform.IsChildOf(nilo)).Select(c => c.transform.parent ? c.transform.parent.name + "/" + c.name : c.name);
                    onde = "preso em " + nilo.position.ToString("0.00") + " " + string.Join(",", junto);
                    break;
                }
            }
            ctl.SetMoveInput(Vector2.zero);

            var sondas = (mirante ? ilha.GetComponentsInChildren<MeshFilter>().Where(m => m.sharedMesh && m.sharedMesh.name == "Mirante_Escada").ToArray() : pedras).Select(m => { var g = new GameObject("sonda 238"); g.transform.SetPositionAndRotation(m.transform.position, m.transform.rotation); var c = g.AddComponent<MeshCollider>(); c.sharedMesh = m.sharedMesh; c.enabled = true; return c; }).ToArray();
            Physics.SyncTransforms();
            float min = 99f, max = -99f, salto = 0f, pior = 0f; int medidos = 0, fora = 0, saltos = 0, ar = 0;
            var eixo = Vector3.ProjectOnPlane(topo - pe, Vector3.up); float comp = solta ? 0f : eixo.magnitude;
            var inclinacao = solta ? 1f : (topo.y - pe.y) / comp;
            for (int k = 0; k < trilha.Count; k++)
            {
                var p = trilha[k].p;
                if (!trilha[k].chao) ar++;
                if (k > 0)
                {
                    var d = p - trilha[k - 1].p;
                    // Salto: variação vertical além da que a rampa explica no mesmo passo.
                    var excesso = Mathf.Abs(d.y) - inclinacao * Vector3.ProjectOnPlane(d, Vector3.up).magnitude;
                    salto = Mathf.Max(salto, excesso); if (excesso > 0.05f) saltos++;
                }
                var s = Vector3.Dot(p - pe, u);
                if (s < 0.05f || s > comp - 0.05f) continue;      // a sola é medida sobre os degraus
                float pisada = float.MinValue;
                foreach (var passo in new[] { -0.03f, 0f, 0.03f })
                {
                    var raio = new Ray(p + u * passo + Vector3.up * 0.5f, Vector3.down);
                    foreach (var c in sondas) if (c.Raycast(raio, out var h, 1.5f)) pisada = Mathf.Max(pisada, h.point.y);
                }
                if (pisada == float.MinValue) continue;
                var folga = (p.y - pisada) * 100f; medidos++;
                min = Mathf.Min(min, folga); max = Mathf.Max(max, folga);
                if (Mathf.Abs(folga) > 10f) fora++;
                if (!travou && Mathf.Abs(folga) > pior) { pior = Mathf.Abs(folga); onde = $"s={s:0.00} {p.ToString("0.00")}"; }
            }
            foreach (var c in sondas) Object.DestroyImmediate(c.gameObject);
            var chegou = alvo >= r.Length;
            rel.AppendLine($"{nome}\t{(subindo ? "sobe" : "desce")}\t{(correndo ? "corre" : "anda")}\t{(chegou ? "ok" : "NAO")}\t{(travou ? "SIM" : "-")}\t{min:0.0}\t{max:0.0}\t{100f * fora / Mathf.Max(1, medidos):0}\t{salto * 100f:0.0}\t{saltos}\t{100f * ar / Mathf.Max(1, trilha.Count):0}\t{onde}");
        }
    }
}
finally
{
    ctl.CameraTransform = camAntes; ctl.ControlEnabled = controleAntes;
    ctl.ResetTo(posAntes, rotAntes);
    var c0 = typeof(Freyja.Prototype.CaisPlayerController).GetField("stairRamps", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); if (false) c0.SetValue(ctl, new MeshCollider[0]);
    Object.DestroyImmediate(olhar.gameObject);
}
System.IO.File.WriteAllText("__SAIDA__", rel.ToString());
return rel.ToString();
