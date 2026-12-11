// Specs 176 a 194 (igreja 180, casa Faria 185, casa Moura 186, casa Neves 187, casa Batista 189, casa Costa 190, casa Nogueira 192, casa Seixas 193, casa Marçal (Raul) 194): construção modular na ilha v3 ao lado do que já estava no lote (L3 dos Gomes, blocos da Venda e do salão),
// uma ativa e a outra desativada, com troca por menu e janelas acesas à noite.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class BuildTerrain174
{
    const string Gomes176Name = "Construção — Casa_Gomes_176";
    // Marca no nome da luminária: o nome do prefab da construção modular (ex.: Casa_Gomes_176, Venda_177).
    static string ModularTag(Transform house) => house.name.Replace("Construção — ", "");

    // Mesma regra da PlaceBuilding: porta no −Z local, giro de 180°, caixa dos renderizadores centrada no lote.
    static void PlaceModular176(Transform g, Lot l)
    {
        if (l.modular == null) return;
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>((string)l.modular["prefab"]);
        if (!asset) { Debug.LogWarning($"Spec 176: prefab modular ausente para {l.name}"); return; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, g);
        go.name = "Construção — " + asset.name;
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.Euler(0, 180 + ((float?)l.modular["giro"] ?? 0), 0);
        go.transform.localScale = Vector3.one;
        var rs = go.GetComponentsInChildren<Renderer>(true);
        var b = new Bounds(g.InverseTransformPoint(rs[0].bounds.center), Vector3.zero);
        foreach (var r in rs)
            for (int i = 0; i < 8; i++)
                b.Encapsulate(g.InverseTransformPoint(r.bounds.center + Vector3.Scale(r.bounds.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2f - 1))));
        go.transform.localPosition = new Vector3(-b.center.x, ((float?)l.modular["y"] ?? 0) + 0.02f, -b.center.z);
        bool active = (bool?)l.modular["ativa"] ?? true;
        go.SetActive(active);
        foreach (Transform c in g)
            if (c != go.transform) c.gameObject.SetActive(!active);
        bool rotated = Mathf.Abs(Mathf.DeltaAngle(l.yaw, 90)) < 1 || Mathf.Abs(Mathf.DeltaAngle(l.yaw, -90)) < 1;
        float wx = rotated ? b.size.z : b.size.x, wz = rotated ? b.size.x : b.size.z;
        buildingRep.Add(new JObject
        {
            ["lote"] = l.name, ["prefab"] = asset.name, ["modular_ativa"] = active, ["ocupa_x_m"] = Math.Round(wx, 2), ["ocupa_z_m"] = Math.Round(wz, 2),
            ["lote_x_m"] = l.w, ["lote_z_m"] = l.d, ["cabe"] = wx <= l.w + 0.01f && wz <= l.d + 0.01f
        });
    }

    // Janelas acesas da casa nova: a luminária da janela da Casa Marçal (mesma janela B2), nas marcas do prefab.
    static int GomesLights176(Transform oldRoot, List<Transform> v3Houses, List<Transform> oldInstances,
        Func<Transform, Vector3, Quaternion, string, GameObject> copy)
    {
        var template = oldRoot.Find("B1 — Luz da casa");
        var marcal = oldInstances.FirstOrDefault(t => t.name.StartsWith("Casa_Marcal_173"));
        int n = 0;
        foreach (var house in v3Houses.Where(h => h.Cast<Transform>().Any(c => c.name.StartsWith("Janela acesa"))))
        {
            if (!template || !marcal) { Debug.LogWarning("Spec 176: luminária de janela de referência ausente."); break; }
            var relative = Quaternion.Inverse(marcal.rotation) * template.rotation;
            foreach (Transform mark in house)
            {
                if (!mark.name.StartsWith("Janela acesa")) continue;
                var fixture = copy(template, mark.position, house.rotation * relative,
                    $"B1 — Luz da casa (v3 — {house.parent.name}, {ModularTag(house)}, {mark.name.Split('—').Last().Trim()})");
                fixture.transform.localScale = new Vector3(1.3f, 1.12f, 1f);
                fixture.SetActive(house.gameObject.activeSelf);
                n++;
            }
        }
        // A luminária da L3 copiada da ilha atual só acende quando a L3 está no lote.
        var l3 = v3Houses.FirstOrDefault(h => h.parent.name == "Gomes" && h.name != Gomes176Name);
        if (l3 && v3Houses.Any(h => h.name == Gomes176Name))
            foreach (var f in Gomes176L3Lights()) f.SetActive(l3.gameObject.activeSelf);
        return n;
    }

    static IEnumerable<GameObject> Gomes176L3Lights() =>
        (GameObject.Find(RootName + "/Luzes da noite (como na ilha atual)")?.transform.Cast<Transform>() ?? Enumerable.Empty<Transform>())
        .Where(t => t.name.StartsWith("L3 ") && t.name.Contains("(v3 — Gomes)")).Select(t => t.gameObject);

    [MenuItem("Freyja/Casa Gomes 176/Usar a casa modular na ilha v3")]
    static void MenuGomes176On() => Debug.Log(SetGomes176(true));

    [MenuItem("Freyja/Casa Gomes 176/Restaurar a L3 na ilha v3")]
    static void MenuGomes176Off() => Debug.Log(SetGomes176(false));

    [MenuItem("Freyja/Venda 177/Usar a venda modular na ilha v3")]
    static void MenuVenda177On() => Debug.Log(SetVenda177(true));

    [MenuItem("Freyja/Venda 177/Restaurar o bloco provisório na ilha v3")]
    static void MenuVenda177Off() => Debug.Log(SetVenda177(false));

    [MenuItem("Freyja/Salão 178/Usar o salão modular na ilha v3")]
    static void MenuSalao178On() => Debug.Log(SetSalao178(true));

    [MenuItem("Freyja/Salão 178/Restaurar o bloco provisório na ilha v3")]
    static void MenuSalao178Off() => Debug.Log(SetSalao178(false));

    public static string SetSalao178(bool modular) => SetModularLot("Salão comunitário e escola", "Salao_178", modular);
 
    [MenuItem("Freyja/Ruína 179/Usar a ruína modular na ilha v3")]
    static void MenuRuina179On() => Debug.Log(SetRuina179(true));

    [MenuItem("Freyja/Ruína 179/Restaurar o bloco provisório na ilha v3")]
    static void MenuRuina179Off() => Debug.Log(SetRuina179(false));

    public static string SetRuina179(bool modular) => SetModularLot("Ruína (entrada da mina)", "Ruina_179", modular);
    [MenuItem("Freyja/Padaria 181/Usar a padaria modular na ilha v3")]
    static void MenuPadaria181On() => Debug.Log(SetPadaria181(true));

    [MenuItem("Freyja/Padaria 181/Restaurar o bloco provisório na ilha v3")]
    static void MenuPadaria181Off() => Debug.Log(SetPadaria181(false));

    public static string SetPadaria181(bool modular) => SetModularLot("Padaria", "Padaria_181", modular);
    [MenuItem("Freyja/Igreja 180/Usar a igreja modular na ilha v3")]
    static void MenuIgreja180On() => Debug.Log(SetIgreja180(true));

    [MenuItem("Freyja/Igreja 180/Restaurar o bloco provisório na ilha v3")]
    static void MenuIgreja180Off() => Debug.Log(SetIgreja180(false));

    public static string SetIgreja180(bool modular) => SetModularLot("Igreja", "Igreja_180", modular);
    [MenuItem("Freyja/Casa Faria 185/Usar a casa modular na ilha v3")]
    static void MenuFaria185On() => Debug.Log(SetFaria185(true));

    [MenuItem("Freyja/Casa Faria 185/Restaurar a B3 na ilha v3")]
    static void MenuFaria185Off() => Debug.Log(SetFaria185(false));

    public static string SetFaria185(bool modular) => SetModularLot("Faria (Teresa)", "Casa_Faria_185", modular);

    [MenuItem("Freyja/Casa Moura 186/Usar a casa modular na ilha v3")]
    static void MenuMoura186On() => Debug.Log(SetMoura186(true));

    [MenuItem("Freyja/Casa Moura 186/Restaurar o bloco provisório na ilha v3")]
    static void MenuMoura186Off() => Debug.Log(SetMoura186(false));

    public static string SetMoura186(bool modular) => SetModularLot("Moura (Cecília)", "Casa_Moura_186", modular);

    [MenuItem("Freyja/Casa Neves 187/Usar a casa modular na ilha v3")]
    static void MenuNeves187On() => Debug.Log(SetNeves187(true));

    [MenuItem("Freyja/Casa Neves 187/Restaurar a A1 na ilha v3")]
    static void MenuNeves187Off() => Debug.Log(SetNeves187(false));

    public static string SetNeves187(bool modular) => SetModularLot("Neves", "Casa_Neves_187", modular);

    [MenuItem("Freyja/Casa Batista 189/Usar a casa modular na ilha v3")]
    static void MenuBatista189On() => Debug.Log(SetBatista189(true));

    [MenuItem("Freyja/Casa Batista 189/Restaurar a A3 na ilha v3")]
    static void MenuBatista189Off() => Debug.Log(SetBatista189(false));

    public static string SetBatista189(bool modular) => SetModularLot("Batista", "Casa_Batista_189", modular);

    [MenuItem("Freyja/Casa Costa 190/Usar a casa modular na ilha v3")]
    static void MenuCosta190On() => Debug.Log(SetCosta190(true));

    [MenuItem("Freyja/Casa Costa 190/Restaurar a L2 na ilha v3")]
    static void MenuCosta190Off() => Debug.Log(SetCosta190(false));

    public static string SetCosta190(bool modular) => SetModularLot("Costa", "Casa_Costa_190", modular);

    [MenuItem("Freyja/Casa Nogueira 192/Usar a casa modular na ilha v3")]
    static void MenuNogueira192On() => Debug.Log(SetNogueira192(true));

    [MenuItem("Freyja/Casa Nogueira 192/Restaurar a L1 na ilha v3")]
    static void MenuNogueira192Off() => Debug.Log(SetNogueira192(false));

    public static string SetNogueira192(bool modular) => SetModularLot("Nogueira", "Casa_Nogueira_192", modular);

    [MenuItem("Freyja/Casa Seixas 193/Usar a casa modular na ilha v3")]
    static void MenuSeixas193On() => Debug.Log(SetSeixas193(true));

    [MenuItem("Freyja/Casa Seixas 193/Restaurar a A4 na ilha v3")]
    static void MenuSeixas193Off() => Debug.Log(SetSeixas193(false));

    public static string SetSeixas193(bool modular) => SetModularLot("Seixas", "Casa_Seixas_193", modular);

    [MenuItem("Freyja/Casa Marçal Raul 194/Usar a casa modular na ilha v3")]
    static void MenuMarcalRaul194On() => Debug.Log(SetMarcalRaul194(true));

    [MenuItem("Freyja/Casa Marçal Raul 194/Restaurar a B4 na ilha v3")]
    static void MenuMarcalRaul194Off() => Debug.Log(SetMarcalRaul194(false));

    public static string SetMarcalRaul194(bool modular) => SetModularLot("Marçal (Raul)", "Casa_Marcal_Raul_194", modular);
    public static string SetGomes176(bool modular) => SetModularLot("Gomes", "Casa_Gomes_176", modular);
    public static string SetVenda177(bool modular) => SetModularLot("Venda", "Venda_177", modular);

    // Alterna a construção modular e o que já estava no lote, com as luzes das janelas; grava a escolha no layout.json.
    public static string SetModularLot(string lotName, string prefabName, bool modular)
    {
        if (Application.isPlaying) throw new InvalidOperationException("Saia do Play Mode.");
        var lot = GameObject.Find(RootName + "/Lotes/" + lotName)?.transform;
        var nova = lot ? lot.Find("Construção — " + prefabName) : null;
        if (!nova) throw new InvalidOperationException($"Gere a ilha v3 com {prefabName} antes de alternar.");
        foreach (Transform c in lot) c.gameObject.SetActive(c == nova ? modular : !modular);
        var lights = GameObject.Find(RootName + "/Luzes da noite (como na ilha atual)")?.transform;
        if (lights)
            foreach (Transform f in lights)
            {
                if (!f.name.Contains("(v3 — " + lotName)) continue;
                f.gameObject.SetActive(f.name.Contains(prefabName) ? modular : !modular);
            }
        SyncMinaMouth();
        var path = Path.Combine(SpecDir, "layout.json");
        var json = JObject.Parse(File.ReadAllText(path));
        var entry = json["lotes"].First(t => (string)t["nome"] == lotName)["construcao"]?["modular"];
        if (entry != null && (bool?)entry["ativa"] != modular)
        {
            entry["ativa"] = modular;
            File.WriteAllText(path, json.ToString(Newtonsoft.Json.Formatting.Indented).Replace("  ", " ") + "\n");
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return modular ? $"{prefabName} ativa no lote {lotName} da ilha v3." : $"Construção anterior restaurada no lote {lotName} da ilha v3.";
    }

    /// <summary>A "Boca do túnel da mina" do gerador fica escondida (não apagada) enquanto a ruína
    /// modular da spec 179 está ativa: a entrada da mina passa a ser a porta pregada da ruína.</summary>
    static void SyncMinaMouth()
    {
        var root = GameObject.Find(RootName)?.transform;
        var mouth = root ? root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Boca do túnel da mina") : null;
        var ruin = GameObject.Find(RootName + "/Lotes/Ruína (entrada da mina)/Construção — Ruina_179");
        if (mouth) mouth.gameObject.SetActive(!(ruin && ruin.activeSelf));
        var tunnel = root ? root.Find("Mina — túnel 183") : null; // spec 183: o túnel só existe com a ruína modular
        if (tunnel) tunnel.gameObject.SetActive(ruin && ruin.activeSelf);
    }
}
