using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Freyja.NpcScheduling.Execution;
using Freyja.NpcScheduling.Unity;
using Freyja.SmartObjects;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.NpcScheduling.Tests
{
    /// <summary>Um ofício por morador, sem bandos (spec 245).</summary>
    public sealed class CraftWorkplaceTests
    {
        private const string Data = "Assets/_Project/NpcScheduling/Data/", FarmPlan = "Assets/_Project/Data/Roca245/roca.json";
        private const string Family = "vida_familia", Watering = "vida_roca_mudas";
        private const int Morning = 8 * 60, Evening = 18 * 60;
        private static readonly string[] Classroom = { "vida_aluno", "vida_bia", "vida_aluna", "vida_lousa" };
        // Lara e Breno esperam a viagem deles e não têm ofício.
        private static readonly string[] Visitors = { "world_amiga_coral", "world_amigo_verde" };

        [Serializable] private sealed class Agenda { public string npcId; public Shift[] entries; }
        [Serializable] private sealed class Shift
        {
            public string start, end, activityId, targetId;
            public int From => Minutes(start);
            public int To => Minutes(end);
            public bool IsWork => activityId.StartsWith("studio_", StringComparison.Ordinal);
            private static int Minutes(string time) => int.Parse(time.Substring(0, 2)) * 60 + int.Parse(time.Substring(3));
        }
        [Serializable] private sealed class Farm { public float x, z, width, depth, height; public FarmItem[] items; }
        [Serializable] private sealed class FarmItem { public string name; public float x, z, scale; }

        private static List<Agenda> ReadAgendas() => Directory.GetFiles(Data + "npcs/world_integration", "world_*.json")
            .Select(file => JsonUtility.FromJson<Agenda>(File.ReadAllText(file))).ToList();

        [Test]
        public void EachResidentKeepsToOneCraft()
        {
            foreach (Agenda agenda in ReadAgendas().Where(agenda => !Visitors.Contains(agenda.npcId)))
            {
                int posts = agenda.entries.Where(shift => shift.IsWork).Select(shift => shift.targetId).Distinct().Count();
                // A enfermeira visita duas casas. É a única que roda por ofício.
                Assert.That(posts, Is.LessThanOrEqualTo(agenda.npcId == "world_ines_costa" ? 3 : 2), agenda.npcId);
                bool talks = agenda.entries.Any(shift => shift.activityId == "studio_conversar");
                Assert.That(talks, Is.EqualTo(agenda.npcId == "world_ivo" || agenda.npcId == "world_helena"), agenda.npcId);
            }
        }

        [Test]
        public void NobodyChangesPostInAPack()
        {
            var changes = ReadAgendas().SelectMany(agenda => agenda.entries.Skip(1).Select(shift => (shift.From, agenda.npcId)))
                .Where(change => change.From >= Morning && change.From <= Evening).GroupBy(change => change.From);
            foreach (var minute in changes) Assert.That(minute.Count(), Is.LessThanOrEqualTo(2), minute.Key + ": " + string.Join(", ", minute.Select(change => change.npcId)));
        }

        [Test]
        public void NoMoreThanFourWorkTogetherOutsideClass()
        {
            Dictionary<string, Vector3> places = ReadPlaces();
            List<Agenda> agendas = ReadAgendas();
            for (int minute = Morning; minute <= Evening; minute++)
            {
                var working = agendas.Select(agenda => (agenda.npcId, shift: agenda.entries.First(shift => shift.From <= minute && minute < shift.To)))
                    .Where(item => item.shift.IsWork).ToList();
                foreach (var one in working.Where(item => !Classroom.Contains(item.shift.targetId)))
                {
                    Vector3 here = places[one.shift.targetId];
                    var near = working.Where(other => IsNear(here, places[other.shift.targetId])).ToList();
                    if (near.Count(other => Classroom.Contains(other.shift.targetId)) > 1) continue;
                    Assert.That(near.Count, Is.LessThanOrEqualTo(4), minute / 60 + "h" + minute % 60 + ": " + string.Join(", ", near.Select(other => other.npcId)));
                }
            }
        }

        [Test]
        public void EveryWorkplaceHasItsCraftAndPieces()
        {
            WorkplaceCatalog.Document catalog = WorkplaceCatalog.Read();
            var kit = Resources.Load<GameObject>("Oficios/Pecas");
            Assert.That(kit, Is.Not.Null);
            var points = Resources.Load<GameObject>("IslandWorkplaces").transform;
            Assert.That(catalog.posts.Select(place => place.id), Is.Unique);
            foreach (Workplace place in catalog.posts)
            {
                Assert.That(place.activities, Is.Not.Empty, place.id);
                if (!string.IsNullOrEmpty(place.from)) Assert.That(points.Find(place.from), Is.Not.Null, place.id);
                // Regar já era um bom clipe e segue nele.
                if (place.id == Watering) continue;
                Assert.That(CraftLibrary.TryFindWork(place.id, out _), Is.True, place.id + " sem gesto");
            }
            foreach (WorkplacePiece piece in catalog.pieces)
            {
                Assert.That(catalog.posts.Any(place => place.id == piece.post), Is.True, piece.post);
                Assert.That(kit.transform.Find(piece.name), Is.Not.Null, piece.name);
                Assert.That(piece.scale, Is.GreaterThan(0f), piece.name);
            }
        }

        [Test]
        public void FarmFitsItsFieldAndLeavesRoomToWork()
        {
            var farm = JsonUtility.FromJson<Farm>(File.ReadAllText(FarmPlan));
            var kit = Resources.Load<GameObject>("Oficios/Pecas");
            Assert.That(farm.items.Count(item => item.name.StartsWith("Leira")), Is.GreaterThanOrEqualTo(90), "a roça encolheu");
            foreach (FarmItem item in farm.items)
            {
                Assert.That(kit.transform.Find(item.name), Is.Not.Null, item.name);
                Assert.That(Mathf.Abs(item.x), Is.LessThan(farm.width * .5f + .6f), item.name);
                Assert.That(Mathf.Abs(item.z), Is.LessThan(farm.depth * .5f + .6f), item.name);
            }
            foreach (Workplace place in WorkplaceCatalog.Read().posts.Where(place => place.id.StartsWith("vida_roca_")))
            {
                Assert.That(place.y, Is.EqualTo(farm.height).Within(.01f), place.id);
                foreach (FarmItem row in farm.items.Where(item => item.name.StartsWith("Leira")))
                {
                    float x = Mathf.Abs(place.x - 400f - farm.x - row.x), z = Mathf.Abs(place.z - farm.z - row.z);
                    Assert.That(x < 1f && z < .40f, Is.False, place.id + " em cima de " + row.name);
                }
            }
        }

        [Test]
        public void MauroWaitsAtHomeForTheFirstMission()
        {
            var agendas = Resources.LoadAll<TextAsset>("Agendas");
            var mauro = new ScheduleTextDocument("mauro", File.ReadAllText(Data + "npcs/world_integration/world_mauro_neves.json"));
            ResolvedScheduleData data = ScheduleDataLoader.Load(new ScheduleDataDocuments(File.ReadAllText(Data + "activities.json"),
                new List<ScheduleTextDocument>(), new List<ScheduleTextDocument> { mauro },
                agendas.Select(asset => new ScheduleTextDocument(asset.name, asset.text)).ToList())).Data;
            var resolver = new ScheduleResolver(data);
            var signal = new WorldContextSnapshot("clear", new Dictionary<string, bool> { ["m01_mauro_horta"] = true });
            string Target(WorldContextSnapshot world) => resolver.Resolve("world_mauro_neves", new GameTimeSnapshot(1, 10 * 60, 0), world).Intent.TargetId;
            Assert.That(Target(new WorldContextSnapshot("clear", null)), Is.EqualTo("vida_roca_leiras"));
            Assert.That(Target(signal), Is.EqualTo("vida_horta"));
        }

        /// <summary>Gesto publicado para tocar uma vez dura o turno, e o fim do turno pede a saída em vez de cancelar.</summary>
        [Test]
        public void CraftLastsForTheWholeShift()
        {
            var intent = new ActivityIntent("npc", "studio_plantar", "", 1, 8 * 60, 10 * 60, 1, default, "teste", "turno", null);
            var recipe = new ActivityRecipe { ActivityId = "studio_plantar", Steps = new List<ActivityStep> { new ActivityStep { Action = "play_animation", Animation = "studio:gesto" } } };
            foreach (bool lasts in new[] { true, false })
            {
                var bench = new Bench { Lasts = lasts };
                var execution = new ActivityExecution("turno", intent, recipe, false, bench, null);
                execution.Tick(0, new GameTimeSnapshot(1, 9 * 60, 0));
                Assert.That(bench.Stops, Is.Zero, "ainda no turno");
                execution.Tick(60, new GameTimeSnapshot(1, 10 * 60, 0));
                Assert.That(bench.Stops, Is.EqualTo(lasts ? 1 : 0));
                execution.Tick(61, new GameTimeSnapshot(1, 10 * 60, 0));
                Assert.That(execution.State, Is.EqualTo(lasts ? ActivityState.Completed : ActivityState.Cancelled));
            }
        }

        /// <summary>Quem sai com uma caixa, um cesto ou a maleta precisa ter o destino dela no turno seguinte.</summary>
        [Test]
        public void EveryLoadGoesToTheNextPost()
        {
            var trips = new HashSet<string>();
            foreach (Agenda agenda in ReadAgendas())
                for (int i = 1; i < agenda.entries.Length; i++)
                    trips.Add(agenda.entries[i - 1].targetId + ">" + agenda.entries[i].targetId);
            var document = JsonUtility.FromJson<CraftLibrary.Document>(Resources.Load<TextAsset>("Oficios/gestos").text);
            var loads = new HashSet<string>();
            foreach (CraftMotion motion in document.motions.Where(motion => !string.IsNullOrEmpty(motion.carries)))
            {
                loads.Add(motion.carries);
                Assert.That(CraftLibrary.TryGet(motion.carries, out _), Is.True, motion.carries);
                Assert.That(document.posts.Any(post => post.craft == motion.id && trips.Contains(post.post + ">" + motion.carriesTo)), Is.True,
                    motion.id + " leva " + motion.carries + " a " + motion.carriesTo);
            }
            Assert.That(loads, Is.EquivalentTo(document.motions.Select(motion => motion.id).Where(id => id.StartsWith("leva_", StringComparison.Ordinal))));
        }

        /// <summary>No posto ou levando carga, toda mão chega ao lugar pedido e nenhum punho dobra além do que um braço de verdade faz.</summary>
        [Test]
        public void HandsReachTheWorkWithoutBentWrists()
        {
            const float Rate = 12f, Slack = 5f, Reach = .02f;
            List<CraftHandMeter.Reading> hands = CraftHandMeter.Read((motion, _) => Enumerable.Range(0, (int)(motion.seconds * Rate)).Select(frame => frame / Rate)).ToList();
            Assert.That(hands.Select(hand => hand.Npc).Distinct().Count(), Is.GreaterThanOrEqualTo(27));
            List<CraftHandMeter.Reading> loaded = CraftHandMeter.ReadCarrying(8).ToList();
            Assert.That(loaded.Select(hand => hand.Craft).Distinct().Count(), Is.GreaterThanOrEqualTo(3));
            hands.AddRange(loaded);
            var bent = hands.Where(hand => hand.Excess > Slack).OrderByDescending(hand => hand.Excess).ToList();
            Assert.That(bent.Count, Is.Zero, string.Join("\n", bent.Take(8)));
            var astray = hands.Where(hand => hand.Miss > Reach).OrderByDescending(hand => hand.Miss).ToList();
            Assert.That(astray.Count, Is.Zero, string.Join("\n", astray.Take(8)));
        }

        // Um posto que só termina o gesto quando alguém pede.
        private sealed class Bench : IActivityPorts, IActivityStopPorts, IActivityLastingPorts
        {
            public bool Lasts;
            public int Stops;
            public IList<ActivityCandidate> FindTargets(string targetId, string capability, string npcId) => new List<ActivityCandidate>();
            public IList<string> FindWaypoints(string regionId, string npcId) => new List<string>();
            public bool TryReserve(ActivityCandidate candidate, string npcId, string executionId, out string token) { token = null; return false; }
            public bool IsReservationValid(string token, string npcId, string executionId) => true;
            public bool Occupy(string token, string npcId, string executionId) => true;
            public bool Release(string token, string npcId, string executionId) => true;
            public ActivityOperation Begin(string action, string npcId, string executionId, string targetId, string point, string animation, double now) =>
                new ActivityOperation("gesto", action, targetId, point, animation, now);
            public ActivityOperationResult Poll(ActivityOperation operation, string npcId, string executionId, double now) =>
                Stops > 0 ? ActivityOperationResult.Succeeded() : ActivityOperationResult.Running;
            public bool Cancel(ActivityOperation operation, string npcId, string executionId, double now) => true;
            public bool RequiresScheduleEnd(string animation) => false;
            public bool RequestStop(ActivityOperation operation, string npcId, string executionId, double now) { Stops++; return true; }
            public bool LastsUntilStop(ActivityOperation operation) => Lasts;
        }

        private static bool IsNear(Vector3 a, Vector3 b) => Mathf.Abs(a.y - b.y) < 3f && new Vector2(a.x - b.x, a.z - b.z).magnitude <= 6f;

        private static Dictionary<string, Vector3> ReadPlaces()
        {
            var places = new Dictionary<string, Vector3>();
            foreach (SmartObject point in Resources.Load<GameObject>("IslandWorkplaces").GetComponentsInChildren<SmartObject>(true))
                if (point.Slots.Count > 0) places[point.name] = point.Slots[0].Pose.position;
            foreach (Workplace place in WorkplaceCatalog.Read().posts)
                places[place.id] = string.IsNullOrEmpty(place.from) ? place.Position : places[place.from];
            // Marido e mulher conversam em casa, no mesmo ponto.
            Assert.That(places.ContainsKey(Family), Is.True);
            return places;
        }
    }
}
