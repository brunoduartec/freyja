using System.Linq;
using Freyja.Prototype.Missions;
using NUnit.Framework;

namespace Freyja.Prototype.Tests
{
    /// <summary>As duas noites da spec 258: quando vêm, o que pedem, onde a luz fica e o que se ouve nas portas.</summary>
    public sealed class IslandNightTests
    {
        private static bool Nobody(string name) => false;

        [TestCase(0, false)]
        [TestCase(1, true)]
        [TestCase(2, true)]
        [TestCase(3, false)]
        [TestCase(4, false)]
        public void OnlyTheFirstTwoDaysHaveANight(int day, bool follows) => Assert.That(NightPlan.Follows(day), Is.EqualTo(follows));

        // Cada passo cumprido muda os fatos; de qualquer começo, a noite chega a "deitar" sem repetir passo.
        private static NightFacts Done(NightStep step, NightFacts have)
        {
            switch (step)
            {
                case NightStep.Register: have.Register = true; break;
                case NightStep.Hat: have.Hat = true; break;
                case NightStep.Plan: have.Plan = true; break;
                case NightStep.Crowbar: have.Crowbar = true; break;
                case NightStep.Boards: have.MineOpen = true; break;
                case NightStep.Light: have.MineLit = true; break;
                case NightStep.Joaquim: have.Maura = true; break;
                case NightStep.Order: have.Order = true; break;
                case NightStep.Crank: have.Crank = true; break;
                case NightStep.Receipt: have.Receipt = true; break;
                case NightStep.Match: have.Matched = true; break;
                case NightStep.Pumps: have.Canal = true; break;
                case NightStep.Tell: have.Told = true; break;
            }
            return have;
        }

        private static NightFacts From(int bits) => new NightFacts
        {
            Register = (bits & 1) != 0, Hat = (bits & 2) != 0, Plan = (bits & 4) != 0, Crowbar = (bits & 8) != 0, MineOpen = (bits & 16) != 0,
            MineLit = (bits & 32) != 0, Maura = (bits & 64) != 0, Order = (bits & 128) != 0, Crank = (bits & 256) != 0, Receipt = (bits & 512) != 0,
            Matched = (bits & 1024) != 0, Canal = (bits & 2048) != 0, Told = (bits & 4096) != 0
        };

        [TestCase(1)]
        [TestCase(2)]
        public void EveryNightCanBeFinishedFromAnyDay(int night)
        {
            for (int bits = 0; bits < 1 << 13; bits++)
            {
                NightFacts have = From(bits);
                var seen = new System.Collections.Generic.HashSet<NightStep>();
                NightStep step;
                while ((step = NightPlan.Next(night, have)) != NightStep.Sleep)
                {
                    Assert.IsTrue(seen.Add(step), $"{step} se repete na noite {night}, caso {bits}");
                    have = Done(step, have);
                }
                Assert.IsTrue(night == 1 ? have.Maura : have.Told, $"a pergunta da noite {night} fica sem resposta, caso {bits}");
            }
        }

        [Test]
        public void TheLightLeadsToTheMineThenFromTheCistern()
        {
            Assert.That(NightPlan.LightFor(1, default), Is.EqualTo(NightLight.Mine));
            Assert.That(NightPlan.LightFor(1, new NightFacts { Maura = true }), Is.EqualTo(NightLight.None));
            Assert.That(NightPlan.LightFor(2, default), Is.EqualTo(NightLight.Cistern));
            Assert.That(NightPlan.LightFor(2, new NightFacts { Receipt = true }), Is.EqualTo(NightLight.Mine));
            Assert.That(NightPlan.LightFor(2, new NightFacts { Register = true, Told = true }), Is.EqualTo(NightLight.None));
        }

        [Test]
        public void HousesLockAndPublicPlacesStayOpen()
        {
            foreach (string house in HouseAccess.Residents.Keys)
                Assert.That(NightPlan.Locks(house), Is.EqualTo(house != NightPlan.JoaquimHouse), house);
            Assert.IsFalse(NightPlan.Locks("Armazém do cais"));
            Assert.IsFalse(NightPlan.Locks(null));
        }

        [Test]
        public void EveryLockedDoorHasAVoiceForEachNightAndNamesNoSuspect()
        {
            string[] names = HouseAccess.Residents.Values.SelectMany(people => people).Select(name => name.Split(' ')[0]).ToArray();
            foreach (string house in HouseAccess.Residents.Keys.Where(NightPlan.Locks))
                for (int night = 1; night <= 2; night++)
                {
                    string voice = NightPlan.Behind(house, night, Nobody);
                    Assert.That(voice, Does.StartWith("“"), house);
                    Assert.That(voice.Length, Is.LessThanOrEqualTo(85), voice);
                    foreach (string name in names) Assert.That(voice, Does.Not.Contain(name), voice);
                }
            Assert.That(NightPlan.Behind("Casa dos Costa", 1, name => name == "Marina Costa"), Is.EqualTo(NightPlan.Mourning));
        }
    }
}
