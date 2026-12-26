using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    /// <summary>Casas particulares: quando abrem, o que se barra e quando a porta gira.</summary>
    public sealed class HouseAccessTests
    {
        private const string Home = "Casa dos Seixas";

        private static bool Nobody(string name) => false;

        [Test]
        public void AStrangersHouseStaysShut()
        {
            Assert.IsFalse(HouseAccess.IsOpen(Home, Nobody, Nobody));
            Assert.IsFalse(HouseAccess.IsOpen(Home.ToUpperInvariant(), Nobody, Nobody));
        }

        [Test]
        public void KnowingAnyResidentOpensIt() =>
            Assert.IsTrue(HouseAccess.IsOpen(Home, name => name == "Osvaldo Seixas", Nobody));

        [Test]
        public void ItOnlyOpensByDeathWhenNobodyIsLeft()
        {
            Assert.IsFalse(HouseAccess.IsOpen(Home, Nobody, name => name == "Dalva Seixas"));
            Assert.IsTrue(HouseAccess.IsOpen(Home, Nobody, name => true));
        }

        [Test]
        public void PublicPlacesAreAlwaysOpen() => Assert.IsTrue(HouseAccess.IsOpen("Venda", Nobody, Nobody));

        [Test]
        public void OnlyTheWayInIsBarred()
        {
            bool Open(string house) => HouseAccess.IsOpen(house, Nobody, Nobody);
            Assert.IsTrue(HouseAccess.Bars(null, Home, Open));
            Assert.IsFalse(HouseAccess.Bars(Home, Home, Open));
            Assert.IsFalse(HouseAccess.Bars(Home, null, Open));
        }

        [Test]
        public void ABarredStepSlidesAlongTheFront()
        {
            Vector3 spot = HouseAccess.Slide(Vector3.zero, new Vector3(.1f, 0f, .1f), Quaternion.identity, point => point.z > 0f);
            Assert.That(Vector3.Distance(spot, new Vector3(.1f, 0f, 0f)), Is.LessThan(.001f));
        }

        [Test]
        public void StandingByTheDoorDoesNotHoldItOpen()
        {
            var post = new Vector3(0f, 0f, -.9f);
            Assert.IsFalse(HouseDoors.Passing(post, Vector3.zero));
            Assert.IsFalse(HouseDoors.Passing(post, Vector3.right));
            Assert.IsTrue(HouseDoors.Passing(post, Vector3.forward));
            Assert.IsTrue(HouseDoors.Passing(Vector3.zero, Vector3.zero));
        }
    }
}
