using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Freyja.NpcWorldAgendas.Tests
{
    // spec 128 / US5 (T018): agendas dos moradores que andam pelo mapa.
    public sealed class NpcWorldAgendaTests
    {
        private const string DataRoot = "Assets/_Project/NpcScheduling/Data";
        private const string WorldDir = DataRoot + "/npcs/world_integration";

        // Moradores integrados nesta entrega (Bento fica de fora: rotina própria de balcão, ver quickstart).
        private static readonly string[] NewNpcFiles =
        {
            "duda_neves", "elisa_neves", "joaquim_neves", "mauro_neves", "amelia_faria", "sara_faria",
            "tomas_faria", "nuno_pires", "teresa", "artur", "amiga_coral", "amigo_verde",
        };

        private static readonly string[] ExistingWorldFiles = { "world_ivo", "world_helena", "world_luana" };

        private static readonly Regex EntryRegex = new Regex(
            "\\{\\s*\"id\":\\s*\"([^\"]+)\",\\s*\"start\":\\s*\"(\\d\\d:\\d\\d)\",\\s*\"end\":\\s*\"(\\d\\d:\\d\\d)\",\\s*\"activityId\":\\s*\"([^\"]+)\"(?:,\\s*\"targetId\":\\s*\"([^\"]+)\")?\\s*\\}",
            RegexOptions.CultureInvariant);

        private sealed class Entry
        {
            public string Id, Start, End, ActivityId, TargetId;
            public int StartMinute => ToMinute(Start);
            public int EndMinute => ToMinute(End);
        }

        private static int ToMinute(string hhmm)
        {
            var parts = hhmm.Split(':');
            return int.Parse(parts[0]) * 60 + int.Parse(parts[1]);
        }

        private static string ProjectRoot => Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, ".."));

        private static string ReadAsset(string relative) => File.ReadAllText(Path.Combine(ProjectRoot, relative));

        private static List<Entry> ParseEntries(string json)
        {
            var list = new List<Entry>();
            foreach (Match m in EntryRegex.Matches(json))
                list.Add(new Entry { Id = m.Groups[1].Value, Start = m.Groups[2].Value, End = m.Groups[3].Value,
                    ActivityId = m.Groups[4].Value, TargetId = m.Groups[5].Success ? m.Groups[5].Value : null });
            return list;
        }

        private static string NpcIdOf(string json)
        {
            var m = Regex.Match(json, "\"npcId\":\\s*\"([^\"]+)\"");
            return m.Success ? m.Groups[1].Value : null;
        }

        private static HashSet<string> ExpectedRegions()
        {
            // Regiões dos pontos exportados pelo Unity (Tools/FreyjaStudioProof/previews/locations.json).
            string text = ReadAsset("../Tools/FreyjaStudioProof/previews/locations.json");
            var regions = new HashSet<string>(StringComparer.Ordinal);
            foreach (Match m in Regex.Matches(text, "\"regionId\":\\s*\"([^\"]+)\""))
                if (m.Groups[1].Value != "\"unused_access\"" && m.Groups[1].Value != "unused_access")
                    regions.Add(m.Groups[1].Value);
            return regions;
        }

        // Pontos do NpcLocationRegistry exportados (id de ponto, não região).
        private static HashSet<string> ExpectedPoints()
        {
            string text = ReadAsset("../Tools/FreyjaStudioProof/previews/locations.json");
            return new HashSet<string>(Regex.Matches(text, "\"id\":\\s*\"([^\"]+)\"").Cast<Match>().Select(m => m.Groups[1].Value), StringComparer.Ordinal);
        }

        // Pier fica fora da rede de waypoints (quickstart US4): não entra em agenda de caminhada.
        private const string PierPoint = "pier_fishing_point";

        private static HashSet<string> ExpectedActivities()
        {
            string text = ReadAsset(DataRoot + "/activities.json");
            return new HashSet<string>(Regex.Matches(text, "\"id\":\\s*\"([^\"]+)\"").Cast<Match>().Select(m => m.Groups[1].Value), StringComparer.Ordinal);
        }

        // O código do jogo está em Assembly-CSharp, que um asmdef de teste não pode referenciar:
        // o loader real é chamado por reflexão (mesmo caminho de NpcScheduleTextAssetProvider.TryLoad).
        private const string AssemblyCSharp = ", Assembly-CSharp";

        private static Type LoaderType(string name) =>
            Type.GetType("Freyja.NpcScheduling." + name + AssemblyCSharp, true);

        private static object LoadWithAllWorldAgendas(IEnumerable<string> worldFileNames)
        {
            Type docType = LoaderType("ScheduleTextDocument");
            Type docsType = LoaderType("ScheduleDataDocuments");
            Type listType = typeof(List<>).MakeGenericType(docType);
            object templates = Activator.CreateInstance(listType);
            object overrides = Activator.CreateInstance(listType);
            object npcs = Activator.CreateInstance(listType);
            foreach (string name in worldFileNames)
            {
                object doc = Activator.CreateInstance(docType, "TextAsset:" + name, ReadAsset(WorldDir + "/" + name + ".json"));
                listType.GetMethod("Add").Invoke(npcs, new[] { doc });
            }
            object documents = Activator.CreateInstance(docsType, ReadAsset(DataRoot + "/activities.json"), templates, npcs, overrides);
            MethodInfo load = LoaderType("ScheduleDataLoader").GetMethod("Load", BindingFlags.Public | BindingFlags.Static);
            try { return load.Invoke(null, new[] { documents }); }
            catch (TargetInvocationException exception) { throw new Exception("loader: " + exception.InnerException.Message, exception.InnerException); }
        }

        [Test]
        public void EachNewAgendaFileHasWorldIdAndIsNotDuplicated()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string file in NewNpcFiles)
            {
                string json = ReadAsset(WorldDir + "/world_" + file + ".json");
                string npcId = NpcIdOf(json);
                Assert.AreEqual("world_" + file, npcId, file);
                Assert.IsTrue(ids.Add(npcId), "id duplicado: " + npcId);
                Assert.IsFalse(ExistingWorldFiles.Contains("world_" + file), "id colide com Ivo/Helena/Luana: " + npcId);
            }
            Assert.AreEqual(12, ids.Count);
        }

        [Test]
        public void EachAgendaCoversFullDayWithoutOverlapOrGap()
        {
            foreach (string file in NewNpcFiles)
            {
                List<Entry> entries = ParseEntries(ReadAsset(WorldDir + "/world_" + file + ".json"));
                // Casa, ofício e casa: quem fica o dia todo no mesmo posto tem três entradas (spec 245).
                Assert.GreaterOrEqual(entries.Count, 3, file);
                Assert.AreEqual(0, entries[0].StartMinute, file + ": dia não começa às 00:00");
                Assert.AreEqual(24 * 60, entries[entries.Count - 1].EndMinute, file + ": dia não termina às 24:00");
                for (int i = 0; i < entries.Count; i++)
                {
                    Assert.Less(entries[i].StartMinute, entries[i].EndMinute, file + " " + entries[i].Id + ": intervalo vazio");
                    if (i > 0)
                        Assert.AreEqual(entries[i - 1].EndMinute, entries[i].StartMinute, file + " " + entries[i].Id + ": buraco ou sobreposição");
                }
                var ids = entries.Select(e => e.Id).ToList();
                Assert.AreEqual(ids.Count, ids.Distinct().Count(), file + ": id de entrada repetido");
            }
        }

        [Test]
        public void EveryAgendaUsesOnlyExistingActivitiesAndValidRegions()
        {
            HashSet<string> activities = ExpectedActivities();
            HashSet<string> regions = ExpectedRegions();
            HashSet<string> points = ExpectedPoints();
            Assert.Greater(points.Count, 20, "pontos exportados não lidos");
            Assert.IsTrue(activities.Contains("stroll_to_point"), "atividade stroll_to_point ausente do catálogo");
            Assert.Greater(regions.Count, 5, "regiões exportadas não lidas");
            foreach (string file in NewNpcFiles)
            {
                foreach (Entry e in ParseEntries(ReadAsset(WorldDir + "/world_" + file + ".json")))
                {
                    Assert.IsTrue(activities.Contains(e.ActivityId), file + ": atividade inexistente " + e.ActivityId);
                    if (e.ActivityId == "stroll_to_point")
                    {
                        Assert.IsFalse(string.IsNullOrEmpty(e.TargetId), file + " " + e.Id + ": stroll sem ponto");
                        Assert.IsTrue(points.Contains(e.TargetId), file + " " + e.Id + ": ponto inexistente " + e.TargetId);
                        Assert.AreNotEqual(PierPoint, e.TargetId, file + " " + e.Id + ": pier fora da rede");
                        Assert.IsFalse(e.TargetId.StartsWith("world_", StringComparison.Ordinal), file + " " + e.Id + ": casa de outro morador");
                    }
                    else if (e.ActivityId == "wander")
                    {
                        Assert.IsFalse(string.IsNullOrEmpty(e.TargetId), file + " " + e.Id + ": wander sem região");
                        Assert.IsTrue(regions.Contains(e.TargetId), file + " " + e.Id + ": região inexistente " + e.TargetId);
                    }
                    else if (e.ActivityId == "idle")
                        Assert.IsNull(e.TargetId, file + " " + e.Id + ": idle com alvo");
                }
            }
        }

        [Test]
        public void WorldAgendasRespectPointCapacityThroughoutTheDay()
        {
            var root = UnityEngine.Resources.Load<UnityEngine.GameObject>("IslandWorkplaces");
            Assert.IsNotNull(root);
            Dictionary<string, string[]> workplaces = ReadWorkplaces();
            var entries = new List<Entry>();
            var files = Directory.GetFiles(Path.Combine(ProjectRoot, WorldDir), "world_*.json");
            Assert.AreEqual(31, files.Length, "29 moradores com agenda e dois visitantes");
            foreach (var file in files)
            {
                var day = ParseEntries(File.ReadAllText(file));
                Assert.IsTrue(day.Any(e => e.ActivityId.StartsWith("studio_")), file);
                entries.AddRange(day.Where(e => e.TargetId != null));
            }

            // Os turnos têm durações distintas. Conferir a ocupação a cada chegada.
            foreach (var group in entries.GroupBy(e => (e.ActivityId, e.TargetId)))
            {
                int capacity = 1;
                if (group.Key.ActivityId.StartsWith("studio_"))
                {
                    // Os postos do catálogo de ofícios têm uma vaga só (spec 245).
                    if (workplaces.TryGetValue(group.Key.TargetId, out string[] accepted))
                    {
                        CollectionAssert.Contains(accepted, group.Key.ActivityId, group.Key.TargetId);
                        AssertCapacity(group, 1);
                        continue;
                    }
                    var point = root.transform.Find(group.Key.TargetId);
                    Assert.IsNotNull(point, group.Key.TargetId);
                    var smart = point.GetComponent("SmartObject");
                    Assert.IsNotNull(smart, group.Key.TargetId);
                    var slots = new UnityEditor.SerializedObject(smart).FindProperty("slots");
                    capacity = 0;
                    for (int i = 0; i < slots.arraySize; ++i)
                    {
                        var slot = slots.GetArrayElementAtIndex(i);
                        var ids = slot.FindPropertyRelative("activityIds");
                        if (slot.FindPropertyRelative("enabled").boolValue &&
                            Enumerable.Range(0, ids.arraySize).Any(j =>
                                ids.GetArrayElementAtIndex(j).stringValue == group.Key.ActivityId)) capacity++;
                    }
                }
                AssertCapacity(group, capacity);
            }
        }

        private static void AssertCapacity(IEnumerable<Entry> group, int capacity)
        {
            foreach (Entry entry in group)
                Assert.LessOrEqual(group.Count(e => e.StartMinute <= entry.StartMinute &&
                    entry.StartMinute < e.EndMinute), capacity, entry.Id);
        }

        [Serializable] private sealed class WorkplaceDocument { public WorkplaceEntry[] posts; }
        [Serializable] private sealed class WorkplaceEntry { public string id; public string[] activities; }

        private static Dictionary<string, string[]> ReadWorkplaces() =>
            UnityEngine.JsonUtility.FromJson<WorkplaceDocument>(ReadAsset("Assets/_Project/Resources/Oficios/postos.json"))
                .posts.ToDictionary(post => post.id, post => post.activities, StringComparer.Ordinal);

        [Test]
        public void NewAgendasLoadThroughRealLoaderWithExistingThree()
        {
            var names = ExistingWorldFiles.Concat(NewNpcFiles.Select(f => "world_" + f)).ToList();
            // O loader real lança exceção para agenda inválida; aqui basta carregar tudo sem erro.
            object result = LoadWithAllWorldAgendas(names);
            Assert.IsNotNull(result);
            object data = result.GetType().GetField("Data").GetValue(result);
            Assert.IsNotNull(data, "loader não devolveu dados");
        }

        [Test]
        public void IvoHelenaLuanaAgendasKeepTheirNpcIdAndDayCoverage()
        {
            // A igualdade byte a byte com o Git é checada fora do teste (git diff); aqui o contrato mínimo.
            foreach (string name in ExistingWorldFiles)
            {
                string json = ReadAsset(WorldDir + "/" + name + ".json");
                Assert.AreEqual(name, NpcIdOf(json), name);
                List<Entry> entries = ParseEntries(json);
                Assert.Greater(entries.Count, 0, name);
                Assert.AreEqual(24 * 60, entries[entries.Count - 1].EndMinute, name);
            }
        }
    }
}
