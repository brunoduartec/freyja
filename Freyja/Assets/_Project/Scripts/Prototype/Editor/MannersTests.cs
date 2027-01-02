using System.Collections.Generic;
using System.Linq;
using Freyja.Prototype.Missions;
using NUnit.Framework;

namespace Freyja.Prototype.Tests
{
    /// <summary>Regras ditas no primeiro dia, entrega com duas pistas e o jeito de falar como pista (spec 259).</summary>
    public sealed class MannersTests
    {
        private const string Artur = "Artur Marçal", Nuno = "Nuno Pires", Luana = "Luana Batista";

        [SetUp]
        public void NunoIsPossessed() => Campaign.Cast(Nuno);

        [TearDown]
        public void ArturIsTheWrittenCase() => Campaign.Cast(Artur);

        private static string Manner(string who, bool changed) => Manners.Id(1, who, 1, changed);

        [Test]
        public void AChangedMannerAndAThingProveThePossessed()
        {
            var pieces = new[] { ("Cartas", "NunoCartas"), (Nuno, Manner(Nuno, true)) };
            Assert.That(Campaign.Sustained(Nuno, pieces), Is.True);
            Assert.That(Campaign.Reason(Nuno, pieces), Is.EqualTo("umas folhas amassadas e o jeito de falar"));
        }

        [Test]
        public void TheUsualMannerProvesNothing() =>
            Assert.That(Campaign.Sustained(Nuno, new[] { ("Cartas", "NunoCartas"), (Nuno, Manner(Nuno, false)) }), Is.False);

        [Test]
        public void TheMannerOfAnotherPersonProvesNothing() =>
            Assert.That(Campaign.Sustained(Nuno, new[] { ("Cartas", "NunoCartas"), (Luana, Manner(Luana, true)) }), Is.False);

        [Test]
        public void TwoVoicesAreStillOnlyTalk() =>
            Assert.That(Campaign.Sustained(Nuno, new[] { ("Lídia Pires", "LidiaOnNuno"), (Nuno, Manner(Nuno, true)) }), Is.False);

        [Test]
        public void FriendsNeverTellIfTheMannerChanged()
        {
            Accusations.Flaw With(bool changed) => Accusations.Check(Nuno, new[]
            {
                new Accusations.Piece("NunoCartas", "Cartas", "", false),
                new Accusations.Piece(Manner(Nuno, changed), Nuno, Manners.Written("Bom dia!"), false)
            });
            Assert.That(With(true), Is.EqualTo(Accusations.Flaw.None));
            Assert.That(With(false), Is.EqualTo(With(true)));
        }

        [Test]
        public void TheTitleNeverTellsEither()
        {
            Assert.That(NotebookTitles.Of(Manner(Nuno, true), Nuno), Is.EqualTo("O jeito de Nuno"));
            Assert.That(NotebookTitles.Of(Manner(Nuno, false), Nuno), Is.EqualTo("O jeito de Nuno"));
        }

        [Test]
        public void OnlyTheLastTwoPiecesStay()
        {
            var chosen = new List<int>();
            foreach (int piece in new[] { 4, 2, 7 }) Accusations.Toggle(chosen, piece);
            Assert.That(chosen, Is.EqualTo(new[] { 2, 7 }));
            Accusations.Toggle(chosen, 2);
            Assert.That(chosen, Is.EqualTo(new[] { 7 }));
        }

        [Test]
        public void TheRulesFitTheSubtitleAndSayWhatMatters()
        {
            foreach (CompanionHints.Line line in FirstRules.Told) Assert.That(line.Text.Length, Is.LessThanOrEqualTo(85), line.Text);
            string all = string.Join(" ", FirstRules.Told.Select(line => line.Text));
            Assert.That(all, Does.Contain("três dias").And.Contain("bicho rosa"));
            Assert.That(FirstRules.Text, Does.Contain("três dias").And.Contain("bicho rosa"));
        }
    }
}
