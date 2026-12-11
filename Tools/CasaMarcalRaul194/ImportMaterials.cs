using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Spec 194: as peças novas usam somente materiais que o projeto já tem.
const string environment = "Assets/_Project/Art/Environment/";
const string folder = environment + "CasaMarcalRaul194";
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
    { "largorebocoocre", "B2Modular158/Materiais/largo_argila_tostada" },
    // Casa Faria 185: livros, potes e panelas da biblioteca.
    { "madeiraoliva", "B2Modular158/Materiais/madeira_oliva" },
    { "interiores152barro", "B2Modular158/Materiais/interiores_152_barro" },
    { "interiorvidrodefrasco", "B2Modular158/Materiais/vidro_claro_da_janela" },
    // Casa Moura 186: corda do cesto de papéis.
    { "piercordadecanhamo", "B2Modular158/Materiais/pier_corda_de_canhamo" },
    // Casa Seixas 193: casca dos ovos do cesto da biblioteca.
    { "interiorcascadosovos", "B2Modular158/Materiais/interiores_152_louca_clara" }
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
            ? AssetDatabase.LoadAssetAtPath<Material>(slug.StartsWith("Assets/") ? slug + ".mat" : $"{environment}{slug}.mat") : null;
        if (!material) throw new InvalidOperationException($"Sem material existente para {name} em {path}.");
        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), material);
    }
    importer.SaveAndReimport();
}
var outside = models.SelectMany(p => AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponentsInChildren<Renderer>(true))
    .SelectMany(r => r.sharedMaterials).Count(m => !m || !AssetDatabase.GetAssetPath(m).EndsWith(".mat"));
return $"models={models.Length} embeddedMaterials={outside}";
