using System.Collections.Generic;
using NUnit.Framework;

namespace Freyja.Prototype.Tests
{
    /// <summary>A acusação do caderno (spec 254): o que ela guarda, como se escreve e quando cai.</summary>
    public sealed class AccusationsTests
    {
        private const string Artur = "Artur Marçal", Rosa = "Rosa Marçal", Dalva = "Dalva Seixas", Caio = "Caio Marçal";

        private static readonly Dictionary<string, (string Title, string Source, bool Spoken)> Records = new()
        {
            ["DalvaOnRosa"] = ("O bom-dia de Rosa", Dalva, true),
            ["CaioOnRosa"] = ("A mãe de Caio", Caio, true),
            ["CaioTired"] = ("O cansaço de Caio", Caio, true),
            ["E11"] = ("A folha rasgada", "Folha no cais", false),
            ["M05_Voz"] = ("A voz na escola", "Escuta no largo", true),
        };

        [SetUp, TearDown]
        public void ArturIsTheWrittenCase() => Campaign.Cast(Artur);

        [TestCase("DalvaOnRosa", "CaioOnRosa", "Desconfio de Rosa. Dalva contou. Caio também.")]
        [TestCase("CaioOnRosa", "CaioTired", "Desconfio de Rosa. Caio contou. E contou mais.")]
        [TestCase("E11", "DalvaOnRosa", "Desconfio de Rosa. Anotei “A folha rasgada”. Dalva contou.")]
        [TestCase("M05_Voz", "E11", "Desconfio de Rosa. Anotei “A voz na escola”. Anotei “A folha rasgada”.")]
        public void ThePageSaysWhoAndWhy(string first, string second, string expected)
        {
            var one = new Accusations.Accusation { Day = 1, Resident = Rosa, First = first, Second = second };
            Assert.That(Accusations.Statement(one, id => Records[id]), Is.EqualTo(expected));
        }

        [Test]
        public void TheSentenceIsTheSameWhetherOrNotThePersonIsPossessed()
        {
            var one = new Accusations.Accusation { Day = 1, Resident = Rosa, First = "DalvaOnRosa", Second = "CaioOnRosa" };
            string innocent = Accusations.Statement(one, id => Records[id]);
            Campaign.Cast(Rosa);
            Assert.That(Accusations.Statement(one, id => Records[id]), Is.EqualTo(innocent));
        }

        [Test]
        public void AccusingAgainReplacesTheOneOfTheDay()
        {
            var book = new Accusations();
            Assert.That(book.Accuse(1, Rosa, "DalvaOnRosa", "CaioOnRosa"), Is.True);
            Assert.That(book.Accuse(1, Artur, "E11", "CaioOnRosa"), Is.True);
            Assert.That(book.All.Count, Is.EqualTo(1));
            Assert.That(book.Current(1).Resident, Is.EqualTo(Artur));
            Assert.That(book.Current(2), Is.Null, "cada dia começa em branco");
        }

        [Test]
        public void OnlyTheOneWhoReceivedTheLizardFalls()
        {
            var book = new Accusations();
            book.Accuse(1, Rosa, "DalvaOnRosa", "CaioOnRosa");
            book.Fall(1, Artur);
            Assert.That(book.Current(1), Is.Not.Null);
            book.Fall(1, Rosa);
            Assert.That(book.Current(1), Is.Null);
            book.Accuse(1, Artur, "E11", "CaioOnRosa");
            Assert.That(book.All.Count, Is.EqualTo(2), "a que caiu continua na página");
            Assert.That(book.All[0].Fallen, Is.True);
            Assert.That(book.Current(1).Resident, Is.EqualTo(Artur));
        }

        [TestCase("Lara", "E11", "CaioOnRosa")]
        [TestCase("Breno", "E11", "CaioOnRosa")]
        [TestCase("Ninguém", "E11", "CaioOnRosa")]
        [TestCase(null, "E11", "CaioOnRosa")]
        [TestCase(Rosa, "E11", "E11")]
        [TestCase(Rosa, "E11", null)]
        public void RefusesFriendsStrangersAndASinglePiece(string who, string first, string second)
        {
            var book = new Accusations();
            Assert.That(book.Accuse(1, who, first, second), Is.False);
            Assert.That(book.All, Is.Empty);
        }

        [Test]
        public void AThirdPieceTakesThePlaceOfTheOldest()
        {
            var chosen = new List<string>();
            foreach (string piece in new[] { "a", "b", "c" }) Accusations.Toggle(chosen, piece);
            Assert.That(chosen, Is.EqualTo(new[] { "b", "c" }));
            Accusations.Toggle(chosen, "b");
            Assert.That(chosen, Is.EqualTo(new[] { "c" }));
        }

        [Test]
        public void ComesBackFromASavedGame()
        {
            var book = new Accusations();
            book.Accuse(1, Rosa, "DalvaOnRosa", "CaioOnRosa");
            book.Fall(1, Rosa);
            book.Accuse(2, Artur, "E11", "CaioTired");
            var game = new SavedGame();
            book.Capture(game);
            var back = new Accusations();
            back.Restore(game);
            Assert.That(back.Mark, Is.EqualTo(book.Mark));
            Assert.That(back.Current(1), Is.Null);
            Assert.That(back.Current(2).Second, Is.EqualTo("CaioTired"));
            back.Restore(new SavedGame());
            Assert.That(back.All, Is.Empty);
        }

        [TestCase("dalva fio", "None")]
        [TestCase("dalva caio", "OnlyTalk")]
        [TestCase("fio rede", "OnlyThings")]
        [TestCase("dalva dalva2", "SameMouth")]
        [TestCase("dalva rosa", "OwnWords")]
        [TestCase("dalva mar", "OffTopic")]
        [TestCase("dalva", "TooFew")]
        [TestCase("mar dalva caio fio", "None")]
        public void FriendsFindTheSameFlawWhoeverIsPossessed(string names, string expected)
        {
            var all = new Dictionary<string, Accusations.Piece>
            {
                ["dalva"] = new("DalvaOnRosa", Dalva, "Passou e não deu bom-dia.", true),
                ["caio"] = new("CaioOnRosa", Caio, "A mãe não dormiu.", true),
                ["dalva2"] = new("x", Dalva, "Rosa de novo.", true),
                ["rosa"] = new("x", Rosa, "Rosa diz que está bem.", true),
                ["fio"] = new("RosaFio", "Rede no chão", "Um nó.", false),
                ["rede"] = new("x", "Outra rede", "A rede de Rosa.", false),
                ["mar"] = new("x", Caio, "O mar está rosado.", true),
            };
            var pieces = new List<Accusations.Piece>();
            foreach (string name in names.Split(' ')) pieces.Add(all[name]);
            foreach (string cast in new[] { Artur, Rosa })
            {
                Campaign.Cast(cast);
                Assert.That(Accusations.Check(Rosa, pieces).ToString(), Is.EqualTo(expected), cast);
            }
        }
    }
}
