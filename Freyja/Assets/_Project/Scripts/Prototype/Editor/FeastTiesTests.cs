using System.Collections.Generic;
using System.Linq;
using Freyja.Prototype.Missions;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    /// <summary>Curas e mortes que pesam na festa, e o passeio da tarde depois da cura (spec 259).</summary>
    public sealed class FeastTiesTests
    {
        [TearDown]
        public void ArturIsTheWrittenCase() => Campaign.Cast("Artur Marçal");

        private static Dictionary<string, string[]> Families()
        {
            var feast = new GameObject("Casas").AddComponent<FeastMission>();
            var families = feast.Houses.ToDictionary(house => house.Name, house => house.People);
            Object.DestroyImmediate(feast.gameObject);
            return families;
        }

        [Test]
        public void EveryoneWhoCanComeBackBringsThreeDifferentHouses()
        {
            var families = Families();
            CollectionAssert.AreEquivalent(Grudges.Healed, FeastTies.Callers.Keys);
            foreach (string person in FeastTies.Callers.Keys)
            {
                string[] houses = FeastTies.HousesOf(person, true).ToArray();
                Assert.That(houses.Distinct().Count(), Is.EqualTo(3), person);
                Assert.That(houses.All(families.ContainsKey), Is.True, person);
                Assert.That(FeastTies.HousesOf(person, false).Count(), Is.EqualTo(2), person);
            }
        }

        [Test]
        public void EveryDeathOfTheFirstTwoDaysHasSomeoneToKeepTheSeat()
        {
            var families = Families();
            string[] early = Campaign.Victims.Take(6).ToArray();
            CollectionAssert.AreEquivalent(early, FeastTies.Seats.Keys);
            foreach (var (dead, seat) in FeastTies.Seats)
            {
                var others = families[Campaign.HouseOf(dead)].Where(name => name != dead && name != seat.Mourner);
                CollectionAssert.AreEquivalent(others, seat.Kin.Keys, dead);
                Assert.That(seat.Answer, Does.Contain("banco do largo"), dead);
                Assert.DoesNotThrow(() => FeastTable.Half(seat.Model), dead);
            }
        }

        [Test]
        public void NoOneRepeatsAnotherLine()
        {
            var said = new HashSet<string>();
            foreach (var caller in FeastTies.Callers.Values) Assert.That(said.Add(caller.Answer), Is.True, caller.Answer);
            foreach (var seat in FeastTies.Seats.Values)
                foreach (string line in seat.Kin.Values.Append(seat.Answer)) Assert.That(said.Add(line), Is.True, line);
        }

        [Test]
        public void TheLastPageTellsWhoCalledAndWhoWasMissed()
        {
            Assert.That(FeastTies.Account(new (string, IReadOnlyList<string>)[] { ("Artur Marçal", new[] { "Marçal", "Gomes", "Pires" }) },
                new[] { "Clara Faria" }, new[] { "Mauro Neves" }),
                Is.EqualTo("Artur chamou as casas Marçal, Gomes e Pires.\nO lugar de Clara ficou guardado.\nO lugar de Mauro ficou vazio."));
            Assert.That(FeastTies.Account(new (string, IReadOnlyList<string>)[0], new string[0], new string[0]), Is.Null);
        }

        [Test]
        public void CuredOnFollowsTheDraw()
        {
            Campaign.Cast("Rita Nogueira");
            Assert.That(FeastTies.CuredOn("Rita Nogueira", day => day == 1), Is.EqualTo(1));
            Assert.That(FeastTies.CuredOn("Artur Marçal", day => day == 1), Is.EqualTo(0));
            Assert.That(FeastTies.CuredOn("Ivo Batista", day => day == 1), Is.EqualTo(0));
        }

        [Test]
        public void TheWalkHasAPlaceAndAVoiceForEachOne()
        {
            Assert.That(MemoryWalk.Trips.Length, Is.EqualTo(Campaign.LastDay));
            for (int day = 1; day <= MemoryWalk.Trips.Length; day++)
            {
                Assert.That(NotebookTitles.ById.ContainsKey("passeio_" + day), Is.True);
                Assert.That(IslandQuestions.Teaches.ContainsKey("passeio_" + day), Is.True);
            }
            CollectionAssert.AreEquivalent(Grudges.Healed, MemoryWalk.Voices.Keys);
            foreach (string line in MemoryWalk.Voices.Values.SelectMany(lines => lines)) Assert.That(line.Length, Is.LessThanOrEqualTo(85), line);
        }

        [Test]
        public void TheKeepsakesFitTheTable()
        {
            var dishes = FeastTable.Dishes(true, true, true, true, _ => true);
            foreach (string first in new[] { "Raul Marçal", "Lídia Pires", "Marina Costa" })
            foreach (string second in new[] { "Teresa Faria", "Clara Faria", "Joana Nogueira" })
            {
                var all = dishes.Append(FeastTies.Seats[first].Model).Append(FeastTies.Seats[second].Model).ToList();
                Assert.That(FeastTable.Lay(all, new[] { -2.16f, -.72f, .72f, 2.16f }, new Vector2[0]).Count, Is.EqualTo(all.Count), first + " " + second);
            }
        }
    }
}
