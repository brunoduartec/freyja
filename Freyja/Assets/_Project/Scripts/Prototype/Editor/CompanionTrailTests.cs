using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    public sealed class CompanionTrailTests
    {
        private static CompanionTrail Walk(params Vector3[] corners)
        {
            var trail = new CompanionTrail();
            for (int i = 1; i < corners.Length; i++)
                for (float share = 0f; share <= 1f; share += .02f) trail.Record(Vector3.Lerp(corners[i - 1], corners[i], share));
            return trail;
        }

        [Test]
        public void FollowersStayOnThePathAlreadyWalked()
        {
            CompanionTrail trail = Walk(Vector3.zero, new Vector3(0f, 0f, 6f), new Vector3(6f, 0f, 6f));
            Assert.That(trail.Behind(new Vector3(6f, 0f, 6f), 1.5f, out Vector3 point, out Vector3 heading), Is.True);
            Assert.That(Vector3.Distance(point, new Vector3(4.5f, 0f, 6f)), Is.LessThan(.05f));
            Assert.That(Vector3.Dot(heading, Vector3.right), Is.GreaterThan(.99f));
            // Na curva, passa pela quina que ele dobrou e não corta caminho.
            trail.Behind(new Vector3(6f, 0f, 6f), 7f, out point, out _);
            Assert.That(point.x, Is.LessThan(.1f));
        }

        [Test]
        public void WalkingBackAndForthNeverPutsAFollowerOnTopOfNilo()
        {
            CompanionTrail trail = Walk(Vector3.zero, new Vector3(0f, 0f, 4f), new Vector3(0f, 0f, 2f));
            var nilo = new Vector3(0f, 0f, 2f);
            Assert.That(trail.Behind(nilo, 1.6f, out Vector3 point, out _), Is.True);
            Assert.That(Vector3.Distance(point, nilo), Is.EqualTo(1.6f).Within(.05f));
        }

        [Test]
        public void ALeapStartsANewPath()
        {
            CompanionTrail trail = Walk(Vector3.zero, new Vector3(0f, 0f, 5f));
            trail.Record(new Vector3(0f, -40f, 5f));
            Assert.That(trail.Count, Is.EqualTo(1));
            Assert.That(trail.Behind(new Vector3(0f, -40f, 5f), 1.5f, out _, out _), Is.False);
        }

        [Test]
        public void TheDoorIsTheLastPointOutside()
        {
            CompanionTrail trail = Walk(Vector3.zero, new Vector3(0f, 0f, 5f));
            Assert.That(trail.Latest(point => point.z < 3f, out Vector3 door), Is.True);
            Assert.That(door.z, Is.InRange(2.5f, 3f));
            Assert.That(trail.Latest(point => point.z > 9f, out _), Is.False);
        }

        [Test]
        public void TheHeightOfAStairDoesNotCountAsDistance()
        {
            CompanionTrail trail = Walk(Vector3.zero, new Vector3(0f, 6f, 6f));
            trail.Behind(new Vector3(0f, 6f, 6f), 2f, out Vector3 point, out _);
            Assert.That(point.z, Is.EqualTo(4f).Within(.05f));
            Assert.That(point.y, Is.EqualTo(4f).Within(.05f));
        }
    }
}
