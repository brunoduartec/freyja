using Freyja.NpcScheduling.Unity;
using Freyja.Studio.Actions;
using UnityEngine;

namespace Freyja.Prototype
{
    public sealed class ShopkeeperRoutine : MonoBehaviour
    {
        private static readonly int Walking = Animator.StringToHash("Walking");
        private static readonly int WalkRate = Animator.StringToHash("WalkRate");

        [SerializeField] private Animator animator;
        [SerializeField] private Vector3 counterEnd;
        [SerializeField, Min(0.1f)] private float speed = 0.85f;
        [SerializeField, Min(0f)] private float pauseSeconds = 3f;

        private Vector3 counterStart;
        private Quaternion restRotation;
        private float pauseRemaining;
        private bool towardEnd = true;
        private bool held;
        private NpcAnimatorBindings service;
        private StudioAction serve;
        private const string ServiceToken = "bento_counter";
        private void OnDisable() => StopServing();

        private void StopServing()
        {
            if (service && service.ActionState == "running") service.CancelAction(ServiceToken);
        }

        // Para atrás do balcão enquanto conversa.
        public void SetHeld(bool value)
        {
            held = value;
            if (held) StopServing();
            if (held && animator != null) animator.SetBool(Walking, false);
        }

        private void Start()
        {
            if (animator == null || (counterEnd - transform.position).sqrMagnitude < 0.01f)
            {
                enabled = false;
                return;
            }

            var library = FindFirstObjectByType<NpcUnityActivityPorts>()?.Library;
            serve = library ? library.Find("c7fa6459-730d-439a-8311-b1f2eb2fdaf3") : null;
            if (serve)
            {
                service = gameObject.AddComponent<NpcAnimatorBindings>();
                service.BindAnimator(animator);
            }
            var counter = GameObject.Find("Vida_Pao");
            if (counter)
            {
                var anchor = counter.transform;
                var center = anchor.position - anchor.forward * .57f;
                transform.SetPositionAndRotation(center - anchor.right * .65f, anchor.rotation);
                counterEnd = center + anchor.right * .65f;
            }
            counterStart = transform.position;
            restRotation = transform.rotation;
            pauseRemaining = pauseSeconds;
            animator.SetFloat(WalkRate, speed / 1.6f);
        }

        private void Update()
        {
            if (held) return;
            float dt = Time.deltaTime;
            if (pauseRemaining > 0f)
            {
                if (serve && service.ActionState != "running" && !service.TryBeginAction(serve, ServiceToken, out _))
                    serve = null;
                pauseRemaining -= dt;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, restRotation, 150f * dt);
                return;
            }

            StopServing();
            Vector3 destination = towardEnd ? counterEnd : counterStart;
            Vector3 direction = Vector3.ProjectOnPlane(destination - transform.position, Vector3.up);
            if (direction.sqrMagnitude > 0.0001f)
            {
                Quaternion heading = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, heading, 150f * dt);
                if (Quaternion.Angle(transform.rotation, heading) > 12f)
                    return;
            }

            animator.SetBool(Walking, true);
            transform.position = Vector3.MoveTowards(transform.position, destination, speed * dt);
            if (transform.position != destination)
                return;

            animator.SetBool(Walking, false);
            towardEnd = !towardEnd;
            pauseRemaining = pauseSeconds;
        }
    }
}
