// Spec 175 — ambiente da ilha atual na ilha v3: mar, cais e barcos, árvores e arbustos MegaKit, flores e grama.
// Só lê a ilha atual (Island023); tudo o que cria fica sob "Ilha v3 — teste".
using System.Collections.Generic;
using System.Linq;
using Freyja.Environment;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class BuildTerrain174
{
    public static bool GerarAmbiente = true;
    static JObject ambienteRep = new JObject();

    const string Trees = "Assets/_Project/Art/Environment/MegaKitTrees156/";
    const string Nature = "Assets/ThirdParty/Nature032/";
    const string SeaMat = "Assets/_Project/Art/Environment/Water/Water079/IslandWaterMain.mat";
    const string GrassArt = "Assets/_Project/Art/Environment/Vegetation/Grass029/";

    // Píer 171: a ponta de terra fica em z = −43,5, como o píer do kit 020; a ponta do mar vai ao sul.
    static readonly Vector3 PierPos = new Vector3(-35.5f, 1.5f, -61.66f);

    static Transform Island() => SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == "Island023")?.transform;
    static GameObject SceneRoot(string name) => SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == name);

    // ---------- mar ----------
    // Mesmo material da ilha atual. O plano atual cobre x de −300 a 300; este começa em x = 300 (ondas em
    // coordenadas de mundo, sem emenda) e cobre a v3 com sobra. As cristas da costa (_Coast) só existem na ilha atual.
    static void SeaV3()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Plane); go.name = "Mar (mesmo da ilha atual)";
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(root, false);
        go.transform.position = new Vector3(450, 0, 22); go.transform.localScale = new Vector3(30, 1, 40);
        var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(SeaMat);
        var src = Island()?.Find("Mar");
        if (src) { go.layer = src.gameObject.layer; var sr = src.GetComponent<MeshRenderer>(); r.shadowCastingMode = sr.shadowCastingMode; r.receiveShadows = sr.receiveShadows; }
        ambienteRep["mar"] = "plano 300 × 400 m (x 300–600), material IslandWaterMain";
    }

    // ---------- cais e barcos ----------
    static void PierAndBoats()
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Cais_Modular_171.prefab");
        var pier = (GameObject)PrefabUtility.InstantiatePrefab(asset, root);
        pier.transform.localPosition = PierPos; pier.transform.localRotation = Quaternion.Euler(0, 180, 0);
        // Barcos: cópias dos da ilha atual, na mesma posição relativa ao píer (lá: píer em −33,9/−63,8).
        var refPier = new Vector3(-33.9f, 1.82f, -63.8f); int boats = 0;
        foreach (var nm in new[] { "Bote dos visitantes", "Barco do pescador" })
        {
            var src = SceneRoot(nm); if (!src) { Debug.LogWarning("Spec 175: barco ausente " + nm); continue; }
            var copy = Object.Instantiate(src, root); copy.name = nm;
            var rel = src.transform.position - refPier;
            copy.transform.position = Origin + new Vector3(PierPos.x + rel.x, src.transform.position.y, PierPos.z + rel.z);
            copy.transform.rotation = src.transform.rotation; boats++;
        }
        ambienteRep["cais"] = $"Cais_Modular_171 + {boats} barcos";
    }

    // ---------- árvores e arbustos ----------
    // Proporções e escalas das árvores da ilha atual (22 TwistedTree, 9 Pine_2, 4 Pine_1, 1 CommonTree).
    static void Tree(Transform t, System.Random rng)
    {
        double k = rng.NextDouble() * 36; string id; float s0, s1;
        if (k < 22) { id = "TwistedTree_1"; s0 = .21f; s1 = .35f; }
        else if (k < 31) { id = "Pine_2"; s0 = .44f; s1 = .84f; }
        else if (k < 35) { id = "Pine_1"; s0 = .55f; s1 = .87f; }
        else { id = "CommonTree_1"; s0 = .5f; s1 = .65f; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Trees + id + ".prefab"), t);
        go.transform.localPosition = Vector3.down * 0.1f; go.transform.localRotation = Quaternion.Euler(0, rng.Next(360), 0);
        go.transform.localScale = Vector3.one * Mathf.Lerp(s0, s1, (float)rng.NextDouble());
    }

    static bool InLot(Vector2 p, float pad) => lots.Any(l => RectDist(p, l.c, l.w + 2 * pad, l.d + 2 * pad) <= 0) || extras.Any(e => RectDist(p, e.c, e.w + 2 * pad, e.d + 2 * pad) <= 0);
    static float RoadClear(Vector2 p) => roads.Min(r => RoadSample(r, p).Item1 - r.width / 2);
    static float Alpha(Vector2 p, int layer)
    {
        int x = Mathf.Clamp(Mathf.RoundToInt((p.x - MinX) / (MaxX - MinX) * (AlphaRes - 1)), 0, AlphaRes - 1);
        int z = Mathf.Clamp(Mathf.RoundToInt((p.y - MinZ) / (MaxZ - MinZ) * (AlphaRes - 1)), 0, AlphaRes - 1);
        return lastAlpha[z, x, layer];
    }

    // Arbustos na borda das matas, como "Arbustos 157 — crista noroeste".
    static void Bushes(System.Random rng)
    {
        var parent = new GameObject("Arbustos").transform; parent.SetParent(root, false);
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Trees + "Bush_Common.prefab");
        foreach (var poly in forests)
            for (int i = 0; i < poly.Length; i++)
            {
                var a = poly[i]; var b = poly[(i + 1) % poly.Length]; int n = Mathf.CeilToInt(Vector2.Distance(a, b) / 1.6f);
                var nrm = new Vector2(b.y - a.y, a.x - b.x).normalized;
                for (int k = 0; k < n; k++)
                {
                    var p = Vector2.Lerp(a, b, (k + (float)rng.NextDouble()) / n) + nrm * ((float)rng.NextDouble() * 3 - 1.5f);
                    float h = Height(p.x, p.y);
                    if (h < 1.2f || RoadClear(p) < 0.8f || InLot(p, 0.8f)) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
                    go.transform.localPosition = new Vector3(p.x, h - 0.05f, p.y); go.transform.localRotation = Quaternion.Euler(0, rng.Next(360), 0);
                    go.transform.localScale = Vector3.one * Mathf.Lerp(.29f, .49f, (float)rng.NextDouble()); go.isStatic = true;
                }
            }
        ambienteRep["arbustos"] = parent.childCount;
    }

    // Flores como "Campo florido - Quintais": canteiros em volta das casas e na borda do largo.
    static void Flowers()
    {
        var parent = new GameObject("Flores").transform; parent.SetParent(root, false);
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(Nature + "CoastalFlowers.fbx");
        var leaf = AssetDatabase.LoadAssetAtPath<Material>(Nature + "Folhagem oliva.mat");
        var petals = new[] { "Pétala coral suave", "Pétala creme", "Pétala amarela" }.Select(n => AssetDatabase.LoadAssetAtPath<Material>(Nature + n + ".mat")).ToArray();
        var rng = new System.Random(175);
        var beds = lots.Where(l => l.type == "casa").Select(l => (l, 1.6f)).ToList();
        if (largo != null) beds.Add((largo, 1.0f));
        foreach (var (l, ring) in beds)
        {
            var petal = petals[rng.Next(petals.Length)];
            float hw = l.w / 2 + ring, hd = l.d / 2 + ring, per = 4 * (hw + hd); int n = Mathf.CeilToInt(per / 1.3f);
            for (int k = 0; k < n; k++)
            {
                float u = (k + (float)rng.NextDouble() * 0.5f) / n * per; Vector2 o;
                if (u < 2 * hw) o = new Vector2(-hw + u, -hd);
                else if ((u -= 2 * hw) < 2 * hd) o = new Vector2(hw, -hd + u);
                else if ((u -= 2 * hd) < 2 * hw) o = new Vector2(hw - u, hd);
                else { u -= 2 * hw; o = new Vector2(-hw, hd - u); }
                var p = l.c + o + new Vector2((float)rng.NextDouble() - .5f, (float)rng.NextDouble() - .5f) * 0.6f;
                float h = Height(p.x, p.y);
                if (h < 1.2f || RoadClear(p) < 0.7f || InLot(p, 0.4f) || Alpha(p, 2) > 0.3f || Alpha(p, 1) > 0.5f) continue;
                if (Mathf.Abs(h - l.y) > 1.2f) continue; // só no nível do quintal, não na encosta
                var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx, parent); go.name = "CoastalFlowers — " + l.name;
                go.transform.localPosition = new Vector3(p.x, h, p.y); go.transform.localRotation = Quaternion.Euler(270, rng.Next(360), 0);
                go.transform.localScale = Vector3.one * rng.Next(90, 121); go.isStatic = true;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) { var m = r.sharedMaterials; if (m.Length >= 3) r.sharedMaterials = new[] { leaf, petal, petal }; }
            }
        }
        ambienteRep["flores"] = parent.childCount;
    }

    // ---------- grama ----------
    // Mesmo CoastalGrass da ilha atual (cópia das configurações) com layout próprio, calculado da pintura do terreno v3:
    // camada Grama inteira, Mata com metade da densidade; calçamento, terra, areia, lotes e largo ficam sem grama.
    static void GrassV3(Terrain terrain)
    {
        var src = Island()?.GetComponentsInChildren<CoastalGrass>(true).FirstOrDefault();
        if (!src) { Debug.LogWarning("Spec 175: CoastalGrass da ilha atual não encontrado."); return; }
        var fbxMeshes = AssetDatabase.LoadAllAssetsAtPath(GrassArt + "CoastalGrass.fbx").OfType<Mesh>().ToArray();
        var meshes = new[] { "CoastalTuftFan", "CoastalTuftTall", "CoastalTuftSimple" }.Select(n => fbxMeshes.Single(m => m.name == n)).ToArray();
        const float step = 0.27f, cell = 8f;
        var rng = new System.Random(1750);
        var cells = new Dictionary<(int, int), (List<Matrix4x4>[] v, Bounds b)>();
        int total = 0;
        for (float z = MinZ + 1; z < MaxZ - 1; z += step)
            for (float x = MinX + 1; x < MaxX - 1; x += step)
            {
                var p = new Vector2(x + ((float)rng.NextDouble() - .5f) * step, z + ((float)rng.NextDouble() - .5f) * step);
                float acc = (float)rng.NextDouble(), choice = (float)rng.NextDouble(), size = (float)rng.NextDouble(), yaw = (float)rng.NextDouble() * 360;
                float w = Alpha(p, 0) + 0.5f * Alpha(p, 4); if (w < 0.45f) continue;
                float cluster = Mathf.PerlinNoise(p.x * 0.11f + 34.6f, p.y * 0.11f + 71.3f);
                float dens = Mathf.SmoothStep(0.20f, 0.97f, Mathf.InverseLerp(0.30f, 0.70f, cluster)) * Mathf.Clamp01(w);
                if (acc >= dens) continue;
                if (InLot(p, 0.3f) || (largo != null && RectDist(p, largo.c, largo.w + 0.6f, largo.d + 0.6f) <= 0)) continue;
                float h = TerrainAt(terrain, p); if (h < 1.0f) continue;
                int variant = choice < 0.29f ? 0 : choice < 0.54f ? 1 : 2;
                float scale = Mathf.Lerp(0.57f, 1.0f, Mathf.Lerp(size, cluster, 0.3f));
                var world = Origin + new Vector3(p.x, h + 0.003f, p.y);
                var key = (Mathf.FloorToInt(world.x / cell), Mathf.FloorToInt(world.z / cell));
                if (!cells.TryGetValue(key, out var c)) c = (meshes.Select(_ => new List<Matrix4x4>()).ToArray(), new Bounds(world, Vector3.zero));
                c.v[variant].Add(Matrix4x4.TRS(world, Quaternion.Euler(0, yaw, 0), Vector3.one * scale));
                var mb = meshes[variant].bounds; float rad = scale * (mb.center.magnitude + mb.extents.magnitude) + CoastalGrassLayout.MaxWindBend;
                c.b.Encapsulate(new Bounds(world, Vector3.one * 2 * rad)); cells[key] = c; total++;
            }
        var packed = cells.Values.Select(c => new CoastalGrassLayout.Cell
        {
            Bounds = c.b,
            Batches = c.v.SelectMany((list, mi) => Enumerable.Range(0, (list.Count + CoastalGrassLayout.MaxBatchSize - 1) / CoastalGrassLayout.MaxBatchSize)
                .Select(bi => new CoastalGrassLayout.Batch { MeshIndex = mi, Instances = list.GetRange(bi * CoastalGrassLayout.MaxBatchSize, Mathf.Min(CoastalGrassLayout.MaxBatchSize, list.Count - bi * CoastalGrassLayout.MaxBatchSize)).ToArray() })).ToArray()
        }).ToArray();
        string path = Data + "GramaV3Layout.asset";
        var layout = AssetDatabase.LoadAssetAtPath<CoastalGrassLayout>(path);
        if (!layout) { layout = ScriptableObject.CreateInstance<CoastalGrassLayout>(); AssetDatabase.CreateAsset(layout, path); }
        layout.SetCells(packed); EditorUtility.SetDirty(layout);

        var go = new GameObject("Grama v3 (CoastalGrass)"); go.transform.SetParent(root, false); go.layer = src.gameObject.layer;
        go.transform.position = Vector3.zero; // as matrizes estão em coordenadas de mundo
        var cg = go.AddComponent<CoastalGrass>();
        EditorUtility.CopySerialized(src, cg);
        var so = new SerializedObject(cg);
        so.FindProperty("layout").objectReferenceValue = layout;
        foreach (var n in new[] { "authoredLayout", "surfaceMask", "densityLayout" }) { var pr = so.FindProperty(n); if (pr != null) pr.objectReferenceValue = null; }
        so.ApplyModifiedPropertiesWithoutUndo();
        ambienteRep["grama_tufos"] = total; ambienteRep["grama_celulas"] = packed.Length;
    }
}
