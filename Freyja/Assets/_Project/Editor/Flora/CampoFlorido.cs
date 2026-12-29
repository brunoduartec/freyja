// Campo florido: replanta grama e flores da ilha a partir do terreno e das construções como estão na cena.
// Rodar de novo sempre que o relevo, um caminho ou uma construção mudar: Freyja/Campo florido/Refazer tudo.
// Modelos: Source/Blender/Flores/flores.py → Art/Environment/Vegetation/Flores.
using System;
using System.Collections.Generic;
using System.Linq;
using Freyja.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CampoFlorido
{
    const string Art = "Assets/_Project/Art/Environment/Vegetation/Flores/", GrassAsset = "Assets/_Project/Data/Terrain174/GramaV3Layout.asset", FlowerAsset = "Assets/_Project/Data/Terrain174/FloresLayout.asset";
    const string GrassName = "Grama v3 (CoastalGrass)", FarolName = "Grama do farol", DunaName = "Capim de duna";
    const int Grama = 0, Areia = 1, Calcada = 2, Terra = 3, Mata = 4, ProbeLayer = 31;
    const float Cell = 8f;
    // A ordem é a dos índices no layout.
    static readonly string[] Species = { "Margarida", "Papoula", "Tremoco_Lilas", "Tremoco_Rosa", "Armeria", "Botao_Ouro", "Hortensia_Azul", "Hortensia_Rosa", "Espiga" };
    static readonly string[] Tufts = { "Capim_Leque", "Capim_Alto", "Capim_Simples" };
    // Nada disto barra o plantio: é vegetação, água ou gente.
    static readonly string[] Soft = { "Matas", "Arbustos", "Flores", "Coqueiros da praia", "Moradores", "Mar (mesmo da ilha atual)", "Fundo do mar (rampa)", "Terreno v3 (heightmap)", "Fumaça das chaminés", "Fogo das casas", "Marcadores", "Waypoints da ilha" };

    // Lugares onde as missões põem peças só durante o jogo (calha do poço, comportas, cais): trechos livres de flor e com capim baixo.
    static readonly (Vector2 a, Vector2 b)[] Work = { (new(411.5f, 12.8f), new(415.7f, 12.8f)), (new(415.7f, 12.8f), new(415.7f, 6.6f)), (new(409.6f, 9.7f), new(409.6f, 9.7f)), (new(424.4f, -15.1f), new(429.6f, -15.1f)), (new(366.5f, -41.3f), new(366.5f, -41.3f)) };
    static float ToWork(Vector2 p) => Work.Min(w => { var d = w.b - w.a; float t = d == Vector2.zero ? 0 : Mathf.Clamp01(Vector2.Dot(p - w.a, d) / d.sqrMagnitude); return (w.a + d * t - p).magnitude; });

    static Transform Island => GameObject.Find("Ilha v3 — teste").transform;
    static Terrain land; static TerrainData data; static Vector3 origin; static float[,,] paint; static GameObject probes;

    [MenuItem("Freyja/Campo florido/Refazer tudo")] static void MenuAll() => Debug.Log(All());
    [MenuItem("Freyja/Campo florido/Gramar encostas de terra")] static void MenuSlopes() => Debug.Log(GreenSlopes());
    [MenuItem("Freyja/Campo florido/Refazer grama")] static void MenuGrass() => Debug.Log(WithProbes(PlantGrass));
    [MenuItem("Freyja/Campo florido/Refazer flores")] static void MenuFlowers() => Debug.Log(WithProbes(PlantFlowers));

    public static string All() => GreenSlopes() + "\n" + WithProbes(() => PlantGrass() + "\n" + PlantFlowers());

    static void Load()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Saia do Play Mode antes de replantar.");
        land = Island.Find("Terreno v3 (heightmap)").GetComponent<Terrain>(); data = land.terrainData; origin = land.transform.position;
        paint = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
    }
    static float Noise(float x, float z, float scale, float seed) => Mathf.PerlinNoise(x * scale + seed, z * scale + seed * 1.7f);
    static float Smooth(float a, float b, float v) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, v));
    static float Height(Vector2 p) => land.SampleHeight(new Vector3(p.x, 0, p.y)) + origin.y;
    static float Steep(Vector2 p) => data.GetSteepness((p.x - origin.x) / data.size.x, (p.y - origin.z) / data.size.z);
    static float Paint(Vector2 p, int layer)
    {
        int n = paint.GetLength(1), m = paint.GetLength(0);
        float x = Mathf.Clamp((p.x - origin.x) / data.size.x * n - .5f, 0, n - 1.001f), z = Mathf.Clamp((p.y - origin.z) / data.size.z * m - .5f, 0, m - 1.001f); int i = (int)x, j = (int)z; x -= i; z -= j;
        return Mathf.Lerp(Mathf.Lerp(paint[j, i, layer], paint[j, i + 1, layer], x), Mathf.Lerp(paint[j + 1, i, layer], paint[j + 1, i + 1, layer], x), z);
    }
    static float Green(Vector2 p) => Paint(p, Grama) + Paint(p, Mata);
    static float Path(Vector2 p) => Paint(p, Calcada) + Paint(p, Terra);

    // ---------- encostas ----------
    // Barranco de terra vira grama; ficam de terra as trilhas (planas) e o paredão que cai no mar.
    public static string GreenSlopes()
    {
        Load(); int w = data.alphamapWidth, h = data.alphamapHeight; float changed = 0;
        for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
        {
            if (paint[j, i, Terra] < .05f) continue;
            var p = new Vector2(origin.x + (i + .5f) / w * data.size.x, origin.z + (j + .5f) / h * data.size.z); if (Height(p) < 2.6f) continue;
            float steep = Steep(p) + (Noise(p.x, p.y, .45f, 7.3f) - .5f) * 16, green = Smooth(21, 28, steep) * (1 - Smooth(44, 60, steep));
            float moved = paint[j, i, Terra] - Mathf.Min(paint[j, i, Terra], 1 - green); if (moved <= 0) continue;
            paint[j, i, Terra] -= moved; paint[j, i, Grama] += moved; changed += moved;
        }
        Undo.RegisterCompleteObjectUndo(data.alphamapTextures, "Gramar encostas"); data.SetAlphamaps(0, 0, paint); EditorUtility.SetDirty(data);
        return $"encostas gramadas={changed * data.size.x / w * data.size.z / h:F0} m²";
    }

    // ---------- obstáculos ----------
    // Cópias invisíveis de tudo que encosta no chão, só durante o plantio: vale o que se vê, com ou sem colisor.
    static string WithProbes(Func<string> work)
    {
        Load(); bool back = Physics.queriesHitBackfaces; probes = new GameObject("Sondas do plantio") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var soft = new HashSet<Transform>(Soft.Select(n => Island.Find(n)).Where(t => t)); int made = 0;
            foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                var f = r.GetComponent<MeshFilter>(); if (!r.enabled || !f || !f.sharedMesh || r.GetComponentInParent<Animator>()) continue;
                var b = r.bounds; if (b.size.x > 60 || b.size.z > 60 || b.max.y < Height(new Vector2(b.center.x, b.center.z)) - 3) continue;
                float ground = new[] { b.center, b.min, b.max, new Vector3(b.min.x, 0, b.max.z), new Vector3(b.max.x, 0, b.min.z) }.Max(c => Height(new Vector2(c.x, c.z))); if (b.min.y > ground + 1.2f) continue;
                bool skip = false; for (var t = r.transform; t && !skip; t = t.parent) skip = soft.Contains(t) || t.name is "Flor do farol" or "Arbusto do farol"; if (skip) continue;
                var g = new GameObject(r.name) { hideFlags = HideFlags.HideAndDontSave, layer = ProbeLayer }; g.transform.SetParent(probes.transform, false);
                g.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); g.transform.localScale = r.transform.lossyScale; g.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; made++;
            }
            Physics.queriesHitBackfaces = true; Physics.SyncTransforms();
            return $"obstáculos={made} " + work();
        }
        finally { Physics.queriesHitBackfaces = back; UnityEngine.Object.DestroyImmediate(probes); }
    }
    static readonly Vector2[] Ring = Enumerable.Range(0, 8).Select(i => new Vector2(Mathf.Cos(i * Mathf.PI / 4), Mathf.Sin(i * Mathf.PI / 4))).ToArray();
    static bool Hit(Vector2 p, float top)
    {
        var at = new Vector3(p.x, Height(p), p.y);
        return Physics.Raycast(at + Vector3.up * top, Vector3.down, top - .02f, 1 << ProbeLayer) || Physics.Raycast(at + Vector3.up * .01f, Vector3.up, top, 1 << ProbeLayer);
    }
    static bool Blocked(Vector2 p, float radius, float top) => Hit(p, top) || Ring.Where((_, i) => i % 2 == 0).Any(d => Hit(p + d * radius, top));
    // No barranco o capim encosta no muro, mas não nasce atrás dele: olhando da descida, nada pode tapar a raiz.
    static bool Crowded(Vector2 p, float steep)
    {
        if (steep <= 45) return Blocked(p, .07f, 1.05f);
        var n = Normal(p); var down = new Vector3(n.x, 0, n.z).normalized; var root = new Vector3(p.x, Height(p) + .12f, p.y);
        return Blocked(p, .03f, 1.05f) || Physics.Raycast(root + down * .8f, -down, .8f, 1 << ProbeLayer);
    }
    static Vector3 Normal(Vector2 p) => data.GetInterpolatedNormal((p.x - origin.x) / data.size.x, (p.y - origin.z) / data.size.z);
    static bool BesideWall(Vector2 p)
    {
        var at = new Vector3(p.x, Height(p) + 1.3f, p.y); return Ring.Count(d => Physics.Raycast(at, new Vector3(d.x, 0, d.y), .95f, 1 << ProbeLayer)) >= 2;
    }

    // ---------- plantio ----------
    sealed class Bed
    {
        readonly Dictionary<(int, int), (List<Matrix4x4>[] v, Bounds b)> cells = new(); readonly Mesh[] meshes; public int Count;
        public Bed(Mesh[] meshes) => this.meshes = meshes;
        public void Add(int mesh, Vector3 at, float yaw, float scale, Quaternion? lean = null)
        {
            var key = (Mathf.FloorToInt(at.x / Cell), Mathf.FloorToInt(at.z / Cell)); if (!cells.TryGetValue(key, out var c)) c = (meshes.Select(_ => new List<Matrix4x4>()).ToArray(), new Bounds(at, Vector3.zero));
            var m = Matrix4x4.TRS(at, (lean ?? Quaternion.identity) * Quaternion.Euler(0, yaw, 0), Vector3.one * scale); for (int i = 0; i < 16; i++) m[i] = Mathf.Round(m[i] * 1000) / 1000;   // milímetro basta e o asset em texto encolhe
            c.v[mesh].Add(m);
            var b = meshes[mesh].bounds; c.b.Encapsulate(new Bounds(at, Vector3.one * 2 * (scale * (b.center.magnitude + b.extents.magnitude) + CoastalGrassLayout.MaxWindBend))); cells[key] = c; Count++;
        }
        public CoastalGrassLayout Save(string path)
        {
            const int max = CoastalGrassLayout.MaxBatchSize; var layout = AssetDatabase.LoadAssetAtPath<CoastalGrassLayout>(path);
            if (!layout) { layout = ScriptableObject.CreateInstance<CoastalGrassLayout>(); AssetDatabase.CreateAsset(layout, path); }
            layout.SetCells(cells.OrderBy(c => c.Key).Select(c => new CoastalGrassLayout.Cell { Bounds = c.Value.b, Batches = c.Value.v.SelectMany((l, k) => Enumerable.Range(0, (l.Count + max - 1) / max).Select(i => new CoastalGrassLayout.Batch { MeshIndex = k, Instances = l.GetRange(i * max, Mathf.Min(max, l.Count - i * max)).ToArray() })).ToArray() }).ToArray());
            EditorUtility.SetDirty(layout); AssetDatabase.SaveAssetIfDirty(layout); return layout;
        }
    }
    static Mesh[] Meshes(string file, IEnumerable<string> names)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(Art + file);
        if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.None; importer.animationType = ModelImporterAnimationType.None; importer.importAnimation = importer.importCameras = importer.importLights = importer.importBlendShapes = false; importer.SaveAndReimport();
        }
        var all = AssetDatabase.LoadAllAssetsAtPath(Art + file).OfType<Mesh>().ToArray(); return names.Select(n => all.Single(m => m.name == n)).ToArray();
    }

    static string PlantGrass()
    {
        var meshes = Meshes("Capim.fbx", Tufts); var bed = new Bed(meshes); var rng = new System.Random(2812); float R() => (float)rng.NextDouble();
        var farol = Island.GetComponentsInChildren<CoastalGrass>(true).FirstOrDefault(g => g.name == FarolName); var taken = new HashSet<Vector2Int>();
        if (farol) foreach (var c in ((CoastalGrassLayout)new SerializedObject(farol).FindProperty("layout").objectReferenceValue).Cells) foreach (var b in c.Batches) foreach (var m in b.Instances) taken.Add(new Vector2Int(Mathf.FloorToInt(m.m03 * 2), Mathf.FloorToInt(m.m23 * 2)));
        const float step = .18f; int blocked = 0;
        for (float z = origin.z + 1; z < origin.z + data.size.z - 1; z += step) for (float x = origin.x + 1; x < origin.x + data.size.x - 1; x += step)
        {
            var p = new Vector2(x + (R() - .5f) * step, z + (R() - .5f) * step); float roll = R(), choice = R(), size = R(), yaw = R() * 360;
            // A beira do caminho rareia e abaixa em vez de acabar numa linha.
            float green = Green(p); if (green < .42f) continue; float edge = Smooth(.4f, .88f, green), cluster = Noise(p.x, p.y, .11f, 34.6f); if (roll > edge * Mathf.Lerp(.86f, 1, cluster)) continue;
            float h = Height(p); if (h < .3f || taken.Contains(new Vector2Int(Mathf.FloorToInt(p.x * 2), Mathf.FloorToInt(p.y * 2)))) continue; float steep = Steep(p); if (Crowded(p, steep)) { blocked++; continue; }
            // Tufos altos juntam-se em moitas; o resto varia pouco.
            int mesh = choice < .22f + cluster * .3f ? 1 : choice < .8f ? 0 : 2; float scale = Mathf.Lerp(.72f, 1.18f, Mathf.Lerp(size, cluster, .45f)) * Mathf.Lerp(.62f, 1, edge); if (ToWork(p) < .45f) scale *= .55f;
            // No barranco, o mesmo pedaço de mapa tem mais chão: mais tufos, inclinados para fora dele.
            var lean = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, Normal(p)), Smooth(22, 55, steep) * Mathf.Lerp(.75f, .4f, Smooth(52, 68, steep)));
            bed.Add(mesh, new Vector3(p.x, h - .008f, p.y), yaw, scale, lean);
            for (int extra = Mathf.FloorToInt(Mathf.Min(4, 1.45f / Mathf.Cos(steep * Mathf.Deg2Rad) - 1.45f) + R()); extra > 0 && steep > 25; extra--)
            {
                var q = p + new Vector2(R() - .5f, R() - .5f) * step; if (Green(q) > .5f && !Crowded(q, steep)) bed.Add(choice < .5f ? 1 : 0, new Vector3(q.x, Height(q) - .008f, q.y), R() * 360, scale, lean);
            }
        }
        var layout = bed.Save(GrassAsset); foreach (var g in Island.GetComponentsInChildren<CoastalGrass>(true)) { if (g.name is GrassName or FarolName or DunaName) Dress(g, meshes, g.name == GrassName ? layout : null); }
        EditorSceneManager.MarkSceneDirty(land.gameObject.scene); return $"tufos={bed.Count} barrados={blocked}";
    }
    static void Dress(CoastalGrass grass, Mesh[] meshes, CoastalGrassLayout layout)
    {
        var so = new SerializedObject(grass); if (layout) so.FindProperty("layout").objectReferenceValue = layout;
        var list = so.FindProperty("tuftMeshes"); list.arraySize = meshes.Length; for (int i = 0; i < meshes.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = meshes[i];
        void Profile(string name, string root, string tip, float width, float height)
        {
            var p = so.FindProperty(name); ColorUtility.TryParseHtmlString(root, out var a); ColorUtility.TryParseHtmlString(tip, out var b);
            p.FindPropertyRelative("root").colorValue = a; p.FindPropertyRelative("tip").colorValue = b; p.FindPropertyRelative("width").floatValue = width; p.FindPropertyRelative("height").floatValue = height;
        }
        Profile("shortGrass", "#44602B", "#9DB651", 1.05f, .86f); Profile("wildGrass", "#3A5727", "#86A344", 1.15f, 1.16f); Profile("coastalGrass", "#56642F", "#AEAC58", 1f, 1f);
        so.FindProperty("lodRangeScale").floatValue = 1.5f; so.ApplyModifiedProperties();
    }

    static string PlantFlowers()
    {
        var full = Meshes("Flores.fbx", Species); var light = Meshes("Flores.fbx", Species.Select(n => n + "_Longe")); var bed = new Bed(full); var rng = new System.Random(1228); float R() => (float)rng.NextDouble();
        var spots = Island.Find("Waypoints da ilha").GetComponentsInChildren<Transform>(true).Where(t => t.childCount == 0).Select(t => new Vector2(t.position.x, t.position.z)).ToArray();
        var doors = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("Entrada")).Select(t => new Vector2(t.position.x, t.position.z)).ToArray();
        bool Near(Vector2[] list, Vector2 p, float d) => list.Any(q => (q - p).sqrMagnitude < d * d); float Around(Vector2 p, float d) => Ring.Max(o => Path(p + o * d));
        var counts = new int[Species.Length]; void Put(int kind, Vector2 p, float scale, float lean)
        {
            var n = data.GetInterpolatedNormal((p.x - origin.x) / data.size.x, (p.y - origin.z) / data.size.z); bed.Add(kind, new Vector3(p.x, Height(p) - .012f, p.y), R() * 360, scale, Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, n), lean)); counts[kind]++;
        }

        // Hortênsias ao pé das paredes e dos muros, longe de portas, passagens e pontos de rotina.
        var bushes = new List<Vector2>();
        for (float z = origin.z + 1; z < origin.z + data.size.z - 1; z += .4f) for (float x = origin.x + 1; x < origin.x + data.size.x - 1; x += .4f)
        {
            var p = new Vector2(x + (R() - .5f) * .3f, z + (R() - .5f) * .3f); if (Green(p) < .6f || Noise(p.x, p.y, .16f, 91.3f) < .4f || Height(p) < 1.6f || Steep(p) > 38 || Around(p, .6f) > .45f) continue;
            if (bushes.Any(q => (q - p).sqrMagnitude < .75f) || Near(doors, p, 1.8f) || Near(spots, p, 1.1f) || ToWork(p) < 1.4f || !BesideWall(p) || Blocked(p, .26f, 1.1f)) continue;
            bushes.Add(p); Put(Noise(p.x, p.y, .06f, 12.9f) < .52f ? 6 : 7, p, Mathf.Lerp(.82f, 1.12f, R()), .25f);
        }

        // Campo: manchas de uma espécie com visitas das vizinhas, mais cheias na beira dos caminhos.
        for (float z = origin.z + 1; z < origin.z + data.size.z - 1; z += .46f) for (float x = origin.x + 1; x < origin.x + data.size.x - 1; x += .46f)
        {
            var p = new Vector2(x + (R() - .5f) * .42f, z + (R() - .5f) * .42f); float roll = R(), guest = R(), size = R(); if (Green(p) < .72f) continue;
            float h = Height(p), steep = Steep(p); if (h < 1.2f || steep > 52) continue; float meadow = Smooth(.47f, .64f, Noise(p.x, p.y, .075f, 52.9f)), border = Smooth(.15f, .6f, Around(p, .9f)) * Smooth(.36f, .6f, Noise(p.x, p.y, .19f, 23.1f));
            if (roll > (meadow * .74f + border * .5f + .012f) * (1 - .6f * Paint(p, Mata))) continue;
            if (Near(spots, p, .45f) || ToWork(p) < .6f || Near(doors, p, .9f) || bushes.Any(q => (q - p).sqrMagnitude < .3f) || Blocked(p, .16f, 1.05f)) continue;
            float[] pull = { .05f, 0, steep > 14 ? .07f : -.02f, steep > 14 ? .05f : -.03f, h < 5.5f ? .16f : -.12f, .02f, -9, -9, -.03f };
            var order = Enumerable.Range(0, Species.Length).OrderByDescending(k => Noise(p.x, p.y, .062f, 11.7f + k * 17.3f) + pull[k]).ToArray(); int kind = order[guest < .86f ? 0 : guest < .96f ? 1 : 2];
            Put(kind, p, Mathf.Lerp(.9f, 1.28f, size), .35f);
        }

        var layout = bed.Save(FlowerAsset); var material = AssetDatabase.LoadAssetAtPath<Material>(Art + "LitFlowers.mat");
        if (!material) { material = new Material(Shader.Find("Freyja/Lit Flowers")) { enableInstancing = true }; AssetDatabase.CreateAsset(material, Art + "LitFlowers.mat"); }
        var home = Island.Find("Flores").gameObject; int old = 0;
        foreach (var t in Island.GetComponentsInChildren<Transform>(true).Where(t => t && (t.parent == home.transform || t.name == "Flor do farol")).ToArray()) { Undo.DestroyObjectImmediate(t.gameObject); old++; }
        if (!home.TryGetComponent(out FlowerField field)) field = Undo.AddComponent<FlowerField>(home);
        field.Configure(Island.Find(GrassName).GetComponent<CoastalGrass>(), layout, material, full, light); EditorUtility.SetDirty(field); EditorSceneManager.MarkSceneDirty(home.scene);
        return $"flores={bed.Count} ({string.Join(", ", Species.Select((n, i) => n + " " + counts[i]))}) antigas retiradas={old}";
    }
}
