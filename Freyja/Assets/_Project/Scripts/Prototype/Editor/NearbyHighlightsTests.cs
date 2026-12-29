using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    public sealed class NearbyHighlightsTests
    {
        private readonly List<GameObject> made = new List<GameObject>();
        private readonly List<HighlightCandidate> all = new List<HighlightCandidate>(), chosen = new List<HighlightCandidate>();

        [TearDown]
        public void Clean()
        {
            foreach (GameObject thing in made) Object.DestroyImmediate(thing);
            made.Clear();
            all.Clear();
        }

        private Transform Thing()
        {
            var thing = new GameObject("objeto");
            made.Add(thing);
            return thing.transform;
        }

        private Transform Add(float x, bool open = true)
        {
            Transform thing = Thing();
            all.Add(new HighlightCandidate(thing, new Vector3(x, 0f, 0f), open));
            return thing;
        }

        private void Select(Transform announced = null) =>
            NearbyHighlights.Select(Vector3.zero, all, announced, place => place.x >= 0f, chosen);

        [Test]
        public void KeepsOnlyWhatIsInRangeOpenAndOnThisSideOfTheWall()
        {
            Transform near = Add(2f);
            Add(NearbyHighlights.Range + .1f);
            Add(1f, open: false);
            Add(-1f);
            Add(1f).gameObject.SetActive(false);
            Transform announced = Add(.5f);
            Select(announced);
            Assert.That(chosen.ConvertAll(each => each.Thing), Is.EqualTo(new[] { near }));
        }

        [Test]
        public void KeepsTheNearestUpToTheLimit()
        {
            for (int i = NearbyHighlights.Limit + 2; i > 0; i--) Add(i * .4f);
            Select();
            Assert.That(chosen.Count, Is.EqualTo(NearbyHighlights.Limit));
            Assert.That(chosen[0].Place.x, Is.EqualTo(.4f).Within(.001f));
            Assert.That(chosen[chosen.Count - 1].Place.x, Is.EqualTo(NearbyHighlights.Limit * .4f).Within(.001f));
        }

        [Test]
        public void SameObjectCountsOnceFromItsNearestPoint()
        {
            Transform step = Add(3f);
            all.Add(new HighlightCandidate(step, new Vector3(1f, 0f, 0f), true));
            all.Add(new HighlightCandidate(step, new Vector3(2f, 0f, 0f), true));
            Select();
            Assert.That(chosen.Count, Is.EqualTo(1));
            Assert.That(chosen[0].Place.x, Is.EqualTo(1f));
        }

        [TestCase(0f, .4f)]
        [TestCase(4f, .4f)]
        [TestCase(5f, .2f)]
        [TestCase(6f, 0f)]
        [TestCase(9f, 0f)]
        public void FadesWithDistance(float distance, float alpha) =>
            Assert.That(NearbyHighlights.Alpha(distance), Is.EqualTo(alpha).Within(.001f));
    }
}
