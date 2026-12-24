// Spec 195 (Etapa 1): paleta por família nas 10 casas modulares da ilha v3.
// Reaplicável: tudo é calculado a partir das peças originais (FBX) e da tabela abaixo; rodar de novo dá o mesmo resultado.
// ATENÇÃO (spec 239): rodar isto desfaz a pintura das paredes. Depois, rode o menu Freyja/Paredes/Pintar casas.
// Uso: script_eval file=../Tools/PaletaCasas195/Aplicar.cs (fora do Play Mode). Antes: python3 Tools/PaletaCasas195/texturas.py
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

if (Application.isPlaying) throw new InvalidOperationException("Saia do Play Mode.");
const string Root = "Assets/_Project/Art/Environment/PaletaCasas195/";
const string B2 = "Assets/_Project/Art/Environment/B2Modular158/Materiais/";

// Casa: prefab, reboco do térreo, reboco do superior, porta/veneziana, telha, chaminé (atual|trocada|sem), barra do embasamento.
var casas = new (string nome, string prefab, string terreo, string superior, string porta, string telha, string chamine, string barra)[]
{
    ("Gomes", "Casa_Gomes_176", "reboco_pedra_aparente", "reboco_creme_gasto", "madeira_castanha", "musgo", "trocada", null),
    ("Neves", "Casa_Neves_187", "reboco_creme_esverdeado", "reboco_creme_esverdeado", "madeira_castanha", "laranja", "atual", null),
    ("Batista", "Casa_Batista_189", "reboco_ocre", "reboco_ocre", "madeira_oliva", "tostada", "trocada", null),
    ("Costa", "Casa_Costa_190", "reboco_caiado", "reboco_caiado", "madeira_azul_petroleo", "laranja", "sem", null),
    ("Nogueira", "Casa_Nogueira_192", "reboco_terracota_clara", "reboco_terracota_clara", "madeira_escura", "tostada", "atual", null),
    ("Seixas", "Casa_Seixas_193", "reboco_pedra_aparente", "reboco_creme_uniforme", "madeira_vermelho_oxido", "musgo", "atual", null),
    ("Faria (Teresa)", "Casa_Faria_185", "reboco_rosa_palido", "reboco_rosa_palido", "madeira_oliva", "laranja", "trocada", null),
    ("Moura (Cecília)", "Casa_Moura_186", "reboco_caiado", "reboco_caiado", "madeira_oliva", "tostada", "sem", null),
    ("Marçal (Artur)", "Casa_Marcal_173", "reboco_caiado", "reboco_caiado", "madeira_azul_petroleo", "laranja", "atual", "barra_azul"),
    ("Marçal (Raul)", "Casa_Marcal_Raul_194", "reboco_creme_manchado", "reboco_creme_manchado", "madeira_vermelho_oxido", "tostada", "trocada", null),
};
// Posição original da peça da chaminé em cada prefab (medida antes da 195).
var chamineOriginal = new Dictionary<string, Vector3>
{
    ["Casa_Gomes_176"] = new Vector3(.60f, 6.22f, 2.05f), ["Casa_Neves_187"] = new Vector3(4.85f, 6.79f, 4.00f),
    ["Casa_Batista_189"] = new Vector3(4.85f, 6.79f, 4.00f), ["Casa_Costa_190"] = new Vector3(3.95f, 5.86f, 4.10f),
    ["Casa_Nogueira_192"] = new Vector3(4.85f, 6.79f, 4.00f), ["Casa_Seixas_193"] = new Vector3(3.95f, 5.86f, 4.10f),
    ["Casa_Faria_185"] = new Vector3(.60f, 6.86f, 3.85f), ["Casa_Moura_186"] = new Vector3(3.95f, 5.86f, 4.10f),
    ["Casa_Marcal_173"] = new Vector3(4.55f, 6.86f, 3.35f), ["Casa_Marcal_Raul_194"] = new Vector3(3.95f, 5.86f, 4.10f),
};
var walls = new HashSet<string> { "parede_lisa.006", "parede_janela.003", "parede_porta.001", "a176_empena_540", "a173_empena_720" };
var doors = new HashSet<string> { "a173_veneziana_azul_d", "a173_veneziana_azul_e", "a173_folha_porta_azul" };
var roofs = new HashSet<string> { "agua.006", "cumeeira.003", "a173_telhado_uma_agua_180" };

// 1) Texturas: Point, sem compressão, mipmaps como o reboco original.
AssetDatabase.ImportAsset(Root.TrimEnd('/'), ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport);
foreach (var dir in new[] { Root, Root + "Materiais", Root + "Malhas" })
    if (!AssetDatabase.IsValidFolder(dir.TrimEnd('/')))
    {
        var path = dir.TrimEnd('/');
        AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
    }
AssetDatabase.ImportAsset(Root + "Texturas", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport);
foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "Texturas" }))
{
    var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
    if (importer.filterMode == FilterMode.Point && importer.textureCompression == TextureImporterCompression.Uncompressed && importer.mipmapEnabled) continue;
    importer.filterMode = FilterMode.Point;
    importer.textureCompression = TextureImporterCompression.Uncompressed;
    importer.mipmapEnabled = true;
    importer.SaveAndReimport();
}

// 2) Materiais: os já existentes são achados pelas peças originais; os novos copiam um modelo.
var known = new Dictionary<string, Material>();
void Learn(IEnumerable<Material> mats) { foreach (var m in mats) if (m && !known.ContainsKey(m.name)) known[m.name] = m; }
foreach (var c in casas)
    foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{c.prefab}.prefab").GetComponentsInChildren<Renderer>(true))
        Learn((PrefabUtility.GetCorrespondingObjectFromSource(r) ?? r).sharedMaterials);
Learn(new[] { AssetDatabase.LoadAssetAtPath<Material>(B2 + "madeira_oliva.mat"), AssetDatabase.LoadAssetAtPath<Material>(B2 + "madeira_castanha.mat") });
Material Make(string name, string template, string texture, Color? color = null)
{
    var path = Root + "Materiais/" + name + ".mat";
    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
    bool fresh = !mat;
    if (fresh) mat = new Material(known[template]);
    else mat.CopyPropertiesFromMaterial(known[template]);
    if (texture != null) mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Texturas/" + texture + ".png");
    mat.color = color ?? Color.white;
    if (fresh) AssetDatabase.CreateAsset(mat, path); else EditorUtility.SetDirty(mat);
    return known[name] = mat;
}
foreach (var t in new[] { "reboco_caiado", "reboco_ocre", "reboco_rosa_palido", "reboco_terracota_clara", "reboco_creme_esverdeado", "reboco_creme_manchado", "reboco_creme_gasto", "reboco_pedra_aparente" })
    Make(t, "reboco_creme_uniforme", t);
Make("barra_azul", "calcario_claro", "barra_azul");
Make("madeira_vermelho_oxido", "madeira_azul_petroleo", "madeira_vermelho_oxido");
Make("telha_tostada_escura", "largo_argila_tostada", null, new Color32(110, 44, 20, 255));
Make("telha_musgo", "largo_argila_laranja", null, new Color32(124, 110, 60, 255));
string Telha(string slot, string telha) => (slot, telha) switch
{
    ("largo_argila_laranja", "tostada") => "largo_argila_tostada",
    ("largo_argila_tostada", "tostada") => "telha_tostada_escura",
    ("largo_argila_laranja", "musgo") => "telha_musgo",
    _ => slot,
};

// 3) Malhas das paredes com as faces externas (normal ±z local) num submesh próprio, por cima dos originais.
var split = new Dictionary<string, Mesh>();
Mesh Split(Mesh source, bool positive)
{
    string key = source.name + (positive ? "_ext_pz" : "_ext_nz");
    if (split.TryGetValue(key, out var done)) return done;
    var mesh = UnityEngine.Object.Instantiate(source);
    mesh.name = key;
    var normals = source.normals;
    var subs = Enumerable.Range(0, source.subMeshCount).Select(i => source.GetTriangles(i).ToList()).ToList();
    var outside = new List<int>();
    var rest = new List<int>();
    for (int i = 0; i < subs[0].Count; i += 3)
    {
        float z = (normals[subs[0][i]] + normals[subs[0][i + 1]] + normals[subs[0][i + 2]]).normalized.z;
        bool isOut = positive ? z > .9f : z < -.9f;
        (isOut ? outside : rest).AddRange(subs[0].GetRange(i, 3));
    }
    subs[0] = rest;
    subs.Add(outside);
    mesh.subMeshCount = subs.Count;
    for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i);
    var path = Root + "Malhas/" + key + ".asset";
    var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
    if (existing) { EditorUtility.CopySerialized(mesh, existing); UnityEngine.Object.DestroyImmediate(mesh); mesh = existing; EditorUtility.SetDirty(mesh); }
    else AssetDatabase.CreateAsset(mesh, path);
    return split[key] = mesh;
}

// 4) Casas.
var report = new List<string>();
foreach (var c in casas)
{
    var prefabPath = $"Assets/_Project/Prefabs/{c.prefab}.prefab";
    var root = PrefabUtility.LoadPrefabContents(prefabPath);
    try
    {
        var R = root.transform;
        Mesh Original(MeshFilter f) => (PrefabUtility.GetCorrespondingObjectFromSource(f) ?? f).sharedMesh;
        Material[] Orig(Renderer r) => (PrefabUtility.GetCorrespondingObjectFromSource(r) ?? r).sharedMaterials;
        var wallFilters = root.GetComponentsInChildren<MeshFilter>(true).Where(f => Original(f) && walls.Contains(Original(f).name)).ToList();
        var box = new Bounds();
        bool first = true;
        foreach (var f in wallFilters.Where(f => !Original(f).name.Contains("empena")))
        {
            var b = Original(f).bounds;
            for (int i = 0; i < 8; i++)
            {
                var p = R.InverseTransformPoint(f.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
                if (first) { box = new Bounds(p, Vector3.zero); first = false; } else box.Encapsulate(p);
            }
        }
        int ext = 0, inner = 0, door = 0, roof = 0;
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            var f = r.GetComponent<MeshFilter>();
            var mesh = f ? Original(f) : null;
            if (!mesh) continue;
            var orig = Orig(r);
            if (walls.Contains(mesh.name))
            {
                var n = R.InverseTransformDirection(f.transform.TransformDirection(Vector3.forward));
                n.y = 0;
                var center = R.InverseTransformPoint(f.transform.TransformPoint(mesh.bounds.center));
                var d = center - box.center;
                bool alongX = Mathf.Abs(n.x) > Mathf.Abs(n.z);
                float half = alongX ? box.extents.x : box.extents.z, offset = alongX ? d.x : d.z;
                if (Mathf.Abs(offset) < half - .6f)
                {
                    f.sharedMesh = mesh; r.sharedMaterials = orig; inner++;
                    continue;
                }
                bool positiveOut = Vector3.Dot(n, d) > 0;
                f.sharedMesh = Split(mesh, positiveOut);
                bool terreo = center.y < 2.4f;
                var outside = known[terreo ? c.terreo : c.superior];
                r.sharedMaterials = orig.Concat(new[] { outside }).ToArray();
                ext++;
            }
            else if (doors.Contains(mesh.name))
            {
                var mats = orig.ToArray(); mats[0] = known[c.porta]; r.sharedMaterials = mats; door++;
            }
            else if (roofs.Contains(mesh.name))
            {
                r.sharedMaterials = orig.Select(m => m ? known[Telha(m.name, c.telha)] : m).ToArray(); roof++;
            }
            else if (mesh.name.StartsWith("embasamento"))
                r.sharedMaterials = c.barra != null ? new[] { known[c.barra] } : orig;
        }
        // Chaminé: posição original, espelhada em x em torno do centro das paredes, ou desativada.
        var chimney = root.GetComponentsInChildren<Transform>(true).First(t => t.name.StartsWith("chamine") && t.parent != R && !t.GetComponent<MeshFilter>() && t.GetComponentInChildren<MeshFilter>(true));
        chimney.localPosition = chamineOriginal[c.prefab];
        chimney.gameObject.SetActive(c.chamine != "sem");
        if (c.chamine == "trocada")
        {
            var cf = chimney.GetComponentInChildren<MeshFilter>(true);
            var rc = R.InverseTransformPoint(cf.transform.TransformPoint(cf.sharedMesh.bounds.center));
            var shift = new Vector3(2f * (box.center.x - rc.x), 0f, 0f);
            chimney.localPosition += chimney.parent.InverseTransformVector(R.TransformVector(shift));
        }
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        report.Add($"{c.nome}: ext={ext} int={inner} portas={door} telhado={roof} chaminé={c.chamine}");
    }
    finally { PrefabUtility.UnloadPrefabContents(root); }
}
AssetDatabase.SaveAssets();

// 5) Vizinhas (≤ 20 m na ilha v3): reboco e combinação diferentes.
var lots = GameObject.Find("Ilha v3 — teste/Lotes");
var pos = casas.ToDictionary(c => c.nome, c => lots ? lots.transform.Find(c.nome)?.position : null);
var clash = new List<string>();
for (int i = 0; i < casas.Length; i++)
    for (int j = i + 1; j < casas.Length; j++)
    {
        var (a, b) = (casas[i], casas[j]);
        if (pos[a.nome] is not Vector3 pa || pos[b.nome] is not Vector3 pb) continue;
        var flat = new Vector2(pa.x - pb.x, pa.z - pb.z).magnitude;
        if (flat > 20f) continue;
        if (a.terreo == b.terreo && a.superior == b.superior) clash.Add($"{a.nome}/{b.nome} reboco");
    }
return string.Join("\n", report) + $"\nmalhas={split.Count} vizinhas em conflito: {(clash.Count == 0 ? "nenhuma" : string.Join(", ", clash))}"
    + (lots ? "" : " (lotes não achados)");
