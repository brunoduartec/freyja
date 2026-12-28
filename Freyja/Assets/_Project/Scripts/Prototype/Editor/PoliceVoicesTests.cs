using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Freyja.Prototype.Tests
{
    /// <summary>Toda a vila tem o que dizer da dupla, e ninguém explica por que ela procura os três (spec 249).</summary>
    public sealed class PoliceVoicesTests
    {
        private static IEnumerable<string> Spoken(PoliceVoices.Voice voice) =>
            new[] { voice.Near, voice.Second, voice.Helped, voice.Third, voice.Gone, voice.Reply }.Where(text => text != null);

        [Test]
        public void EveryResidentSpeaksOnEveryDay()
        {
            CollectionAssert.AreEquivalent(KnownFaces.Notes.Keys.Except(new[] { "Lara", "Breno" }), PoliceVoices.ByName.Keys);
            foreach ((string name, PoliceVoices.Voice voice) in PoliceVoices.ByName)
                foreach (string text in new[] { voice.Near, voice.AskSecond, voice.Second, voice.AskThird, voice.Third, voice.Gone, voice.Reply })
                    Assert.That(text, Is.Not.Null.And.Not.Empty, name);
        }

        [Test]
        public void NobodyRepeatsAnotherPerson()
        {
            string[] lines = PoliceVoices.ByName.Values.SelectMany(Spoken).Concat(PoliceVoices.Possessed.Values.SelectMany(lost => new[] { lost.Answer, lost.Reply })).ToArray();
            CollectionAssert.AllItemsAreUnique(lines);
        }

        [Test]
        public void LinesFitWhereTheyAreShown()
        {
            foreach ((string name, PoliceVoices.Voice voice) in PoliceVoices.ByName)
            {
                Assert.LessOrEqual(voice.Reply.Length, PoliceVoices.LongestReply, name);
                Assert.LessOrEqual(voice.Near.Length, 90, name);
                foreach (string answer in Spoken(voice)) Assert.LessOrEqual(answer.Length, 215, name + ": " + answer);
            }
            foreach (var lost in PoliceVoices.Possessed.Values) Assert.LessOrEqual(lost.Reply.Length, PoliceVoices.LongestReply);
        }

        [Test]
        public void TheMotiveStaysOpen()
        {
            foreach ((string name, PoliceVoices.Voice voice) in PoliceVoices.ByName)
                foreach (string text in Spoken(voice)) Assert.That(text, Does.Not.Contain("Maura"), name);
        }

        [Test]
        public void OnlyIslandersOfTheDayLoseTheirVoice() =>
            CollectionAssert.AreEquivalent(new[] { Campaign.Possessed(2), Campaign.Possessed(3) }, PoliceVoices.Possessed.Keys);
    }
}
