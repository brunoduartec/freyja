using NUnit.Framework;

namespace Freyja.Prototype.Tests
{
    public sealed class RescueWaveTests
    {
        [Test]
        public void TwoPullsAndReleaseReachThePier()
        {
            var wave = new RescueWave();
            for (int i = 0; i < 2; i++)
            {
                wave.Advance(1f, true);
                Assert.IsTrue(wave.Bracing);
                wave.Advance(RescueWave.Period - 1, false);
                Assert.AreEqual(i + 1, wave.Pulls);
            }
            wave.Advance(12, true);
            Assert.AreEqual(0f, wave.Distance);
        }

        [Test]
        public void HoldingThroughSurgeLosesGroundButNoPermanentFailure()
        {
            var wave = new RescueWave();
            wave.Advance(RescueWave.Period * 2, false);
            wave.Advance(1, true);
            wave.Advance(RescueWave.Period - 1, false);
            Assert.AreEqual(1, wave.Pulls);
            wave.Advance(3, true);
            Assert.IsTrue(wave.Slipped);
            Assert.AreEqual(0, wave.Pulls);
            wave.Advance(RescueWave.Period - 3, false);
            wave.Advance(1, true);
            wave.Advance(2.1f, false);
            Assert.AreEqual(1, wave.Pulls);
        }
    }
}
