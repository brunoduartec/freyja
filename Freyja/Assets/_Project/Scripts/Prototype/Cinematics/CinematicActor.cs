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
        private const float FoldCycle = 1.7f;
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
        private Transform leftHand, rightHand, held;
        private Vector3 heldOffset;
        private Quaternion heldRotation;
        private float foldTime, foldSeconds, foldWeight;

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
                leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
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

        /// <summary>Segura um objeto esticado entre as mãos (eixo X do objeto: da mão esquerda à direita).</summary>
        public void Hold(Transform item, Vector3 offset, Quaternion rotation, float foldFor = 0f)
        {
            foldTime = 0f;
            foldSeconds = foldFor;
            foldWeight = foldFor > 0f ? 1f : 0f;
            held = item;
            heldOffset = offset;
            heldRotation = rotation;
        }

        // Abre os braços para esticar o pano e junta as mãos para dobrá-lo, por cima do clipe que estiver tocando.
        private void Fold()
        {
            if (foldWeight <= 0f) return;
            foldTime += Time.deltaTime;
            if (foldTime >= foldSeconds) foldWeight = Mathf.MoveTowards(foldWeight, 0f, Time.deltaTime / .4f);
            float open = foldWeight * (.5f - .5f * Mathf.Cos(foldTime * 2f * Mathf.PI / FoldCycle));
            Vector3 lift = Vector3.up * (.14f * open), side = transform.right * (.26f * open);
            Reach(leftHand, leftHand.position + lift - side);
            Reach(rightHand, rightHand.position + lift + side);
        }

        // Ombro e cotovelo levam a mão até o alvo; o cotovelo continua no plano em que o clipe o deixou.
        private static void Reach(Transform hand, Vector3 target)
        {
            Transform elbow = hand.parent, shoulder = elbow.parent;
            Quaternion grip = hand.rotation;
            float upper = Vector3.Distance(shoulder.position, elbow.position), lower = Vector3.Distance(elbow.position, hand.position);
            float reach = Mathf.Clamp(Vector3.Distance(shoulder.position, target), Mathf.Abs(upper - lower) + .01f, upper + lower - .01f);
            Vector3 toElbow = elbow.position - shoulder.position, toHand = hand.position - shoulder.position;
            Vector3 axis = Vector3.Cross(toHand, toElbow);
            if (axis.sqrMagnitude < 1e-6f) return;
            float wanted = Mathf.Acos(Mathf.Clamp((upper * upper + lower * lower - reach * reach) / (2f * upper * lower), -1f, 1f)) * Mathf.Rad2Deg;
            float bend = Vector3.Angle(-toElbow, hand.position - elbow.position);
            elbow.rotation = Quaternion.AngleAxis(wanted - bend, axis) * elbow.rotation;
            shoulder.rotation = Quaternion.FromToRotation(hand.position - shoulder.position, target - shoulder.position) * shoulder.rotation;
            hand.rotation = grip;
        }

        private void Carry()
        {
            if (held == null || leftHand == null || rightHand == null) return;
            Fold();
            Vector3 across = Vector3.ProjectOnPlane(rightHand.position - leftHand.position, Vector3.up);
            // Mãos quase juntas: a rede acompanha o corpo em vez de girar solta.
            Vector3 right = Vector3.Slerp(transform.right, across.normalized, Mathf.Clamp01(across.magnitude / .25f - .4f));
            Quaternion facing = Quaternion.LookRotation(Vector3.Cross(right, Vector3.up), Vector3.up);
            held.SetPositionAndRotation((leftHand.position + rightHand.position) * .5f + facing * heldOffset,
                facing * heldRotation);
            // Mãos que se juntam recolhem o pano; o objeto tem cerca de meio metro de largura.
            held.localScale = new Vector3(Mathf.Clamp(across.magnitude / .5f, .55f, 1.3f), 1f, 1f);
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
            TurnHead();
            Carry();
        }

        private void TurnHead()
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
