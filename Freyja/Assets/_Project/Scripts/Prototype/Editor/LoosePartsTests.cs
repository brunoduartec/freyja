using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    /// <summary>Saias, cabelos e mochila: a mola fica no limite, o teleporte não chicoteia e a borda não rasga.</summary>
    public sealed class LoosePartsTests
    {
        [TestCase(1f / 240f)]
        [TestCase(1f / 30f)]
        [TestCase(.5f)]
        [TestCase(10f)]
        public void TheSpringStaysInsideItsLimits(float dt)
        {
            var spring = new LooseSpring();
            for (int i = 0; i < 500; i++)
            {
                spring.Step(i % 2 == 0 ? 40f : -40f, i % 3 == 0 ? 5000f : -5000f, 2.5f, .25f, -2f, 6f, dt);
                Assert.That(spring.Value, Is.InRange(-2f, 6f));
                Assert.That(float.IsNaN(spring.Speed), Is.False);
            }
        }

        [Test]
        public void TheSpringSettlesAndStandsStillWhenPaused()
        {
            var spring = new LooseSpring { Value = 5f };
            spring.Step(0f, 100f, 1.8f, .25f, -6f, 6f, 0f);
            Assert.That(spring.Value, Is.EqualTo(5f));
            for (int i = 0; i < 300; i++) spring.Step(0f, 0f, 1.8f, .25f, -6f, 6f, 1f / 60f);
            Assert.That(Mathf.Abs(spring.Value), Is.LessThan(.01f));
        }

        [Test]
        public void ATeleportPushesNothing()
        {
            var tracker = new LooseTracker();
            Assert.That(tracker.Track(Vector3.zero, .016f, out _, out _), Is.False);
            Assert.That(tracker.Track(new Vector3(0f, 0f, .03f), .016f, out Vector3 speed, out _), Is.True);
            Assert.That(speed.z, Is.GreaterThan(0f));
            Assert.That(tracker.Track(new Vector3(80f, 0f, 0f), .016f, out speed, out Vector3 push), Is.False);
            Assert.That(speed, Is.EqualTo(Vector3.zero));
            Assert.That(push, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void TheWeightRampsWithoutAStep()
        {
            Assert.That(LooseMath.Smooth(9f, -3f, 12f), Is.Zero);
            Assert.That(LooseMath.Smooth(9f, -3f, -5f), Is.EqualTo(1f));
            float last = 0f;
            for (float y = 9f; y >= -3f; y -= .5f)
            {
                float next = LooseMath.Smooth(9f, -3f, y);
                Assert.That(next - last, Is.InRange(0f, .07f));
                last = next;
            }
            Assert.That(LooseMath.Band(0f, -5f, 5f), Is.EqualTo(1f));
            Assert.That(LooseMath.Band(7f, -5f, 5f), Is.Zero);
        }

        [Test]
        public void CopiesOfAPointMoveTogether()
        {
            // Dois triângulos com a aresta do meio duplicada, como numa emenda de textura.
            var points = new[] { Vector3.zero, Vector3.right, Vector3.up, Vector3.right, Vector3.up, Vector3.one };
            int[] same = LooseMath.Weld(points, .001f, out int count);
            Assert.That(count, Is.EqualTo(4));
            float[] result = LooseMath.Relax(new[] { 0f, 1f, 0f, 0f, 1f, 1f }, same, count, new[] { 0, 1, 2, 3, 4, 5 }, 2);
            Assert.That(result[1], Is.EqualTo(result[3]));
            Assert.That(result[2], Is.EqualTo(result[4]));
            Assert.That(result, Has.All.InRange(0f, 1f));
        }

        [Test]
        public void TurningKeepsTheDistanceToThePivot()
        {
            Vector3 turned = LooseMath.Rotate(Vector3.down, Vector3.Cross(Vector3.down, Vector3.back), 6f);
            Assert.That(turned.magnitude, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(turned.z, Is.EqualTo(-Mathf.Sin(6f * Mathf.Deg2Rad)).Within(1e-5f));
        }
    }
}
