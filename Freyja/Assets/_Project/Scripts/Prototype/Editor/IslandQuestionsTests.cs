using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Freyja.Prototype.Missions;
using NUnit.Framework;

namespace Freyja.Prototype.Tests
{
    /// <summary>Abas Hoje, Pessoas e Ilha do caderno: só a escolha do que entra em cada uma.</summary>
    public sealed class IslandQuestionsTests
    {
        private static IEnumerable<IslandQuestions.Part> Parts => IslandQuestions.All.SelectMany(question => question.Parts);

        [Test]
        public void EveryCitedRecordExistsInTheNotebook()
        {
            // Falas e cenas têm título (há teste); papéis de missão ficam com o próprio nome e o id numa constante.
            var papers = new[] { typeof(PhotoMission), typeof(PumpMission) }
                .SelectMany(type => type.GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
                .Where(field => field.IsLiteral && field.FieldType == typeof(string))
                .Select(field => (string)field.GetRawConstantValue());
            string[] existing = NotebookTitles.ById.Keys.Concat(papers).ToArray();
            CollectionAssert.IsSubsetOf(IslandQuestions.Teaches.Keys, existing);
            CollectionAssert.IsSubsetOf(IslandQuestions.All.SelectMany(question => question.Records), existing);
            CollectionAssert.AllItemsAreUnique(IslandQuestions.All.SelectMany(question => question.Records).ToArray());
        }

        [Test]
        public void EveryQuestionCanBeSolvedWithExistingRecords()
        {
            CollectionAssert.AllItemsAreUnique(IslandQuestions.Words.Select(word => word.Id).ToArray());
            CollectionAssert.AllItemsAreUnique(Parts.Select(part => part.Id).ToArray());
            List<IslandQuestions.Word> learned = IslandQuestions.Learned(IslandQuestions.Teaches.Keys);
            Assert.That(learned, Has.Count.EqualTo(IslandQuestions.Words.Length));
            foreach (IslandQuestions.Part part in Parts)
            {
                var given = new string[part.Answers.Length];
                for (int i = 0; i < given.Length; i++)
                {
                    IslandQuestions.Kind kind = IslandQuestions.Find(part.Answers[i]).Kind;
                    // Girando a lacuna, a palavra certa aparece.
                    for (int turn = 0; turn < learned.Count && given[i] != part.Answers[i]; turn++)
                        given[i] = IslandQuestions.Next(given[i], kind, learned);
                }
                Assert.IsTrue(IslandQuestions.Solved(part, given), part.Id);
                Assert.DoesNotThrow(() => Assert.IsNotEmpty(string.Format(part.Sentence, given)), part.Id);
                if (part.When != null) Assert.That(IslandQuestions.Find(part.When).Text, Is.Not.Null, part.Id);
            }
        }

        [Test]
        public void WordsOnlyComeFromTheNotebook()
        {
            CollectionAssert.IsEmpty(IslandQuestions.Learned(new[] { "E01", "Celina" }));
            Assert.That(IslandQuestions.Next(null, IslandQuestions.Kind.Who, IslandQuestions.Learned(new[] { "C09" })), Is.EqualTo("galo"));
            Assert.That(IslandQuestions.Next("galo", IslandQuestions.Kind.Who, IslandQuestions.Learned(new[] { "C09" })), Is.Empty);
        }

        [Test]
        public void TheLastPageOnlyTellsWhatWasFullyUnderstood()
        {
            IslandQuestions.Question celina = IslandQuestions.All[0];
            var filled = new Dictionary<string, string[]> { [celina.Parts[0].Id] = celina.Parts[0].Answers };
            Assert.That(IslandQuestions.Understood(filled), Is.Null);
            filled[celina.Parts[1].Id] = new[] { "galo", "pe" };
            Assert.IsTrue(IslandQuestions.Full(celina.Parts[1], filled[celina.Parts[1].Id]));
            Assert.That(IslandQuestions.Understood(filled), Is.Null);
            filled[celina.Parts[1].Id] = celina.Parts[1].Answers;
            Assert.That(IslandQuestions.Understood(filled), Does.Contain(celina.Truth));
        }

        [Test]
        public void TodayShowsTheMissionAndThenTheNewestSteps()
        {
            var leads = new[] { "um", "dois", "três", "quatro" };
            CollectionAssert.AreEqual(new[] { "missão", "quatro", "três" }, TodaySteps.Pick("missão", leads));
            CollectionAssert.AreEqual(new[] { "quatro", "três", "dois" }, TodaySteps.Pick(null, leads));
            CollectionAssert.IsEmpty(TodaySteps.Pick(null, Array.Empty<string>()));
        }

        [Test]
        public void APersonsPageNeverSinglesOutTheLaterDays()
        {
            const string voice = "A voz de Ivo me chamou de dentro da sala.";
            Assert.IsFalse(Accusations.About("Luana Batista", "C11", "Janela da sala", voice, false));
            Assert.IsTrue(Accusations.About("Ivo Batista", "C11", "Janela da sala", voice, false));
            Assert.IsTrue(Accusations.About("Rosa Marçal", "DalvaOnRosa", "Dalva Seixas", "Nem bom-dia.", true));
            Assert.IsFalse(Accusations.About("Rosa Marçal", "CaioTired", "Rosa Marçal", "Rosa tá cansada.", true));
        }
    }
}
