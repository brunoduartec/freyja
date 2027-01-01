using System.Collections.Generic;
using System.IO;
using System.Linq;
using Freyja.Prototype.Missions;
using NUnit.Framework;

namespace Freyja.Prototype.Tests
{
    /// <summary>A lista do que dá para mexer na ilha: nomes, sons e frases.</summary>
    public sealed class IslandTouchesTests
    {
        private const int LongestLabel = 32, LongestLine = 90;

        private static IslandTouches.Rule[] Rules => IslandTouches.Rules().ToArray();

        [TestCase("INT-045_poltrona (2)", "poltrona")]
        [TestCase("poltrona_01", "poltrona")]
        [TestCase("interior_mesa_de_registro_105_01", "interior mesa de registro")]
        [TestCase("INT-121 caixa de sementes", "caixa de sementes")]
        [TestCase("Vidro do lampião", "vidro do lampião")]
        [TestCase("Poço (Tripo)", "poço (tripo")]
        public void PiecesShareOneName(string inScene, string key) => Assert.That(IslandTouches.Key(inScene), Is.EqualTo(key));

        [Test]
        public void EveryNameIsNormalizedAndBelongsToOneRule()
        {
            var seen = new HashSet<string>();
            foreach (string name in Rules.SelectMany(rule => rule.Names))
            {
                Assert.That(IslandTouches.Key(name), Is.EqualTo(name));
                Assert.That(seen.Add(name), Is.True, "Nome em duas regras: " + name);
            }
        }

        [Test]
        public void EveryRuleHasALabelThatFitsAndSomethingToSay()
        {
            foreach (IslandTouches.Rule rule in Rules)
            {
                Assert.That(rule.Label, Is.Not.Null.And.Length.LessThanOrEqualTo(LongestLabel));
                if (rule.Does == IslandTouches.Act.Look) Assert.That(rule.Lines, Is.Not.Empty, rule.Label);
                foreach (string line in rule.Lines) Assert.That(line.Length, Is.LessThanOrEqualTo(LongestLine), line);
            }
        }

        [Test]
        public void EverySoundIsInTheLibrary()
        {
            string[] keys = Directory.GetFiles("Assets", "FreyjaAudioLibrary.asset", SearchOption.AllDirectories)
                .SelectMany(File.ReadAllLines).Where(line => line.Contains("key: ")).Select(line => line.Split(':')[1].Trim()).ToArray();
            Assert.That(keys, Is.Not.Empty);
            foreach (IslandTouches.Rule rule in Rules)
                if (rule.Sound != null) Assert.That(keys, Does.Contain(rule.Sound), rule.Label);
        }
    }
}
