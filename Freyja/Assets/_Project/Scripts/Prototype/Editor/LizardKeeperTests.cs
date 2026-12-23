using System.Collections.Generic;
using System.Linq;
using Freyja.Prototype.Cinematics;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    public sealed class LizardKeeperTests
    {
        [TestCase(false, false, 12f, false, TestName = "Antes de Caio chegar à horta")]
        [TestCase(true, false, 12f, true, TestName = "Depois que Caio chega")]
        [TestCase(true, true, 12f, false, TestName = "Já no ombro")]
        [TestCase(true, false, 5.9f, false, TestName = "Antes das 6h")]
        [TestCase(true, false, 6f, true, TestName = "Dia seguinte, às 6h")]
        [TestCase(true, false, 17.9f, true, TestName = "Pouco antes do pôr do sol")]
        [TestCase(true, false, 18f, false, TestName = "Às 18h")]
        public void CanBeTakenByDayInTheGarden(bool found, bool held, float hour, bool expected) =>
            Assert.That(LizardKeeper.CanBeTaken(found, held, hour), Is.EqualTo(expected));

        [TestCase(false, false, 12f, false)]
        [TestCase(true, false, 12f, true)]
        [TestCase(true, false, 18.5f, true)]
        [TestCase(true, false, 19f, false)]
        [TestCase(true, true, 12f, false)]
        [TestCase(true, false, 3f, false)]
        public void StaysInTheGardenUntilTheEventEnds(bool found, bool held, float hour, bool expected) =>
            Assert.That(LizardKeeper.StaysInGarden(found, held, hour, 19f), Is.EqualTo(expected));

        [Test]
        public void SceneOnlyPlaysByAction()
        {
            CinematicScript script = Load();
            Assert.That(script.Start.IsSet, Is.False);
            Assert.That(script.Actors.Single(actor => actor.Optional).Role, Is.EqualTo("Caio Marçal"));
            foreach (string word in new[] { "Maura", "Artur", "possu" })
                Assert.That(script.Lines.Any(line => line.Text.Contains(word)), Is.False, word);
        }

        [Test]
        public void WithoutCaioHisLinesAreLeftOut()
        {
            CinematicScript script = Load();
            var nilo = new GameObject("Nilo").AddComponent<Animator>();
            var caio = new GameObject("Caio").AddComponent<Animator>();
            var lizard = new GameObject("Lagarto").AddComponent<Animator>();
            try
            {
                var cast = new Dictionary<string, Animator> { ["Nilo"] = nilo, ["Lagarto"] = lizard };
                Assert.That(LinesWith(script, cast), Is.Zero);
                cast["Caio Marçal"] = caio;
                Assert.That(LinesWith(script, cast), Is.EqualTo(script.Lines.Length));
            }
            finally
            {
                foreach (Animator model in new[] { nilo, caio, lizard }) Object.DestroyImmediate(model.gameObject);
            }
        }

        // O executor destrói as cópias com Destroy, que não vale fora do Play Mode.
        private static int LinesWith(CinematicScript script, Dictionary<string, Animator> cast)
        {
            var take = new CinematicTake(script, script.Anchor, cast);
            foreach (CinematicScript.Actor role in script.Actors)
                if (take.Actor(role.Role) is { } copy) Object.DestroyImmediate(copy.gameObject);
            int lines = take.Lines.Length;
            take.Dispose();
            return lines;
        }

        private static CinematicScript Load()
        {
            var script = Resources.Load<CinematicScript>("Cinematics/" + LizardKeeper.Scene);
            Assert.That(script, Is.Not.Null);
            return script;
        }
    }
}
