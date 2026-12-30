using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Freyja.NpcWorldAgendas.Tests
{
    // Joga a campanha inteira sozinho, uma vez por possuído e uma sem cura. Demora: rodar só por este filtro.
    [Category("Roteiro")]
    public sealed class CampaignRehearsalTests
    {
        private const string IslandPath = "Assets/_Project/Scenes/Ilha_Principal.unity";
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        private const float LongestRun = 2400f;
        private string folder;
        private Component run;

        private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private T Read<T>(string property) => (T)run.GetType().GetProperty(property, Any).GetValue(run);

        [UnitySetUp] public IEnumerator OpenIsland()
        {
            // A partida de quem joga fica intocada.
            folder = Path.Combine(Path.GetTempPath(), "freyja-" + Path.GetRandomFileName());
            Find("Freyja.Prototype.SaveFile").GetProperty("Folder", Any).SetValue(null, folder);
            LogAssert.ignoreFailingMessages = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IslandPath, new LoadSceneParameters(LoadSceneMode.Single));
            LogAssert.ignoreFailingMessages = true;
        }

        [UnityTearDown] public IEnumerator CloseIsland()
        {
            if (run != null) UnityEngine.Object.Destroy(run.gameObject);
            Scene island = SceneManager.GetActiveScene();
            LogAssert.ignoreFailingMessages = true;
            SceneManager.SetActiveScene(SceneManager.CreateScene("Depois do roteiro " + Guid.NewGuid().ToString("N")));
            yield return SceneManager.UnloadSceneAsync(island);
            LogAssert.ignoreFailingMessages = false;
            Find("Freyja.SmartObjects.SmartObjectRegistry").GetMethod("ResetForTests", Any)?.Invoke(null, null);
            Find("Freyja.Prototype.SaveFile").GetProperty("Folder", Any).SetValue(null, null);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        [UnityTest, Timeout(2700000)]
        public IEnumerator ThreeCuresReachTheLastPage([Values("Artur Marçal", "Rosa Marçal", "Nuno Pires", "Rita Nogueira")] string possessed) =>
            Play(possessed, true);

        [UnityTest, Timeout(2700000)]
        public IEnumerator ThreeDaysWithoutACureAlsoEnd() => Play("Artur Marçal", false);

        private IEnumerator Play(string possessed, bool cures)
        {
            run = (Component)Find("Freyja.Prototype.CampaignRehearsal").GetMethod("Begin", Any).Invoke(null, new object[] { possessed, cures, false });
            float limit = Time.realtimeSinceStartup + LongestRun;
            while (!Read<bool>("Done") && Time.realtimeSinceStartup < limit)
            {
                LogAssert.ignoreFailingMessages = true;
                yield return null;
            }
            Assert.That(Read<bool>("Done"), Is.True, "o roteiro não terminou em 40 minutos");
            Assert.That(Read<string[]>("Problems"), Is.Empty, "relatório em " + Read<string>("ReportPath"));
        }
    }
}
