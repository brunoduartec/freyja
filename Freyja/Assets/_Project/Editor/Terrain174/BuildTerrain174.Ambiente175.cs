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
        // Mesma malha densa do mar atual (SeaGrid, 10 × 10 m, 241 × 241 vértices): com o Plane do Unity (10 × 10 quads)
        // as ondas e a luz eram interpoladas em quads de 80 m.
        var go = new GameObject("Mar (mesmo da ilha atual)");
        go.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Environment/Water/Mar049/SeaGrid.asset");
        go.AddComponent<MeshRenderer>();
        go.transform.SetParent(root, false);
        // Rodada 3: 800 × 1050 m (x 300–1100), para a borda do plano não aparecer nas vistas de longe.
        go.transform.position = new Vector3(700, 0, 25); go.transform.localScale = new Vector3(80, 60, 105);
        var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(SeaMat);
        var src = Island()?.Find("Mar");
        if (src) { go.layer = src.gameObject.layer; var sr = src.GetComponent<MeshRenderer>(); r.shadowCastingMode = sr.shadowCastingMode; r.receiveShadows = sr.receiveShadows; }
        SeabedSkirt();
        ambienteRep["mar"] = "plano 800 × 1050 m (x 300–1100), material IslandWaterMain, fundo em rampa em volta do terreno";
    }

    // O mar da ilha atual tinge pela profundidade (_CameraDepthTexture): fundo raso fica claro, fundo distante fica escuro.
    // O terreno v3 terminava a −2,5 m, e o retângulo inteiro dele aparecia claro no mar. Agora o fundo desce a −16 m até a
    // borda (Base) e esta rampa continua dali a −40 m em 30 m, sem degrau entre o fundo do terreno e o vazio.
    static void SeabedSkirt()
    {
        var terrain = root.GetComponentInChildren<Terrain>();
        var td = terrain.terrainData; int res = td.heightmapResolution;
        Vector3 o = terrain.transform.position, s = td.size;
        float edge = o.y + td.GetHeight(0, 0), deep = -40f, reach = 30f;
        Vector3 i0 = new Vector3(o.x, edge, o.z), i1 = new Vector3(o.x + s.x, edge, o.z), i2 = new Vector3(o.x + s.x, edge, o.z + s.z), i3 = new Vector3(o.x, edge, o.z + s.z);
        Vector3 o0 = i0 + new Vector3(-reach, deep - edge, -reach), o1 = i1 + new Vector3(reach, deep - edge, -reach), o2 = i2 + new Vector3(reach, deep - edge, reach), o3 = i3 + new Vector3(-reach, deep - edge, reach);
        var mesh = new Mesh { name = "Fundo do mar v3" };
        mesh.vertices = new[] { i0, i1, i2, i3, o0, o1, o2, o3 };
        mesh.triangles = new[] { 0, 5, 4, 0, 1, 5, 1, 6, 5, 1, 2, 6, 2, 7, 6, 2, 3, 7, 3, 4, 7, 3, 0, 4 }; // horário visto de cima
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        string meshPath = Data + "FundoMarV3.asset", matPath = Data + "FundoMarV3.mat";
        AssetDatabase.DeleteAsset(meshPath); AssetDatabase.CreateAsset(mesh, meshPath);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (!mat) { mat = new Material(Shader.Find("Standard")) { color = new Color(0.22f, 0.2f, 0.15f) }; mat.SetFloat("_Glossiness", 0); AssetDatabase.CreateAsset(mat, matPath); }
        var go = new GameObject("Fundo do mar (rampa)"); go.transform.SetParent(root, false); go.transform.position = Vector3.zero; go.isStatic = true;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; // projeta sombra: no Forward, só quem projeta sombra entra na _CameraDepthTexture que tinge a água
    }

    // Refaz só o mar e o fundo da v3, sem gerar a ilha de novo (Edit Mode, cena Ilha_Principal aberta).
    [MenuItem("Freyja/Terreno 174/Refazer só o mar da ilha v3")]
    public static void RedoSeaV3()
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Saia de Play Mode.");
        root = SceneRoot(RootName).transform;
        foreach (var n in new[] { "Mar (mesmo da ilha atual)", "Fundo do mar (rampa)" }) { var old = root.Find(n); if (old) Object.DestroyImmediate(old.gameObject); }
        SeaV3();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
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
        // Manchas pela área verde inteira (Grama e Mata), longe de caminhos, lotes, portas e do largo.
        var meadow = new System.Random(1751); int field = 0;
        for (float z = MinZ + 2; z < MaxZ - 2; z += 1.15f)
            for (float x = MinX + 2; x < MaxX - 2; x += 1.15f)
            {
                var p = new Vector2(x + ((float)meadow.NextDouble() - .5f) * 0.9f, z + ((float)meadow.NextDouble() - .5f) * 0.9f);
                float patch = Mathf.PerlinNoise(p.x * 0.085f + 11.3f, p.y * 0.085f + 52.9f), roll = (float)meadow.NextDouble();
                if (patch < 0.56f || roll > Mathf.InverseLerp(0.56f, 0.72f, patch)) continue;
                if (Mathf.Max(Alpha(p, 0), Alpha(p, 4)) < 0.6f || Alpha(p, 1) > 0.3f || Alpha(p, 2) > 0.3f) continue;
                if (RoadClear(p) < 1.0f || InLot(p, 0.8f) || (largo != null && RectDist(p, largo.c, largo.w + 1.0f, largo.d + 1.0f) <= 0)) continue;
                float h = Height(p.x, p.y); if (h < 1.2f) continue;
                var petal = petals[Mathf.FloorToInt(Mathf.PerlinNoise(p.x * 0.05f + 3.1f, p.y * 0.05f + 8.7f) * 2.999f)];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx, parent); go.name = "CoastalFlowers — campo";
                go.transform.localPosition = new Vector3(p.x, h, p.y); go.transform.localRotation = Quaternion.Euler(270, meadow.Next(360), 0);
                go.transform.localScale = Vector3.one * meadow.Next(85, 121); go.isStatic = true;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) { var m = r.sharedMaterials; if (m.Length >= 3) r.sharedMaterials = new[] { leaf, petal, petal }; }
                field++;
            }
        ambienteRep["flores_campo"] = field;
        ambienteRep["flores"] = parent.childCount;
    }

    // ---------- grama ----------
    // Mesmo CoastalGrass da ilha atual (cópia das configurações) com layout próprio, calculado da pintura do terreno v3:
    // camada Grama inteira, Mata com metade da densidade; calçamento, terra, areia, lotes e largo ficam sem grama.
    // Quintais com construção também recebem grama; ficam de fora a planta da casa (+0,3 m), lotes ainda em bloco e os patamares extras.
    static List<(Transform lot, Bounds b)> footprints;
    static bool GrassBlocked(Vector2 p)
    {
        if (extras.Any(e => RectDist(p, e.c, e.w + 0.6f, e.d + 0.6f) <= 0)) return true;
        if (lots.Any(l => l.prefab == null && RectDist(p, l.c, l.w + 0.6f, l.d + 0.6f) <= 0)) return true;
        var w = Origin + new Vector3(p.x, 0, p.y);
        foreach (var (lot, b) in footprints)
        {
            var q = lot.InverseTransformPoint(w);
            if (q.x > b.min.x - 0.3f && q.x < b.max.x + 0.3f && q.z > b.min.z - 0.3f && q.z < b.max.z + 0.3f) return true;
        }
        return false;
    }

    static void GrassV3(Terrain terrain)
    {
        footprints = new List<(Transform, Bounds)>();
        foreach (Transform lot in root.Find("Lotes"))
            foreach (Transform c in lot)
            {
                if (!c.name.StartsWith("Construção")) continue;
                var rs = c.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) continue;
                var b = new Bounds(lot.InverseTransformPoint(rs[0].bounds.center), Vector3.zero);
                foreach (var r in rs) for (int i = 0; i < 8; i++)
                    b.Encapsulate(lot.InverseTransformPoint(r.bounds.center + Vector3.Scale(r.bounds.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2f - 1))));
                footprints.Add((lot, b));
            }
        var src = Island()?.GetComponentsInChildren<CoastalGrass>(true).FirstOrDefault();
        if (!src) { Debug.LogWarning("Spec 175: CoastalGrass da ilha atual não encontrado."); return; }
        var fbxMeshes = AssetDatabase.LoadAllAssetsAtPath(GrassArt + "CoastalGrass.fbx").OfType<Mesh>().ToArray();
        var meshes = new[] { "CoastalTuftFan", "CoastalTuftTall", "CoastalTuftSimple" }.Select(n => fbxMeshes.Single(m => m.name == n)).ToArray();
        // Rodada 4: passo 0,27 → 0,18 m (2,25× mais tufos), a pedido do Bruno; mesmo culling e LOD do CoastalGrass.
        const float step = 0.18f, cell = 8f;
        var rng = new System.Random(1750);
        var cells = new Dictionary<(int, int), (List<Matrix4x4>[] v, Bounds b)>();
        int total = 0;
        for (float z = MinZ + 1; z < MaxZ - 1; z += step)
            for (float x = MinX + 1; x < MaxX - 1; x += step)
            {
                var p = new Vector2(x + ((float)rng.NextDouble() - .5f) * step, z + ((float)rng.NextDouble() - .5f) * step);
                float acc = (float)rng.NextDouble(), choice = (float)rng.NextDouble(), size = (float)rng.NextDouble(), yaw = (float)rng.NextDouble() * 360;
                // Toda a área verde (Grama e Mata) coberta; o ruído só varia a densidade entre 90% e 100%, sem clareiras.
                float w = Mathf.Max(Alpha(p, 0), Alpha(p, 4)); if (w < 0.35f) continue;
                float cluster = Mathf.PerlinNoise(p.x * 0.11f + 34.6f, p.y * 0.11f + 71.3f);
                float dens = Mathf.Lerp(0.90f, 1.0f, cluster) * Mathf.Clamp01(w * 1.6f);
                if (acc >= dens) continue;
                if (GrassBlocked(p) || (largo != null && RectDist(p, largo.c, largo.w + 0.6f, largo.d + 0.6f) <= 0)) continue;
                float h = TerrainAt(terrain, p); if (h < 0.3f) continue;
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
    // ---------- luzes da noite ----------
    // Mesmo sistema da ilha atual: um VillageNightLights ligado ao relógio CoastalDayNight acende, ao anoitecer, os
    // vidros (emissivo) e a luz pontual de cada luminária. As janelas das casas da v3 recebem a mesma luminária da casa
    // igual na ilha atual, na mesma posição relativa à casa; os lampiões são cópias do "Lampião do percurso 1" ao longo das
    // ruas (um a cada ~16 m, alternando o lado), nos cantos do largo e, como na ilha atual, no cais e no galpão.
    const string OldLights = "Luzes noturnas da vila";
    static void NightLightsV3()
    {
        var oldRoot = SceneRoot(OldLights); var clock = Object.FindAnyObjectByType<CoastalDayNight>(FindObjectsInactive.Include);
        if (!oldRoot || !clock) { Debug.LogWarning("Spec 175: luzes da noite da ilha atual ou relógio ausentes."); return; }
        var parent = new GameObject("Luzes da noite (como na ilha atual)").transform; parent.SetParent(root, false);
        var fixtures = new List<GameObject>();
        GameObject Copy(Transform src, Vector3 pos, Quaternion rot, string name)
        {
            var go = Object.Instantiate(src.gameObject, parent); go.name = name;
            go.transform.SetPositionAndRotation(pos, rot); fixtures.Add(go); return go;
        }
        // Casas: casa da ilha atual com o mesmo prefab -> mesma luminária (pelo código da casa) na mesma posição relativa.
        var v3Houses = root.Find("Lotes").Cast<Transform>().SelectMany(l => l.Cast<Transform>()).Where(c => c.name.StartsWith("Construção")).ToList();
        var oldInstances = SceneManager.GetActiveScene().GetRootGameObjects().Where(g => g.transform != root).SelectMany(g => g.GetComponentsInChildren<Transform>(true))
            .Where(t => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)).ToList();
        int houses = 0;
        foreach (var house in v3Houses)
        {
            string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(house.gameObject);
            var old = oldInstances.FirstOrDefault(t => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject) == path);
            if (!old) continue;
            string code = System.IO.Path.GetFileNameWithoutExtension(path).Split('_')[0];
            var picks = oldRoot.transform.Cast<Transform>().Where(f => f.GetComponentInChildren<Light>(true) && (f.name.StartsWith(code + " ") ||
                (code == "Armazem" && f.name == "Lampião do percurso 2") || (code == "Casa" && f.name.StartsWith("B1 "))))
                .Where(f => Vector3.Distance(f.GetComponentInChildren<Light>(true).transform.position, old.position) < 12f).ToList();
            foreach (var f in picks)
            {
                var pos = house.TransformPoint(old.InverseTransformPoint(f.position));
                var rot = house.rotation * (Quaternion.Inverse(old.rotation) * f.rotation);
                // Spec 187: a luminária da casa antiga só acende quando ela está ativa no lote (a B3 e a A1 ficam desativadas
                // ao lado das casas modulares 185 e 187; antes a luz da B3 ficava acesa e foi apagada à mão na cena).
                Copy(f, pos, rot, f.name + " (v3 — " + house.parent.name + ")").SetActive(house.gameObject.activeSelf); houses++;
            }
        }
        houses += GomesLights176(oldRoot.transform, v3Houses, oldInstances, Copy); // spec 176: janelas da casa modular dos Gomes
        // Cais: lampião do cais na mesma posição relativa ao píer.
        var pierV3 = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("Cais_Modular_171"));
        var pierOld = oldInstances.FirstOrDefault(t => t.name.StartsWith("Cais_Modular_171"));
        var caisLamp = oldRoot.transform.Find("Lampião do cais");
        if (pierV3 && pierOld && caisLamp)
            Copy(caisLamp, pierV3.TransformPoint(pierOld.InverseTransformPoint(caisLamp.position)), pierV3.rotation * Quaternion.Inverse(pierOld.rotation) * caisLamp.rotation, "Lampião do cais (v3)");
        // Ruas e largo.
        var post = oldRoot.transform.Find("Lampião do percurso 1");
        var terrain = root.GetComponentInChildren<Terrain>();
        var placed = fixtures.Select(f => new Vector2(f.transform.position.x, f.transform.position.z) - new Vector2(Origin.x, Origin.z)).ToList();
        int posts = 0;
        bool TryPost(Vector2 p, string name)
        {
            if (placed.Any(q => Vector2.Distance(q, p) < 7f) || InLot(p, 0.4f) || RoadClear(p) < 0.25f) return false;
            float h = TerrainAt(terrain, p); if (h < 1.2f) return false;
            Copy(post, Origin + new Vector3(p.x, h - 0.02f, p.y), Quaternion.identity, name); placed.Add(p); posts++; return true;
        }
        foreach (var r in roads.Where(r => !r.trail))
        {
            float acc = 8f; int side = 1;
            for (int i = 0; i < r.pts.Count - 1; i++)
            {
                var a = r.pts[i]; var b = r.pts[i + 1]; float len = Vector2.Distance(a, b); var dir = (b - a) / Mathf.Max(len, 0.001f); var nrm = new Vector2(-dir.y, dir.x);
                for (float t = acc; t < len; t += 16f)
                {
                    var p = a + dir * t;
                    if (Mathf.Abs(r.ys[i + 1] - r.ys[i]) / Mathf.Max(len, 0.001f) > 0.25f) continue; // sem lampião no meio das escadarias
                    if (!TryPost(p + nrm * side * (r.width / 2 + 0.55f), "Lampião (v3 — " + r.name + ")")) TryPost(p - nrm * side * (r.width / 2 + 0.55f), "Lampião (v3 — " + r.name + ")");
                    side = -side; acc = t + 16f - len;
                }
                if (acc >= len) acc -= len;
            }
        }
        if (largo != null)
            foreach (var k in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) })
                TryPost(largo.c + Vector2.Scale(k, new Vector2(largo.w / 2 + 0.6f, largo.d / 2 + 0.6f)), "Lampião do largo (v3)");

        var vnl = parent.gameObject.AddComponent<VillageNightLights>();
        var srcSo = new SerializedObject(oldRoot.GetComponent<VillageNightLights>());
        var so = new SerializedObject(vnl);
        so.FindProperty("clock").objectReferenceValue = clock;
        var arr = so.FindProperty("fixtures"); arr.arraySize = fixtures.Count;
        var srcArr = srcSo.FindProperty("fixtures");
        for (int i = 0; i < fixtures.Count; i++)
        {
            string baseName = fixtures[i].name.Split(new[] { " (v3" }, System.StringSplitOptions.None)[0];
            if (baseName.StartsWith("Lampião")) baseName = fixtures[i].name.Contains("cais") ? "Lampião do cais" : baseName == "Lampião do percurso 2" ? baseName : "Lampião do percurso 1";
            SerializedProperty tmpl = null;
            for (int k = 0; k < srcArr.arraySize; k++) { var l = srcArr.GetArrayElementAtIndex(k).FindPropertyRelative("source").objectReferenceValue as Light; if (l && l.transform.parent.name == baseName) { tmpl = srcArr.GetArrayElementAtIndex(k); break; } }
            var e = arr.GetArrayElementAtIndex(i);
            var light = fixtures[i].GetComponentInChildren<Light>(true);
            var panes = fixtures[i].GetComponentsInChildren<Renderer>(true).Where(rr => rr.sharedMaterial && rr.sharedMaterial.name == "Village Lantern Glass").ToArray();
            e.FindPropertyRelative("source").objectReferenceValue = light;
            var pa = e.FindPropertyRelative("panes"); pa.arraySize = panes.Length; for (int k = 0; k < panes.Length; k++) pa.GetArrayElementAtIndex(k).objectReferenceValue = panes[k];
            e.FindPropertyRelative("nightIntensity").floatValue = tmpl != null ? tmpl.FindPropertyRelative("nightIntensity").floatValue : 2f;
            e.FindPropertyRelative("nightEmission").colorValue = tmpl != null ? tmpl.FindPropertyRelative("nightEmission").colorValue : new Color(1f, 0.48f, 0.14f);
            e.FindPropertyRelative("delayHours").floatValue = tmpl != null ? tmpl.FindPropertyRelative("delayHours").floatValue : (i * 0.137f) % 0.5f;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        ambienteRep["luzes_noite"] = $"{houses} luminárias de casa/galpão, {posts} lampiões de rua/largo, cais: {(pierV3 && pierOld && caisLamp ? 1 : 0)}";
    }

    [MenuItem("Freyja/Terreno 174/Refazer só as luzes da noite da ilha v3")]
    public static string RedoNightLightsV3()
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Saia de Play Mode.");
        Load(); ResolveLevels();
        root = SceneRoot(RootName).transform; ambienteRep = new JObject();
        var old = root.Find("Luzes da noite (como na ilha atual)"); if (old) Object.DestroyImmediate(old.gameObject);
        NightLightsV3();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return (string)ambienteRep["luzes_noite"];
    }
}
