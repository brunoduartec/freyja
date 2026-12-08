using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.Debugging
{
    [RequireComponent(typeof(Camera))]
    public sealed class RetroVisualComparison : MonoBehaviour
    {
        private Material finish;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            const string islandScenePath = "Assets/_Project/Scenes/Ilha_Principal.unity";
            if (SceneManager.GetActiveScene().path != islandScenePath) return;

            var camera = Camera.main;
            if (camera == null || camera.TryGetComponent<RetroVisualComparison>(out _)) return;
            camera.gameObject.AddComponent<RetroVisualComparison>();
        }

        private void Awake()
        {
            var shader = Resources.Load<Shader>("RetroVisualComparison");
            if (shader == null || !shader.isSupported)
            {
                Debug.LogWarning("Retro finish unavailable: shader missing or unsupported.", this);
                enabled = false;
                return;
            }

            finish = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            Graphics.Blit(source, destination, finish);
        }

        private void OnDestroy()
        {
            if (finish != null) Destroy(finish);
        }
    }
}
