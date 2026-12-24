using Freyja.NpcAnimation;
using UnityEngine;

namespace Freyja.Prototype
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(IslandWaypointWalker))]
    public sealed class NpcAnimationDriver : MonoBehaviour
    {
        [SerializeField] private NpcAnimationProfile profile;
        [SerializeField] private IslandWaypointWalker walker;
        [SerializeField] private Animator animator;

        private int speedParameterHash;
        private bool ready;
        private bool errorReported;
        private bool animationOperationActive;
        // Quem segue Nilo (spec 244) anda bem mais rápido que a rotina. A passada é a dele: andar a 1,6 m/s e correr a 6.
        private const float WalkBlend = 1.35f, RunBlend = 2.5f, WalkPace = 1.6f, RunPace = 6f;
        private const float RunAbove = 3.7f, WalkBelow = 3.3f;
        private bool running, paced;

        public float EffectiveSpeed { get; private set; }
        public string InitializationError { get; private set; }
        internal bool IsPerformingAction => animationOperationActive;

        private void Awake()
        {
            if (walker == null) walker = GetComponent<IslandWaypointWalker>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        private void OnEnable() => Initialize();

        private void OnDisable()
        {
            EffectiveSpeed = 0f;
            animationOperationActive = false;
        }

        private void Update()
        {
            if (!ready || animationOperationActive || walker == null || animator == null || !animator.isActiveAndEnabled) return;
            if (walker.Following)
            {
                MatchPace();
                return;
            }
            ReleasePace();
            EffectiveSpeed = NpcAnimationProfile.ResolveLocomotionSpeed(
                walker.IsLocomoting,
                walker.IsPathPending,
                walker.Velocity.magnitude,
                profile.StopThreshold);
            animator.SetFloat(speedParameterHash, EffectiveSpeed, profile.DampingSeconds, Time.deltaTime);
        }

        // O clipe acelera junto com o corpo, para o pé não deslizar.
        private void MatchPace()
        {
            paced = true;
            float speed = walker.Velocity.magnitude;
            EffectiveSpeed = speed > profile.StopThreshold ? speed : 0f;
            running = speed > (running ? WalkBelow : RunAbove);
            animator.speed = EffectiveSpeed <= 0f ? 1f : Mathf.Clamp(speed / (running ? RunPace : WalkPace), .6f, 2f);
            animator.SetFloat(speedParameterHash, EffectiveSpeed <= 0f ? 0f : running ? RunBlend : WalkBlend,
                profile.DampingSeconds, Time.deltaTime);
        }

        private void ReleasePace()
        {
            if (!paced) return;
            paced = running = false;
            if (animator != null) animator.speed = 1f;
        }

        public void SetAnimationOperationActive(bool active)
        {
            ReleasePace();
            animationOperationActive = active;
            if (ready && animator != null && animator.isActiveAndEnabled && active)
            {
                EffectiveSpeed = 0f;
                animator.SetFloat(speedParameterHash, 0f);
            }
        }

        private void Initialize()
        {
            ready = false;
            InitializationError = null;
            if (walker == null) { Fail("animation_walker_missing"); return; }
            if (animator == null) { Fail("animator_unavailable"); return; }

            // The walker/NavMeshAgent owns root translation during travel.
            animator.applyRootMotion = false;
            if (profile == null) profile = NpcAnimationProfile.LoadSharedDefault();
            if (profile == null) { Fail("animation_profile_missing"); return; }
            if (profile.MotionController != null)
                animator.runtimeAnimatorController = profile.MotionController;
            string validationError = profile.ValidateLocomotion(animator);
            if (validationError != null) { Fail(validationError); return; }

            speedParameterHash = Animator.StringToHash(profile.LocomotionSpeedParameter);
            ready = true;
            errorReported = false;
        }

        private void Fail(string reason)
        {
            InitializationError = reason;
            if (errorReported) return;
            errorReported = true;
            Debug.LogError("NPC animation driver: " + reason, this);
        }
    }
}
