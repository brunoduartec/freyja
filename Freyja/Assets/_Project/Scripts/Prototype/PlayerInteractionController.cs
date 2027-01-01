using System.Collections.Generic;
using Freyja.SmartObjects;
using UnityEngine;

namespace Freyja.Prototype
{
    public enum PlayerInteractionState
    {
        Idle,
        Approaching,
        Entering,
        InUse,
        Leaving
    }

    public readonly struct PlayerInteractionPromptInfo
    {
        public PlayerInteractionPromptInfo(string label, PlayerInteractionState state, bool visible)
        {
            Label = label;
            State = state;
            Visible = visible;
        }

        public string Label { get; }
        public PlayerInteractionState State { get; }
        public bool Visible { get; }
    }

    // Sessao de interacao iniciada pelo jogador (FR-001 a FR-005). Reserva pela mesma API dos NPCs.
    [DefaultExecutionOrder(20)]
    public sealed class PlayerInteractionController : MonoBehaviour
    {
        private static readonly int WalkingHash = Animator.StringToHash("Walking");
        private static readonly int WalkRateHash = Animator.StringToHash("WalkRate");

        private static readonly int SittingIdleLoop = Animator.StringToHash("Base Layer.Sitting_Idle_Loop");
        private static readonly int SittingExit = Animator.StringToHash("Base Layer.Sitting_Exit");
        private static readonly int IdleState = Animator.StringToHash("Base Layer.Idle");

        [SerializeField] private CaisPlayerController player;
        [SerializeField] private Animator animator;
        [SerializeField] private CaisSessionController session;
        [SerializeField] private SmartObjectReservationOwner reservationOwner;
        [SerializeField] private List<string> playableActivityIds = new List<string> { "sit" };
        [SerializeField] private string sitLabel = "Sentar";
        [SerializeField] private string standLabel = "Levantar";
        [SerializeField, Min(0.1f)] private float range = 2f;
        [SerializeField, Min(0.05f)] private float probeInterval = 0.2f;
        [SerializeField, Min(0.1f)] private float approachTimeout = 5f;
        [SerializeField, Min(0.05f)] private float exitDuration = 1f;
        [SerializeField, Min(0.01f)] private float arriveDistance = 0.15f;
        [SerializeField, Min(1f)] private float turnSpeed = 540f;
        [SerializeField, Min(0.01f)] private float blendDuration = 0.12f;
        [SerializeField, Min(0.1f)] private float teleportTolerance = 0.5f;
        [Tooltip("Do eixo da coxa ao alto da roupa, sentado, em metros. As mãos apoiam nessa altura.")]
        [SerializeField, Range(.05f, .25f)] private float thighTop = .11f;

        private readonly List<PlayerInteractionCandidate> probeCandidates = new List<PlayerInteractionCandidate>();
        private readonly List<SmartObjectCandidate> probeTargets = new List<SmartObjectCandidate>();

        private PlayerInteractionState state = PlayerInteractionState.Idle;
        private SmartObjectCandidate target;
        private string targetObjectId;
        private string targetSlotId;
        private bool hasTarget;

        private SmartObjectCandidate active;
        private bool bodyDisabledByInteraction;
        private ReservationHandle handle;
        private bool hasHandle;
        private bool sitAnimationStarted;
        private bool controlWasEnabled;
        private bool missingSitStateWarned;
        private float probeTimer;
        private float phaseTimer;
        private Vector3 expectedPosition;
        private SeatedHands seatedHands;
        // Assento que não é um SmartObject: cadeira, sofá ou banco comum. Nilo levanta onde estava.
        private bool freeSeat;
        private Vector3 standAt;

        public PlayerInteractionState State => state;

        public PlayerInteractionPromptInfo CurrentPrompt
        {
            get
            {
                switch (state)
                {
                    case PlayerInteractionState.Idle:
                        return new PlayerInteractionPromptInfo(hasTarget ? sitLabel : string.Empty, state, hasTarget);
                    case PlayerInteractionState.InUse:
                        return new PlayerInteractionPromptInfo(standLabel, state, true);
                    default:
                        return new PlayerInteractionPromptInfo(string.Empty, state, false);
                }
            }
        }

        private void Awake()
        {
            if (session == null) session = FindFirstObjectByType<CaisSessionController>();
            if (player == null || reservationOwner == null)
            {
                Debug.LogError("PlayerInteractionController requer CaisPlayerController e SmartObjectReservationOwner.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            if (state == PlayerInteractionState.Idle)
            {
                probeTimer -= Time.deltaTime;
                if (probeTimer <= 0f)
                {
                    probeTimer = probeInterval;
                    Probe();
                }
                return;
            }

            // Enquanto a acao roda, o controle do jogador fica suspenso mesmo que a sessao o reative.
            player.ControlEnabled = false;
            if (session != null && session.IsModalOpen &&
                (state == PlayerInteractionState.Approaching || state == PlayerInteractionState.Entering))
            {
                if (freeSeat) player.ResetTo(standAt, transform.rotation);
                Cancel();
                return;
            }
            if (Teleported())
            {
                Cancel();
                return;
            }

            switch (state)
            {
                case PlayerInteractionState.Approaching:
                    UpdateApproach();
                    break;
                case PlayerInteractionState.Entering:
                    UpdateEntering();
                    break;
                case PlayerInteractionState.InUse:
                    if (!IsHandleValid()) Cancel();
                    break;
                case PlayerInteractionState.Leaving:
                    UpdateLeaving();
                    break;
            }

            if (state != PlayerInteractionState.Idle)
                expectedPosition = transform.position;
        }

        public bool RequestInteract()
        {
            if (state == PlayerInteractionState.InUse)
            {
                BeginLeaving();
                return true;
            }
            if (state != PlayerInteractionState.Idle || !hasTarget) return false;
            return BeginApproach();
        }

        /// <summary>Senta num móvel comum, sem reserva, e ao levantar volta para onde está agora.</summary>
        internal bool SitAt(Vector3 feet, Quaternion facing)
        {
            if (!isActiveAndEnabled || state != PlayerInteractionState.Idle) return false;
            controlWasEnabled = player.ControlEnabled;
            player.ControlEnabled = false;
            player.SetMoveInput(Vector2.zero);
            freeSeat = true;
            standAt = transform.position;
            TakeSeat(feet, facing);
            return true;
        }

        private void Probe()
        {
            probeCandidates.Clear();
            probeTargets.Clear();
            if (playableActivityIds != null && playableActivityIds.Count > 0)
            {
                IReadOnlyList<SmartObjectCandidate> found = SmartObjectRegistry.FindCandidates(transform.position, playableActivityIds);
                for (int i = 0; i < found.Count; i++)
                {
                    SmartObjectCandidate candidate = found[i];
                    probeTargets.Add(candidate);
                    probeCandidates.Add(new PlayerInteractionCandidate(
                        candidate.Object.ObjectId,
                        candidate.Slot.SlotId,
                        candidate.Slot.Approach.position,
                        candidate.Slot.State == InteractionSlotState.Available));
                }
            }

            int index = PlayerInteractionSelector.Select(transform.position, transform.forward, range, probeCandidates, targetObjectId, targetSlotId);
            if (index < 0)
            {
                ClearTarget();
                return;
            }

            target = probeTargets[index];
            targetObjectId = target.Object.ObjectId;
            targetSlotId = target.Slot.SlotId;
            hasTarget = true;
        }

        private bool BeginApproach()
        {
            if (!SmartObjectRegistry.TryReserve(target.Object, target.Slot.SlotId, target.ActivityId, reservationOwner, out ReservationHandle reserved, out _))
            {
                ClearTarget();
                return false;
            }

            handle = reserved;
            hasHandle = true;
            active = target;
            controlWasEnabled = player.ControlEnabled;
            player.ControlEnabled = false;
            player.SetMoveInput(Vector2.zero);
            phaseTimer = 0f;
            expectedPosition = transform.position;
            state = PlayerInteractionState.Approaching;
            return true;
        }

        private void UpdateApproach()
        {
            if (!IsHandleValid()) { Cancel(); return; }

            phaseTimer += Time.deltaTime;
            Transform approach = active.Slot.Approach;
            if (phaseTimer > approachTimeout || approach == null || player.Body == null)
            {
                Cancel();
                return;
            }

            Vector3 offset = approach.position - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance <= arriveDistance)
            {
                BeginEntering();
                return;
            }

            Vector3 direction = offset / distance;
            float step = Mathf.Min(distance, player.MoveSpeed * Time.deltaTime);
            player.Body.Move(direction * step);
            if (animator != null)
            {
                animator.SetBool(WalkingHash, true);
                animator.SetFloat(WalkRateHash, 1f);
            }
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                Quaternion.LookRotation(direction, Vector3.up),
                turnSpeed * Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (!sitAnimationStarted || animator == null || !SeatedHands.IsSitting(animator)) return;
            seatedHands ??= new SeatedHands(animator, thighTop);
            seatedHands.Apply();
        }

        private void BeginEntering()
        {
            Transform pose = active.Slot.Pose;
            if (pose == null || !handle.TryOccupy())
            {
                Cancel();
                return;
            }

            TakeSeat(pose.position, pose.rotation);
        }

        private void TakeSeat(Vector3 feet, Quaternion facing)
        {
            // A capsula do jogador sobrepoe o colisor do banco na pose e o CharacterController a empurraria para fora;
            // enquanto sentado o corpo fica desligado (Tick ignora body desabilitado) e o personagem e posicionado pela pose.
            bodyDisabledByInteraction = true;
            player.Body.enabled = false;
            player.ResetTo(feet, facing);
            expectedPosition = transform.position;
            sitAnimationStarted = PlayState(SittingIdleLoop, blendDuration);
            if (!sitAnimationStarted && !missingSitStateWarned)
            {
                missingSitStateWarned = true;
                Debug.LogWarning("Estado 'Base Layer.Sitting_Idle_Loop' ausente no Animator do jogador; a pose fica estatica.", this);
            }

            phaseTimer = 0f;
            state = PlayerInteractionState.Entering;
        }

        private void UpdateEntering()
        {
            if (!IsHandleValid()) { Cancel(); return; }

            phaseTimer += Time.deltaTime;
            if (phaseTimer >= blendDuration)
                state = PlayerInteractionState.InUse;
        }

        private void BeginLeaving()
        {
            if (sitAnimationStarted) PlayState(SittingExit, blendDuration);
            phaseTimer = 0f;
            state = PlayerInteractionState.Leaving;
        }

        private void UpdateLeaving()
        {
            phaseTimer += Time.deltaTime;
            if (phaseTimer < exitDuration) return;

            Transform approach = active.Slot != null ? active.Slot.Approach : null;
            if (freeSeat) player.ResetTo(standAt, transform.rotation);
            else if (approach != null) player.ResetTo(approach.position, transform.rotation);
            Finish();
        }

        private void Finish()
        {
            ReleaseAll();
            RestoreControl();
            if (sitAnimationStarted) PlayState(IdleState, blendDuration);
            sitAnimationStarted = false;
            state = PlayerInteractionState.Idle;
        }

        private void Cancel()
        {
            Finish();
        }

        private void ReleaseAll()
        {
            if (hasHandle) handle.Release();
            hasHandle = false;
            freeSeat = false;
            active = default;
        }

        private void RestoreControl()
        {
            if (player == null) return;
            if (bodyDisabledByInteraction)
            {
                bodyDisabledByInteraction = false;
                if (player.Body != null) player.Body.enabled = true;
            }
            player.SetMoveInput(Vector2.zero);
            // A sessao e dona do controle: respeita modal, foco e captura atuais em vez do valor salvo.
            player.ControlEnabled = session != null
                ? session.IsCaptured && !session.IsModalOpen && session.HasFocus
                : controlWasEnabled;
        }

        private bool IsHandleValid() => freeSeat || hasHandle && handle.IsValid;

        private bool Teleported()
        {
            Vector3 delta = transform.position - expectedPosition;
            delta.y = 0f;
            return delta.sqrMagnitude > teleportTolerance * teleportTolerance;
        }

        private bool PlayState(int stateHash, float fade)
        {
            if (animator == null || !animator.HasState(0, stateHash)) return false;
            animator.CrossFadeInFixedTime(stateHash, fade);
            return true;
        }

        private void ClearTarget()
        {
            hasTarget = false;
            target = default;
            targetObjectId = null;
            targetSlotId = null;
        }

        private void OnDisable()
        {
            if (state != PlayerInteractionState.Idle)
            {
                ReleaseAll();
                RestoreControl();
            }
            state = PlayerInteractionState.Idle;
            sitAnimationStarted = false;
            ClearTarget();
        }
    }
}
