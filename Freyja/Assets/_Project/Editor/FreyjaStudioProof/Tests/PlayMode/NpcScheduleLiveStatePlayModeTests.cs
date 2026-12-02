using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Freyja.StudioProof.Tests
{
    // Estado ao vivo da Rotina (spec 127, T013): o NpcWorldRuntimeDriver grava schedule-live.json em Play Mode
    // com a hora do jogo e some ao ser desativado. Usa um relógio e um driver isolados, sem cena nem NPCs.
    // Reflexão: os tipos ficam no assembly de runtime, fora deste asmdef.
    public sealed class NpcScheduleLiveStatePlayModeTests
    {
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        private static string LivePath =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/FreyjaStudioBridge/schedule-live.json"));

        private static Type T(string name)
        {
            Type type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);
            if (type == null) throw new InvalidOperationException("Tipo ausente: " + name);
            return type;
        }

        [UnityTest]
        public IEnumerator WritesLiveStateWithGameMinuteAndRemovesItWhenDisabled()
        {
            var go = new GameObject("NpcScheduleLiveStateTest");
            // O driver sem NPCs registra "no NPC hosts" como erro; neste teste isolado isso é esperado.
            bool previousIgnore = LogAssert.ignoreFailingMessages;
            LogAssert.ignoreFailingMessages = true;
            try
            {
                // Sem sol e skybox o relógio se desabilita sozinho (erro esperado); o driver lê só clock.Hour.
                LogAssert.Expect(LogType.Error, "CoastalDayNight requires a directional light and a sky material.");
                MonoBehaviour clock = (MonoBehaviour)go.AddComponent(T("Freyja.Environment.CoastalDayNight"));
                MonoBehaviour driver = (MonoBehaviour)go.AddComponent(T("Freyja.NpcScheduling.Unity.NpcWorldRuntimeDriver"));
                clock.GetType().GetMethod("SetHour", Flags).Invoke(clock, new object[] { 9.5f });
                driver.GetType().GetField("clock", Flags).SetValue(driver, clock);

                // Remove resíduo de execução anterior para provar que o arquivo foi gravado por este Play Mode.
                if (File.Exists(LivePath)) File.Delete(LivePath);
                float deadline = Time.realtimeSinceStartup + 5f;
                while (!File.Exists(LivePath) && Time.realtimeSinceStartup < deadline)
                    yield return null;

                Assert.IsTrue(File.Exists(LivePath), "schedule-live.json não foi gravado em Play Mode");
                string json = File.ReadAllText(LivePath);
                StringAssert.Contains("\"schemaVersion\": 1", json);
                StringAssert.Contains("\"dayOfWeek\": \"monday\"", json);
                StringAssert.Contains("\"updatedAtUtc\":", json);
                StringAssert.Contains("\"npcs\": [", json);
                Match minute = Regex.Match(json, "\"gameMinute\": (\\d+)");
                Assert.IsTrue(minute.Success, "gameMinute ausente");
                int gameMinute = int.Parse(minute.Groups[1].Value);
                Assert.That(gameMinute, Is.InRange(570, 1439), "hora do jogo fora da faixa esperada");

                // Sem NPC hosts nesta cena de teste a lista é vazia; estados por NPC são cobertos pela Play Mode do mundo.
                go.SetActive(false);
                yield return null;
                Assert.IsFalse(File.Exists(LivePath), "schedule-live.json deveria sumir ao sair do Play Mode");
            }
            finally
            {
                LogAssert.ignoreFailingMessages = previousIgnore;
                if (go != null) UnityEngine.Object.Destroy(go);
            }
        }
    }
}
