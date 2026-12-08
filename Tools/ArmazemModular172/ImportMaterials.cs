using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Spec 172: as peças novas usam somente materiais que o projeto já tem.
const string folder = "Assets/_Project/Art/Environment/ArmazemModular172";
const string b2 = "Assets/_Project/Art/Environment/B2Modular158/Materiais";
AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

string Normalize(string name) => string.Concat(name.Normalize(NormalizationForm.FormD)
    .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c)))
    .ToLowerInvariant();

var aliases = new Dictionary<string, string>
{
    { "rebococremeuniforme", "reboco_creme_uniforme" },
    { "calcarioclaro", "calcario_claro" },
    { "igrejapedracreme", "calcario_claro" },
    { "igrejapedraocreclara", "calcario_claro" },
    { "largodireitoportadasoliva", "madeira_oliva" },
    { "ferroescuro", "ferro_escuro" },
    { "campanariobronze", "ferro_escuro" },
    { "madeiracastanha", "madeira_castanha" },
    { "madeiraescura", "madeira_escura" },
    { "interiores152ceramicaverde", "interiores_152_ceramica_verde" }
};

var models = AssetDatabase.FindAssets("t:Model", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
foreach (string path in models)
{
    var importer = (ModelImporter)AssetImporter.GetAtPath(path);
    var names = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Renderer>(true)
        .SelectMany(r => r.sharedMaterials).Where(m => m && AssetDatabase.GetAssetPath(m) == path)
        .Select(m => m.name).Distinct().ToArray();
    foreach (string name in names)
    {
        var material = aliases.TryGetValue(Normalize(name), out string slug)
            ? AssetDatabase.LoadAssetAtPath<Material>($"{b2}/{slug}.mat") : null;
        if (!material) throw new InvalidOperationException($"Sem material existente para {name} em {path}.");
        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), material);
    }
    importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
    importer.SaveAndReimport();
}
var outside = models.SelectMany(p => AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponentsInChildren<Renderer>(true))
    .SelectMany(r => r.sharedMaterials).Count(m => !m || !AssetDatabase.GetAssetPath(m).EndsWith(".mat"));
return $"models={models.Length} embeddedMaterials={outside}";
