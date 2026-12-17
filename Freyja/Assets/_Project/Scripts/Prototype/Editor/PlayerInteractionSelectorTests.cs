using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    public sealed class PlayerInteractionSelectorTests
    {
        private static readonly Vector3 Origin = Vector3.zero;
        private static readonly Vector3 Forward = Vector3.forward;

        [Test]
        public void ReturnsMinusOneWithoutCandidates()
        {
            int index = PlayerInteractionSelector.Select(Origin, Forward, 2f, new List<PlayerInteractionCandidate>(), null, null);
            Assert.That(index, Is.EqualTo(-1));
        }

        [Test]
        public void PicksNearestAvailableWithinRange()
        {
            var candidates = new List<PlayerInteractionCandidate>
            {
                Candidate("bench-far", "slot", new Vector3(0f, 0f, 1.8f)),
                Candidate("bench-near", "slot", new Vector3(0f, 0f, 1.0f)),
            };

            int index = PlayerInteractionSelector.Select(Origin, Forward, 2f, candidates, null, null);
            Assert.That(candidates[index].ObjectId, Is.EqualTo("bench-near"));
        }

        [Test]
        public void IgnoresOccupiedDisabledAndOutOfRangeCandidates()
        {
            var candidates = new List<PlayerInteractionCandidate>
            {
                Candidate("bench-occupied", "slot", new Vector3(0f, 0f, 0.5f), available: false),
                Candidate("bench-far", "slot", new Vector3(0f, 0f, 3f)),
                Candidate("bench-free", "slot", new Vector3(0f, 0f, 1.5f)),
            };

            int index = PlayerInteractionSelector.Select(Origin, Forward, 2f, candidates, null, null);
            Assert.That(candidates[index].ObjectId, Is.EqualTo("bench-free"));
        }

        [Test]
        public void ReturnsMinusOneWhenNothingIsAvailable()
        {
            var candidates = new List<PlayerInteractionCandidate>
            {
                Candidate("bench-occupied", "slot", new Vector3(0f, 0f, 0.5f), available: false),
            };

            Assert.That(PlayerInteractionSelector.Select(Origin, Forward, 2f, candidates, null, null), Is.EqualTo(-1));
        }

        [Test]
        public void KeepsCurrentTargetWhenNewOneIsNotClearlyCloser()
        {
            var candidates = new List<PlayerInteractionCandidate>
            {
                Candidate("bench-current", "slot", new Vector3(0f, 0f, 1.0f)),
                Candidate("bench-other", "slot", new Vector3(0f, 0f, 0.8f)),
            };

            int index = PlayerInteractionSelector.Select(Origin, Forward, 2f, candidates, "bench-current", "slot");
            Assert.That(candidates[index].ObjectId, Is.EqualTo("bench-current"));
        }

        [Test]
        public void SwitchesWhenNewTargetIsAtLeastHysteresisCloser()
        {
            var candidates = new List<PlayerInteractionCandidate>
            {
                Candidate("bench-current", "slot", new Vector3(0f, 0f, 1.0f)),
                Candidate("bench-other", "slot", new Vector3(0f, 0f, 0.7f)),
            };

            int index = PlayerInteractionSelector.Select(Origin, Forward, 2f, candidates, "bench-current", "slot");
            Assert.That(candidates[index].ObjectId, Is.EqualTo("bench-other"));
        }

        [Test]
        public void DropsCurrentTargetWhenItBecomesUnavailable()
        {
            var candidates = new List<PlayerInteractionCandidate>
            {
                Candidate("bench-current", "slot", new Vector3(0f, 0f, 0.5f), available: false),
                Candidate("bench-other", "slot", new Vector3(0f, 0f, 1.5f)),
            };

            int index = PlayerInteractionSelector.Select(Origin, Forward, 2f, candidates, "bench-current", "slot");
            Assert.That(candidates[index].ObjectId, Is.EqualTo("bench-other"));
        }

        [Test]
        public void BreaksExactTieByObjectIdRegardlessOfInputOrder()
        {
            var forward = new List<PlayerInteractionCandidate>
            {
                Candidate("bench-b", "slot", new Vector3(1f, 0f, 0f)),
                Candidate("bench-a", "slot", new Vector3(-1f, 0f, 0f)),
            };
            var reversed = new List<PlayerInteractionCandidate>(forward);
            reversed.Reverse();

            int first = PlayerInteractionSelector.Select(Origin, Vector3.back, 2f, forward, null, null);
            int second = PlayerInteractionSelector.Select(Origin, Vector3.back, 2f, reversed, null, null);
            Assert.That(forward[first].ObjectId, Is.EqualTo("bench-a"));
            Assert.That(reversed[second].ObjectId, Is.EqualTo("bench-a"));
        }

        [Test]
        public void BreaksExactTieByFacingBeforeIds()
        {
            var candidates = new List<PlayerInteractionCandidate>
            {
                Candidate("bench-a", "slot", new Vector3(-1f, 0f, 0f)),
                Candidate("bench-b", "slot", new Vector3(1f, 0f, 0f)),
            };

            int index = PlayerInteractionSelector.Select(Origin, Vector3.right, 2f, candidates, null, null);
            Assert.That(candidates[index].ObjectId, Is.EqualTo("bench-b"));
        }

        [Test]
        public void IgnoresCandidatesWithoutIdentifiers()
        {
            var candidates = new List<PlayerInteractionCandidate>
            {
                Candidate(string.Empty, "slot", new Vector3(0f, 0f, 0.5f)),
                Candidate("bench", string.Empty, new Vector3(0f, 0f, 0.6f)),
            };

            Assert.That(PlayerInteractionSelector.Select(Origin, Forward, 2f, candidates, null, null), Is.EqualTo(-1));
        }

        [Test]
        public void ConversationPrefersWhoeverIsAheadOverSomeoneCloserAside()
        {
            float ahead = PlayerInteractionSelector.ConversationCost(Origin, Vector3.forward, 2.5f, new Vector3(0f, 0f, 1.7f));
            float aside = PlayerInteractionSelector.ConversationCost(Origin, Vector3.forward, 2.5f, new Vector3(0.8f, 0f, 0.8f));
            float behind = PlayerInteractionSelector.ConversationCost(Origin, Vector3.forward, 2.5f, new Vector3(0f, 0f, -0.6f));
            Assert.That(ahead, Is.LessThan(aside));
            Assert.That(aside, Is.LessThan(behind));
        }

        [Test]
        public void ConversationPrefersNearestInTheSameDirection()
        {
            float near = PlayerInteractionSelector.ConversationCost(Origin, Vector3.forward, 2.5f, new Vector3(0f, 0f, 1f));
            float far = PlayerInteractionSelector.ConversationCost(Origin, Vector3.forward, 2.5f, new Vector3(0f, 0f, 2f));
            Assert.That(near, Is.LessThan(far));
        }

        private static PlayerInteractionCandidate Candidate(string objectId, string slotId, Vector3 position, bool available = true)
        {
            return new PlayerInteractionCandidate(objectId, slotId, position, available);
        }
    }
}
