using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Freyja.Prototype.Cinematics;
using Freyja.Prototype.Missions;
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
            string[] taken = SpokenIds.Concat(new[] { "E01", "E01b", "E05", "VistoLuana", "E11", "E15" }).ToArray();
            string[] scenes = SceneRecords.Select(record => record.Id).ToArray();
            CollectionAssert.AllItemsAreUnique(scenes);
            CollectionAssert.IsEmpty(scenes.Intersect(taken));
        }

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void NoticeNeedsAWitnessEvenAfterTheDiscussion(bool nunoFirst, bool watched)
        {
            var host = new GameObject("A marca no aviso");
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var dialogue = host.AddComponent<IslandDialogue>();
                var type = typeof(IslandDialogue);
                object Call(string method, params object[] args) => type.GetMethod(method, flags).Invoke(dialogue, args);
                // O resto do elenco só existe ao lado de Nuno, no mesmo grupo.
                var person = new GameObject("Morador").transform;
                person.SetParent(host.transform);
                foreach (string anchor in new[] { "nuno", "luana", "ivo" }) type.GetField(anchor, flags).SetValue(dialogue, person);
                Call("Awake");
                var panels = host.AddComponent<IslandInterfacePanels>();
                typeof(IslandInterfacePanels).GetField("dialogue", flags).SetValue(panels, dialogue);
                var board = host.AddComponent<MissionBoard>();
                typeof(MissionBoard).GetProperty("Panels", flags).SetValue(board, panels);
                var mission = host.AddComponent<PhotoMission>();
                typeof(CampaignMission).GetProperty("Board", flags).SetValue(mission, board);
                typeof(PhotoMission).GetMethod("PrepareTalk", flags).Invoke(mission, null);
                void Speak(string name) => type.GetField("speaker", flags).SetValue(dialogue, Call("FindResident", name));
                string Question() => (string)Call("AvailableTopic", 0).GetType().GetField("Question").GetValue(Call("AvailableTopic", 0));
                var notes = (System.Collections.IList)type.GetField("notebook", flags).GetValue(dialogue);
                string Value(int i, string field) => notes[i].GetType().GetField(field).GetValue(notes[i]).ToString();
                const string nuno = "Nuno Pires", luana = "Luana Batista";
                Speak(nuno);
                Assert.That(Question(), Does.Not.Contain("aviso"));
                dialogue.RegisterObservedClue("E01", "Aviso", "Cais", "Uma marca");
                if (watched) dialogue.Memory.Introduce(nuno);
                Assert.That(Value(0, "Kind"), Is.EqualTo("Observação"));
                Assert.That(Question(), Does.Contain("Quem fez"));
                Speak(nunoFirst ? nuno : luana);
                Assert.That(Question(), Does.Contain("Quem fez"));
                if (watched) Call("SelectTopic", Call("AvailableTopic", 0));
                else Call("ShowEvidence", notes[0]);
                Call("ShowEvidence", notes[0]);
                Assert.That(notes, Has.Count.EqualTo(2));
                Assert.That(Value(1, "Source"), Is.EqualTo(nunoFirst ? nuno : luana));
                Assert.That(Value(1, "Kind"), Is.EqualTo("Depoimento"));
                Assert.That(Value(1, "Id"), Is.EqualTo(nunoFirst ? "E05" : "VistoLuana"));
                Assert.IsFalse(dialogue.HasEntry("M03_Visto"));
                Speak(nuno);
                Assert.That(Question(), Does.Contain("seu visto"));
                Call("SelectTopic", Call("AvailableTopic", 0));
                Assert.IsTrue(dialogue.HasEntry("M03_Visto"));
                Speak(nunoFirst ? luana : nuno);
                Call("ShowEvidence", notes[0]);
                Assert.That(notes, Has.Count.EqualTo(4));
                Assert.That(Value(3, "Source"), Is.EqualTo(nunoFirst ? luana : nuno));
                Assert.That(Value(3, "Title"), Is.Not.EqualTo(Value(1, "Title")));
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }

        [Test]
        public void ObjectsKeepTheirOwnNameAndDeathsNameTheVictim()
        {
            Assert.AreEqual("Rastro na horta", NotebookTitles.Of("E15", "Rastro na horta"));
            Assert.AreEqual("A morte de Artur Marçal", NotebookTitles.Of("morte_1", "Artur Marçal"));
        }
    }
}
