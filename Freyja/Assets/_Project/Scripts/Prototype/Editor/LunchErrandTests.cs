using System.Linq;
using Freyja.Prototype.Cinematics;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    /// <summary>A marmita de Ivo e o inventário que entrega e recebe (spec 245, etapa 1).</summary>
    public sealed class LunchErrandTests
    {
        [TestCase(true, false, 8f, true)]
        [TestCase(true, false, 14.9f, true)]
        [TestCase(true, false, 15f, false, TestName = "Tarde demais para o almoço")]
        [TestCase(true, false, 5f, false)]
        [TestCase(true, true, 12f, false, TestName = "Luana já levou")]
        [TestCase(false, false, 12f, false, TestName = "Outro dia")]
        public void LuanaOffersOnTheFirstDay(bool firstDay, bool called, float hour, bool expected) =>
            Assert.That(LunchErrand.CanOffer(firstDay, called, hour), Is.EqualTo(expected));

        [TestCase(true, false, 12f, 0f, true, TestName = "Com a marmita na mochila")]
        [TestCase(false, true, 12.5f, 12f, true, TestName = "Recém-entregue")]
        [TestCase(false, true, 13f, 12f, false, TestName = "Já esfriou")]
        [TestCase(false, true, 8f, 12f, false, TestName = "Manhã seguinte")]
        [TestCase(false, false, 12f, 0f, false, TestName = "Quem não levou")]
        public void SceneWaitsForTheDelivery(bool carrying, bool delivered, float hour, float at, bool expected) =>
            Assert.That(LunchErrand.Holds(carrying, delivered, hour, at), Is.EqualTo(expected));

        [Test]
        public void TheSceneStillHasWhatTheErrandUses()
        {
            var script = Resources.Load<CinematicScript>("Cinematics/" + LunchErrand.Scene);
            Assert.That(script, Is.Not.Null);
            Assert.That(script.Live, Is.True);
            Assert.That(script.Start.HappensUnseen, Is.True);
            Assert.That(script.Left.Prefab, Is.Not.Null);
            Assert.That(script.Props.Count(prop => prop.Role == "Luana Batista"), Is.EqualTo(1));
        }

        [Test]
        public void InventoryGivesAndTakesBack()
        {
            var inventory = new GameObject("Inventário").AddComponent<IslandInventory>();
            try
            {
                Assert.That(inventory.Remove("a"), Is.False);
                Assert.That(inventory.Give("a", "Item", "Cais"), Is.True);
                Assert.That(inventory.Give("a", "Item", "Largo"), Is.True);
                Assert.That(inventory.GetQuantity("a"), Is.EqualTo(2));
                Assert.That(inventory.Items.Single().Value.Origin, Is.EqualTo("Cais"));
                Assert.That(inventory.Remove("a") && inventory.Remove("a"), Is.True);
                Assert.That(inventory.ItemTypeCount, Is.Zero);
                Assert.That(inventory.Remove("a"), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(inventory.gameObject);
            }
        }

        [Test]
        public void EveryItemHasAnImageAndADescription()
        {
            foreach (var item in InventoryCatalog.ById)
            {
                Assert.That(Resources.Load<Texture2D>("IslandUI/" + item.Value.Image), Is.Not.Null, item.Key);
                Assert.That(item.Value.Description, Is.Not.Empty.And.Length.LessThanOrEqualTo(90), item.Key);
            }
        }
    }
}
