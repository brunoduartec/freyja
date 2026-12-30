using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Freyja.Prototype
{
    [DefaultExecutionOrder(-100)]
    [UnityEngine.Scripting.APIUpdating.MovedFrom("IlhaMisterio.Prototype")]
    public sealed class CaisSessionController : MonoBehaviour
    {
        private const float RotationStep = 90f;
        private const float RotationSpeed = 120f;
        private const float MouseDegreesPerPixel = 0.25f;
        private const float StickNeutral = 0.25f;
        private const float StickEngage = 0.6f;
        private const float DoubleClickSeconds = 0.3f;
        private const float DragThresholdPixels = 5f;

        [SerializeField] private CaisPlayerController player;
        [SerializeField] private CaisCameraRig cameraRig;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private InputActionReference lookAction;
        [SerializeField] private InputActionReference releaseAction;
        [SerializeField] private InputActionReference resumeAction;
        [SerializeField] private InputActionReference sprintAction;
        [SerializeField] private InputActionReference jumpAction;
        [SerializeField] private LayerMask solidMask;
        [SerializeField] private Text controlsText;
        [SerializeField] private GameObject controlsPanel;
        [SerializeField] private Freyja.Environment.CoastalDayNight worldClock;
        [SerializeField] private float fallHeight = -0.5f;
        [SerializeField] private Bounds recoveryBounds = new Bounds(new Vector3(0, 4, -3), new Vector3(28, 20, 30));

        private InputAction move, look, release, resume, sprint, jump;
        private bool focused, captured, initialized, suppressFirstSample;
        private bool modalOpen;
        private bool stickReady, middlePressed, middleDragging;
        private Vector2 middleDisplacement;
        private float lastMiddleClick = float.NegativeInfinity;
        private int modalClosedFrame = -1;
        private bool instructionsForGamepad;
        private Vector3 safePosition;
        private Quaternion safeRotation;
        public CaisCameraRig CameraRig => cameraRig;
        internal Vector2 OpeningMove => move?.ReadValue<Vector2>() ?? Vector2.zero;
        public bool IsCaptured => captured;
        public bool IsModalOpen => modalOpen;
        public bool HasFocus => focused;
        public bool IsInitialized => initialized;
        /// <summary>O roteiro automático joga: sem janela em foco nem cursor preso, o controle continua com ele.</summary>
        internal static bool Unattended { get; set; }
        public int RecoveryCount { get; private set; }

        private void OnEnable()
        {
            focused = Application.isFocused;
            captured = initialized = modalOpen = false;
            RecoveryCount = 0;
            if (player != null) player.ControlEnabled = false;
            if (cameraRig != null) cameraRig.ControlEnabled = false;
            if (moveAction == null || lookAction == null || releaseAction == null || resumeAction == null)
                return;
            move = moveAction.action.Clone();
            look = lookAction.action.Clone();
            release = releaseAction.action.Clone();
            resume = resumeAction.action.Clone();
            sprint = sprintAction != null ? sprintAction.action?.Clone() : null;
            jump = jumpAction != null ? jumpAction.action?.Clone() : null;
            move.Enable(); look.Enable(); release.Enable(); resume.Enable();
            sprint?.Enable();
            jump?.Enable();
        }

        private void Start()
        {
            if (player == null || cameraRig == null || spawnPoint == null || move == null)
            {
                Fail("Referencias obrigatorias do prototipo ausentes.");
                return;
            }
            player.CameraTransform = cameraRig.transform;
            cameraRig.Target = player.transform;
            if (!Physics.Raycast(spawnPoint.position + Vector3.up * 0.5f, Vector3.down,
                out RaycastHit ground, 2f, solidMask, QueryTriggerInteraction.Ignore))
            {
                Fail("SpawnPoint sem piso solido.");
                return;
            }
            safePosition = ground.point + Vector3.up * 0.035f;
            safeRotation = spawnPoint.rotation;
            var body = player.Body;
            if (body == null || !recoveryBounds.Contains(safePosition))
            {
                Fail("SpawnPoint ou capsula invalidos.");
                return;
            }
            float radius = Mathf.Max(0.01f, body.radius - body.skinWidth);
            Vector3 lower = safePosition + Vector3.up * (body.radius + 0.05f);
            Vector3 upper = safePosition + Vector3.up * (body.height - body.radius);
            if (Physics.CheckCapsule(lower, upper, radius, solidMask, QueryTriggerInteraction.Ignore))
            {
                Fail("SpawnPoint obstruido.");
                return;
            }
            initialized = true;
            player.ResetTo(safePosition, safeRotation);
            cameraRig.ResetView(safeRotation.eulerAngles.y);
            ReleaseControl();
        }

        private void Update()
        {
            if (!initialized || modalOpen) return;
            if (!focused && !Unattended)
            {
                ReleaseControl();
                return;
            }
            // No controle, B só volta de telas; soltar o personagem deixaria o jogador sem ter como retomar.
            if (captured && ((Time.frameCount != modalClosedFrame && !IslandInput.GamepadActive && release.WasPressedThisFrame()) ||
                Cursor.lockState != CursorLockMode.Locked && !Unattended))
            {
                ReleaseControl();
                return;
            }
            if (!captured)
            {
                if (IslandInput.GamepadActive != instructionsForGamepad) ShowInstructions();
                if (!resume.WasPressedThisFrame() && !(IslandInput.GamepadActive && IslandInput.Confirm)) return;
                IslandInput.Use();
                CaptureControl();
                return;
            }
            if (suppressFirstSample)
            {
                suppressFirstSample = false;
                player.SetMoveInput(Vector2.zero);
                cameraRig.SetLookInput(Vector2.zero);
                return;
            }
            player.SetMoveInput(move.ReadValue<Vector2>());
            player.SetTraversalInput(sprint?.IsPressed() == true, jump?.WasPressedThisFrame() == true);
            cameraRig.SetLookInput(look.ReadValue<Vector2>());
            UpdateRotationInput();
        }

        private void UpdateRotationInput()
        {
            if (!cameraRig.PlayerRotation || !cameraRig.CanRotateView)
            {
                ClearRotationInput();
                return;
            }

            bool free = cameraRig.FreeRotation;
            if (UpdateMiddleButton(free)) return;

            Keyboard keyboard = Keyboard.current;
            float stick = Gamepad.current?.rightStick.x.ReadValue() ?? 0f;
            float magnitude = Mathf.Abs(stick);
            if (magnitude <= StickNeutral) stickReady = true;
            if (free)
            {
                int keys = keyboard == null ? 0
                    : (keyboard.xKey.isPressed ? 1 : 0) - (keyboard.zKey.isPressed ? 1 : 0);
                float analog = Mathf.Sign(stick) * Mathf.InverseLerp(StickNeutral, 1f, magnitude);
                float direction = keys != 0 ? keys : analog;
                if (direction != 0f) cameraRig.RotateView(direction * RotationSpeed * Time.deltaTime);
                if (magnitude > StickNeutral) stickReady = false;
                return;
            }

            int steps = keyboard == null ? 0
                : (keyboard.xKey.wasPressedThisFrame ? 1 : 0) - (keyboard.zKey.wasPressedThisFrame ? 1 : 0);
            if (stickReady && magnitude >= StickEngage)
            {
                stickReady = false;
                if (steps == 0) steps = stick > 0f ? 1 : -1;
            }
            if (steps != 0) cameraRig.RotateView(steps * RotationStep);
        }

        private bool UpdateMiddleButton(bool free)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return false;
            if (mouse.middleButton.wasPressedThisFrame)
            {
                middlePressed = true;
                middleDragging = false;
                middleDisplacement = Vector2.zero;
            }
            if (!middlePressed) return false;

            Vector2 delta = mouse.delta.ReadValue();
            middleDisplacement += delta;
            if (middleDisplacement.sqrMagnitude >= DragThresholdPixels * DragThresholdPixels)
                middleDragging = true;
            if (mouse.middleButton.wasReleasedThisFrame)
            {
                middlePressed = false;
                if (middleDragging)
                {
                    lastMiddleClick = float.NegativeInfinity;
                }
                else
                {
                    float now = Time.unscaledTime;
                    if (now - lastMiddleClick <= DoubleClickSeconds)
                    {
                        lastMiddleClick = float.NegativeInfinity;
                        cameraRig.ResetRotation();
                        return true;
                    }
                    lastMiddleClick = now;
                }
            }
            if (!free || !middleDragging) return false;
            if (delta.x != 0f) cameraRig.RotateView(delta.x * MouseDegreesPerPixel);
            return true;
        }

        private void ClearRotationInput()
        {
            stickReady = middlePressed = middleDragging = false;
            lastMiddleClick = float.NegativeInfinity;
        }

        /// <summary>Volumes fora da área de recuperação onde o jogador pode estar (spec 183: túnel da mina).</summary>
        public static readonly System.Collections.Generic.List<Bounds> SafeVolumes = new System.Collections.Generic.List<Bounds>();

        private static bool InSafeVolume(Vector3 position)
        {
            foreach (var volume in SafeVolumes)
                if (volume.Contains(position)) return true;
            return false;
        }

        private void LateUpdate()
        {
            if (initialized && (player.transform.position.y < fallHeight || !recoveryBounds.Contains(player.transform.position))
                && !InSafeVolume(player.transform.position))
                Recover();
        }

        public void CaptureControl()
        {
            if (!initialized || !focused && !Unattended || modalOpen) return;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            captured = true;
            suppressFirstSample = true;
            player.ControlEnabled = cameraRig.ControlEnabled = true;
            ShowInstructions();
        }

        public void SetModalOpen(bool open, bool recaptureOnClose = true)
        {
            if (modalOpen == open) return;
            modalOpen = open;
            if (worldClock != null) worldClock.IsPaused = open;
            if (open) ReleaseControl();
            else if (recaptureOnClose)
            {
                modalClosedFrame = Time.frameCount;
                CaptureControl();
            }
        }

        public void ReleaseControl()
        {
            captured = false;
            suppressFirstSample = true;
            ClearRotationInput();
            if (player != null)
            {
                player.ControlEnabled = false;
                player.SetMoveInput(Vector2.zero);
                player.SetTraversalInput(false, false);
            }
            if (cameraRig != null) { cameraRig.ControlEnabled = false; cameraRig.SetLookInput(Vector2.zero); }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ShowInstructions();
        }

        /// <summary>
        /// Leva a sessao para outro ponto de chegada (ex.: ilha v3 de teste): troca o ponto seguro e a area de
        /// recuperacao e reposiciona jogador e camera. Sem chamada, a sessao segue igual na ilha atual.
        /// </summary>
        public bool Relocate(Vector3 groundPoint, Quaternion rotation, Bounds area)
        {
            if (!initialized || !area.Contains(groundPoint)) return false;
            safePosition = groundPoint + Vector3.up * 0.035f;
            safeRotation = rotation;
            recoveryBounds = area;
            player.ResetTo(safePosition, safeRotation);
            cameraRig.ResetView(safeRotation.eulerAngles.y);
            return true;
        }

        public void Recover()
        {
            if (!initialized) return;
            bool resumeControl = captured && focused && Cursor.lockState == CursorLockMode.Locked;
            player.ResetTo(safePosition, safeRotation);
            cameraRig.ResetView(safeRotation.eulerAngles.y);
            RecoveryCount++;
            suppressFirstSample = true;
            if (!resumeControl) ReleaseControl();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            focused = hasFocus;
            if (!hasFocus && !Unattended) ReleaseControl();
        }

        private void Fail(string message)
        {
            initialized = false;
            if (worldClock != null) worldClock.IsPaused = false;
            ReleaseControl();
            if (controlsPanel != null) controlsPanel.SetActive(true);
            if (controlsText != null) controlsText.text = "Cena indisponivel: " + message;
            Debug.LogError(message, this);
        }

        private void ShowInstructions()
        {
            if (controlsText == null) return;
            instructionsForGamepad = IslandInput.GamepadActive;
            bool showInstructions = !modalOpen && !captured;
            if (controlsPanel != null) controlsPanel.SetActive(showInstructions);
            if (IslandUiArt.Serif != null) controlsText.font = IslandUiArt.Serif;
            string confirm = IslandInput.Name(IslandInput.Button.Confirm);
            controlsText.text = !showInstructions ? string.Empty : instructionsForGamepad
                ? $"Aperte {confirm} para continuar\nAnalógico  caminhar   |   Gatilho direito  correr"
                : "Clique para continuar\nWASD  caminhar   |   Shift  correr   |   Espaço  pular   |   Esc  pausa";
        }

        private void OnDisable()
        {
            initialized = false;
            if (worldClock != null) worldClock.IsPaused = false;
            ReleaseControl();
            move?.Dispose(); look?.Dispose(); release?.Dispose(); resume?.Dispose();
            sprint?.Dispose();
            jump?.Dispose();
            move = look = release = resume = null;
            sprint = jump = null;
        }
    }
}
