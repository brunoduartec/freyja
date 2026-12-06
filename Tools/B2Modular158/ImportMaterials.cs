using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

const string folder = "Assets/_Project/Art/Environment/B2Modular158";
var manifest = AssetDatabase.LoadAssetAtPath<TextAsset>(folder + "/materiais.json");
if (!manifest) throw new InvalidOperationException("Importe materiais.json antes de aplicar os acabamentos B2.");
var palette = JsonConvert.DeserializeObject<HousePalette>(manifest.text);
var shader = Shader.Find("Standard");
if (!shader) throw new InvalidOperationException("Shader Standard indisponível.");
var materials = palette.materials.ToDictionary(entry => Normalize(entry.name), BuildMaterial);

var models = AssetDatabase.FindAssets("t:Model", new[] { folder })
    .Select(AssetDatabase.GUIDToAssetPath).Where(path => path.EndsWith(".fbx")).ToArray();
foreach (string path in models)
{
    var importer = (ModelImporter)AssetImporter.GetAtPath(path);
    var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
    var sourceNames = model.GetComponentsInChildren<Renderer>(true)
        .SelectMany(renderer => renderer.sharedMaterials)
        .Where(material => material && AssetDatabase.GetAssetPath(material) == path)
        .Select(material => material.name)
        .Concat(importer.GetExternalObjectMap().Keys.Where(key => key.type == typeof(Material)).Select(key => key.name))
        .Distinct();
    foreach (string name in sourceNames)
    {
        if (!materials.TryGetValue(Normalize(name), out Material material))
            throw new InvalidOperationException($"Acabamento {name} sem definição no manifesto, FBX {path}.");
        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), material);
    }
    importer.SaveAndReimport();
}
AssetDatabase.SaveAssets();
return new { models = models.Length, materials = materials.Count };

string Normalize(string name) => string.Concat(name.Normalize(NormalizationForm.FormD)
    .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c)))
    .ToLowerInvariant();

Material BuildMaterial(HouseFinish finish)
{
    string path = $"{folder}/Materiais/{finish.slug}.mat";
    var material = AssetDatabase.LoadAssetAtPath<Material>(path);
    if (!material)
    {
        material = new Material(shader);
        AssetDatabase.CreateAsset(material, path);
    }
    material.shader = shader;
    material.SetFloat("_Metallic", 0f);
    material.SetFloat("_Glossiness", 1f - finish.roughness);
    material.SetFloat("_Mode", finish.glass ? 3f : 0f);
    material.SetOverrideTag("RenderType", finish.glass ? "Transparent" : "Opaque");
    material.SetInt("_SrcBlend", (int)BlendMode.One);
    material.SetInt("_DstBlend", (int)(finish.glass ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
    material.SetInt("_ZWrite", finish.glass ? 0 : 1);
    material.DisableKeyword("_ALPHATEST_ON");
    material.DisableKeyword("_ALPHABLEND_ON");
    if (finish.glass) material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
    else material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
    material.renderQueue = finish.glass ? (int)RenderQueue.Transparent : -1;

    var rgba = finish.rgba;
    material.color = new Color(rgba[0], rgba[1], rgba[2], finish.glass ? .35f : rgba[3]).gamma;
    material.mainTexture = null;
    if (!string.IsNullOrWhiteSpace(finish.texture))
    {
        string texturePath = $"{folder}/{finish.texture}";
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        if (!importer) throw new InvalidOperationException("Textura ausente: " + texturePath);
        if (importer.filterMode != FilterMode.Point || importer.textureCompression != TextureImporterCompression.Uncompressed)
        {
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        material.color = Color.white;
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
    }
    EditorUtility.SetDirty(material);
    return material;
}

class HousePalette
{
    public HouseFinish[] materials { get; set; }
}

class HouseFinish
{
    public string name { get; set; }
    public string slug { get; set; }
    public float[] rgba { get; set; }
    public string texture { get; set; }
    public bool glass { get; set; }
    public float roughness { get; set; }
}
