using NUnit.Framework;
using UnityEngine;
using Freyja.Prototype.Cinematics;

namespace Freyja.Prototype.Tests
{
    public sealed class PoliceStateTests
    {
        [TestCase(0)]
        [TestCase(1)]
        public void AVisitorCountsOnceOnLand(int dead)
        {
            var state = new PoliceState();
            Assert.That(state.Count(dead), Is.EqualTo(33 - dead));
            state.Sleep();
            Assert.That(state.Count(dead), Is.EqualTo(31 - dead));
            state.Reunite();
            Assert.That(state.Count(dead), Is.EqualTo(33 - dead));
            state.Land();
            state.Land();
            Assert.That(state.Count(dead), Is.EqualTo(35 - dead));
            Assert.That(Campaign.Possessed(2), Is.EqualTo("Luana Batista"));
            state.Leave();
            state.Leave();
            Assert.That(state.Count(dead + 1), Is.EqualTo(32 - dead));
            Assert.That(new PoliceState().Present, Is.False);
        }

        [Test]
        public void TheBoatCallAndTheReportEndWithTheVisit()
        {
            var state = new PoliceState();
            state.Leave();
            Assert.That(state.Gone, Is.False, "quem nunca desembarcou não parte");
            state.Land();
            state.Call();
            state.Tip();
            Assert.That(state.Called && state.Tipped, Is.True);
            state.Dismiss();
            Assert.That(state.Called, Is.False);
            Assert.That(state.Present, Is.True, "a espera no píer acaba e a dupla continua na ilha");
            state.Call();
            state.Leave();
            Assert.That(state.Gone && state.Tipped, Is.True);
            Assert.That(state.Called || state.Present, Is.False);
        }

        [TestCase("M02_NoiteNoBote")]
        [TestCase("M05_Desembarque")]
        [TestCase("M09_PartidaPolicial")]
        public void PierScenesAreDirectedOnlyByCampaign(string id)
        {
            var script = Resources.Load<CinematicScript>("Cinematics/" + id);
            Assert.That(script.Id, Is.EqualTo(id));
            Assert.That(script.Start.IsSet, Is.False);
            Assert.That(NotebookTitles.ById.ContainsKey(script.Notes.Id), Is.True);
            Assert.That(script.Shots.Length, Is.GreaterThan(1));
        }
    }
}
