using System.Collections.Generic;
using System.IO;
using Freyja.NpcScheduling;
using Freyja.Prototype.Cinematics;
using NUnit.Framework;
using UnityEngine;
using Step = Freyja.Prototype.FirstMission.Step;

namespace Freyja.Prototype.Tests
{
    public sealed class FirstMissionTests
    {
        private const string Data = "Assets/_Project/NpcScheduling/Data/";

        // Aviso, Nuno, Luana, Ivo, Mauro e folha rasgada.
        [TestCase(false, false, false, false, false, false, Step.Notice)]
        [TestCase(true, false, false, false, false, false, Step.Nuno)]
        [TestCase(true, true, false, false, false, false, Step.Luana)]
        [TestCase(true, true, true, false, false, false, Step.Ivo)]
        [TestCase(true, true, true, true, false, false, Step.Mauro)]
        [TestCase(true, true, true, true, true, false, Step.Harbour)]
        [TestCase(true, true, true, true, true, true, Step.Done)]
        // Fora de ordem: Luana antes de Nuno, tudo antes do aviso e a folha vista no meio da volta.
        [TestCase(true, false, true, false, false, false, Step.Nuno)]
        [TestCase(false, true, true, true, true, false, Step.Notice)]
        [TestCase(true, true, true, false, false, true, Step.Ivo)]
        public void StepFollowsWhatThePlayerKnows(bool notice, bool boat, bool helena, bool departure, bool message,
            bool page, Step expected) =>
            Assert.That(FirstMission.Current(notice, boat, helena, departure, message, page), Is.EqualTo(expected));

        [Test]
        public void EveryStepHasObjectiveAndPlace()
        {
            for (Step step = Step.Notice; step < Step.Done; step++)
            {
                Assert.That(FirstMission.Objective(step), Is.Not.Empty, step.ToString());
                Assert.That(FirstMission.Place(step), Is.Not.Empty, step.ToString());
            }
            Assert.That(FirstMission.Objective(Step.Done), Is.Null);
        }

        [Test]
        public void FinishingTheWalkBringsTheTornPageForward()
        {
            CinematicScript.Trigger start = Resources.Load<CinematicScript>("Cinematics/M02_FolhaRasgada").Start;
            var played = new HashSet<string> { FirstMission.WalkDone };
            Assert.That(start.Due(9.5f, played), Is.False, "sem a discussão no cais");
            played.Add("M01_DiscussaoNoCais");
            Assert.That(start.Due(9.5f, played), Is.True);
            Assert.That(start.Met(Vector3.zero, "Armazém do cais", 9.5f, played), Is.True, "Artur trabalha lá dentro");
            Assert.That(start.Due(5f, played), Is.False, "madrugada");
            Assert.That(start.Due(15.5f, played), Is.False, "depois da janela");
            played.Remove(FirstMission.WalkDone);
            Assert.That(start.Due(9.5f, played), Is.False);
            Assert.That(start.Due(11.5f, played), Is.True);
        }

        [Test]
        public void SignalSendsLaraToTheSquareEarly()
        {
            ScheduleTextDocument Read(string path) => new ScheduleTextDocument(path, File.ReadAllText(Data + path));
            ResolvedScheduleData data = ScheduleDataLoader.Load(new ScheduleDataDocuments(File.ReadAllText(Data + "activities.json"),
                new List<ScheduleTextDocument>(),
                new List<ScheduleTextDocument> { Read("npcs/world_integration/world_amiga_coral.json") },
                new List<ScheduleTextDocument> { Read("overrides/world_m01_lara_guia.json") })).Data;
            var resolver = new ScheduleResolver(data);
            var signal = new WorldContextSnapshot("clear", new Dictionary<string, bool> { ["m01_lara_guia"] = true });
            string Target(int hour, WorldContextSnapshot world) =>
                resolver.Resolve("world_amiga_coral", new GameTimeSnapshot(1, hour * 60, 0), world).Intent.TargetId;
            Assert.That(Target(8, new WorldContextSnapshot("clear", null)), Is.EqualTo("vida_visitantes"));
            Assert.That(Target(8, signal), Is.EqualTo("vida_vizinha"));
            Assert.That(Target(12, signal), Is.EqualTo("vida_vizinha"));
        }
    }
}
