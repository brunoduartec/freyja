using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Freyja.Debugging
{
    // Temporary visual study: the existing camera and UI remain the source of truth.
    [RequireComponent(typeof(Camera))]
    public sealed class RetroVisualComparison : MonoBehaviour
    {
        private enum Look { Original, SubtlePixels, FullResolution }
        private Camera gameCamera;
        private RawImage display;
        private RenderTexture original;
        private RenderTexture temporary;
        private Material finish;
        private Look look;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (SceneManager.GetActiveScene().path != "Assets/_Project/Scenes/Ilha_Principal.unity") return;
            var cameraObject = GameObject.Find("Cais Gameplay Camera");
            if (cameraObject == null || cameraObject.GetComponent<RetroVisualComparison>() != null) return;
            cameraObject.AddComponent<RetroVisualComparison>();
        }

        private void Awake()
        {
            gameCamera = GetComponent<Camera>();
            original = gameCamera.targetTexture;
            foreach (var image in FindObjectsByType<RawImage>(FindObjectsSortMode.None))
                if (image.texture == original && original != null) { display = image; break; }
            var shader = Resources.Load<Shader>("RetroVisualComparison");
            if (original == null || display == null || shader == null || !shader.isSupported)
            {
                Debug.LogWarning("Retro visual comparison unavailable: camera target, display or shader missing.");
                enabled = false;
                return;
            }
            finish = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.f6Key.wasPressedThisFrame) SetLook(Look.Original);
                else if (keyboard.f7Key.wasPressedThisFrame) SetLook(Look.SubtlePixels);
                else if (keyboard.f8Key.wasPressedThisFrame) SetLook(Look.FullResolution);
            }
            if (look != Look.Original) EnsureTarget();
        }

        private void SetLook(Look value)
        {
            look = value;
            if (look == Look.Original) RestoreTarget();
            else EnsureTarget();
        }

        private void EnsureTarget()
        {
            // Match the 16:9 presentation area; the subtle variant uses half its dimensions.
            int height = Mathf.Max(1, Mathf.Min(Screen.height, Mathf.RoundToInt(Screen.width * 9f / 16f)));
            int width = Mathf.Max(1, Mathf.RoundToInt(height * 16f / 9f));
            if (look == Look.SubtlePixels) { width = Mathf.Max(1, width / 2); height = Mathf.Max(1, height / 2); }
            if (temporary != null && temporary.width == width && temporary.height == height) return;
            var descriptor = original.descriptor;
            descriptor.width = width;
            descriptor.height = height;
            var next = new RenderTexture(descriptor) { name = "Retro comparison (temporary)", filterMode = FilterMode.Point };
            next.Create();
            gameCamera.targetTexture = next;
            display.texture = next;
            ReleaseTemporary();
            temporary = next;
        }

        private void RestoreTarget()
        {
            if (gameCamera != null && gameCamera.targetTexture == temporary) gameCamera.targetTexture = original;
            if (display != null && display.texture == temporary) display.texture = original;
            ReleaseTemporary();
        }

        private void ReleaseTemporary()
        {
            if (temporary == null) return;
            temporary.Release();
            Destroy(temporary);
            temporary = null;
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (look == Look.Original || finish == null) Graphics.Blit(source, destination);
            else Graphics.Blit(source, destination, finish);
        }

        private void OnDisable() { RestoreTarget(); }
        private void OnDestroy()
        {
            RestoreTarget();
            if (finish != null) Destroy(finish);
        }
    }
}
