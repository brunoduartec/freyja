using System;
using System.Collections.Generic;
using System.Linq;
using Freyja.Prototype.Missions;
using NUnit.Framework;

namespace Freyja.Prototype.Tests
{
    public sealed class CompanionTaskTests
    {
        private static CompanionMind.View At(float hour) => new CompanionMind.View { Hour = hour, Distance = 20f };

        private static string Pick(string friend, int day, float hour, Func<CompanionTask, CompanionMind.View> look = null) =>
            CompanionMind.Choose(friend, CompanionTaskList.All.Where(task => task.Day == day).ToArray(), look ?? (_ => At(hour)), out _)?.Id;

        [Test]
        public void TheSameNotebookGivesTheSameIdeasWhoeverIsPossessed()
        {
            string before = Campaign.Possessed(1);
            try
            {
                var ideas = new HashSet<string>();
                foreach (string suspect in Campaign.Suspects)
                {
                    Campaign.Cast(suspect);
                    ideas.Add(string.Join("|", from friend in new[] { "Lara", "Breno" } from day in new[] { 1, 2, 3 } from hour in new[] { 9f, 11.5f, 13f, 15f }
                        select Pick(friend, day, hour)));
                }
                Assert.AreEqual(1, ideas.Count);
            }
            finally
            {
                Campaign.Cast(before);
            }
        }

        [Test]
        public void EveryDayBothFriendsHaveSomethingToPropose()
        {
            for (int day = 1; day <= Campaign.LastDay; day++)
                foreach (string friend in new[] { "Lara", "Breno" })
                    Assert.NotNull(Pick(friend, day, 11.5f), $"{friend}, dia {day}");
        }

        [Test]
        public void NobodyLeavesTooLateOrAgainstNilosWord()
        {
            foreach (CompanionTask task in CompanionTaskList.All)
            {
                Assert.AreEqual(CompanionMind.Never, CompanionMind.Score(task, At(task.Until + .1f)));
                Assert.AreEqual(CompanionMind.Never, CompanionMind.Score(task, At(task.From - .1f)));
                CompanionMind.View refused = At(task.From);
                refused.Refused = true;
                Assert.AreEqual(CompanionMind.Never, CompanionMind.Score(task, refused));
                Assert.Greater(CompanionMind.Score(task, At(task.From)), CompanionMind.Never);
            }
        }

        [Test]
        public void TheyLearnFromThePlayer()
        {
            CompanionTask search = CompanionTaskList.All.First(task => task.Kind == TaskKind.Search), help = CompanionTaskList.All.First(task => task.Kind == TaskKind.Help);
            CompanionMind.View view = At(search.From), careless = view;
            careless.Missed = 3;
            Assert.Greater(CompanionMind.Score(search, careless), CompanionMind.Score(search, view), "quem passa pelos objetos ouve mais convites para procurar");
            CompanionMind.View cold = At(help.From), warm = cold;
            warm.Trust = HouseTrust.Confia;
            Assert.Greater(CompanionMind.Score(help, cold), CompanionMind.Score(help, warm), "ajudam primeiro onde desconfiam");
            Assert.AreEqual(10f, CompanionMind.Rest(10f, 2));
            Assert.Greater(CompanionMind.Rest(10f, 3), 10f);
        }

        [Test]
        public void TheyOnlyDisagreeAfterTheFirstDay()
        {
            CompanionTask one = CompanionTaskList.All[0], other = CompanionTaskList.All[1];
            Assert.IsFalse(CompanionMind.Disagree(1, one, 2f, other, 2f));
            Assert.IsTrue(CompanionMind.Disagree(2, one, 2f, other, 1.8f));
            Assert.IsFalse(CompanionMind.Disagree(2, one, 3f, other, 1f));
            Assert.IsFalse(CompanionMind.Disagree(2, one, 2f, one, 2f));
        }

        [Test]
        public void TrustGoesUpWithHelpAndDownWithMistakes()
        {
            Assert.AreEqual(HouseTrust.Desconfia, HouseTrusts.Of(0, 0, false));
            Assert.AreEqual(HouseTrust.Conversa, HouseTrusts.Of(1, 0, false));
            Assert.AreEqual(HouseTrust.Confia, HouseTrusts.Of(2, 0, false));
            Assert.AreEqual(HouseTrust.Conversa, HouseTrusts.Of(2, 1, false));
            Assert.AreEqual(HouseTrust.Desconfia, HouseTrusts.Of(3, 0, true), "o chute fecha a casa");
        }

        [Test]
        public void TasksAreCompleteAndProveNothing()
        {
            Assert.AreEqual(CompanionTaskList.All.Length, CompanionTaskList.All.Select(task => task.Id).Distinct().Count());
            string[] culprits = { "Artur", "Rosa", "Nuno", "Rita", "Luana", "Ivo" };
            foreach (CompanionTask task in CompanionTaskList.All)
            {
                string id = task.Id;
                foreach (string line in new[] { task.Offer, task.Leave, task.LeaveOther, task.Stay, task.Back, task.BackOther })
                {
                    Assert.IsNotEmpty(line, id);
                    Assert.LessOrEqual(line.Length, 110, line);
                }
                Assert.IsNotEmpty(task.Send, id);
                Assert.IsNotEmpty(task.Swap, id);
                Assert.IsTrue(task.Spot != null || task.With != null, id + ": sem lugar");
                Assert.AreEqual(task.Passing == null, task.PassingBy == null, id);
                Assert.IsTrue(task.AskTo != null || task.Model != null, id + ": nada para Nilo fazer");
                Assert.AreEqual(task.Kind == TaskKind.Listen, task.Heard != null, id);
                if (task.AskTo != null) Assert.IsNotEmpty(task.Question + task.Answer, id);
                if (task.Model != null) Assert.IsTrue(task.FindAt != null && task.FindLabel != null && task.FindPlace != null && task.Found != null, id);
                foreach (string record in new[] { task.AnswerRecord, task.FindRecord }.Where(record => record != null))
                {
                    Assert.IsTrue(NotebookTitles.ById.ContainsKey(record), record);
                    Assert.IsFalse(Campaign.Signs.Contains(record), record + " não pode valer como prova");
                }
                foreach (string text in new[] { task.Answer, task.Found, task.Heard }.Where(text => text != null))
                    foreach (string name in culprits) Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(text, $@"\b{name}\b"), $"{id} cita {name}");
            }
        }
    }
}
