// Spec 176: casa modular dos Gomes na ilha v3, ao lado da L3 no mesmo lote, uma ativa e a outra desativada.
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
    const string Gomes176Lot = RootName + "/Lotes/Gomes";
    const string Gomes176Name = "Construção — Casa_Gomes_176";
    const string Gomes176Tag = "Gomes 176";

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
            if (c != go.transform && c.name.StartsWith("Construção")) c.gameObject.SetActive(!active);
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
        foreach (var house in v3Houses.Where(h => h.name == Gomes176Name))
        {
            if (!template || !marcal) { Debug.LogWarning("Spec 176: luminária de janela de referência ausente."); break; }
            var relative = Quaternion.Inverse(marcal.rotation) * template.rotation;
            foreach (Transform mark in house)
            {
                if (!mark.name.StartsWith("Janela acesa")) continue;
                var fixture = copy(template, mark.position, house.rotation * relative,
                    $"B1 — Luz da casa (v3 — {house.parent.name}, {Gomes176Tag}, {mark.name.Split('—').Last().Trim()})");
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

    // Alterna as duas casas do lote e as luzes das janelas; grava a escolha no layout.json para a próxima geração.
    public static string SetGomes176(bool modular)
    {
        if (Application.isPlaying) throw new InvalidOperationException("Saia do Play Mode.");
        var lot = GameObject.Find(Gomes176Lot)?.transform;
        var nova = lot ? lot.Find(Gomes176Name) : null;
        var antiga = lot ? lot.Cast<Transform>().FirstOrDefault(c => c.name.StartsWith("Construção") && c != nova) : null;
        if (!nova || !antiga) throw new InvalidOperationException("Gere a ilha v3 com a casa 176 antes de alternar.");
        nova.gameObject.SetActive(modular);
        antiga.gameObject.SetActive(!modular);
        var lights = GameObject.Find(RootName + "/Luzes da noite (como na ilha atual)")?.transform;
        if (lights)
            foreach (Transform f in lights)
            {
                if (f.name.Contains(Gomes176Tag)) f.gameObject.SetActive(modular);
                else if (f.name.StartsWith("L3 ") && f.name.Contains("(v3 — Gomes)")) f.gameObject.SetActive(!modular);
            }
        var path = Path.Combine(SpecDir, "layout.json");
        var json = JObject.Parse(File.ReadAllText(path));
        var entry = json["lotes"].First(t => (string)t["nome"] == "Gomes")["construcao"]["modular"];
        if (entry != null && (bool?)entry["ativa"] != modular)
        {
            entry["ativa"] = modular;
            File.WriteAllText(path, json.ToString(Newtonsoft.Json.Formatting.Indented).Replace("  ", " ") + "\n");
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return modular ? "Casa modular dos Gomes (176) ativa na ilha v3." : "L3 restaurada no lote dos Gomes da ilha v3.";
    }
}
