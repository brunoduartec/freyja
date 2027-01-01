using System.Collections.Generic;
using System.IO;
using System.Reflection;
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

        // Rosa e Caio no lugar de Luana, Ivo e Mauro: só depois de Nuno.
        [TestCase(false, false, Step.Nuno)]
        [TestCase(true, false, Step.Harbour)]
        [TestCase(true, true, Step.Done)]
        public void ThePierFamilyAlsoClosesTheWalk(bool boat, bool page, Step expected) =>
            Assert.That(FirstMission.Current(true, boat, false, false, false, page, pierFamily: true), Is.EqualTo(expected));

        [Test]
        public void TheOpeningQuestionHasNoDestinationMarker()
        {
            Assert.That(FirstMission.Objective(Step.Notice), Does.StartWith("Por que ele queria o Breno no barco?").And.Contain("Galpão do cais"));
            Assert.That(FirstMission.Place(Step.Notice), Is.Null);
            for (Step step = Step.Nuno; step < Step.Done; step++)
            {
                Assert.That(FirstMission.Objective(step), Is.Not.Empty, step.ToString());
                Assert.That(FirstMission.Place(step), Is.Not.Empty, step.ToString());
            }
            Assert.That(FirstMission.Objective(Step.Done), Is.Null);
        }

        [TestCase(8f, false, "Rosa e Caio no cais")]
        [TestCase(9f, false, "Caio no largo")]
        [TestCase(12f, true, "Rosa no cais")]
        public void TheChoiceSaysWhereCaioIs(float hour, bool pageDropped, string expected)
        {
            string objective = FirstMission.Objective(Step.Luana, hour, pageDropped);
            Assert.That(objective, Does.Contain(expected).And.Contain("Luana no salão"));
            Assert.That(objective.Contains("Caio"), Is.EqualTo(!pageDropped));
        }

        [Test]
        public void TheObjectiveAndTheMapFollowIvoHome()
        {
            Assert.That(FirstMission.Objective(Step.Ivo, 16.9f), Does.Contain("escadaria"));
            Assert.That(FirstMission.Place(Step.Ivo, 16.9f), Is.EqualTo("Degraus"));
            Assert.That(FirstMission.Objective(Step.Ivo, 17f), Does.Contain("casa dos Batista"));
            Assert.That(FirstMission.Place(Step.Ivo, 17f), Is.EqualTo("Casa dos Batista"));
        }

        [TestCase("Leve o recado a Mauro, na horta.", "Horta")]
        [TestCase("A horta das casas altas, a leste do salão, secou.", "Salão comunitário")]
        [TestCase("Fale com Osvaldo, na cisterna, ou com Bento, na venda.", "Venda|Cisterna")]
        [TestCase("O caminho até a ilhota é pela mina.", "Entrada da mina|Ilhota")]
        [TestCase("O Joaquim da ilhota entende de bicho.", "")]
        [TestCase("Um caminho largo. Venda isso logo.", "")]
        [TestCase(null, "")]
        public void CitedPlacesGetANameOnTheMap(string text, string expected) =>
            Assert.That(string.Join("|", SpokenPlaces.Cited(text)), Is.EqualTo(expected));

        [TestCase("A Luana fica no salão, lá no largo. É subida, claro.", "Salão comunitário")]
        [TestCase("O Artur tá no Armazém do cais, com o registro. Pisa de leve.", "Armazém")]
        [TestCase("Tem um aviso no galpão, gênio. O Nuno anda por ali também.", "Galpão")]
        [TestCase("O Joaquim da ilhota entende de bicho. A Elisa sabe o caminho.", "Ilhota")]
        [TestCase("Marquei “A mala no cais” e “O que Caio viu na mãe” pra você, gênio.", null)]
        [TestCase("Quem anda diferente por aqui? Tirando o Breno.", null)]
        [TestCase("Espera virarem as costas. Depois, pelos fundos até a escola.", "Salão comunitário")]
        public void FriendsPointAtTheFirstPlaceTheyName(string text, string expected) =>
            Assert.That(SpokenPlaces.First(text), Is.EqualTo(expected));

        [Test]
        public void FriendsPointAtTheFirstPersonTheyName()
        {
            var people = new[] { "Caio Marçal", "Rosa Marçal" };
            Assert.That(SpokenPlaces.FirstPerson("A Rosa sabe do Caio.", people), Is.EqualTo(1));
            Assert.That(SpokenPlaces.FirstPerson("Marquei “A mãe de Caio” pra você.", people), Is.EqualTo(-1));
            Assert.That(SpokenPlaces.FirstPerson("Pegada rosa, Nilão. Rosa! Essa eu nunca vi.", people), Is.EqualTo(-1), "a cor, e não a moradora");
        }

        [Test]
        public void ARunawayLizardSaysWhereItWent()
        {
            Assert.That(IslandDialogue.LizardHaunt(2), Does.Contain("cisterna"));
            Assert.That(IslandDialogue.LizardHaunt(3), Does.Contain("horta das casas altas"));
        }

        [Test]
        public void LongerNoticesStayLonger()
        {
            Assert.That(IslandDialogue.NoticeSeconds(null), Is.EqualTo(2.5f));
            Assert.That(IslandDialogue.NoticeSeconds("Pregadas por fora. Preciso de uma alavanca."), Is.GreaterThan(4.5f));
            Assert.That(IslandDialogue.NoticeSeconds(new string('a', 300)), Is.EqualTo(7f));
        }

        [TestCase(false, "Aboard", "LandingRule", false)]
        [TestCase(true, "IvoListed", "BoatDelay", true)]
        public void FirstDiscoveryChangesNunoAndLuana(bool noticeFirst, string nunoClue, string luanaClue, bool helenaFirst)
        {
            var host = new GameObject("Conversa no cais");
            try
            {
                var dialogue = host.AddComponent<IslandDialogue>();
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                FieldInfo Field(string name) => typeof(IslandDialogue).GetField(name, flags);
                object Call(string name, params object[] args) =>
                    typeof(IslandDialogue).GetMethod(name, flags).Invoke(dialogue, args);
                foreach (string anchor in new[] { "nuno", "luana", "ivo" }) Field(anchor).SetValue(dialogue, host.transform);
                Call("Awake");
                var cast = (System.Array)Field("residents").GetValue(dialogue);
                void Talk(int index) => Field("speaker").SetValue(dialogue, cast.GetValue(index));
                void Ask(int index) => Call("SelectTopic", Call("AvailableTopic", index));
                void Read() => dialogue.RegisterObservedClue("E01", "Aviso", "Cais", "Ivo Batista");

                dialogue.RegisterRescue();
                dialogue.RegisterRescue();
                var notes = (System.Collections.IList)Field("notebook").GetValue(dialogue);
                string Kind(int i) => notes[i].GetType().GetField("Kind").GetValue(notes[i]).ToString();
                Assert.That(notes, Has.Count.EqualTo(2));
                Assert.That(Kind(0), Is.EqualTo("Observação"));
                Assert.That(Kind(1), Is.EqualTo("Depoimento"));
                if (noticeFirst) Read();
                Talk(0);
                Ask(0);
                Assert.That(dialogue.HasEntry(nunoClue), Is.True);
                Assert.That(dialogue.MissionStep, Is.EqualTo(Step.Nuno));
                Ask(0);
                Assert.That(notes, Has.Count.EqualTo(noticeFirst ? 4 : 3));
                if (helenaFirst)
                {
                    Talk(1);
                    Ask(1);
                    Talk(2);
                    Assert.That(Call("AvailableTopic", 2), Is.Null, "Falta perguntar pelo próximo barco");
                    Talk(0);
                }
                Ask(1);
                Assert.That(dialogue.HasEntry("NextBoat"), Is.True);
                Assert.That(dialogue.MissionStep, Is.EqualTo(helenaFirst ? Step.Ivo : Step.Luana));
                if (!noticeFirst) Read();
                Talk(1);
                Ask(0);
                Assert.That(dialogue.HasEntry(luanaClue), Is.True);
                if (!helenaFirst)
                {
                    Talk(2);
                    Assert.That(Call("AvailableTopic", 2), Is.Null, "Falta a notícia de Helena");
                    Talk(1);
                    Ask(1);
                }
                Assert.That(dialogue.MissionStep, Is.EqualTo(Step.Ivo));
                Talk(2);
                Ask(2);
                Assert.That(dialogue.HasEntry("IvoDeparture"), Is.True);
            }
            finally { Object.DestroyImmediate(host); }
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
