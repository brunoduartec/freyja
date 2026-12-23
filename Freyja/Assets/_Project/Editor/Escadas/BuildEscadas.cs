using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Freyja.Environment;
using Freyja.Prototype;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Escadas e muros de pedra da spec 238. Fontes em Source/Blender/Escadas (lances.json, muros.json).
// Todos os menus podem rodar de novo sem duplicar. Nenhum salva a cena.
public static class BuildEscadas
{
    const string Art = "Assets/_Project/Art/Environment/Escadas/";
    const string StonePath = "Assets/_Project/Art/Environment/Mirante/Mirante_Pedra.mat";
    const string Island = "Ilha v3 — teste";
    const string Pilot = "rota_fundos_6";

    static string Repo => Path.GetFullPath(Path.Combine(Application.dataPath, "../.."));
    static JObject Data(string name) => JObject.Parse(File.ReadAllText(Path.Combine(Repo, "Source/Blender/Escadas", name)));

    [MenuItem("Freyja/Escadas/1 · Importar os modelos")]
    public static void Import()
    {
        AssetDatabase.Refresh();
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string guid in AssetDatabase.FindAssets("", new[] { Art.TrimEnd('/') }))
            {
                if (AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) is not ModelImporter model) continue;
                model.importAnimation = false; model.importCameras = false; model.importLights = false;
                model.animationType = ModelImporterAnimationType.None;
                model.importNormals = ModelImporterNormals.Import; model.importTangents = ModelImporterTangents.None;
                model.isReadable = model.assetPath.Contains("/COL_");
                model.SaveAndReimport();
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.Refresh();
    }

    [MenuItem("Freyja/Escadas/2 · Pôr o piloto (rota_fundos 6)")]
    static void PlacePilot() => Debug.Log(Place(Pilot));

    [MenuItem("Freyja/Escadas/3 · Pôr todos os lances")]
    static void PlaceAll() => Debug.Log(Place());

    [MenuItem("Freyja/Escadas/4 · Pôr os muros de arrimo")]
    static void PlaceWalls() => Debug.Log(Walls());

    // ---------- lances ----------
    /// <summary>Põe os lances pedidos (todos, sem argumento), cada um com os patamares de que é dono.</summary>
    public static string Place(params string[] ids)
    {
        Transform island = Root();
        Transform stairs = island.Find("Escadarias") ?? throw new InvalidOperationException("Escadarias ausente.");
        JObject json = Data("lances.json");
        var lances = json["lances"].Where(l => ids.Length == 0 || ids.Contains((string)l["id"])).ToList();
        if (lances.Count == 0) throw new ArgumentException("Nenhum lance com esses ids.");
        var stone = AssetDatabase.LoadAssetAtPath<Material>(StonePath) ?? throw new InvalidOperationException(StonePath);

        foreach (JToken l in lances)
        {
            string id = (string)l["id"], name = (string)l["nome"];
            Vector3 foot = V(l["pe"]), top = V(l["topo"]);
            var pose = new Pose(foot, Quaternion.Euler(0f, (float)l["yaw"], 0f));
            Transform stair = stairs.Find("Escada de pedra " + name) ?? New("Escada de pedra " + name, stairs, pose);
            stair.SetPositionAndRotation(pose.position, pose.rotation);

            Transform steps = Fresh(stair, "Degraus"), walls = Fresh(stair, "Muretas"), landings = Fresh(stair, "Patamares");
            Visual(steps, "Escada_" + id, stone);
            if (HasModel("Mureta_" + id)) Visual(walls, "Mureta_" + id, stone);
            foreach (JToken p in json["patamares"].Where(p => (string)p["lances"][0] == id))
                Visual(landings, "Patamar_" + (string)p["id"], stone);
            Solid(Fresh(stair, "Colisão — rampa"), "COL_Escada_" + id);
            Transform guard = Fresh(stair, "Colisão — muretas");
            if (HasModel("COL_Mureta_" + id)) Solid(guard, "COL_Mureta_" + id);
            // Pontas do lance para Freyja/Portas visíveis.
            Fresh(stair, "Pé").position = foot;
            Fresh(stair, "Topo").position = top;

            Transform old = stairs.Find("Escadaria " + name);
            JToken loose = json["degrau_solto"];
            if (id == (string)loose["lance"]) LooseStep(steps, old, loose, pose.rotation, stone);
            if (old) Retire(old, stair);
        }

        RegisterRamps(island);
        Physics.SyncTransforms();
        int lowered = Lower(island, TerrainTargets(json, lances));
        string grass = Grass(island);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(island.gameObject.scene);
        return $"[Escadas 238] lances={lances.Count} amostras rebaixadas={lowered} {grass}";
    }

    // Na lista de rampas do jogador, a descida correndo segue a inclinação em vez de sair do chão.
    public static void RegisterRamps(Transform island)
    {
        var ramps = island.Find("Escadarias").Cast<Transform>().Where(t => t.name.StartsWith("Escada de pedra ", StringComparison.Ordinal))
            .Append(island.Find("Mirante")).Select(t => t ? t.Find("Colisão — rampa") : null).Where(t => t)
            .Select(t => t.GetComponent<MeshCollider>()).ToArray();
        foreach (var player in UnityEngine.Object.FindObjectsByType<CaisPlayerController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var serialized = new SerializedObject(player);
            SerializedProperty list = serialized.FindProperty("stairRamps");
            var all = Enumerable.Range(0, list.arraySize).Select(i => list.GetArrayElementAtIndex(i).objectReferenceValue as MeshCollider)
                .Where(c => c).Union(ramps).ToArray();
            list.arraySize = all.Length;
            for (int i = 0; i < all.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
            serialized.ApplyModifiedProperties();
        }
    }

    static void LooseStep(Transform parent, Transform old, JToken data, Quaternion lane, Material stone)
    {
        // Os eixos do giro vêm da peça que já estava solta na cena.
        Transform before = old ? old.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Degrau solto") : null;
        Quaternion tilt = before ? before.rotation
            : lane * Quaternion.Euler((float)data["giro_graus"][0], (float)data["giro_graus"][1], 0f);
        Transform step = Visual(parent, (string)data["peca"], stone);
        step.name = "Degrau solto";
        step.SetPositionAndRotation(V(data["solto"]), tilt);
    }

    // O que não é degrau nem meio-fio (pedras soltas, caixa de reparos, pontos de interação) passa para o lance novo.
    static void Retire(Transform old, Transform stair)
    {
        foreach (Transform child in old.Cast<Transform>().ToList())
            if (child.name is not ("Degrau" or "Degrau solto" or "Meio-fio"))
            {
                Debug.Log($"[Escadas 238] mantido: {child.name} → {stair.name}");
                Undo.SetTransformParent(child, stair, "Escadas 238");
            }
        Off(old);
    }

    // ---------- muros ----------
    public static string Walls()
    {
        Transform island = Root();
        Transform group = island.Find("Muros de arrimo") ?? throw new InvalidOperationException("Muros de arrimo ausente.");
        JObject json = Data("muros.json");
        var stone = AssetDatabase.LoadAssetAtPath<Material>(StonePath) ?? throw new InvalidOperationException(StonePath);
        int placed = 0, off = 0;
        foreach (JToken m in json["muros"])
        {
            JToken first = m["trechos"][0]["inicio"];
            var origin = new Vector3((float)first[0], (float)m["plato"], (float)first[1]);
            foreach (JToken t in m["trechos"])
            {
                string model = $"Muro_{m["id"]}_{t["id"]}", name = $"Muro de pedra {m["id"]} {t["id"]}";
                Transform before = group.Find(name);
                if (before) Undo.DestroyObjectImmediate(before.gameObject);
                Transform wall = Visual(group, model, stone);
                wall.name = name;
                wall.SetPositionAndRotation(origin, Quaternion.identity);
                wall.gameObject.layer = 8;
                wall.gameObject.AddComponent<MeshCollider>().sharedMesh = MeshOf("COL_" + model);
                placed++;
            }
            foreach (Transform t in group)
                if (t.name == (string)m["cena"] && t.gameObject.activeSelf) { Off(t); off++; }
        }

        Physics.SyncTransforms();
        // Os dois dentes de terra à frente da horta_norte.
        var teeth = new[] { Rect.MinMaxRect(382.39f, 36.95f, 382.9f, 37.45f), Rect.MinMaxRect(396.84f, 36.95f, 397.7f, 37.45f) };   // até a amostra logo atrás da face do muro
        int lowered = Lower(island, teeth.Select(r => (r, (Func<Vector2, float>)(p => r.Contains(p) ? 21f : float.MaxValue))).ToList());
        string grass = Grass(island);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(island.gameObject.scene);
        return $"[Escadas 238] trechos={placed} Wall_2m desligados={off} amostras rebaixadas={lowered} {grass}";
    }

    // ---------- terreno ----------
    // Mesmas regras de Source/Blender/Escadas/terreno.py, que o gerador usou para desenhar a base das peças.
    static List<(Rect, Func<Vector2, float>)> TerrainTargets(JObject json, List<JToken> lances)
    {
        var targets = new List<(Rect, Func<Vector2, float>)>();
        JToken cut = json["rebaixo"];
        float under = (float)cut["escada"], over = (float)cut["sobra_topo"], topGap = (float)cut["folga_topo"];
        float landing = (float)cut["patamar"], margin = (float)cut["margem_patamar"];
        foreach (JToken l in lances)
        {
            Vector3 foot = V(l["pe"]), top = V(l["topo"]);
            var a = new Vector2(foot.x, foot.z); var b = new Vector2(top.x, top.z);
            float length = Vector2.Distance(a, b), half = (float)l["largura"] / 2f + (float)l["mureta"];
            Vector2 up = (b - a) / length, right = new Vector2(up.y, -up.x);
            targets.Add((Bounds2(new[] { a, b }, half + over), p =>
            {
                float s = Vector2.Dot(p - a, up);
                if (Mathf.Abs(Vector2.Dot(p - a, right)) > half || s < 0f || s > length + over) return float.MaxValue;
                return s <= length ? Mathf.Lerp(foot.y, top.y, s / length) - under : top.y - topGap;
            }));
            // Topo sem patamar: o chão em volta da última pedra não passa dela, e volta à altura de antes logo adiante.
            if (l["soleira"] != null)
            {
                JToken sill = cut["soleira"];
                float front = (float)sill["frente"], side = (float)sill["lado"], end = (float)sill["fim"], gap = (float)sill["folga"], rise = (float)sill["subida"];
                targets.Add((Bounds2(new[] { b }, half + front + side + end), p =>
                {
                    float s = Vector2.Dot(p - a, up);
                    float outside = Mathf.Max(0f, s - length - front, Mathf.Abs(Vector2.Dot(p - a, right)) - half - side);
                    return s <= length || outside > end ? float.MaxValue : top.y - gap + rise * outside;
                }));
            }
            foreach (JToken p in json["patamares"].Where(p => (string)p["lances"][0] == (string)l["id"]))
            {
                Vector2[] Points(JToken list) => list.Select(q => new Vector2((float)q[0], (float)q[1])).ToArray();
                // "rebaixo" troca a margem onde ela cortaria a passagem ao lado do patamar.
                Vector2[] outline = p["rebaixo"] is JToken own ? Points(own) : Grow(Points(p["contorno"]), margin);
                float y = (float)p["y"] - landing;
                targets.Add((Bounds2(outline, 0f), q => Inside(q, outline) ? y : float.MaxValue));
            }
        }
        return targets;
    }

    // Só desce, e só nas amostras que os alvos cobrem. Copia o asset antes da primeira mudança.
    static int Lower(Transform island, List<(Rect area, Func<Vector2, float> height)> targets)
    {
        var terrain = island.Find("Terreno v3 (heightmap)").GetComponent<Terrain>();
        TerrainData data = terrain.terrainData;
        Vector3 origin = terrain.transform.position, size = data.size;
        int n = data.heightmapResolution;
        float[,] heights = data.GetHeights(0, 0, n, n);
        float step = size.y / 32766f;           // o heightmap é de 16 bits
        int changed = 0;
        foreach (var (area, height) in targets)
        {
            int X(float x) => Mathf.Clamp(Mathf.RoundToInt((x - origin.x) / size.x * (n - 1)), 0, n - 1);
            int Z(float z) => Mathf.Clamp(Mathf.RoundToInt((z - origin.z) / size.z * (n - 1)), 0, n - 1);
            for (int j = Z(area.yMin); j <= Z(area.yMax); j++)
                for (int i = X(area.xMin); i <= X(area.xMax); i++)
                {
                    var p = new Vector2(origin.x + i * size.x / (n - 1), origin.z + j * size.z / (n - 1));
                    float limit = height(p);
                    if (limit == float.MaxValue || heights[j, i] * size.y + origin.y <= limit + 2f * step) continue;
                    heights[j, i] = (limit - origin.y) / size.y;
                    changed++;
                }
        }
        if (changed == 0) return 0;
        Backup(data);
        Undo.RegisterCompleteObjectUndo(data, "Terreno sob a pedra");
        data.SetHeights(0, 0, heights);
        EditorUtility.SetDirty(data);
        return changed;
    }

    static void Backup(UnityEngine.Object asset)
    {
        AssetDatabase.SaveAssetIfDirty(asset);
        string source = AssetDatabase.GetAssetPath(asset), folder = Path.Combine(Repo, ".utmp/238");
        Directory.CreateDirectory(folder);
        string copy = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(source)}-{DateTime.Now:MMdd-HHmmss-fff}.asset");
        File.Copy(source, copy);
        Debug.Log($"[Escadas 238] cópia de {source} em {copy}");
    }

    // ---------- grama ----------
    // Reassenta o tufo que perdeu o chão e tira o que ficou debaixo de pedra. As células não mudam de número.
    static string Grass(Transform island)
    {
        var terrain = island.Find("Terreno v3 (heightmap)").GetComponent<Terrain>();
        var probes = StoneRenderers(island).Select(r => r.gameObject.AddComponent<MeshCollider>()).ToList();
        try
        {
            foreach (MeshCollider c in probes) c.sharedMesh = c.GetComponent<MeshFilter>().sharedMesh;
            Physics.SyncTransforms();
            var areas = probes.Select(c => { Bounds b = c.bounds; b.Expand(new Vector3(3f, 0f, 3f)); return b; }).ToList();

            bool Covered(Vector3 root)
            {
                foreach (MeshCollider c in probes)
                {
                    Bounds b = c.bounds;
                    if (root.x < b.min.x - .1f || root.x > b.max.x + .1f || root.z < b.min.z - .1f || root.z > b.max.z + .1f) continue;
                    foreach (Vector3 d in new[] { Vector3.zero, new Vector3(.06f, 0, 0), new Vector3(-.06f, 0, 0), new Vector3(0, 0, .06f), new Vector3(0, 0, -.06f) })
                        if (c.Raycast(new Ray(new Vector3(root.x + d.x, b.max.y + 1f, root.z + d.z), Vector3.down), out RaycastHit hit, b.size.y + 2f)
                            && hit.point.y > root.y - .03f) return true;
                }
                return false;
            }
            // Devolve a altura corrigida, ou null se o tufo deve sair.
            Vector3? Fit(Vector3 root)
            {
                if (areas.Any(a => root.x > a.min.x && root.x < a.max.x && root.z > a.min.z && root.z < a.max.z))
                {
                    float ground = terrain.SampleHeight(root) + terrain.transform.position.y;
                    if (root.y - ground > .03f && root.y - ground < 4f) root.y = ground + .003f;
                }
                return Covered(root) ? null : root;
            }

            int removed = 0, moved = 0;
            var done = new HashSet<UnityEngine.Object>();
            foreach (CoastalGrass grass in island.GetComponentsInChildren<CoastalGrass>(true))
            {
                var serialized = new SerializedObject(grass);
                foreach (string field in new[] { "layout", "authoredLayout" })
                {
                    if (serialized.FindProperty(field)?.objectReferenceValue is not CoastalGrassLayout layout || !done.Add(layout)) continue;
                    int gone = 0, shifted = 0;
                    var cells = layout.Cells.Select(cell => new CoastalGrassLayout.Cell
                    {
                        Bounds = cell.Bounds,
                        Batches = cell.Batches.Select(batch =>
                        {
                            var kept = new List<Matrix4x4>();
                            foreach (Matrix4x4 matrix in batch.Instances)
                            {
                                Vector3 root = matrix.GetColumn(3);
                                Vector3? fit = Fit(root);
                                if (fit == null) { gone++; continue; }
                                Matrix4x4 copy = matrix;
                                if (fit.Value.y != root.y) { copy.m13 = fit.Value.y; shifted++; }
                                kept.Add(copy);
                            }
                            return new CoastalGrassLayout.Batch { MeshIndex = batch.MeshIndex, Instances = kept.ToArray() };
                        }).Where(batch => batch.Instances.Length > 0).ToArray()
                    }).ToArray();
                    if (gone + shifted == 0) continue;
                    Backup(layout);
                    layout.SetCells(cells);
                    EditorUtility.SetDirty(layout);
                    removed += gone; moved += shifted;
                }

                // Tufos extras do GrassDensityLayout, quando a grama tiver um.
                var density = serialized.FindProperty("densityLayout")?.objectReferenceValue;
                if (!density || !done.Add(density)) continue;
                var extra = new SerializedObject(density);
                int cut = 0, raised = 0;
                foreach (string list in new[] { "regions", "groundCoverage" })
                {
                    SerializedProperty regions = extra.FindProperty(list);
                    for (int i = 0; i < regions.arraySize; i++)
                    {
                        SerializedProperty tufts = regions.GetArrayElementAtIndex(i).FindPropertyRelative("Tufts");
                        for (int k = tufts.arraySize - 1; k >= 0; k--)
                        {
                            SerializedProperty at = tufts.GetArrayElementAtIndex(k).FindPropertyRelative("Root");
                            Vector3? fit = Fit(at.vector3Value);
                            if (fit == null) { tufts.DeleteArrayElementAtIndex(k); cut++; }
                            else if (fit.Value.y != at.vector3Value.y) { at.vector3Value = fit.Value; raised++; }
                        }
                    }
                }
                if (cut + raised == 0) continue;
                Backup(density);
                extra.ApplyModifiedPropertiesWithoutUndo();
                removed += cut; moved += raised;
            }
            return $"tufos retirados={removed} reassentados={moved}";
        }
        finally
        {
            foreach (MeshCollider c in probes) UnityEngine.Object.DestroyImmediate(c);
        }
    }

    static IEnumerable<MeshRenderer> StoneRenderers(Transform island) =>
        island.Find("Escadarias").Cast<Transform>().Where(t => t.name.StartsWith("Escada de pedra ", StringComparison.Ordinal))
            .Concat(island.Find("Muros de arrimo").Cast<Transform>().Where(t => t.name.StartsWith("Muro de pedra ", StringComparison.Ordinal)))
            .SelectMany(t => t.GetComponentsInChildren<MeshRenderer>());

    // ---------- peças ----------
    static Transform Root()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Saia do Play Mode.");
        return EditorSceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == Island)?.transform
            ?? throw new InvalidOperationException("Abra a Ilha_Principal.");
    }

    static Transform New(string name, Transform parent, Pose pose)
    {
        var g = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(g, "Escadas 238");
        g.transform.SetParent(parent, false);
        g.transform.SetPositionAndRotation(pose.position, pose.rotation);
        return g.transform;
    }

    // Só os grupos gerados são refeitos: o que foi herdado do lance antigo continua no objeto.
    static Transform Fresh(Transform stair, string name)
    {
        Transform old = stair.Find(name);
        if (old) Undo.DestroyObjectImmediate(old.gameObject);
        return New(name, stair, new Pose(stair.position, stair.rotation));
    }

    // Patamar e mureta usam o referencial do lance, o mesmo do grupo pai.
    static Transform Visual(Transform parent, string model, Material stone)
    {
        var g = new GameObject(model.Replace('_', ' '));
        Undo.RegisterCreatedObjectUndo(g, "Escadas 238");
        g.transform.SetParent(parent, false);
        g.AddComponent<MeshFilter>().sharedMesh = MeshOf(model);
        g.AddComponent<MeshRenderer>().sharedMaterial = stone;
        return g.transform;
    }

    static void Solid(Transform on, string model) => on.gameObject.AddComponent<MeshCollider>().sharedMesh = MeshOf(model);

    static void Off(Transform t)
    {
        if (!t.gameObject.activeSelf) return;
        Undo.RecordObject(t.gameObject, "Desligar provisório");
        t.gameObject.SetActive(false);
    }

    static bool HasModel(string model) => File.Exists(Art + model + ".fbx");

    static Mesh MeshOf(string model) =>
        AssetDatabase.LoadAllAssetsAtPath(Art + model + ".fbx").OfType<Mesh>().FirstOrDefault()
        ?? throw new InvalidOperationException($"Malha {model} ausente em {Art}.");

    static Vector3 V(JToken v) => new Vector3((float)v[0], (float)v[1], (float)v[2]);

    static Rect Bounds2(Vector2[] points, float margin) => Rect.MinMaxRect(
        points.Min(p => p.x) - margin, points.Min(p => p.y) - margin, points.Max(p => p.x) + margin, points.Max(p => p.y) + margin);

    // Contorno convexo anti-horário afastado para fora (terreno.py, alarga).
    static Vector2[] Grow(Vector2[] points, float margin)
    {
        int n = points.Length;
        Vector2 Normal(int i) { Vector2 d = (points[(i + 1) % n] - points[i]).normalized; return new Vector2(d.y, -d.x); }
        return points.Select((p, i) =>
        {
            Vector2 a = Normal((i + n - 1) % n), b = Normal(i);
            return p + (a + b) * margin / (1f + Vector2.Dot(a, b));
        }).ToArray();
    }

    static bool Inside(Vector2 p, Vector2[] outline)
    {
        bool left = true, right = true;
        for (int i = 0; i < outline.Length; i++)
        {
            Vector2 a = outline[i], d = outline[(i + 1) % outline.Length] - a;
            float cross = d.x * (p.y - a.y) - d.y * (p.x - a.x);
            left &= cross >= 0f; right &= cross <= 0f;
        }
        return left || right;
    }
}
