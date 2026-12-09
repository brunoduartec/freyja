using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Spec 183: as peças novas usam somente materiais que o projeto já tem.
const string environment = "Assets/_Project/Art/Environment/";
const string folder = environment + "Tunel183";
AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

string Normalize(string name) => string.Concat(name.Normalize(NormalizationForm.FormD)
    .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c)))
    .ToLowerInvariant();

var aliases = new Dictionary<string, string>
{
    { "rebococremeuniforme", "B2Modular158/Materiais/reboco_creme_uniforme" },
    { "ferroescuro", "B2Modular158/Materiais/ferro_escuro" },
    { "madeiracastanha", "B2Modular158/Materiais/madeira_castanha" },
    { "madeiraescura", "B2Modular158/Materiais/madeira_escura" },
    { "madeiraazulpetroleo", "CaisModular171/Materiais/madeira_azul_petroleo" },
    { "largoargilatostada", "B2Modular158/Materiais/largo_argila_tostada" },
    { "largoargilalaranja", "B2Modular158/Materiais/largo_argila_laranja" },
    { "interiores152papelcru", "B2Modular158/Materiais/interiores_152_papel_cru" },
    { "cascadelenha", "B2Modular158/Materiais/madeira_escura" },
    { "topodelenha", "B2Modular158/Materiais/madeira_castanha" },
    // Suporte de remos da biblioteca: ferragem cinza → ferro escuro existente.
    { "interiorferrocinza", "B2Modular158/Materiais/ferro_escuro" },
    // Venda 177: hortaliças, toldo e balança com materiais que o projeto já tem.
    { "interiores152tecidocru", "B2Modular158/Materiais/interiores_152_tecido_cru" },
    { "vendacouve", "Assets/_Project/Art/Props/Gameplay/Horta/Materials/Folha_verde" },
    { "salaofolhaverde", "Assets/_Project/Art/Props/Gameplay/Horta/Materials/Folha_clara" },
    { "vendalaranja", "CaisModular171/Materiais/pier_boia_laranja" },
    { "vendatomate", "B2Modular158/Materiais/largo_argila_laranja" },
    { "toldolonaoliva", "B2Modular158/Materiais/madeira_oliva" },
    { "toldolinhoclaro", "B2Modular158/Materiais/largo_direito_linho_cru" },
    { "calcarioclaro", "B2Modular158/Materiais/calcario_claro" },
    // Salão 178: quadro, globo, pia e puxadores com materiais que o projeto já tem.
    { "interiores152ardosia", "B2Modular158/Materiais/interiores_152_ardosia" },
    { "interiores152loucaclara", "B2Modular158/Materiais/interiores_152_louca_clara" },
    { "interiores152panoazul", "B2Modular158/Materiais/interiores_152_pano_azul" },
    { "interiores152ceramicaverde", "B2Modular158/Materiais/interiores_152_ceramica_verde" },
    { "campanariobronze", "B2Modular158/Materiais/ferro_escuro" },
    // Ruína 179: pedras do terraço e musgo com materiais que o projeto já tem.
    { "pedradoterracoclara", "B2Modular158/Materiais/calcario_claro" },
    { "pedradoterracomedia", "B2Modular158/Materiais/calcario_claro" },
    { "pedradoterracoquente", "B2Modular158/Materiais/largo_argila_tostada" },
    { "juntadepedradoterraco", "B2Modular158/Materiais/largo_argila_tostada" },
    { "largomusgosobrepedra", "Assets/_Project/Art/Shared/Materials/Cais/Vegetacao_oliva" },
    // Padaria 181: tijolo do forno com a argila laranja do largo.
    { "interiortijolodeforno", "B2Modular158/Materiais/largo_argila_laranja" },
    { "largorebocoocre", "B2Modular158/Materiais/largo_argila_tostada" }
};

// Spec 183: dentro da mina a rocha e o chão são escuros (materiais próprios, cópias tingidas dos da B2).
// A boca na ruína e o alçapão na ilhota ficam com a pedra clara de fora.
string Tinted(string baseSlug, string slug, Color color)
{
    string target = $"{folder}/Materiais/{slug}.mat";
    if (!AssetDatabase.IsValidFolder(folder + "/Materiais")) AssetDatabase.CreateFolder(folder, "Materiais");
    var mat = AssetDatabase.LoadAssetAtPath<Material>(target);
    if (!mat) { AssetDatabase.CopyAsset($"{environment}{baseSlug}.mat", target); mat = AssetDatabase.LoadAssetAtPath<Material>(target); }
    mat.color = color; if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
    EditorUtility.SetDirty(mat);
    return $"Tunel183/Materiais/{slug}";
}
var underground = new Dictionary<string, string>
{
    { "calcarioclaro", Tinted("B2Modular158/Materiais/calcario_claro", "rocha_da_mina", new Color(.36f, .33f, .30f)) },
    { "largoargilatostada", Tinted("B2Modular158/Materiais/largo_argila_tostada", "chao_da_mina", new Color(.25f, .21f, .18f)) }
};
AssetDatabase.SaveAssets();
var outsideModels = new HashSet<string> { "boca_mina_ruina", "alcapao_ilhota" };

var models = AssetDatabase.FindAssets("t:Model", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
foreach (string path in models)
{
    var importer = (ModelImporter)AssetImporter.GetAtPath(path);
    var names = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Renderer>(true)
        .SelectMany(r => r.sharedMaterials).Where(m => m && AssetDatabase.GetAssetPath(m) == path)
        .Select(m => m.name)
        .Concat(importer.GetExternalObjectMap().Keys.Where(k => k.type == typeof(Material)).Select(k => k.name)) // reaplica remaps já feitos
        .Distinct().ToArray();
    foreach (string name in names)
    {
        string key = Normalize(name);
        var table = !outsideModels.Contains(System.IO.Path.GetFileNameWithoutExtension(path)) && underground.ContainsKey(key) ? underground : aliases;
        var material = table.TryGetValue(key, out string slug)
            ? AssetDatabase.LoadAssetAtPath<Material>(slug.StartsWith("Assets/") ? slug + ".mat" : $"{environment}{slug}.mat") : null;
        if (!material) throw new InvalidOperationException($"Sem material existente para {name} em {path}.");
        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), material);
    }
    importer.SaveAndReimport();
}
var outside = models.SelectMany(p => AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponentsInChildren<Renderer>(true))
    .SelectMany(r => r.sharedMaterials).Count(m => !m || !AssetDatabase.GetAssetPath(m).EndsWith(".mat"));
return $"models={models.Length} embeddedMaterials={outside}";
