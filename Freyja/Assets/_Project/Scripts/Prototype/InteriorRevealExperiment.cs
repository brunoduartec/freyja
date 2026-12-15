using System;
using System.Collections.Generic;
using Freyja.Environment;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Freyja.Prototype
{
    [DisallowMultipleComponent]
    public sealed class InteriorRevealExperiment : MonoBehaviour
    {
        private const float HalfWidth = 3.6f;
        private const float HalfDepth = 2.7f;
        private const float FullWallHeight = 2.62f;
        private const float Threshold = 0.15f;
        private const float CameraBlendSpeed = 5f;

        public enum Room { Exterior, A, B }
        public enum RevealTreatment { Hide, Cut, Fade }

        [Serializable]
        public class Wall
        {
            public Renderer[] Full;
            public Transform Low;
            public Vector3 Normal;
            public bool Manual;
        }

        public CaisCameraRig Rig;
        public CaisSessionController Session;
        public Wall[] Walls;
        public Renderer[] Roof, RoomA, RoomB;
        public Renderer CoverA, CoverB;
        public Light Sun;
        public Light[] InteriorLights;
        public CoastalDayNight DayNight;
        public IslandWaypointWalker TestResident;
        public Transform[] ResidentDestinations;

        public RevealTreatment Treatment = RevealTreatment.Hide;
        public bool PerRoom, ForceClosed, PreserveShadows, Night, ZoomInside, CenterOnHouse, PanelOpen;
        public bool AutomaticWalls = true;
        public bool RespondToEntry = true;
        public bool HideRoof = true;
        public bool HideDivider = true;
        public bool HideAdjacent = true;
        public float WallHeight = 0.5f;
        public float FadeDuration = 0.45f;
        public float FadeOpacity = 0.15f;
        public float ExteriorZoom = 8f;
        public float InteriorZoom = 5.5f;
        public float CameraYaw = 45f;
        public float CameraPitch = 45f;

        public Room ActiveRoom { get; private set; }
        public float RevealProgress { get; private set; }

        private readonly Dictionary<Renderer, Surface> surfaces = new Dictionary<Renderer, Surface>();
        private Renderer[][] lowRenderers;
        private Vector3[] lowScales;
        private bool[] lowActive;
        private bool[] selectedWalls;
        private Renderer[] residentRenderers;
        private Room residentRoom;
        private bool[] lightEnabled;
        private bool sunEnabled;
        private float sunIntensity;
        private float ambientIntensity;
        private bool lightingChanged;
        private bool appliedNight;
        private float previousHour;
        private bool previousAdvance;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private Vector2 scroll;
        private bool ownsModal;
        private bool restoreCapture;
        private bool previousExperimental;
        private float previousSize;
        private float previousYaw;
        private float previousPitch;
        private bool previousOrthographic;
        private Vector3 previousOffset;
        private float centerBlend;
#endif

        private void OnEnable()
        {
            if (Rig == null)
            {
                Debug.LogError("InteriorRevealExperiment requires the exploration camera rig.", this);
                enabled = false;
                return;
            }

            ActiveRoom = Room.Exterior;
            residentRoom = Room.Exterior;
            RevealProgress = 0f;
            int wallCount = Walls?.Length ?? 0;
            lowRenderers = new Renderer[wallCount][];
            lowScales = new Vector3[wallCount];
            lowActive = new bool[wallCount];
            selectedWalls = new bool[wallCount];
            for (int i = 0; i < wallCount; i++)
            {
                Wall wall = Walls[i];
                if (wall == null) continue;
                Register(wall.Full);
                if (wall.Low == null) continue;
                lowScales[i] = wall.Low.localScale;
                lowActive[i] = wall.Low.gameObject.activeSelf;
                lowRenderers[i] = wall.Low.GetComponentsInChildren<Renderer>(true);
                Register(lowRenderers[i]);
                wall.Low.gameObject.SetActive(true);
            }

            Register(Roof);
            Register(RoomA);
            Register(RoomB);
            Register(CoverA);
            Register(CoverB);
            if (TestResident != null)
            {
                residentRenderers = TestResident.GetComponentsInChildren<Renderer>();
                Register(residentRenderers);
            }

            ambientIntensity = RenderSettings.ambientIntensity;
            if (Sun != null)
            {
                sunEnabled = Sun.enabled;
                sunIntensity = Sun.intensity;
            }

            lightEnabled = new bool[InteriorLights?.Length ?? 0];
            for (int i = 0; i < lightEnabled.Length; i++)
                lightEnabled[i] = InteriorLights[i] != null && InteriorLights[i].enabled;

            if (DayNight != null && DayNight.isActiveAndEnabled)
            {
                previousHour = DayNight.Hour;
                previousAdvance = DayNight.AdvancesAutomatically;
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            previousExperimental = Rig.Experimental;
            previousOrthographic = Rig.ExperimentalOrthographic;
            previousSize = Rig.ExperimentalSize;
            previousYaw = Rig.ExperimentalYaw;
            previousPitch = Rig.ExperimentalPitch;
            previousOffset = Rig.ExperimentalOffset;
            Rig.SetExperimental(true);
            Rig.ExperimentalSize = ExteriorZoom;
            centerBlend = 0f;
#endif
            ApplyVisuals(Vector3.zero);
        }

        private void OnDisable()
        {
            foreach (Surface surface in surfaces.Values)
                surface.Restore();
            surfaces.Clear();

            if (lowRenderers != null)
            {
                for (int i = 0; i < lowRenderers.Length; i++)
                {
                    Transform low = Walls[i]?.Low;
                    if (low == null) continue;
                    low.localScale = lowScales[i];
                    low.gameObject.SetActive(lowActive[i]);
                }
            }

            if (lightEnabled != null)
            {
                for (int i = 0; i < lightEnabled.Length; i++)
                    if (InteriorLights[i] != null) InteriorLights[i].enabled = lightEnabled[i];
            }

            if (lightingChanged)
            {
                if (DayNight != null && DayNight.isActiveAndEnabled)
                {
                    DayNight.SetHour(previousHour);
                    DayNight.AdvancesAutomatically = previousAdvance;
                }
                else
                {
                    RenderSettings.ambientIntensity = ambientIntensity;
                    if (Sun != null)
                    {
                        Sun.enabled = sunEnabled;
                        Sun.intensity = sunIntensity;
                    }
                }
                lightingChanged = false;
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            SetPanelModal(false);
            if (Rig != null && selectedWalls != null)
            {
                Rig.ExperimentalOrthographic = previousOrthographic;
                Rig.ExperimentalSize = previousSize;
                Rig.ExperimentalYaw = previousYaw;
                Rig.ExperimentalPitch = previousPitch;
                Rig.ExperimentalOffset = previousOffset;
                Rig.SetExperimental(previousExperimental);
            }
#endif
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.f4Key.wasPressedThisFrame ||
                                     PanelOpen && keyboard.escapeKey.wasPressedThisFrame))
                PanelOpen = !PanelOpen;
            if (PanelOpen != ownsModal && Session != null)
                SetPanelModal(PanelOpen);
#endif
            Transform target = Rig.Target;
            Vector3 feet = target != null ? transform.InverseTransformPoint(target.position) : Vector3.zero;
            if (target == null)
                ActiveRoom = Room.Exterior;
            else if (RespondToEntry)
                ActiveRoom = ResolveRoom(feet, ActiveRoom);

            bool reveal = !ForceClosed && ActiveRoom != Room.Exterior;
            float duration = Mathf.Max(0f, FadeDuration);
            float endpoint = reveal ? 1f : 0f;
            RevealProgress = Treatment != RevealTreatment.Hide && duration > 0f
                ? Mathf.MoveTowards(RevealProgress, endpoint, Time.deltaTime / duration)
                : endpoint;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            UpdateCamera(target, reveal);
#endif
            ApplyVisuals(feet);
            ApplyLighting();
        }

        private static Room ResolveRoom(Vector3 feet, Room previousRoom)
        {
            float x = Mathf.Abs(feet.x);
            float z = Mathf.Abs(feet.z);
            if (feet.y < -0.6f || feet.y > 2.5f || x > HalfWidth + Threshold || z > HalfDepth + Threshold)
                return Room.Exterior;
            if (x >= HalfWidth - Threshold || z >= HalfDepth - Threshold || x <= Threshold)
                return previousRoom;
            return feet.x < 0f ? Room.A : Room.B;
        }

        private void ApplyVisuals(Vector3 feet)
        {
            Camera camera = Rig.ViewCamera;
            Vector3 toCamera = camera == null ? Vector3.zero : camera.orthographic
                ? transform.InverseTransformDirection(-camera.transform.forward)
                : transform.InverseTransformPoint(camera.transform.position) - feet;
            toCamera.y = 0f;
            toCamera.Normalize();

            for (int i = 0; i < selectedWalls.Length; i++)
            {
                Wall wall = Walls[i];
                if (wall == null) continue;
                bool divider = i == 4;
                bool wasSelected = selectedWalls[i];
                selectedWalls[i] = AutomaticWalls
                    ? SelectWall(wall, divider, feet, toCamera, wasSelected)
                    : wall.Manual;
                bool affected = selectedWalls[i] && (!divider || HideDivider);
                bool useLow = affected && Treatment == RevealTreatment.Cut && RevealProgress > 0f
                    && wall.Low != null;
                if (wall.Low != null)
                {
                    Vector3 scale = lowScales[i];
                    scale.y = Mathf.Lerp(FullWallHeight, Mathf.Clamp(WallHeight, 0.2f, 0.8f), RevealProgress);
                    wall.Low.localScale = scale;
                    SetVisibility(lowRenderers[i], useLow, PreserveShadows ? ShadowCastingMode.Off : null, true);
                }

                ApplyTreatment(wall.Full, affected, RevealProgress);
            }

            float roofProgress = Treatment == RevealTreatment.Fade ? RevealProgress
                : !ForceClosed && ActiveRoom != Room.Exterior ? 1f : 0f;
            ApplyTreatment(Roof, HideRoof, roofProgress);
            bool conceal = PerRoom && HideAdjacent;
            bool hideA = conceal && (ForceClosed || ActiveRoom != Room.A);
            bool hideB = conceal && (ForceClosed || ActiveRoom != Room.B);
            SetVisibility(RoomA, !hideA);
            SetVisibility(RoomB, !hideB);
            if (TestResident != null)
            {
                Vector3 residentFeet = transform.InverseTransformPoint(TestResident.transform.position);
                residentRoom = ResolveRoom(residentFeet, residentRoom);
                SetVisibility(residentRenderers, residentRoom == Room.Exterior
                    || (residentRoom == Room.A && !hideA) || (residentRoom == Room.B && !hideB));
            }
            bool showCovers = RevealProgress > 0f;
            SetVisibility(CoverA, hideA && showCovers, ShadowCastingMode.Off, true);
            SetVisibility(CoverB, hideB && showCovers, ShadowCastingMode.Off, true);
            if (lightEnabled.Length == 2)
            {
                if (InteriorLights[0] != null) InteriorLights[0].enabled = lightEnabled[0] && !hideA;
                if (InteriorLights[1] != null) InteriorLights[1].enabled = lightEnabled[1] && !hideB;
            }
        }

        private static bool SelectWall(Wall wall, bool divider, Vector3 feet, Vector3 toCamera, bool previous)
        {
            float threshold = previous ? 0.06f : 0.14f;
            if (!divider)
            {
                Vector3 normal = wall.Normal.normalized;
                float edge = Mathf.Abs(normal.x) * HalfWidth + Mathf.Abs(normal.z) * HalfDepth;
                return Vector3.Dot(normal, toCamera) > threshold && Vector3.Dot(normal, feet) < edge + Threshold;
            }

            if (Mathf.Abs(toCamera.x) <= threshold || feet.x * toCamera.x >= 0f)
                return false;
            float distance = -feet.x / toCamera.x;
            return Mathf.Abs(feet.z + toCamera.z * distance) <= HalfDepth + (previous ? Threshold : 0f);
        }

        private void ApplyTreatment(Renderer[] renderers, bool affected, float progress)
        {
            if (renderers == null) return;
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null) continue;
                Surface surface = surfaces[renderer];
                if (!affected || progress <= 0f)
                    surface.Show(true);
                else if (Treatment == RevealTreatment.Fade)
                    surface.Fade(Mathf.Lerp(1f, Mathf.Clamp01(FadeOpacity), progress), PreserveShadows);
                else
                    surface.Show(PreserveShadows, ShadowCastingMode.ShadowsOnly);
            }
        }

        private void Register(Renderer renderer)
        {
            if (renderer != null && !surfaces.ContainsKey(renderer))
                surfaces.Add(renderer, new Surface(renderer));
        }

        private void Register(Renderer[] renderers)
        {
            if (renderers == null) return;
            foreach (Renderer renderer in renderers) Register(renderer);
        }

        private void SetVisibility(Renderer renderer, bool visible, ShadowCastingMode? shadow = null,
            bool forceVisible = false)
        {
            if (renderer != null) surfaces[renderer].Show(visible, shadow, forceVisible);
        }

        private void SetVisibility(Renderer[] renderers, bool visible, ShadowCastingMode? shadow = null,
            bool forceVisible = false)
        {
            if (renderers == null) return;
            foreach (Renderer renderer in renderers) SetVisibility(renderer, visible, shadow, forceVisible);
        }

        private void ApplyLighting()
        {
            if (!lightingChanged || appliedNight != Night)
            {
                if (DayNight != null && DayNight.isActiveAndEnabled)
                {
                    DayNight.AdvancesAutomatically = false;
                    DayNight.SetHour(Night ? 0f : 12f);
                }
                else
                {
                    if (Sun != null)
                        Sun.intensity = Night ? sunIntensity * 0.08f : sunIntensity;
                    RenderSettings.ambientIntensity = Night ? ambientIntensity * 0.4f : ambientIntensity;
                }
                lightingChanged = true;
                appliedNight = Night;
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void UpdateCamera(Transform target, bool reveal)
        {
            if (!Rig.Experimental) return;
            Rig.ExperimentalOrthographic = true;
            Rig.ExperimentalYaw = CameraYaw;
            Rig.ExperimentalPitch = CameraPitch;
            float blend = 1f - Mathf.Exp(-CameraBlendSpeed * Time.deltaTime);
            Rig.ExperimentalSize = Mathf.Lerp(Rig.ExperimentalSize,
                reveal && ZoomInside ? InteriorZoom : ExteriorZoom, blend);
            centerBlend = Mathf.Lerp(centerBlend, reveal && CenterOnHouse ? 1f : 0f, blend);
            if (target == null)
            {
                Rig.ExperimentalOffset = previousOffset;
                return;
            }

            Vector3 houseCenter = transform.TransformPoint(Vector3.zero);
            Rig.ExperimentalOffset = previousOffset + (houseCenter - target.position) * centerBlend;
        }

        private void SetPanelModal(bool open)
        {
            if (Session == null || ownsModal == open) return;
            if (open)
            {
                if (!Session.IsInitialized) return;
                if (Session.IsModalOpen)
                {
                    PanelOpen = false;
                    return;
                }
                restoreCapture = Session.IsCaptured;
            }
            ownsModal = open;
            Session.SetModalOpen(open, restoreCapture);
        }

        private void OnGUI()
        {
            if (!PanelOpen) return;

            float width = Mathf.Min(380f, Screen.width - 24f);
            GUILayout.BeginArea(new Rect(12f, 12f, width, Screen.height - 24f), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label($"Revelação de interiores · {RoomName(ActiveRoom)}");
            if (GUILayout.Button("Fechar painel · F4")) PanelOpen = false;
            Treatment = (RevealTreatment)GUILayout.Toolbar((int)Treatment,
                new[] { "Corte completo", "Mureta", "Fade" });
            PerRoom = GUILayout.Toggle(PerRoom, "Revelar por cômodo");
            HideAdjacent = GUILayout.Toggle(HideAdjacent, "Encobrir cômodo adjacente");
            RespondToEntry = GUILayout.Toggle(RespondToEntry, "Responder à passagem do jogador");
            if (!RespondToEntry)
                ActiveRoom = (Room)GUILayout.Toolbar((int)ActiveRoom, new[] { "Exterior", "Sala", "Quarto" });
            ForceClosed = GUILayout.Toggle(ForceClosed, "Forçar casa fechada");
            AutomaticWalls = GUILayout.Toggle(AutomaticWalls, "Selecionar paredes pela câmera");
            if (!AutomaticWalls && Walls != null)
            {
                foreach (Wall wall in Walls)
                {
                    if (wall == null) continue;
                    wall.Manual = GUILayout.Toggle(wall.Manual, WallName(wall));
                }
            }

            HideRoof = GUILayout.Toggle(HideRoof, "Ocultar telhado");
            HideDivider = GUILayout.Toggle(HideDivider, "Ocultar divisória selecionada");
            GUILayout.Label("Altura de mureta");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("20 cm")) WallHeight = 0.2f;
            if (GUILayout.Button("50 cm")) WallHeight = 0.5f;
            if (GUILayout.Button("80 cm")) WallHeight = 0.8f;
            GUILayout.EndHorizontal();
            WallHeight = Slider("Altura (m)", WallHeight, 0.2f, 0.8f);
            FadeDuration = Slider("Duração da transição (s)", FadeDuration, 0f, 2f);
            FadeOpacity = Slider("Opacidade após o fade", FadeOpacity, 0f, 1f);
            PreserveShadows = GUILayout.Toggle(PreserveShadows, "Preservar sombras da estrutura");
            Night = GUILayout.Toggle(Night, "Noite");
            ZoomInside = GUILayout.Toggle(ZoomInside, "Aproximar dentro da casa");
            CenterOnHouse = GUILayout.Toggle(CenterOnHouse, "Centralizar na casa");
            ExteriorZoom = Slider("Tamanho ortográfico exterior", ExteriorZoom, 3f, 12f);
            InteriorZoom = Slider("Tamanho ortográfico interior", InteriorZoom, 3f, 12f);
            CameraYaw = Slider("Rotação da câmera (°)", CameraYaw, -180f, 180f);
            CameraPitch = Slider("Inclinação da câmera (°)", CameraPitch, 20f, 70f);
            if (GUILayout.Button("Restaurar câmera B"))
            {
                ExteriorZoom = 8f;
                CameraYaw = CameraPitch = 45f;
                ZoomInside = CenterOnHouse = false;
            }
            if (TestResident != null && ResidentDestinations?.Length == 3)
            {
                GUILayout.Label("Percurso de Artur");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Pátio")) TestResident.TryMoveTo(ResidentDestinations[0]);
                if (GUILayout.Button("Sala")) TestResident.TryMoveTo(ResidentDestinations[1]);
                if (GUILayout.Button("Quarto")) TestResident.TryMoveTo(ResidentDestinations[2]);
                GUILayout.EndHorizontal();
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private string WallName(Wall wall)
        {
            if (Walls.Length > 4 && wall == Walls[4]) return "Divisória";
            Vector3 normal = wall.Normal;
            if (Mathf.Abs(normal.x) > Mathf.Abs(normal.z))
                return normal.x < 0f ? "Parede oeste" : "Parede leste";
            return normal.z < 0f ? "Parede da entrada" : "Parede dos fundos";
        }

        private static string RoomName(Room room)
        {
            if (room == Room.A) return "Cômodo A";
            if (room == Room.B) return "Cômodo B";
            return "Exterior";
        }

        private static float Slider(string label, float value, float min, float max)
        {
            GUILayout.Label($"{label} · {value:0.00}");
            return GUILayout.HorizontalSlider(value, min, max);
        }
#endif

        private sealed class Surface
        {
            private static readonly int ColorId = Shader.PropertyToID("_Color");
            private readonly Renderer renderer;
            private readonly Material[] original;
            private readonly bool originalEnabled;
            private readonly ShadowCastingMode originalShadow;
            private Material[] fadeMaterials;
            private Color[] colors;
            private GameObject shadowProxy;
            private bool fading;
            private float opacity = -1f;

            public Surface(Renderer renderer)
            {
                this.renderer = renderer;
                original = renderer.sharedMaterials;
                originalEnabled = renderer.enabled;
                originalShadow = renderer.shadowCastingMode;
            }

            public void Show(bool visible, ShadowCastingMode? shadow = null, bool forceVisible = false)
            {
                if (fading)
                {
                    renderer.sharedMaterials = original;
                    fading = false;
                }
                if (shadowProxy != null && shadowProxy.activeSelf) shadowProxy.SetActive(false);
                renderer.shadowCastingMode = shadow ?? originalShadow;
                renderer.enabled = visible && (originalEnabled || forceVisible);
            }

            public void Fade(float value, bool preserveShadow)
            {
                if (!originalEnabled) return;
                if (value >= 1f)
                {
                    Show(true);
                    return;
                }

                if (fadeMaterials == null) PrepareFade();
                if (!fading)
                {
                    renderer.sharedMaterials = fadeMaterials;
                    fading = true;
                }
                if (!Mathf.Approximately(opacity, value))
                {
                    opacity = value;
                    for (int i = 0; i < fadeMaterials.Length; i++)
                    {
                        if (fadeMaterials[i] == null) continue;
                        Color color = colors[i];
                        color.a *= value;
                        fadeMaterials[i].SetColor(ColorId, color);
                    }
                }

                if (preserveShadow && originalShadow != ShadowCastingMode.Off && shadowProxy == null)
                    PrepareShadowProxy();
                if (shadowProxy != null && shadowProxy.activeSelf != preserveShadow)
                    shadowProxy.SetActive(preserveShadow);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.enabled = value > 0f;
            }

            public void Restore()
            {
                if (renderer != null) Show(originalEnabled, originalShadow);
                if (shadowProxy != null) UnityEngine.Object.Destroy(shadowProxy);
                if (fadeMaterials == null) return;
                foreach (Material material in fadeMaterials)
                    if (material != null) UnityEngine.Object.Destroy(material);
            }

            private void PrepareFade()
            {
                Shader standard = Shader.Find("Standard");
                fadeMaterials = new Material[original.Length];
                colors = new Color[original.Length];
                for (int i = 0; i < original.Length; i++)
                {
                    Material source = original[i];
                    if (source == null) continue;
                    Color color = source.HasProperty(ColorId) ? source.GetColor(ColorId) : Color.white;
                    var material = new Material(source);
                    if (standard != null && material.shader != standard) material.shader = standard;
                    material.SetOverrideTag("RenderType", "Transparent");
                    material.SetFloat("_Mode", 2f);
                    material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                    material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    material.SetInt("_ZWrite", 0);
                    material.DisableKeyword("_ALPHATEST_ON");
                    material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    material.EnableKeyword("_ALPHABLEND_ON");
                    material.renderQueue = (int)RenderQueue.Transparent;
                    fadeMaterials[i] = material;
                    colors[i] = color;
                }
            }

            private void PrepareShadowProxy()
            {
                if (!renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) return;
                shadowProxy = new GameObject("Sombra da estrutura");
                shadowProxy.layer = renderer.gameObject.layer;
                shadowProxy.transform.SetParent(renderer.transform, false);
                shadowProxy.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                MeshRenderer shadowRenderer = shadowProxy.AddComponent<MeshRenderer>();
                shadowRenderer.sharedMaterials = original;
                shadowRenderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                shadowRenderer.receiveShadows = false;
            }
        }
    }
}
