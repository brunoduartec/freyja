using System.Collections.Generic;
using System.IO;
using System.Linq;
using Freyja.NpcScheduling;
using Freyja.SmartObjects;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    public sealed class CrabHuntTests
    {
        private const string Data = "Assets/_Project/NpcScheduling/Data/";
        private static readonly Vector2 Exposed = new Vector2(5f, 9f), Buried = new Vector2(2.5f, 5f);

        [Test]
        public void FifthCatchInTimeStopsTheClock()
        {
            var challenge = new CrabChallenge(5, 60f);
            Assert.That(challenge.Catch(), Is.False, "Antes do aceite nada conta");
            Assert.That(challenge.Start(), Is.True);
            Assert.That(challenge.Caught, Is.Zero);
            for (int i = 1; i <= 4; i++)
            {
                challenge.Tick(10f);
                Assert.That(challenge.Catch(), Is.True);
                Assert.That(challenge.Caught, Is.EqualTo(i));
                Assert.That(challenge.Current, Is.EqualTo(CrabChallenge.Stage.Running));
            }
            Assert.That(challenge.Catch(), Is.True);
            Assert.That(challenge.Current, Is.EqualTo(CrabChallenge.Stage.Full));
            Assert.That(challenge.Tick(100f), Is.False, "O tempo parou na quinta captura");
            Assert.That(challenge.Remaining, Is.EqualTo(20f).Within(.001f));
            Assert.That(challenge.Catch(), Is.False, "A sexta não conta");
            Assert.That(challenge.Caught, Is.EqualTo(5));
        }

        [Test]
        public void TimeOutWithFourAllowsAnotherTryFromZero()
        {
            var challenge = new CrabChallenge(5, 60f);
            challenge.Start();
            for (int i = 0; i < 4; i++) challenge.Catch();
            Assert.That(challenge.Tick(59.9f), Is.False);
            Assert.That(challenge.Tick(.2f), Is.True, "Avisa uma vez");
            Assert.That(challenge.Tick(1f), Is.False);
            Assert.That(challenge.Current, Is.EqualTo(CrabChallenge.Stage.Waiting));
            Assert.That(challenge.Deliver(), Is.False, "Quatro não valem o chapéu");
            Assert.That(challenge.Misses, Is.EqualTo(1));
            Assert.That(challenge.Start(), Is.True);
            Assert.That(challenge.Caught, Is.Zero);
            Assert.That(challenge.Remaining, Is.EqualTo(60f));
        }

        [Test]
        public void HatIsGivenOnce()
        {
            var challenge = new CrabChallenge(5, 60f);
            challenge.Start();
            Assert.That(challenge.Start(), Is.False, "Aceitar de novo não zera a tentativa");
            for (int i = 0; i < 5; i++) challenge.Catch();
            Assert.That(challenge.Start(), Is.False);
            Assert.That(challenge.Deliver(), Is.True);
            Assert.That(challenge.Deliver(), Is.False);
            Assert.That(challenge.Start(), Is.False, "Depois da troca não há nova tentativa");
        }

        [Test]
        public void CrabCyclesThroughEveryPhaseInOrder()
        {
            var cycle = new CrabCycle(1, Exposed, Buried, 0f);
            Assert.That(cycle.Phase, Is.EqualTo(CrabPhase.Buried));
            Assert.That(cycle.Showing, Is.False);
            var seen = new List<CrabPhase> { cycle.Phase };
            var lasted = new List<float> { 0f };
            for (float time = 0f; time < 40f; time += .02f)
            {
                cycle.Advance(.02f);
                Assert.That(cycle.Depth, Is.InRange(0f, 1f));
                if (cycle.Phase != seen[seen.Count - 1])
                {
                    seen.Add(cycle.Phase);
                    lasted.Add(0f);
                }
                lasted[lasted.Count - 1] += .02f;
            }
            Assert.That(seen.Count, Is.GreaterThan(8));
            for (int i = 1; i < seen.Count; i++)
                Assert.That((int)seen[i], Is.EqualTo(((int)seen[i - 1] + 1) % 4));
            for (int i = 1; i < seen.Count - 1; i++)
            {
                if (seen[i] == CrabPhase.Exposed) Assert.That(lasted[i], Is.InRange(Exposed.x - .05f, Exposed.y + .05f));
                if (seen[i] == CrabPhase.Buried) Assert.That(lasted[i], Is.InRange(Buried.x - .05f, Buried.y + .05f));
            }
        }

        [Test]
        public void GroupStaysOutOfStep()
        {
            CrabCycle[] group = Enumerable.Range(0, 9).Select(i => new CrabCycle(243 + i, Exposed, Buried, i * .381966f)).ToArray();
            int fewest = group.Length, most = 0;
            for (float time = 0f; time < 120f; time += .1f)
            {
                foreach (CrabCycle crab in group) crab.Advance(.1f);
                int showing = group.Count(crab => crab.Showing);
                fewest = Mathf.Min(fewest, showing);
                most = Mathf.Max(most, showing);
            }
            Assert.That(fewest, Is.GreaterThanOrEqualTo(2), "Sempre há o que pegar");
            Assert.That(most, Is.GreaterThan(fewest));
        }

        [Test]
        public void SignalSendsTheBoyToTheBeachByDay()
        {
            ScheduleTextDocument Read(string path) => new ScheduleTextDocument(path, File.ReadAllText(Data + path));
            var resolver = new ScheduleResolver(ScheduleDataLoader.Load(new ScheduleDataDocuments(File.ReadAllText(Data + "activities.json"),
                new List<ScheduleTextDocument>(),
                new List<ScheduleTextDocument> { Read("npcs/world_integration/world_tomas_faria.json") },
                new List<ScheduleTextDocument> { Read("overrides/world_caranguejos_tomas.json") })).Data);
            CrabHuntSettings settings = Settings;
            var signal = new WorldContextSnapshot("clear", new Dictionary<string, bool> { [settings.Flag] = true });
            string Target(int hour, WorldContextSnapshot world) =>
                resolver.Resolve("world_tomas_faria", new GameTimeSnapshot(1, hour * 60, 0), world).Intent.TargetId;
            Assert.That(Target(12, new WorldContextSnapshot("clear", null)), Is.EqualTo("vida_bola"));
            Assert.That(Target(6, signal), Is.EqualTo(settings.Place));
            Assert.That(Target(18, signal), Is.EqualTo(settings.Place));
            Assert.That(Target(19, signal), Is.Not.EqualTo(settings.Place));
            Assert.That(settings.LastHour, Is.LessThan(19f));
        }

        [Test]
        public void MissionAssetsAreReady()
        {
            CrabHuntSettings settings = Settings;
            Assert.That(settings.Goal, Is.EqualTo(5));
            SmartObject place = Resources.Load<GameObject>("IslandWorkplaces").GetComponentsInChildren<SmartObject>(true)
                .Single(point => point.ObjectId == settings.Place);
            Assert.That(place.Slots.Any(slot => slot.SupportsActivity("studio_amarrar") && slot.Approach != null), Is.True);
            Assert.That(Resources.Load<CrabColony>("Animals/IslandCrabs"), Is.Not.Null);
            foreach (string picture in new[] { "InventoryHat", "CrabCounter", "PlantaDosMineiros" })
            {
                var texture = Resources.Load<Texture2D>("IslandUI/" + picture);
                Assert.That(texture, Is.Not.Null, picture);
                Assert.That(texture.isReadable, Is.True, picture);
            }
            Assert.That(Freyja.Audio.FreyjaAudio.Clip(CrabHunt.Music), Is.Not.Null);

            var head = new GameObject("Cabeça");
            try
            {
                GameObject hat = settings.PutHatOn(head.transform);
                Assert.That(hat, Is.Not.Null);
                Assert.That(hat.GetComponentInChildren<Renderer>().sharedMaterial.mainTexture, Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(head);
            }
        }

        [TestCase(5, "cinco")]
        [TestCase(12, "doze")]
        [TestCase(45, "quarenta e cinco")]
        [TestCase(60, "sessenta")]
        [TestCase(120, "120")]
        public void LinesSpellTheirNumbers(int number, string expected) =>
            Assert.That(CrabHunt.Spell(number), Is.EqualTo(expected));

        [TestCase(60, "1:00")]
        [TestCase(9, "0:09")]
        public void ClockReadsMinutesAndSeconds(int seconds, string expected) =>
            Assert.That(CrabCounter.Clock(seconds), Is.EqualTo(expected));

        private static CrabHuntSettings Settings
        {
            get
            {
                var settings = Resources.Load<CrabHuntSettings>("CrabHunt");
                Assert.That(settings, Is.Not.Null);
                return settings;
            }
        }
    }
}
