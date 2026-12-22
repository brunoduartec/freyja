using System.Collections.Generic;
using Freyja.Prototype.Cinematics;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    public sealed class CinematicTriggerTests
    {
        private static readonly HashSet<string> Nothing = new HashSet<string>();
        private static readonly HashSet<string> AfterPier = new HashSet<string> { "Cais" };
        private static readonly Vector3 Square = new Vector3(10f, 5f, 10f);

        [Test]
        public void WithoutConditionsNeverPlays() =>
            Assert.That(new CinematicScript.Trigger().Met(Square, null, 12f, AfterPier), Is.False);

        [TestCase(10.9f, false)]
        [TestCase(11f, true)]
        [TestCase(11.9f, true)]
        [TestCase(12f, false)]
        public void HourAloneFollowsItsWindow(float hour, bool expected)
        {
            var trigger = new CinematicScript.Trigger { FromHour = 11f, ToHour = 12f };
            Assert.That(trigger.Met(Vector3.zero, null, hour, Nothing), Is.EqualTo(expected));
        }

        [TestCase(23f, true)]
        [TestCase(2f, true)]
        [TestCase(12f, false)]
        public void WindowMayCrossMidnight(float hour, bool expected)
        {
            var trigger = new CinematicScript.Trigger { FromHour = 22f, ToHour = 4f };
            Assert.That(trigger.Met(Vector3.zero, null, hour, Nothing), Is.EqualTo(expected));
        }

        [Test]
        public void WaitsForPreviousScene()
        {
            var trigger = new CinematicScript.Trigger { Center = Square, Radius = 3f, After = "Cais" };
            Assert.That(trigger.Met(Square, null, 9f, Nothing), Is.False);
            Assert.That(trigger.Met(Square, null, 9f, AfterPier), Is.True);
        }

        [Test]
        public void OutdoorZoneIgnoresHeightFarAwayAndInteriors()
        {
            var trigger = new CinematicScript.Trigger { Center = Square, Radius = 3f };
            Assert.That(trigger.Met(Square + Vector3.right * 2.9f, null, 9f, Nothing), Is.True);
            Assert.That(trigger.Met(Square + Vector3.right * 3.1f, null, 9f, Nothing), Is.False);
            Assert.That(trigger.Met(Square + Vector3.up * 6f, null, 9f, Nothing), Is.False);
            Assert.That(trigger.Met(Square, "Padaria", 9f, Nothing), Is.False);
        }

        [Test]
        public void OutdoorZoneMayAlsoAcceptOneBuilding()
        {
            var trigger = new CinematicScript.Trigger { Center = Square, Radius = 3f, AlsoInside = "Armazém", After = "Cais" };
            Vector3 far = Square + Vector3.right * 20f;
            Assert.That(trigger.Met(far, "Armazém", 9f, AfterPier), Is.True);
            Assert.That(trigger.Met(far, "Armazém", 9f, Nothing), Is.False, "sem a cena anterior");
            Assert.That(trigger.Met(Square, null, 9f, AfterPier), Is.True);
            Assert.That(trigger.Met(Square, "Padaria", 9f, AfterPier), Is.False);
            Assert.That(trigger.Met(far, null, 9f, AfterPier), Is.False);
        }

        [Test]
        public void WindowThatClosesWithoutThePlayerHappensUnseenOnce()
        {
            var trigger = new CinematicScript.Trigger { Radius = 3f, FromHour = 11f, ToHour = 15f, After = "Cais", HappensUnseen = true };
            bool open = false;
            Assert.That(trigger.Lapsed(10f, AfterPier, ref open), Is.False);
            Assert.That(trigger.Lapsed(12f, AfterPier, ref open), Is.False);
            Assert.That(trigger.Lapsed(15f, AfterPier, ref open), Is.True);
            Assert.That(trigger.Lapsed(16f, AfterPier, ref open), Is.False);
        }

        [Test]
        public void PreviousSceneAfterTheWindowWaitsForTheNextDay()
        {
            var trigger = new CinematicScript.Trigger { FromHour = 11f, ToHour = 15f, After = "Cais", HappensUnseen = true };
            bool open = false;
            Assert.That(trigger.Lapsed(12f, Nothing, ref open), Is.False);
            Assert.That(trigger.Lapsed(16f, AfterPier, ref open), Is.False);
            Assert.That(trigger.Lapsed(11f, AfterPier, ref open), Is.False);
            Assert.That(trigger.Lapsed(15f, AfterPier, ref open), Is.True);
        }

        [Test]
        public void ClosedWindowStaysSilentWhenTheSceneNeedsThePlayer()
        {
            var trigger = new CinematicScript.Trigger { FromHour = 11f, ToHour = 15f };
            bool open = true;
            Assert.That(trigger.Lapsed(16f, AfterPier, ref open), Is.False);
        }

        [Test]
        public void PlaceMatchesBuildingName()
        {
            var trigger = new CinematicScript.Trigger { Place = "Padaria" };
            Assert.That(trigger.Met(Square, "Padaria", 9f, Nothing), Is.True);
            Assert.That(trigger.Met(Square, "Escola", 9f, Nothing), Is.False);
            Assert.That(trigger.Met(Square, null, 9f, Nothing), Is.False);
        }
    }
}
