using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Freyja.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class IslandWaypointSetup
{
    private const string ScenePath = "Assets/_Project/Scenes/Ilha_Principal.unity";
    private const string DataPath = "Assets/_Project/Data/NavegacaoV3.asset";
    private const string V3RootName = "Ilha v3 — teste";
    private const string NetworkName = "Waypoints da ilha";
    private const int Walkable = 1;

    [MenuItem("Freyja/Navegação/Gerar waypoints da ilha")]
    private static void GenerateFromMenu() => Generate();

    // Só o piso térreo e a entrada dos locais de trabalho aceitam rotas.
    // Móveis, paredes, andares superiores e lotes sem rotina continuam bloqueados.
    private static bool IsWorkplaceFloor(Collider collider)
    {
        if (!(collider.name.StartsWith("piso_", StringComparison.Ordinal) ||
              collider.name == "Assoalho" || collider.name == "Rampa da entrada" ||
              collider.name.StartsWith("soleira_", StringComparison.Ordinal))) return false;
        var building = collider.GetComponentInParent<BuildingReveal>();
        if (!building || collider.bounds.min.y > building.transform.position.y + 0.2f) return false;
        return building.name is "Construção — Salao_178" or "Construção — Venda_177" or
            "Construção — Armazem_Modular_172" or "Construção — Oficina_Nina_220" or
            "Construção — Casa_Batista_189" or "Construção — Casa_Seixas_193" or
            "Construção — Casa_Costa_190" or "Construção — Padaria_181" or
            "Construção — Casa_Neves_187" or "Construção — Casa_Faria_185";
    }

    [MenuItem("Freyja/Navegação/Refazer só a malha")]
    private static void BakeFromMenu() => BakeNavMesh();

    // Refaz só a malha de navegação (NavegacaoV3). Não gera waypoints nem apaga grupos.
    public static NavMeshData BakeNavMesh()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlaying)
            throw new InvalidOperationException("Abra a cena principal em Edit Mode.");

        var rootObject = GameObject.Find(V3RootName);
        if (rootObject == null)
            throw new InvalidOperationException($"Raiz {V3RootName} ausente.");

        var root = rootObject.transform;
        var terrain = root.Find("Terreno v3 (heightmap)")?.GetComponent<Terrain>();
        var lots = root.Find("Lotes");
        if (terrain == null || lots == null)
            throw new InvalidOperationException("Terreno ou lotes da v3 ausentes.");

        var sources = new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(root, -1, NavMeshCollectGeometry.PhysicsColliders, 0,
            new List<NavMeshBuildMarkup>(), sources);
        sources.RemoveAll(source => source.component is Collider collider && collider.isTrigger);

        int notWalkable = NavMesh.GetAreaFromName("Not Walkable");
        for (int i = 0; i < sources.Count; i++)
        {
            if (!(sources[i].component is Collider collider))
                continue;

            var top = collider.transform;
            while (top.parent != null && top.parent != lots)
                top = top.parent;
            if (top.parent == lots && !IsWorkplaceFloor(collider))
            {
                var source = sources[i];
                source.area = notWalkable;
                sources[i] = source;
            }
        }

        // O terreno continua até y=0 sob a água. Este volume corta apenas a faixa submersa.
        sources.Add(new NavMeshBuildSource
        {
            shape = NavMeshBuildSourceShape.ModifierBox,
            area = notWalkable,
            size = new Vector3(180f, 16f, 220f),
            transform = Matrix4x4.TRS(new Vector3(400f, -8f, 22f), Quaternion.identity, Vector3.one)
        });

        var settings = NavMesh.GetSettingsByIndex(0);
        settings.agentRadius = 0.25f;
        settings.agentHeight = 1.65f;
        settings.agentClimb = 0.4f;
        settings.agentSlope = 46f;
        settings.overrideVoxelSize = true;
        settings.voxelSize = 0.09f;
        settings.minRegionArea = 1f;

        var bounds = terrain.GetComponent<TerrainCollider>().bounds;
        bounds.Expand(new Vector3(10f, 4f, 10f));
        var data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        if (data == null)
            throw new InvalidOperationException("A malha de navegação v3 não foi gerada.");

        var previous = AssetDatabase.LoadAssetAtPath<NavMeshData>(DataPath);
        if (previous == null)
        {
            data.name = "NavegacaoV3";
            AssetDatabase.CreateAsset(data, DataPath);
        }
        else
        {
            data.name = "NavegacaoV3";
            EditorUtility.CopySerialized(data, previous);
            previous.name = "NavegacaoV3";
            UnityEngine.Object.DestroyImmediate(data);
            data = previous;
        }

        var networkRoot = root.Find(NetworkName);
        if (networkRoot == null)
        {
            networkRoot = new GameObject(NetworkName).transform;
            networkRoot.SetParent(root, false);
        }

        var network = networkRoot.GetComponent<IslandWaypointNetwork>();
        if (network == null)
            network = networkRoot.gameObject.AddComponent<IslandWaypointNetwork>();
        bool networkWasEnabled = network.enabled;
        network.enabled = false;
        var properties = new SerializedObject(network);
        properties.FindProperty("navigation").objectReferenceValue = data;
        properties.ApplyModifiedPropertiesWithoutUndo();
        network.enabled = networkWasEnabled;

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        return data;
    }

    public static string Generate()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlaying)
            throw new InvalidOperationException("Abra a cena principal em Edit Mode.");

        var rootObject = GameObject.Find(V3RootName);
        if (rootObject == null)
            throw new InvalidOperationException($"Raiz {V3RootName} ausente.");

        var root = rootObject.transform;
        var terrain = root.Find("Terreno v3 (heightmap)")?.GetComponent<Terrain>();
        var lots = root.Find("Lotes");
        if (terrain == null || lots == null)
            throw new InvalidOperationException("Terreno ou lotes da v3 ausentes.");

        var repositoryRoot = Directory.GetParent(Application.dataPath).Parent.FullName;
        var layoutPath = Path.Combine(repositoryRoot, "specs/174-terreno-ilha-v3/layout.json");
        if (!File.Exists(layoutPath))
            throw new FileNotFoundException("layout.json da ilha v3 ausente.", layoutPath);
        var layoutJson = File.ReadAllText(layoutPath);
        var layout = JsonUtility.FromJson<IslandLayout>(layoutJson);

        var data = BakeNavMesh();
        var networkRoot = root.Find(NetworkName);
        var network = networkRoot.GetComponent<IslandWaypointNetwork>();
        bool networkWasEnabled = network.enabled;
        network.enabled = false;

        var otherNetworks = UnityEngine.Object.FindObjectsByType<IslandWaypointNetwork>(FindObjectsSortMode.None)
            .Where(item => item != network && item.enabled).ToArray();
        foreach (var item in otherNetworks)
            item.enabled = false;

        var instance = NavMesh.AddNavMeshData(data);
        string report;
        try
        {
            report = GenerateWaypoints(root, lots, terrain, layout, layoutJson, networkRoot, data);
        }
        finally
        {
            instance.Remove();
            foreach (var item in otherNetworks)
                item.enabled = true;
            network.enabled = networkWasEnabled;
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = networkRoot.gameObject;
        Debug.Log(report, networkRoot);
        return report;
    }

    private static string GenerateWaypoints(Transform root, Transform lots, Terrain terrain, IslandLayout layout,
        string layoutJson, Transform networkRoot, NavMeshData data)
    {
        var destinations = Group(networkRoot, "Destinos principais");
        var entrances = Group(networkRoot, "Acessos");
        var distribution = Group(networkRoot, "Distribuição pelo terreno");
        var isolated = Group(networkRoot, "Áreas isoladas");
        Clear(destinations);
        Clear(entrances);
        Clear(distribution);
        Clear(isolated);

        Vector3 center = Vector3.zero;
        AddPoint("Largo", Other(layout, "Largo"), 3f, destinations, isolated);
        center = FindPoint(networkRoot, "Largo");
        AddPoint("Praia", LastPathPoint(layoutJson, "largo_praia"), 4f, destinations, isolated);
        AddPoint("Saída do cais", FirstPathPoint(layoutJson, "cais_largo"), 5f, destinations, isolated);
        var pier = root.Find("Cais_Modular_171");
        if (pier != null && NavMesh.SamplePosition(pier.position, out var pierHit, 2f, Walkable))
        {
            var pierPath = new NavMeshPath();
            bool pierConnected = NavMesh.CalculatePath(center, pierHit.position, Walkable, pierPath) &&
                                 pierPath.status == NavMeshPathStatus.PathComplete;
            CreatePoint("Cais", pierHit.position, pierConnected ? destinations : isolated);
        }
        AddPoint("Igreja", Lot(layout, "Igreja"), 4f, destinations, isolated);
        AddPoint("Horta", Other(layout, "Horta"), 4f, destinations, isolated);
        AddPoint("Ruína", Lot(layout, "Ruína (entrada da mina)"), 5f, destinations, isolated);
        AddPoint("Mirante", Other(layout, "Mirante"), 4f, destinations, isolated);
        AddPoint("Ilhota", Other(layout, "Ilhota"), 5f, destinations, isolated);

        var entrancesByName = new Dictionary<string, Vector3>();
        var missingEntrances = new List<string>();
        foreach (var lot in layout.lotes.Where(item => item.tipo == "casa"))
        {
            var building = lots.Find(lot.nome);
            if (building == null)
                continue;
            var door = FindFrontDoor(building);
            if (door == null)
                continue;

            var outward = Vector3.ProjectOnPlane(door.position - building.position, Vector3.up);
            if (outward.sqrMagnitude < 0.01f)
                outward = Vector3.forward;
            outward.Normalize();
            var approach = door.position + outward * 1.3f;
            if (!NavMesh.SamplePosition(approach, out var accessHit, 5f, Walkable))
            {
                missingEntrances.Add(lot.nome);
                continue;
            }
            var connection = new NavMeshPath();
            bool connected = NavMesh.CalculatePath(center, accessHit.position, Walkable, connection) &&
                             connection.status == NavMeshPathStatus.PathComplete;
            entrancesByName[lot.nome] = accessHit.position;
            CreatePoint(lot.nome, accessHit.position, connected ? entrances : isolated);
        }

        for (int x = -75; x <= 75; x += 5)
        for (int z = -70; z <= 110; z += 5)
        {
            var point = SurfacePoint(root, terrain, x, z);
            if (point.y < 0.5f)
                continue;
            if (NavMesh.SamplePosition(point, out var hit, 0.8f, Walkable))
                CreatePoint($"Terreno {x}, {z}", hit.position, distribution);
        }

        var paths = new List<PathResult>();
        foreach (var entrance in entrancesByName)
        {
            foreach (string destination in new[] { "Largo", "Praia", "Cais" })
                paths.Add(Measure(entrance.Key, entrance.Value, destination,
                    FindPoint(networkRoot, destination), terrain));
        }

        paths.Add(Measure("Cais", FindPoint(networkRoot, "Cais"), "Largo",
            FindPoint(networkRoot, "Largo"), terrain));
        paths.Add(Measure("Saída do cais", FindPoint(networkRoot, "Saída do cais"), "Largo",
            FindPoint(networkRoot, "Largo"), terrain));
        paths.Add(Measure("Ilhota", FindPoint(networkRoot, "Ilhota"), "Largo",
            FindPoint(networkRoot, "Largo"), terrain));
        paths.Add(Measure("Mirante", FindPoint(networkRoot, "Mirante"), "Largo",
            FindPoint(networkRoot, "Largo"), terrain));

        var triangulation = NavMesh.CalculateTriangulation();
        var report = new GenerationReport
        {
            project = Application.dataPath,
            scene = SceneManager.GetActiveScene().path,
            source = "Ilha v3 — teste",
            layout = "specs/174-terreno-ilha-v3/layout.json",
            originX = root.position.x,
            vertices = triangulation.vertices.Length,
            triangles = triangulation.indices.Length / 3,
            destinations = destinations.childCount,
            entrances = entrances.childCount,
            distributionPoints = distribution.childCount,
            isolatedPoints = isolated.childCount,
            missingEntrances = missingEntrances.ToArray(),
            paths = paths.ToArray()
        };
        var repositoryRoot = Directory.GetParent(Application.dataPath).Parent.FullName;
        var folder = Path.Combine(repositoryRoot, "specs/200-navegacao-v3/evidencias");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "caminhos.json"), JsonUtility.ToJson(report, true));
        return $"Navegação v3: {report.vertices} vértices, {report.triangles} triângulos, " +
               $"{report.destinations} destinos, {report.entrances} acessos, " +
               $"{report.distributionPoints} pontos e {report.isolatedPoints} isolados. " +
               $"Rede antiga preservada; asset: {DataPath}.";

        void AddPoint(string name, Vector2 layoutPoint, float radius, Transform group, Transform isolatedGroup)
        {
            var origin = SurfacePoint(root, terrain, layoutPoint.x, layoutPoint.y);
            if (!NavMesh.SamplePosition(origin, out var hit, radius, Walkable))
                return;
            var path = new NavMeshPath();
            bool connected = name == "Largo" ||
                             (center != Vector3.zero && NavMesh.CalculatePath(center, hit.position, Walkable, path) &&
                              path.status == NavMeshPathStatus.PathComplete);
            CreatePoint(name, hit.position, connected ? group : isolatedGroup);
        }
    }

    private static PathResult Measure(string fromName, Vector3 from, string toName, Vector3 to, Terrain terrain)
    {
        var result = new PathResult { from = fromName, to = toName, start = from, end = to };
        if (from == Vector3.zero || to == Vector3.zero ||
            !NavMesh.SamplePosition(from, out var start, 2f, Walkable) ||
            !NavMesh.SamplePosition(to, out var end, 2f, Walkable))
        {
            result.status = "endpoint-not-sampled";
            return result;
        }

        var path = new NavMeshPath();
        NavMesh.CalculatePath(start.position, end.position, Walkable, path);
        result.start = start.position;
        result.end = end.position;
        result.status = path.status.ToString();
        result.corners = path.corners;
        for (int i = 1; i < path.corners.Length; i++)
            result.length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
        result.secondsAtWalkSpeed = result.length / 1.6f;
        result.minimumY = path.corners.Length == 0 ? 0f : path.corners.Min(point => point.y);
        result.waterCrossing = path.corners.Any(point => point.y <= 0.05f);
        return result;
    }

    private static Transform FindFrontDoor(Transform building)
    {
        var candidates = building.GetComponentsInChildren<Transform>(true)
            .Where(item => item.name.IndexOf("Porta", StringComparison.Ordinal) >= 0 &&
                           item.name.IndexOf("parede", StringComparison.OrdinalIgnoreCase) < 0 &&
                           item.name.IndexOf("folha", StringComparison.OrdinalIgnoreCase) < 0 &&
                           item.name.IndexOf("rampa", StringComparison.OrdinalIgnoreCase) < 0 &&
                           item.name.IndexOf("quintal", StringComparison.OrdinalIgnoreCase) < 0 &&
                           item.name.IndexOf("horta", StringComparison.OrdinalIgnoreCase) < 0 &&
                           item.name.IndexOf("varanda", StringComparison.OrdinalIgnoreCase) < 0)
            .ToArray();
        var marker = candidates.OrderBy(item => item.name.Contains("_Porta") || item.name == "Porta" ? 0 : 1)
            .ThenBy(item => Vector3.Distance(item.position, building.position)).FirstOrDefault();
        if (marker != null)
            return marker;
        return building.GetComponentsInChildren<Transform>(true)
            .Where(item => item.name.IndexOf("folha_porta", StringComparison.OrdinalIgnoreCase) >= 0)
            .OrderBy(item => Vector3.Distance(item.position, building.position)).FirstOrDefault();
    }

    private static Vector3 SurfacePoint(Transform root, Terrain terrain, float x, float z)
    {
        var point = root.TransformPoint(new Vector3(x, 0f, z));
        point.y = terrain.SampleHeight(point) + terrain.transform.position.y;
        return point;
    }

    private static Transform Group(Transform parent, string name)
    {
        var group = parent.Find(name);
        if (group == null)
        {
            group = new GameObject(name).transform;
            group.SetParent(parent, false);
        }
        return group;
    }

    private static void Clear(Transform group)
    {
        for (int i = group.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(group.GetChild(i).gameObject);
    }

    private static void CreatePoint(string name, Vector3 position, Transform parent)
    {
        var marker = new GameObject(name).transform;
        marker.SetParent(parent, true);
        marker.position = position;
    }

    private static Vector3 FindPoint(Transform root, string name)
    {
        foreach (Transform group in root)
        {
            var point = group.Find(name);
            if (point != null)
                return point.position;
        }
        return Vector3.zero;
    }

    private static Vector2 Other(IslandLayout layout, string name)
    {
        var item = layout.outros.FirstOrDefault(candidate => candidate.nome == name);
        if (item == null)
            throw new InvalidOperationException($"Local {name} ausente em layout.json.");
        return new Vector2(item.x, item.z);
    }

    private static Vector2 Lot(IslandLayout layout, string name)
    {
        var item = layout.lotes.FirstOrDefault(candidate => candidate.nome == name);
        if (item == null)
            throw new InvalidOperationException($"Lote {name} ausente em layout.json.");
        return new Vector2(item.x, item.z);
    }

    private static Vector2 FirstPathPoint(string json, string name) => PathPoint(json, name, false);
    private static Vector2 LastPathPoint(string json, string name) => PathPoint(json, name, true);

    private static Vector2 PathPoint(string json, string name, bool last)
    {
        int keyIndex = json.IndexOf("\"" + name + "\"", StringComparison.Ordinal);
        int start = keyIndex < 0 ? -1 : json.IndexOf('[', keyIndex);
        if (start < 0)
            throw new InvalidOperationException($"Caminho {name} ausente em layout.json.");
        int depth = 0;
        int end = start;
        for (; end < json.Length; end++)
        {
            if (json[end] == '[') depth++;
            else if (json[end] == ']' && --depth == 0) break;
        }
        var points = Regex.Matches(json.Substring(start, end - start + 1),
            "\\[\\s*(-?[0-9.]+)\\s*,\\s*(-?[0-9.]+)\\s*\\]");
        if (points.Count == 0)
            throw new InvalidOperationException($"Caminho {name} ausente em layout.json.");
        var point = points[last ? points.Count - 1 : 0];
        return new Vector2(float.Parse(point.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture),
            float.Parse(point.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Serializable] private sealed class IslandLayout { public LayoutLot[] lotes; public LayoutOther[] outros; }
    [Serializable] private sealed class LayoutLot { public string nome; public string tipo; public float x; public float z; }
    [Serializable] private sealed class LayoutOther { public string nome; public float x; public float z; }
    [Serializable] private sealed class GenerationReport
    {
        public string project; public string scene; public string source; public string layout;
        public float originX; public int vertices; public int triangles; public int destinations;
        public int entrances; public int distributionPoints; public int isolatedPoints;
        public string[] missingEntrances; public PathResult[] paths;
    }
    [Serializable] private sealed class PathResult
    {
        public string from; public string to; public string status; public Vector3 start; public Vector3 end;
        public Vector3[] corners; public float length; public float secondsAtWalkSpeed;
        public float minimumY; public bool waterCrossing;
    }
}
