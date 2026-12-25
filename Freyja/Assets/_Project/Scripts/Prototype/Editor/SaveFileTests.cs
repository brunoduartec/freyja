using System.IO;
using Freyja.NpcScheduling;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    /// <summary>Arquivo da partida (spec 245). Usa uma pasta própria: a partida de quem joga fica intocada.</summary>
    public sealed class SaveFileTests
    {
        [SetUp]
        public void UseOwnFolder() =>
            SaveFile.Folder = Path.Combine(Path.GetTempPath(), "freyja-" + Path.GetRandomFileName());

        [TearDown]
        public void RemoveFolder()
        {
            if (Directory.Exists(SaveFile.Folder)) Directory.Delete(SaveFile.Folder, true);
            SaveFile.Folder = null;
        }

        private static SavedGame Sample(float hour = 14.35f)
        {
            var game = new SavedGame
            {
                Hour = hour, CalendarDay = 3, Day = 2, Position = new Vector3(396.5f, 7.04f, -8.2f), Yaw = 135f,
                Victim = "Clara Faria", SunSeen = true, LizardMoved = true, LizardHome = new Vector3(411.6f, 10.3f, 12.6f),
                Hypothesis = "Luana não dorme.\n\"Quem\" chamou?", Pinned = "E01", DrawingDay = 2, MissionStarted = true, LaraGuided = true
            };
            game.DayFlags.Add("m01_lara_guia");
            game.Played.Add("hoje_2");
            game.Dead.Add("Raul Marçal");
            game.Events.Add(new SavedGame.Happening { Name = "E02", Traced = true });
            game.Notebook.Add(new SavedGame.Entry
            {
                Id = "E01", Source = "Aviso de embarque", Location = "Galpão do cais", Content = "A passagem de Ivo.", Time = "Dia 1 · 08:10"
            });
            game.Leads.Add(new SavedGame.Lead { Scene = "campanha", Text = "O lagarto foi visto perto da cisterna." });
            game.Items.Add(new SavedGame.Item { Id = "line-spool", Name = "Carretel", Quantity = 2 });
            game.Trail.Add(new Vector3(396f, 7f, -8f));
            return game;
        }

        [Test]
        public void ReadsBackEverythingItWrote()
        {
            SavedGame game = Sample();
            Assert.That(SaveFile.Write(game), Is.True);
            SavedGame back = SaveFile.Read(out SaveFile.Found found);
            Assert.That(found, Is.EqualTo(SaveFile.Found.Good));
            Assert.That(JsonUtility.ToJson(back), Is.EqualTo(JsonUtility.ToJson(game)));
            Assert.That(back.Notebook[0].Time, Is.EqualTo("Dia 1 · 08:10"));
            Assert.That(back.Hypothesis, Is.EqualTo(game.Hypothesis));
            Assert.That(back.Label, Is.EqualTo("Dia 2 · 14:21"));
        }

        [Test]
        public void WithoutAFileThereIsNothingToContinue()
        {
            Assert.That(SaveFile.Read(out SaveFile.Found found), Is.Null);
            Assert.That(found, Is.EqualTo(SaveFile.Found.Nothing));
        }

        [Test]
        public void ACutFileFallsBackToThePreviousOne()
        {
            SaveFile.Write(Sample(10f));
            SaveFile.Write(Sample(12f));
            string whole = File.ReadAllText(SaveFile.Current);
            File.WriteAllText(SaveFile.Current, whole.Substring(0, whole.Length / 2));
            Assert.That(SaveFile.Read(out SaveFile.Found found)?.Hour, Is.EqualTo(10f));
            Assert.That(found, Is.EqualTo(SaveFile.Found.Good));
            // A gravação seguinte guarda como cópia um arquivo inteiro, não o cortado.
            SaveFile.Write(Sample(13f));
            File.WriteAllText(SaveFile.Current, "{");
            Assert.That(SaveFile.Read(out _)?.Hour, Is.EqualTo(10f));
        }

        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{\"Version\":1,\"Day\":9}")]
        [TestCase("nada")]
        public void ADamagedFileAloneIsReported(string content)
        {
            Directory.CreateDirectory(SaveFile.Folder);
            File.WriteAllText(SaveFile.Current, content);
            Assert.That(SaveFile.Read(out SaveFile.Found found), Is.Null);
            Assert.That(found, Is.EqualTo(SaveFile.Found.Damaged));
            Assert.That(File.ReadAllText(SaveFile.Current), Is.EqualTo(content));
        }

        [Test]
        public void AnotherVersionIsNeverReplacedByTheOlderCopy()
        {
            SaveFile.Write(Sample(10f));
            SaveFile.Write(Sample(12f));
            string other = File.ReadAllText(SaveFile.Current).Replace("\"Version\":1", "\"Version\":99");
            File.WriteAllText(SaveFile.Current, other);
            Assert.That(SaveFile.Read(out SaveFile.Found found), Is.Null);
            Assert.That(found, Is.EqualTo(SaveFile.Found.Unknown));
            Assert.That(File.ReadAllText(SaveFile.Current), Is.EqualTo(other));
        }

        [Test]
        public void ErasingLeavesNoCopyToContinueFrom()
        {
            SaveFile.Write(Sample(10f));
            SaveFile.Write(Sample(12f));
            Assert.That(SaveFile.Erase(), Is.True);
            Assert.That(SaveFile.Read(out SaveFile.Found found), Is.Null);
            Assert.That(found, Is.EqualTo(SaveFile.Found.Nothing));
            Assert.That(SaveFile.Erase(), Is.True, "sem arquivo não há o que recusar");
            Assert.That(SaveFile.Write(Sample(9f)), Is.True);
            Assert.That(SaveFile.Read(out _)?.Hour, Is.EqualTo(9f));
        }

        [Test]
        public void TheCalendarResumesOnTheSavedDayAndStillTurnsAtMidnight()
        {
            var calendar = new WorldClockProjection(3);
            Assert.That(calendar.TryProject(14.5, out GameTimeSnapshot time, out _), Is.True);
            Assert.That(time.AbsoluteDay, Is.EqualTo(3));
            calendar.TryProject(23.9, out _, out _);
            calendar.TryProject(.1, out time, out _);
            Assert.That(time.AbsoluteDay, Is.EqualTo(4));
        }
    }
}
