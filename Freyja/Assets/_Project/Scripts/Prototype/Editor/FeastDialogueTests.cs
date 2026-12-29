using System.Collections.Generic;
using System.Linq;
using Freyja.Prototype.Missions;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    public sealed class FeastDialogueTests
    {
        private FeastMission feast;

        [SetUp]
        public void SetUp() => feast = new GameObject("Convites").AddComponent<FeastMission>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(feast.gameObject);

        [Test]
        public void EachPersonHasTheirOwnAnswerAndKeepsTheFamilyObstacle()
        {
            var heard = new HashSet<string>();
            foreach (var house in feast.Houses)
            foreach (var reply in house.Replies)
            {
                string obstacle = house.Name switch
                {
                    "Marçal" => "gravação", "Faria" => "chave", "Batista" => "lista", "Seixas" => "chave", _ => null
                };
                Assert.That(reply.Answer, Is.Not.Null.And.Not.Empty, reply.Person);
                if (obstacle == null) Assert.That(reply.Refusal, Is.Null, reply.Person);
                else Assert.That(reply.Refusal, Does.Contain(obstacle), reply.Person);
                foreach (string text in new[] { reply.Answer, reply.Refusal }.Where(line => line != null))
                {
                    Assert.That(text, Does.Not.Contain(reply.Person.Split(' ')[0]), reply.Person);
                    Assert.That(heard.Add(text), Is.True, text);
                }
            }
        }

        [TestCase("Raul Marçal")]
        [TestCase("Lídia Pires")]
        [TestCase("Marina Costa")]
        [TestCase("Clara Faria")]
        [TestCase("Teresa Faria")]
        [TestCase("Joana Nogueira")]
        [TestCase("Dalva Seixas")]
        [TestCase("Osvaldo Seixas")]
        [TestCase("Mauro Neves")]
        public void OnlySurvivorsAnswerAndOnlyTheirFamilyChanges(string victim)
        {
            foreach (var house in feast.Houses)
            foreach (string person in house.People)
            {
                var before = house.Replies.Single(reply => reply.Person == person && house.Applies(reply, _ => false));
                var after = house.Replies.Where(reply => reply.Person == person && house.Applies(reply, name => name == victim)).ToArray();
                Assert.That(after.Length, Is.EqualTo(person == victim ? 0 : 1), person);
                if (person == victim) continue;
                bool bereaved = house.People.Contains(victim);
                Assert.That(after[0].Answer != before.Answer, Is.EqualTo(bereaved), person);
                if (before.Refusal != null) Assert.That(after[0].Refusal != before.Refusal, Is.EqualTo(bereaved), person);
            }
        }

        [Test]
        public void BiaKeepsHerMothersPlaceInTheDrawing()
        {
            var house = feast.Houses.Single(home => home.Name == "Pires");
            string answer = house.Replies.Single(reply => reply.Person == "Bia Pires" && house.Applies(reply, name => name == "Lídia Pires")).Answer;
            Assert.That(answer, Does.Contain("desenho").And.Contain("o da mãe"));
        }
    }
}
