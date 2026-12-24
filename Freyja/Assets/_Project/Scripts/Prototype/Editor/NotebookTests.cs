using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Freyja.Prototype.Cinematics;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    /// <summary>Registros do caderno: título, id e quem falou (spec 241, etapa 4).</summary>
    public sealed class NotebookTests
    {
        private static IEnumerable<string> SpokenIds => Enum.GetNames(typeof(IslandDialogue)
            .GetNestedType("EntryId", BindingFlags.NonPublic)).Where(id => id != "None");

        private static CinematicScript.Record[] SceneRecords => Resources.LoadAll<CinematicScript>("Cinematics")
            .Select(scene => scene.Notes).Where(record => !string.IsNullOrEmpty(record.Id)).ToArray();

        [Test]
        public void EveryAnswerHasATitle() =>
            CollectionAssert.IsSubsetOf(SpokenIds, NotebookTitles.ById.Keys);

        [Test]
        public void TitlesAreShortAndNeverRepeat()
        {
            CollectionAssert.AllItemsAreUnique(NotebookTitles.ById.Values);
            foreach (string title in NotebookTitles.ById.Values) Assert.LessOrEqual(title.Length, NotebookTitles.Longest, title);
        }

        [Test]
        public void SceneRecordsNeverUseAPersonAsTitle()
        {
            Assert.IsNotEmpty(SceneRecords);
            foreach (CinematicScript.Record record in SceneRecords)
            {
                string title = NotebookTitles.Of(record.Id, record.Source);
                Assert.IsFalse(KnownFaces.Notes.ContainsKey(title), $"{record.Id}: {title}");
                Assert.IsFalse(record.Testimony && title == record.Source, record.Id);
            }
        }

        [Test]
        public void SceneRecordsNeverTakeAnotherRecordsId()
        {
            // O caderno recusa id repetido: a cena passaria sem deixar nada escrito.
            string[] taken = SpokenIds.Concat(new[] { "E01", "E01b", "E05", "E11", "E15" }).ToArray();
            string[] scenes = SceneRecords.Select(record => record.Id).ToArray();
            CollectionAssert.AllItemsAreUnique(scenes);
            CollectionAssert.IsEmpty(scenes.Intersect(taken));
        }

        [Test]
        public void ObjectsKeepTheirOwnNameAndDeathsNameTheVictim()
        {
            Assert.AreEqual("Rastro na horta", NotebookTitles.Of("E15", "Rastro na horta"));
            Assert.AreEqual("A morte de Artur Marçal", NotebookTitles.Of("morte_1", "Artur Marçal"));
        }
    }
}
