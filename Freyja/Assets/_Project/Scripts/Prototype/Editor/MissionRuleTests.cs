using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Freyja.Prototype.Missions;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.Prototype.Tests
{
    /// <summary>Regras dos desafios da spec 243: todos têm saída, de qualquer estado em que o jogador os deixe.</summary>
    public sealed class MissionRuleTests
    {
        private const string Folder = "Assets/_Project/Scripts/Prototype/Missions";
        private static readonly int[] Three = { 0, 1, 2 };

        // Todos os estados aos quais se chega a partir de um, com as jogadas dadas.
        private static HashSet<string> Reach(int[] from, Func<int[], int, bool> play)
        {
            var seen = new HashSet<string> { string.Concat(from) };
            var open = new Queue<int[]>(new[] { from });
            while (open.Count > 0)
            {
                int[] state = open.Dequeue();
                foreach (int move in Three)
                {
                    var next = (int[])state.Clone();
                    if (play(next, move) && seen.Add(string.Concat(next))) open.Enqueue(next);
                }
            }
            return seen;
        }

        [Test]
        public void AnySluiceCanBeLeftOpenAloneFromAnyState()
        {
            for (int start = 0; start < 8; start++)
            {
                HashSet<string> seen = Reach(Three.Select(i => start >> i & 1).ToArray(), (gates, crank) =>
                {
                    foreach (int gate in Three) if (SluiceMission.Moves(crank, gate)) gates[gate] = 1 - gates[gate];
                    return true;
                });
                Assert.That(seen, Is.SupersetOf(new[] { "100", "010", "001" }), "A partir de " + start);
            }
        }

        [Test]
        public void PumpAlwaysHasAWayToTheOldMarks()
        {
            bool Work(int[] level, int from) => PumpMission.Pour(level, from) > 0;
            HashSet<string> reached = Reach(PumpMission.Start, Work);
            foreach (string state in reached)
            {
                int[] level = state.Select(digit => digit - '0').ToArray();
                Assert.That(level.Sum(), Is.EqualTo(PumpMission.Start.Sum()), "A água não some nem aparece: " + state);
                Assert.That(level.Select((amount, i) => amount <= PumpMission.Room[i]), Is.All.True, state);
                Assert.That(Reach(level, Work), Does.Contain(string.Concat(PumpMission.OldMarks)), "Sem saída em " + state);
            }
            Assert.That(PumpMission.Dry(PumpMission.OldMarks), Is.True);
            Assert.That(PumpMission.Dry(PumpMission.Start), Is.False);
        }

        [Test]
        public void MineLampsCatchOneByOneFromTheLever()
        {
            Assert.That(GrutaDaMina.Chama(0f, 0f), Is.Zero);
            Assert.That(GrutaDaMina.Chama(1f, 0f), Is.EqualTo(1f));
            Assert.That(GrutaDaMina.Chama(1f, 20f), Is.Zero, "o de longe espera o de perto");
            // A mina vai da margem do lago à ilhota: nenhum lampião fica para trás.
            Assert.That(GrutaDaMina.Chama(9f, 400f), Is.EqualTo(1f));
        }

        [Test]
        public void EveryStoneFitsExactlyOneGap()
        {
            foreach (StepMission.Shape shape in Enum.GetValues(typeof(StepMission.Shape)))
                Assert.That(Three.Count(gap => StepMission.Fits(shape, gap)), Is.EqualTo(1), shape.ToString());
        }

        [Test]
        public void PhotographsMatchOnlyFromTheirPlace()
        {
            foreach (int photo in Three)
            {
                Assert.That(PhotoMission.Fits(photo, PhotoMission.Views[photo]), Is.EqualTo(7), "Foto " + photo);
                foreach (int other in Three.Where(other => other != photo))
                    Assert.That(PhotoMission.Fits(photo, PhotoMission.Views[other]), Is.Not.EqualTo(7));
                Assert.That(PhotoMission.Fits(photo, PhotoMission.Views[photo] + Vector3.right * 25f), Is.Zero);
            }
        }

        [Test]
        public void GuideNeverTouchesARock()
        {
            for (float way = 0f; way < CrossingMission.Length; way += .1f)
            {
                Vector2 boat = CrossingMission.Point(way);
                foreach (Vector3 rock in CrossingMission.Rocks)
                    Assert.That(Vector2.Distance(boat, new Vector2(rock.x, rock.y)), Is.GreaterThan(rock.z + 1.2f), $"Pedra {rock} aos {way:0.0} m");
            }
            Assert.That(CrossingMission.Point(CrossingMission.Length).y, Is.LessThan(CrossingMission.Head.z - 6f), "O caminho passa da cabeça de pedra");
        }

        [TestCase(true, true, true, true, true, TestName = "Na mesma sala, a faísca chama")]
        [TestCase(true, false, false, false, true, TestName = "Ao ar livre, a faísca chama")]
        [TestCase(false, true, true, true, false, TestName = "O que ainda não se pega não chama")]
        [TestCase(true, true, true, false, false, TestName = "O da casa ao lado não chama")]
        [TestCase(true, false, true, false, false, TestName = "De fora, o da casa fechada não chama")]
        [TestCase(true, true, false, false, false, TestName = "De dentro, o da rua não chama")]
        public void SparksOnlyCallToWhatCanBeTaken(bool ready, bool inside, bool kept, bool shared, bool calls) =>
            Assert.That(MissionItem.Calls(ready, inside, kept, shared), Is.EqualTo(calls));

        [Test]
        public void OneBoatNeverEntersTheOther()
        {
            var other = new Vector3(360f, 0f, -80f);
            Assert.That(Vector3.Distance(CrossingMission.Astern(new Vector3(360f, 0f, -77f), other, 180f), other), Is.EqualTo(5.8f).Within(.01f), "Em fila");
            Assert.That(Vector3.Distance(CrossingMission.Astern(new Vector3(361f, 0f, -80f), other, 180f), other), Is.EqualTo(3f).Within(.01f), "Lado a lado");
            Assert.That(CrossingMission.Astern(new Vector3(360f, 0f, -70f), other, 180f), Is.EqualTo(new Vector3(360f, 0f, -70f)));
        }

        [Test]
        public void EveryResidentButJoaquimBelongsToOneHouse()
        {
            var place = new GameObject("Festa");
            try
            {
                string[] people = place.AddComponent<FeastMission>().Houses.SelectMany(house => house.People).ToArray();
                IEnumerable<string> residents = KnownFaces.Notes.Keys.Where(name => name.Contains(' ') && name != "Joaquim Neves");
                Assert.That(people, Is.Unique);
                Assert.That(people, Is.EquivalentTo(residents));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(place);
            }
        }

        [Test]
        public void MissionTitlesFitTheNotebook()
        {
            foreach (KeyValuePair<string, string> title in NotebookTitles.ById.Where(pair => pair.Key.StartsWith("M0")))
            {
                Assert.That(title.Value.Length, Is.LessThanOrEqualTo(NotebookTitles.Longest), title.Key);
                Assert.That(Directory.GetFiles(Folder, "*.cs").Any(file => File.ReadAllText(file).Contains('"' + title.Key + '"')), Is.True, "Título sem registro: " + title.Key);
            }
        }

        // O aviso do cais fica a um passo do atril: perto dele se lê, no atril se defende Ivo.
        [TestCase(366f, -49f, true)]
        [TestCase(366f, -50.4f, true)]
        [TestCase(364.7f, -49.2f, false)]
        public void TheNearestThingKeepsTheButton(float x, float z, bool task) =>
            Assert.That(MissionSpot.Wins(new Vector3(x, 1.5f, z), new Vector3(366f, 1.52f, -49.6f), new Vector3(364.6f, 2.28f, -48.55f)), Is.EqualTo(task));

        [Test]
        public void WhatSharesAPieceWithAClueKeepsTheButton() =>
            Assert.That(MissionSpot.Wins(Vector3.zero, new Vector3(1.2f, 0f, 0f), new Vector3(1f, .8f, 0f)), Is.True);

        [TestCase(true, "E15", false)]
        [TestCase(true, null, true)]
        [TestCase(true, "E11", true)]
        [TestCase(false, "E15", true)]
        public void OnlyBaitYieldsToUnreadTracks(bool bait, string unreadClue, bool wins)
        {
            var spot = new MissionSpot(() => Vector3.zero, .5f, () => "Objeto", null) { Bait = bait };
            Assert.That(spot.WinsAgainst(Vector3.zero, Vector3.forward, unreadClue), Is.EqualTo(wins));
        }

        [Test]
        public void EveryModelAndIconUsedByAMissionExists()
        {
            var code = string.Concat(Directory.GetFiles(Folder, "*.cs").Select(File.ReadAllText));
            foreach (string model in Regex.Matches(code, "Put\\(\"([A-Za-z_]+)\"").Select(match => match.Groups[1].Value).Where(name => !name.EndsWith("_")).Distinct())
                Assert.That(Resources.Load<GameObject>("Missions/" + model), Is.Not.Null, model);
            foreach (string icon in Regex.Matches(code, "\"(Item_[A-Za-z_]+)\"").Select(match => match.Groups[1].Value).Distinct())
                Assert.That(Resources.Load<Texture2D>("IslandUI/" + icon), Is.Not.Null, icon);
        }
    }
}
