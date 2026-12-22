using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Environment
{
    [DisallowMultipleComponent]
    public sealed class CoastalDayNight : MonoBehaviour
    {
        [Header("Ilha viva")]
        [SerializeField] private bool livingCoast = true;
        [SerializeField] private bool atmosphere = true;
        [SerializeField] private bool finishing = true;
        [Header("Ciclo")]
        [SerializeField] private Light sun;
        [SerializeField] private Material sky;
        [SerializeField, Range(0f, 24f)] private float hour = 9f;
        [Tooltip("Duração de 24 h no ritmo da noite.")]
        [SerializeField, Min(1f)] private float cycleSeconds = 96f;
        [Tooltip("Segundos por hora das 6h às 18h, quando se investiga (spec 232).")]
        [SerializeField, Min(.1f)] private float daySecondsPerHour = 25f;
        [SerializeField] private bool advanceClock = true;
        [SerializeField, Range(0f, 360f)] private float sunriseAzimuth = 155f;
#if UNITY_EDITOR
        [System.NonSerialized] private float editorCalendarRate = 1f;
        public float EditorCalendarRate => editorCalendarRate;
        public void EditorSetCalendarRate(float value)
        {
            editorCalendarRate = value == 5f || value == 10f ? value : 1f;
        }
#endif

        public const float DayStart = 6f, DayEnd = 18f;

        public float Hour => Mathf.Repeat(hour, 24f);
        public bool IsPaused { get; set; }
        internal float? PreviewHour { get; set; }
        /// <summary>Hora mostrada na tela: a prévia (menu, painel F4), se houver, ou a hora real.</summary>
        public float VisualHour => Mathf.Repeat(PreviewHour ?? hour, 24f);
        public bool AdvancesAutomatically
        {
            get => advanceClock;
            set => advanceClock = value;
        }

        public void SetHour(float value)
        {
            hour = Mathf.Repeat(value, 24f);
            if (runtimeSky != null)
                ApplyLighting();
        }

        private static readonly int Zenith = Shader.PropertyToID("_Zenith");
        private static readonly int Middle = Shader.PropertyToID("_Middle");
        private static readonly int Horizon = Shader.PropertyToID("_Horizon");
        private static readonly int CloudLight = Shader.PropertyToID("_CloudLight");
        private static readonly int CloudShade = Shader.PropertyToID("_CloudShade");
        private static readonly int SolarTint = Shader.PropertyToID("_SolarTint");
        private static readonly int SolarDirection = Shader.PropertyToID("_SolarDirection");
        private static readonly int CloudDrift = Shader.PropertyToID("_CloudDrift");

        private static readonly Palette[] Palettes =
        {
            // Meia-noite, 6 h, 12 h e 18 h: alto, meio, horizonte, nuvem clara, nuvem escura, ambiente, sol.
            new Palette(new Color(0.03f, 0.055f, 0.16f), new Color(0.06f, 0.12f, 0.28f), new Color(0.13f, 0.25f, 0.42f),
                new Color(0.28f, 0.39f, 0.60f), new Color(0.09f, 0.16f, 0.33f),
                new Color(0.34f, 0.44f, 0.64f), new Color(1f, 0.50f, 0.22f)),
            new Palette(new Color(0.16f, 0.45f, 0.70f), new Color(0.50f, 0.76f, 0.82f), new Color(1f, 0.77f, 0.57f),
                new Color(1f, 0.93f, 0.80f), new Color(0.70f, 0.61f, 0.73f),
                new Color(0.56f, 0.57f, 0.63f), new Color(1f, 0.72f, 0.45f)),
            new Palette(new Color(0.13f, 0.42f, 0.74f), new Color(0.36f, 0.68f, 0.88f), new Color(0.72f, 0.89f, 0.93f),
                new Color(1f, 0.98f, 0.92f), new Color(0.57f, 0.70f, 0.84f),
                new Color(0.63f, 0.71f, 0.79f), new Color(1f, 0.96f, 0.79f)),
            new Palette(new Color(0.24f, 0.24f, 0.52f), new Color(0.76f, 0.42f, 0.52f), new Color(1f, 0.62f, 0.38f),
                new Color(1f, 0.74f, 0.50f), new Color(0.50f, 0.33f, 0.54f),
                new Color(0.50f, 0.44f, 0.56f), new Color(1f, 0.48f, 0.24f))
        };

        private const float CloudTurnsPerSecond = 0.0004f;

        private Material runtimeSky;
        private Material previousSky;
        private Light previousSun;
        private AmbientMode previousAmbientMode;
        private Color previousAmbientSky;
        private Color previousAmbientEquator;
        private Color previousAmbientGround;
        private Quaternion previousSunRotation;
        private Color previousSunColor;
        private float previousSunIntensity;
        private float previousShadowStrength;
        private float cloudTravel;

        private void OnEnable()
        {
            if (sun == null || sun.type != LightType.Directional || sky == null)
            {
                Debug.LogError("CoastalDayNight requires a directional light and a sky material.", this);
                enabled = false;
                return;
            }

            previousSky = RenderSettings.skybox;
            previousSun = RenderSettings.sun;
            previousAmbientMode = RenderSettings.ambientMode;
            previousAmbientSky = RenderSettings.ambientSkyColor;
            previousAmbientEquator = RenderSettings.ambientEquatorColor;
            previousAmbientGround = RenderSettings.ambientGroundColor;
            previousSunRotation = sun.transform.rotation;
            previousSunColor = sun.color;
            previousSunIntensity = sun.intensity;
            previousShadowStrength = sun.shadowStrength;

            runtimeSky = new Material(sky);
            RenderSettings.skybox = runtimeSky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            ApplyLighting();
        }

        private IslandEnvironment island;

        // Start runs after the scene's own wind controller, if present, has registered.
        private void Start() => island = new IslandEnvironment(sun);
        private void LateUpdate() => island?.Update(livingCoast, atmosphere, finishing);

        private void OnDestroy() => island?.Dispose();

        private void Update()
        {
            float delta = Time.deltaTime;
            float calendarDelta = delta;
#if UNITY_EDITOR
            calendarDelta *= editorCalendarRate;
#endif
            if (advanceClock && !IsPaused)
                hour = Advance(hour, calendarDelta, daySecondsPerHour, Mathf.Max(1f, cycleSeconds) / 24f);

            // Em voltas do céu: cada camada gira um número inteiro de vezes, então o reinício não salta.
            cloudTravel = Mathf.Repeat(cloudTravel + delta * CloudTurnsPerSecond, 1f);
            ApplyLighting();
        }

        /// <summary>Avança o relógio trocando de ritmo exatamente às 6h e às 18h, mesmo num quadro longo.</summary>
        public static float Advance(float from, float seconds, float daySeconds, float nightSeconds)
        {
            float now = Mathf.Repeat(from, 24f);
            for (int guard = 0; seconds > 0f && guard < 64; guard++)
            {
                bool day = now >= DayStart && now < DayEnd;
                float rate = Mathf.Max(.01f, day ? daySeconds : nightSeconds);
                float limit = day ? DayEnd : now < DayStart ? DayStart : 24f;
                float needed = (limit - now) * rate;
                if (seconds < needed) return now + seconds / rate;
                seconds -= needed;
                now = limit >= 24f ? 0f : limit;
            }
            return now;
        }

        private void OnDisable()
        {
            island?.Update(false, false, false);
            if (runtimeSky == null)
                return;

            if (RenderSettings.skybox == runtimeSky)
            {
                RenderSettings.skybox = previousSky;
                RenderSettings.sun = previousSun;
                RenderSettings.ambientMode = previousAmbientMode;
                RenderSettings.ambientSkyColor = previousAmbientSky;
                RenderSettings.ambientEquatorColor = previousAmbientEquator;
                RenderSettings.ambientGroundColor = previousAmbientGround;
            }

            if (sun != null)
            {
                sun.transform.rotation = previousSunRotation;
                sun.color = previousSunColor;
                sun.intensity = previousSunIntensity;
                sun.shadowStrength = previousShadowStrength;
            }

            Destroy(runtimeSky);
            runtimeSky = null;
        }

        private void ApplyLighting()
        {
            float visualHour = VisualHour;
            float phase = visualHour / 6f;
            int index = Mathf.Min(Mathf.FloorToInt(phase), Palettes.Length - 1);
            float blend = Mathf.SmoothStep(0f, 1f, phase - index);
            // O céu anoitece mais cedo e clareia mais tarde que a luz: noite plena entre 21 h e 3 h.
            float skyPhase = phase - index;
            if (index == 3) skyPhase = Mathf.Clamp01(skyPhase * 2f);
            else if (index == 0) skyPhase = Mathf.Clamp01(skyPhase * 2f - 1f);
            float skyBlend = Mathf.SmoothStep(0f, 1f, skyPhase);
            Palette from = Palettes[index];
            Palette to = Palettes[(index + 1) % Palettes.Length];

            float orbit = (visualHour - 6f) * Mathf.PI / 12f;
            Vector3 east = Quaternion.Euler(0f, sunriseAzimuth, 0f) * Vector3.forward;
            Vector3 high = 0.82f * Vector3.up + 0.57236f * Vector3.Cross(east, Vector3.up);
            Vector3 direction = (Mathf.Cos(orbit) * east + Mathf.Sin(orbit) * high).normalized;
            float daylight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.045f, 0.23f, direction.y));

            Color sunlight = Color.Lerp(from.Sun, to.Sun, blend);
            sun.transform.rotation = Quaternion.LookRotation(-direction);
            sun.color = sunlight;
            sun.intensity = 1.16f * daylight;
            sun.shadowStrength = previousShadowStrength * daylight;

            Color ambient = Color.Lerp(from.Ambient, to.Ambient, blend);
            // Keep the equator unchanged: it drives exposure, character fill and night bloom.
            Color upperSky = Color.Lerp(from.Middle, to.Middle, skyBlend);
            Color horizon = Color.Lerp(from.Horizon, to.Horizon, skyBlend);
            float tint = atmosphere && island != null ? daylight * 0.24f : 0f;
            Color skyBounce = Color.Lerp(upperSky, horizon, 0.3f);
            skyBounce *= ambient.grayscale / Mathf.Max(0.001f, skyBounce.grayscale);
            skyBounce.a = 1f;
            RenderSettings.ambientSkyColor = Color.Lerp(ambient, skyBounce, tint);
            RenderSettings.ambientEquatorColor = ambient * Mathf.Lerp(0.86f, 0.76f, daylight);
            RenderSettings.ambientGroundColor = ambient * Mathf.Lerp(0.68f, 0.56f, daylight);

            runtimeSky.SetColor(Zenith, Color.Lerp(from.Zenith, to.Zenith, skyBlend));
            runtimeSky.SetColor(Middle, upperSky);
            runtimeSky.SetColor(Horizon, horizon);
            island?.SetLight(visualHour, direction, daylight, horizon, sunlight, atmosphere, finishing);
            runtimeSky.SetColor(CloudLight, Color.Lerp(from.CloudLight, to.CloudLight, skyBlend));
            runtimeSky.SetColor(CloudShade, Color.Lerp(from.CloudShade, to.CloudShade, skyBlend));
            runtimeSky.SetColor(SolarTint, sunlight);
            runtimeSky.SetVector(SolarDirection, new Vector4(direction.x, direction.y, direction.z, 0f));
            runtimeSky.SetFloat(CloudDrift, cloudTravel);
        }

        private readonly struct Palette
        {
            public readonly Color Zenith;
            public readonly Color Middle;
            public readonly Color Horizon;
            public readonly Color CloudLight;
            public readonly Color CloudShade;
            public readonly Color Ambient;
            public readonly Color Sun;

            public Palette(Color zenith, Color middle, Color horizon, Color cloudLight, Color cloudShade,
                Color ambient, Color sun)
            {
                Zenith = zenith;
                Middle = middle;
                Horizon = horizon;
                CloudLight = cloudLight;
                CloudShade = cloudShade;
                Ambient = ambient;
                Sun = sun;
            }
        }
    }
}
