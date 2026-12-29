using System.Collections.Generic;
using System.Linq;
using Freyja.Prototype.Missions;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    /// <summary>Itens mostrados aos moradores, catálogo e gestos de pesca (spec 245, etapa 4).</summary>
    public sealed class ItemReactionsTests
    {
        private const int LongestReply = 100;

        [Test]
        public void EveryResidentAnswersEveryItem()
        {
            foreach (string item in InventoryCatalog.ById.Keys)
            foreach (string who in KnownFaces.Notes.Keys)
                Assert.That(ItemReactions.Of(item, who), Is.Not.Null.And.Not.Empty, item + " · " + who);
        }

        [Test]
        public void RepliesNameKnownItemsAndPeopleAndStayShort()
        {
            foreach (var reply in ItemReactions.Own)
            {
                string item = reply.Key.Item.TrimEnd('+');
                Assert.That(InventoryCatalog.ById.ContainsKey(item), Is.True, item);
                Assert.That(KnownFaces.Notes.ContainsKey(reply.Key.Who), Is.True, reply.Key.Who);
                Assert.That(reply.Value.Length, Is.LessThanOrEqualTo(LongestReply), reply.Value);
            }
            foreach (var shrug in ItemReactions.Shrug)
            {
                Assert.That(KnownFaces.Notes.ContainsKey(shrug.Key), Is.True, shrug.Key);
                Assert.That(shrug.Value.Length, Is.LessThanOrEqualTo(LongestReply), shrug.Value);
            }
        }

        [Test]
        public void NoTwoPeopleSayTheSame()
        {
            var said = new HashSet<string>();
            foreach (string text in ItemReactions.Own.Values.Concat(ItemReactions.Shrug.Values)) Assert.That(said.Add(text), Is.True, text);
        }

        [Test]
        public void AndreAnswersDifferentlyAfterHisMorning()
        {
            const string son = "André Gomes";
            Assert.That(ItemReactions.Of(FishingMission.Bottle, son, true), Is.Not.EqualTo(ItemReactions.Of(FishingMission.Bottle, son)));
            Assert.That(ItemReactions.Of(FishingMission.Bottle, "Lara", true), Is.EqualTo(ItemReactions.Of(FishingMission.Bottle, "Lara")));
            Assert.That(ItemReactions.Of(FishingMission.Rod, son, true), Is.EqualTo(ItemReactions.Of(FishingMission.Rod, son)));
        }

        [TestCase("Gravador", "Rosa Marçal", "voz")]
        [TestCase("Chave_Sala", "Amélia Faria", "etiqueta")]
        [TestCase("Chave_Cisterna", "Osvaldo Seixas", "cisterna")]
        [TestCase("Etiqueta", "Luana Batista", "mesa")]
        public void ShowingAnItemBeforeReturningItIsNotAShrug(string id, string person, string word)
        {
            Assert.That(ItemReactions.Of(id, person), Does.Contain(word));
            Assert.IsNull(ItemReactions.RecordOf(id, person));
        }

        [Test]
        public void RecordedRepliesHaveTheirTitle()
        {
            Assert.That(NotebookTitles.ById.ContainsKey(FishingMission.Bottle), Is.True);
            string[] records = KnownFaces.Notes.Keys.Select(who => ItemReactions.RecordOf(FishingMission.Bottle, who)).Where(id => id != null).ToArray();
            Assert.That(records.Length, Is.EqualTo(3));
            foreach (string id in records) Assert.That(NotebookTitles.ById.ContainsKey(id), Is.True, id);
            Assert.That(ItemReactions.RecordOf(FishingMission.Rod, "Vítor Gomes"), Is.Null);
        }

        [Test]
        public void EveryItemHasPictureAndDescription()
        {
            foreach (var item in InventoryCatalog.ById)
            {
                Assert.That(Resources.Load<Texture2D>("IslandUI/" + item.Value.Image), Is.Not.Null, item.Key);
                Assert.That(item.Value.Description, Is.Not.Empty, item.Key);
            }
            // Todo item que uma missão entrega está no catálogo.
            foreach (string id in new[] { LureMission.Fruit, MineMission.Crowbar, MineMission.PaleEarth, PhotoMission.Photos, PhotoMission.Receipt,
                PumpMission.Order, SluiceMission.Crank, StepMission.Wedge, VoiceMission.Label, FeastMission.Lighter, FishingMission.Rod, FishingMission.Bottle,
                "Chave_Sala", "Chave_Cisterna", "Gravador", CrabHunt.HatId, "ivo-lunch" })
                Assert.That(InventoryCatalog.ById.ContainsKey(id), Is.True, id);
        }

        [Test]
        public void FishingHasItsModelsAndGestures()
        {
            foreach (string model in new[] { FishingMission.Rod, FishingMission.Bottle, "Boia_De_Linha", "Balde" })
                Assert.That(Resources.Load<GameObject>("Missions/" + model), Is.Not.Null, model);
            var kit = Resources.Load<FishingKit>("Missions/Pesca");
            Assert.That(kit, Is.Not.Null);
            Assert.That(kit.Throw, Is.Not.Null);
            Assert.That(kit.Hold, Is.Not.Null);
            Assert.That(kit.Throw.isHumanMotion && kit.Hold.isHumanMotion, Is.True);
        }
    }
}
