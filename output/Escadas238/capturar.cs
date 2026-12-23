// Spec 238: tira todas as vistas de vistas.json em Play Mode. Usar por capturar.sh (substitui __PASTA__).
var raiz = System.IO.Directory.GetParent(Application.dataPath).Parent.FullName + "/output/Escadas238/";
var pasta = "__PASTA__"; var filtro = "__FILTRO__"; float hora = __HORA__f; // hora negativa: a de cada vista
System.IO.Directory.CreateDirectory(pasta);
var vistas = Newtonsoft.Json.Linq.JArray.Parse(System.IO.File.ReadAllText(raiz + "vistas.json"))
    .Where(v => System.Text.RegularExpressions.Regex.IsMatch((string)v["nome"], filtro)).ToList();
if (!EditorApplication.isPlaying) return "fora do Play Mode";
var rig = Object.FindObjectsByType<Freyja.Prototype.CaisCameraRig>(FindObjectsSortMode.None)[0];
var cam = rig.ViewCamera; var nilo = rig.Target;
var priv = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var paineis = Object.FindFirstObjectByType<Freyja.Prototype.IslandInterfacePanels>();
typeof(Freyja.Prototype.IslandInterfacePanels).GetMethod("Close", priv).Invoke(paineis, new object[] { true });
var luz = Object.FindFirstObjectByType<Freyja.Environment.CoastalDayNight>();
luz.AdvancesAutomatically = false;
var terreno = GameObject.Find("Ilha v3 — teste").transform.Find("Terreno v3 (heightmap)").GetComponent<Terrain>();
cam.aspect = 1.6f;
var rt = new RenderTexture(1280, 800, 24);
var medidas = new System.Text.StringBuilder();
int i = -1, frames = 0; double desde = 0; float yNilo = 0; bool gravando = false;
EditorApplication.CallbackFunction passo = null;
Vector3 pos = default; Quaternion rot = default; float tam = 0; bool orto = false, presa = false;
Camera.CameraCallback fixa = c => { if (presa && c == cam) { c.transform.SetPositionAndRotation(pos, rot); c.orthographic = orto; if (orto) c.orthographicSize = tam; else c.fieldOfView = tam; } };
Camera.onPreCull += fixa;
bool olhando = hora >= 0; var poses = new System.Collections.Generic.List<(Vector3, Quaternion, bool, float)>();
passo = () =>
{
    try
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= passo; return; }
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        if (i >= 0 && !gravando && (++frames < 30 || EditorApplication.timeSinceStartup - desde < 1.6)) return;
        if (i >= 0 && !gravando)
        {
            if (olhando)   // noite, 1a passada: só guarda a pose de cada vista, ainda na hora dela
            {
                poses.Add((cam.transform.position, cam.transform.rotation, cam.orthographic, cam.orthographic ? cam.orthographicSize : cam.fieldOfView));
                if (++i < vistas.Count) { Posiciona(); return; }
                olhando = false; i = -1; luz.SetHour(hora); return;
            }
            var v = vistas[i]; var nome = (string)v["nome"];
            medidas.AppendLine($"{nome}\tnilo={nilo.position.x:0.00},{nilo.position.y:0.00},{nilo.position.z:0.00}\tdrawCalls={UnityStats.drawCalls}\tbatches={UnityStats.batches}\tsetPass={UnityStats.setPassCalls}\ttris={UnityStats.triangles}");
            // A grama só é enviada no quadro normal (Graphics.RenderMeshInstanced): cam.Render() aqui sairia sem ela.
            cam.targetTexture = rt; cam.aspect = 1.6f; gravando = true; frames = 0; return;
        }
        if (gravando)
        {
            if (++frames < 5) return;
            var nome = (string)vistas[i]["nome"]; gravando = false; cam.targetTexture = null;
            var ativa = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1280, 800, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0); tex.Apply();
            RenderTexture.active = ativa;
            System.IO.File.WriteAllBytes(pasta + "/" + nome + ".png", tex.EncodeToPNG()); Object.DestroyImmediate(tex);
        }
        if (++i >= vistas.Count)
        {
            System.IO.File.WriteAllText(pasta + "/medidas.tsv", medidas.ToString());
            cam.ResetAspect(); Camera.onPreCull -= fixa; rt.Release(); EditorApplication.update -= passo; return;
        }
        Posiciona();
    }
    catch (System.Exception e) { cam.targetTexture = null; Camera.onPreCull -= fixa; EditorApplication.update -= passo; System.IO.File.WriteAllText(pasta + "/medidas.tsv", "ERRO " + e); }
};
void Posiciona()
{
        var p = vistas[i]; float x = (float)p["x"], z = (float)p["z"];
        // De noite a câmera da pose vem da 1a passada: depois das 21h o jogo a leva para outro lugar.
        if (olhando || hora < 0) { luz.SetHour((float)p["hora"]); presa = false; }
        else { (pos, rot, orto, tam) = poses[i]; presa = true; }
        float chao = terreno.SampleHeight(new Vector3(x, 0, z)) + terreno.transform.position.y;
        yNilo = chao;
        foreach (var h in Physics.RaycastAll(new Vector3(x, chao + 2.5f, z), Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore))
            if (!h.transform.IsChildOf(nilo)) yNilo = Mathf.Max(yNilo, h.point.y);
        nilo.GetComponent<Freyja.Prototype.CaisPlayerController>().ResetTo(new Vector3(x, yNilo + 0.05f, z), Quaternion.Euler(0, 45, 0));
        rig.ExperimentalSize = (float)p["tamanho"]; rig.ExperimentalYaw = 45f; rig.ExperimentalPitch = 35.26f;
        rig.Tick(1f);
        frames = 0; desde = EditorApplication.timeSinceStartup;
}
EditorApplication.update += passo;
return $"{vistas.Count} vistas";
