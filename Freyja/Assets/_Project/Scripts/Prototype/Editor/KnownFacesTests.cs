using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    /// <summary>Página “Rostos” do caderno.</summary>
    public sealed class KnownFacesTests
    {
        [Test]
        public void EveryPortraitHasANoteAndEveryNoteAPortrait()
        {
            IEnumerable<string> portraits = Resources.LoadAll<Texture2D>("IslandUI").Select(image => image.name)
                .Where(name => name.StartsWith("Retrato"));
            CollectionAssert.AreEquivalent(portraits, KnownFaces.Notes.Keys.Select(PortraitOf));
        }

        [Test]
        public void FirstNamesAreEnoughToTellPeopleApart() =>
            CollectionAssert.AllItemsAreUnique(KnownFaces.Notes.Keys.Select(name => new KnownFaces.Face(name).FirstName));

        [Test]
        public void MeetingAgainKeepsTheOrderAndUpdatesThePlace()
        {
            var faces = new KnownFaces();
            Assert.IsTrue(faces.Meet("Nuno Pires", "Galpão do cais", "Cais", "Dia 1 · 08:00", out _));
            Assert.IsTrue(faces.Meet("Rosa Marçal", "Cais", "Cais", "Dia 1 · 09:00", out _));
            Assert.IsFalse(faces.Meet("Nuno Pires", "Venda", "Venda", "Dia 2 · 10:30", out KnownFaces.Face nuno));

            CollectionAssert.AreEqual(new[] { "Nuno Pires", "Rosa Marçal" }, faces.All.Select(face => face.Name));
            Assert.AreSame(faces.All[0], nuno);
            Assert.AreEqual("Venda · Venda · Dia 2 · 10:30", $"{nuno.Place} · {nuno.Landmark} · {nuno.Time}");
        }

        private static string PortraitOf(string name)
        {
            string plain = new(new KnownFaces.Face(name).FirstName.Normalize(NormalizationForm.FormD)
                .Where(letter => CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark).ToArray());
            return "Retrato" + plain;
        }
    }
}
