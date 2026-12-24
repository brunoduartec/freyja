using System.Collections.Generic;
using System.IO;
using Freyja.Environment;
using Freyja.NpcScheduling;
using Freyja.Prototype.Cinematics;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    public sealed class WorldEventTests
    {
        private const string Data = "Assets/_Project/NpcScheduling/Data/";

        [TestCase(6f, 25f, 7f)]
        [TestCase(6f, 300f, 18f)]
        [TestCase(18f, 4f, 19f)]
        [TestCase(17f, 29f, 19f)]
        [TestCase(5f, 29f, 7f)]
        [TestCase(23f, 8f, 1f)]
        public void DayRunsSlowerThanNight(float from, float seconds, float expected) =>
            Assert.That(CoastalDayNight.Advance(from, seconds, 25f, 4f), Is.EqualTo(expected).Within(.001f));

        [Test]
        public void EventWaitsForTheSceneAndItsHours()
        {
            var happening = Resources.Load<WorldEvent>("WorldEvents/E02_CaioNaHorta");
            Assert.That(happening, Is.Not.Null);
            Assert.That(happening.Starts(false, false, 12f), Is.False);
            Assert.That(happening.Starts(true, true, 12f), Is.False);
            Assert.That(happening.Starts(true, false, 12f), Is.True);
            Assert.That(happening.Starts(true, false, 19.5f), Is.False);
        }

        [Test]
        public void SignalSendsCaioToTheGardenUntilSeven()
        {
            ScheduleTextDocument Read(string path) => new ScheduleTextDocument(path, File.ReadAllText(Data + path));
            ResolvedScheduleData data = ScheduleDataLoader.Load(new ScheduleDataDocuments(File.ReadAllText(Data + "activities.json"),
                new List<ScheduleTextDocument>(),
                new List<ScheduleTextDocument> { Read("npcs/world_integration/world_caio_marcal.json") },
                new List<ScheduleTextDocument> { Read("overrides/world_e02_caio_horta.json") })).Data;
            var resolver = new ScheduleResolver(data);
            var signal = new WorldContextSnapshot("clear", new Dictionary<string, bool> { ["e02_caio_horta"] = true });
            string Target(int hour, WorldContextSnapshot world) =>
                resolver.Resolve("world_caio_marcal", new GameTimeSnapshot(1, hour * 60, 0), world).Intent.TargetId;
            Assert.That(Target(12, new WorldContextSnapshot("clear", null)), Is.EqualTo("vida_embarque"));
            Assert.That(Target(12, signal), Is.EqualTo("vida_lagarto"));
            Assert.That(Target(18, signal), Is.EqualTo("vida_lagarto"));
            Assert.That(Target(19, signal), Is.EqualTo("front_B1_posto_2"));
        }
    }
}
