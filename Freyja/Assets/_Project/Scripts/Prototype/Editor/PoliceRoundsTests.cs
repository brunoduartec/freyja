using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Round = Freyja.Prototype.PoliceRounds.Round;

namespace Freyja.Prototype.Tests
{
    /// <summary>Por onde a dupla anda e de que desafios ela se afasta (spec 249).</summary>
    public sealed class PoliceRoundsTests
    {
        private static QuietZone Zone(float x, float y, float z, float radius) => new(new Vector3(x, y, z), radius, true);

        // Os lugares reservados pelas missões, com os mesmos centros e raios.
        private static readonly (string Name, QuietZone Zone)[] Challenges =
        {
            ("largo", Zone(399.5f, 7f, -4f, 14f)), ("calha do poço", Zone(415.7f, 10.3f, 12.8f, 12f)), ("comportas", Zone(427f, 5.6f, -15.05f, 12f)),
            ("píer", Zone(366f, 1.52f, -49.6f, 12f)), ("degrau", Zone(405.5f, 6.97f, 2.15f, 8f)), ("lampiões", Zone(388f, 4f, -25f, 45f)), ("praia", Zone(417f, 0f, -36f, 30f))
        };

        [Test]
        public void EveryChallengeLeavesARoundAtAnyHour()
        {
            foreach ((string name, QuietZone zone) in Challenges)
                foreach (int day in new[] { 2, 3 })
                    foreach (bool called in new[] { false, true })
                        for (float hour = 6f; hour < 18f; hour += .5f)
                        {
                            var zones = new List<QuietZone> { zone };
                            Round round = PoliceRounds.Choose(PoliceRounds.Planned(day, hour, called), zones);
                            Assert.IsFalse(PoliceRounds.Crosses(round, zones), $"{name}, dia {day}, {hour}h: {round}");
                        }
        }

        [Test]
        public void TheRoundOnlyChangesWhenItCrossesTheChallenge()
        {
            var none = new List<QuietZone>();
            foreach (Round round in Enum.GetValues(typeof(Round))) Assert.AreEqual(round, PoliceRounds.Choose(round, none));
            var gutter = new List<QuietZone> { Challenges[1].Zone };
            Assert.AreEqual(Round.Village, PoliceRounds.Choose(Round.Village, gutter));
            Assert.AreNotEqual(Round.Hillside, PoliceRounds.Choose(Round.Hillside, gutter));
        }

        [Test]
        public void SecondDayVisitsTheWholeIsland()
        {
            Round[] day = Enumerable.Range(12, 24).Select(half => PoliceRounds.Planned(2, half * .5f, false)).Distinct().ToArray();
            CollectionAssert.AreEquivalent(new[] { Round.Village, Round.Hillside, Round.Shore }, day);
        }

        [Test]
        public void TheSupplyBoatOpensAWindowWithoutAnyHelp()
        {
            for (float hour = 9f; hour < 13f; hour += .5f) Assert.AreEqual(Round.Supply, PoliceRounds.Planned(3, hour, false));
            Assert.AreNotEqual(Round.Supply, PoliceRounds.Planned(3, 7f, false));
            Assert.AreEqual(Round.Supply, PoliceRounds.Planned(3, 7f, true), "a conversa antecipa a espera");
            Assert.AreEqual(Round.Supply, PoliceRounds.Planned(3, 15f, true), "e a prolonga");
        }

        [Test]
        public void AZoneOnOneFloorDoesNotReachAnother()
        {
            QuietZone zone = Zone(400f, 7f, 0f, 10f);
            Assert.IsTrue(zone.Contains(new Vector3(405f, 8f, 5f)));
            Assert.IsFalse(zone.Contains(new Vector3(400f, 19f, 0f)));
            Assert.IsFalse(zone.Contains(new Vector3(411f, 7f, 0f)));
        }

        [Test]
        public void TheNearestStopIsWhereTheRoundContinues()
        {
            foreach (Round round in Enum.GetValues(typeof(Round)))
            {
                PoliceRounds.Stop[] stops = PoliceRounds.Of(round);
                Assert.IsTrue(stops.Any(stop => stop.Asks), round.ToString());
                foreach (PoliceRounds.Stop stop in stops)
                    Assert.AreEqual(stop.Place, stops[PoliceRounds.Nearest(round, stop.Place)].Place);
            }
        }
    }
}
