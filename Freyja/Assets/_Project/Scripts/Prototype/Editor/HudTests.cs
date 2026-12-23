using NUnit.Framework;
using UnityEngine;
using Button = Freyja.Prototype.IslandInput.Button;

namespace Freyja.Prototype.Tests
{
    /// <summary>Relógio de sol e desenho das teclas do HUD (spec 241, etapa 2).</summary>
    public sealed class HudTests
    {
        [Test]
        public void SunCrossesTheArcFromDawnToSunset()
        {
            Assert.AreEqual(0f, SunDial.Progress(6f), 1e-4f);
            Assert.AreEqual(.5f, SunDial.Progress(12f), 1e-4f);
            Assert.AreEqual(1f, SunDial.Progress(18f), 1e-4f);
            Assert.Less(SunDial.Position(0f).x, -.99f);
            Assert.Greater(SunDial.Position(.5f).y, .99f);
            Assert.Greater(SunDial.Position(1f).x, .99f);
        }

        [Test]
        public void SunLeavesAtSunsetAndWarnsHalfAnHourBefore()
        {
            Assert.IsFalse(SunDial.IsDay(5.99f));
            Assert.IsTrue(SunDial.IsDay(6f));
            Assert.IsFalse(SunDial.IsDay(18f));
            Assert.IsFalse(SunDial.IsEnding(17.49f));
            Assert.IsTrue(SunDial.IsEnding(17.5f));
            Assert.IsFalse(SunDial.IsEnding(18f));
        }

        [TestCase(Button.Act, false, 0)]
        [TestCase(Button.Notebook, false, 0)]
        [TestCase(Button.Act, true, 1)]
        [TestCase(Button.Back, true, 1)]
        [TestCase(Button.Map, true, 2)]
        [TestCase(Button.Inventory, true, 2)]
        public void ShapeFollowsTheDevice(object button, bool gamepad, int shape) =>
            Assert.AreEqual(shape, (int)KeyGlyph.ShapeOf((Button)button, gamepad));

        [Test]
        public void PlayStationNamesBecomeDrawnMarks()
        {
            Assert.AreEqual(KeyGlyph.Mark.Cross, KeyGlyph.MarkOf("Cruz"));
            Assert.AreEqual(KeyGlyph.Mark.Circle, KeyGlyph.MarkOf("Círculo"));
            Assert.AreEqual(KeyGlyph.Mark.Triangle, KeyGlyph.MarkOf("Triângulo"));
            Assert.AreEqual(KeyGlyph.Mark.Text, KeyGlyph.MarkOf("L1"));
        }

        [Test]
        public void KeyGrowsWithItsNameAndRoundButtonDoesNot()
        {
            Assert.AreEqual(30f, KeyGlyph.Width(KeyGlyph.Shape.Key, 30f, 9f));
            Assert.Greater(KeyGlyph.Width(KeyGlyph.Shape.Key, 30f, 48f), 48f);
            Assert.AreEqual(30f, KeyGlyph.Width(KeyGlyph.Shape.Round, 30f, 48f));
        }
    }
}
