using System.Collections.Generic;
using Freyja.Prototype.Cinematics;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    public sealed class CampaignTests
    {
        private const string Artur = "Artur Marçal", Rosa = "Rosa Marçal", Nuno = "Nuno Pires", Rita = "Rita Nogueira";

        [SetUp, TearDown]
        public void ArturIsTheWrittenCase() => Campaign.Cast(Artur);

        [Test]
        public void TheFirstDayDrawsFourSuspectsAndNeverRepeats()
        {
            var random = new System.Random(3);
            var seen = new HashSet<string>();
            string before = Campaign.Possessed(1);
            for (int i = 0; i < 60; i++)
            {
                string now = Campaign.Draw(random);
                Assert.That(now, Is.Not.EqualTo(before));
                Assert.That(Campaign.Possessed(1), Is.EqualTo(now));
                seen.Add(before = now);
            }
            Assert.That(seen, Is.EquivalentTo(new[] { Artur, Rosa, Nuno, Rita }));
            Assert.That(Campaign.Possessed(2), Is.EqualTo("Luana Batista"));
            Assert.That(Campaign.Possessed(3), Is.EqualTo("Ivo Batista"));
            Assert.Throws<System.ArgumentException>(() => Campaign.Cast("Joaquim Neves"));
        }

        [TestCase(Rosa, "Caio Marçal", "CaioOnRosa", Artur, "ArturOnRosa")]
        [TestCase(Rosa, "Dalva Seixas", "DalvaOnRosa", "Caio Marçal", "CaioOnRosa")]
        [TestCase(Nuno, "Rita Nogueira", "NunoNumbers", "Lídia Pires", "LidiaOnNuno")]
        [TestCase(Nuno, "Lídia Pires", "LidiaOnNuno", "Bia Pires", "BiaOnNuno")]
        [TestCase(Rita, "Joana Nogueira", "JoanaOnRita", "Marina Costa", "MarinaOnRita")]
        [TestCase(Rita, "Luana Batista", "LuanaOnRita", "Joana Nogueira", "JoanaOnRita")]
        public void TheSameRecordsProveOnlyTheOneWhoIsPossessed(string who, string sourceA, string a, string sourceB, string b)
        {
            var pieces = new[] { (sourceA, a), (sourceB, b) };
            foreach (string suspect in Campaign.Suspects)
            {
                Campaign.Cast(suspect);
                Assert.That(Campaign.Cures(1, who, false), Is.EqualTo(suspect == who), suspect);
                Assert.That(Campaign.Sustained(who, pieces), Is.False, "só conversa é palpite");
                Assert.That(Confrontations.Verdict(a, b), suspect == who || a == "JoanaOnRita" ? Is.EqualTo(Confrontations.Supports) : Is.Not.EqualTo(Confrontations.Supports), suspect);
            }
        }

        [Test]
        public void EverySuspectHasACureAndSomeoneElseToLose()
        {
            foreach (string suspect in Campaign.Suspects)
            {
                Campaign.Cast(suspect);
                var script = Resources.Load<CinematicScript>("Cinematics/" + CampaignDirector.CureOf(1));
                Assert.That(script, Is.Not.Null, suspect);
                Assert.That(script.Notes.Source, Is.EqualTo(suspect));
                Assert.That(NotebookTitles.ById, Contains.Key(script.Notes.Id));
                string victim = Campaign.DrawVictim(1, new HashSet<string>(), new System.Random(1));
                Assert.That(victim, Is.Not.EqualTo(suspect));
            }
            Assert.That(CampaignDirector.CureOf(2), Is.EqualTo("M05_CuraDeLuana"));
        }

        [TestCase(1, "Artur Marçal", false, true)]
        [TestCase(1, "Rosa Marçal", false, false)]
        [TestCase(1, "Luana Batista", false, false)]
        [TestCase(2, "Luana Batista", false, true)]
        [TestCase(3, "Ivo Batista", false, true)]
        [TestCase(1, "Artur Marçal", true, false)]
        [TestCase(4, "Ivo Batista", false, false)]
        public void OnlyThePossessedOfTheDayIsCured(int day, string resident, bool cured, bool expected) =>
            Assert.That(Campaign.Cures(day, resident, cured), Is.EqualTo(expected));

        [Test]
        public void DeliveryNeedsAThingAndASpeechFromDifferentOrigins()
        {
            var rosa = ("Rosa Marçal", "RosaCrossedNames");
            var caio = ("Caio Marçal", "CaioSentAway");
            var sheet = ("Folha no cais", "E11");
            var strips = ("Cesto de papéis", "ArturTiras");
            Assert.That(Campaign.Sustained("Artur Marçal", new[] { sheet, caio }), Is.True);
            Assert.That(Campaign.Sustained("Artur Marçal", new[] { rosa, caio, strips }), Is.True);
            Assert.That(Campaign.Reason("Artur Marçal", new[] { rosa, caio, strips }), Is.EqualTo("Rosa e uma folha em tiras"));
            Assert.That(Campaign.Sustained("Artur Marçal", new[] { rosa, caio }), Is.False, "só conversa");
            Assert.That(Campaign.Sustained("Artur Marçal", new[] { sheet, strips }), Is.False, "só coisas");
            Assert.That(Campaign.Sustained("Artur Marçal", new[] { caio, ("Caio Marçal", "CaioAdmits") }), Is.False, "Caio duas vezes");
            Assert.That(Campaign.Sustained("Artur Marçal", new[] { sheet, ("Artur Marçal", "SunsetWarning") }), Is.False, "a própria pessoa não conta");
            Assert.That(Campaign.Sustained("Rosa Marçal", new[] { sheet, caio }), Is.False, "as peças falam de Artur");
            Assert.That(Campaign.Sustained("Artur Marçal", null), Is.False);
        }

        // Registros que citam Artur sem mostrar nada de errado com ele.
        [TestCase("Nuno Pires", "NextBoat")]
        [TestCase("Luana Batista", "LandingRule")]
        [TestCase("Contagem", "RescueCount")]
        [TestCase("Caio Marçal", "CaioTired")]
        public void NamingThePersonIsNotASign(string source, string id) =>
            Assert.That(Campaign.Sustained("Artur Marçal", new[] { ("Folha no cais", "E11"), (source, id) }), Is.False);

        [TestCase("Luana Batista", "Sara Faria", "SaraOnLuana", "Helena Batista", "HelenaAdmits", false)]
        [TestCase("Luana Batista", "Caderno no quarto", "LuanaManha", "Helena Batista", "HelenaAdmits", true)]
        [TestCase("Luana Batista", "Etiqueta de mesa", "M05_Etiqueta", "Quadro da sala", "LuanaQuadro", false)]
        [TestCase("Luana Batista", "Etiqueta de mesa", "M05_Etiqueta", "Escuta no largo", "M05_Voz", true)]
        [TestCase("Luana Batista", "Janela da sala", "C11", "Escuta no largo", "M05_Voz", false)]
        [TestCase("Luana Batista", "Sara Faria", "SaraOnLuana", "Helena Batista", "HelenaCovers", false)]
        [TestCase("Ivo Batista", "Helena Batista", "HelenaOnIvo", "Luana Batista", "LuanaAdmits", false)]
        [TestCase("Ivo Batista", "Berço no quarto", "IvoBerco", "Luana Batista", "LuanaAdmits", true)]
        [TestCase("Ivo Batista", "Ivo Batista", "C13", "Mala no cais", "IvoMala", false)]
        [TestCase("Ivo Batista", "Ivo Batista", "C13", "Osvaldo Seixas", "OsvaldoOnIvo", true)]
        [TestCase("Ivo Batista", "Helena Batista", "HelenaOnIvo", "Luana Batista", "LuanaCovers", false)]
        public void LaterDaysHaveTheirOwnSigns(string resident, string sourceA, string a, string sourceB, string b, bool expected) =>
            Assert.That(Campaign.Sustained(resident, new[] { (sourceA, a), (sourceB, b) }), Is.EqualTo(expected));

        [TestCase(10f, 11.25f)]
        [TestCase(17.5f, 18f)]
        public void WrongDeliveryCostsTimeUntilSunset(float hour, float expected) =>
            Assert.That(Campaign.AfterWrongDelivery(hour, 18f), Is.EqualTo(expected).Within(1e-4f));

        [TestCase("E11", "RosaCrossedNames", Confrontations.Supports)]
        [TestCase("RosaCrossedNames", "E11", Confrontations.Supports)]
        [TestCase("CaioTired", "E11", Confrontations.Contradicts)]
        [TestCase("NunoNumbers", "LidiaOnNuno", Confrontations.Contradicts)]
        [TestCase("DalvaOnRosa", "CaioOnRosa", Confrontations.Contradicts)]
        [TestCase("C11", "OsvaldoHeardIvo", Confrontations.Contradicts)]
        [TestCase("LuanaCovers", "HelenaOnIvo", Confrontations.Contradicts)]
        [TestCase("E11", "NextBoat", Confrontations.Nothing)]
        [TestCase("E11", "E11", Confrontations.Nothing)]
        public void ConfrontingConcludesOnlyAuthoredPairs(string a, string b, string expected) =>
            Assert.That(Confrontations.Verdict(a, b), Is.EqualTo(expected));

        [Test]
        public void SignsAndPairsPointToRealRecords()
        {
            // Escritos por cenas, por objetos e pelas mortes; o resto tem título no caderno.
            var scenes = new HashSet<string> { "E11", "M05_Etiqueta", "C11", "C13", "morte_1", "morte_2", "morte_3" };
            foreach (string id in Campaign.Signs) Assert.That(scenes.Contains(id) || NotebookTitles.ById.ContainsKey(id), Is.True, id);
            foreach (string id in Confrontations.Records) Assert.That(scenes.Contains(id) || NotebookTitles.ById.ContainsKey(id), Is.True, id);
        }

        [Test]
        public void TheLastPageTellsHowEachDayEnded()
        {
            string mixed = Campaign.Reckoning(new Dictionary<int, bool> { [1] = true, [3] = false }, new[] { "Clara Faria" });
            Assert.That(mixed, Is.EqualTo("Dia 1: Artur voltou a si. Eu sabia por quê.\nDia 2: não descobri a tempo quem não estava em si.\n" +
                "Dia 3: Ivo voltou a si. Foi palpite.\nClara morreu."));
            Assert.That(mixed, Does.Not.Contain("Luana"));
            Assert.That(Campaign.Reckoning(new Dictionary<int, bool>(), new[] { "Raul Marçal", "Clara Faria", "Mauro Neves" }),
                Does.EndWith("Raul, Clara e Mauro morreram."));
            Assert.That(Campaign.Reckoning(new Dictionary<int, bool>(), new string[0]), Does.EndWith("Ninguém morreu."));
        }

        [Test]
        public void TheLastPageNamesTheReasonsAndTheAdmittedGuess()
        {
            string page = Campaign.Reckoning(new Dictionary<int, bool> { [1] = true, [3] = false }, new string[0],
                new Dictionary<int, string> { [1] = "uma folha rasgada e Caio" }, new HashSet<int> { 3 });
            Assert.That(page, Does.StartWith("Dia 1: Artur voltou a si. Uma folha rasgada e Caio me fizeram ver."));
            Assert.That(page, Does.Contain("Foi palpite, e eu contei isso a ele."));
        }

        [Test]
        public void OnlyNiloKnowsWhoItWas()
        {
            string page = Campaign.Reckoning(new Dictionary<int, bool> { [1] = true }, new[] { "Clara Faria" }, known: day => day == 2);
            Assert.That(page, Does.Contain("Dia 2: não deu tempo. Foi Luana, e só eu sei."));
            Assert.That(page, Does.Contain("Dia 3: não descobri a tempo quem não estava em si."));
            // O título não entrega o nome.
            Assert.That(NotebookTitles.Of(Campaign.Scream(2), "Uma voz ao pôr do sol"), Is.EqualTo("Uma voz sem dono"));
        }

        [TestCase(16.4f, false, false)]
        [TestCase(16.5f, false, true)]
        [TestCase(17.5f, false, true)]
        [TestCase(17.5f, true, false)]
        [TestCase(18f, false, false)]
        public void TheCallLastsFromLateAfternoonToSunset(float hour, bool cured, bool expected) =>
            Assert.That(SecretMeeting.Calls(hour, cured), Is.EqualTo(expected));

        [Test]
        public void EveryKnifeNamesItsOwnKitchen()
        {
            var facts = new HashSet<string>();
            foreach (string killer in Campaign.Killers)
            {
                Assert.That(KnifeMarks.Fact(killer), Does.Contain(killer.Split(' ')[0]), killer);
                Assert.That(facts.Add(KnifeMarks.Fact(killer)), Is.True, killer);
                Assert.That(KnifeMarks.Lines(killer).Length, Is.EqualTo(3));
            }
            Assert.That(facts.Count, Is.EqualTo(Campaign.Suspects.Length + Campaign.LastDay - 1));
            foreach (string victim in Campaign.Victims) Assert.That(Campaign.Killers, Does.Not.Contain(victim));
        }

        [TestCase(8f, 0)]
        [TestCase(12f, 1)]
        [TestCase(14.9f, 1)]
        [TestCase(15f, 2)]
        [TestCase(18f, 0)]
        [TestCase(2f, 0)]
        public void TheSignsGrowWithTheDay(float hour, int stage) => Assert.That(PossessionSigns.StageAt(hour), Is.EqualTo(stage));

        [Test]
        public void TheFitsGetLongerAndCloser()
        {
            var (early, wait) = PossessionSigns.Fit(1);
            var (late, rest) = PossessionSigns.Fit(2);
            Assert.That(late, Is.GreaterThan(early));
            Assert.That(rest, Is.LessThan(wait));
        }

        [TestCase("M02_Faca", true)]
        [TestCase("M02_FacaVista", false)]
        public void TheKnifeSceneCutsBeforeTheBlow(string id, bool hidden)
        {
            var script = Resources.Load<CinematicScript>("Cinematics/" + id);
            Assert.That(script, Is.Not.Null);
            float When(CinematicScript.Move kind) => System.Array.Find(script.Beats, beat => beat.Kind == kind).Start;
            Assert.That(When(CinematicScript.Move.Scream), Is.GreaterThan(When(CinematicScript.Move.Tremble)));
            Assert.That(System.Array.Exists(script.Sounds, sound => sound.Key == "Grito" && sound.Start == When(CinematicScript.Move.Scream)), Is.True);
            CinematicScript.Beat stab = System.Array.Find(script.Beats, beat => beat.Kind == CinematicScript.Move.Stab);
            // A mão desce em 0,22 s: a tela já está preta antes de ela chegar.
            Assert.That(script.Duration, Is.InRange(stab.Start + stab.Seconds, stab.Start + stab.Seconds + .15f));
            Assert.That(System.Array.Exists(script.Beats, beat => beat.Kind == CinematicScript.Move.Shroud), Is.EqualTo(hidden));
            // Sem ter visto, nada na cena diz quem é.
            Assert.That(System.Array.Exists(script.Lines, line => line.Text.Contains("{possuido}")), Is.EqualTo(!hidden));
            foreach (CinematicScript.Prop prop in script.Props) Assert.That(prop.Prefab, Is.Not.Null);
            foreach (CinematicScript.Sound sound in script.Sounds) Assert.That(Freyja.Audio.FreyjaAudio.Clip(sound.Key), Is.Not.Null, sound.Key);
        }

        [Test]
        public void EveryHouseRefusesAndEveryCuredPersonForgives()
        {
            var houses = new Dictionary<string, string[]>
            {
                ["Marçal"] = new[] { "Artur Marçal", "Rosa Marçal", "Caio Marçal", "Raul Marçal", "Nina Marçal" },
                ["Pires"] = new[] { "Nuno Pires", "Lídia Pires", "Bia Pires" },
                ["Nogueira"] = new[] { "Rita Nogueira", "Bento Nogueira", "Joana Nogueira" },
                ["Batista"] = new[] { "Helena Batista", "Ivo Batista", "Luana Batista" }
            };
            foreach (string cured in Missions.Grudges.Healed)
            {
                Assert.That(Missions.Grudges.Forgiveness(cured), Is.Not.Null, cured);
                foreach (string person in houses[Campaign.HouseOf(cured)])
                    Assert.That(Missions.Grudges.Refusal(person, cured), Is.Not.Null, person + " sobre " + cured);
            }
        }

        [Test]
        public void VictimsAreAliveAndRunOut()
        {
            var random = new System.Random(7);
            for (int day = 1; day <= Campaign.LastDay; day++)
            {
                var dead = new HashSet<string>();
                for (int i = 0; i < 3; i++)
                {
                    string victim = Campaign.DrawVictim(day, dead, random);
                    Assert.That(victim, Is.Not.Null.And.Not.EqualTo(Campaign.Possessed(day)).And.Not.EqualTo("Joaquim Neves"));
                    Assert.That(dead.Add(victim), Is.True);
                }
                Assert.That(Campaign.DrawVictim(day, dead, random), Is.Null);
            }
            Assert.That(Campaign.DrawVictim(4, new HashSet<string>(), random), Is.Null);
        }

        [Test]
        public void SceneWaitsForItsDayAndMarks()
        {
            var trigger = new CinematicScript.Trigger { Also = new[] { "hoje_2" }, Unless = "cura_2", FromHour = 9f, ToHour = 17f };
            Assert.That(trigger.IsSet, Is.True);
            bool Met(float hour, params string[] marks) => trigger.Met(Vector3.zero, null, hour, new HashSet<string>(marks));
            Assert.That(Met(10f), Is.False);
            Assert.That(Met(10f, "hoje_2"), Is.True);
            Assert.That(Met(8f, "hoje_2"), Is.False);
            Assert.That(Met(10f, "hoje_2", "cura_2"), Is.False);
        }

        [Test]
        public void EveryScriptIsWhole()
        {
            foreach (CinematicScript script in Resources.LoadAll<CinematicScript>("Cinematics"))
            {
                Assert.That(script.Id, Is.EqualTo(script.name));
                Assert.That(script.Live || script.Shots.Length > 0, Is.True, script.Id);
                foreach (CinematicScript.Prop prop in script.Props) Assert.That(prop.Prefab, Is.Not.Null, script.Id);
                foreach (CinematicScript.Line line in script.Lines)
                    Assert.That(line.Start + line.Seconds, Is.LessThanOrEqualTo(script.Duration + .01f), script.Id + ": " + line.Text);
                foreach (CinematicScript.Beat beat in script.Beats)
                {
                    Assert.That(System.Array.Exists(script.Actors, actor => actor.Role == beat.Role), Is.True, script.Id + ": " + beat.Role);
                    if (beat.Kind is CinematicScript.Move.Clip or CinematicScript.Move.Walk or CinematicScript.Move.Leap)
                        Assert.That(beat.Clip, Is.Not.Null, script.Id + ": " + beat.Role + " " + beat.Start);
                }
            }
        }
    }
}
