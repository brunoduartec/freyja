using System.Collections.Generic;
using System.Linq;
using Freyja.Prototype.Cinematics;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    public sealed class ResidentGestureTests
    {
        private static readonly string[] Neighbours = { "Vítor Gomes", "Bento Nogueira", "Cecília Moura" };

        [Test]
        public void EveryoneHasTheirOwnShortGestures()
        {
            CollectionAssert.AreEquivalent(KnownFaces.Notes.Keys, ResidentGestures.Waiting.Keys);
            CollectionAssert.AreEquivalent(KnownFaces.Notes.Keys, ResidentGestures.Reading.Keys);
            KeyValuePair<string, string>[] all = ResidentGestures.Waiting.Concat(ResidentGestures.Reading).ToArray();
            Assert.That(all.Select(pair => pair.Value), Is.Unique);
            foreach (KeyValuePair<string, string> pair in all)
            {
                Assert.That(pair.Value, Does.StartWith(pair.Key.Split(' ')[0] + " ").And.EndsWith("."));
                Assert.That(pair.Value.Length, Is.LessThanOrEqualTo(75), pair.Value);
            }
        }

        [Test]
        public void TheVictimIsSomeoneNiloKnowsWheneverPossible()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var random = new System.Random(seed);
                Assert.That(Campaign.DrawVictim(1, new HashSet<string>(), random, name => name == "Marina Costa"), Is.EqualTo("Marina Costa"));
                Assert.That(Campaign.DrawVictim(1, new HashSet<string>(), random, _ => false), Is.Not.Null);
                Assert.That(Campaign.DrawVictim(1, new HashSet<string> { "Marina Costa" }, random, name => name == "Marina Costa"),
                    Is.Not.Null.And.Not.EqualTo("Marina Costa"));
            }
        }

        [TestCase("Raul Marçal", "o Raul")]
        [TestCase("Lídia Pires", "a Lídia")]
        [TestCase("Marina Costa", "a Marina")]
        public void TheVillageNoticesWhoDiedOnTheFirstDay(string victim, string named)
        {
            Assert.That(CampaignDirector.Named(victim), Is.EqualTo(named));
            Assert.That(IslandDialogue.VisitAfter(victim), Is.Not.Null);
            foreach (string name in Neighbours)
                Assert.That(IslandDialogue.Remembrance(name, victim), Is.Not.Null.And.Not.Empty, name);
            Assert.That(IslandDialogue.Remembrance(Neighbours[0], null), Is.Null);
            Assert.That(IslandDialogue.VisitAfter(null), Is.Null);
        }

        [Test]
        public void ALineNotYetHeardStaysAvailableUntilItIsSaid()
        {
            var memory = new DialogueMemory();
            Assert.That(memory.Unheard("Vítor Gomes", "A rede"), Is.EqualTo("A rede"));
            Assert.That(memory.Once("Vítor Gomes", "A rede"), Is.EqualTo("A rede"));
            Assert.That(memory.Unheard("Vítor Gomes", "A rede"), Is.Null);
            Assert.That(memory.Unheard("Vítor Gomes", null), Is.Null);
        }

        [Test]
        public void ArturAnswersWhatHeSaidBeforeAndAfterTheCure()
        {
            foreach (string id in new[] { "SunsetWarning", "RescueCount", "E01", "E11", "M04_Registro" })
            {
                string counting = IslandDialogue.ArturOn(id, true, false), freed = IslandDialogue.ArturOn(id, false, false);
                Assert.That(counting, Is.Not.Null.And.Not.EqualTo(freed), id);
                Assert.That(freed, Is.Not.Null, id);
                Assert.That(IslandDialogue.ArturOn(id, false, true), Is.Null, id);
            }
            Assert.That(IslandDialogue.ArturOn("Helena", true, false), Is.Null);
            foreach (string id in new[] { "SunsetWarning", "RescueCount", "E01", "E11", "M04_Registro" })
                Assert.That(IslandDialogue.ArturHimself(id, false), Is.Not.Null, "Artur sem possessão: " + id);
            Assert.That(IslandDialogue.ArturHimself("E11", true), Is.Null);
        }

        [Test]
        public void TheMorningCountHasRoomForTheDead()
        {
            CinematicScript script = Resources.Load<CinematicScript>("Cinematics/M05_TrintaEUm");
            Assert.That(script.Lines[0].Text, Does.Contain("{perda}").And.Contain("{terra}"));
            Assert.That(script.Lines[0].Start + script.Lines[0].Seconds, Is.LessThanOrEqualTo(script.Lines[1].Start));
        }
    }
}
