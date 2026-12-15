using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.Environment
{
    /// <summary>
    /// Entrega ao shader da água a direção do sol, o quanto é noite e os lampiões acesos mais próximos.
    /// O mar é uma malha só, e o Built-in limita as luzes por objeto; por isso os reflexos vão por aqui.
    /// </summary>
    public sealed class WaterLightReflections : MonoBehaviour
    {
        private const int MaxLights = 8;
        private const float ScanSeconds = 2f;
        private const float PickSeconds = 0.25f;
        private const float MaxFocusDistance = 45f;

        private static readonly int LightPositions = Shader.PropertyToID("_FreyjaWaterLightPos");
        private static readonly int LightColors = Shader.PropertyToID("_FreyjaWaterLightColor");
        private static readonly int LightCount = Shader.PropertyToID("_FreyjaWaterLightCount");
        private static readonly int SkyLight = Shader.PropertyToID("_FreyjaWaterSun");

        private readonly Vector4[] positions = new Vector4[MaxLights];
        private readonly Vector4[] colors = new Vector4[MaxLights];
        private readonly Light[] picked = new Light[MaxLights];
        private readonly float[] pickedDistance = new float[MaxLights];
        private Light[] lights = System.Array.Empty<Light>();
        private int count;
        private float nextScan;
        private float nextPick;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            CreateIfNeeded();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => CreateIfNeeded();

        private static void CreateIfNeeded()
        {
            if (FindFirstObjectByType<CoastalDayNight>() == null || FindFirstObjectByType<WaterLightReflections>() != null)
                return;
            new GameObject("Reflexos na água").AddComponent<WaterLightReflections>();
        }

        private void LateUpdate()
        {
            Light sun = RenderSettings.sun;
            if (sun != null)
            {
                Vector3 direction = -sun.transform.forward;
                float night = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.1f, 0.2f, direction.y));
                Shader.SetGlobalVector(SkyLight, new Vector4(direction.x, direction.y, direction.z, night));
            }

            Camera view = Camera.main;
            if (view == null) return;
            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + ScanSeconds;
                lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
                nextPick = 0f;
            }
            if (Time.unscaledTime >= nextPick)
            {
                nextPick = Time.unscaledTime + PickSeconds;
                Pick(Focus(view));
            }
            Upload();
        }

        private void OnDisable() => Shader.SetGlobalFloat(LightCount, 0f);

        // Ponto em que o centro da tela encontra o nível do mar.
        private static Vector3 Focus(Camera view)
        {
            Transform t = view.transform;
            float drop = -t.forward.y;
            float distance = drop > 0.05f ? t.position.y / drop : MaxFocusDistance * 0.5f;
            return t.position + t.forward * Mathf.Clamp(distance, 0f, MaxFocusDistance);
        }

        private void Pick(Vector3 focus)
        {
            count = 0;
            foreach (Light source in lights)
            {
                if (source == null || source.type != LightType.Point || !source.isActiveAndEnabled
                    || source.intensity <= 0f) continue;
                float distance = (source.transform.position - focus).sqrMagnitude;
                if (distance > MaxFocusDistance * MaxFocusDistance) continue;
                if (count == MaxLights && distance >= pickedDistance[MaxLights - 1]) continue;

                int slot = count < MaxLights ? count++ : MaxLights - 1;
                for (; slot > 0 && pickedDistance[slot - 1] > distance; slot--)
                {
                    picked[slot] = picked[slot - 1];
                    pickedDistance[slot] = pickedDistance[slot - 1];
                }
                picked[slot] = source;
                pickedDistance[slot] = distance;
            }
        }

        private void Upload()
        {
            for (int i = 0; i < count; i++)
            {
                Light source = picked[i];
                if (source == null || !source.isActiveAndEnabled)
                {
                    colors[i] = Vector4.zero;
                    continue;
                }
                Vector3 position = source.transform.position;
                positions[i] = new Vector4(position.x, position.y, position.z, Mathf.Max(0.1f, source.range));
                colors[i] = source.color.linear * source.intensity;
            }
            Shader.SetGlobalVectorArray(LightPositions, positions);
            Shader.SetGlobalVectorArray(LightColors, colors);
            Shader.SetGlobalFloat(LightCount, count);
        }
    }
}
