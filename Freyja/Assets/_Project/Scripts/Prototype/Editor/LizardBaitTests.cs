using System.Linq;
using Freyja.Prototype.Cinematics;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    /// <summary>A fruta do lagarto e os cestos que não acabam (spec 245, etapa 2).</summary>
    public sealed class LizardBaitTests
    {
        [Test]
        public void BasketGivesOneFruitAtATimeForever()
        {
            var prefab = Resources.Load<InventoryPickup>(LizardBait.Basket);
            Assert.That(prefab, Is.Not.Null);
            var inventory = new GameObject("Inventário").AddComponent<IslandInventory>();
            InventoryPickup basket = Object.Instantiate(prefab);
            try
            {
                Assert.That(basket.IsConfigured && basket.Endless, Is.True);
                Assert.That(basket.ItemId, Is.EqualTo(LizardBait.Item));
                inventory.Register(basket);
                for (int i = 0; i < 3; i++)
                {
                    Assert.That(inventory.FindNearby(Vector3.zero, 100f), Is.SameAs(basket));
                    Assert.That(inventory.TryCollect(basket, "Horta"), Is.True);
                    Assert.That(basket.gameObject.activeSelf, Is.True);
                    Assert.That(inventory.FindNearby(Vector3.zero, 100f), Is.Null, "uma por vez");
                    Assert.That(inventory.TryCollect(basket, "Horta"), Is.False);
                    Assert.That(inventory.GetQuantity(LizardBait.Item), Is.EqualTo(1));
                    Assert.That(inventory.Remove(LizardBait.Item), Is.True);
                }
            }
            finally
            {
                Object.DestroyImmediate(basket.gameObject);
                Object.DestroyImmediate(inventory.gameObject);
            }
        }

        [Test]
        public void NiloOffersTheFruitInTheScene()
        {
            var script = Resources.Load<CinematicScript>("Cinematics/" + LizardKeeper.Scene);
            CinematicScript.Prop fruit = script.Props.Single();
            Assert.That(fruit.Prefab, Is.Not.Null);
            Assert.That(fruit.Role, Is.EqualTo("Nilo"));
            Assert.That(fruit.Hand, Is.EqualTo(CinematicScript.Hand.Palm));
        }

        [Test]
        public void BasketsStayClearOfTheTrailAndTheLizard()
        {
            WorldEvent garden = Resources.LoadAll<WorldEvent>("WorldEvents").Single(item => item.name == "E02_CaioNaHorta");
            // Alcance de pegar (1,8) mais o de examinar (1,5) ou de pegar o lagarto (1,6), sem se cruzarem no meio.
            Assert.That(Vector3.Distance(LizardBait.Spots[0], garden.LizardPosition), Is.GreaterThan(3f));
        }
    }
}
