using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    public sealed class WetGroundTests
    {
        [Test]
        public void AChuvaEscureceAntesDeEncherAsPocas()
        {
            var water = new WetGround.Water();
            water.Advance(true, WetGround.Water.SoakSeconds, 0f);
            Assert.AreEqual(1f, water.Damp, .001f);
            Assert.That(water.Puddles, Is.InRange(.1f, .5f));
            water.Advance(true, WetGround.Water.FillSeconds, 0f);
            Assert.AreEqual(1f, water.Puddles, .001f);
        }

        [Test]
        public void AsPocasSaoAsUltimasASecar()
        {
            var water = new WetGround.Water { Damp = 1f, Puddles = 1f };
            water.Advance(false, WetGround.Water.DampSeconds, 0f);
            Assert.AreEqual(0f, water.Damp, .001f);
            Assert.Greater(water.Puddles, .4f);
            Assert.IsFalse(water.Dry);
            water.Advance(false, WetGround.Water.PuddleSeconds, 0f);
            Assert.IsTrue(water.Dry);
        }

        [Test]
        public void UmPuloNoRelogioTambemSeca()
        {
            var water = new WetGround.Water { Damp = 1f, Puddles = 1f };
            water.Advance(false, .02f, WetGround.Elapsed(18f, 6f));
            Assert.IsTrue(water.Dry);
        }

        [Test]
        public void ORelogioAtravessaAMeiaNoiteEIgnoraUmPassoAtras()
        {
            Assert.AreEqual(1f, WetGround.Elapsed(23.5f, .5f), .001f);
            Assert.AreEqual(0f, WetGround.Elapsed(9f, 9f));
            Assert.AreEqual(0f, WetGround.Elapsed(9f, 8.9f));
        }

        [Test]
        public void SoPedraETerraSeguramPoca()
        {
            Assert.Greater(WetGround.Soil("Paving").Hold, 0f);
            Assert.Greater(WetGround.Soil("Terra").Hold, 0f);
            Assert.AreEqual(0f, WetGround.Soil("BeachSand").Hold);
            Assert.AreEqual(0f, WetGround.Soil("Grass").Hold);
            foreach (string layer in new[] { "Paving", "Terra", "BeachSand", "Grass", "" })
                Assert.That(WetGround.Soil(layer).Dark, Is.InRange(.1f, .6f));
        }
    }
}
