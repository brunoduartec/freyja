using NUnit.Framework;

namespace Freyja.Prototype.Tests
{
    public sealed class ChimneySmokeTests
    {
        private const float Life = 6f;

        [TestCase(5.9f, false)]
        [TestCase(6f, true)]
        [TestCase(7.2f, true)]
        [TestCase(7.5f, false)]
        [TestCase(12f, false)]
        [TestCase(18.9f, false)]
        [TestCase(19f, true)]
        [TestCase(21f, false)]
        public void HousesSmokeOnlyAtBreakfastAndDinner(float hour, bool expected) =>
            Assert.That(ChimneySmoke.IsMealTime(hour), Is.EqualTo(expected));

        [TestCase(true, 3f, 1f)]
        [TestCase(true, 12f, 1f)]
        [TestCase(false, 12f, 0.5f)]
        [TestCase(false, 19f, 0f)]
        [TestCase(false, 5f, 0f)]
        public void OvenRestsLowByDayAndKeepsOnlyEmbersAtNight(bool baking, float hour, float expected) =>
            Assert.That(HearthFire.OvenLevel(baking, hour), Is.EqualTo(expected));

        [Test]
        public void StoppingLetsTheLastPuffsFinish()
        {
            var flow = new SmokeFlow(Life);
            Assert.That(flow.Alive(0f), Is.False);
            Assert.That(flow.Update(true, 10f, false), Is.True);
            Assert.That(flow.From, Is.EqualTo(10f));
            Assert.That(flow.Update(true, 11f, false), Is.False);

            Assert.That(flow.Update(false, 40f, false), Is.True);
            Assert.That(flow.Until, Is.EqualTo(40f + SmokeFlow.FadeOut), "O que já nasceu não muda de tamanho");
            Assert.That(flow.Alive(40f + SmokeFlow.FadeOut + Life - .1f), Is.True);
            Assert.That(flow.Alive(40f + SmokeFlow.FadeOut + Life + .1f), Is.False);
        }

        [Test]
        public void RestartingWaitsForTheOldPuffs()
        {
            var flow = new SmokeFlow(Life);
            flow.Update(true, 10f, false);
            flow.Update(false, 40f, false);
            Assert.That(flow.Update(true, 42f, false), Is.False, "Recomeçar agora apagaria os tufos no ar");
            Assert.That(flow.Update(true, 48f, false), Is.True);
            Assert.That(flow.From, Is.EqualTo(48f));
        }

        [Test]
        public void AJumpInTheHourShowsTheFinalState()
        {
            var flow = new SmokeFlow(Life);
            flow.Update(true, 10f, true);
            Assert.That(flow.From, Is.LessThanOrEqualTo(10f - Life), "A coluna já aparece inteira");
            flow.Update(false, 20f, true);
            Assert.That(flow.Alive(20f), Is.False);
        }
    }
}
