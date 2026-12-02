using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Freyja.NpcLocations;
using Freyja.NpcScheduling.Unity;
using Freyja.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Freyja.NpcLocations.Tooling
{
    /// <summary>
    /// Cria/atualiza os pontos de locais (spec 128, US4) na cena Ilha_Principal: frente de cada construção, praia e poço.
    /// Idempotente por id; um ponto já registrado nunca é movido (preserva ajustes manuais).
    /// </summary>
    public static class NpcLocationPointTool
    {
        public const string SceneName = "Ilha_Principal";
        private const string GroupName = "Pontos de locais";
        private const string ConstructionRootName = "Construções — 12 casas e 5 serviços";
        private const string WellName = "StoneWell_CollectWater";
        private const string WellApproachName = "Approach_WaterBucket";
        private const string SeaName = "Mar";
        private const float DefaultSeaLevel = 1.2f;
        private const float CoastSearchMinX = 5f, CoastSearchMaxX = 50f, CoastSearchMinZ = -45f, CoastSearchMaxZ = -15f;
        private const float CoastMaxHeightAboveSea = 1.0f;
        private const float NearRadius = 1.0f;
        private const float FarRadius = 4.0f;
        private const float OnMeshTolerance = 0.5f;
        private static readonly string[] DoorPrefixes = { "Porta", "Door", "Entrada" };

        public sealed class Report
        {
            public readonly List<string> Log = new List<string>();
            public readonly List<NpcLocationDiagnostic> Diagnostics = new List<NpcLocationDiagnostic>();
            public int Created, Adopted, Kept;
            public string ExportPath;
            public bool HasErrors => Diagnostics.Any(d => d.Severity == NpcLocationSeverity.Error);
        }

        private sealed class Planned
        {
            public string Id, Region;
            public Vector3 Position;
            public Quaternion Rotation;
        }

        [MenuItem("Freyja/NPC/Criar pontos de frente das construções")]
        public static void MenuCreate()
        {
            var report = Run();
            Debug.Log(Format(report));
        }

        [MenuItem("Freyja/NPC/Exportar locais para o Studio")]
        public static void MenuExport()
        {
            var scene = SceneManager.GetActiveScene();
            var path = ExportLocations(scene, out string message);
            Debug.Log(message ?? ("locations.json exportado: " + path));
        }

        [InitializeOnLoadMethod]
        private static void RegisterSaveHook()
        {
            EditorSceneManager.sceneSaved -= OnSceneSaved;
            EditorSceneManager.sceneSaved += OnSceneSaved;
        }

        private static void OnSceneSaved(Scene scene)
        {
            if (scene.name != SceneName) return;
            ExportLocations(scene, out _);
        }

        /// <summary>Roda a ferramenta na cena ativa (Ilha_Principal). Não salva a cena: quem chama decide.</summary>
        public static Report Run()
        {
            var report = new Report();
            var scene = SceneManager.GetActiveScene();
            if (scene.name != SceneName)
            {
                report.Log.Add("Abra a cena " + SceneName + " antes de criar os pontos (ativa: " + scene.name + ").");
                return report;
            }

            var network = FindInScene<IslandWaypointNetwork>(scene);
            var registry = FindInScene<NpcLocationRegistry>(scene);
            if (network == null || registry == null)
            {
                report.Log.Add("IslandWaypointNetwork ou NpcLocationRegistry ausente na cena.");
                return report;
            }
            var navData = new SerializedObject(network).FindProperty("navigation").objectReferenceValue as NavMeshData;
            if (navData == null)
            {
                report.Log.Add("A rede de waypoints não tem NavMeshData.");
                return report;
            }

            // A NavMesh da rede só é carregada em Play Mode; carregamos uma instância temporária para as consultas.
            var navInstance = NavMesh.AddNavMeshData(navData);
            try
            {
                RunWithNavMesh(scene, network, registry, report);
            }
            finally
            {
                if (navInstance.valid) NavMesh.RemoveNavMeshData(navInstance);
            }
            return report;
        }

        private static void RunWithNavMesh(Scene scene, IslandWaypointNetwork network, NpcLocationRegistry registry, Report report)
        {
            var registryObject = new SerializedObject(registry);
            var points = registryObject.FindProperty("points");

            var largoTransform = FindRegisteredTransform(points, NpcLocationRules.SquarePointId) ?? FindNamed(scene, "Largo");
            if (largoTransform == null || !TrySample(largoTransform.position, OnMeshTolerance * 4f, out NavMeshHit largoHit))
            {
                report.Log.Add("square_largo ausente ou fora da NavMesh; não é possível checar caminhos.");
                return;
            }
            var largoPosition = largoHit.position;

            var planned = new List<Planned>();
            var constructionRoot = FindNamed(scene, ConstructionRootName);
            if (constructionRoot == null) report.Log.Add("Grupo '" + ConstructionRootName + "' não encontrado.");
            foreach (var construction in NpcLocationRules.Constructions)
            {
                var building = constructionRoot != null ? constructionRoot.Find(construction.ObjectName) : null;
                if (building == null)
                {
                    report.Log.Add(construction.PointId + ": construção '" + construction.ObjectName + "' não encontrada.");
                    continue;
                }
                PlanFront(construction, building, largoPosition, report, planned);
            }

            PlanBeach(scene, report, planned);

            var well = FindNamed(scene, WellName);
            if (well == null)
                report.Log.Add(NpcLocationRules.WellPointId + ": poço '" + WellName + "' não encontrado.");
            else
            {
                var approach = well.Find(WellApproachName);
                var anchor = approach != null ? approach.position : well.position;
                var placed = PlaceOnNavMesh(anchor, NpcLocationRules.WellPointId, report);
                if (placed.HasValue)
                    planned.Add(new Planned { Id = NpcLocationRules.WellPointId, Region = "well", Position = placed.Value, Rotation = LookAt(placed.Value, well.position) });
            }

            var group = EnsureGroup(network.transform);
            Upsert(points, planned, group, report);
            registryObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(registry);
            EditorSceneManager.MarkSceneDirty(scene);

            foreach (var diagnostic in Validate(points, network.transform, largoPosition))
                report.Diagnostics.Add(diagnostic);
            report.ExportPath = ExportLocations(scene, out _);
        }

        private static void PlanFront(NpcLocationConstruction construction, Transform building, Vector3 largoPosition, Report report, List<Planned> planned)
        {
            var renderers = building.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
            var bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(building.position, Vector3.zero);
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            var center = bounds.center;

            Vector3 origin, direction;
            var door = FindDoor(building);
            if (door != null)
            {
                origin = door.position;
                direction = Flat(-door.forward);
                var outward = Flat(door.position - center);
                if (outward.sqrMagnitude > 0.01f && (direction.sqrMagnitude < 0.01f || Vector3.Dot(direction, outward.normalized) < 0.3f))
                    direction = outward.normalized;
            }
            else
            {
                // Sem porta identificável: frente da bounding box voltada para o largo.
                var toLargo = Flat(largoPosition - center);
                if (Mathf.Abs(toLargo.x) >= Mathf.Abs(toLargo.z))
                {
                    direction = new Vector3(Mathf.Sign(toLargo.x), 0f, 0f);
                    origin = center + direction * bounds.extents.x;
                }
                else
                {
                    direction = new Vector3(0f, 0f, Mathf.Sign(toLargo.z));
                    origin = center + direction * bounds.extents.z;
                }
                report.Diagnostics.Add(new NpcLocationDiagnostic { PointId = construction.PointId, Severity = NpcLocationSeverity.Warning, Message = "sem porta identificável; frente pela bounding box, revisar posição" });
            }
            if (direction.sqrMagnitude < 0.01f) direction = Flat(center - origin).normalized;
            direction.Normalize();

            var target = origin + direction * NpcLocationRules.FrontOffsetMeters;
            var placed = PlaceOnNavMesh(target, construction.PointId, report);
            if (!placed.HasValue) return;
            planned.Add(new Planned { Id = construction.PointId, Region = construction.RegionId, Position = placed.Value, Rotation = LookAt(placed.Value, center) });
        }

        private static void PlanBeach(Scene scene, Report report, List<Planned> planned)
        {
            var sea = FindNamed(scene, SeaName);
            float seaLevel = sea != null && sea.TryGetComponent(out Renderer seaRenderer) ? seaRenderer.bounds.max.y : DefaultSeaLevel;
            var coast = FindCoast(seaLevel);
            if (coast.Count < 3)
            {
                report.Diagnostics.Add(new NpcLocationDiagnostic { PointId = "beach_*", Severity = NpcLocationSeverity.Error, Message = "linha da costa com menos de 3 pontos navegáveis" });
                return;
            }
            var picks = new[] { ("beach_west", 0.15f), ("beach_center", 0.5f), ("beach_east", 0.85f) };
            foreach (var (id, fraction) in picks)
            {
                var entry = coast[(int)Math.Round(fraction * (coast.Count - 1))];
                var seaward = Flat(entry.seaward);
                var facing = seaward.sqrMagnitude < 0.0001f ? Vector3.forward : seaward.normalized;
                planned.Add(new Planned { Id = id, Region = "beach", Position = entry.position, Rotation = Quaternion.LookRotation(facing) });
            }
        }

        private static List<(Vector3 position, Vector3 seaward)> FindCoast(float seaLevel)
        {
            var result = new List<(Vector3, Vector3)>();
            for (float x = CoastSearchMinX; x <= CoastSearchMaxX; x += 1f)
            for (float z = CoastSearchMinZ; z <= CoastSearchMaxZ; z += 1f)
            {
                float y = TerrainY(x, z);
                if (float.IsNaN(y) || y < seaLevel || y > seaLevel + CoastMaxHeightAboveSea) continue;
                if (!TrySample(new Vector3(x, y, z), 0.6f, out NavMeshHit hit)) continue;
                var seaward = Vector3.zero;
                bool wet = false;
                for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (dx == 0 && dz == 0) continue;
                    float wy = TerrainY(x + dx, z + dz);
                    if (float.IsNaN(wy) || wy >= seaLevel) continue;
                    wet = true;
                    seaward += new Vector3(dx, 0f, dz);
                }
                if (wet) result.Add((hit.position, seaward));
            }
            return result.OrderBy(c => c.Item1.x).ThenBy(c => c.Item1.z).ToList();
        }

        private static float TerrainY(float x, float z)
        {
            var ray = new Ray(new Vector3(x, 60f, z), Vector3.down);
            foreach (var hit in Physics.RaycastAll(ray, 120f).OrderBy(h => h.distance))
                if (hit.collider is TerrainCollider) return hit.point.y;
            return float.NaN;
        }

        private static Vector3? PlaceOnNavMesh(Vector3 target, string id, Report report)
        {
            if (TrySample(target, NearRadius, out NavMeshHit hit)) return hit.position;
            if (TrySample(target, FarRadius, out hit))
            {
                float distance = Vector3.Distance(Flat(hit.position), Flat(target));
                report.Diagnostics.Add(new NpcLocationDiagnostic { PointId = id, Severity = NpcLocationSeverity.Warning, Message = "fora da NavMesh no alvo; ponto navegável mais próximo a " + distance.ToString("F2") + " m, revisar" });
                return hit.position;
            }
            report.Diagnostics.Add(new NpcLocationDiagnostic { PointId = id, Severity = NpcLocationSeverity.Error, Message = "sem NavMesh a " + FarRadius + " m; ponto não criado" });
            return null;
        }

        private static bool TrySample(Vector3 position, float radius, out NavMeshHit hit) =>
            NavMesh.SamplePosition(position, out hit, radius, NavMesh.AllAreas);

        private static void Upsert(SerializedProperty points, List<Planned> planned, Transform group, Report report)
        {
            foreach (var item in planned)
            {
                int index = FindEntryIndex(points, item.Id);
                if (index >= 0 && points.GetArrayElementAtIndex(index).FindPropertyRelative("point").objectReferenceValue is Transform existing && existing != null)
                {
                    report.Kept++;
                    continue;
                }

                var objectName = "Ponto - " + item.Id;
                var existingObject = FindChildNamed(group, objectName);
                var go = existingObject ?? new GameObject(objectName);
                go.transform.SetParent(group, true);
                go.transform.SetPositionAndRotation(item.Position, item.Rotation);
                if (existingObject != null) report.Adopted++; else report.Created++;
                if (index < 0)
                {
                    points.arraySize++;
                    index = points.arraySize - 1;
                    var element = points.GetArrayElementAtIndex(index);
                    element.FindPropertyRelative("pointId").stringValue = item.Id;
                    element.FindPropertyRelative("regionId").stringValue = item.Region;
                }
                points.GetArrayElementAtIndex(index).FindPropertyRelative("point").objectReferenceValue = go.transform;
            }
        }

        private static List<NpcLocationDiagnostic> Validate(SerializedProperty points, Transform network, Vector3 largoPosition)
        {
            var samples = new List<NpcLocationSample>();
            foreach (var id in NpcLocationRules.ExpectedPointIds())
            {
                var sample = new NpcLocationSample { PointId = id };
                var t = FindRegisteredTransform(points, id);
                if (t != null)
                {
                    sample.Registered = true;
                    sample.InNetwork = t.IsChildOf(network);
                    sample.OnNavMesh = NavMesh.SamplePosition(t.position, out NavMeshHit hit, OnMeshTolerance, NavMesh.AllAreas);
                    sample.NavMeshDistance = sample.OnNavMesh ? Vector3.Distance(Flat(hit.position), Flat(t.position)) : 0f;
                    var path = new NavMeshPath();
                    sample.PathComplete = NavMesh.CalculatePath(largoPosition, t.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
                }
                samples.Add(sample);
            }
            return NpcLocationRules.Validate(samples, NpcLocationRules.ExpectedPointIds());
        }

        /// <summary>Escreve Tools/FreyjaStudioProof/previews/locations.json a partir do registro da cena.</summary>
        public static string ExportLocations(Scene scene, out string message)
        {
            message = null;
            var registry = FindInScene<NpcLocationRegistry>(scene);
            if (registry == null)
            {
                message = "NpcLocationRegistry ausente em " + scene.name + "; locations.json não gravado.";
                return null;
            }
            var points = new SerializedObject(registry).FindProperty("points");
            var records = new List<NpcLocationRecord>();
            for (int i = 0; i < points.arraySize; i++)
            {
                var element = points.GetArrayElementAtIndex(i);
                var id = element.FindPropertyRelative("pointId").stringValue;
                if (string.IsNullOrEmpty(id)) continue;
                records.Add(new NpcLocationRecord { PointId = id, RegionId = element.FindPropertyRelative("regionId").stringValue });
            }
            var json = NpcLocationRules.BuildExportJson(scene.name, DateTime.UtcNow, records);
            var directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tools/FreyjaStudioProof/previews"));
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, "locations.json");
            File.WriteAllText(path, json, new UTF8Encoding(false));
            return path;
        }

        private static Transform FindDoor(Transform building)
        {
            foreach (var t in building.GetComponentsInChildren<Transform>(false))
            {
                if (!t.gameObject.activeInHierarchy) continue;
                foreach (var prefix in DoorPrefixes)
                    if (t.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return t;
            }
            return null;
        }

        private static Transform EnsureGroup(Transform network)
        {
            var group = network.Find(GroupName);
            if (group == null)
            {
                var go = new GameObject(GroupName);
                go.transform.SetParent(network, false);
                group = go.transform;
            }
            return group;
        }

        private static GameObject FindChildNamed(Transform parent, string name)
        {
            foreach (Transform child in parent) if (child.name == name) return child.gameObject;
            return null;
        }

        private static int FindEntryIndex(SerializedProperty points, string id)
        {
            for (int i = 0; i < points.arraySize; i++)
                if (points.GetArrayElementAtIndex(i).FindPropertyRelative("pointId").stringValue == id) return i;
            return -1;
        }

        private static Transform FindRegisteredTransform(SerializedProperty points, string id)
        {
            int index = FindEntryIndex(points, id);
            return index < 0 ? null : points.GetArrayElementAtIndex(index).FindPropertyRelative("point").objectReferenceValue as Transform;
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<T>(true);
                if (found != null) return found;
            }
            return null;
        }

        private static Transform FindNamed(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var found = SearchNamed(root.transform, name);
                if (found != null) return found;
            }
            return null;
        }

        private static Transform SearchNamed(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform child in t)
            {
                var found = SearchNamed(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private static Quaternion LookAt(Vector3 from, Vector3 to)
        {
            var d = Flat(to - from);
            return d.sqrMagnitude < 0.0001f ? Quaternion.identity : Quaternion.LookRotation(d.normalized);
        }

        private static string Format(Report report)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Pontos de locais: criados " + report.Created + ", ajustados/ligados " + report.Adopted + ", mantidos " + report.Kept + ".");
            foreach (var line in report.Log) sb.AppendLine(line);
            foreach (var d in report.Diagnostics) sb.AppendLine("[" + d.Severity + "] " + d.PointId + ": " + d.Message);
            if (report.ExportPath != null) sb.AppendLine("locations.json: " + report.ExportPath);
            return sb.ToString();
        }
    }
}
