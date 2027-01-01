#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Freyja.Environment;
using Freyja.Prototype;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Freyja.Debugging
{
    /// <summary>
    /// Teste de brilho e chuva: piso do cais molhado, ferragem metálica nos lampiões próximos e chuva forte
    /// (<see cref="HeavyRain"/>). F6 abre o painel. Desligado por padrão; nenhum material ou cena é alterado.
    /// </summary>
    [DefaultExecutionOrder(200)] // o reflexo do céu vem depois de HeavyRain fechar o céu
    [DisallowMultipleComponent]
    public sealed class WetPierProof : MonoBehaviour
    {
        private const string IslandScenePath = "Assets/_Project/Scenes/Ilha_Principal.unity";
        private const string PierName = "Cais_Modular_171";
        private const float LampReach = 20f;
        private const float FloorHeight = 0.6f; // acima disso a peça é parede, estaca ou poste
        private const float SettleSeconds = 1.5f;
        private const float ProbeSeconds = 0.5f;

        private static readonly string[] FloorMaterials = { "pier_tabua", "pier_madeira", "calcario", "madeira_castanha", "madeira_escura" };
        private static readonly string[] MetalMaterials = { "iron", "ferro", "metal" };
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Glossiness");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");

        private readonly List<Slot> floor = new List<Slot>();
        private readonly List<Slot> metal = new List<Slot>();
        private MaterialPropertyBlock block;
        private ReflectionProbe probe;
        private Bounds area;
        private float nextProbe;

        private bool wet, polished, skyReflection = true;
        private float wetSmoothness = 0.75f, wetDarkening = 0.35f;
        private float metalSmoothness = 0.55f, metallic = 0.85f;
        // No metal a cor vira a cor do reflexo; o marrom-escuro original refletiria quase nada.
        private Color metalColor = new Color(0.46f, 0.39f, 0.32f);

        private HeavyRain rain;
#if UNITY_EDITOR
        private const int VideoRate = 30;
        private const float VideoSeconds = 6f;
        private UnityEditor.Media.MediaEncoder recorder;
#endif

        private CaisSessionController session;
        private bool panelOpen, capturing, restoreCapture;
        private string message = "";
        private Rect panel = new Rect(0f, 12f, 320f, 0f);

        private readonly struct Slot
        {
            public readonly Renderer Renderer;
            public readonly int Index;
            public readonly Color Color;

            public Slot(Renderer renderer, int index, Color color)
            {
                Renderer = renderer;
                Index = index;
                Color = color;
            }
        }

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
            if (SceneManager.GetActiveScene().path != IslandScenePath || FindFirstObjectByType<WetPierProof>() != null) return;
            new GameObject("Teste do cais molhado").AddComponent<WetPierProof>();
        }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            rain = HeavyRain.Shared();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f6Key.wasPressedThisFrame && !capturing)
                SetPanelOpen(!panelOpen);
        }

        private void LateUpdate()
        {
            if (probe == null || !probe.enabled || Time.unscaledTime < nextProbe) return;
            nextProbe = Time.unscaledTime + ProbeSeconds;
            probe.RenderProbe();
        }

        private void OnDisable()
        {
            StopRecording();
            capturing = false;
            SetPanelOpen(false);
            if (rain != null) rain.Raining = false;
            wet = polished = false;
            Apply();
            if (probe != null) Destroy(probe.gameObject);
        }

        // Como no F3, a sessão solta o cursor enquanto o painel está aberto. O efeito continua depois de fechar.
        private void SetPanelOpen(bool open)
        {
            if (open == panelOpen) return;
            if (open)
            {
                if (session == null) session = FindFirstObjectByType<CaisSessionController>();
                if (session == null || !session.IsInitialized || session.IsModalOpen) return;
                restoreCapture = session.IsCaptured;
                panel.x = Screen.width - panel.width - 12f;
                if (floor.Count + metal.Count == 0) Collect();
            }
            panelOpen = open;
            if (session != null) session.SetModalOpen(open, restoreCapture);
        }

        private void Collect()
        {
            Transform pier = null;
            foreach (Transform item in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (item.name.StartsWith(PierName, StringComparison.Ordinal)) { pier = item; break; }
            if (pier == null)
            {
                message = PierName + " não encontrado na cena.";
                Debug.LogWarning("WetPierProof: " + message, this);
                return;
            }

            area = new Bounds(pier.position, Vector3.one);
            foreach (Renderer part in pier.GetComponentsInChildren<Renderer>())
            {
                if (Sheltered(part.transform, pier)) continue;
                area.Encapsulate(part.bounds);
                if (part.bounds.size.y <= FloorHeight) Add(part, FloorMaterials, floor);
                Add(part, MetalMaterials, metal);
            }

            foreach (VillageNightLights village in FindObjectsByType<VillageNightLights>(FindObjectsSortMode.None))
                foreach (Renderer part in village.GetComponentsInChildren<Renderer>())
                    if (area.SqrDistance(part.bounds.center) <= LampReach * LampReach) Add(part, MetalMaterials, metal);

            message = $"{floor.Count} superfícies de piso e {metal.Count} de ferro.";
            if (floor.Count == 0 || metal.Count == 0) Debug.LogWarning("WetPierProof: " + message, this);
        }

        // O galpão e o que há dentro dele continuam secos.
        private static bool Sheltered(Transform part, Transform pier)
        {
            if (part.GetComponentInParent<BuildingReveal>() != null) return true;
            for (; part != null && part != pier; part = part.parent)
                if (part.name.StartsWith("Interior", StringComparison.OrdinalIgnoreCase) ||
                    part.name.StartsWith("Galp", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static void Add(Renderer part, string[] names, List<Slot> slots)
        {
            Material[] materials = part.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null || !material.HasProperty(SmoothnessId) || !material.HasProperty(ColorId)) continue;
                foreach (string name in names)
                    if (material.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        slots.Add(new Slot(part, i, material.GetColor(ColorId)));
                        break;
                    }
            }
        }

        private void Apply()
        {
            foreach (Slot slot in floor)
            {
                Color color = slot.Color * (1f - wetDarkening);
                color.a = slot.Color.a;
                Set(slot, wet, color, wetSmoothness, 0f);
            }
            foreach (Slot slot in metal) Set(slot, polished, metalColor, metalSmoothness, metallic);
            UpdateProbe();
        }

        private void Set(Slot slot, bool on, Color color, float smoothness, float metalness)
        {
            if (slot.Renderer == null) return;
            if (!on)
            {
                slot.Renderer.SetPropertyBlock(null, slot.Index);
                return;
            }
            block.Clear();
            block.SetColor(ColorId, color);
            block.SetFloat(SmoothnessId, smoothness);
            block.SetFloat(MetallicId, metalness);
            slot.Renderer.SetPropertyBlock(block, slot.Index);
        }

        // O reflexo padrão da cena não acompanha o relógio; esta sonda reflete só o céu da hora.
        private void UpdateProbe()
        {
            bool on = skyReflection && (wet || polished);
            if (probe == null)
            {
                if (!on) return;
                probe = new GameObject("Reflexo do céu (teste)").AddComponent<ReflectionProbe>();
                probe.mode = ReflectionProbeMode.Realtime;
                probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
                probe.clearFlags = ReflectionProbeClearFlags.Skybox;
                probe.cullingMask = 0;
                probe.resolution = 64;
                probe.hdr = true;
                probe.transform.position = area.center;
                probe.size = area.size + Vector3.one * (LampReach * 2f);
            }
            probe.enabled = on;
            nextProbe = 0f;
        }

        private void OnGUI()
        {
            if (panelOpen && !capturing) panel = GUILayout.Window(0x245, panel, DrawPanel, "Cais molhado e lampiões (F6)");
        }

        private void DrawPanel(int id)
        {
            GUILayout.Label(message);
            if (QualitySettings.pixelLightCount < 2)
                GUILayout.Label("Qualidade baixa: os lampiões não dão brilho. Use Alta ou mais.");
            if (!QualitySettings.realtimeReflectionProbes)
                GUILayout.Label("Esta qualidade não atualiza o reflexo do céu.");

            bool raining = GUILayout.Toggle(rain.Raining, "Chuva forte");
            if (raining != rain.Raining) SetRain(raining);
            FirstRain intro = FindFirstObjectByType<FirstRain>();
            if (intro != null && GUILayout.Button("Repetir a chuva do começo (feche o painel)")) intro.Repeat();
            RainShelter shelter = FindFirstObjectByType<RainShelter>();
            if (shelter != null && rain.Raining)
            {
                GUILayout.Label(shelter.Status());
                if (GUILayout.Button("Salvar levantamento dos abrigos")) SaveSurvey(shelter);
            }
            rain.Amount = Slider("Quantidade", rain.Amount, 0.3f, 1.6f);
            rain.Opacity = Slider("Traço", rain.Opacity, 0.1f, 1f);
            rain.Wind = Slider("Vento", rain.Wind, 0f, 8f);
            rain.StrikesPerMinute = Slider("Raios/min", rain.StrikesPerMinute, 0f, 10f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Encharcar o chão")) WetGround.Shared().Settle(true);
            if (GUILayout.Button("Secar o chão")) WetGround.Shared().Settle(false);
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Raio agora") && rain.Raining) rain.Strike();
            rain.Overcast = Slider("Céu fechado", rain.Overcast, 0f, 1f);

            GUI.changed = false;
            wet = GUILayout.Toggle(wet, "Piso molhado");
            wetSmoothness = Slider("Brilho", wetSmoothness, 0f, 0.95f);
            wetDarkening = Slider("Escurecer", wetDarkening, 0f, 0.7f);
            polished = GUILayout.Toggle(polished, "Ferro metálico");
            metalSmoothness = Slider("Brilho", metalSmoothness, 0f, 0.95f);
            metallic = Slider("Metal", metallic, 0f, 1f);
            skyReflection = GUILayout.Toggle(skyReflection, "Refletir o céu da hora");
            if (GUI.changed) Apply();

            CaisVisualProof clock = FindFirstObjectByType<CaisVisualProof>();
            if (clock != null)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Dia (12h)")) clock.HoldHour(12f);
                if (GUILayout.Button("Noite (22h)")) clock.HoldHour(22f);
                if (GUILayout.Button("Soltar hora")) clock.ReleaseHour();
                GUILayout.EndHorizontal();
                if (GUILayout.Button("Capturar antes e depois")) StartCoroutine(Capture(clock));
                if (GUILayout.Button("Gravar a chuva (prints e vídeo)")) StartCoroutine(CaptureRain(clock));
            }
            GUI.DragWindow();
        }

        private static float Slider(string label, float value, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label} {value:0.00}", GUILayout.Width(110f));
            value = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.EndHorizontal();
            return value;
        }

        // Chão, escadas e tábuas acompanham a chuva (WetGround). O piso brilhante do teste liga junto e pode sair sozinho.
        private void SetRain(bool on)
        {
            rain.Raining = on;
            wet = on;
            Apply();
        }

        private void SaveSurvey(RainShelter shelter)
        {
            string file = Path.Combine(OutputFolder("Chuva"), "Abrigos.csv");
            File.WriteAllText(file, shelter.Survey(), new System.Text.UTF8Encoding(true));
            message = "Levantamento em " + file;
            Debug.Log("WetPierProof: " + message + "\n" + shelter.Status());
        }

        private static string OutputFolder(string name)
        {
            string root = Application.isEditor ? Path.Combine(Application.dataPath, "..", "..", "output") : Application.persistentDataPath;
            string folder = Path.GetFullPath(Path.Combine(root, name));
            Directory.CreateDirectory(folder);
            return folder;
        }

        // Dia e noite com a câmera do jogo: print sem chuva, print com chuva e, no Editor, um vídeo curto sem som.
        private IEnumerator CaptureRain(CaisVisualProof clock)
        {
            capturing = true;
            bool wasRaining = rain.Raining, wasWet = wet;
            string folder = OutputFolder("Chuva");
            foreach (float hour in new[] { 12f, 22f })
            {
                string moment = Path.Combine(folder, hour < 18f ? "Dia" : "Noite");
                clock.HoldHour(hour);
                foreach (bool on in new[] { false, true })
                {
                    SetRain(on);
                    WetGround.Shared().Settle(on);
                    yield return new WaitForSeconds(SettleSeconds * 2f);
                    ScreenCapture.CaptureScreenshot(moment + (on ? "-Chuva.png" : "-Seco.png"));
                    yield return null;
                    yield return null;
                }
                rain.Strike(); // desenhado no LateUpdate deste mesmo quadro, antes do print
                ScreenCapture.CaptureScreenshot(moment + "-Raio.png");
                yield return new WaitForSeconds(SettleSeconds);
#if UNITY_EDITOR
                yield return Record(moment + "-Chuva.mp4");
#endif
            }
            clock.ReleaseHour();
            rain.Raining = wasRaining;
            wet = wasWet;
            Apply();
            capturing = false;
            message = "Chuva gravada em " + folder;
            Debug.Log("WetPierProof: " + message);
        }

#if UNITY_EDITOR
        private IEnumerator Record(string path)
        {
            yield return new WaitForEndOfFrame();
            int width = Screen.width & ~1, height = Screen.height & ~1; // H.264 exige lados pares
            recorder = new UnityEditor.Media.MediaEncoder(path, new UnityEditor.Media.VideoTrackAttributes
            {
                frameRate = new UnityEditor.Media.MediaRational(VideoRate),
                width = (uint)width,
                height = (uint)height,
                includeAlpha = false,
                bitRateMode = UnityEditor.VideoBitrateMode.High
            });
            Time.captureFramerate = VideoRate;
            var frame = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int i = 0; i < VideoRate * VideoSeconds; i++)
            {
                if (i == VideoRate * 2) rain.Strike();
                yield return new WaitForEndOfFrame();
                frame.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
                frame.Apply(false);
                recorder.AddFrame(frame);
            }
            Destroy(frame);
            StopRecording();
        }
#endif

        private void StopRecording()
        {
#if UNITY_EDITOR
            if (recorder == null) return;
            recorder.Dispose();
            recorder = null;
            Time.captureFramerate = 0;
#endif
        }

        // Quatro imagens com a câmera do jogo: dia e noite, sem e com o efeito.
        private IEnumerator Capture(CaisVisualProof clock)
        {
            capturing = true;
            bool wasWet = wet, wasPolished = polished;
            string folder = OutputFolder("CaisMolhado");
            foreach (float hour in new[] { 12f, 22f })
            {
                clock.HoldHour(hour);
                foreach (bool on in new[] { false, true })
                {
                    wet = polished = on;
                    Apply();
                    yield return new WaitForSecondsRealtime(SettleSeconds);
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{(hour < 18f ? "Dia" : "Noite")}-{(on ? "Depois" : "Antes")}.png"));
                    yield return null;
                    yield return null;
                }
            }
            clock.ReleaseHour();
            wet = wasWet;
            polished = wasPolished;
            Apply();
            capturing = false;
            message = "Capturas em " + folder;
            Debug.Log("WetPierProof: " + message);
        }
    }
}
#endif
