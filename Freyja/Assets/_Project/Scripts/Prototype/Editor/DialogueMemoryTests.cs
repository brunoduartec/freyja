using System.Linq;
using System.Reflection;
using Freyja.Prototype.Cinematics;
using NUnit.Framework;
using UnityEngine;
using Line = Freyja.Prototype.Cinematics.CinematicScript.Line;

namespace Freyja.Prototype.Tests
{
    public class DialogueMemoryTests
    {
        private const string Nuno = "Nuno Pires";
        private const string Caio = "Caio Marçal";

        [Test]
        public void IntroductionAndFollowUpArePersonalAndOncePerGame()
        {
            var memory = new DialogueMemory();
            foreach (string name in KnownFaces.Notes.Keys)
            {
                if (name == "Lara" || name == "Breno")
                    Assert.IsFalse(memory.Introduce(name));
                else
                    Assert.IsTrue(memory.Introduce(name));
                Assert.IsFalse(memory.Introduce(name));
                Assert.AreEqual("A rede", memory.Once(name, "A rede"));
                Assert.IsNull(memory.Once(name, "A rede"));
                Assert.AreEqual("A mesa", memory.Once(name, "A mesa"));
                Assert.IsNull(memory.Once(name, "A rede"));
            }
            Assert.IsTrue(new DialogueMemory().Introduce(Nuno));
        }

        [TestCase("M01_DiscussaoNoCais", Nuno)]
        [TestCase("M01_RedeDeCelina", "Rosa Marçal")]
        [TestCase("M02_LagartoRosa", Caio)]
        [TestCase("M04_Joaquim", "Joaquim Neves")]
        [TestCase("M05_TrintaEUm", "Bento Nogueira")]
        [TestCase("M08_Segredo", "Joaquim Neves")]
        public void OnlyAVisibleIntroductionCounts(string id, string name)
        {
            var script = Resources.Load<CinematicScript>("Cinematics/" + id);
            var memory = new DialogueMemory();
            Line[] lines = memory.ForScene(id, script.Lines);
            var intro = lines.Single(l => l.Introduces == name);
            Assert.LessOrEqual(intro.Start + intro.Seconds, script.Duration);
            foreach (var line in lines.Where(l => l.Introduces == null))
                Assert.IsTrue(line.Start + line.Seconds <= intro.Start || line.Start >= intro.Start + intro.Seconds, id);
            Assert.That(intro.Text, Does.Contain(name.Split(' ')[0]));
            if (name == Nuno) Assert.That(intro.Speaker, Is.EqualTo("Artur"));
            Assert.IsTrue(script.Lines.All(l => l.Introduces == null));
            Assert.IsFalse(memory.Known(name));
            memory.Witness(intro, intro.Start - .1f);
            memory.Witness(intro, script.Duration);
            Assert.IsFalse(memory.Known(name), "Cena pulada");
            memory.Witness(intro, intro.Start + .65f);
            Assert.IsFalse(memory.Introduce(name));
            Assert.IsFalse(memory.ForScene(id, script.Lines).Any(l => l.Introduces == name));
        }

        [Test]
        public void EveryVillagerGivesTheirNameOnceAndFriendsAlreadyKnowNilo()
        {
            var host = new GameObject("Vozes");
            try
            {
                var dialogue = host.AddComponent<IslandDialogue>();
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                var type = typeof(IslandDialogue);
                foreach (string name in new[] { "nuno", "ivo", "luana" })
                {
                    Transform anchor = new GameObject(name).transform;
                    anchor.SetParent(host.transform);
                    type.GetField(name, flags).SetValue(dialogue, anchor);
                }
                type.GetMethod("Awake", flags).Invoke(dialogue, null);
                object Call(string method, params object[] args) => type.GetMethod(method, flags).Invoke(dialogue, args);
                foreach (string name in KnownFaces.Notes.Keys)
                {
                    object resident = Call("FindResident", name);
                    Assert.IsNotNull(resident, name);
                    string Open() => (string)Call("OpenExchange", resident);
                    var first = Open();
                    if (name is "Lara" or "Breno") Assert.That(first, Does.Not.Contain("Sou"));
                    else Assert.That(first, Does.Contain(name.Split(' ')[0]), name);
                    Assert.IsEmpty(Open(), name);
                    Assert.IsEmpty(Open(), name);
                }
                var faces = (KnownFaces)type.GetField("faces", flags).GetValue(dialogue);
                Assert.IsEmpty(faces.All, "Ouvir uma apresentação, por si só, não registra uma visita");
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void APreviousIntroductionSurvivesTheRescueRecordAndNotebook()
        {
            var host = new GameObject("Registro do cais");
            try
            {
                var dialogue = host.AddComponent<IslandDialogue>();
                dialogue.RegisterRescue();
                Assert.IsFalse(dialogue.Memory.Known("Artur Marçal"));
                dialogue.Memory.Introduce("Artur Marçal");
                dialogue.RegisterRescue();
                Assert.IsFalse(dialogue.Memory.Introduce("Artur Marçal"));
                Assert.IsTrue(dialogue.Memory.Introduce(Nuno));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void FollowingTheColdLunchClosesBothLeadsAndKeepsTheTestimony()
        {
            var host = new GameObject("Marmita");
            try
            {
                var dialogue = host.AddComponent<IslandDialogue>();
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                var type = typeof(IslandDialogue);
                object Call(string method, params object[] args) => type.GetMethod(method, flags).Invoke(dialogue, args);
                foreach (string field in new[] { "nuno", "ivo", "luana" }) type.GetField(field, flags).SetValue(dialogue, host.transform);
                Call("Awake");
                var scene = Resources.Load<CinematicScript>("Cinematics/" + LunchErrand.Scene);
                dialogue.RegisterScene(scene.Notes);
                Assert.IsTrue(dialogue.HasLead("TiraAzul"));
                var paper = Object.Instantiate(scene.Left.Prefab, host.transform);
                paper.Scene = scene.Id;
                paper.NextStep = "Pergunte a Luana.";
                dialogue.RegisterReading(paper);
                Assert.IsFalse(dialogue.HasLead("TiraAzul"));
                Assert.IsTrue(dialogue.HasLead("E01b"));
                var luana = Call("FindResident", "Luana Batista");
                type.GetField("speaker", flags).SetValue(dialogue, luana);
                var topics = (System.Array)luana.GetType().GetField("Topics").GetValue(luana);
                var cold = topics.Cast<object>().Single(t => (string)t.GetType().GetField("Clue").GetValue(t) == "E01b");
                Call("SelectTopic", cold);
                Assert.IsTrue(dialogue.HasEntry("ColdLunch"));
                Assert.IsFalse(dialogue.HasLead("E01b"));
            }
            finally { Object.DestroyImmediate(host); }
        }

        // O menu não pode entregar quem é (spec 252): as mesmas perguntas, uma resposta só para cada, em toda partida.
        [Test]
        public void TheMenuNeverTellsWhoIsPossessed()
        {
            var host = new GameObject("Mesmas perguntas");
            try
            {
                var dialogue = host.AddComponent<IslandDialogue>();
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
                var type = typeof(IslandDialogue);
                object Call(string method, params object[] args) => type.GetMethod(method, flags).Invoke(dialogue, args);
                foreach (string field in new[] { "nuno", "ivo", "luana" })
                {
                    Transform anchor = new GameObject(field).transform;
                    anchor.SetParent(host.transform);
                    type.GetField(field, flags).SetValue(dialogue, anchor);
                }
                Call("Awake");
                var director = host.AddComponent<CinematicDirector>();
                var campaign = host.AddComponent<CampaignDirector>();
                typeof(CinematicDirector).GetProperty("Campaign", flags).SetValue(director, campaign);
                type.GetField("cinematics", flags).SetValue(dialogue, director);
                director.MarkPlayed(Campaign.Today(1));
                foreach (string id in new[] { "RescueCount", "VillageBelief", "DalvaOnRosa", "NunoNumbers", "LuanaOnRita", "CaioTired", "RosaCrossedNames", "E11" })
                    dialogue.RegisterObservedClue(id, "Teste", "Cais", id);
                string first = null;
                foreach (string suspect in Campaign.Suspects)
                {
                    Campaign.Cast(suspect);
                    var offered = new System.Collections.Generic.List<string>();
                    foreach (string name in new[] { "Artur Marçal", "Rosa Marçal", "Caio Marçal", "Nuno Pires", "Lídia Pires", "Bia Pires", "Rita Nogueira", "Joana Nogueira", "Marina Costa", "Luana Batista", "Joaquim Neves", "Dalva Seixas" })
                    {
                        var resident = Call("FindResident", name);
                        type.GetField("speaker", flags).SetValue(dialogue, resident);
                        foreach (object topic in (System.Array)resident.GetType().GetField("Topics").GetValue(resident))
                            if ((bool)Call("IsAvailable", topic)) offered.Add(name + ": " + topic.GetType().GetField("Question").GetValue(topic));
                    }
                    Assert.That(offered, Is.Unique, suspect);
                    string menu = string.Join("\n", offered.OrderBy(line => line));
                    Assert.That(menu, Is.EqualTo(first ??= menu), suspect);
                }
            }
            finally
            {
                Campaign.Cast("Artur Marçal");
                Object.DestroyImmediate(host);
            }
        }

        [TestCase(3, true)]
        [TestCase(4, false)]
        public void TheEpilogueDropsSubjectsThatNoLongerHold(int day, bool offered)
        {
            var host = new GameObject("Quarto dia");
            try
            {
                var dialogue = host.AddComponent<IslandDialogue>();
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
                var type = typeof(IslandDialogue);
                object Call(string method, params object[] args) => type.GetMethod(method, flags).Invoke(dialogue, args);
                foreach (string field in new[] { "nuno", "ivo", "luana" })
                {
                    // O elenco sai do pai do ponto de Nuno.
                    Transform anchor = new GameObject(field).transform;
                    anchor.SetParent(host.transform);
                    type.GetField(field, flags).SetValue(dialogue, anchor);
                }
                Call("Awake");
                var director = host.AddComponent<CinematicDirector>();
                var campaign = host.AddComponent<CampaignDirector>();
                typeof(CampaignDirector).GetProperty("Day").SetValue(campaign, day);
                typeof(CinematicDirector).GetProperty("Campaign", flags).SetValue(director, campaign);
                type.GetField("cinematics", flags).SetValue(dialogue, director);
                director.MarkPlayed(Campaign.Today(day));
                director.MarkPlayed(Campaign.Cure(2));
                bool Offers(string person, string question)
                {
                    var resident = Call("FindResident", person);
                    type.GetField("speaker", flags).SetValue(dialogue, resident);
                    var topics = (System.Array)resident.GetType().GetField("Topics").GetValue(resident);
                    var topic = topics.Cast<object>().Single(t => (string)t.GetType().GetField("Question").GetValue(t) == question);
                    return (bool)Call("IsAvailable", topic);
                }
                Assert.AreEqual(offered, Offers("Artur Marçal", "Você sempre conta quem desembarca?"));
                Assert.AreEqual(offered, Offers("Lara", "Você ouviu o que a Luana disse?"));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void InesRemembersMarinaWithoutLeavingAnUnanswerableQuestion(bool metYesterday)
        {
            var host = new GameObject("Visita");
            try
            {
                var dialogue = host.AddComponent<IslandDialogue>();
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                var type = typeof(IslandDialogue);
                object Call(string method, params object[] args) => type.GetMethod(method, flags).Invoke(dialogue, args);
                var anchor = new GameObject("Inês Costa").transform;
                anchor.SetParent(host.transform);
                type.GetField("nuno", flags).SetValue(dialogue, anchor);
                Call("Awake");
                var ines = Call("FindResident", "Inês Costa");
                string Open() => (string)Call("OpenExchange", ines);
                if (metYesterday) Assert.That(Open(), Does.Contain("vocês três"));

                var director = host.AddComponent<CinematicDirector>();
                var campaign = host.AddComponent<CampaignDirector>();
                typeof(CampaignDirector).GetProperty("Day").SetValue(campaign, 2);
                var dead = (System.Collections.Generic.HashSet<string>)typeof(CampaignDirector).GetField("dead", flags).GetValue(campaign);
                dead.Add("Marina Costa");
                typeof(CinematicDirector).GetProperty("Campaign", flags).SetValue(director, campaign);
                type.GetField("cinematics", flags).SetValue(dialogue, director);
                dialogue.RegisterDeath("Marina Costa", 1);
                dialogue.AddLead(IslandDialogue.LossLead, IslandDialogue.VisitAfter("Marina Costa").Value.Lead);
                Call("RefreshNurseVisit");
                Assert.IsTrue(dialogue.HasLead(IslandDialogue.LossLead));
                Assert.IsTrue(dialogue.HouseClosed("Casa dos Seixas"));
                string greeting = Open();
                Assert.That(greeting, Does.Contain("janela").And.Not.Contain("?"));
                Assert.AreEqual(!metYesterday, greeting.StartsWith("Inês."));
                Assert.IsFalse(dialogue.HasLead(IslandDialogue.LossLead));
                Assert.IsFalse((bool)Call("CanChat", "Inês Costa"));
                Assert.IsEmpty(Open());
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void MentionOrAbsentActorDoesNotIntroduceAnyone()
        {
            var memory = new DialogueMemory();
            memory.Witness(new Line { Speaker = "Rosa", Text = "Pergunta ao Caio.", Seconds = 3 }, 1f);
            Assert.IsEmpty(memory.ForScene("M02_LagartoRosa", new Line[0]));
            Assert.IsTrue(memory.Introduce(Caio));
        }
    }
}
