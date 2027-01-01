using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Freyja.NpcScheduling;
using Freyja.Prototype.Missions;
using NUnit.Framework;
using Hint = Freyja.Prototype.CompanionHints.Hint;
using Known = Freyja.Prototype.CompanionHints.Known;
using Line = Freyja.Prototype.CompanionHints.Line;
using Mood = Freyja.Prototype.Missions.LureMission.Mood;
using Step = Freyja.Prototype.FirstMission.Step;

namespace Freyja.Prototype.Tests
{
    public sealed class CompanionHintsTests
    {
        private const string Data = "Assets/_Project/NpcScheduling/Data/";

        private static Known Searching() => new Known { Mission = Step.Done, Hour = 12f, FirstDay = true, PageDropped = true };

        // Toda combinação do que Nilo pode saber no primeiro dia, na M02.
        private static IEnumerable<Known> EverySearch()
        {
            for (int bits = 0; bits < 1 << 10; bits++)
            {
                bool Bit(int index) => (bits & 1 << index) != 0;
                Known known = Searching();
                known.PageRead = Bit(0);
                known.RosaOnNames = Bit(1);
                known.CaioOnNames = Bit(2);
                known.RosaOnGarden = Bit(3);
                known.Trail = Bit(4);
                known.CaioOnLizard = Bit(5);
                known.Carrying = Bit(6);
                known.Escaped = Bit(7);
                known.Cured = Bit(8);
                known.RosaAfterCure = Bit(9);
                yield return known;
            }
        }

        private static IEnumerable<Known> Everything()
        {
            for (Step step = Step.Notice; step < Step.Done; step++)
                foreach (float hour in new[] { 8f, 17.5f })
                    yield return new Known { Mission = step, Hour = hour, FirstDay = true };
            yield return new Known { Mission = Step.Luana, Hour = 10f, FirstDay = true, SeekingWedge = true };
            yield return new Known { Mission = Step.Ivo, Hour = 10f, FirstDay = true, CarryingLunch = true };
            foreach (Known known in EverySearch()) yield return known;
            foreach (Known searching in EverySearch())
            {
                Known known = searching;
                known.AskJoaquim = true;
                yield return known;
            }
            yield return new Known { Mission = Step.Done, Hour = 12f, Lead = "O lagarto foi visto perto da cisterna." };
            yield return new Known { Mission = Step.Done, Hour = 12f };
        }

        private static IEnumerable<Line> Lines(Hint hint) => hint.Remarks.Append(hint.Direction);

        [Test]
        public void EverySituationHasSomethingToSay()
        {
            foreach (Known known in Everything())
            {
                Hint hint = CompanionHints.For(known);
                Assert.That(hint.Remarks, Is.Not.Empty, hint.Key);
                foreach (Line line in Lines(hint))
                {
                    Assert.That(line.Speaker, Is.EqualTo(CompanionHints.Lara).Or.EqualTo(CompanionHints.Breno), hint.Key);
                    Assert.That(line.Text, Is.Not.Empty.And.Length.LessThanOrEqualTo(64), hint.Key);
                }
                if (hint.Quiet || hint.Key.StartsWith("caderno")) continue;
                Assert.That(hint.Remarks.Length, Is.EqualTo(2), hint.Key + ": as falas espontâneas se alternam");
                Assert.That(Lines(hint).Select(line => line.Text), Is.Unique, hint.Key);
            }
        }

        [Test]
        public void MissionHintsFollowTheObjective()
        {
            string Direction(Step step, float hour = 10f) =>
                CompanionHints.For(new Known { Mission = step, Hour = hour, FirstDay = true, PageDropped = true, PageRead = true }).Direction.Text;
            // Mesmo com a folha já lida, a volta pela ilha vem primeiro, como no caderno.
            Assert.That(Direction(Step.Notice), Does.Contain("galpão"));
            Assert.That(Direction(Step.Nuno), Does.Contain("Nuno"));
            Assert.That(Direction(Step.Luana), Does.Contain("salão"));
            Assert.That(Direction(Step.Ivo), Does.Contain("escadaria"));
            Assert.That(Direction(Step.Ivo, 17f), Does.Contain("em casa"));
            Assert.That(Direction(Step.Mauro), Does.Contain("horta"));
            Assert.That(Direction(Step.Harbour), Does.Contain("Armazém do cais"));
            Assert.That(Direction(Step.Harbour, CompanionHints.ArturMovesAt), Does.Contain("cordas"));
        }

        [Test]
        public void TheWedgeLeadsToTheGardenOnlyWhileTheChoiceIsOpen()
        {
            Hint Seeking(Step step) => CompanionHints.For(new Known { Mission = step, Hour = 10f, FirstDay = true, SeekingWedge = true });
            Assert.That(Seeking(Step.Luana).Direction.Text, Does.Contain("horta"));
            Assert.That(Lines(Seeking(Step.Luana)).Any(line => line.Text.Contains("Luana")), Is.True, "o outro caminho segue lembrado");
            Assert.That(Seeking(Step.Ivo).Key, Is.EqualTo("ivo"));
        }

        [TestCase("Píer", "vida_carga", "píer")]
        [TestCase("Armazém do cais", "vida_carga", "caixas")]
        [TestCase("Armazém do cais", "vida_lista", "lista")]
        [TestCase("Cais", "vida_carga", "Armazém")]
        [TestCase("Casa dos Pires", null, "Casa dos Pires")]
        public void NunoDirectionsFollowHisPositionEvenBeforeNine(string place, string task, string detail)
        {
            var known = new Known { Mission = Step.Nuno, Hour = 8f, FirstDay = true, Nuno = (place, task) };
            Hint hint = CompanionHints.For(known);
            Assert.IsTrue(hint.DirectionFirst);
            Assert.That(hint.Direction.Text, Does.Contain(detail).And.Contain("casaco vermelho").And.Contain("Nuno"));
            Assert.LessOrEqual(hint.Direction.Text.Length, 64);
            Assert.That(hint.Remarks[0].Text, Does.Contain("Artur"));
            known.PatrolNear = true;
            Assert.That(CompanionHints.For(known).Key, Is.EqualTo("patrulha"));
        }

        [Test]
        public void SearchHintsFollowWhatNiloFound()
        {
            Known known = Searching();
            string Direction() => CompanionHints.For(known).Direction.Text;
            Assert.That(Direction(), Does.Contain("chão"));
            known.PageRead = true;
            Assert.That(Direction(), Does.Contain("Rosa").And.Contain("Caio"));
            known.RosaOnNames = true;
            Assert.That(Direction(), Does.Contain("Rosa"));
            known.RosaOnGarden = true;
            Assert.That(Direction(), Does.Contain("horta"));
            known.CaioOnLizard = true;
            Assert.That(Direction(), Does.Contain("pega"));
            known.Carrying = true;
            Assert.That(Direction(), Does.Contain("folha"));
            known.Carrying = false;
            known.Escaped = true;
            Assert.That(Direction(), Does.Contain("voltou"));
            known.Escaped = false;
            known.Cured = true;
            Assert.That(Direction(), Does.Contain("Rosa"));
            known.RosaAfterCure = true;
            Assert.That(CompanionHints.For(known).Quiet, Is.True);
        }

        [Test]
        public void StartingByTheGardenStillLeadsToTheEvidence()
        {
            Known known = Searching();
            known.Trail = true;
            Assert.That(CompanionHints.For(known).Direction.Text, Does.Contain("Caio"));
            known.Carrying = true;
            Assert.That(CompanionHints.For(known).Direction.Text, Does.Contain("folha no chão"));
            known.PageRead = true;
            Assert.That(CompanionHints.For(known).Direction.Text, Does.Contain("ouve a Rosa"));
            known.CaioOnNames = true;
            Assert.That(CompanionHints.For(known).Direction.Text, Does.Contain("você escolhe"));
        }

        [Test]
        public void HuntFollowsTheFruitAndAnimalEvenWithoutCaio()
        {
            Known known = Searching();
            known.Trail = true;
            known.Own = CompanionHints.Make("outra", CompanionHints.Says("Lara", "Outro assunto."));
            foreach (var (state, carrying, placed, close, direction) in new[]
            {
                (Mood.Hidden, false, false, false, "Mauro"),
                (Mood.Hidden, true, false, false, "horta"),
                (Mood.Hidden, false, true, true, "Afasta"),
                (Mood.Hidden, false, true, false, "Espera"),
                (Mood.Coming, false, true, false, "começar a comer"),
                (Mood.Eating, false, true, true, "por trás"),
                (Mood.Watching, false, true, true, "parado"),
                (Mood.Fleeing, false, true, true, "voltar"),
                (Mood.Fleeing, true, false, false, "horta")
            })
            {
                known.Garden = LureMission.HuntHint(state, carrying, placed, close);
                foreach (bool heard in new[] { false, true })
                {
                    known.CaioOnLizard = heard;
                    Hint hint = CompanionHints.For(known);
                    Assert.That(hint.Direction.Text, Does.Contain(direction), hint.Key);
                    Assert.That(hint.Remarks.Length, Is.EqualTo(2));
                    foreach (Line line in Lines(hint)) Assert.That(line.Text, Does.Not.Contain("Caio").And.Length.LessThanOrEqualTo(64));
                }
            }
        }

        [Test]
        public void CaptureAndDawnRetireTheBaitHint()
        {
            Known known = Searching();
            known.Garden = LureMission.HuntHint(Mood.Eating, false, true, true);
            known.Carrying = true;
            Assert.That(CompanionHints.For(known).Direction.Text, Does.Contain("folha"));
            known.Carrying = false;
            known.Escaped = true;
            Assert.That(CompanionHints.For(known).Direction.Text, Does.Contain("voltou"));
            known.Escaped = false;
            known.FirstDay = false;
            known.Lead = "O lagarto foi visto perto da cisterna.";
            Assert.That(CompanionHints.For(known).Direction.Text, Is.EqualTo(known.Lead));
        }

        [Test]
        public void NobodyNamesThePossessedWhileThereIsAChoice()
        {
            foreach (Known known in EverySearch())
            {
                if (known.Cured) continue;
                Hint hint = CompanionHints.For(known);
                foreach (Line line in Lines(hint)) Assert.That(line.Text, Does.Not.Contain("Artur"), hint.Key);
            }
        }

        [Test]
        public void JoaquimIsPointedOutUntilSomeoneIsCured()
        {
            foreach (Known searching in EverySearch())
            {
                Known known = searching;
                known.AskJoaquim = true;
                Assert.That(CompanionHints.For(known).Remarks.Any(line => line.Text.Contains("Joaquim")), Is.EqualTo(!known.Cured));
            }
        }

        [Test]
        public void WhoCaughtTheLizardWithoutKnowingWhyIsSentToJoaquim()
        {
            foreach (Known searching in EverySearch())
            {
                Known known = searching;
                known.LizardUnexplained = true;
                Hint hint = CompanionHints.For(known), before = CompanionHints.For(searching);
                bool lost = !known.Cured && (known.Carrying || known.Escaped);
                Assert.That(hint.Direction.Text.Contains("Joaquim"), Is.EqualTo(lost));
                if (!lost) continue;
                Assert.That(hint.Key, Is.Not.EqualTo(before.Key), "é outra dica, e a dupla volta a falar");
                Assert.That(hint.Remarks.Select(line => line.Text), Does.Contain(before.Direction.Text));
                foreach (Line line in Lines(hint))
                {
                    Assert.LessOrEqual(line.Text.Length, 85, line.Text);
                    Assert.That(line.Text, Does.Not.Contain("Artur"));
                }
            }
        }

        // Moradores que uma direção pode mandar procurar.
        private static readonly string[] People =
        {
            "Artur", "Rosa", "Caio", "Nuno", "Rita", "Luana", "Ivo", "Mauro", "Celina", "Elisa", "Joaquim", "Tomás", "Osvaldo", "Nina", "Duda",
            "Amélia", "Sara", "Dalva", "Inês", "Bento", "Vítor", "André"
        };

        // Aqui não há para onde apontar: ler ou comparar o que já está na bolsa ou no caderno.
        private static readonly string[] InHand = { "Compara a folha com o que te contaram", "Tem papel na fita desse chapéu", "Dois furos, papel de maço" };

        private static bool Aimed(string direction) => SpokenPlaces.First(direction) != null || SpokenPlaces.FirstPerson(direction, People) >= 0 ||
            InHand.Any(direction.Contains);

        [Test]
        public void EveryDirectionGivesTheArmSomewhereToPoint()
        {
            string[] lost = Everything().Select(known => CompanionHints.For(known)).Where(hint => !hint.Quiet && !Aimed(hint.Direction.Text))
                .Select(hint => hint.Direction.Text).Distinct().ToArray();
            Assert.That(lost, Is.Empty);
        }

        /// <summary>Passo novo de missão cita o lugar ou a pessoa na direção, ou dá o alvo com <c>Toward</c>.</summary>
        [Test]
        public void EveryMissionHintGivesTheArmSomewhereToPoint()
        {
            var lost = new List<string>();
            int found = 0;
            foreach (string file in Directory.GetFiles("Assets/_Project/Scripts/Prototype/Missions", "*Mission.cs"))
            {
                string[] hints = File.ReadAllText(file).Split(new[] { "CompanionHints.Make(" }, StringSplitOptions.None);
                foreach (string hint in hints.Skip(1))
                {
                    found++;
                    string[] quoted = hint.Split('"');
                    // Chave, quem fala e a direção. Com “? :”, a segunda direção vem depois e é conferida pela primeira.
                    if (!hint.Contains(".Toward(") && !Aimed(quoted[5])) lost.Add(quoted[1] + ": " + quoted[5]);
                }
            }
            Assert.Greater(found, 20);
            Assert.That(lost, Is.Empty);
        }

        [Test]
        public void AtTheMineItsOwnHintComesFirst()
        {
            Known known = Searching();
            known.Nearby = CompanionHints.Make("M04-escuro", CompanionHints.Says("Lara", "Um chapéu."));
            Assert.That(CompanionHints.For(known).Key, Is.EqualTo("M04-escuro"));
            known.PatrolNear = true;
            Assert.That(CompanionHints.For(known).Key, Is.EqualTo("patrulha"));
        }

        [Test]
        public void OtherDaysReadTheNotebook()
        {
            Known known = Searching();
            known.FirstDay = false;
            known.Lead = "Descubra quem precisa do lagarto.";
            Assert.That(CompanionHints.For(known).Direction.Text, Is.EqualTo(known.Lead));
            string before = CompanionHints.For(known).Key;
            known.Lead = "O lagarto fugiu para onde estava.";
            Assert.That(CompanionHints.For(known).Key, Is.Not.EqualTo(before), "outro passo é outra dica");
        }

        // As direções citam lugares fixos: quem é citado precisa estar lá o dia inteiro.
        [TestCase("world_nuno_pires", 6, 18, "vida_carga", "vida_lista")]
        [TestCase("world_luana", 6, 18, "vida_estante", "vida_material")]
        [TestCase("world_ivo", 6, (int)CompanionHints.IvoLeavesAt, "vida_degrau", "vida_degrau")]
        [TestCase("world_ivo", (int)CompanionHints.IvoLeavesAt, 18, "vida_familia", "vida_familia")]
        [TestCase("world_mauro_neves", 6, 18, "vida_horta", "vida_horta")]
        [TestCase("world_artur", 6, 18, "vida_registro", "vida_corda")]
        [TestCase("world_artur", 6, (int)CompanionHints.ArturMovesAt, "vida_registro", "vida_registro")]
        [TestCase("world_artur", (int)CompanionHints.ArturMovesAt, 18, "vida_corda", "vida_corda")]
        [TestCase("world_osvaldo_seixas", 6, 18, "vida_cisterna", "vida_cisterna")]
        [TestCase("world_nina_marcal", 6, 18, "vida_reparo", "vida_reparo")]
        [TestCase("world_elisa_neves", 6, 18, "vida_conservas", "vida_caixas")]
        [TestCase("world_marina_costa", 6, 18, "vida_luz", "vida_poste")]
        [TestCase("world_amelia_faria", 6, 18, "vida_arquivo", "vida_livros")]
        [TestCase("world_teresa", 6, 18, "vida_livros", "vida_estante")]
        [TestCase("world_sara_faria", 6, 18, "vida_quadro", "vida_preparo_aula")]
        [TestCase("world_cecilia_moura", 6, 11, "vida_mural", "vida_mural")]
        [TestCase("world_cecilia_moura", 11, 18, "vida_vizinha", "vida_vizinha")]
        [TestCase("world_clara_faria", 11, 18, "vida_recados", "vida_recados")]
        [TestCase("world_tomas_faria", 6, 11, "vida_aluno", "vida_aluno")]
        [TestCase("world_tomas_faria", 11, 18, "vida_bola", "vida_bola")]
        [TestCase("world_rosa_marcal", 6, 18, "vida_rede", "vida_triagem")]
        [TestCase("world_caio_marcal", 6, (int)FirstMission.CaioLeavesAt, "vida_corda", "vida_corda")]
        [TestCase("world_caio_marcal", (int)FirstMission.CaioLeavesAt, 18, "vida_recados", "vida_recados")]
        public void PeopleAreWhereTheHintsSay(string resident, int from, int to, string place, string otherPlace)
        {
            ScheduleTextDocument Read(string path) => new ScheduleTextDocument(path, File.ReadAllText(Data + path));
            var resolver = new ScheduleResolver(ScheduleDataLoader.Load(new ScheduleDataDocuments(
                File.ReadAllText(Data + "activities.json"), new List<ScheduleTextDocument>(),
                new List<ScheduleTextDocument> { Read("npcs/world_integration/" + resident + ".json") },
                new List<ScheduleTextDocument>())).Data);
            var clear = new WorldContextSnapshot("clear", null);
            for (int minute = from * 60; minute < to * 60; minute += 30)
                Assert.That(resolver.Resolve(resident, new GameTimeSnapshot(1, minute, 0), clear).Intent.TargetId,
                    Is.EqualTo(place).Or.EqualTo(otherPlace), resident + " às " + TimeSpan.FromMinutes(minute));
        }

        [Test]
        public void IdeasComeBeforeReadingTheNotebookAloud()
        {
            Line idea = CompanionIdeas.Unheard("Dalva Seixas", "Largo");
            var known = new Known { Mission = Step.Done, Hour = 12f, Lead = "Descubra quem precisa do lagarto.", Ideas = new[] { idea } };
            Assert.That(CompanionHints.For(known).Remarks[0].Text, Is.EqualTo("Falta ouvir Dalva, Nilão. Deve estar no largo."));
            Assert.That(CompanionHints.For(known).Direction.Text, Is.EqualTo(known.Lead));
            known.Lead = null;
            Assert.That(CompanionHints.For(known).Quiet, Is.False);
            Assert.That(CompanionHints.For(known).Direction.Text, Is.EqualTo(idea.Text));
            known.Ideas = new Line[0];
            Assert.That(CompanionHints.For(known).Quiet, Is.True);
        }

        [Test]
        public void EveryComparisonFitsTheCaptionAndConcludesNothing()
        {
            var records = Confrontations.Records.Distinct().Where(NotebookTitles.ById.ContainsKey).ToList();
            foreach (string a in records)
            foreach (string b in records)
            {
                if (!Confrontations.Linked(a, b)) continue;
                string text = CompanionIdeas.Compare(NotebookTitles.ById[a], NotebookTitles.ById[b]).Text;
                Assert.LessOrEqual(text.Length, 85, text);
            }
        }

        [Test]
        public void SuggestionsAreTheSameWhoeverIsPossessed()
        {
            string before = Campaign.Possessed(1);
            try
            {
                var records = new[] { "DalvaOnRosa", "CaioOnRosa", "NunoNumbers", "BiaOnNuno", "E11", "CaioTired" };
                string expected = null;
                foreach (string suspect in Campaign.Suspects)
                {
                    Campaign.Cast(suspect);
                    string links = string.Join(" ", CompanionIdeas.Links(records, 0, new HashSet<string>()));
                    expected ??= links;
                    Assert.That(links, Is.Not.Empty.And.EqualTo(expected), suspect);
                }
            }
            finally { Campaign.Cast(before); }
        }

        [Test]
        public void ComparedOrOldPairsAreNotSuggestedAgain()
        {
            var records = new[] { "RosaCrossedNames", "CaioSentAway", "E11" };
            var compared = new HashSet<string>();
            Assert.That(CompanionIdeas.Links(records, 0, compared)[0], Is.EqualTo(("CaioSentAway", "E11")), "o mais novo primeiro");
            compared.Add(CompanionIdeas.PairKey("E11", "CaioSentAway"));
            Assert.That(CompanionIdeas.Links(records, 0, compared).Count, Is.EqualTo(2));
            Assert.That(CompanionIdeas.Links(records, 3, compared), Is.Empty);
        }

        [TestCase(14.9f, null)]
        [TestCase(15f, "três horas")]
        [TestCase(16.5f, "duas horas")]
        [TestCase(17.2f, "uma hora")]
        [TestCase(18f, null)]
        public void BrenoCountsTheSunFromMidAfternoon(float hour, string expected)
        {
            Line? line = CompanionIdeas.Sun(hour);
            Assert.That(line.HasValue, Is.EqualTo(expected != null));
            if (expected != null) Assert.That(line.Value.Text, Does.Contain(expected));
        }

        [TestCase("Casa dos Batista", "na casa dos Batista")]
        [TestCase("Armazém do cais", "no Armazém do cais")]
        [TestCase("Salão comunitário", "no salão comunitário")]
        [TestCase("Cisterna", "na cisterna")]
        [TestCase("Degraus", "nos degraus")]
        public void PlacesAreSaidTheWayPeopleSayThem(string place, string said) =>
            Assert.That(CompanionIdeas.Where(place), Is.EqualTo(said));

        [Test]
        public void ForgottenCluesHaveAComment()
        {
            foreach (string clue in new[] { CompanionHints.Notice, "E01b", "E11", "E15" })
                Assert.That(CompanionHints.Passed(clue), Is.Not.Null, clue);
            Assert.That(CompanionHints.Passed("E99"), Is.Null);
        }

        [TestCase(true, false, 20f, 5f, false, 0f, "Go")]
        [TestCase(true, false, 20f, 8f, false, 0f, "Wait")]
        [TestCase(true, false, 20f, 6f, true, 3f, "Wait")]
        [TestCase(true, false, 20f, 4f, true, 3f, "Go")]
        [TestCase(true, false, 20f, 8f, true, 15f, "Quit")]
        [TestCase(true, false, 20f, 19f, false, 0f, "Quit")]
        [TestCase(false, false, 9f, 12f, false, 0f, "Go")]
        [TestCase(false, false, .2f, 12f, false, 0f, "There")]
        [TestCase(false, true, 2f, 12f, false, 21f, "Quit")]
        public void WhoeverLeadsWaitsForNiloAndGivesUpWhenHeLeaves(bool guiding, bool arrived, float left, float gap, bool waiting,
            float stood, string expected) =>
            Assert.That(CompanionErrand.Decide(guiding, arrived, left, .5f, gap, waiting, stood).ToString(), Is.EqualTo(expected));

        [TestCase(.5f, false)]
        [TestCase(2f, true)]
        [TestCase(5.5f, false)]
        [TestCase(8f, true)]
        public void WhoFoundTheCluePointsAndRestsTheArm(float stood, bool points) =>
            Assert.That(CompanionErrand.Points(stood), Is.EqualTo(points));
    }
}
