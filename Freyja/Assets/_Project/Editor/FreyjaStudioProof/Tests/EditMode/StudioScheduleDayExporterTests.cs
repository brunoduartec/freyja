using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Freyja.Studio.Actions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Tests
{
    // Retrato do dia (spec 127, T003/T005). O exportador e o resolvedor vivem no assembly do Editor, fora deste
    // asmdef; por isso a ligação é por reflexão, como nos demais testes do Studio. Dados de teste ficam inline;
    // os dados reais do projeto são só lidos.
    public sealed class StudioScheduleDayExporterTests
    {
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        private const string ExporterType = "Freyja.StudioProof.Editor.StudioScheduleDayExporter";
        private const string InputsType = "Freyja.StudioProof.Editor.ScheduleDayInputs";
        private const string ContextType = "Freyja.StudioProof.Editor.ScheduleDayContext";
        private const string MonitorType = "Freyja.StudioProof.Editor.StudioProofApplicationMonitor";
        private const string LibraryPath = "Assets/_Project/Studio/Actions/StudioActionLibrary.asset";
        private const string DataRoot = "_Project/NpcScheduling/Data";
        private const int Minutes = 1440;

        private static Type T(string name)
        {
            Type type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);
            if (type == null) throw new InvalidOperationException("Tipo ausente: " + name);
            return type;
        }

        private static object Field(object target, string name) => target.GetType().GetField(name, Flags).GetValue(target);
        private static void SetField(object target, string name, object value) => target.GetType().GetField(name, Flags).SetValue(target, value);
        private static object New(Type type, params object[] args) => Activator.CreateInstance(type, args);

        private static object CallStatic(Type type, string method, params object[] args) =>
            type.GetMethod(method, Flags).Invoke(null, args);

        private static IList PairList(object inputs, string field)
        {
            return (IList)Field(inputs, field);
        }

        // Entradas reais do projeto (somente leitura), no mesmo formato que o validador do Editor entrega ao exportador.
        private static object RealInputs()
        {
            string root = Path.Combine(Application.dataPath, DataRoot);
            object inputs = New(T(InputsType));
            SetField(inputs, "activitiesJson", File.ReadAllText(Path.Combine(root, "activities.json")));
            SetField(inputs, "recipesJson", File.ReadAllText(Path.Combine(root, "execution", "recipes.json")));
            AddFiles(inputs, "templates", Directory.GetFiles(Path.Combine(root, "templates"), "*.json"));
            AddFiles(inputs, "npcs", Directory.GetFiles(Path.Combine(root, "npcs"), "*.json", SearchOption.AllDirectories));
            AddFiles(inputs, "overrides", Directory.GetFiles(Path.Combine(root, "overrides"), "*.json"));
            SetField(inputs, "actionLibrary", AssetDatabase.LoadAssetAtPath<StudioActionLibrary>(LibraryPath));
            return inputs;
        }

        private static void AddFiles(object inputs, string field, string[] files)
        {
            IList list = PairList(inputs, field);
            foreach (string file in files.OrderBy(f => f, StringComparer.Ordinal))
                list.Add(new KeyValuePair<string, string>("Assets/" + file.Substring(Application.dataPath.Length + 1).Replace('\\', '/'), File.ReadAllText(file)));
        }

        // Entradas mínimas com um NPC de teste; atividades e receitas são as reais.
        private static object FixtureInputs(params string[] npcJson)
        {
            object inputs = RealInputs();
            SetField(inputs, "templates", New(typeof(List<KeyValuePair<string, string>>)));
            SetField(inputs, "npcs", New(typeof(List<KeyValuePair<string, string>>)));
            SetField(inputs, "overrides", New(typeof(List<KeyValuePair<string, string>>)));
            for (int i = 0; i < npcJson.Length; i++)
                PairList(inputs, "npcs").Add(new KeyValuePair<string, string>("fixture/npc_" + i + ".json", npcJson[i]));
            return inputs;
        }

        private static object Context(string day, string weather, params string[] flags)
        {
            object context = New(T(ContextType));
            SetField(context, "dayOfWeek", day);
            SetField(context, "weather", weather);
            IList list = (IList)Field(context, "flags");
            foreach (string flag in flags) list.Add(flag);
            return context;
        }

        private static object Build(object inputs, object context) =>
            CallStatic(T(ExporterType), "Build", inputs, context, "2026-12-01T12:00:00Z");

        private static IEnumerable Npcs(object portrait) => (IEnumerable)Field(portrait, "npcs");

        // Intenção do ScheduleResolver para cada minuto, com o mesmo ResolvedScheduleData do loader.
        private static string[] ResolverMinutes(object inputs, string npcId, int absoluteDay, string weather)
        {
            var documents = New(T("Freyja.NpcScheduling.ScheduleDataDocuments"),
                Field(inputs, "activitiesJson"),
                TextDocuments(Field(inputs, "templates")), TextDocuments(Field(inputs, "npcs")), TextDocuments(Field(inputs, "overrides")));
            object loaded = CallStatic(T("Freyja.NpcScheduling.ScheduleDataLoader"), "Load", documents);
            object data = Field(loaded, "Data");
            object resolver = New(T("Freyja.NpcScheduling.ScheduleResolver"), data);
            var flags = new Dictionary<string, bool>();
            object world = New(T("Freyja.NpcScheduling.WorldContextSnapshot"), weather, flags);
            var result = new string[Minutes];
            for (int minute = 0; minute < Minutes; minute++)
            {
                object time = New(T("Freyja.NpcScheduling.GameTimeSnapshot"), absoluteDay, minute, 0);
                object intent = Field(resolver.GetType().GetMethod("Resolve").Invoke(resolver, new[] { npcId, time, world }), "Intent");
                result[minute] = Field(intent, "ActivityId") + "|" + (Field(intent, "TargetId") ?? "-") + "|" + Field(intent, "EntryId");
            }
            return result;
        }

        private static IList TextDocuments(object pairs)
        {
            Type textType = T("Freyja.NpcScheduling.ScheduleTextDocument");
            IList list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(textType));
            foreach (KeyValuePair<string, string> pair in (IEnumerable)pairs)
                list.Add(New(textType, pair.Key, pair.Value));
            return list;
        }

        // Minuto a minuto a partir dos blocos do retrato; falha se houver buraco ou sobreposição.
        private static string[] PortraitMinutes(object portrait, string npcId)
        {
            foreach (object npc in Npcs(portrait))
            {
                if ((string)Field(npc, "npcId") != npcId) continue;
                var result = new string[Minutes];
                var covered = new bool[Minutes];
                foreach (object block in (IEnumerable)Field(npc, "blocks"))
                {
                    int start = (int)Field(block, "start"), end = (int)Field(block, "end");
                    string value = Field(block, "activityId") + "|" + (Field(block, "targetId") ?? "-") + "|" + Field(block, "entryId");
                    for (int m = start; m < end; m++)
                    {
                        Assert.IsFalse(covered[m], npcId + " sobreposto às " + m);
                        covered[m] = true;
                        result[m] = value;
                    }
                }
                for (int m = 0; m < Minutes; m++) Assert.IsTrue(covered[m], npcId + " sem bloco às " + m);
                return result;
            }
            Assert.Fail("NPC ausente no retrato: " + npcId);
            return null;
        }

        private static string[] AllNpcIds(object inputs) => ((IEnumerable)Field(inputs, "npcs")).Cast<KeyValuePair<string, string>>()
            .Select(p => ExtractNpcId(p.Value))
            .Where(id => id != null).OrderBy(id => id, StringComparer.Ordinal).ToArray();

        private static string ExtractNpcId(string json)
        {
            var match = System.Text.RegularExpressions.Regex.Match(json, "\"npcId\"\\s*:\\s*\"([^\"]+)\"");
            return match.Success ? match.Groups[1].Value : null;
        }

        private static void AssertMatchesResolver(object inputs, object portrait, int absoluteDay, string weather)
        {
            string[] npcIds = AllNpcIds(inputs);
            Assert.Greater(npcIds.Length, 0);
            foreach (string npcId in npcIds)
            {
                string[] expected = ResolverMinutes(inputs, npcId, absoluteDay, weather);
                string[] actual = PortraitMinutes(portrait, npcId);
                for (int m = 0; m < Minutes; m++)
                    Assert.AreEqual(expected[m], actual[m], npcId + " minuto " + m + " (" + weather + ", dia " + absoluteDay + ")");
            }
        }

        [Test]
        public void BlocksMatchResolverMinuteByMinuteOnWeekdayClear()
        {
            object inputs = RealInputs();
            object portrait = Build(inputs, Context("monday", "clear"));
            AssertMatchesResolver(inputs, portrait, 1, "clear");
        }

        [Test]
        public void BlocksMatchResolverMinuteByMinuteOnSundayWithMarketOverride()
        {
            object inputs = RealInputs();
            object portrait = Build(inputs, Context("sunday", "clear"));
            AssertMatchesResolver(inputs, portrait, 7, "clear");
        }

        [Test]
        public void BlocksMatchResolverMinuteByMinuteOnRain()
        {
            object inputs = RealInputs();
            object portrait = Build(inputs, Context("monday", "rain"));
            AssertMatchesResolver(inputs, portrait, 1, "rain");
        }

        [Test]
        public void RealProjectDataReportsNoProblems()
        {
            object inputs = RealInputs();
            foreach (string day in new[] { "monday", "sunday" })
            {
                object portrait = Build(inputs, Context(day, "clear"));
                var problems = new List<string>();
                foreach (object d in (IEnumerable)Field(portrait, "diagnostics"))
                    problems.Add("raiz: " + Field(d, "code") + " " + Field(d, "message"));
                foreach (object npc in Npcs(portrait))
                    foreach (object d in (IEnumerable)Field(npc, "diagnostics"))
                        problems.Add((string)Field(npc, "npcId") + ": " + Field(d, "code") + " " + Field(d, "message"));
                // Os NPCs do mundo (runtime) não podem ter problema. Os demos usam atividades sem receita
                // (eat, sleep, rest...): o retrato mostra recipe_missing neles, como o validador do Editor.
                foreach (object npc in Npcs(portrait))
                {
                    string npcId = (string)Field(npc, "npcId");
                    if (npcId.StartsWith("world_", StringComparison.Ordinal))
                        Assert.AreEqual(0, ((IEnumerable)Field(npc, "diagnostics")).Cast<object>().Count(), day + " -> " + npcId);
                }
                Assert.That(problems.All(p => p.Contains(" recipe_missing ")), day + " -> " + string.Join(" | ", problems));
            }
        }

        [Test]
        public void StudioBlockHasActionFormFromLibrary()
        {
            // Ivo não tem bloco studio_* nos dados atuais; a agenda de teste usa a ação publicada real.
            const string npc = "{ \"schemaVersion\": 1, \"npcId\": \"fixture_fisher\", \"entries\": [" +
                "{ \"id\": \"pesca\", \"start\": \"07:00\", \"end\": \"09:00\", \"activityId\": \"studio_pescar_lancar\", \"targetId\": \"pier\" }," +
                "{ \"id\": \"casa\", \"start\": \"09:00\", \"end\": \"24:00\", \"activityId\": \"idle\" } ] }";
            object inputs = FixtureInputs(npc);
            object portrait = Build(inputs, Context("monday", "clear"));

            StudioAction action = AssetDatabase.LoadAssetAtPath<StudioActionLibrary>(LibraryPath).Find("00d01a44-e3a4-4ae1-804e-c5349822e788");
            Assert.IsNotNull(action, "ação 00d01a44 ausente da biblioteca");
            double enter = 0, execute = 0, exit = 0;
            for (int i = 0; i < action.SegmentCount; i++)
            {
                StudioActionSegment segment = action.GetSegment(i);
                if (segment.Phase == "enter") enter += segment.DurationSeconds;
                else if (segment.Phase == "exit") exit += segment.DurationSeconds;
                else execute += segment.DurationSeconds;
            }

            object block = ((IEnumerable)Field(Npcs(portrait).Cast<object>().First(), "blocks")).Cast<object>().First(b => (string)Field(b, "entryId") == "pesca");
            Assert.AreEqual("ok", (string)Field(block, "recipe"));
            object form = Field(block, "studioAction");
            Assert.IsNotNull(form);
            Assert.AreEqual("00d01a44-e3a4-4ae1-804e-c5349822e788", (string)Field(form, "actionId"));
            Assert.AreEqual(enter, (double)Field(form, "enterSeconds"), 1e-6);
            Assert.AreEqual(execute, (double)Field(form, "iterationSeconds"), 1e-6);
            Assert.AreEqual(exit, (double)Field(form, "exitSeconds"), 1e-6);
            Assert.AreEqual(action.RepeatMode, (string)Field(form, "repeat"));
            Assert.AreEqual("ok", (string)Field(form, "status"));
        }

        [Test]
        public void ContextOutsideAcceptedValuesIsRefusedWithList()
        {
            object inputs = RealInputs();
            string error;
            Assert.IsFalse(TryValidateContext(inputs, Context("funday", "clear"), out error));
            StringAssert.Contains("monday", error);
            StringAssert.Contains("sunday", error);

            Assert.IsFalse(TryValidateContext(inputs, Context("monday", "snow"), out error));
            StringAssert.Contains("rain", error);
            StringAssert.Contains("clear", error);

            Assert.IsFalse(TryValidateContext(inputs, Context("monday", "clear", "flag_inexistente"), out error));
            StringAssert.Contains("demo_secret_meeting_unlocked", error);

            Assert.IsTrue(TryValidateContext(inputs, Context("monday", "rain", "demo_secret_meeting_unlocked"), out error), error);
        }

        private static bool TryValidateContext(object inputs, object context, out string error)
        {
            var args = new object[] { inputs, context, null };
            bool ok = (bool)CallStatic(T(ExporterType), "TryValidateContext", args);
            error = (string)args[2];
            return ok;
        }

        [Test]
        public void RecipeMissingAndGapAreDiagnosedOnTheirBlocks()
        {
            // "eat" existe no catálogo mas não tem receita; 12:00–24:00 não tem agenda (lacuna).
            const string npc = "{ \"schemaVersion\": 1, \"npcId\": \"fixture_gap\", \"entries\": [" +
                "{ \"id\": \"almoco\", \"start\": \"00:00\", \"end\": \"12:00\", \"activityId\": \"eat\", \"targetId\": \"home\" } ] }";
            object portrait = Build(FixtureInputs(npc), Context("monday", "clear"));
            object fixture = Npcs(portrait).Cast<object>().First();
            var codes = ((IEnumerable)Field(fixture, "diagnostics")).Cast<object>().Select(d => (string)Field(d, "code")).ToList();
            CollectionAssert.Contains(codes, "recipe_missing");
            CollectionAssert.Contains(codes, "gap");
            var blocks = ((IEnumerable)Field(fixture, "blocks")).Cast<object>().ToList();
            Assert.AreEqual("missing", (string)Field(blocks[0], "recipe"));
            Assert.AreEqual("fallback", (string)Field(blocks[blocks.Count - 1], "origin"));
        }

        [Test]
        public void OverlapInDataIsRefusedByLoader()
        {
            const string npc = "{ \"schemaVersion\": 1, \"npcId\": \"fixture_overlap\", \"entries\": [" +
                "{ \"id\": \"a\", \"start\": \"00:00\", \"end\": \"12:00\", \"activityId\": \"idle\" }," +
                "{ \"id\": \"b\", \"start\": \"10:00\", \"end\": \"24:00\", \"activityId\": \"idle\" } ] }";
            var exception = Assert.Throws<TargetInvocationException>(() => Build(FixtureInputs(npc), Context("monday", "clear")));
            StringAssert.Contains("sobreposição", exception.InnerException.Message);
        }

        [Test]
        public void RequestFileIsAnsweredOnceAndRemoved()
        {
            object inputs = RealInputs();
            string bridge = Path.Combine(Path.GetTempPath(), "freyja-schedule-day-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(bridge);
            try
            {
                WriteRequest(bridge, Guid.NewGuid().ToString(), DateTime.UtcNow.ToString("o"), "monday", "clear");
                RunHandler(bridge, inputs);
                string response = File.ReadAllText(Path.Combine(bridge, "schedule-day-response.json"));
                StringAssert.Contains("\"status\": \"ok\"", response);
                StringAssert.Contains("\"schemaVersion\": 1", response);
                Assert.IsFalse(File.Exists(Path.Combine(bridge, "schedule-day-request.json")));

                WriteRequest(bridge, Guid.NewGuid().ToString(), DateTime.UtcNow.ToString("o"), "funday", "clear");
                RunHandler(bridge, inputs);
                StringAssert.Contains("\"status\": \"refused\"", File.ReadAllText(Path.Combine(bridge, "schedule-day-response.json")));

                WriteRequest(bridge, Guid.NewGuid().ToString(), DateTime.UtcNow.AddMinutes(-10).ToString("o"), "monday", "clear");
                RunHandler(bridge, inputs);
                StringAssert.Contains("\"status\": \"expired\"", File.ReadAllText(Path.Combine(bridge, "schedule-day-response.json")));
            }
            finally
            {
                Directory.Delete(bridge, true);
            }
        }

        private static void WriteRequest(string bridge, string requestId, string createdAtUtc, string day, string weather)
        {
            File.WriteAllText(Path.Combine(bridge, "schedule-day-request.json"),
                "{ \"requestId\": \"" + requestId + "\", \"createdAtUtc\": \"" + createdAtUtc + "\", \"dayOfWeek\": \"" + day +
                "\", \"weather\": \"" + weather + "\", \"flags\": [] }");
        }

        private static void RunHandler(string bridge, object inputs)
        {
            Type inputsType = T(InputsType);
            Type funcType = typeof(Func<>).MakeGenericType(inputsType);
            Delegate loader = Expression.Lambda(funcType, Expression.Constant(inputs, inputsType)).Compile();
            MethodInfo handler = T(MonitorType).GetMethod("HandleScheduleDayRequest", Flags);
            handler.Invoke(null, new object[] { bridge, loader });
        }
    }
}
