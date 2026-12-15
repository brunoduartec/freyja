#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Freyja.Debugging
{
    /// <summary>
    /// Prova visual (spec 208): ambient occlusion e bloom escritos à mão para o pipeline Built-in.
    /// Desligado por padrão; F4 abre o painel. Roda em CameraEvent.BeforeImageEffects, antes do
    /// acabamento retro (OnRenderImage), sem depender da ordem dos componentes.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class CaisVisualProof : MonoBehaviour
    {
        public enum Mode { Off, AO, Bloom, AOBloom }

        private const string IslandScenePath = "Assets/_Project/Scenes/Ilha_Principal.unity";
        private const int CostWindowFrames = 120;

        private static readonly int SceneA = Shader.PropertyToID("_ProofSceneA");
        private static readonly int SceneB = Shader.PropertyToID("_ProofSceneB");
        private static readonly int AoA = Shader.PropertyToID("_ProofAoA");
        private static readonly int AoB = Shader.PropertyToID("_ProofAoB");
        private static readonly int BloomA = Shader.PropertyToID("_ProofBloomA");
        private static readonly int BloomB = Shader.PropertyToID("_ProofBloomB");
        private static readonly int AoTex = Shader.PropertyToID("_ProofAO");
        private static readonly int BloomTex = Shader.PropertyToID("_ProofBloom");
        private static readonly int Texel = Shader.PropertyToID("_ProofTexel");
        private static readonly int View = Shader.PropertyToID("_ProofView");
        private static readonly int AoParams = Shader.PropertyToID("_ProofAOParams");
        private static readonly int BloomParams = Shader.PropertyToID("_ProofBloomParams");

        [SerializeField] private Mode mode = Mode.Off;
        [SerializeField, Range(0.05f, 2f)] private float aoRadius = 0.4f;
        [SerializeField, Range(0f, 3f)] private float aoIntensity = 1f;
        [SerializeField, Range(0f, 0.2f)] private float aoBias = 0.03f;
        [SerializeField] private int aoSamples = 12;
        [SerializeField] private bool debugView;
        [SerializeField, Range(0f, 2f)] private float bloomThreshold = 0.5f;
        [SerializeField, Range(0f, 1f)] private float bloomKnee = 0.5f;
        [SerializeField, Range(0f, 2f)] private float bloomIntensity = 1f;
        [SerializeField, Range(0.5f, 4f)] private float bloomRadius = 2f;
        [SerializeField, Range(1, 4)] private int bloomIterations = 3;

        private Camera cam;
        private Freyja.Environment.CoastalDayNight clock;
        private bool holdHour;
        private bool hourHeld;
        private float heldHour = 12f;
        private float? hourBeforeHold;
        private Material material;
        private CommandBuffer buffer;
        private bool attached;
        private int appliedHash;
        private bool panelOpen;
        private Rect panelRect = new Rect(12, 12, 300, 10);
        private Vector2 scroll;

        private readonly float[] costMs = new float[4];
        private int costFrames;
        private float costAccum;

        public Mode CurrentMode => mode;
        public float LastCostMs(Mode m) => costMs[(int)m];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (SceneManager.GetActiveScene().path != IslandScenePath) return;
            Camera camera = Camera.main;
            if (camera == null || camera.TryGetComponent<CaisVisualProof>(out _)) return;
            camera.gameObject.AddComponent<CaisVisualProof>();
        }

        public void SetMode(Mode value)
        {
            if (mode == value) return;
            mode = value;
            costFrames = 0;
            costAccum = 0f;
        }

        private void OnEnable()
        {
            cam = GetComponent<Camera>();
            Shader shader = Resources.Load<Shader>("CaisVisualProof");
            if (shader == null || !shader.isSupported)
            {
                Debug.LogWarning("Cais visual proof unavailable: shader missing or unsupported.", this);
                enabled = false;
                return;
            }
            material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            buffer = new CommandBuffer { name = "Freyja Cais Visual Proof" };
            appliedHash = int.MinValue;
        }

        private void OnDisable()
        {
            if (hourHeld && clock != null) clock.PreviewHour = hourBeforeHold;
            hourHeld = false;
            Detach(destroyBuffer: true);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f4Key.wasPressedThisFrame) panelOpen = !panelOpen;
            UpdateHour();

            costAccum += Time.unscaledDeltaTime;
            if (++costFrames >= CostWindowFrames)
            {
                costMs[(int)mode] = costAccum / costFrames * 1000f;
                costFrames = 0;
                costAccum = 0f;
            }

            if (mode == Mode.Off)
            {
                if (attached) Detach(destroyBuffer: false);
                return;
            }

            cam.depthTextureMode |= DepthTextureMode.DepthNormals;
            int hash = ComputeHash();
            if (!attached || hash != appliedHash)
            {
                Rebuild();
                appliedHash = hash;
            }
        }

        // Fixa a hora do dia pelo PreviewHour do relógio, devolvendo o valor anterior ao soltar
        // (o menu inicial usa 6,35). O relógio continua intacto fora da prova.
        private void UpdateHour()
        {
            if (clock == null) clock = FindFirstObjectByType<Freyja.Environment.CoastalDayNight>();
            if (clock == null) return;
            if (holdHour)
            {
                if (!hourHeld)
                {
                    hourBeforeHold = clock.PreviewHour;
                    hourHeld = true;
                }
                clock.PreviewHour = heldHour;
            }
            else if (hourHeld)
            {
                clock.PreviewHour = hourBeforeHold;
                hourHeld = false;
            }
        }

        public void HoldHour(float hour)
        {
            heldHour = Mathf.Repeat(hour, 24f);
            holdHour = true;
        }

        public void ReleaseHour() => holdHour = false;

        private int ComputeHash()
        {
            unchecked
            {
                int h = (int)mode;
                h = h * 31 + cam.pixelWidth;
                h = h * 31 + cam.pixelHeight;
                h = h * 31 + (cam.orthographic ? 1 : 0);
                h = h * 31 + cam.fieldOfView.GetHashCode();
                h = h * 31 + cam.orthographicSize.GetHashCode();
                h = h * 31 + cam.farClipPlane.GetHashCode();
                h = h * 31 + aoRadius.GetHashCode();
                h = h * 31 + aoIntensity.GetHashCode();
                h = h * 31 + aoBias.GetHashCode();
                h = h * 31 + aoSamples;
                h = h * 31 + bloomThreshold.GetHashCode();
                h = h * 31 + bloomKnee.GetHashCode();
                h = h * 31 + bloomIntensity.GetHashCode();
                h = h * 31 + bloomRadius.GetHashCode();
                h = h * 31 + bloomIterations;
                h = h * 31 + (debugView ? 1 : 0);
                return h;
            }
        }

        private void Detach(bool destroyBuffer)
        {
            if (attached && cam != null && buffer != null)
                cam.RemoveCommandBuffer(CameraEvent.BeforeImageEffects, buffer);
            attached = false;
            if (!destroyBuffer) return;
            buffer?.Release();
            buffer = null;
            if (material != null) Destroy(material);
            material = null;
        }

        private void Rebuild()
        {
            if (attached) cam.RemoveCommandBuffer(CameraEvent.BeforeImageEffects, buffer);
            buffer.Clear();

            int w = cam.pixelWidth, h = cam.pixelHeight;
            RenderTextureFormat hdr = cam.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default;
            float tan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Vector2 scale = cam.orthographic
                ? new Vector2(cam.orthographicSize * cam.aspect, cam.orthographicSize)
                : new Vector2(tan * cam.aspect, tan);
            buffer.SetGlobalVector(View, new Vector4(scale.x, scale.y, cam.orthographic ? 1f : 0f, 0f));

            bool ao = mode == Mode.AO || mode == Mode.AOBloom;
            bool bloom = mode == Mode.Bloom || mode == Mode.AOBloom;

            buffer.GetTemporaryRT(SceneA, w, h, 0, FilterMode.Bilinear, hdr);
            buffer.Blit(BuiltinRenderTextureType.CameraTarget, SceneA);
            int current = SceneA;

            if (ao)
            {
                buffer.GetTemporaryRT(AoA, w, h, 0, FilterMode.Bilinear, RenderTextureFormat.ARGB32);
                buffer.GetTemporaryRT(AoB, w, h, 0, FilterMode.Bilinear, RenderTextureFormat.ARGB32);
                buffer.GetTemporaryRT(SceneB, w, h, 0, FilterMode.Bilinear, hdr);
                buffer.SetGlobalVector(Texel, new Vector4(1f / w, 1f / h, 0, 0));
                buffer.SetGlobalVector(AoParams, new Vector4(aoRadius, aoIntensity, aoBias, aoSamples));
                buffer.Blit(current, AoA, material, 0);
                buffer.Blit(AoA, AoB, material, 1);
                buffer.Blit(AoB, AoA, material, 2);
                buffer.SetGlobalTexture(AoTex, AoA);
                if (debugView && !bloom)
                {
                    buffer.Blit(AoA, BuiltinRenderTextureType.CameraTarget);
                }
                else if (bloom)
                {
                    buffer.Blit(current, SceneB, material, 3);
                    current = SceneB;
                }
                else
                {
                    buffer.Blit(current, BuiltinRenderTextureType.CameraTarget, material, 3);
                }
            }

            if (bloom)
            {
                int hw = Mathf.Max(1, w / 2), hh = Mathf.Max(1, h / 2);
                buffer.GetTemporaryRT(BloomA, hw, hh, 0, FilterMode.Bilinear, hdr);
                buffer.GetTemporaryRT(BloomB, hw, hh, 0, FilterMode.Bilinear, hdr);
                buffer.SetGlobalVector(BloomParams, new Vector4(bloomThreshold, bloomKnee, bloomIntensity, bloomRadius));
                buffer.SetGlobalVector(Texel, new Vector4(1f / w, 1f / h, 0, 0));
                buffer.Blit(current, BloomA, material, 4);
                buffer.SetGlobalVector(Texel, new Vector4(1f / hw, 1f / hh, 0, 0));
                for (int i = 0; i < bloomIterations; i++)
                {
                    buffer.Blit(BloomA, BloomB, material, 5);
                    buffer.Blit(BloomB, BloomA, material, 6);
                }
                buffer.SetGlobalTexture(BloomTex, BloomA);
                buffer.Blit(current, BuiltinRenderTextureType.CameraTarget, material, debugView ? 8 : 7);
                buffer.ReleaseTemporaryRT(BloomA);
                buffer.ReleaseTemporaryRT(BloomB);
            }

            if (ao)
            {
                buffer.ReleaseTemporaryRT(AoA);
                buffer.ReleaseTemporaryRT(AoB);
                buffer.ReleaseTemporaryRT(SceneB);
            }
            buffer.ReleaseTemporaryRT(SceneA);

            cam.AddCommandBuffer(CameraEvent.BeforeImageEffects, buffer);
            attached = true;
        }

        private string Snapshot()
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            return $"mode={mode} ao(radius={aoRadius.ToString("0.###", c)}, intensity={aoIntensity.ToString("0.###", c)}, bias={aoBias.ToString("0.###", c)}, samples={aoSamples}) " +
                   $"debugView={debugView} bloom(threshold={bloomThreshold.ToString("0.###", c)}, knee={bloomKnee.ToString("0.###", c)}, intensity={bloomIntensity.ToString("0.###", c)}, radius={bloomRadius.ToString("0.###", c)}, iterations={bloomIterations}) " +
                   $"camera(ortho={cam.orthographic}, size={cam.orthographicSize.ToString("0.##", c)}, fov={cam.fieldOfView.ToString("0.#", c)}, {cam.pixelWidth}x{cam.pixelHeight})";
        }

        private void OnGUI()
        {
            if (!panelOpen) return;
            panelRect.width = 300f;
            panelRect.height = Mathf.Min(620f, Screen.height - 24f);
            panelRect = GUILayout.Window(0x208, panelRect, DrawPanel, "Prova visual no cais (F4)");
        }

        private void DrawPanel(int id)
        {
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(panelRect.height - 28f));
            GUILayout.BeginHorizontal();
            foreach (Mode m in new[] { Mode.Off, Mode.AO, Mode.Bloom, Mode.AOBloom })
            {
                string label = m == Mode.AOBloom ? "AO+Bloom" : m.ToString();
                if (GUILayout.Toggle(mode == m, label, GUI.skin.button)) SetMode(m);
            }
            GUILayout.EndHorizontal();

            debugView = GUILayout.Toggle(debugView, "Só o efeito (AO em cinza; bloom sobre preto)");

            GUILayout.Label("Hora do dia");
            holdHour = GUILayout.Toggle(holdHour, "Fixar hora");
            heldHour = Slider("Hora", heldHour, 0f, 24f);
            GUILayout.BeginHorizontal();
            foreach (float preset in new[] { 6f, 9f, 12f, 18f, 22f })
                if (GUILayout.Button(preset.ToString("0") + "h")) { heldHour = preset; holdHour = true; }
            GUILayout.EndHorizontal();

            GUILayout.Label("AO");
            aoRadius = Slider("Raio (m)", aoRadius, 0.05f, 2f);
            aoIntensity = Slider("Intensidade", aoIntensity, 0f, 3f);
            aoBias = Slider("Bias", aoBias, 0f, 0.2f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Amostras", GUILayout.Width(90));
            foreach (int s in new[] { 8, 12, 16 })
                if (GUILayout.Toggle(aoSamples == s, s.ToString(), GUI.skin.button)) aoSamples = s;
            GUILayout.EndHorizontal();

            GUILayout.Label("Bloom");
            bloomThreshold = Slider("Limiar", bloomThreshold, 0f, 2f);
            bloomKnee = Slider("Knee", bloomKnee, 0f, 1f);
            bloomIntensity = Slider("Intensidade", bloomIntensity, 0f, 2f);
            bloomRadius = Slider("Raio", bloomRadius, 0.5f, 4f);
            bloomIterations = Mathf.RoundToInt(Slider("Iterações", bloomIterations, 1, 4));

            GUILayout.Space(4);
            foreach (Mode m in new[] { Mode.Off, Mode.AO, Mode.Bloom, Mode.AOBloom })
                GUILayout.Label($"{m}: {(costMs[(int)m] > 0 ? costMs[(int)m].ToString("0.00", CultureInfo.InvariantCulture) + " ms/quadro" : "—")}");
            GUILayout.Label("(inclui vsync; use ordem relativa)");

            if (GUILayout.Button("Copiar valores")) GUIUtility.systemCopyBuffer = Snapshot();
            GUILayout.EndScrollView();
            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }

        private static float Slider(string label, float value, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(90));
            value = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.Label(value.ToString("0.00", CultureInfo.InvariantCulture), GUILayout.Width(40));
            GUILayout.EndHorizontal();
            return value;
        }
    }
}
#endif
