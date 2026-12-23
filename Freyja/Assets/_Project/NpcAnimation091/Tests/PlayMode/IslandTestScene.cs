#if UNITY_EDITOR
using System.Collections;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Freyja.NpcAnimation.Tests
{
    /// <summary>Fecha a ilha ao fim do teste que a abriu: aberta, ela pesa nos quadros e deixa props para os testes seguintes.</summary>
    internal static class IslandTestScene
    {
        internal static IEnumerator Unload()
        {
            Scene island = SceneManager.GetSceneByName("Ilha_Principal");
            if (!island.isLoaded) yield break;
            LogAssert.ignoreFailingMessages = true;
            SceneManager.SetActiveScene(SceneManager.CreateScene("Depois da ilha " + System.Guid.NewGuid().ToString("N")));
            yield return SceneManager.UnloadSceneAsync(island);
            LogAssert.ignoreFailingMessages = false;
        }
    }
}
#endif
