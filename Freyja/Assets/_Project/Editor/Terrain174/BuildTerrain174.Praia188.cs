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

    static int Palms()
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(PalmAsset);
        var parent = new GameObject(PalmRootName).transform; parent.SetParent(root, false);
        var rng = new System.Random(188); var placed = new List<Vector2>();
        float x0 = beach.Min(v => v.x) - 6, x1 = beach.Max(v => v.x) + 6, z0 = beach.Min(v => v.y) - 6, z1 = beach.Max(v => v.y) + 6;
        // Grupos: um centro sorteado e de 1 a 3 coqueiros em volta dele.
        for (int tries = 0; tries < 4000 && placed.Count < 10; tries++)
        {
            var c = new Vector2(Mathf.Lerp(x0, x1, (float)rng.NextDouble()), Mathf.Lerp(z0, z1, (float)rng.NextDouble()));
            if (!PalmOk(c, placed)) continue;
            int n = 1 + rng.Next(3);
            for (int i = 0; i < n * 6 && n > 0; i++)
            {
                var p = i == 0 ? c : c + Random2(rng) * 5.5f;
                if (!PalmOk(p, placed)) continue;
                placed.Add(p); n--;
                float h = Height(p.x, p.y), k = 1.55f + (float)rng.NextDouble() * 0.55f;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent); go.name = "Coqueiro";
                go.transform.localPosition = new Vector3(p.x, h - 0.15f, p.y);
                go.transform.localRotation = Quaternion.Euler(270, rng.Next(360), 0);
                go.transform.localScale = src.transform.localScale * k;
                var col = new GameObject("Colisão do tronco") { layer = 8 }; col.transform.SetParent(go.transform.parent, false);
                col.transform.localPosition = go.transform.localPosition + Vector3.up * 1.5f;
                var cc = col.AddComponent<CapsuleCollider>(); cc.radius = 0.22f; cc.height = 3f;
                col.transform.SetParent(go.transform, true);
            }
        }
        ambienteRep["coqueiros"] = placed.Count;
        return placed.Count;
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
        foreach (var nm in new[] { "Pedras da costa", PalmRootName }) { var old = root.Find(nm); if (old) Object.DestroyImmediate(old.gameObject); }
        int n = Palms();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return $"{n} coqueiros; pedras da costa removidas";
    }
}
