using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Freyja.Prototype
{
    public enum WaypointMoveStatus { Unknown, Running, Succeeded, Failed, Cancelled }

    [RequireComponent(typeof(NavMeshAgent))]
    public sealed partial class IslandWaypointWalker : MonoBehaviour
    {
        private static readonly int Walking = Animator.StringToHash("Walking");
        private static readonly int WalkRate = Animator.StringToHash("WalkRate");
        private static readonly HashSet<IslandWaypointWalker> activeWalkers = new HashSet<IslandWaypointWalker>();
        private const float NearbyArrivalMaxOffset = 1.4f;

        [SerializeField] private IslandWaypointNetwork network;
        // Retained for older serialized actors while animation ownership moves to the shared driver.
        [SerializeField, HideInInspector] private Animator animator;
        [SerializeField, HideInInspector] private RuntimeAnimatorController locomotionController;
        [SerializeField, HideInInspector] private AnimationClip locomotionIdle;
        [SerializeField] private Transform destination;
        [SerializeField, Min(0.01f)] private float horizontalArrivalTolerance = 0.2f;
        [SerializeField, Min(0.01f)] private float verticalArrivalTolerance = 0.25f;
        [SerializeField, Min(0.1f)] private float noProgressTimeout = 4f;
        [SerializeField, Min(0.1f)] private float pathPendingTimeout = 4f;
        [SerializeField, Min(0.001f)] private float progressDistanceEpsilon = 0.03f;

        [SerializeField] private Transform mineMainlandEntrance;
        [SerializeField] private Transform mineIsletEntrance;
        [SerializeField, Min(0.1f)] private float mineTravelSeconds = 3f;
        /// <summary>As tábuas da entrada fecham a travessia também para os moradores (spec 245).</summary>
        internal static bool MineClosed;
        private Vector3 mineEntry;
        private Vector3 mineExit;
        private float previousStoppingDistance;
        private bool mineStoppingDistanceChanged;
        private Collider[] mineColliders;
        private bool[] mineColliderStates;
        private bool mineApproaching;
        private float mineWait;
        private Renderer[] mineRenderers;
        private bool[] mineRendererStates;

        private NavMeshPath path;
        private NavMeshAgent agent;
        private NavMeshObstacle stationaryObstacle;
        private RuntimeAnimatorController originalController;
        private AnimatorOverrideController walkingController;
        private bool animating;
        private float noProgressSeconds;
        private float pathPendingSeconds;
        private float elapsedSeconds;
        private Transform player;
        private float lastRemainingDistance;
        private long moveSequence;
        private long activeMoveId;
        private WaypointMoveStatus moveStatus;
        private Vector3 requestedPosition;
        private Vector3 effectivePosition;
        private Vector3 waypointPosition;
        private bool allowNearbyArrival;
        private bool retriedArrival;
        private bool arriving;

        /// <summary>
        /// Quem recebe um destino já aparece nele. Ligado só com a tela escura, ao retomar uma partida (spec 245).
        /// </summary>
        internal static bool ArrivesAtOnce { get; set; }
        private Vector3 lastPosition;
        private Vector3 movementDirection;
        private NavMeshPathStatus lastPathStatus = NavMeshPathStatus.PathInvalid;
        private string lastReason = "none";

        public bool IsWalking => moveStatus == WaypointMoveStatus.Running;
        internal bool IsLocomoting => IsWalking || Following || passage?.Yielder == this;
        public IslandWaypointNetwork Network => network;
        public long ActiveOperationId => activeMoveId;
        public WaypointMoveStatus MoveStatus => moveStatus;
        public Vector3 RequestedPosition => requestedPosition;
        public Vector3 EffectivePosition => effectivePosition;
        public float HorizontalArrivalTolerance => horizontalArrivalTolerance;
        public float VerticalArrivalTolerance => verticalArrivalTolerance;
        public NavMeshPathStatus PathStatus => agent != null && agent.enabled && agent.isOnNavMesh
            ? agent.pathStatus
            : lastPathStatus;
        public bool IsPathPending => agent != null && agent.enabled && agent.pathPending;
        public Vector3[] PathCorners => agent != null && agent.enabled && agent.isOnNavMesh && agent.hasPath
            ? agent.path.corners
            : path != null ? path.corners : System.Array.Empty<Vector3>();
        public Vector3 Velocity => agent != null && agent.enabled && agent.isOnNavMesh
            ? agent.velocity
            : Vector3.zero;
        public Vector3 Direction => movementDirection;
        public float NoProgressSeconds => noProgressSeconds;
        public float ElapsedSeconds => elapsedSeconds;
        /// <summary>Tempo da rota atual sem nenhum desvio.</summary>
        public float RouteSeconds
        {
            get
            {
                Vector3[] corners = PathCorners;
                float length = 0f;
                for (int i = 1; i < corners.Length; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
                return agent != null && agent.speed > 0f ? length / agent.speed : 0f;
            }
        }
        public string LastReason => lastReason;

        private void Awake() => EnsureNavigationComponentsInitialized();

        private void OnEnable()
        {
            EnsureNavigationComponentsInitialized();
            activeWalkers.Add(this);
            if (moveStatus != WaypointMoveStatus.Running) StopAgent();
        }

        [ContextMenu("Caminhar até destino")]
        private void WalkToDestination() => TryMoveTo(destination);

        public bool TryMoveTo(Transform waypoint)
        {
            return TryBeginMove(waypoint, out _);
        }

        public bool TryBeginMove(Transform waypoint, out long operationId, bool allowNearbyArrival = false)
        {
            EnsureNavigationComponentsInitialized();
            EndFollowing();
            EndPassage(this);
            if (moveStatus == WaypointMoveStatus.Running)
                FinishMove(WaypointMoveStatus.Cancelled, "replaced_by_new_operation");

            operationId = ++moveSequence;
            activeMoveId = operationId;
            moveStatus = WaypointMoveStatus.Running;
            destination = waypoint;
            requestedPosition = waypoint != null ? waypoint.position : Vector3.zero;
            effectivePosition = Vector3.zero;
            this.allowNearbyArrival = allowNearbyArrival;
            retriedArrival = arriving = false;
            nextPassageAttempt = PassageDelay;
            lastPosition = transform.position;
            movementDirection = Vector3.zero;
            noProgressSeconds = 0f;
            pathPendingSeconds = 0f;
            elapsedSeconds = 0f;
            lastRemainingDistance = float.PositiveInfinity;
            lastReason = "none";
            lastPathStatus = NavMeshPathStatus.PathInvalid;

            if (!TryMoveToInternal(waypoint))
            {
                moveStatus = WaypointMoveStatus.Failed;
                StopAgent();
                return false;
            }

            return true;
        }

        public WaypointMoveStatus GetMoveStatus(long operationId)
        {
            return operationId == activeMoveId ? moveStatus : WaypointMoveStatus.Unknown;
        }

        public bool CancelMove(long operationId)
        {
            if (operationId != activeMoveId)
                return false;

            if (moveStatus == WaypointMoveStatus.Running)
                FinishMove(WaypointMoveStatus.Cancelled, "cancelled");

            return moveStatus == WaypointMoveStatus.Cancelled;
        }

        private bool TryMoveToInternal(Transform waypoint)
        {
            EnsureNavigationComponentsInitialized();
            if (!isActiveAndEnabled || waypoint == null || agent == null ||
                !agent.gameObject.activeInHierarchy)
            {
                lastReason = waypoint == null ? "target_removed" : "agent_unavailable";
                return false;
            }

            if (network == null || !network.IsReady)
            {
                lastReason = "navigation_unavailable";
                return false;
            }

            // Algumas entradas ficam no recorte da soleira. Só destinos flexíveis aceitam a borda.
            float sampleRadius = allowNearbyArrival ? 0.65f : 0.2f;
            if (!NavMesh.SamplePosition(waypoint.position, out var end, sampleRadius, agent.areaMask) ||
                !NavMesh.SamplePosition(transform.position, out var start, 0.75f, agent.areaMask))
            {
                lastReason = "path_invalid";
                return false;
            }

            waypointPosition = end.position;
            effectivePosition = waypointPosition;
            if (allowNearbyArrival && IsArrivalOccupied(waypointPosition, planning: true) &&
                TryFindNearbyArrival(start.position, out Vector3 nearby))
                effectivePosition = nearby;

            mineApproaching = false;
            if (!NavMesh.CalculatePath(start.position, effectivePosition, agent.areaMask, path))
            {
                lastPathStatus = path.status;
                lastReason = "path_invalid";
                return false;
            }

            lastPathStatus = path.status;
            if (path.status != NavMeshPathStatus.PathComplete)
            {
                if (!TryMineRoute(start.position, effectivePosition, path))
                {
                    lastReason = "path_incomplete";
                    return false;
                }
            }

            stationaryObstacle.enabled = false;
            agent.enabled = true;
            if (ArrivesAtOnce && agent.Warp(effectivePosition))
            {
                mineApproaching = false;
                arriving = true;
                lastPosition = transform.position;
                return true;
            }
            // A Smart Object pose can sit inside the carved footprint of a seat. Reposition the
            // disabled agent to the nearest valid NavMesh point before assigning the exit path.
            if (!agent.Warp(start.position))
            {
                lastReason = "agent_warp_failed";
                return false;
            }
            if (!agent.isOnNavMesh || !agent.SetPath(path))
            {
                lastReason = "agent_unavailable";
                return false;
            }

            if (mineApproaching)
            {
                previousStoppingDistance = agent.stoppingDistance;
                mineStoppingDistanceChanged = true;
                agent.stoppingDistance = 0f;
            }
            agent.isStopped = false;
            lastRemainingDistance = agent.remainingDistance;
            lastPosition = transform.position;
            return true;
        }

        private bool IsArrivalOccupied(Vector3 position, bool planning)
        {
            foreach (IslandWaypointWalker other in activeWalkers)
            {
                if (other == this || other.agent == null) continue;
                float spacing = agent.radius + Mathf.Max(other.agent.radius, other.stationaryObstacle.radius);
                if (planning && other.IsWalking)
                {
                    if (NearArrival(position, other.effectivePosition, spacing + horizontalArrivalTolerance +
                        other.horizontalArrivalTolerance))
                        return true;
                    continue;
                }
                if (other.mineWait <= 0f && NearArrival(position, other.transform.position,
                    spacing + (planning ? horizontalArrivalTolerance : 0f)))
                    return true;
            }
            return false;
        }

        private static bool NearArrival(Vector3 first, Vector3 second, float spacing)
        {
            Vector3 offset = first - second;
            return Mathf.Abs(offset.y) < 0.75f && offset.x * offset.x + offset.z * offset.z < spacing * spacing;
        }

        private bool TryFindNearbyArrival(Vector3 from, out Vector3 result)
        {
            result = waypointPosition;
            for (float radius = 0.7f; radius <= NearbyArrivalMaxOffset; radius += 0.35f)
            {
                float nearestDistance = float.PositiveInfinity;
                for (int direction = 0; direction < 8; direction++)
                {
                    float angle = direction * Mathf.PI / 4f;
                    Vector3 sample = waypointPosition + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                    if (!NavMesh.SamplePosition(sample, out NavMeshHit hit, 0.2f, agent.areaMask) ||
                        !NearArrival(hit.position, requestedPosition, NearbyArrivalMaxOffset + 0.001f) ||
                        IsArrivalOccupied(hit.position, planning: true) ||
                        NavMesh.Raycast(waypointPosition, hit.position, out _, agent.areaMask))
                        continue;

                    float distance = (from - hit.position).sqrMagnitude;
                    if (distance >= nearestDistance) continue;
                    nearestDistance = distance;
                    result = hit.position;
                }
                if (nearestDistance < float.PositiveInfinity) return true;
            }
            return false;
        }

        private bool TryRetargetArrival()
        {
            if (!allowNearbyArrival || retriedArrival || mineApproaching || !IsArrivalOccupied(effectivePosition, planning: false) ||
                !TryFindNearbyArrival(agent.nextPosition, out Vector3 nearby) ||
                nearby == effectivePosition ||
                !agent.CalculatePath(nearby, path) || path.status != NavMeshPathStatus.PathComplete || !agent.SetPath(path))
                return false;

            retriedArrival = true;
            effectivePosition = nearby;
            noProgressSeconds = 0f;
            lastRemainingDistance = agent.remainingDistance;
            lastPosition = transform.position;
            return true;
        }

        public bool HasCompleteRoute(Vector3 start, Vector3 end)
        {
            EnsureNavigationComponentsInitialized();
            if (agent == null || !NavMesh.SamplePosition(start, out var from, 0.75f, agent.areaMask) ||
                !NavMesh.SamplePosition(end, out var to, 0.2f, agent.areaMask)) return false;
            var candidate = new NavMeshPath();
            if (!NavMesh.CalculatePath(from.position, to.position, agent.areaMask, candidate)) return false;
            if (candidate.status == NavMeshPathStatus.PathComplete) return true;
            bool previous = mineApproaching;
            Vector3 previousEntry = mineEntry;
            Vector3 previousExit = mineExit;
            bool result = TryMineRoute(from.position, to.position, candidate);
            mineApproaching = previous;
            mineEntry = previousEntry;
            mineExit = previousExit;
            return result;
        }

        private bool TryMineRoute(Vector3 start, Vector3 end, NavMeshPath firstLeg)
        {
            if (MineClosed || mineMainlandEntrance == null || mineIsletEntrance == null) return false;
            if (!NavMesh.SamplePosition(mineMainlandEntrance.position, out var mainland, 0.5f, agent.areaMask) ||
                !NavMesh.SamplePosition(mineIsletEntrance.position, out var islet, 0.5f, agent.areaMask)) return false;
            var secondLeg = new NavMeshPath();
            foreach (bool fromMainland in new[] { true, false })
            {
                Vector3 entry = fromMainland ? mainland.position : islet.position;
                Vector3 exit = fromMainland ? islet.position : mainland.position;
                if (NavMesh.CalculatePath(start, entry, agent.areaMask, firstLeg) && firstLeg.status == NavMeshPathStatus.PathComplete &&
                    NavMesh.CalculatePath(exit, end, agent.areaMask, secondLeg) && secondLeg.status == NavMeshPathStatus.PathComplete)
                {
                    mineApproaching = true;
                    mineEntry = entry;
                    mineExit = exit;
                    return true;
                }
            }
            return false;
        }

        private void RestoreMineVisibility()
        {
            if (mineRenderers != null)
                for (int i = 0; i < mineRenderers.Length; i++)
                    if (mineRenderers[i] != null) mineRenderers[i].enabled = mineRendererStates[i];
            if (mineColliders != null)
                for (int i = 0; i < mineColliders.Length; i++)
                    if (mineColliders[i] != null) mineColliders[i].enabled = mineColliderStates[i];
            if (mineStoppingDistanceChanged && agent != null)
                agent.stoppingDistance = previousStoppingDistance;
            mineStoppingDistanceChanged = false;
            mineColliders = null;
            mineColliderStates = null;
            mineRenderers = null;
            mineRendererStates = null;
            mineWait = 0f;
            mineApproaching = false;
        }

        public void Stop()
        {
            EndPassage(this);
            if (moveStatus == WaypointMoveStatus.Running)
                CancelMove(activeMoveId);
            else
                StopAgent();
        }

        private void StopAgent()
        {
            RestoreMineVisibility();
            if (agent != null && agent.enabled)
            {
                if (agent.isOnNavMesh)
                    agent.ResetPath();
                agent.enabled = false;
            }

            if (stationaryObstacle != null) stationaryObstacle.enabled = true;
            movementDirection = Vector3.zero;
            SetWalkingAnimation(false);
        }

        private void EnsureNavigationComponentsInitialized()
        {
            if (path == null) path = new NavMeshPath();
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            if (agent == null) return;
            if (stationaryObstacle == null)
            {
                stationaryObstacle = GetComponent<NavMeshObstacle>();
                if (stationaryObstacle == null) stationaryObstacle = gameObject.AddComponent<NavMeshObstacle>();
                var capsule = GetComponent<CapsuleCollider>();
                stationaryObstacle.shape = NavMeshObstacleShape.Capsule;
                stationaryObstacle.radius = capsule != null ? capsule.radius : agent.radius;
                stationaryObstacle.height = capsule != null ? capsule.height : agent.height;
                stationaryObstacle.center = capsule != null ? capsule.center : new Vector3(0f, agent.height * 0.5f, 0f);
                stationaryObstacle.carving = false;
                stationaryObstacle.enabled = !agent.enabled;
            }
        }

        // Count real runtime seconds while running; pause the watchdog when game time is paused.
        // Depois de um congelamento, o quadro traz de uma vez todo o tempo parado: sem o teto, quem anda falharia sem ter tido como andar.
        internal static float WatchdogSeconds(float timeScale, float unscaled, float longest) =>
            timeScale > 0f ? Mathf.Min(unscaled, longest) : 0f;

        private static float WatchdogStep => WatchdogSeconds(Time.timeScale, Time.unscaledDeltaTime, Time.maximumDeltaTime);

        private void FinishMove(WaypointMoveStatus status, string reason)
        {
            EndPassage(this);
            moveStatus = status;
            lastReason = reason;
            if (agent != null && agent.enabled && agent.isOnNavMesh)
                lastPathStatus = agent.pathStatus;
            StopAgent();
        }

        private void OnDisable()
        {
            EndFollowing();
            EndPassage(this);
            activeWalkers.Remove(this);
            if (moveStatus == WaypointMoveStatus.Running)
                FinishMove(WaypointMoveStatus.Cancelled, "walker_disabled");
            else
                StopAgent();
        }

        private void OnDestroy()
        {
            if (walkingController == null)
                return;
            if (animator != null && animator.runtimeAnimatorController == walkingController)
                animator.runtimeAnimatorController = originalController;
            Destroy(walkingController);
        }

        private void Update()
        {
            if (UpdatePassage())
                return;
            if (moveStatus != WaypointMoveStatus.Running)
                return;

            float deltaTime = WatchdogStep;
            elapsedSeconds += deltaTime;
            if (destination == null)
            {
                FinishMove(WaypointMoveStatus.Failed, "target_removed");
                return;
            }

            if (arriving)
            {
                arriving = false;
                FinishMove(WaypointMoveStatus.Succeeded, "arrived");
                return;
            }

            if (mineWait > 0f)
            {
                mineWait -= deltaTime;
                if (mineWait > 0f) return;
                agent.enabled = true;
                if (!agent.isOnNavMesh || !agent.Warp(mineExit) || !agent.SetDestination(effectivePosition))
                {
                    FinishMove(WaypointMoveStatus.Failed, "mine_exit_unavailable");
                    return;
                }
                RestoreMineVisibility();
                agent.isStopped = false;
                noProgressSeconds = 0f;
                pathPendingSeconds = 0f;
                lastRemainingDistance = float.PositiveInfinity;
                lastPosition = transform.position;
                return;
            }

            if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            {
                FinishMove(WaypointMoveStatus.Failed, "agent_unavailable");
                return;
            }

            if (agent.pathPending)
            {
                pathPendingSeconds += deltaTime;
                if (pathPendingSeconds >= pathPendingTimeout)
                    FinishMove(WaypointMoveStatus.Failed, "path_pending_timeout");
                return;
            }

            pathPendingSeconds = 0f;
            lastPathStatus = agent.pathStatus;
            if (agent.pathStatus != NavMeshPathStatus.PathComplete)
            {
                FinishMove(WaypointMoveStatus.Failed, "path_invalid");
                return;
            }

            if (mineApproaching && (transform.position - mineEntry).sqrMagnitude <= 0.08f * 0.08f &&
                agent.velocity.sqrMagnitude <= 0.05f * 0.05f)
            {
                mineApproaching = false;
                mineWait = mineTravelSeconds;
                mineRenderers = GetComponentsInChildren<Renderer>(true);
                mineRendererStates = new bool[mineRenderers.Length];
                for (int i = 0; i < mineRenderers.Length; i++)
                {
                    mineRendererStates[i] = mineRenderers[i].enabled;
                    mineRenderers[i].enabled = false;
                }
                mineColliders = GetComponentsInChildren<Collider>(true);
                mineColliderStates = new bool[mineColliders.Length];
                for (int i = 0; i < mineColliders.Length; i++)
                {
                    mineColliderStates[i] = mineColliders[i].enabled;
                    mineColliders[i].enabled = false;
                }
                agent.isStopped = true;
                agent.enabled = false;
                movementDirection = Vector3.zero;
                SetWalkingAnimation(false);
                return;
            }

            Vector3 offset = transform.position - effectivePosition;
            float horizontalDistanceSquared = offset.x * offset.x + offset.z * offset.z;
            if (!mineApproaching && horizontalDistanceSquared <= horizontalArrivalTolerance * horizontalArrivalTolerance &&
                Mathf.Abs(offset.y) <= verticalArrivalTolerance)
            {
                if (!allowNearbyArrival || !IsArrivalOccupied(transform.position, planning: false))
                {
                    bool nearby = effectivePosition != waypointPosition ||
                        (allowNearbyArrival && (requestedPosition - waypointPosition).sqrMagnitude > .04f);
                    FinishMove(WaypointMoveStatus.Succeeded, nearby ? "arrived_nearby" : "arrived");
                    return;
                }
                if (TryRetargetArrival()) return;
            }

            float remainingDistance = agent.remainingDistance;
            bool madeProgress = (transform.position - lastPosition).sqrMagnitude >= progressDistanceEpsilon * progressDistanceEpsilon ||
                lastRemainingDistance - remainingDistance >= progressDistanceEpsilon;
            if (madeProgress)
            {
                noProgressSeconds = 0f;
                nextPassageAttempt = PassageDelay;
                lastRemainingDistance = remainingDistance;
                lastPosition = transform.position;
            }
            else
            {
                noProgressSeconds += deltaTime;
            }

            Vector3 velocity = agent.velocity;
            movementDirection = velocity.sqrMagnitude > 0.0025f
                ? velocity.normalized
                : Vector3.zero;
            SetWalkingAnimation(velocity.sqrMagnitude > 0.01f);

            if (!mineApproaching && passage == null && noProgressSeconds >= nextPassageAttempt)
            {
                nextPassageAttempt = noProgressSeconds + PassageDelay;
                if (TryGiveWay()) return;
            }

            // A família pode chegar junta à mesma porta. Aceitar o espaço livre já
            // alcançado apenas se o caminho restante também couber nessa distância.
            if (allowNearbyArrival && !mineApproaching && noProgressSeconds >= PassageDelay &&
                remainingDistance <= NearbyArrivalMaxOffset &&
                NearArrival(transform.position, requestedPosition, NearbyArrivalMaxOffset) &&
                !IsArrivalOccupied(transform.position, planning: false) &&
                !NavMesh.Raycast(agent.nextPosition, waypointPosition, out _, agent.areaMask))
            {
                effectivePosition = transform.position;
                FinishMove(WaypointMoveStatus.Succeeded, "arrived_nearby");
                return;
            }

            if (noProgressSeconds >= noProgressTimeout && !TryRetargetArrival())
            {
                // Uma porta ou corredor estreito pode estar ocupado pelo jogador.
                // A troca de turno e o limite total do percurso continuam valendo.
                if (!player) player = FindFirstObjectByType<CaisPlayerController>()?.transform;
                if (player && NearArrival(player.position, transform.position, 1.25f) &&
                    Vector3.Dot(agent.steeringTarget - transform.position, player.position - transform.position) > 0f)
                {
                    noProgressSeconds = 0f;
                    return;
                }
                FinishMove(WaypointMoveStatus.Failed, "no_progress_timeout");
            }
        }

        private void SetWalkingAnimation(bool walking)
        {
            if (GetComponent<NpcAnimationDriver>() != null || animator == null || animating == walking)
                return;

            if (walking && locomotionController != null && walkingController == null)
            {
                originalController = animator.runtimeAnimatorController;
                if (originalController != null && locomotionIdle != null)
                {
                    var clips = originalController.animationClips;
                    if (clips.Length > 0)
                    {
                        walkingController = new AnimatorOverrideController(locomotionController);
                        walkingController[locomotionIdle] = clips[0];
                        animator.runtimeAnimatorController = walkingController;
                    }
                }
            }

            animating = walking;
            animator.SetBool(Walking, walking);
            if (agent != null)
                animator.SetFloat(WalkRate, agent.speed / 1.6f);
        }
    }
}
