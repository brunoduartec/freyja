using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Freyja.Debugging
{
    /// <summary>
    /// Prova visual (spec 208): efeitos de imagem escritos à mão para o pipeline Built-in
    /// (AO, bloom, vinheta + correção de cor, névoa, contorno, profundidade de campo).
    /// Todos desligados por padrão; F4 abre o painel. Roda em CameraEvent.BeforeImageEffects,
    /// antes do acabamento retro (OnRenderImage), sem depender da ordem dos componentes.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class CaisVisualProof : MonoBehaviour
    {
        [Flags]
        public enum Effects
        {
            None = 0,
            AO = 1 << 0,
            Bloom = 1 << 1,
            Grade = 1 << 2,   // vinheta + correção de cor
            Fog = 1 << 3,
            Outline = 1 << 4,
            Dof = 1 << 5,
            Paint = 1 << 6,   // filtro pictórico (Kuwahara)
            Ramp = 1 << 7,    // rampa de cor por hora do dia
            Bands = 1 << 8,   // bandas de luminância
            Ink = 1 << 9,     // contorno de tinta irregular com boil
            Dither = 1 << 10, // dithering ordenado + paleta limitada (Obra Dinn)
            Halftone = 1 << 11, // meio-tom + hachura nas sombras (quadrinho)
            Tone = 1 << 12,   // tom nítido: noite legível e realces com cor
            Sharpen = 1 << 13, // nitidez de 1 px sem halo
            CharacterLight = 1 << 14, // luz de preenchimento noturna só nos personagens
            All = AO | Bloom | Grade | Fog | Outline | Dof | Paint | Ramp | Bands | Ink | Dither | Halftone | Tone | Sharpen | CharacterLight
        }

        // Passes do shader.
        private const int PassAo = 0, PassAoBlurH = 1, PassAoBlurV = 2, PassAoApply = 3,
            PassBloomPre = 4, PassBlurH = 5, PassBlurV = 6, PassBloomCompose = 7, PassBloomOnly = 8,
            PassDown = 9, PassDof = 10, PassGrade = 11, PassFog = 12, PassOutline = 13, PassPaint = 14, PassRamp = 15, PassBands = 16, PassInk = 17, PassDither = 18, PassHalftone = 19, PassTone = 20, PassSharpen = 21,
            PassDofDown = 22, PassDofBlurH = 23, PassDofBlurV = 24;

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
        private static readonly int DofTex = Shader.PropertyToID("_ProofDof");
        private static readonly int Texel = Shader.PropertyToID("_ProofTexel");
        private static readonly int View = Shader.PropertyToID("_ProofView");
        private static readonly int AoParams = Shader.PropertyToID("_ProofAOParams");
        private static readonly int BloomParams = Shader.PropertyToID("_ProofBloomParams");
        private static readonly int DofParams = Shader.PropertyToID("_ProofDofParams");
        private static readonly int GradeParams = Shader.PropertyToID("_ProofGrade");
        private static readonly int VignetteParams = Shader.PropertyToID("_ProofVignette");
        private static readonly int FogColor = Shader.PropertyToID("_ProofFogColor");
        private static readonly int FogParams = Shader.PropertyToID("_ProofFogParams");
        private static readonly int OutlineParams = Shader.PropertyToID("_ProofOutline");
        private static readonly int PaintParams = Shader.PropertyToID("_ProofPaint");
        private static readonly int RampParams = Shader.PropertyToID("_ProofRamp");
        private static readonly int RampShadow = Shader.PropertyToID("_ProofRampShadow");
        private static readonly int RampMid = Shader.PropertyToID("_ProofRampMid");
        private static readonly int RampLight = Shader.PropertyToID("_ProofRampLight");
        private static readonly int BandsParams = Shader.PropertyToID("_ProofBands");
        private static readonly int InkParams = Shader.PropertyToID("_ProofInk");
        private static readonly int InkFade = Shader.PropertyToID("_ProofInkFade");
        private static readonly int HalftoneParams = Shader.PropertyToID("_ProofHalftone");
        private static readonly int GradeEx = Shader.PropertyToID("_ProofGradeEx");
        private static readonly int DitherParams = Shader.PropertyToID("_ProofDither");
        private static readonly int DitherOffset = Shader.PropertyToID("_ProofDitherOff");
        private static readonly int ToneParams = Shader.PropertyToID("_ProofTone");
        private static readonly int ToneEx = Shader.PropertyToID("_ProofToneEx");
        private static readonly int ToneNight = Shader.PropertyToID("_ProofToneNight");
        private static readonly int SharpenParams = Shader.PropertyToID("_ProofSharpen");
        private static readonly int CleanFinish = Shader.PropertyToID("_FreyjaCleanFinish");
        private static readonly int InkTime = Shader.PropertyToID("_ProofInkTime");

        // Paleta por hora (0, 6, 12, 18 h): sombra e luz. O meio é a média.
        private static readonly Color[] RampShadowKeys =
        {
            new Color(0.07f, 0.08f, 0.24f), new Color(0.30f, 0.20f, 0.40f),
            new Color(0.17f, 0.25f, 0.42f), new Color(0.26f, 0.14f, 0.34f)
        };
        private static readonly Color[] RampLightKeys =
        {
            new Color(0.55f, 0.62f, 0.90f), new Color(1.00f, 0.72f, 0.55f),
            new Color(1.00f, 0.95f, 0.80f), new Color(1.00f, 0.60f, 0.36f)
        };

        [SerializeField] private Effects effects = Effects.None;
        [SerializeField] private bool debugView;
        [SerializeField, Range(3f, 12f)] private float rueValleyOrthoSize = 4f;

        [SerializeField, Range(0.05f, 2f)] private float aoRadius = 0.4f;
        [SerializeField, Range(0f, 3f)] private float aoIntensity = 1f;
        [SerializeField, Range(0f, 0.2f)] private float aoBias = 0.03f;
        [SerializeField] private int aoSamples = 12;

        [SerializeField, Range(0f, 2f)] private float bloomThreshold = 0.5f;
        [SerializeField, Range(0f, 1f)] private float bloomKnee = 0.5f;
        [SerializeField, Range(0f, 2f)] private float bloomIntensity = 1f;
        [SerializeField, Range(0.5f, 4f)] private float bloomRadius = 2f;
        [SerializeField, Range(1, 4)] private int bloomIterations = 3;

        [SerializeField, Range(0f, 1.5f)] private float vignetteIntensity = 0.45f;
        [SerializeField, Range(0.2f, 1.4f)] private float vignetteRadius = 0.7f;
        [SerializeField, Range(0.05f, 1f)] private float vignetteSoftness = 0.6f;
        [SerializeField, Range(0f, 0.6f)] private float gradeLift = 0f;
        [SerializeField, Range(0f, 1f)] private float nightBoost = 0f; // reforço automático quando o ambiente escurece (noite/entardecer)
        [SerializeField, Range(0f, 1f)] private float nightExposure = 0.5f;
        [SerializeField, Range(0f, 0.3f)] private float nightLift = 0.03f;
        [SerializeField, Range(0f, 0.6f)] private float nightBloom = 0.2f;
        [SerializeField, Range(0.02f, 0.5f)] private float nightPivot = 0.12f;
        [SerializeField, Range(0f, 0.8f)] private float nightRamp = 0.35f;
        [SerializeField, Range(0f, 0.6f)] private float nightSaturation = 0.25f;
        [SerializeField, Range(0f, 1f)] private float nightInkLight = 0f;
        private float nightFactor;
        [SerializeField, Range(0f, 2f)] private float saturation = 1.1f;
        [SerializeField, Range(0.5f, 1.5f)] private float contrast = 1.08f;
        [SerializeField, Range(-1f, 1f)] private float temperature = 0.15f;
        [SerializeField, Range(0.5f, 1.5f)] private float exposure = 1f;

        [SerializeField, Range(0f, 200f)] private float fogStart = 35f;
        [SerializeField, Range(1f, 400f)] private float fogEnd = 140f;
        [SerializeField, Range(0f, 1f)] private float fogStrength = 0.55f;

        [SerializeField, Range(1f, 3f)] private float outlineThickness = 1f;
        [SerializeField, Range(0.002f, 0.2f)] private float outlineDepth = 0.02f;
        [SerializeField, Range(0.05f, 1f)] private float outlineNormal = 0.35f;
        [SerializeField, Range(0f, 1f)] private float outlineStrength = 0.8f;

        [SerializeField, Range(1f, 150f)] private float dofFocus = 25f;
        [SerializeField, Range(1f, 100f)] private float dofRange = 15f;
        [SerializeField, Range(0f, 1f)] private float dofStrength = 0.8f;
        [SerializeField, Range(0.5f, 4f)] private float dofRadius = 2f;

        // Conversa: os dois rostos nítidos e o fundo fora de foco, sem passar pelo painel.
        private const float TalkSeconds = 0.45f;
        [SerializeField, Range(0f, 1f)] private float talkBlur = 0.85f;
        private Freyja.Prototype.CaisCameraRig rig;
        private (Vector3 First, Vector3 Second) talkFaces;
        private Vector3 lastEye;
        private float talk;
        private bool Blurs => (effects & Effects.Dof) != 0 || talk > 0f;

        [SerializeField, Range(0f, 1f)] private float rampStrength = 0.3f;
        [SerializeField, Range(3, 12)] private int halftoneCell = 5;
        [SerializeField, Range(0.1f, 0.9f)] private float halftoneThreshold = 0.45f;
        [SerializeField, Range(0f, 1f)] private float halftoneStrength = 0.8f;
        [SerializeField, Range(0f, 1f)] private float halftoneHatch = 0.6f;
        [SerializeField, Range(2, 16)] private int ditherLevels = 16;
        [SerializeField, Range(1, 4)] private int ditherBlock = 1;
        [SerializeField, Range(0f, 1f)] private float ditherStrength = 0.3f;
        [SerializeField, Range(0f, 1f)] private float ditherMono = 0f;
        [SerializeField] private bool ditherAnchor = true;
        [SerializeField, Range(2, 8)] private int bandCount = 4;
        [SerializeField, Range(0.01f, 0.5f)] private float bandSoftness = 0.3f;
        [SerializeField, Range(0f, 1f)] private float bandStrength = 0.7f;
        [SerializeField, Range(1f, 3f)] private float inkThickness = 2f;
        [SerializeField, Range(0.002f, 0.2f)] private float inkDepth = 0.012f;
        [SerializeField, Range(0.05f, 1f)] private float inkNormal = 0.2f;
        [SerializeField, Range(0f, 1f)] private float inkStrength = 1f;
        [SerializeField, Range(0f, 24f)] private float inkBoilFps = 10f;
        [SerializeField, Range(0f, 1f)] private float inkWobble = 0.5f;
        [SerializeField, Range(0f, 1f)] private float inkGaps = 0.3f;
        [SerializeField, Range(0f, 150f)] private float inkFadeStart = 20f;
        [SerializeField, Range(1f, 200f)] private float inkFadeEnd = 90f;
        [SerializeField, Range(0f, 1f)] private float inkFadeMin = 0.1f;
        [SerializeField, Range(0.5f, 3f)] private float toneExposure = 1.1f;
        [SerializeField, Range(0f, 1f)] private float toneContrast = 0.25f;
        [SerializeField, Range(0f, 2f)] private float toneSaturation = 1.1f;
        [SerializeField, Range(0f, 1f)] private float toneShadows = 0.1f;
        [SerializeField, Range(0.1f, 0.95f)] private float toneKnee = 0.6f;
        [SerializeField, Range(0f, 1f)] private float toneVignette = 0.1f;
        [SerializeField, Range(-1f, 1f)] private float toneTemperature = 0.1f;
        [SerializeField, Range(0.5f, 4f)] private float toneNightExposure = 1.5f;
        [SerializeField, Range(0f, 1f)] private float toneNightShadows = 0.3f;
        [SerializeField, Range(0f, 1f)] private float toneNightCool = 0.6f; // azul-violeta só nas sombras
        [SerializeField, Range(0f, 1f)] private float toneHotCore = 0.8f;
        [SerializeField, Range(0f, 2f)] private float sharpenStrength = 0.6f;
        [SerializeField, Range(0f, 0.1f)] private float sharpenSlack = 0.02f;
        [SerializeField, Range(0f, 1f)] private float cleanFinish = 0f; // 1 = sem véu nem grão do acabamento retrô
        [SerializeField] private bool hdr; // luzes acima de 1 alimentam o bloom sem estourar paredes claras
        private bool hdrForced;

        // Camada sem nome no projeto, usada só em execução para a luz não atingir o cenário.
        private const int CharacterLayer = 31;
        private const float CharacterScanSeconds = 1f;
        [SerializeField, Range(0f, 2f)] private float characterLight = 1.2f;
        private Light fillLight;
        private float nextCharacterScan;
        private readonly Dictionary<GameObject, int> characterLayers = new Dictionary<GameObject, int>();

        [SerializeField, Range(1, 8)] private int paintRadius = 3;
        [SerializeField, Range(0f, 1f)] private float paintStrength = 1f;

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
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private bool panelOpen;
        private Rect panelRect = new Rect(12, 12, 320, 10);
        private Vector2 scroll;
#endif

        private float baselineMs;
        private float currentMs;
        private int costFrames;
        private float costAccum;

        public Effects Active => effects;
        public float BaselineMs => baselineMs;
        public float CurrentMs => currentMs;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (SceneManager.GetActiveScene().path != IslandScenePath) return;
            Camera camera = Camera.main;
            if (camera == null || camera.TryGetComponent<CaisVisualProof>(out _)) return;
            camera.gameObject.AddComponent<CaisVisualProof>();
        }

        public void SetEffects(Effects value)
        {
            if (effects == value) return;
            effects = value;
            costFrames = 0;
            costAccum = 0f;
        }

        public void Toggle(Effects effect, bool on) => SetEffects(on ? effects | effect : effects & ~effect);

        public void SetDebugView(bool value) => debugView = value;

        /// <summary>
        /// Preset "Rue Valley": luzes definidas e coloridas, noite legível, personagem e cenário nítidos.
        /// HDR separa lampiões de paredes claras; o tom abre as sombras sem somar cinza; o véu e o grão
        /// do acabamento retrô saem. Halftone, névoa, rampa e o Grade antigo ficam só no painel F4.
        /// </summary>
        public void ApplyRueValley()
        {
            hdr = true; cleanFinish = 1f; nightBoost = 1f;
            aoRadius = 0.5f; aoIntensity = 0.35f; aoBias = 0.03f;
            bloomThreshold = 0.95f; bloomKnee = 0.3f; bloomIntensity = 0.35f; bloomRadius = 1.5f; bloomIterations = 2; nightBloom = 0.2f;
            toneExposure = 1.25f; toneContrast = 0.35f; toneSaturation = 0.95f; toneShadows = 0.2f; toneKnee = 0.5f;
            toneVignette = 0.1f; toneTemperature = 0.1f; toneNightExposure = 0.55f; toneNightShadows = 0.75f; toneNightCool = 1f; toneHotCore = 0.8f; characterLight = 1.2f;
            sharpenStrength = 0.6f; sharpenSlack = 0.02f;
            inkThickness = 1f; inkDepth = 0.012f; inkNormal = 0.55f; inkStrength = 0.7f;
            inkBoilFps = 8f; inkWobble = 0.3f; inkGaps = 0.15f; nightInkLight = 0f;
            inkFadeStart = 25f; inkFadeEnd = 100f; inkFadeMin = 0.15f;
            SetEffects(Effects.AO | Effects.Bloom | Effects.Ink | Effects.Tone | Effects.Sharpen | Effects.CharacterLight);
            ApplyRueValleyCamera();
        }

        /// <summary>
        /// Câmera do preset: ortográfica isométrica (35,26°/45°) mais próxima que a original (tamanho 4 em vez de 8),
        /// para o personagem ocupar cerca de 19% da altura da tela (referências de Rue Valley parecem 20–25% em cenas próximas). Usa o rig experimental da spec 206 (reversível).
        /// </summary>
        public void ApplyRueValleyCamera()
        {
            Freyja.Prototype.CaisCameraRig rig = FindFirstObjectByType<Freyja.Prototype.CaisCameraRig>();
            if (rig == null) return;
            rig.ExperimentalOrthographic = true;
            rig.ExperimentalPitch = 35.26f;
            rig.ExperimentalYaw = 45f;
            rig.ExperimentalSize = rueValleyOrthoSize;
            rig.ExperimentalDistance = 20f;
            rig.ExperimentalOffset = new Vector3(0f, 1f, 0f);
            rig.ExperimentalSmoothing = 8f;
            rig.IndoorFallback = true;
            rig.SetExperimental(true);
        }

        public void RestoreOriginalCamera()
        {
            Freyja.Prototype.CaisCameraRig rig = FindFirstObjectByType<Freyja.Prototype.CaisCameraRig>();
            if (rig != null) rig.SetExperimental(false);
        }

        public void HoldHour(float hour)
        {
            heldHour = Mathf.Repeat(hour, 24f);
            holdHour = true;
        }

        public void ReleaseHour() => holdHour = false;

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

        // O preset é o visual padrão do jogo: vale por cima dos valores antigos salvos na cena.
        private void Start() => ApplyRueValley();

        private void OnPreRender()
        {
            if (material == null) return;
            material.SetMatrix("_ProofCameraToWorld", cam.cameraToWorldMatrix);
            if (Blurs) Shader.SetGlobalVector(DofParams, FocusNow());
        }

        private void OnDisable()
        {
            ApplyCameraState(false);
            ReleaseCharacterLight();
            if (hourHeld && clock != null) clock.PreviewHour = hourBeforeHold;
            hourHeld = false;
            Detach(destroyBuffer: true);
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f4Key.wasPressedThisFrame) panelOpen = !panelOpen;
#endif
            UpdateHour();

            costAccum += Time.unscaledDeltaTime;
            if (++costFrames >= CostWindowFrames)
            {
                float ms = costAccum / costFrames * 1000f;
                if (effects == Effects.None) baselineMs = ms;
                currentMs = ms;
                costFrames = 0;
                costAccum = 0f;
            }

            if (effects == Effects.None)
            {
                if (attached) Detach(destroyBuffer: false);
                ApplyCameraState(false);
                ReleaseCharacterLight();
                return;
            }
            ApplyCameraState(true);

            cam.depthTextureMode |= DepthTextureMode.Depth | DepthTextureMode.DepthNormals;
            // A cor da névoa acompanha a hora do dia (ambiente do relógio).
            Color ambient = RenderSettings.ambientEquatorColor;
            Shader.SetGlobalColor(FogColor, Color.Lerp(ambient, Color.white, 0.35f));
            // Fator de noite 0..1 a partir da luminância do ambiente (meio-dia ≈ 0,53; 18 h ≈ 0,40; 22 h ≈ 0,38).
            nightFactor = Mathf.Round(Mathf.Clamp01((0.5f - ambient.grayscale) / 0.12f) * 20f) / 20f * nightBoost;

            UpdateTalk();
            UpdateCharacterLight();
            if ((effects & Effects.Ramp) != 0) UpdateRamp();
            if ((effects & (Effects.Dither | Effects.Halftone)) != 0)
            {
                // Ancora o padrão na cena: em câmera ortográfica, o pan vira deslocamento exato em pixels.
                Vector2 off = Vector2.zero;
                if (ditherAnchor)
                {
                    Vector3 sp = cam.WorldToScreenPoint(Vector3.zero);
                    off = new Vector2(Mathf.Round(sp.x), Mathf.Round(sp.y));
                }
                Shader.SetGlobalVector(DitherOffset, new Vector4(off.x, off.y, 0f, 0f));
            }
            if ((effects & Effects.Ink) != 0)
                Shader.SetGlobalVector(InkFade, new Vector4(inkFadeStart, inkFadeEnd, inkFadeMin, nightInkLight * nightFactor));
                Shader.SetGlobalVector(InkTime, new Vector4(inkBoilFps > 0f ? Mathf.Floor(Time.unscaledTime * inkBoilFps) : 0f, inkWobble, inkGaps, 0f));

            int hash = ComputeHash();
            if (!attached || hash != appliedHash)
            {
                Rebuild();
                appliedHash = hash;
            }
        }

        private void UpdateTalk()
        {
            // O rig pode estar em outro objeto que não o da câmera.
            if (rig == null && !TryGetComponent(out rig))
            {
                if (Time.frameCount % 60 == 0) rig = FindFirstObjectByType<Freyja.Prototype.CaisCameraRig>();
                if (rig == null) return;
            }
            if (rig.TalkFaces is { } faces) talkFaces = faces;
            talk = Mathf.MoveTowards(talk, rig.TalkFaces.HasValue && talkBlur > 0f ? 1f : 0f, Time.unscaledDeltaTime / TalkSeconds);
            // Um corte logo depois da conversa não leva o foco antigo para a cena nova.
            Vector3 eye = cam.transform.position;
            if (!rig.TalkFaces.HasValue && (eye - lastEye).sqrMagnitude > 4f) talk = 0f;
            lastEye = eye;
        }

        // Lido pouco antes de desenhar: a câmera já está no lugar do quadro.
        private Vector4 FocusNow()
        {
            if (talk <= 0f) return new Vector4(dofFocus, dofRange, dofStrength, 0f);
            Vector3 eye = cam.transform.position, ahead = cam.transform.forward;
            Vector2 focus = FocusOn(Vector3.Dot(talkFaces.First - eye, ahead), Vector3.Dot(talkFaces.Second - eye, ahead));
            return new Vector4(focus.x, focus.y, talkBlur * Mathf.SmoothStep(0f, 1f, talk), 0f);
        }

        /// <summary>Foco no meio dos dois e faixa nítida que cobre o corpo de ambos, por distante que um esteja do outro.</summary>
        internal static Vector2 FocusOn(float first, float second) =>
            new Vector2((first + second) * 0.5f, Mathf.Abs(first - second) + 2.6f);

        // Acompanha a câmera, de frente e de cima, para o personagem não virar silhueta longe dos lampiões.
        private void UpdateCharacterLight()
        {
            if ((effects & Effects.CharacterLight) == 0 || nightFactor <= 0f)
            {
                ReleaseCharacterLight();
                return;
            }
            if (fillLight == null)
            {
                fillLight = new GameObject("Luz dos personagens (prova 208)") { hideFlags = HideFlags.DontSave }.AddComponent<Light>();
                fillLight.type = LightType.Directional;
                fillLight.shadows = LightShadows.None;
                fillLight.renderMode = LightRenderMode.ForceVertex; // entra por SH: não disputa a vaga do sol nem cria passe extra
                fillLight.cullingMask = 1 << CharacterLayer;
                fillLight.color = new Color(1f, 0.93f, 0.84f);
            }
            fillLight.transform.rotation = cam.transform.rotation * Quaternion.Euler(10f, 30f, 0f);
            fillLight.intensity = characterLight * nightFactor;

            if (Time.unscaledTime < nextCharacterScan) return;
            nextCharacterScan = Time.unscaledTime + CharacterScanSeconds;
            foreach (SkinnedMeshRenderer body in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {
                GameObject go = body.gameObject;
                // Objeto com colisor guarda a camada original: trocá-la mudaria a física.
                if (go.layer == CharacterLayer || go.TryGetComponent<Collider>(out _)) continue;
                characterLayers[go] = go.layer;
                go.layer = CharacterLayer;
            }
        }

        private void ReleaseCharacterLight()
        {
            if (fillLight != null) Destroy(fillLight.gameObject);
            fillLight = null;
            nextCharacterScan = 0f;
            foreach (KeyValuePair<GameObject, int> entry in characterLayers)
                if (entry.Key != null) entry.Key.layer = entry.Value;
            characterLayers.Clear();
        }

        // HDR e acabamento limpo só valem com efeitos ligados; ao desligar, a câmera volta ao original.
        private void ApplyCameraState(bool active)
        {
            Shader.SetGlobalFloat(CleanFinish, active ? cleanFinish : 0f);
            bool want = active && hdr;
            if (cam == null || want == hdrForced) return;
            if (want && cam.allowHDR) return; // já era HDR: nada a devolver depois
            cam.allowHDR = want;
            hdrForced = want;
        }

        // Fixa a hora do dia pelo PreviewHour do relógio, devolvendo o valor anterior ao soltar
        // (o menu inicial usa a própria prévia). O relógio continua intacto fora da prova.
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

        // Cores da rampa acompanham a hora do dia (PreviewHour da prova ou hora real do relógio).
        private void UpdateRamp()
        {
            float hour = clock != null ? (clock.PreviewHour ?? clock.Hour) : 12f;
            float phase = Mathf.Repeat(hour, 24f) / 6f;
            int a = Mathf.FloorToInt(phase) % 4;
            int b = (a + 1) % 4;
            float t = Mathf.SmoothStep(0f, 1f, phase - Mathf.Floor(phase));
            Color shadow = Color.Lerp(RampShadowKeys[a], RampShadowKeys[b], t);
            Color light = Color.Lerp(RampLightKeys[a], RampLightKeys[b], t);
            Shader.SetGlobalColor(RampShadow, shadow);
            Shader.SetGlobalColor(RampLight, light);
            Shader.SetGlobalColor(RampMid, Color.Lerp(shadow, light, 0.5f));
        }

        private int ComputeHash()
        {
            unchecked
            {
                int h = (int)effects;
                void Add(float f) => h = h * 31 + f.GetHashCode();
                h = h * 31 + cam.pixelWidth;
                h = h * 31 + cam.pixelHeight;
                h = h * 31 + (cam.orthographic ? 1 : 0);
                h = h * 31 + (debugView ? 1 : 0);
                h = h * 31 + (Blurs ? 1 : 0);
                h = h * 31 + (cam.allowHDR ? 1 : 0);
                h = h * 31 + aoSamples;
                h = h * 31 + bloomIterations;
                Add(cam.fieldOfView); Add(cam.orthographicSize); Add(cam.farClipPlane); Add(nightFactor);
                Add(aoRadius); Add(aoIntensity); Add(aoBias);
                Add(bloomThreshold); Add(bloomKnee); Add(bloomIntensity); Add(bloomRadius);
                Add(vignetteIntensity); Add(vignetteRadius); Add(vignetteSoftness);
                Add(saturation); Add(contrast); Add(temperature); Add(exposure);
                Add(gradeLift); Add(nightBoost); Add(nightExposure); Add(nightLift); Add(nightBloom); Add(nightPivot); Add(nightRamp); Add(nightSaturation); Add(nightInkLight);
                Add(fogStart); Add(fogEnd); Add(fogStrength);
                Add(outlineThickness); Add(outlineDepth); Add(outlineNormal); Add(outlineStrength);
                Add(dofRadius);
                Add(toneExposure); Add(toneContrast); Add(toneSaturation); Add(toneShadows); Add(toneKnee); Add(toneVignette); Add(toneTemperature);
                Add(toneNightExposure); Add(toneNightShadows); Add(toneNightCool); Add(toneHotCore); Add(sharpenStrength); Add(sharpenSlack);
                h = h * 31 + paintRadius; Add(paintStrength);
                h = h * 31 + bandCount; Add(rampStrength); Add(bandSoftness); Add(bandStrength);
                Add(inkThickness); Add(inkDepth); Add(inkNormal); Add(inkStrength); Add(inkWobble); Add(inkGaps);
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
            int hw = Mathf.Max(1, w / 2), hh = Mathf.Max(1, h / 2);
            RenderTextureFormat hdr = cam.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default;
            float tan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Vector2 scale = cam.orthographic
                ? new Vector2(cam.orthographicSize * cam.aspect, cam.orthographicSize)
                : new Vector2(tan * cam.aspect, tan);
            buffer.SetGlobalVector(View, new Vector4(scale.x, scale.y, cam.orthographic ? 1f : 0f, 0f));

            bool ao = (effects & Effects.AO) != 0;
            bool bloom = (effects & Effects.Bloom) != 0;
            bool dof = Blurs;

            buffer.GetTemporaryRT(SceneA, w, h, 0, FilterMode.Bilinear, hdr);
            buffer.GetTemporaryRT(SceneB, w, h, 0, FilterMode.Bilinear, hdr);
            if (ao)
            {
                buffer.GetTemporaryRT(AoA, w, h, 0, FilterMode.Bilinear, RenderTextureFormat.ARGB32);
                buffer.GetTemporaryRT(AoB, w, h, 0, FilterMode.Bilinear, RenderTextureFormat.ARGB32);
            }
            if (bloom || dof)
            {
                // O desfoque guarda no alfa quanto de cada pixel está fora de foco.
                RenderTextureFormat half = dof ? RenderTextureFormat.ARGBHalf : hdr;
                buffer.GetTemporaryRT(BloomA, hw, hh, 0, FilterMode.Bilinear, half);
                buffer.GetTemporaryRT(BloomB, hw, hh, 0, FilterMode.Bilinear, half);
            }

            Vector4 fullTexel = new Vector4(1f / w, 1f / h, 0f, 0f);
            Vector4 halfTexel = new Vector4(1f / hw, 1f / hh, 0f, 0f);
            var steps = new List<Action<RenderTargetIdentifier, RenderTargetIdentifier>>();

            void ComputeAoMap(RenderTargetIdentifier src)
            {
                buffer.SetGlobalVector(Texel, fullTexel);
                buffer.SetGlobalVector(AoParams, new Vector4(aoRadius, aoIntensity, aoBias, aoSamples));
                buffer.Blit(src, AoA, material, PassAo);
                buffer.Blit(AoA, AoB, material, PassAoBlurH);
                buffer.Blit(AoB, AoA, material, PassAoBlurV);
                buffer.SetGlobalTexture(AoTex, AoA);
            }

            void ComputeBloomMap(RenderTargetIdentifier src)
            {
                buffer.SetGlobalVector(BloomParams, new Vector4(Mathf.Max(0f, bloomThreshold - nightBloom * nightFactor), bloomKnee, bloomIntensity * (1f + nightBloom * 2f * nightFactor), bloomRadius));
                buffer.SetGlobalVector(Texel, fullTexel);
                buffer.Blit(src, BloomA, material, PassBloomPre);
                buffer.SetGlobalVector(Texel, halfTexel);
                for (int i = 0; i < bloomIterations; i++)
                {
                    buffer.Blit(BloomA, BloomB, material, PassBlurH);
                    buffer.Blit(BloomB, BloomA, material, PassBlurV);
                }
                buffer.SetGlobalTexture(BloomTex, BloomA);
            }

            if (debugView && ao)
            {
                steps.Add((src, dst) => { ComputeAoMap(src); buffer.Blit(AoA, dst); });
            }
            else if (debugView && bloom)
            {
                steps.Add((src, dst) => { ComputeBloomMap(src); buffer.Blit(src, dst, material, PassBloomOnly); });
            }
            else
            {
                if (ao)
                    steps.Add((src, dst) => { ComputeAoMap(src); buffer.Blit(src, dst, material, PassAoApply); });
                if ((effects & Effects.Paint) != 0)
                    steps.Add((src, dst) =>
                    {
                        buffer.SetGlobalVector(Texel, fullTexel);
                        buffer.SetGlobalVector(PaintParams, new Vector4(paintRadius, paintStrength, 0f, 0f));
                        buffer.Blit(src, dst, material, PassPaint);
                    });
                if ((effects & Effects.Fog) != 0)
                    steps.Add((src, dst) =>
                    {
                        buffer.SetGlobalVector(FogParams, new Vector4(fogStart, Mathf.Max(fogEnd, fogStart + 1f), fogStrength, 0f));
                        buffer.Blit(src, dst, material, PassFog);
                    });
                if ((effects & Effects.Outline) != 0)
                    steps.Add((src, dst) =>
                    {
                        buffer.SetGlobalVector(Texel, fullTexel);
                        buffer.SetGlobalVector(OutlineParams, new Vector4(outlineThickness, outlineDepth, outlineNormal, outlineStrength));
                        buffer.Blit(src, dst, material, PassOutline);
                    });
                if ((effects & Effects.Ink) != 0)
                    steps.Add((src, dst) =>
                    {
                        buffer.SetGlobalVector(Texel, fullTexel);
                        buffer.SetGlobalVector(InkParams, new Vector4(inkThickness, inkDepth, inkNormal, inkStrength));
                        buffer.Blit(src, dst, material, PassInk);
                    });
                if (dof)
                    steps.Add((src, dst) =>
                    {
                        buffer.SetGlobalVector(BloomParams, new Vector4(0f, 0f, 0f, dofRadius));
                        buffer.SetGlobalVector(Texel, fullTexel);
                        buffer.Blit(src, BloomA, material, PassDofDown);
                        buffer.SetGlobalVector(Texel, halfTexel);
                        buffer.Blit(BloomA, BloomB, material, PassDofBlurH);
                        buffer.Blit(BloomB, BloomA, material, PassDofBlurV);
                        buffer.SetGlobalTexture(DofTex, BloomA);
                        buffer.Blit(src, dst, material, PassDof);
                    });
                if (bloom)
                    steps.Add((src, dst) => { ComputeBloomMap(src); buffer.Blit(src, dst, material, PassBloomCompose); });
                if ((effects & Effects.Bands) != 0)
                    steps.Add((src, dst) =>
                    {
                        buffer.SetGlobalVector(BandsParams, new Vector4(bandCount, bandSoftness, bandStrength, 0f));
                        buffer.Blit(src, dst, material, PassBands);
                    });
                if ((effects & Effects.Ramp) != 0)
                    steps.Add((src, dst) =>
                    {
                        buffer.SetGlobalVector(RampParams, new Vector4(Mathf.Clamp01(rampStrength + nightRamp * nightFactor), 0f, 0f, 0f));
                        buffer.Blit(src, dst, material, PassRamp);
                    });
                if ((effects & Effects.Halftone) != 0)
                    steps.Add((src, dst) =>
                    {
                        buffer.SetGlobalVector(Texel, fullTexel);
                        buffer.SetGlobalVector(HalftoneParams, new Vector4(halftoneCell, halftoneThreshold, halftoneStrength, halftoneHatch));
                        buffer.Blit(src, dst, material, PassHalftone);
                    });
                if ((effects & Effects.Grade) != 0)
                    steps.Add((src, dst) =>
                    {
                        buffer.SetGlobalVector(GradeEx, new Vector4(Mathf.Lerp(0.5f, nightPivot, nightFactor), 0f, 0f, 0f));
                        buffer.SetGlobalVector(GradeParams, new Vector4(saturation * (1f + nightSaturation * nightFactor), contrast, temperature, exposure * (1f + nightExposure * nightFactor)));
                        buffer.SetGlobalVector(VignetteParams, new Vector4(vignetteIntensity, vignetteRadius, vignetteSoftness, Mathf.Lerp(gradeLift, nightLift, nightFactor)));
                        buffer.Blit(src, dst, material, PassGrade);
                    });
                if ((effects & Effects.Tone) != 0)
                    steps.Add((src, dst) =>
                    {
                        buffer.SetGlobalVector(ToneParams, new Vector4(toneExposure * Mathf.Lerp(1f, toneNightExposure, nightFactor), toneContrast, toneSaturation, Mathf.Lerp(toneShadows, toneNightShadows, nightFactor)));
                        buffer.SetGlobalVector(ToneEx, new Vector4(toneTemperature * (1f - nightFactor), toneKnee, toneVignette, 0.75f));
                        buffer.SetGlobalVector(ToneNight, new Vector4(toneNightCool * nightFactor, toneHotCore, 0f, 0f));
                        buffer.Blit(src, dst, material, PassTone);
                    });
                if ((effects & Effects.Sharpen) != 0)
                    steps.Add((src, dst) =>
                    {
                        buffer.SetGlobalVector(Texel, fullTexel);
                        buffer.SetGlobalVector(SharpenParams, new Vector4(sharpenStrength, sharpenSlack, 0f, 0f));
                        buffer.Blit(src, dst, material, PassSharpen);
                    });
            }

            if ((effects & Effects.Dither) != 0)
                steps.Add((src, dst) =>
                {
                    buffer.SetGlobalVector(Texel, fullTexel);
                    buffer.SetGlobalVector(DitherParams, new Vector4(ditherLevels, ditherBlock, ditherStrength, ditherMono));
                    buffer.Blit(src, dst, material, PassDither);
                });

            buffer.Blit(BuiltinRenderTextureType.CameraTarget, SceneA);
            RenderTargetIdentifier current = SceneA;
            int currentId = SceneA;
            for (int i = 0; i < steps.Count; i++)
            {
                bool last = i == steps.Count - 1;
                int nextId = currentId == SceneA ? SceneB : SceneA;
                RenderTargetIdentifier dst = last ? (RenderTargetIdentifier)BuiltinRenderTextureType.CameraTarget : nextId;
                steps[i](current, dst);
                current = nextId;
                currentId = nextId;
            }

            buffer.ReleaseTemporaryRT(SceneA);
            buffer.ReleaseTemporaryRT(SceneB);
            if (ao) { buffer.ReleaseTemporaryRT(AoA); buffer.ReleaseTemporaryRT(AoB); }
            if (bloom || dof) { buffer.ReleaseTemporaryRT(BloomA); buffer.ReleaseTemporaryRT(BloomB); }

            cam.AddCommandBuffer(CameraEvent.BeforeImageEffects, buffer);
            attached = true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private string Snapshot()
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            string F(float f) => f.ToString("0.###", c);
            return $"effects={effects} debugView={debugView} " +
                   $"ao(radius={F(aoRadius)}, intensity={F(aoIntensity)}, bias={F(aoBias)}, samples={aoSamples}) " +
                   $"bloom(threshold={F(bloomThreshold)}, knee={F(bloomKnee)}, intensity={F(bloomIntensity)}, radius={F(bloomRadius)}, iterations={bloomIterations}) " +
                   $"grade(lift={F(gradeLift)}, nightBoost={F(nightBoost)}/{F(nightExposure)}/{F(nightLift)}/{F(nightBloom)}/{F(nightPivot)}/{F(nightSaturation)}/{F(nightRamp)}/{F(nightInkLight)}, vignette={F(vignetteIntensity)}/{F(vignetteRadius)}/{F(vignetteSoftness)}, sat={F(saturation)}, contrast={F(contrast)}, temp={F(temperature)}, exposure={F(exposure)}) " +
                   $"tone(exposure={F(toneExposure)}, contrast={F(toneContrast)}, sat={F(toneSaturation)}, shadows={F(toneShadows)}, knee={F(toneKnee)}, vignette={F(toneVignette)}, temp={F(toneTemperature)}, night={F(toneNightExposure)}/{F(toneNightShadows)}/{F(toneNightCool)}, hot={F(toneHotCore)}) sharpen({F(sharpenStrength)}/{F(sharpenSlack)}) characterLight={F(characterLight)} clean={F(cleanFinish)} hdr={hdr} " +
                   $"fog(start={F(fogStart)}, end={F(fogEnd)}, strength={F(fogStrength)}) " +
                   $"outline(thickness={F(outlineThickness)}, depth={F(outlineDepth)}, normal={F(outlineNormal)}, strength={F(outlineStrength)}) " +
                   $"ramp(strength={F(rampStrength)}) bands(count={bandCount}, softness={F(bandSoftness)}, strength={F(bandStrength)}) " +
                   $"ink(thickness={F(inkThickness)}, depth={F(inkDepth)}, normal={F(inkNormal)}, strength={F(inkStrength)}, boilFps={F(inkBoilFps)}, wobble={F(inkWobble)}, gaps={F(inkGaps)}, fadeStart={F(inkFadeStart)}, fadeEnd={F(inkFadeEnd)}, fadeMin={F(inkFadeMin)}) halftone(cell={halftoneCell}, threshold={F(halftoneThreshold)}, strength={F(halftoneStrength)}, hatch={F(halftoneHatch)}) dither(levels={ditherLevels}, block={ditherBlock}, strength={F(ditherStrength)}, mono={F(ditherMono)}, anchor={ditherAnchor}) " +
                   $"paint(radius={paintRadius}, strength={F(paintStrength)}) " +
                   $"dof(focus={F(dofFocus)}, range={F(dofRange)}, strength={F(dofStrength)}, radius={F(dofRadius)}) " +
                   $"hora={(holdHour ? F(heldHour) : "livre")} camera(ortho={cam.orthographic}, size={F(cam.orthographicSize)}, fov={F(cam.fieldOfView)}, {cam.pixelWidth}x{cam.pixelHeight})";
        }

        private void OnGUI()
        {
            if (!panelOpen) return;
            panelRect.width = 320f;
            panelRect.height = Mathf.Min(680f, Screen.height - 24f);
            panelRect = GUILayout.Window(0x208, panelRect, DrawPanel, "Prova visual no cais (F4)");
        }

        private bool EffectToggle(Effects effect, string label)
        {
            bool on = (effects & effect) != 0;
            bool now = GUILayout.Toggle(on, label);
            if (now != on) Toggle(effect, now);
            return now;
        }

        private void DrawPanel(int id)
        {
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(panelRect.height - 28f));

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Tudo desligado")) SetEffects(Effects.None);
            if (GUILayout.Button("Preset Rue Valley")) ApplyRueValley();
            if (GUILayout.Button("Tudo ligado")) SetEffects(Effects.All);
            if (GUILayout.Button("Câmera original")) RestoreOriginalCamera();
            GUILayout.EndHorizontal();
            debugView = GUILayout.Toggle(debugView, "Só o efeito (AO em cinza; bloom sobre preto)");

            GUILayout.Label("Hora do dia");
            holdHour = GUILayout.Toggle(holdHour, "Fixar hora");
            heldHour = Slider("Hora", heldHour, 0f, 24f);
            GUILayout.BeginHorizontal();
            foreach (float preset in new[] { 6f, 9f, 12f, 18f, 22f })
                if (GUILayout.Button(preset.ToString("0") + "h")) { heldHour = preset; holdHour = true; }
            GUILayout.EndHorizontal();

            if (EffectToggle(Effects.Ramp, "Rampa de cor por hora"))
                rampStrength = Slider("Força", rampStrength, 0f, 1f);

            if (EffectToggle(Effects.Bands, "Bandas de sombra"))
            {
                bandCount = Mathf.RoundToInt(Slider("Nº de bandas", bandCount, 2, 8));
                bandSoftness = Slider("Suavidade", bandSoftness, 0.01f, 0.5f);
                bandStrength = Slider("Força", bandStrength, 0f, 1f);
            }

            if (EffectToggle(Effects.Halftone, "Meio-tom + hachura (quadrinho)"))
            {
                halftoneCell = Mathf.RoundToInt(Slider("Célula (px)", halftoneCell, 3, 12));
                halftoneThreshold = Slider("Limiar de sombra", halftoneThreshold, 0.1f, 0.9f);
                halftoneStrength = Slider("Força", halftoneStrength, 0f, 1f);
                halftoneHatch = Slider("Hachura", halftoneHatch, 0f, 1f);
            }

            if (EffectToggle(Effects.Dither, "Dithering + paleta limitada (Obra Dinn)"))
            {
                ditherLevels = Mathf.RoundToInt(Slider("Níveis por canal", ditherLevels, 2, 16));
                ditherBlock = Mathf.RoundToInt(Slider("Bloco (px)", ditherBlock, 1, 4));
                ditherStrength = Slider("Força do dither", ditherStrength, 0f, 1f);
                ditherMono = Slider("Duas tintas (mono)", ditherMono, 0f, 1f);
                ditherAnchor = GUILayout.Toggle(ditherAnchor, "Ancorar na cena (estável ao mover)");
            }

            if (EffectToggle(Effects.Ink, "Contorno de tinta (boil)"))
            {
                inkThickness = Slider("Espessura (px)", inkThickness, 1f, 3f);
                inkDepth = Slider("Lim. profundidade", inkDepth, 0.002f, 0.2f);
                inkNormal = Slider("Lim. normal", inkNormal, 0.05f, 1f);
                inkStrength = Slider("Força", inkStrength, 0f, 1f);
                inkBoilFps = Slider("Boil (quadros/s)", inkBoilFps, 0f, 24f);
                inkWobble = Slider("Oscilação", inkWobble, 0f, 1f);
                inkGaps = Slider("Falhas no traço", inkGaps, 0f, 1f);
                inkFadeStart = Slider("Fade: início (m)", inkFadeStart, 0f, 150f);
                inkFadeEnd = Slider("Fade: fim (m)", inkFadeEnd, 1f, 200f);
                inkFadeMin = Slider("Fade: opacidade mín.", inkFadeMin, 0f, 1f);
            }

            if (EffectToggle(Effects.Paint, "Filtro pictórico (Kuwahara)"))
            {
                paintRadius = Mathf.RoundToInt(Slider("Raio (px)", paintRadius, 1, 8));
                paintStrength = Slider("Força", paintStrength, 0f, 1f);
            }

            if (EffectToggle(Effects.AO, "AO (oclusão ambiente)"))
            {
                aoRadius = Slider("Raio (m)", aoRadius, 0.05f, 2f);
                aoIntensity = Slider("Intensidade", aoIntensity, 0f, 3f);
                aoBias = Slider("Bias", aoBias, 0f, 0.2f);
                GUILayout.BeginHorizontal();
                GUILayout.Label("Amostras", GUILayout.Width(90));
                foreach (int s in new[] { 8, 12, 16 })
                    if (GUILayout.Toggle(aoSamples == s, s.ToString(), GUI.skin.button)) aoSamples = s;
                GUILayout.EndHorizontal();
            }

            if (EffectToggle(Effects.Bloom, "Bloom"))
            {
                bloomThreshold = Slider("Limiar", bloomThreshold, 0f, 2f);
                bloomKnee = Slider("Knee", bloomKnee, 0f, 1f);
                bloomIntensity = Slider("Intensidade", bloomIntensity, 0f, 2f);
                bloomRadius = Slider("Raio", bloomRadius, 0.5f, 4f);
                bloomIterations = Mathf.RoundToInt(Slider("Iterações", bloomIterations, 1, 4));
            }

            if (EffectToggle(Effects.Grade, "Vinheta + correção de cor"))
            {
                vignetteIntensity = Slider("Vinheta", vignetteIntensity, 0f, 1.5f);
                vignetteRadius = Slider("Raio", vignetteRadius, 0.2f, 1.4f);
                vignetteSoftness = Slider("Suavidade", vignetteSoftness, 0.05f, 1f);
                gradeLift = Slider("Levantar sombras", gradeLift, 0f, 0.6f);
                nightBoost = Slider("Reforço à noite (auto)", nightBoost, 0f, 1f);
                nightExposure = Slider("  noite: exposição", nightExposure, 0f, 1f);
                nightLift = Slider("  noite: levantar sombras", nightLift, 0f, 0.3f);
                nightBloom = Slider("  noite: bloom", nightBloom, 0f, 0.6f);
                nightPivot = Slider("  noite: pivô do contraste", nightPivot, 0.02f, 0.5f);
                nightSaturation = Slider("  noite: saturação", nightSaturation, 0f, 0.6f);
                nightRamp = Slider("  noite: rampa violeta", nightRamp, 0f, 0.8f);
                nightInkLight = Slider("  noite: contorno claro", nightInkLight, 0f, 1f);
                saturation = Slider("Saturação", saturation, 0f, 2f);
                contrast = Slider("Contraste", contrast, 0.5f, 1.5f);
                temperature = Slider("Temperatura", temperature, -1f, 1f);
                exposure = Slider("Exposição", exposure, 0.5f, 1.5f);
            }

            if (EffectToggle(Effects.Tone, "Tom nítido (noite legível)"))
            {
                toneExposure = Slider("Exposição", toneExposure, 0.5f, 3f);
                toneContrast = Slider("Contraste", toneContrast, 0f, 1f);
                toneSaturation = Slider("Saturação", toneSaturation, 0f, 2f);
                toneShadows = Slider("Abrir sombras", toneShadows, 0f, 1f);
                toneKnee = Slider("Joelho das luzes", toneKnee, 0.1f, 0.95f);
                toneVignette = Slider("Vinheta", toneVignette, 0f, 1f);
                toneTemperature = Slider("Temperatura (dia)", toneTemperature, -1f, 1f);
                toneNightExposure = Slider("  noite: exposição ×", toneNightExposure, 0.5f, 4f);
                toneNightShadows = Slider("  noite: sombras", toneNightShadows, 0f, 1f);
                toneNightCool = Slider("  noite: azul", toneNightCool, 0f, 1f);
                toneHotCore = Slider("Núcleo das luzes", toneHotCore, 0f, 1f);
            }

            if (EffectToggle(Effects.Sharpen, "Nitidez (1 px, sem halo)"))
            {
                sharpenStrength = Slider("Força", sharpenStrength, 0f, 2f);
                sharpenSlack = Slider("Folga", sharpenSlack, 0f, 0.1f);
            }

            if (EffectToggle(Effects.CharacterLight, "Luz dos personagens (só à noite)"))
                characterLight = Slider("Intensidade", characterLight, 0f, 2f);

            cleanFinish = Slider("Sem véu/grão retrô", cleanFinish, 0f, 1f);
            hdr = GUILayout.Toggle(hdr, "HDR (luzes alimentam o bloom)");

            if (EffectToggle(Effects.Fog, "Névoa de profundidade"))
            {
                fogStart = Slider("Início (m)", fogStart, 0f, 200f);
                fogEnd = Slider("Fim (m)", fogEnd, 1f, 400f);
                fogStrength = Slider("Força", fogStrength, 0f, 1f);
            }

            if (EffectToggle(Effects.Outline, "Contorno"))
            {
                outlineThickness = Mathf.Round(Slider("Espessura (px)", outlineThickness, 1f, 3f));
                outlineDepth = Slider("Lim. profundidade", outlineDepth, 0.002f, 0.2f);
                outlineNormal = Slider("Lim. normal", outlineNormal, 0.05f, 1f);
                outlineStrength = Slider("Força", outlineStrength, 0f, 1f);
            }

            if (EffectToggle(Effects.Dof, "Profundidade de campo"))
            {
                dofFocus = Slider("Foco (m)", dofFocus, 1f, 150f);
                dofRange = Slider("Faixa nítida (m)", dofRange, 1f, 100f);
                dofStrength = Slider("Força", dofStrength, 0f, 1f);
                dofRadius = Slider("Raio do desfoque", dofRadius, 0.5f, 4f);
            }

            talkBlur = Slider("Desfoque nas conversas", talkBlur, 0f, 1f);

            GUILayout.Space(4);
            string baseline = baselineMs > 0 ? baselineMs.ToString("0.00", CultureInfo.InvariantCulture) : "—";
            string current = currentMs > 0 ? currentMs.ToString("0.00", CultureInfo.InvariantCulture) : "—";
            GUILayout.Label($"Sem efeitos: {baseline} ms · atual: {current} ms");
            GUILayout.Label("(inclui vsync; use ordem relativa)");
            if (GUILayout.Button("Copiar valores")) GUIUtility.systemCopyBuffer = Snapshot();

            GUILayout.EndScrollView();
            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }

        private static float Slider(string label, float value, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(110));
            value = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.Label(value.ToString("0.00", CultureInfo.InvariantCulture), GUILayout.Width(40));
            GUILayout.EndHorizontal();
            return value;
        }
#endif
    }
}
