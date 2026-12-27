using NUnit.Framework;
using UnityEngine;
using Alert = Freyja.Prototype.PolicePatrol.Alert;
using Mode = Freyja.Prototype.PolicePatrol.Mode;

namespace Freyja.Prototype.Tests
{
    public sealed class PolicePatrolTests
    {
        private static readonly Vector3 Seen = new(2f, 0f, 4f), Hidden = new(8f, 0f, 5f);

        [Test]
        public void RetreatDuringWarningRestoresInterruptedStop()
        {
            var alert = new Alert();
            alert.Question();
            alert.Step(.1f, true, Seen, false);
            Assert.That(alert.Current, Is.EqualTo(Mode.Suspect));
            alert.Step(Alert.WarningSeconds * .5f, true, Seen, false);
            alert.Step(.1f, false, Hidden, false);
            Assert.That(alert.Current, Is.EqualTo(Mode.Question));
            Assert.That(alert.LastSeen, Is.EqualTo(Seen));
        }

        [Test]
        public void LostContactDoesNotMoveSearchLocationAndSeeingNiloRestartsChase()
        {
            var alert = Chase();
            alert.Step(.1f, false, Hidden, true);
            Assert.That(alert.Current, Is.EqualTo(Mode.Search));
            Assert.That(alert.LastSeen, Is.EqualTo(Seen));
            alert.Step(.1f, true, Hidden, false);
            Assert.That(alert.Current, Is.EqualTo(Mode.Chase));
            Assert.That(alert.LastSeen, Is.EqualTo(Hidden));
            alert.Step(.1f, false, Seen, false);
            alert.Step(Alert.SearchSeconds, false, Seen, false);
            Assert.That(alert.Current, Is.EqualTo(Mode.Patrol));
        }

        [Test]
        public void ModalStopsExposureAndSightUntilResumed()
        {
            var alert = new Alert();
            alert.Step(.1f, true, Seen, false);
            alert.Step(Alert.WarningSeconds * .8f, true, Seen, false);
            Assert.That(alert.Step(0f, false, Hidden, true), Is.False);
            Assert.That(alert.Current, Is.EqualTo(Mode.Suspect));
            Assert.That(alert.LastSeen, Is.EqualTo(Seen));
            alert.Step(Alert.WarningSeconds * .25f, true, Seen, false);
            Assert.That(alert.Current, Is.EqualTo(Mode.Chase));
        }

        [Test]
        public void CaptureFiresOnceAndNeedsFreshExposureAfterRecovery()
        {
            var alert = Chase();
            Assert.That(alert.Step(.1f, true, Seen, false), Is.False);
            Assert.That(alert.Step(.1f, true, Seen, true), Is.True);
            Assert.That(alert.Current, Is.EqualTo(Mode.Recovery));
            Assert.That(alert.Step(.1f, true, Hidden, true), Is.False);
            alert.Step(Alert.RecoverySeconds, true, Hidden, true);
            Assert.That(alert.Current, Is.EqualTo(Mode.Patrol));
            Assert.That(alert.Step(.1f, true, Hidden, true), Is.False);
            Assert.That(alert.Current, Is.EqualTo(Mode.Suspect));
        }

        [Test]
        public void SunsetResetCancelsImminentCapture()
        {
            var alert = Chase();
            alert.Reset(3f);
            Assert.That(alert.Step(.1f, true, Seen, true), Is.False);
            Assert.That(alert.Current, Is.EqualTo(Mode.Patrol));
            Assert.That(alert.LastSeen, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void SightRespectsWallsAndFacing()
        {
            var officer = new GameObject("Police sight origin");
            var partner = new GameObject("Police sight partner");
            var nilo = new GameObject("Police sight target");
            var wall = new GameObject("Police sight wall");
            try
            {
                officer.transform.position = new Vector3(3500f, 0f, 3500f);
                nilo.transform.position = officer.transform.position + Vector3.forward * 6f;
                wall.transform.position = officer.transform.position + new Vector3(0f, 1.1f, 3f);
                wall.AddComponent<BoxCollider>().size = new Vector3(2f, 2.2f, .35f);
                var sight = new PoliceSight(nilo.transform, officer.transform, partner.transform);
                Physics.SyncTransforms();
                Assert.That(sight.Sees(officer.transform, nilo.transform.position), Is.False);
                wall.SetActive(false);
                Physics.SyncTransforms();
                Assert.That(sight.Sees(officer.transform, nilo.transform.position), Is.True);
                officer.transform.forward = Vector3.back;
                Assert.That(sight.Sees(officer.transform, nilo.transform.position), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(wall);
                Object.DestroyImmediate(nilo);
                Object.DestroyImmediate(partner);
                Object.DestroyImmediate(officer);
            }
        }

        private static Alert Chase()
        {
            var alert = new Alert();
            alert.Step(.1f, true, Seen, false);
            alert.Step(Alert.WarningSeconds, true, Seen, false);
            Assert.That(alert.Current, Is.EqualTo(Mode.Chase));
            return alert;
        }
    }
}
