using Freyja.Environment;
using Freyja.Prototype;
using Freyja.Prototype.Cinematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Freyja.Diagnostics
{
    [DisallowMultipleComponent]
    public sealed class GameplayDebugPanel : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField] private CoastalDayNight clock;
        [SerializeField] private CaisSessionController session;
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private Shader colliderShader;
        [SerializeField] private GameObject view;
        [SerializeField] private Text timeLabel;
        [SerializeField] private Slider timeSlider;
        [SerializeField] private Button noonButton;
        [SerializeField] private Button midnightButton;
        [SerializeField] private Button autoButton;
        [SerializeField] private Text autoLabel;
        [SerializeField] private Button colliderButton;
        [SerializeField] private Text colliderLabel;
        [SerializeField] private Button closeButton;

        private PhysicsDebugOverlay physicsOverlay;
        private bool panelOpen;
        private bool restoreCapture;
        private bool showColliders;
        private Vector2 cameraScroll;
        private DayTransitionSequence dayTransition;
        private OpeningSequence opening;
        private CinematicDirector cinematics;

        private void OnEnable()
        {
            if (clock == null || session == null || gameplayCamera == null || colliderShader == null
                || view == null || timeLabel == null || timeSlider == null || noonButton == null
                || midnightButton == null || autoButton == null || autoLabel == null
                || colliderButton == null || colliderLabel == null || closeButton == null)
            {
                Debug.LogError("GameplayDebugPanel is missing scene or UI references.", this);
                enabled = false;
                return;
            }

            physicsOverlay = new PhysicsDebugOverlay(colliderShader);
            dayTransition = FindFirstObjectByType<DayTransitionSequence>();
            opening = FindFirstObjectByType<OpeningSequence>();
            cinematics = FindFirstObjectByType<CinematicDirector>();
            timeSlider.onValueChanged.AddListener(HoldAt);
            noonButton.onClick.AddListener(SelectNoon);
            midnightButton.onClick.AddListener(SelectMidnight);
            autoButton.onClick.AddListener(ToggleClock);
            colliderButton.onClick.AddListener(ToggleColliders);
            closeButton.onClick.AddListener(Close);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.f3Key.wasPressedThisFrame || panelOpen && keyboard.escapeKey.wasPressedThisFrame))
                SetPanelOpen(!panelOpen);

            if (panelOpen)
                RefreshView();
        }

        private void SetPanelOpen(bool open)
        {
            if (open == panelOpen)
                return;

            if (open)
            {
                if (!session.IsInitialized || session.IsModalOpen)
                    return;
                restoreCapture = session.IsCaptured;
            }

            panelOpen = open;
            view.SetActive(open);
            session.SetModalOpen(open, restoreCapture);
        }

        private void SetColliderVisibility(bool visible)
        {
            if (visible == showColliders)
                return;

            showColliders = visible;
            if (visible)
                Camera.onPostRender += DrawColliders;
            else
                Camera.onPostRender -= DrawColliders;
        }

        private void DrawColliders(Camera camera)
        {
            if (camera == gameplayCamera)
                physicsOverlay.Draw(camera);
        }

        private void OnDisable()
        {
            SetColliderVisibility(false);
            SetPanelOpen(false);
            if (physicsOverlay == null)
                return;

            timeSlider.onValueChanged.RemoveListener(HoldAt);
            noonButton.onClick.RemoveListener(SelectNoon);
            midnightButton.onClick.RemoveListener(SelectMidnight);
            autoButton.onClick.RemoveListener(ToggleClock);
            colliderButton.onClick.RemoveListener(ToggleColliders);
            closeButton.onClick.RemoveListener(Close);
            physicsOverlay.Dispose();
            physicsOverlay = null;
        }

        private void RefreshView()
        {
            int minutes = Mathf.FloorToInt(clock.Hour * 60f);
            timeLabel.text = $"Hora da ilha   {minutes / 60:00}:{minutes % 60:00}";
            timeSlider.SetValueWithoutNotify(clock.Hour);
            autoLabel.text = clock.AdvancesAutomatically ? "Ciclo automático ligado" : "Ciclo automático pausado";
            colliderLabel.text = showColliders ? "Ocultar colisores" : "Mostrar colisores";
        }

        private void OnGUI()
        {
            if (!panelOpen || session.CameraRig == null) return;
            CaisCameraRig rig = session.CameraRig;
            float width = Mathf.Min(360f, Screen.width * 0.45f);
            var area = new Rect(12f, 12f, width, Screen.height - 24f);
            Color previous = GUI.color;
            GUI.color = new Color(0.06f, 0.08f, 0.11f, 0.92f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
            GUILayout.BeginArea(area, GUI.skin.box);
            cameraScroll = GUILayout.BeginScrollView(cameraScroll);
            if (dayTransition != null)
            {
                GUILayout.Label("Virada do dia");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Sem morte")) PlayTransition(false, false);
                if (GUILayout.Button("Com morte")) PlayTransition(true, false);
                if (GUILayout.Button("Possessão")) PlayTransition(false, true);
                GUILayout.EndHorizontal();
            }
            if (opening != null && GUILayout.Button("Abertura: tempestade e chegada"))
            {
                Close();
                opening.Play();
            }
            GUILayout.Label("Possuído do Dia 1: " + Campaign.Possessed(1));
            GUILayout.BeginHorizontal();
            foreach (string suspect in Campaign.Suspects)
                if (GUILayout.Button(suspect.Split(' ')[0])) Campaign.Cast(suspect);
            GUILayout.EndHorizontal();
            GUILayout.Label("Jogar os três dias sozinho (recomeça a ilha)");
            GUILayout.BeginHorizontal();
            foreach (string suspect in Campaign.Suspects)
                if (GUILayout.Button(suspect.Split(' ')[0])) Rehearse(suspect, true);
            if (GUILayout.Button("Sem curar")) Rehearse(null, false);
            GUILayout.EndHorizontal();
            if (cinematics != null && cinematics.Crabs != null && !cinematics.Crabs.Called &&
                GUILayout.Button("Tomás na praia: caranguejos (243)"))
                cinematics.MarkPlayed(cinematics.Crabs.Settings.After);
            if (cinematics != null && cinematics.Missions != null && cinematics.Missions.isActiveAndEnabled)
                foreach (var mission in cinematics.Missions.Missions)
                    foreach ((string name, System.Action go) in mission.Rehearsals)
                        if (GUILayout.Button(name)) go();
            if (cinematics != null && cinematics.Voice != null && cinematics.Party != null)
            {
                GUILayout.Label("Lara e Breno (fecha o painel)");
                foreach ((string name, System.Action go) in cinematics.Voice.Rehearsals)
                    if (GUILayout.Button(name))
                    {
                        // Com o painel aberto eles ficam calados.
                        Close();
                        go();
                    }
            }
            GUILayout.Label("Câmera experimental");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Original")) rig.SetExperimental(false);
            if (GUILayout.Button("A")) rig.ApplyExperimentalPreset(0);
            if (GUILayout.Button("B")) rig.ApplyExperimentalPreset(1);
            if (GUILayout.Button("C")) rig.ApplyExperimentalPreset(2);
            GUILayout.EndHorizontal();
            GUILayout.Label(rig.Experimental ? "Experimental ativa" : "Original ativa");
            rig.PlayerRotation = GUILayout.Toggle(rig.PlayerRotation, "Giro do jogador (depuração)");
            GUILayout.Label("Giro horizontal");
            bool free = GUILayout.Toolbar(rig.FreeRotation ? 1 : 0, RotationModes) == 1;
            if (rig.FreeRotation && !free)
                rig.ExperimentalYaw = Mathf.Repeat(45f + 90f * Mathf.Round((rig.ExperimentalYaw - 45f) / 90f), 360f);
            rig.FreeRotation = free;
            GUILayout.Label(rig.FreeRotation
                ? "Segure Z/X, mova o analógico direito ou arraste com o botão central."
                : "Use Z/X ou mova o analógico direito e volte ao centro entre giros.");
            GUILayout.Label("Dois cliques no botão central restauram a orientação.");
            rig.ExperimentalOrthographic = GUILayout.Toggle(rig.ExperimentalOrthographic, "Projeção ortográfica (desmarque para perspectiva)");
            rig.ExperimentalPitch = CameraSlider("Inclinação", rig.ExperimentalPitch, 0f, 85f);
            rig.ExperimentalYaw = CameraSlider("Rotação horizontal", rig.ExperimentalYaw, 0f, 360f);
            rig.ExperimentalSize = CameraSlider("Tamanho ortográfico", rig.ExperimentalSize, 1f, 25f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("5")) rig.ExperimentalSize = 5f;
            if (GUILayout.Button("8")) rig.ExperimentalSize = 8f;
            if (GUILayout.Button("12")) rig.ExperimentalSize = 12f;
            GUILayout.EndHorizontal();
            rig.ExperimentalFov = CameraSlider("FOV", rig.ExperimentalFov, 10f, 60f);
            rig.ExperimentalDistance = CameraSlider("Distância", rig.ExperimentalDistance, 1f, 60f);
            Vector3 offset = rig.ExperimentalOffset;
            offset.x = CameraSlider("Offset X", offset.x, -10f, 10f);
            offset.y = CameraSlider("Offset Y", offset.y, -10f, 10f);
            offset.z = CameraSlider("Offset Z", offset.z, -10f, 10f);
            rig.ExperimentalOffset = offset;
            rig.ExperimentalSmoothing = CameraSlider("Suavização (0 = imediata)", rig.ExperimentalSmoothing, 0f, 20f);
            GUI.enabled = rig.Experimental;
            if (GUILayout.Button("Copiar valores experimentais"))
            {
                var c = System.Globalization.CultureInfo.InvariantCulture;
                GUIUtility.systemCopyBuffer = string.Format(c,
                    "Câmera={0}; projeção={1}; inclinação={2:F2}; rotação={3:F2}; tamanho={4:F2}; FOV={5:F2}; distância={6:F2}; offset=({7:F2}, {8:F2}, {9:F2}); suavização={10:F2}",
                    "experimental", rig.ExperimentalOrthographic ? "ortográfica" : "perspectiva",
                    rig.ExperimentalPitch, rig.ExperimentalYaw, rig.ExperimentalSize, rig.ExperimentalFov, rig.ExperimentalDistance,
                    offset.x, offset.y, offset.z, rig.ExperimentalSmoothing);
            }
            GUI.enabled = true;
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private static readonly string[] RotationModes = { "Passos de 90°", "Giro livre" };

        private static float CameraSlider(string label, float value, float min, float max)
        {
            GUILayout.Label($"{label}: {value:F2}");
            return GUILayout.HorizontalSlider(value, min, max);
        }

        private void Rehearse(string suspect, bool cures)
        {
            Close();
            CampaignRehearsal.Begin(suspect, cures, true);
        }

        private void PlayTransition(bool death, bool possessed)
        {
            Close();
            dayTransition.Play(death ? dayTransition.RandomVictim() : null, possessed);
        }

        private void Close() => SetPanelOpen(false);
        private void SelectNoon() => HoldAt(12f);
        private void SelectMidnight() => HoldAt(0f);
        private void ToggleClock() => clock.AdvancesAutomatically = !clock.AdvancesAutomatically;
        private void ToggleColliders() => SetColliderVisibility(!showColliders);

        private void HoldAt(float hour)
        {
            clock.AdvancesAutomatically = false;
            clock.SetHour(hour);
        }
#endif
    }
}
