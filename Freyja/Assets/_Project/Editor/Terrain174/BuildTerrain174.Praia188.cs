using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Spec 188: a praia da ilha v3 sem as pedras da costa (kit 020) e com coqueiros (BeachPalm, Nature032),
// o mesmo modelo do coqueiro da praia da ilha atual. Os coqueiros ficam na faixa seca da praia, longe da
// água, das ruas e dos lotes, em grupos soltos; tronco com colisão, copa sem.
public static partial class BuildTerrain174
{
    public static bool GerarPedrasCosta = false;
    const string PalmAsset = "Assets/ThirdParty/Nature032/BeachPalm.fbx";
    const string PalmRootName = "Coqueiros da praia";

    // Spec 191: 3 coqueiros em 2 grupos fixos, alturas e inclinações variadas (a spec 188 tinha 10 em fileira).
    static int Palms()
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(PalmAsset);
        var parent = new GameObject(PalmRootName).transform; parent.SetParent(root, false);
        var rng = new System.Random(191); int count = 0;
        foreach (var (cx, cz, n) in new[] { (5f, -35.5f, 2), (42f, -30.5f, 1) })
            for (int i = 0; i < n; i++)
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2), d = i == 0 ? 0 : 1.6f + (float)rng.NextDouble() * 1.6f;
                var p = new Vector2(cx + Mathf.Cos(a) * d, cz + Mathf.Sin(a) * d);
                float h = Height(p.x, p.y), k = 1.75f * (0.7f + 0.55f * (float)rng.NextDouble()), tilt = 6 + (float)rng.NextDouble() * 12;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent); go.name = "Coqueiro";
                go.transform.localPosition = new Vector3(p.x, h - 0.15f, p.y);
                var lean = Quaternion.AngleAxis(tilt, Quaternion.Euler(0, (float)(rng.NextDouble() * 60 - 30), 0) * Vector3.left);
                go.transform.localRotation = lean * Quaternion.Euler(270, rng.Next(360), 0);
                go.transform.localScale = src.transform.localScale * k;
                var col = new GameObject("Colisão do tronco") { layer = 8 }; col.transform.SetParent(go.transform.parent, false);
                col.transform.localPosition = go.transform.localPosition + Vector3.up * 1.5f;
                var cc = col.AddComponent<CapsuleCollider>(); cc.radius = 0.22f; cc.height = 3f;
                col.transform.SetParent(go.transform, true); count++;
            }
        ambienteRep["coqueiros"] = count;
        BeachProps();
        return count;
    }

    static Vector2 Random2(System.Random rng) { float a = (float)(rng.NextDouble() * Mathf.PI * 2); return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (0.6f + (float)rng.NextDouble() * 0.4f); }

    static bool PalmOk(Vector2 p, List<Vector2> placed)
    {
        float h = Height(p.x, p.y);
        if (h < 0.7f || h > 2.6f) return false;                                // faixa seca, antes da grama
        if (!Inside(beach, p) && h > 1.6f) return false;                       // fora do polígono, só na areia baixa
        if (NearRoad(p) < 2.5f || InLot(p, 1.5f)) return false;
        if (p.x > -42 && p.x < -24 && p.y < -38) return false;                 // livre no cais
        return placed.All(q => (q - p).sqrMagnitude > 4.5f * 4.5f);
    }

    [MenuItem("Freyja/Terreno 174/Refazer só a praia da ilha v3 (spec 188)")]
    public static string RedoBeachV3()
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Saia de Play Mode.");
        Load(); ResolveLevels();
        root = SceneRoot(RootName).transform; ambienteRep = new JObject();
        foreach (var nm in new[] { "Pedras da costa", PalmRootName, BeachPropsName, DunaName }) { var old = root.Find(nm); if (old) Object.DestroyImmediate(old.gameObject); }
        int n = Palms(); DunaV3();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return $"{n} coqueiros, objetos de pesca e capim de duna; pedras da costa removidas";
    }
}
