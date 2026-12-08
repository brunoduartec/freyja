using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

const string folder = "Assets/_Project/Art/Environment/CaisModular171";
AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
var manifest = JObject.Parse(File.ReadAllText(folder + "/materiais.json"));
var shader = Shader.Find("Standard");

string Normalize(string name) => string.Concat(name.Normalize(NormalizationForm.FormD)
    .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c)))
    .ToLowerInvariant();

var materials = manifest["materials"].ToDictionary(f => Normalize((string)f["name"]), f =>
{
    string path = $"{folder}/Materiais/{(string)f["slug"]}.mat";
    var material = AssetDatabase.LoadAssetAtPath<Material>(path);
    if (!material) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
    material.SetFloat("_Metallic", 0f);
    material.SetFloat("_Glossiness", 1f - (float)f["roughness"]);
    string texture = (string)f["texture"];
    if (texture.Length > 0)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath($"{folder}/{texture}");
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        material.color = Color.white;
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{texture}");
        material.mainTextureScale = Vector2.one * (float)f["scale"];
    }
    else
    {
        var c = f["rgba"].Select(v => (float)v).ToArray();
        material.color = new Color(c[0], c[1], c[2], 1f).gamma;
    }
    EditorUtility.SetDirty(material);
    return material;
});

int models = 0;
foreach (string path in AssetDatabase.FindAssets("t:Model", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath))
{
    var importer = (ModelImporter)AssetImporter.GetAtPath(path);
    var names = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Renderer>(true)
        .SelectMany(r => r.sharedMaterials).Where(m => m && AssetDatabase.GetAssetPath(m) == path)
        .Select(m => m.name).Distinct().ToArray();
    foreach (string name in names)
    {
        if (!materials.TryGetValue(Normalize(name), out Material material))
            throw new InvalidOperationException($"Material {name} sem definição, FBX {path}.");
        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), material);
    }
    importer.SaveAndReimport();
    models++;
}
AssetDatabase.SaveAssets();
return $"models={models} materials={materials.Count}";
