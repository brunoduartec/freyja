using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Freyja.NpcWorldAgendas.Tests
{
    // spec 128 / US5 (T020): a rotina do Nuno pausa e retoma (par CancelExternal/Resume usado pelo diálogo).
    public sealed class NpcWorldPauseTests
    {
        private const string IslandPath = "Assets/_Project/Scenes/Ilha_Principal.unity";
        private const string NunoPath = "/Ilha v3 — teste/Moradores/Nuno Pires";
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

        private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);

        [UnitySetUp] public IEnumerator LoadIsland()
        {
            var op = EditorSceneManager.LoadSceneAsyncInPlayMode(IslandPath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return op;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Ilha_Principal"));
            LogAssert.ignoreFailingMessages = true; // CoastalGrass.LateUpdate já existe na cena
        }

        // Aberta, a ilha pesa nos quadros e deixa props para os testes seguintes.
        [UnityTearDown] public IEnumerator UnloadIsland()
        {
            Scene island = SceneManager.GetActiveScene();
            LogAssert.ignoreFailingMessages = true;
            SceneManager.SetActiveScene(SceneManager.CreateScene("Depois da ilha"));
            yield return SceneManager.UnloadSceneAsync(island);
            LogAssert.ignoreFailingMessages = false;
        }

        // Limpa o estado global que a ilha deixa (registro de SmartObjects e filtro de logs) para os testes seguintes.
        [TearDown] public void ResetShared()
        {
            LogAssert.ignoreFailingMessages = false;
            Find("Freyja.SmartObjects.SmartObjectRegistry").GetMethod("ResetForTests", Any)?.Invoke(null, null);
        }

        private static string StateOf(object controller)
        {
            object snapshot = Find("Freyja.NpcScheduling.Unity.NpcActivityController").GetProperty("CurrentActivitySnapshot", Any).GetValue(controller);
            if (snapshot == null) return "none";
            return snapshot.GetType().GetProperty("State", Any).GetValue(snapshot).ToString();
        }

        [UnityTest] public IEnumerator DialogueCancelPausesAndResumeRestoresRoutine()
        {
            var nuno = GameObject.Find(NunoPath);
            Assert.That(nuno, Is.Not.Null, "Nuno Pires na Ilha_Principal");
            // Não mexe no relógio: SetHour para trás faz o driver recusar o tempo (clock_regressed).
            // A cena começa às 9:00, dentro da faixa de caminhada (07:00–22:00) da agenda do Nuno.
            var clock = UnityEngine.Object.FindObjectsByType(Find("Freyja.Environment.CoastalDayNight"), FindObjectsSortMode.None).FirstOrDefault();
            Assert.That(clock, Is.Not.Null, "relógio da ilha");

            var controller = nuno.GetComponent(Find("Freyja.NpcScheduling.Unity.NpcActivityController"));
            Assert.That(controller, Is.Not.Null, "controlador do Nuno");

            // Espera o Nuno entrar em movimento.
            float deadline = Time.realtimeSinceStartup + 60f;
            string state = "none";
            while (Time.realtimeSinceStartup < deadline)
            {
                state = StateOf(controller);
                if (state == "Moving" || state == "Executing") break;
                yield return null;
            }
            Assert.That(state == "Moving" || state == "Executing", "Nuno não entrou em movimento: " + state);

            // Pausa (mesmo gancho de OpenConversation).
            object snapshot = Find("Freyja.NpcScheduling.Unity.NpcActivityController").GetMethod("CancelExternal", Any).Invoke(controller, new object[] { "conversation" });
            Assert.That(snapshot, Is.Not.Null, "cancelamento da conversa aceito");
            yield return new WaitForSeconds(0.5f);
            Vector3 paused = nuno.transform.position;
            yield return new WaitForSeconds(2f);
            Assert.That(StateOf(controller), Is.Not.EqualTo("Executing").And.Not.EqualTo("Moving"), "a rotina seguiu durante a conversa");
            float drift = Vector3.Distance(paused, nuno.transform.position);
            Assert.That(drift, Is.LessThan(0.05f), "Nuno continuou andando durante a conversa: " + drift);

            // Retoma (mesmo gancho de ClosePanel).
            bool resumed = (bool)Find("Freyja.NpcScheduling.Unity.NpcActivityController").GetMethod("Resume", Any)
                .Invoke(controller, new object[] { controller.GetType().GetProperty("CurrentIntent", Any).GetValue(controller) });
            Assert.That(resumed, Is.True, "retomada aceita");
            // Desde 18/12 o Nuno trabalha parado na carga: retomar é voltar à atividade, andando ou não.
            deadline = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < deadline && StateOf(controller) != "Executing") yield return null;
            Assert.That(StateOf(controller), Is.EqualTo("Executing"), "Nuno não voltou à atividade após retomar");
        }
    }
}
