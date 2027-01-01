using System;
using System.Collections.Generic;
using System.Linq;
using Freyja.Prototype.Missions;
using NUnit.Framework;

namespace Freyja.Prototype.Tests
{
    /// <summary>Vasculhar as casas (spec 256): o que há para achar, o que prova e o que nunca entrega o culpado.</summary>
    public sealed class HouseSearchTests
    {
        private static readonly Dictionary<string, (string Find, string Who, string Told)> Cases = new()
        {
            ["Artur Marçal"] = ("ArturTiras", "Caio Marçal", "CaioAdmits"), ["Rosa Marçal"] = ("RosaFio", "Dalva Seixas", "DalvaOnRosa"),
            ["Nuno Pires"] = ("NunoCartas", "Bia Pires", "BiaOnNuno"), ["Rita Nogueira"] = ("RitaCaderno", "Joana Nogueira", "JoanaOnRita")
        };

        private static HouseSearch.Find The(string id) => Array.Find(HouseSearch.All, find => find.Id == id);

        [SetUp, TearDown]
        public void ArturIsTheWrittenCase() => Campaign.Cast("Artur Marçal");

        [Test]
        public void OneThingAndOneSpeechProveOnlyThePossessed()
        {
            foreach (string cast in Campaign.Suspects)
            {
                Campaign.Cast(cast);
                foreach (var (who, one) in Cases)
                {
                    HouseSearch.Find find = The(one.Find);
                    Assert.That(Campaign.Sustained(who, new[] { (find.Source, find.Id), (one.Who, one.Told) }), Is.EqualTo(who == cast), who + " com " + cast);
                    Assert.That(HouseSearch.Shown(find), Is.SameAs(who == cast ? find.Guilty : find.Clear));
                }
            }
        }

        // O que os amigos dizem das peças e o que sustenta a cura precisam concordar, com fala anotada como fato ou não.
        [Test]
        public void FriendsAndProofAgreeOnEveryPairOfSigns()
        {
            foreach (string cast in Campaign.Suspects)
            {
                Campaign.Cast(cast);
                for (int day = 1; day <= Campaign.LastDay; day++)
                {
                    string who = Campaign.Possessed(day);
                    string[] signs = Campaign.Signs.Where(id => Campaign.Signals(id, who)).ToArray();
                    foreach (string a in signs)
                    foreach (string b in signs)
                    {
                        if (a == b) continue;
                        Accusations.Piece Piece(string id) => new(id, "origem de " + id, "", !Campaign.IsThing(id) && !Campaign.IsVoice(id));
                        bool proved = Campaign.Sustained(who, new[] { ("origem de " + a, a), ("origem de " + b, b) });
                        Assert.That(Accusations.Check(who, new[] { Piece(a), Piece(b) }) == Accusations.Flaw.None, Is.EqualTo(proved), a + " e " + b);
                    }
                }
            }
        }

        [Test]
        public void TheSameObjectIsThereWhoeverIsPossessed()
        {
            foreach (HouseSearch.Find find in HouseSearch.All.Where(find => find.Guilty != null))
            {
                Assert.That(find.Guilty.First == find.Clear.First || !find.Recorded, Is.True, find.Id + ": a instrução não entrega");
                Assert.That(find.Guilty.Then, Is.Not.EqualTo(find.Clear.Then).Or.Null, find.Id);
                if (find.Recorded) Assert.That(find.Guilty.Pieces.Length, Is.EqualTo(find.Clear.Pieces.Length).Or.EqualTo(3), find.Id);
            }
        }

        [Test]
        public void EveryFindIsWrittenOnceAndTitled()
        {
            Assert.That(HouseSearch.All.Select(find => find.Id).Distinct().Count(), Is.EqualTo(HouseSearch.All.Length));
            foreach (HouseSearch.Find find in HouseSearch.All)
            {
                Assert.That(find.Clear.First, Is.Not.Empty, find.Id);
                if (find.House != null) Assert.That(HouseAccess.Residents.Keys, Does.Contain(find.House), find.Id);
                if (!find.Recorded) continue;
                Assert.That(NotebookTitles.ById, Contains.Key(find.Id));
                Assert.That(find.Clear.Note, Is.Not.Null, find.Id);
                Assert.That(find.Clear.Then, Is.Not.Null, find.Id + ": pista pede um gesto");
            }
            foreach (HouseSearch.Showing talk in HouseSearch.Talks)
            {
                Assert.That(The(talk.Find), Is.Not.Null, talk.Find);
                Assert.That(The(talk.Find).Recorded, Is.True, talk.Find);
                if (talk.Record != null) Assert.That(NotebookTitles.ById, Contains.Key(talk.Record));
            }
        }

        [TestCase("Casa de Artur Marçal", 1)]
        [TestCase("Casa dos Pires", 1)]
        [TestCase("Casa dos Nogueira", 1)]
        [TestCase("Casa dos Batista", 2)]
        [TestCase("Casa de Amélia Faria", 2)]
        [TestCase("Casa dos Batista", 3)]
        [TestCase("Casa dos Neves", 3)]
        public void AHouseWithAClueHasFourToSixThings(string house, int day)
        {
            var here = HouseSearch.All.Where(find => find.House == house && HouseSearch.InSeason(find, day)).ToArray();
            Assert.That(here.Length, Is.InRange(4, 6));
            Assert.That(here.Count(find => find.Recorded && find.From == find.To), Is.InRange(1, 2));
        }

        [Test]
        public void ShuffledPagesAlwaysComeTogether()
        {
            foreach (HouseSearch.Find find in HouseSearch.All.Where(find => find.Craft == HouseSearch.Craft.Order))
            {
                int[] order = OrderScreen.Mixed(find.Clear.Pieces.Length);
                Assert.That(order.OrderBy(i => i), Is.EqualTo(Enumerable.Range(0, order.Length)), find.Id);
                Assert.That(OrderScreen.Right(order, find.Clear.Pieces), Is.False, find.Id + " começa pronto");
                Assert.That(OrderScreen.Right(order.OrderBy(i => i).ToArray(), find.Clear.Pieces), Is.True, find.Id);
                Assert.That(OrderScreen.Right(order, find.Guilty.Pieces), Is.True, find.Id + ": iguais servem em qualquer ordem");
            }
        }

        [Test]
        public void TheNextStepNamesPlacesAndNeverDependsOnWhoItIs()
        {
            foreach (string cast in Campaign.Suspects)
            {
                Campaign.Cast(cast);
                Assert.That(HouseSearch.Next(1, _ => false), Is.Null);
                Assert.That(HouseSearch.Next(1, id => id == "FourOutside"), Is.EqualTo("Olhar de perto a casa de Artur e Rosa, a de Nuno e a de Rita."));
                Assert.That(HouseSearch.Next(1, id => id is "FourOutside" or "ArturTiras" or "RosaFio" or "NunoCartas"), Is.EqualTo("Olhar de perto a casa de Rita."));
                Assert.That(HouseSearch.Next(2, id => id == "C11"), Does.Contain("Batista").And.Contain("Sara"));
                Assert.That(HouseSearch.Next(3, id => id == "C13"), Does.Contain("Batista").And.Contain("Neves"));
                Assert.That(HouseSearch.Next(3, _ => true), Is.Null);
            }
        }
    }
}
