using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    public sealed class GroundMarksTests
    {
        [Test]
        public void OBufferDaAVoltaEReusaAMaisVelha()
        {
            int next = 0;
            int[] slots = Enumerable.Range(0, 5).Select(_ => GroundMarks.Take(ref next, 3)).ToArray();
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 0, 1 }, slots);
        }

        [Test]
        public void APegadaFicaInteiraEDepoisSomeSemDegrau()
        {
            Assert.AreEqual(1f, GroundMarks.Fade(0f, 45f));
            Assert.AreEqual(1f, GroundMarks.Fade(27f, 45f));
            Assert.AreEqual(.5f, GroundMarks.Fade(36f, 45f), .001f);
            Assert.AreEqual(0f, GroundMarks.Fade(45f, 45f), .001f);
            Assert.AreEqual(0f, GroundMarks.Fade(90f, 45f));
        }

        [Test]
        public void OMarApagaAPegadaDaBeira()
        {
            Assert.AreEqual(GroundMarks.WashedLife, GroundMarks.SandLifeAt(0f), .001f);
            Assert.AreEqual(GroundMarks.SandLife, GroundMarks.SandLifeAt(1f), .001f);
            Assert.That(GroundMarks.SandLifeAt(.35f), Is.InRange(40f, 120f));
        }

        [Test]
        public void APegadaNaAreiaGuardaFunduraRumoELado()
        {
            Color walk = GroundMarks.Sunk(new Vector3(0f, 3f, -2f), GroundMarks.WalkDepth, true);
            Assert.AreEqual(GroundMarks.WalkDepth, walk.r, .001f);
            Assert.AreEqual(.5f, walk.g, .001f);
            Assert.AreEqual(0f, walk.b, .001f);
            Assert.AreEqual(0f, walk.a);
            Assert.AreEqual(1f, GroundMarks.Sunk(Vector3.right, 1f, false).a);
        }

        [Test]
        public void OsPesSeAlternamNoRumoDoPasso()
        {
            var gait = new GroundMarks.Gait();
            bool? last = null;
            int steps = 0;
            for (int i = 0; i <= 100; i++)
            {
                if (!gait.Advance(new Vector3(i * .05f, 0f, 0f), i * .02f, out Vector3 heading, out bool left)) continue;
                Assert.AreEqual(1f, heading.x, .001f);
                if (last.HasValue) Assert.AreNotEqual(last.Value, left);
                last = left;
                steps++;
            }
            Assert.That(steps, Is.InRange(7, 8));
            Assert.AreEqual(2.5f, gait.Pace, .2f);
        }

        [Test]
        public void OPeDoMoradorSegueAAlturaSemExagero()
        {
            Assert.AreEqual(1f, ResidentTracks.Size(.9f, .9f), .001f);
            Assert.AreEqual(.8f, ResidentTracks.Size(.72f, .9f), .001f);
            Assert.That(ResidentTracks.Size(.1f, .9f), Is.InRange(.6f, .7f));
            Assert.AreEqual(1f, ResidentTracks.Size(0f, .9f));
        }

        [Test]
        public void UmSaltoDeLugarNaoDeixaPegada()
        {
            var gait = new GroundMarks.Gait();
            gait.Advance(Vector3.zero, 0f, out _, out _);
            Assert.IsFalse(gait.Advance(new Vector3(20f, 0f, 0f), .02f, out _, out _));
        }

        [Test]
        public void AsPatasVaoDeUmPontoAoOutroAlternandoOsLados()
        {
            Vector3 from = Vector3.zero, to = new Vector3(0f, 0f, 1f);
            var paws = GroundMarks.Paws(from, to, .1f, .05f, .06f);
            Assert.That(paws.Count, Is.InRange(10, 11));
            Assert.That(Vector3.Distance(paws[0].Position, from), Is.LessThan(.1f));
            Assert.That(Vector3.Distance(paws[paws.Count - 1].Position, to), Is.LessThan(.1f));
            for (int i = 1; i < paws.Count; i++)
            {
                Assert.AreNotEqual(paws[i - 1].Left, paws[i].Left);
                Assert.Greater(paws[i].Position.z, paws[i - 1].Position.z);
            }
            Assert.IsEmpty(GroundMarks.Paws(from, from, .1f, .05f, .06f));
        }

        [Test]
        public void OAlcanceDaPocaValeSoNoRumoPedido()
        {
            var outline = new[] { new Vector3(.8f, .1f, 0f), new Vector3(0f, 0f, 2f), new Vector3(-1f, 0f, 0f) };
            Assert.AreEqual(.8f, GroundMarks.Reach(outline, Vector3.right), .001f);
        }
    }
}
