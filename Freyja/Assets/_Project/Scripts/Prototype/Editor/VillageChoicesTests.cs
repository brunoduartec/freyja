using System;
using System.Collections.Generic;
using System.Linq;
using Freyja.Prototype.Missions;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    /// <summary>A mesa da festa e as escolhas lembradas (spec 256).</summary>
    public sealed class VillageChoicesTests
    {
        // As mesas, os lampiões e os pontos de pousar da cena M08_Mesa.
        private static readonly float[] Tables = { -2.16f, -.72f, .72f, 2.16f };
        private static Vector2[] Busy => new Vector2[] { new(-1.4f, .02f), new(-.3f, .02f), new(1.75f, .02f), new(-1.72f, .13f), new(.78f, .08f),
            new(-2.08f, -.08f), new(.2f, -.06f), new(-2.62f, -.08f) };

        private static List<string> Everything() => FeastTable.Dishes(true, true, true, true, _ => true);

        [Test]
        public void WhoHelpedNoOneGetsOnlyTheBasics() =>
            CollectionAssert.AreEqual(new[] { "Jarra_Flores" }, FeastTable.Dishes(false, false, false, false, _ => false));

        [Test]
        public void EachRepairBringsItsOwnThing()
        {
            Func<string, bool> none = _ => false;
            CollectionAssert.Contains(FeastTable.Dishes(true, false, false, false, none), "Vela_Mesa");
            CollectionAssert.Contains(FeastTable.Dishes(false, true, false, false, none), "Vela_Mesa");
            CollectionAssert.Contains(FeastTable.Dishes(false, false, true, false, none), "Toalha_Remendada");
            CollectionAssert.AreEqual(new[] { "Jarra_Flores", "Pote_Sementes" }, FeastTable.Dishes(false, false, false, false, id => id == "MauraPote"));
            Assert.AreEqual(9, Everything().Count);
        }

        [Test]
        public void EverythingFitsOnTheTableWithoutCrossing()
        {
            var laid = FeastTable.Lay(Everything(), Tables, Busy);
            Assert.AreEqual(Everything().Count, laid.Count);
            for (int i = 0; i < laid.Count; i++)
            {
                var (x, z) = FeastTable.Half(laid[i].Model);
                Vector3 place = laid[i].Place;
                Assert.AreEqual(FeastTable.Top, place.y);
                Assert.LessOrEqual(Mathf.Abs(place.x) + x, 2.91f, laid[i].Model);
                Assert.LessOrEqual(Mathf.Abs(place.z) + z, FeastTable.HalfDepth, laid[i].Model);
                Assert.IsFalse(Busy.Any(one => Mathf.Abs(one.x - place.x) < x + FeastTable.Busy && Mathf.Abs(one.y - place.z) < z + FeastTable.Busy), laid[i].Model);
                for (int j = 0; j < i; j++)
                {
                    var (ox, oz) = FeastTable.Half(laid[j].Model);
                    Assert.IsTrue(Mathf.Abs(laid[j].Place.x - place.x) >= x + ox || Mathf.Abs(laid[j].Place.z - place.z) >= z + oz, laid[i].Model + " em " + laid[j].Model);
                }
            }
        }

        [Test]
        public void TheChoicesHaveShortTitles()
        {
            foreach (string id in new[] { VillageChoices.Net, VillageChoices.Tag, VillageChoices.Ribbon })
                Assert.LessOrEqual(NotebookTitles.ById[id].Length, NotebookTitles.Longest);
        }
    }
}
