using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Freyja.Prototype.Cinematics
{
    /// <summary>
    /// Cópia visual de um personagem dentro de uma cinematic: gestos por cima do Animator, giro e olhar da cabeça.
    /// Só existe enquanto a cena toca.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CinematicActor : MonoBehaviour
    {
        private const float Blend = .25f;
        private const float MaxYaw = 70f, MaxPitch = 30f;

        private Animator animator;
        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private AnimationClipPlayable gesture;
        private float gestureLeft, gestureLength, gestureWeight;
        private bool gestureLoop;

        private float yawFrom, yawTo, turnTime, turnSeconds;
        private Transform head, neck;
        private Transform lookRole;
        private Vector3 lookPoint;
        private bool looking;
        private float lookWeight;

        public Transform Head => head != null ? head : transform;

        public void Init(Animator source)
        {
            animator = source;
            yawFrom = yawTo = transform.eulerAngles.y;
            if (animator == null) return;
            if (animator.isHuman)
            {
                head = animator.GetBoneTransform(HumanBodyBones.Head);
                neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            }
            if (animator.runtimeAnimatorController == null) return;
            graph = PlayableGraph.Create("Cinemática " + name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "Ator", animator);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            var controller = AnimatorControllerPlayable.Create(graph, animator.runtimeAnimatorController);
            graph.Connect(controller, 0, mixer, 0);
            mixer.SetInputWeight(0, 1f);
            output.SetSourcePlayable(mixer);
            graph.Play();
        }

        public void Gesture(AnimationClip clip, bool loop, float seconds, float speed = 1f)
        {
            if (clip == null || !graph.IsValid()) return;
            if (gesture.IsValid())
            {
                graph.Disconnect(mixer, 1);
                gesture.Destroy();
            }
            gesture = AnimationClipPlayable.Create(graph, clip);
            gesture.SetApplyFootIK(false);
            gesture.SetApplyPlayableIK(false);
            speed = speed > 0f ? speed : 1f;
            gesture.SetSpeed(speed);
            graph.Connect(gesture, 0, mixer, 1);
            gestureLoop = loop;
            gestureLength = clip.length;
            gestureLeft = seconds > 0f ? seconds : clip.length / speed;
            // Sem laço, o gesto congela no último quadro enquanto a mistura volta para a animação de base.
            if (!loop) gesture.SetDuration(clip.length);
        }

        public void Turn(float yaw, float seconds)
        {
            yawFrom = transform.eulerAngles.y;
            yawTo = yawFrom + Mathf.DeltaAngle(yawFrom, yaw);
            turnSeconds = Mathf.Max(seconds, .01f);
            turnTime = 0f;
        }

        public void Look(Transform role, Vector3 point)
        {
            lookRole = role;
            lookPoint = point;
            looking = role != null || point != Vector3.zero;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (turnTime < turnSeconds)
            {
                turnTime += dt;
                float yaw = Mathf.Lerp(yawFrom, yawTo, Mathf.SmoothStep(0f, 1f, turnTime / turnSeconds));
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }

            if (gesture.IsValid())
            {
                gestureLeft -= dt;
                if (gestureLoop && gesture.GetTime() >= gestureLength) gesture.SetTime(gesture.GetTime() % gestureLength);
                float target = gestureLeft > 0f ? 1f : 0f;
                gestureWeight = Mathf.MoveTowards(gestureWeight, target, dt / Blend);
                mixer.SetInputWeight(0, 1f - gestureWeight);
                mixer.SetInputWeight(1, gestureWeight);
                if (gestureLeft <= 0f && gestureWeight <= 0f)
                {
                    graph.Disconnect(mixer, 1);
                    gesture.Destroy();
                }
            }

            lookWeight = Mathf.MoveTowards(lookWeight, looking ? 1f : 0f, dt / .4f);
        }

        // Depois da animação: a cabeça e o pescoço dividem o giro até o alvo, dentro de limites naturais.
        private void LateUpdate()
        {
            if (head == null || lookWeight <= 0f) return;
            Vector3 target = lookRole != null
                ? (lookRole.GetComponent<CinematicActor>() is { } other ? other.Head.position : lookRole.position + Vector3.up * 1.5f)
                : lookPoint;
            Vector3 direction = target - head.position;
            if (direction.sqrMagnitude < .01f) return;
            Vector3 local = Quaternion.Inverse(transform.rotation) * direction.normalized;
            float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -MaxYaw, MaxYaw);
            float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(local.y, -1f, 1f)) * Mathf.Rad2Deg, -MaxPitch, MaxPitch);
            Quaternion turn = transform.rotation * Quaternion.Euler(pitch, yaw, 0f) * Quaternion.Inverse(transform.rotation);
            if (neck != null) neck.rotation = Quaternion.Slerp(Quaternion.identity, turn, .4f * lookWeight) * neck.rotation;
            Quaternion rest = neck != null ? Quaternion.Slerp(Quaternion.identity, turn, .6f) : turn;
            head.rotation = Quaternion.Slerp(Quaternion.identity, rest, lookWeight) * head.rotation;
        }

        private void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
