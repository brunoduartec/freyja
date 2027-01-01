using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Prototype
{
    [DisallowMultipleComponent]
    [UnityEngine.Scripting.APIUpdating.MovedFrom("IlhaMisterio.Prototype")]
    public sealed class CaisCameraRig : MonoBehaviour
    {
        private const float DefaultDistance = 4f;
        private const float DefaultPivotHeight = 1.35f;
        private const float DefaultPitch = 18f;
        private const float DefaultYaw = 180f;
        private const float MinimumFramingDistance = 1.35f;
        private const float StairFollowSpeed = 9f;

        [SerializeField] private Transform target;
        [Tooltip("Com a casa fechada, não desenha o interior nem acende a luz de quem está longe (spec 242).")]
        [SerializeField] private bool lightClosedHouses = true;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private LayerMask obstacleMask;
        [SerializeField, Min(0f)] private float distance = DefaultDistance;
        [SerializeField, Min(0f)] private float pivotHeight = DefaultPivotHeight;
        [SerializeField, Min(0f)] private float lookSensitivity = 0.13f;
        [SerializeField, Min(0.01f)] private float returnSpeed = 12f;
        [SerializeField, Min(0f)] private float collisionPadding = 0.03f;
        [SerializeField, Min(0.01f)] private float fallbackProbeRadius = 0.18f;
        [SerializeField] private float minimumPitch = -20f;
        [SerializeField] private float maximumPitch = 65f;
        [SerializeField] private bool controlEnabled;

        [SerializeField] private Transform bendView;
        [SerializeField, Min(0.1f)] private float bendRadius = 10f;
        [System.Serializable]
        private struct RouteView
        {
            public Vector2 center;
            [Min(0.1f)] public float radius;
            public float heading;
        }

        [SerializeField] private RouteView[] routeViews = System.Array.Empty<RouteView>();
        private bool manuallyOrbited;

        private float yaw = DefaultYaw;
        [SerializeField] private float initialPitch = DefaultPitch;
        [SerializeField, Min(0f)] private float shoulderOffset;
        private float pitch = DefaultPitch;
        private float requestedYaw;
        private float requestedPitch;
        private float currentDistance = DefaultDistance;
        private Vector2 pendingLookInput;
        private bool hasPendingLookInput;
        private Vector3 lastFreeCameraPosition;
        private bool hasLastFreeCameraPosition;
        private bool recoveringOrbit;
        private float previousShoulderOffset;
        private CaisPlayerController followedPlayer;
        private float followedHeight;
        private bool smoothingStairHeight;
        private bool reportedNoFreeInitialPosition;
        private bool conversation;
        private Vector3 conversationPosition;
        private Quaternion conversationRotation;
        private float conversationFov;
        private float explorationFov;

        private bool experimental;
        private bool originalOrthographic;
        private float originalFov;
        private float originalSize;
        private bool conversationOrthographic;
        public bool Experimental => experimental;
        /// <summary>Em interior, onde o telhado esconderia o jogador, devolve a câmera de ombro até ele sair.</summary>
        public bool IndoorFallback { get; set; }
        private const float CoverHeight = 60f;
        private const float EnterIndoorSeconds = 0.15f;
        private const float LeaveIndoorSeconds = 0.35f;
        private bool indoors;
        private float indoorTimer;
        private bool UsesExperimentalView => experimental && !indoors;
        public bool ExperimentalOrthographic = true;
        public float ExperimentalPitch = 35.26f;
        public float ExperimentalYaw = 45f;
        public float ExperimentalSize = 8f;
        public float ExperimentalFov = 20f;
        public float ExperimentalDistance = 20f;
        public Vector3 ExperimentalOffset = new Vector3(0f, 1f, 0f);
        public float ExperimentalSmoothing = 8f;

        public bool FreeRotation;

        [Tooltip("Spec 223: câmera isométrica fixa. Ligado só para depuração (F3).")]
        public bool PlayerRotation;

        public bool CanRotateView => UsesExperimentalView && !conversation && !elevatedConversation && target != null;

        // Conversa na vista elevada (spec 215): só foco e zoom mudam; projeção, inclinação e rotação ficam.
        private const float ElevatedConversationSeconds = 0.45f;
        private const float ElevatedConversationSize = 4f;
        private const float ElevatedConversationZoom = 0.9f;
        private bool elevatedConversation;
        private float elevatedWeight;
        private Vector3 elevatedFocus;
        private float elevatedCenter = 0.5f;
        private Transform elevatedResident;
        private OccluderWindow window;
        private OccludedSilhouette silhouette;
        private ClosedHouses houses;
        /// <summary>Os rostos de quem conversa, para o foco da lente; nulo fora de conversa.</summary>
        internal (Vector3 First, Vector3 Second)? TalkFaces { get; set; }
        internal bool UsesElevatedView => UsesExperimentalView && target != null;

        /// <param name="screenCenter">Posição horizontal da dupla na tela, de 0 a 1.</param>
        internal void ShowElevatedConversation(Vector3 focus, float screenCenter, Transform resident)
        {
            elevatedResident = resident;
            elevatedFocus = focus;
            elevatedCenter = screenCenter;
            elevatedConversation = true;
        }

        private float orbitYaw;
        private Vector3 orbitFocus;
        private float orbitSize;
        private float orbitDistance;
        private bool orbitReady;
        private float? exteriorYaw;
        private float autoYaw;
        private BuildingReveal occupiedBuilding;

        /// <summary>Construção em que o jogador está agora, ou null do lado de fora.</summary>
        public BuildingReveal OccupiedBuilding => occupiedBuilding;

        public void RotateView(float degrees)
        {
            if (!CanRotateView) return;
            float origin = exteriorYaw.HasValue && orbitReady ? orbitYaw : ExperimentalYaw;
            exteriorYaw = null;
            ExperimentalYaw = Mathf.Repeat(origin + degrees, 360f);
        }

        public void ResetRotation()
        {
            if (!CanRotateView) return;
            exteriorYaw = null;
            ExperimentalYaw = 45f;
        }

        private void EnterOrLeave(BuildingReveal building)
        {
            // O slider do painel também pode substituir a orientação automática.
            if (exteriorYaw.HasValue && !Mathf.Approximately(ExperimentalYaw, autoYaw))
                exteriorYaw = null;
            if (ReferenceEquals(occupiedBuilding, building)) return;
            if (exteriorYaw.HasValue) ExperimentalYaw = exteriorYaw.Value;
            exteriorYaw = null;
            occupiedBuilding = building;
            if (!PlayerRotation) return;
            if (building == null || !building.AdjustOnEntry) return;

            autoYaw = Mathf.Repeat(building.transform.eulerAngles.y + building.LocalViewYaw, 360f);
            // Janela desobstruída medida no largo. A orientação escolhida tem prioridade.
            float offset = Mathf.DeltaAngle(autoYaw, ExperimentalYaw);
            if (offset >= -55f && offset <= 30f) return;
            exteriorYaw = ExperimentalYaw;
            ExperimentalYaw = autoYaw;
        }

        public void SetExperimental(bool value)
        {
            if (experimental == value || ViewCamera == null) return;
            if (value)
            {
                originalOrthographic = ViewCamera.orthographic;
                // O título e as conversas emprestam o FOV; guarda o da exploração.
                originalFov = conversation ? explorationFov : ViewCamera.fieldOfView;
                originalSize = ViewCamera.orthographicSize;
            }
            else
            {
                ViewCamera.orthographic = originalOrthographic;
                ViewCamera.fieldOfView = originalFov;
                ViewCamera.orthographicSize = originalSize;
            }
            experimental = value;
            elevatedConversation = false;
            elevatedWeight = 0f;
            orbitReady = false;
            EnterOrLeave(null);
            if (!experimental)
                BuildingReveal.UpdateFor(target, false, 0f, true, out interiorFraming);
            indoors = false;
            indoorTimer = 0f;
            pendingLookInput = Vector2.zero;
            hasPendingLookInput = false;
            if (!conversation && !value) SnapToView();
        }

        public void ApplyExperimentalPreset(int preset)
        {
            exteriorYaw = null;
            ExperimentalPitch = preset == 0 ? 35.26f : preset == 1 ? 45f : 40f;
            ExperimentalYaw = 45f;
            ExperimentalOrthographic = preset != 2;
            ExperimentalSize = 8f;
            ExperimentalFov = 20f;
            ExperimentalDistance = 20f;
            ExperimentalOffset = new Vector3(0f, 1f, 0f);
            ExperimentalSmoothing = 8f;
            SetExperimental(true);
        }

        // Coberto por cima e fora da linha de visão isométrica. Os raios vêm de fora, pois as malhas só colidem por fora.
        private bool IsHiddenIndoors()
        {
            Vector3 chest = target.position + Vector3.up * 1.1f;
            if (!Physics.Raycast(chest + Vector3.up * CoverHeight, Vector3.down, CoverHeight - 1.2f, obstacleMask,
                    QueryTriggerInteraction.Ignore)) return false;
            Vector3 toTarget = Quaternion.Euler(ExperimentalPitch, ExperimentalYaw, 0f) * Vector3.forward;
            return Physics.Raycast(chest - toTarget * CoverHeight, toTarget, CoverHeight - 0.6f, obstacleMask,
                QueryTriggerInteraction.Ignore);
        }

        private BuildingReveal interiorFraming;

        private void UpdateIndoors(float dt, bool immediate)
        {
            bool adapted = BuildingReveal.UpdateFor(target, experimental, dt, immediate, out interiorFraming);
            EnterOrLeave(interiorFraming);
            bool hidden = IndoorFallback && !adapted && IsHiddenIndoors();
            if (adapted) immediate = true;
            if (hidden == indoors || elevatedConversation)
            {
                indoorTimer = 0f;
                return;
            }
            indoorTimer += Mathf.Max(0f, dt);
            if (!immediate && indoorTimer < (hidden ? EnterIndoorSeconds : LeaveIndoorSeconds)) return;

            indoorTimer = 0f;
            indoors = hidden;
            orbitReady = false;
            if (immediate) return;
            if (indoors) ResetView(target.eulerAngles.y);
            else TickExperimental(1f);
        }

        private void ApplyIndoorLens()
        {
            ViewCamera.orthographic = originalOrthographic;
            ViewCamera.fieldOfView = originalFov;
        }

        private void TickExperimental(float dt)
        {
            Camera cameraToUse = ViewCamera;
            cameraToUse.orthographic = ExperimentalOrthographic;
            elevatedWeight = Mathf.MoveTowards(elevatedWeight, elevatedConversation ? 1f : 0f,
                Mathf.Max(0f, dt) / ElevatedConversationSeconds);
            float talk = Mathf.SmoothStep(0f, 1f, elevatedWeight);
            cameraToUse.fieldOfView = Mathf.Clamp(ExperimentalFov, 1f, 179f);
            float blend = !orbitReady || ExperimentalSmoothing <= 0f || dt >= 1f
                ? 1f : 1f - Mathf.Exp(-ExperimentalSmoothing * Mathf.Max(0f, dt));
            float nextYaw;
            if (exteriorYaw.HasValue && interiorFraming != null)
                nextYaw = Mathf.LerpAngle(exteriorYaw.Value, autoYaw, interiorFraming.RevealAmount);
            else
                nextYaw = !orbitReady || dt >= 1f ? ExperimentalYaw
                    : Mathf.MoveTowardsAngle(orbitYaw, ExperimentalYaw, 240f * Mathf.Max(0f, dt));
            if (orbitReady && Mathf.Abs(Mathf.DeltaAngle(orbitYaw, nextYaw)) > 0.01f)
                followedPlayer?.KeepMovementHeading();
            orbitYaw = nextYaw;
            orbitReady = true;
            Quaternion rotation = Quaternion.Euler(ExperimentalPitch, orbitYaw, 0f);
            Vector3 forward = rotation * Vector3.forward;
            float viewDistance = Mathf.Max(0.1f, ExperimentalDistance);
            float exploringSize = Mathf.Max(0.1f, ExperimentalSize);
            // Suavizar o pivô, nunca interpolar em linha reta entre posições da órbita.
            Vector3 focus = target.position + ExperimentalOffset;
            if (interiorFraming != null &&
                interiorFraming.TryGetFraming(out Vector3 center, out Vector3 halfWidth, out Vector3 halfDepth))
            {
                const float padding = 1f;
                float reveal = interiorFraming.RevealAmount;
                focus = Vector3.Lerp(focus, center + Vector3.up * 0.55f, reveal);
                float aspect = Mathf.Max(0.01f, cameraToUse.aspect);
                float width = ProjectedExtent(rotation * Vector3.right, halfWidth, halfDepth);
                float height = ProjectedExtent(rotation * Vector3.up, halfWidth, halfDepth);
                float fitSize = Mathf.Max((width + padding) / aspect, height + padding);
                if (ExperimentalOrthographic)
                    exploringSize = Mathf.Lerp(exploringSize, Mathf.Max(exploringSize, fitSize), reveal);
                else
                {
                    float halfFov = cameraToUse.fieldOfView * 0.5f * Mathf.Deg2Rad;
                    float depth = ProjectedExtent(forward, halfWidth, halfDepth);
                    float fitDistance = fitSize / Mathf.Tan(halfFov) + depth;
                    viewDistance = Mathf.Lerp(viewDistance, Mathf.Max(viewDistance, fitDistance), reveal);
                }
            }

            orbitFocus = Vector3.Lerp(orbitFocus, focus, blend);
            orbitSize = Mathf.Lerp(orbitSize, exploringSize, blend);
            orbitDistance = Mathf.Lerp(orbitDistance, viewDistance, blend);
            exploringSize = orbitSize;
            viewDistance = orbitDistance;
            float talkingSize = Mathf.Min(exploringSize, ElevatedConversationSize) * ElevatedConversationZoom;
            float viewSize = Mathf.Lerp(exploringSize, talkingSize, talk);
            cameraToUse.orthographicSize = viewSize;
            Vector3 viewFocus = orbitFocus;
            if (talk > 0f)
            {
                if (!ExperimentalOrthographic)
                {
                    viewDistance *= viewSize / exploringSize;
                    viewSize = viewDistance * Mathf.Tan(cameraToUse.fieldOfView * 0.5f * Mathf.Deg2Rad);
                }
                float shift = (elevatedCenter * 2f - 1f) * viewSize * cameraToUse.aspect;
                viewFocus = Vector3.Lerp(orbitFocus, elevatedFocus - rotation * Vector3.right * shift, talk);
            }
            transform.SetPositionAndRotation(viewFocus - forward * viewDistance, rotation);
            if (interiorFraming != null) interiorFraming.FaceCamera(cameraToUse);
        }

        private static float ProjectedExtent(Vector3 axis, Vector3 halfWidth, Vector3 halfDepth)
        {
            return Mathf.Abs(Vector3.Dot(axis, halfWidth)) + Mathf.Abs(Vector3.Dot(axis, halfDepth));
        }

        public Transform Target
        {
            get => target;
            set
            {
                target = value;
                followedPlayer = target != null ? target.GetComponent<CaisPlayerController>() : null;
            }
        }

        public LayerMask ObstacleMask
        {
            get => obstacleMask;
            set => obstacleMask = value;
        }

        public Camera ViewCamera
        {
            get => viewCamera != null ? viewCamera : GetComponent<Camera>();
            set => viewCamera = value;
        }

        public bool ControlEnabled
        {
            get => controlEnabled;
            set => controlEnabled = value;
        }

        public float Yaw => yaw;
        public float Pitch => pitch;

        private void Awake()
        {
            if (viewCamera == null)
                viewCamera = GetComponent<Camera>();

            Target = target;
            ResetView(yaw);
        }

        private RenderTexture sampledScene;
        private Camera presenter;
        private CommandBuffer upscale;
        private Camera sampledCamera;

        // No Built-in a câmera principal desenha a cena, incluindo as cinematics e os contornos.
        // A segunda câmera só amplia o resultado antes que o OnGUI desenhe texto e menus.
        private void UpdateSampling()
        {
            Camera view = ViewCamera;
            if (QualitySettings.GetQualityLevel() != 0 || !view || !view.isActiveAndEnabled ||
                (view.targetTexture && view.targetTexture != sampledScene))
            {
                ReleaseSampling();
                return;
            }
            int width = Mathf.Max(1, Screen.width / 2);
            int height = Mathf.Max(1, Screen.height / 2);
            if (sampledScene && sampledCamera == view && sampledScene.width == width && sampledScene.height == height)
                return;

            ReleaseSampling();
            sampledScene = new RenderTexture(width, height, 24)
            {
                name = "Ilha em meia resolução",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point
            };
            if (!sampledScene.Create())
            {
                ReleaseSampling();
                return;
            }

            sampledCamera = view;
            var screen = new GameObject("Ampliação da ilha") { hideFlags = HideFlags.HideAndDontSave };
            screen.transform.SetParent(transform, false);
            presenter = screen.AddComponent<Camera>();
            presenter.cullingMask = 0;
            presenter.clearFlags = CameraClearFlags.Nothing;
            presenter.depth = view.depth + 1f;
            presenter.targetDisplay = view.targetDisplay;
            presenter.allowHDR = presenter.allowMSAA = presenter.useOcclusionCulling = false;
            upscale = new CommandBuffer { name = "Freyja • ampliar cena" };
            upscale.Blit(sampledScene, BuiltinRenderTextureType.CameraTarget);
            presenter.AddCommandBuffer(CameraEvent.AfterEverything, upscale);
            view.targetTexture = sampledScene;
        }

        private void ReleaseSampling()
        {
            if (sampledCamera && sampledCamera.targetTexture == sampledScene)
                sampledCamera.targetTexture = null;
            sampledCamera = null;
            if (presenter)
            {
                presenter.enabled = false;
                presenter.RemoveCommandBuffer(CameraEvent.AfterEverything, upscale);
                Destroy(presenter.gameObject);
                presenter = null;
            }
            upscale?.Release();
            upscale = null;
            if (sampledScene)
            {
                sampledScene.Release();
                Destroy(sampledScene);
                sampledScene = null;
            }
        }

        private void LateUpdate()
        {
            UpdateSampling();
            Tick(Time.deltaTime);
            UpdateWindow(Time.deltaTime);
            houses ??= new ClosedHouses(ViewCamera);
            houses.Target = target;
            houses.Enabled = lightClosedHouses;
        }

        private void OnDisable()
        {
            ReleaseSampling();
            window?.Dispose();
            window = null;
            silhouette?.Dispose();
            silhouette = null;
            houses?.Dispose();
            houses = null;
        }

        // Janela nas construções (spec 216) e silhueta atrás de relevo e muros (spec 218).
        // Interiores têm a própria revelação.
        private void UpdateWindow(float dt)
        {
            if (!experimental || conversation || indoors || target == null || ViewCamera == null)
            {
                window?.Clear();
                silhouette?.Clear();
                return;
            }
            window ??= new OccluderWindow(ViewCamera);
            silhouette ??= new OccludedSilhouette(ViewCamera);
            Transform partner = elevatedConversation ? elevatedResident : null;
            window.Tick(target, partner, obstacleMask, interiorFraming == null, dt);
            silhouette.Tick(target, window.NeedsSilhouette(0), partner, window.NeedsSilhouette(1), dt);
        }

        public void SetLookInput(Vector2 delta)
        {
            if (UsesExperimentalView) return;
            if (!controlEnabled)
                return;

            if (!manuallyOrbited && delta.sqrMagnitude > 0f)
            {
                requestedYaw = yaw;
                manuallyOrbited = true;
            }
            pendingLookInput += delta;
            hasPendingLookInput = true;
        }

        public void ResetView(float yawDegrees)
        {
            manuallyOrbited = false;
            yaw = yawDegrees;
            requestedYaw = yawDegrees;
            pitch = Mathf.Clamp(initialPitch, minimumPitch, maximumPitch);
            requestedPitch = pitch;
            pendingLookInput = Vector2.zero;
            hasPendingLookInput = false;
            currentDistance = Mathf.Max(0f, distance);
            SnapToView();
        }

        internal void ShowConversation(Vector3 position, Quaternion rotation, float fov)
        {
            if (!conversation)
            {
                explorationFov = ViewCamera.fieldOfView;
                conversationOrthographic = ViewCamera.orthographic;
                if (experimental) ViewCamera.orthographic = false;
            }
            conversationPosition = position;
            conversationRotation = rotation;
            conversationFov = fov;
            conversation = true;
        }

        /// <summary>Fecha o prédio aberto para o jogador quando a cena acontece fora dele. EndConversation reabre se for o caso.</summary>
        internal void CloseInteriorAwayFrom(Vector3 place)
        {
            if (occupiedBuilding == null || occupiedBuilding.ContainsPoint(place)) return;
            EnterOrLeave(null);
            BuildingReveal.UpdateFor(null, false, 0f, true, out interiorFraming);
        }

        internal void EndConversation()
        {
            TalkFaces = null;
            elevatedConversation = false;
            if (!conversation) return;
            conversation = false;
            ViewCamera.fieldOfView = explorationFov;
            ViewCamera.orthographic = conversationOrthographic;
            SnapToView();
        }

        public void Tick(float dt)
        {
            if (target == null)
            {
                EnterOrLeave(null);
                orbitReady = false;
                BuildingReveal.UpdateFor(null, false, 0f, true, out interiorFraming);
                return;
            }

            if (conversation)
            {
                float blend = 1f - Mathf.Exp(-14f * Mathf.Max(0f, dt));
                transform.SetPositionAndRotation(Vector3.Lerp(transform.position, conversationPosition, blend),
                    Quaternion.Slerp(transform.rotation, conversationRotation, blend));
                ViewCamera.fieldOfView = Mathf.Lerp(ViewCamera.fieldOfView, conversationFov, blend);
                return;
            }

            if (experimental)
            {
                UpdateIndoors(dt, immediate: false);
                if (!indoors)
                {
                    TickExperimental(dt);
                    return;
                }
            }
            if (controlEnabled && hasPendingLookInput)
            {
                requestedYaw += pendingLookInput.x * lookSensitivity;
                requestedPitch = Mathf.Clamp(
                    requestedPitch - pendingLookInput.y * lookSensitivity,
                    minimumPitch,
                    maximumPitch);
            }

            // Input is a mouse displacement and is consumed once, independent of dt.
            pendingLookInput = Vector2.zero;
            hasPendingLookInput = false;

            float safeDt = Mathf.Max(0f, dt);
            float rotationBlend = returnSpeed <= 0f ? 1f : 1f - Mathf.Exp(-returnSpeed * safeDt);
            yaw = Mathf.LerpAngle(yaw, FramedYaw(), rotationBlend);
            pitch = Mathf.Lerp(pitch, requestedPitch, rotationBlend);

            float stairBlend = 1f - Mathf.Exp(-StairFollowSpeed * safeDt);
            ResolveOrbit(rotationBlend, stairBlend, snap: false);
        }

        private void ResolveOrbit(float blend, float heightBlend, bool snap)
        {
            Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 center = target.position + Vector3.up * pivotHeight;
            bool onStairs = followedPlayer != null && followedPlayer.IsOnStairs;
            bool onRamp = followedPlayer != null && followedPlayer.IsOnStairRamp;
            bool smoothStairHeight = onStairs && !onRamp;
            if (snap || onRamp || (!smoothStairHeight && !smoothingStairHeight))
                followedHeight = center.y;
            else
                followedHeight = Mathf.Lerp(followedHeight, center.y, heightBlend);
            smoothingStairHeight = smoothStairHeight || Mathf.Abs(center.y - followedHeight) > 0.005f;

            Vector3 orbitPivot = center;
            orbitPivot.y = followedHeight;
            Vector3 shoulder = onStairs ? orbitPivot : GetShoulderPivot(orbitPivot, orbit);
            float appliedShoulderOffset = Vector3.Distance(shoulder, orbitPivot);
            bool shoulderChanged = Mathf.Abs(appliedShoulderOffset - previousShoulderOffset) > 0.05f;
            previousShoulderOffset = appliedShoulderOffset;
            float desiredDistance = Mathf.Max(0f, distance);
            float minimumDistance = Mathf.Min(MinimumFramingDistance, desiredDistance);
            float radius = GetProbeRadius();

            float safeDistance = FindSafeDistance(shoulder, orbit * Vector3.back, desiredDistance, radius,
                appliedShoulderOffset > 0f);
            Vector3 position = shoulder + orbit * Vector3.back * safeDistance;
            Quaternion rotation = orbit;
            bool adjusted = safeDistance < minimumDistance || !HasClearView(position, radius)
                || !IsTargetInFrame(position, rotation);
            if (adjusted)
            {
                if (TryFindClearOrbit(center, orbit, desiredDistance, minimumDistance, radius, out Vector3 centered))
                {
                    position = centered;
                }
                else
                {
                    bool nearRamp = onRamp || (followedPlayer != null && followedPlayer.IsNearStairRamp());
                    // Keep the logical yaw used by movement while lifting the view above the obstruction.
                    for (int elevation = 18; elevation <= 36; elevation += 18)
                    {
                        Quaternion raised = Quaternion.Euler(Mathf.Min(pitch + elevation, 80f), yaw, 0f);
                        bool found = TryFindClearOrbit(center, raised, desiredDistance, minimumDistance, radius, out Vector3 elevated);
                        if (!found && nearRamp)
                        {
                            // A guard can overlap the orbit probe at the character while
                            // the raised camera position and its sightline are both clear.
                            elevated = center + raised * Vector3.back * desiredDistance;
                            found = HasClearView(elevated, radius) && IsTargetInFrame(elevated, raised);
                        }
                        if (found)
                        {
                            position = elevated;
                            rotation = raised;
                            break;
                        }
                    }
                }

                if (!HasClearView(position, radius) && hasLastFreeCameraPosition &&
                    Vector3.Distance(lastFreeCameraPosition, center) <= desiredDistance &&
                    HasClearView(lastFreeCameraPosition, radius) && IsTargetInFrame(lastFreeCameraPosition, orbit))
                {
                    position = lastFreeCameraPosition;
                }
            }

            if (!IsPositionFree(position, radius))
            {
                if (!reportedNoFreeInitialPosition)
                {
                    Debug.LogWarning("CaisCameraRig could not find a free camera position.", this);
                    reportedNoFreeInitialPosition = true;
                }
                return;
            }

            if (!snap && (adjusted || recoveringOrbit || shoulderChanged))
            {
                Vector3 blendedPosition = Vector3.Lerp(transform.position, position, blend);
                Quaternion blendedRotation = Quaternion.Euler(
                    Mathf.LerpAngle(transform.eulerAngles.x, rotation.eulerAngles.x, blend), yaw, 0f);
                if (Vector3.Distance(blendedPosition, center) >= minimumDistance &&
                    HasClearView(blendedPosition, radius) && IsTargetInFrame(blendedPosition, blendedRotation))
                {
                    recoveringOrbit = adjusted || Vector3.SqrMagnitude(blendedPosition - position) > 0.0025f;
                    position = blendedPosition;
                    rotation = blendedRotation;
                }
                else
                {
                    recoveringOrbit = adjusted;
                }
            }
            else if (!snap && safeDistance > currentDistance)
            {
                // An obstruction shortens the orbit immediately. Restore distance gradually.
                float distanceToApply = Mathf.Max(minimumDistance, Mathf.Lerp(currentDistance, safeDistance, blend));
                Vector3 closerPosition = shoulder + orbit * Vector3.back * distanceToApply;
                if (HasClearView(closerPosition, radius) && IsTargetInFrame(closerPosition, orbit))
                    position = closerPosition;
            }

            transform.SetPositionAndRotation(position, rotation);
            currentDistance = Vector3.Distance(adjusted ? center : shoulder, position);
            if (HasClearView(position, radius))
            {
                lastFreeCameraPosition = position;
                hasLastFreeCameraPosition = true;
            }
        }

        private bool TryFindClearOrbit(Vector3 pivot, Quaternion rotation, float desiredDistance,
            float minimumDistance, float radius, out Vector3 position)
        {
            Vector3 back = rotation * Vector3.back;
            float safeDistance = FindSafeDistance(pivot, back, desiredDistance, radius, offsetShoulder: false);
            position = pivot + back * safeDistance;
            return safeDistance >= minimumDistance && HasClearView(position, radius) && IsTargetInFrame(position, rotation);
        }

        private Vector3 ChestPosition => target.position + Vector3.up * Mathf.Max(0f, pivotHeight - 0.35f);

        private bool HasClearView(Vector3 position, float radius)
        {
            return IsPositionFree(position, radius) && !Physics.Linecast(
                ChestPosition, position, obstacleMask, QueryTriggerInteraction.Ignore);
        }

        private bool IsTargetInFrame(Vector3 position, Quaternion rotation)
        {
            Camera cameraToUse = ViewCamera;
            if (cameraToUse == null || cameraToUse.orthographic)
                return true;

            Vector3 chest = Quaternion.Inverse(rotation) * (ChestPosition - position);
            float verticalLimit = chest.z * Mathf.Tan(cameraToUse.fieldOfView * 0.5f * Mathf.Deg2Rad);
            return chest.z > cameraToUse.nearClipPlane && Mathf.Abs(chest.y) < verticalLimit
                && Mathf.Abs(chest.x) < verticalLimit * cameraToUse.aspect;
        }

        private Vector3 GetShoulderPivot(Vector3 pivot, Quaternion rotation)
        {
            if (shoulderOffset <= 0f)
                return pivot;

            Vector3 right = rotation * Vector3.right;
            float offset = shoulderOffset;
            if (Physics.SphereCast(pivot, GetProbeRadius(), right, out RaycastHit hit,
                    offset, obstacleMask, QueryTriggerInteraction.Ignore))
                offset = Mathf.Max(0f, hit.distance - collisionPadding);
            return pivot + right * offset;
        }

        private float FindSafeDistance(Vector3 pivot, Vector3 direction, float desiredDistance, float radius, bool offsetShoulder)
        {
            if (obstacleMask.value == 0 || desiredDistance <= 0f)
                return desiredDistance;

            if (!IsPositionFree(pivot, radius))
                return 0f;

            if (Physics.SphereCast(
                    pivot, radius, direction, out RaycastHit hit, desiredDistance,
                    obstacleMask, QueryTriggerInteraction.Ignore))
            {
                desiredDistance = Mathf.Clamp(hit.distance - collisionPadding, 0f, desiredDistance);
            }

            // On steep slopes a clear pivot can still leave the torso behind a ridge.
            Vector3 torso = pivot - Vector3.up * Mathf.Min(0.4f, pivotHeight * 0.3f);
            if (Physics.SphereCast(torso, radius, direction, out hit, desiredDistance,
                    obstacleMask, QueryTriggerInteraction.Ignore))
                desiredDistance = Mathf.Max(0f, hit.distance - collisionPadding);

            if (offsetShoulder)
            {
                Vector3 chest = ChestPosition;
                Vector3 sightline = pivot + direction * desiredDistance - chest;
                if (Physics.SphereCast(chest, radius, sightline.normalized, out hit,
                        sightline.magnitude, obstacleMask, QueryTriggerInteraction.Ignore))
                    desiredDistance = Mathf.Clamp(Vector3.Dot(hit.point - pivot, direction)
                        - radius - collisionPadding, 0f, desiredDistance);
            }
            return desiredDistance;
        }

        private bool IsPositionFree(Vector3 position, float radius)
        {
            return obstacleMask.value == 0 || !Physics.CheckSphere(
                position, radius, obstacleMask, QueryTriggerInteraction.Ignore);
        }

        private float GetProbeRadius()
        {
            Camera cameraToUse = ViewCamera;
            if (cameraToUse == null)
                return fallbackProbeRadius;

            float near = cameraToUse.nearClipPlane;
            float halfHeight = near * Mathf.Tan(cameraToUse.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfWidth = halfHeight * cameraToUse.aspect;
            float nearClipRadius = Mathf.Sqrt(near * near + halfHeight * halfHeight + halfWidth * halfWidth);
            return Mathf.Max(fallbackProbeRadius, nearClipRadius);
        }

        private float FramedYaw()
        {
            if (manuallyOrbited)
                return requestedYaw;

            Vector2 position = new Vector2(target.position.x, target.position.z);
            float framed = requestedYaw;
            if (bendView != null)
            {
                Vector2 bend = new Vector2(bendView.position.x, bendView.position.z);
                float approach = 1f - Mathf.SmoothStep(0f, 1f,
                    Mathf.InverseLerp(65f, 110f, Mathf.Abs(Mathf.DeltaAngle(requestedYaw, 0f))));
                framed = Mathf.LerpAngle(requestedYaw, bendView.eulerAngles.y,
                    ViewWeight(position, bend, bendRadius) * approach);
            }

            float totalWeight = 0f;
            float correction = 0f;
            foreach (var view in routeViews)
            {
                float weight = ViewWeight(position, view.center, view.radius);
                if (weight <= 0f)
                    continue;
                float delta = Mathf.DeltaAngle(requestedYaw, view.heading);
                if (Mathf.Abs(delta) > 90f)
                    delta = Mathf.DeltaAngle(requestedYaw, view.heading + 180f);
                // At a crossing, keep the player's current view when the route runs across it.
                weight *= 1f - Mathf.InverseLerp(55f, 85f, Mathf.Abs(delta));
                correction += delta * weight;
                totalWeight += weight;
            }
            return framed + correction / Mathf.Max(1f, totalWeight);
        }

        private static float ViewWeight(Vector2 position, Vector2 center, float radius)
        {
            float distance = Vector2.Distance(position, center);
            return Mathf.SmoothStep(0f, 1f, 1f - distance / Mathf.Max(0.1f, radius));
        }

        private void SnapToView()
        {
            if (target == null)
                return;

            yaw = FramedYaw();
            hasLastFreeCameraPosition = false;
            recoveringOrbit = false;
            reportedNoFreeInitialPosition = false;
            if (experimental && !conversation)
            {
                UpdateIndoors(0f, immediate: true);
                if (!indoors)
                {
                    TickExperimental(1f);
                    return;
                }
                ApplyIndoorLens();
            }
            ResolveOrbit(1f, 1f, snap: true);
        }
    }
}
