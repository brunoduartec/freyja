using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Freyja.NpcLocations
{
    /// <summary>Construção com ponto "frente" (spec 128, US4). Sem dependência de cena: o nome é o do objeto em "Construções — 12 casas e 5 serviços".</summary>
    public sealed class NpcLocationConstruction
    {
        public NpcLocationConstruction(string objectName, string key, string label, bool isHome)
        {
            ObjectName = objectName; Key = key; Label = label; IsHome = isHome;
        }
        public string ObjectName { get; }
        public string Key { get; }
        public string Label { get; }
        public bool IsHome { get; }
        public string PointId => NpcLocationRules.FrontPrefix + Key;
        public string RegionId => (IsHome ? "home_" : "service_") + Key;
    }

    /// <summary>Amostra de um ponto medida pela ferramenta de Editor e validada aqui.</summary>
    public sealed class NpcLocationSample
    {
        public string PointId;
        public bool Registered;
        public bool OnNavMesh;
        public bool InNetwork;
        public bool PathComplete;
        public float NavMeshDistance;
    }

    public enum NpcLocationSeverity { Error, Warning }

    public sealed class NpcLocationDiagnostic
    {
        public string PointId;
        public NpcLocationSeverity Severity;
        public string Message;
    }

    /// <summary>Registro do NpcLocationRegistry usado na exportação.</summary>
    public sealed class NpcLocationRecord
    {
        public string PointId;
        public string RegionId;
    }

    [Serializable]
    public sealed class NpcLocationExportEntry
    {
        public string id;
        public string regionId;
        public string kind;
        public string label;
    }

    [Serializable]
    public sealed class NpcLocationExportFile
    {
        public int schemaVersion;
        public string exportedAtUtc;
        public string sceneName;
        public List<NpcLocationExportEntry> locations = new List<NpcLocationExportEntry>();
    }

    public static class NpcLocationRules
    {
        public const int ExportSchemaVersion = 1;
        public const string FrontPrefix = "front_";
        public const string WellPointId = "well_water";
        public const string SquarePointId = "square_largo";
        public const float FrontOffsetMeters = 1.2f;
        public const float NavMeshWarningDistanceMeters = 1.0f;

        public static readonly string[] BeachPointIds = { "beach_west", "beach_center", "beach_east" };

        /// <summary>Os 17 nomes de construção de "Construções — 12 casas e 5 serviços" (Bento Nogueira é NPC, fora da lista).</summary>
        public static readonly IReadOnlyList<NpcLocationConstruction> Constructions = new List<NpcLocationConstruction>
        {
            new NpcLocationConstruction("B1", "B1", "Casa B1", true),
            new NpcLocationConstruction("B2", "B2", "Casa B2", true),
            new NpcLocationConstruction("B3", "B3", "Casa B3", true),
            new NpcLocationConstruction("B4", "B4", "Casa B4", true),
            new NpcLocationConstruction("A1", "A1", "Casa A1", true),
            new NpcLocationConstruction("A2", "A2", "Casa A2", true),
            new NpcLocationConstruction("A3", "A3", "Casa A3", true),
            new NpcLocationConstruction("A4", "A4", "Casa A4", true),
            new NpcLocationConstruction("L1", "L1", "Casa L1", true),
            new NpcLocationConstruction("L2", "L2", "Casa L2", true),
            new NpcLocationConstruction("L3", "L3", "Casa L3", true),
            new NpcLocationConstruction("L4 — casa isolada", "L4", "Casa isolada L4", true),
            new NpcLocationConstruction("Venda", "venda", "Venda", false),
            new NpcLocationConstruction("Oficina", "oficina", "Oficina", false),
            new NpcLocationConstruction("Salão comunitário", "salao", "Salão comunitário", false),
            new NpcLocationConstruction("Igreja", "igreja", "Igreja", false),
            new NpcLocationConstruction("Armazém do cais (apoio em terra)", "armazem_cais", "Armazém do cais", false),
        };

        public static IList<string> ExpectedPointIds()
        {
            var ids = new List<string>();
            ids.AddRange(Constructions.Select(c => c.PointId));
            ids.AddRange(BeachPointIds);
            ids.Add(WellPointId);
            return ids;
        }

        public static NpcLocationConstruction FindConstruction(string objectName) =>
            Constructions.FirstOrDefault(c => string.Equals(c.ObjectName, objectName, StringComparison.Ordinal));

        /// <summary>Valida as amostras contra os ids esperados. Erros impedem uso; avisos pedem revisão manual.</summary>
        public static List<NpcLocationDiagnostic> Validate(IEnumerable<NpcLocationSample> samples, IEnumerable<string> expectedIds)
        {
            var byId = new Dictionary<string, NpcLocationSample>(StringComparer.Ordinal);
            foreach (var sample in samples ?? Enumerable.Empty<NpcLocationSample>())
                if (sample != null && !string.IsNullOrEmpty(sample.PointId)) byId[sample.PointId] = sample;

            var result = new List<NpcLocationDiagnostic>();
            foreach (var id in expectedIds ?? Enumerable.Empty<string>())
            {
                if (!byId.TryGetValue(id, out NpcLocationSample s) || !s.Registered)
                {
                    Add(result, id, NpcLocationSeverity.Error, "sem ponto registrado");
                    continue;
                }
                if (!s.OnNavMesh) Add(result, id, NpcLocationSeverity.Error, "fora da NavMesh");
                if (!s.InNetwork) Add(result, id, NpcLocationSeverity.Error, "fora da rede de waypoints");
                if (!s.PathComplete) Add(result, id, NpcLocationSeverity.Error, "sem caminho desde " + SquarePointId);
                if (s.OnNavMesh && s.NavMeshDistance > NavMeshWarningDistanceMeters)
                    Add(result, id, NpcLocationSeverity.Warning,
                        "deslocado " + s.NavMeshDistance.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) +
                        " m para a NavMesh; revisar posição");
            }
            return result;
        }

        private static void Add(List<NpcLocationDiagnostic> list, string id, NpcLocationSeverity severity, string message) =>
            list.Add(new NpcLocationDiagnostic { PointId = id, Severity = severity, Message = message });

        public static string KindFor(string pointId, string regionId)
        {
            pointId ??= string.Empty;
            regionId ??= string.Empty;
            if (pointId.StartsWith(FrontPrefix, StringComparison.Ordinal)) return "front";
            if (pointId.StartsWith("beach_", StringComparison.Ordinal)) return "beach";
            if (pointId == WellPointId || regionId == "well") return "well";
            if (regionId.StartsWith("home_", StringComparison.Ordinal) || pointId.EndsWith("_home", StringComparison.Ordinal)) return "home";
            if (pointId == SquarePointId || pointId.StartsWith("square_", StringComparison.Ordinal) || regionId == "village_square") return "square";
            if (pointId.StartsWith("pier_", StringComparison.Ordinal) || regionId == "pier") return "pier";
            return "other";
        }

        private static readonly Dictionary<string, string> FixedLabels = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { WellPointId, "Poço · água" },
            { "beach_west", "Praia · oeste" },
            { "beach_center", "Praia · centro" },
            { "beach_east", "Praia · leste" },
            { "beach_east_path", "Praia · trecho leste" },
            { "beach_east_access", "Praia · acesso leste" },
            { SquarePointId, "Largo" },
            { "square_venda", "Praça · frente da venda" },
            { "world_ivo_home", "Casa do Ivo" },
            { "world_helena_home", "Casa da Helena" },
            { "world_luana_home", "Casa da Luana" },
            { "pier_fishing_point", "Cais · ponto de pesca" },
        };

        public static string LabelFor(string pointId)
        {
            pointId ??= string.Empty;
            if (pointId.StartsWith(FrontPrefix, StringComparison.Ordinal))
            {
                string key = pointId.Substring(FrontPrefix.Length);
                var construction = Constructions.FirstOrDefault(c => c.Key == key);
                if (construction != null) return construction.Label + " · frente";
            }
            return FixedLabels.TryGetValue(pointId, out string label) ? label : pointId;
        }

        /// <summary>Monta locations.json (schemaVersion 1) ordenado por id.</summary>
        public static string BuildExportJson(string sceneName, DateTime utcNow, IEnumerable<NpcLocationRecord> records)
        {
            var file = new NpcLocationExportFile
            {
                schemaVersion = ExportSchemaVersion,
                exportedAtUtc = utcNow.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture),
                sceneName = sceneName ?? string.Empty,
            };
            foreach (var record in (records ?? Enumerable.Empty<NpcLocationRecord>())
                         .Where(r => r != null && !string.IsNullOrEmpty(r.PointId))
                         .OrderBy(r => r.PointId, StringComparer.Ordinal))
            {
                file.locations.Add(new NpcLocationExportEntry
                {
                    id = record.PointId,
                    regionId = record.RegionId ?? string.Empty,
                    kind = KindFor(record.PointId, record.RegionId),
                    label = LabelFor(record.PointId),
                });
            }
            return JsonUtility.ToJson(file, true) + "\n";
        }
    }
}
