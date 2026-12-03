using System;
using System.Collections.Generic;
using System.Linq;
using Freyja.NpcScheduling.Unity;
using Freyja.SmartObjects;
using UnityEditor;
using UnityEngine;

namespace Freyja.NpcScheduling.Editor
{
    internal sealed class NpcScheduleDestinationOption
    {
        public string Id;
        public string Label;
        public string Status;
        public string Evidence;
    }

    internal sealed class NpcScheduleDestinationSnapshot
    {
        private readonly Dictionary<string, NpcScheduleDestinationOption[]> options = new Dictionary<string, NpcScheduleDestinationOption[]>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> statusByKindAndId = new Dictionary<string, string>(StringComparer.Ordinal);

        public string CapturedScene { get; private set; }
        public DateTime CapturedAtUtc { get; private set; }

        public static NpcScheduleDestinationSnapshot Capture()
        {
            var snapshot = new NpcScheduleDestinationSnapshot
            {
                CapturedScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,
                CapturedAtUtc = DateTime.UtcNow
            };
            snapshot.CaptureLocations();
            snapshot.CaptureSmartObjects();
            return snapshot;
        }

        private const string PointsKey = "points";
        private static bool UsesPoints(string activityId, TargetKind targetKind) =>
            targetKind == TargetKind.Location && (activityId == "stroll_to_point" || (activityId != null && activityId.StartsWith("studio_", StringComparison.Ordinal)));

        public NpcScheduleDestinationOption[] Choices(string activityId, TargetKind targetKind)
        {
            if (UsesPoints(activityId, targetKind)) activityId = PointsKey;
            if (targetKind == TargetKind.None) return Array.Empty<NpcScheduleDestinationOption>();
            string key = Key(activityId, targetKind);
            if (!options.ContainsKey(key) && targetKind == TargetKind.Location) key = Key("location", targetKind);
            NpcScheduleDestinationOption[] values = options.TryGetValue(key, out NpcScheduleDestinationOption[] found) ? found : Array.Empty<NpcScheduleDestinationOption>();
            if (targetKind != TargetKind.Location || activityId == PointsKey || !options.TryGetValue(Key(activityId, TargetKind.Object), out NpcScheduleDestinationOption[] instances))
                return values;
            // spec 132 (FR-005): atividade de Location com slot de Smart Object também oferece as instâncias (ObjectId), sem remover as regiões.
            return values.Concat(instances.Where(instance => !values.Any(region => region.Id == instance.Id))).ToArray();
        }

        public string StatusFor(string activityId, TargetKind targetKind, string id)
        {
            if (UsesPoints(activityId, targetKind)) activityId = PointsKey;
            if (targetKind == TargetKind.None) return string.IsNullOrWhiteSpace(id) ? "resolved" : "invalid_target";
            if (string.IsNullOrWhiteSpace(id)) return "invalid_target";
            string key = Key(activityId, targetKind);
            if (!options.ContainsKey(key) && targetKind == TargetKind.Location) key = Key("location", targetKind);
            if (statusByKindAndId.TryGetValue(key + "|" + id, out string status)) return status;
            // spec 132 (FR-005): instância oferecida em Location usa o status do kind Object.
            if (targetKind == TargetKind.Location && activityId != PointsKey &&
                statusByKindAndId.TryGetValue(Key(activityId, TargetKind.Object) + "|" + id, out string instanceStatus)) return instanceStatus;
            return "unverified";
        }

        private void CaptureLocations()
        {
            var knownRegions = new HashSet<string>(StringComparer.Ordinal);
            var activeRegions = new HashSet<string>(StringComparer.Ordinal);
            var knownPoints = new Dictionary<string, string>(StringComparer.Ordinal);
            var activePoints = new HashSet<string>(StringComparer.Ordinal);
            foreach (NpcLocationRegistry registry in Resources.FindObjectsOfTypeAll<NpcLocationRegistry>())
            {
                if (registry == null || EditorUtility.IsPersistent(registry) || !IsInActiveScene(registry)) continue;
                var serialized = new SerializedObject(registry);
                SerializedProperty points = serialized.FindProperty("points");
                Component networkComponent = serialized.FindProperty("waypointNetwork")?.objectReferenceValue as Component;
                Transform network = networkComponent != null ? networkComponent.transform : null;
                for (int i = 0; points != null && i < points.arraySize; i++)
                {
                    SerializedProperty row = points.GetArrayElementAtIndex(i);
                    string region = row.FindPropertyRelative("regionId")?.stringValue;
                    Transform point = row.FindPropertyRelative("point")?.objectReferenceValue as Transform;
                    string pointId = row.FindPropertyRelative("pointId")?.stringValue;
                    if (string.IsNullOrWhiteSpace(region) || point == null) continue;
                    if (!string.IsNullOrWhiteSpace(pointId))
                    {
                        knownPoints[pointId] = region;
                        if (registry.isActiveAndEnabled && network != null && point.IsChildOf(network) && point.gameObject.activeInHierarchy) activePoints.Add(pointId);
                    }
                    knownRegions.Add(region);
                    if (registry.isActiveAndEnabled && network != null && point.IsChildOf(network) && point.gameObject.activeInHierarchy)
                        activeRegions.Add(region);
                }
            }
            AddLocationOptions("wander", knownRegions.OrderBy(x => x, StringComparer.Ordinal).Select(id => new NpcScheduleDestinationOption
            {
                Id = id, Label = id + (activeRegions.Contains(id) ? "" : " · indisponível"),
                Status = activeRegions.Contains(id) ? "resolved" : "unavailable",
                Evidence = activeRegions.Contains(id)
                    ? "Região com waypoint ativo no NpcLocationRegistry da cena capturada."
                    : "Região declarada, mas sem registry/waypoint ativo compatível na cena capturada."
            }).ToArray());
            // Atividades que andam até um ponto (stroll_to_point e as publicadas pelo Studio, `move_to point: target`) usam ids de PONTO, não regiões.
            AddLocationOptions(PointsKey, knownPoints.OrderBy(x => x.Key, StringComparer.Ordinal).Select(pair => new NpcScheduleDestinationOption
            {
                Id = pair.Key, Label = pair.Key + " · " + pair.Value + (activePoints.Contains(pair.Key) ? "" : " · indisponível"),
                Status = activePoints.Contains(pair.Key) ? "resolved" : "unavailable",
                Evidence = activePoints.Contains(pair.Key)
                    ? "Ponto ativo do NpcLocationRegistry, filho da rede de waypoints da cena capturada."
                    : "Ponto declarado, mas inativo ou fora da rede de waypoints na cena capturada."
            }).ToArray());
            AddLocationOptions("location", knownRegions.OrderBy(x => x, StringComparer.Ordinal).Select(id => new NpcScheduleDestinationOption
            { Id = id, Label = id, Status = "unverified", Evidence = "Região conhecida; compatibilidade específica desta atividade não está exposta pelo runtime." }).ToArray());
        }

        private void CaptureSmartObjects()
        {
            SmartObject[] allSceneObjects = Resources.FindObjectsOfTypeAll<SmartObject>()
                .Where(item => item != null && !EditorUtility.IsPersistent(item) && IsInActiveScene(item)).ToArray();
            SmartObject[] loaded = allSceneObjects.Where(item => item.IsAvailable).ToArray();
            string[] activityIds = allSceneObjects.SelectMany(item => item.Slots)
                .Where(slot => slot != null && slot.ActivityIds != null)
                .SelectMany(slot => slot.ActivityIds)
                .Where(activity => !string.IsNullOrWhiteSpace(activity))
                .Distinct(StringComparer.Ordinal).ToArray();

            foreach (string activityId in activityIds)
            {
                SmartObject[] compatible = allSceneObjects.Where(item => !string.IsNullOrWhiteSpace(item.RegionId) &&
                    item.Slots.Any(slot => slot != null && slot.SupportsActivity(activityId))).ToArray();
                var activeRegions = new HashSet<string>(loaded.Where(item => !string.IsNullOrWhiteSpace(item.RegionId) &&
                    item.Slots.Any(slot => slot != null && slot.IsEnabled && slot.SupportsActivity(activityId)))
                    .Select(item => item.RegionId), StringComparer.Ordinal);
                string[] knownRegions = compatible.Select(item => item.RegionId).Distinct(StringComparer.Ordinal)
                    .OrderBy(id => id, StringComparer.Ordinal).ToArray();
                AddLocationOptions(activityId, knownRegions.Select(id => new NpcScheduleDestinationOption
                {
                    Id = id,
                    Label = id + (activeRegions.Contains(id) ? "" : " · indisponível"),
                    Status = activeRegions.Contains(id) ? "resolved" : "unavailable",
                    Evidence = activeRegions.Contains(id)
                        ? "Região de Smart Object ativo com slot compatível; disponibilidade do slot é dinâmica."
                        : "Região de Smart Object conhecido, mas sem slot ativo compatível na cena capturada."
                }).ToArray());
            }

            var eligible = loaded.Where(item => item.Slots.Any(slot => slot != null && slot.IsEnabled &&
                slot.ActivityIds != null && slot.ActivityIds.Any(activity => !string.IsNullOrWhiteSpace(activity)))).ToArray();
            AddObjectsForActivities(eligible, allSceneObjects, loaded);
        }

        private void AddObjectsForActivities(SmartObject[] eligible, SmartObject[] allSceneObjects, SmartObject[] loaded)
        {
            var activityIds = allSceneObjects.SelectMany(item => item.Slots.Where(slot => slot != null)
                    .SelectMany(slot => slot.ActivityIds ?? Array.Empty<string>())).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.Ordinal).ToArray();
            foreach (string activityId in activityIds)
            {
                SmartObject[] compatible = eligible.Where(item => item.Slots.Any(slot => slot != null && slot.IsEnabled && slot.SupportsActivity(activityId))).ToArray();
                var counts = allSceneObjects.GroupBy(x => x.ObjectId ?? "", StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
                NpcScheduleDestinationOption[] values = compatible.Where(x => !string.IsNullOrWhiteSpace(x.ObjectId)).Select(item =>
                {
                    bool duplicate = counts[item.ObjectId] > 1;
                    string state = duplicate ? "ambiguous" : "resolved";
                    return new NpcScheduleDestinationOption
                    {
                        Id = item.ObjectId,
                        Label = item.ObjectId + " — " + HierarchyPath(item.transform) + (duplicate ? " · ID duplicado (" + counts[item.ObjectId] + ")" : ""),
                        Status = state,
                        Evidence = duplicate ? "IDs de Smart Object repetidos na cena; runtime não pode desambiguar" : "Smart Object com slot compatível na cena capturada"
                    };
                }).OrderBy(x => x.Id, StringComparer.Ordinal).ThenBy(x => x.Label, StringComparer.Ordinal).ToArray();
                options[Key(activityId, TargetKind.Object)] = values;
                AddStatus(activityId, TargetKind.Object, values);

                foreach (IGrouping<string, SmartObject> group in allSceneObjects.Where(x => !string.IsNullOrWhiteSpace(x.ObjectId)).GroupBy(x => x.ObjectId, StringComparer.Ordinal))
                {
                    if (statusByKindAndId.ContainsKey(Key(activityId, TargetKind.Object) + "|" + group.Key)) continue;
                    bool supportsActivity = group.Any(x => x.Slots.Any(slot => slot != null && slot.SupportsActivity(activityId)));
                    bool enabled = loaded.Any(x => x.ObjectId == group.Key && x.Slots.Any(slot => slot != null && slot.IsEnabled && slot.SupportsActivity(activityId)));
                    statusByKindAndId[Key(activityId, TargetKind.Object) + "|" + group.Key] = group.Count() > 1 ? "ambiguous" :
                        !supportsActivity ? "invalid_target" : !enabled ? "unavailable" : "unverified";
                }
            }
        }

        private void AddLocationOptions(string activityId, NpcScheduleDestinationOption[] values)
        {
            options[Key(activityId, TargetKind.Location)] = values;
            AddStatus(activityId, TargetKind.Location, values);
        }

        private void AddStatus(string activityId, TargetKind kind, NpcScheduleDestinationOption[] values)
        {
            foreach (IGrouping<string, NpcScheduleDestinationOption> group in values.GroupBy(x => x.Id, StringComparer.Ordinal))
                statusByKindAndId[Key(activityId, kind) + "|" + group.Key] = group.Select(x => x.Status).OrderByDescending(StatusRank).First();
        }

        private static int StatusRank(string status)
        {
            switch (status)
            {
                case "ambiguous": return 5;
                case "unavailable": return 4;
                case "invalid_target": return 3;
                case "resolved": return 2;
                default: return 1;
            }
        }

        private bool IsInActiveScene(Component item) => item.gameObject.scene.IsValid() && item.gameObject.scene.path == CapturedScene;
        private static string Key(string activityId, TargetKind targetKind) => targetKind + "|" + activityId;
        private static string HierarchyPath(Transform transform)
        {
            string path = transform.name;
            while (transform.parent != null) { transform = transform.parent; path = transform.name + "/" + path; }
            return path;
        }
    }
}
