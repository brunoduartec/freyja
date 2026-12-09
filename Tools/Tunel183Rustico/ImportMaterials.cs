// Túnel rústico 183: texturas 32–64 px em filtro de ponto, materiais próprios e remap das peças.
using System.Linq;
using UnityEditor;
using UnityEngine;

const string folder = "Assets/_Project/Art/Environment/Tunel183Rustico";
AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder + "/Texturas" }))
{
    var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
    ti.filterMode = FilterMode.Point; ti.textureCompression = TextureImporterCompression.Uncompressed;
    ti.alphaIsTransparency = ti.assetPath.Contains("teia"); ti.SaveAndReimport();
}
if (!AssetDatabase.IsValidFolder(folder + "/Materiais")) AssetDatabase.CreateFolder(folder, "Materiais");
Material Make(string slug, string texture, float gloss, bool cutout = false)
{
    string path = $"{folder}/Materiais/{slug}.mat";
    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
    var shader = Shader.Find(cutout ? "Legacy Shaders/Transparent/Cutout/Diffuse" : "Standard");
    if (!mat) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
    mat.shader = shader;
    mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/Texturas/{texture}.png");
    mat.color = Color.white;
    if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", gloss);
    if (cutout) mat.SetFloat("_Cutoff", .5f);
    EditorUtility.SetDirty(mat); return mat;
}
Material Chama()
{
    // Chama do lampião: brilha sozinha no escuro da mina.
    var mat = Make("chama", "chama_8", 0);
    mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", new Color(1f, .7f, .35f) * 2.2f);
    mat.SetTexture("_EmissionMap", mat.mainTexture); mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
    EditorUtility.SetDirty(mat); return mat;
}
var map = new (string key, Material mat)[] {
    ("rocha", Make("rocha_mina", "rocha_mina_64", .08f)), ("terra", Make("terra_mina", "terra_mina_32", .05f)),
    ("madeira", Make("madeira_podre", "madeira_podre_32", .02f)), ("ferrugem", Make("ferrugem", "ferrugem_32", .2f)),
    ("teia", Make("teia", "teia_64", 0, true)), ("placa", Make("placa_mina", "placa_mina_128", .02f)), ("chama", Chama()) };
AssetDatabase.SaveAssets();
int n = 0;
foreach (var path in AssetDatabase.FindAssets("t:Model", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath))
{
    var importer = (ModelImporter)AssetImporter.GetAtPath(path);
    var names = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials)
        .Where(m => m).Select(m => m.name).Concat(importer.GetExternalObjectMap().Keys.Where(k => k.type == typeof(Material)).Select(k => k.name)).Distinct().ToArray();
    foreach (var name in names)
    {
        var hit = map.FirstOrDefault(m => name.ToLowerInvariant().Contains(m.key));
        if (hit.mat) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), hit.mat);
    }
    importer.SaveAndReimport(); n++;
}
var bad = AssetDatabase.FindAssets("t:Model", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath)
    .SelectMany(p => AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponentsInChildren<Renderer>(true)).SelectMany(r => r.sharedMaterials)
    .Count(m => !m || !AssetDatabase.GetAssetPath(m).Contains("/Materiais/"));
return $"models={n} semMaterial={bad}";
