using NUnit.Framework;

namespace Freyja.Prototype.Tests
{
    public sealed class JumpGraceTests
    {
        private const float Frame = .02f;

        private static bool Step(ref JumpGrace grace, bool pressed, bool grounded, bool jumping = false, bool allowed = true) =>
            grace.Step(allowed, pressed, grounded, jumping, Frame);

        [Test]
        public void OnePressMakesOneJump()
        {
            var grace = new JumpGrace();
            Assert.That(Step(ref grace, true, true), Is.True);
            Assert.That(Step(ref grace, false, true), Is.False);
            Assert.That(Step(ref grace, false, false, jumping: true), Is.False);
        }

        [Test]
        public void TheLedgeStillCountsForAMoment()
        {
            var grace = new JumpGrace();
            Step(ref grace, false, true);
            for (int i = 0; i < 4; i++) Step(ref grace, false, false);
            Assert.That(Step(ref grace, true, false), Is.True);
        }

        [Test]
        public void FallingTooLongDoesNotJump()
        {
            var grace = new JumpGrace();
            Step(ref grace, false, true);
            for (int i = 0; i < 8; i++) Step(ref grace, false, false);
            Assert.That(Step(ref grace, true, false), Is.False);
        }

        [Test]
        public void AnEarlyPressWaitsForTheGround()
        {
            var grace = new JumpGrace();
            Step(ref grace, true, false, jumping: true);
            for (int i = 0; i < 3; i++) Assert.That(Step(ref grace, false, false, jumping: true), Is.False);
            Assert.That(Step(ref grace, false, true), Is.True);
        }

        [Test]
        public void NoSecondJumpInTheAir()
        {
            var grace = new JumpGrace();
            Step(ref grace, true, true);
            Assert.That(Step(ref grace, true, false, jumping: true), Is.False);
        }

        [Test]
        public void ALostControlForgetsThePress()
        {
            var grace = new JumpGrace();
            Step(ref grace, true, false, jumping: true);
            Step(ref grace, false, true, allowed: false);
            Assert.That(Step(ref grace, false, true), Is.False);
        }
    }
}
