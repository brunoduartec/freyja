using System.Linq;
using NUnit.Framework;

namespace Freyja.Prototype.Tests
{
    /// <summary>As lembranças de quem foi possuído e a manhã depois da primeira morte (spec 258).</summary>
    public sealed class MemoryVoicesTests
    {
        private static string[] Lines => MemoryVoices.Whole.Values.Concat(MemoryVoices.Broken.Values).Concat(MemoryVoices.Blank.Values)
            .Concat(MemoryVoices.BlankInMourning.Values).Concat(MemoryVoices.Rumor.Values).Append(MemoryVoices.Disbelief).ToArray();

        [TestCase(1, 1, true, false, "Whole")]
        [TestCase(1, 3, true, true, "Whole")]
        [TestCase(1, 1, false, true, "None")]
        [TestCase(1, 2, false, false, "None")]
        [TestCase(1, 2, false, true, "Broken")]
        [TestCase(3, 4, false, true, "Broken")]
        public void OnlyTheCuredTellItWhole(int day, int today, bool cured, bool known, string expected) =>
            Assert.That(MemoryVoices.Told(day, today, cured, known).ToString(), Is.EqualTo(expected));

        [Test]
        public void EveryPossessedHasBothVersions()
        {
            var keepers = Campaign.Suspects.Select(name => (1, name)).Append((2, Campaign.Possessed(2))).Append((3, Campaign.Possessed(3))).ToArray();
            CollectionAssert.AreEquivalent(keepers, MemoryVoices.Whole.Keys);
            CollectionAssert.AreEquivalent(keepers, MemoryVoices.Broken.Keys);
            CollectionAssert.AreEquivalent(Campaign.Suspects.Append(Campaign.Possessed(2)), MemoryVoices.Blank.Keys);
        }

        [Test]
        public void EveryMemoryHasATitle()
        {
            for (int day = 1; day <= Campaign.LastDay; day++)
                foreach (bool whole in new[] { true, false })
                    Assert.IsTrue(NotebookTitles.ById.ContainsKey(MemoryVoices.Record(day, whole)), $"{day} {whole}");
        }

        [Test]
        public void NobodyExplainsOrConfesses()
        {
            CollectionAssert.AllItemsAreUnique(Lines);
            foreach (string line in Lines)
            {
                Assert.LessOrEqual(line.Length, 245, line);
                foreach (string word in new[] { "Maura", "Seixas", "tempestade", "maldição", "possu", "matei", "matou", "faca" })
                    Assert.That(line, Does.Not.Contain(word));
            }
        }

        [Test]
        public void TheVillageNeverBlamesTheRightPerson()
        {
            foreach (string killer in Campaign.Suspects)
                foreach (string victim in new[] { "Raul Marçal", "Lídia Pires", "Marina Costa" })
                {
                    string blamed = MemoryVoices.Scapegoat(killer, victim);
                    Assert.That(blamed, Is.Not.EqualTo(killer));
                    Assert.IsTrue(MemoryVoices.Rumor.ContainsKey(blamed));
                }
            string later = MemoryVoices.Scapegoat(Campaign.Possessed(2), "Clara Faria");
            Assert.That(later, Is.Not.EqualTo(Campaign.Possessed(2)));
            Assert.IsTrue(MemoryVoices.Rumor.ContainsKey(later));
            Assert.That(MemoryVoices.Scapegoat("Rosa Marçal", "Lídia Pires"), Is.EqualTo("Artur Marçal"));
            Assert.That(MemoryVoices.Scapegoat("Nuno Pires", "Marina Costa"), Is.EqualTo("Artur Marçal"));
        }

        [TestCase("Nuno Pires", "Lídia Pires", true)]
        [TestCase("Rita Nogueira", "Joana Nogueira", true)]
        [TestCase("Rita Nogueira", "Mauro Neves", false)]
        [TestCase("Artur Marçal", null, false)]
        public void GriefWaitsOneDay(string name, string lost, bool waits) =>
            Assert.That(MemoryVoices.FreshGrief(name, lost), Is.EqualTo(waits));
    }
}
