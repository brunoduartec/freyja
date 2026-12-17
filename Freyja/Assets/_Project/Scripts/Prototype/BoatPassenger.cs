using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Freyja.Prototype
{
    /// <summary>
    /// Figurante da abertura (spec 222): sentado no bote, com pés no fundo e mãos nos joelhos ou na borda,
    /// ou andando no píer. Só existe durante a cena; não é o morador nem o jogador.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BoatPassenger : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [Tooltip("Onde fica o quadril. Para a frente: a proa.")]
        [SerializeField] private Transform seat;
        [SerializeField] private Transform leftGrip;
        [SerializeField] private Transform rightGrip;
        [SerializeField] private AnimationClip sitting;
        [SerializeField] private AnimationClip walking;
        [SerializeField] private Vector3 feet = new Vector3(.13f, -.24f, .5f);
        [SerializeField, Range(0f, 45f)] private float braceLean = 24f;
        [Tooltip("Metros por segundo do passo no clipe, medidos neste corpo. Evita pés deslizando.")]
        [SerializeField, Min(.1f)] private float strideSpeed = .8f;

        private PlayableGraph graph;
        private AnimationClipPlayable playable;
        private float walkSpeed;
        private bool seated;
        private float seed;

        /// <summary>0: tranquilo, mãos nos joelhos. 1: agarrado à borda.</summary>
        public float Brace { get; set; }

        public void Sit()
        {
            seated = true;
            Loop(sitting);
        }

        public void Walk(float metersPerSecond)
        {
            seated = false;
            walkSpeed = metersPerSecond;
            Loop(walking);
            playable.SetSpeed(metersPerSecond / strideSpeed);
        }

        // O clipe de caminhada não é importado como repetição: sem voltar ao início, as pernas congelam.
        private void Update()
        {
            if (!graph.IsValid()) return;
            double length = playable.GetAnimationClip().length;
            if (playable.GetTime() >= length) playable.SetTime(playable.GetTime() % length);
            if (!seated) transform.position += transform.forward * (walkSpeed * Time.deltaTime);
        }

        private void Loop(AnimationClip clip)
        {
            Stop();
            seed = transform.GetSiblingIndex() * 7.3f;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create(name);
            playable = AnimationClipPlayable.Create(graph, clip);
            playable.SetApplyFootIK(false);
            playable.SetTime(seed % clip.length);
            AnimationPlayableOutput.Create(graph, "Corpo", animator).SetSourcePlayable(playable);
            graph.Play();
        }

        public void Stop()
        {
            if (graph.IsValid()) graph.Destroy();
        }

        private void OnDisable() => Stop();

        private Transform Bone(HumanBodyBones bone) => animator.GetBoneTransform(bone);

        // Depois do Animator: ele reescreve os ossos a cada quadro, então nada se acumula.
        private void LateUpdate()
        {
            if (!seated || !graph.IsValid()) return;
            float time = Time.time + seed;
            transform.rotation = seat.rotation;
            transform.position += seat.position - Bone(HumanBodyBones.Hips).position;

            Vector3 right = seat.right, forward = seat.forward;
            float jolt = Mathf.PerlinNoise(time * 1.7f, seed) - .5f;
            float roll = Mathf.PerlinNoise(seed, time * 1.3f) - .5f;
            // O corpo tenta ficar de pé em relação ao mundo enquanto o bote inclina.
            float counter = Mathf.Asin(Mathf.Clamp(right.y, -1f, 1f)) * Mathf.Rad2Deg;
            Quaternion torso = Quaternion.AngleAxis(Mathf.Lerp(3f, braceLean + jolt * 16f, Brace), right) *
                               Quaternion.AngleAxis(roll * Mathf.Lerp(3f, 16f, Brace) - counter * .6f, forward);
            Transform spine = Bone(HumanBodyBones.Spine);
            spine.rotation = torso * spine.rotation;
            Transform head = Bone(HumanBodyBones.Head);
            float glance = (Mathf.PerlinNoise(time * .35f, seed + 3f) - .5f) * Mathf.Lerp(70f, 40f, Brace);
            head.rotation = Quaternion.AngleAxis(glance, seat.up) *
                            Quaternion.AngleAxis(Mathf.Lerp(-3f, -braceLean * .45f, Brace), right) * head.rotation;

            PlaceLeg(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, -1f);
            PlaceLeg(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 1f);
            PlaceArm(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
                HumanBodyBones.LeftLowerLeg, leftGrip, -1f);
            PlaceArm(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
                HumanBodyBones.RightLowerLeg, rightGrip, 1f);
        }

        private void PlaceLeg(HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones foot, float side)
        {
            Transform sole = Bone(foot);
            Quaternion flat = sole.rotation;
            Vector3 target = seat.TransformPoint(new Vector3(feet.x * side, feet.y, feet.z));
            Reach(Bone(upper), Bone(lower), sole, target, seat.up + seat.forward * .3f + seat.right * (side * .12f));
            sole.rotation = flat;
        }

        private void PlaceArm(HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones hand, HumanBodyBones knee,
            Transform grip, float side)
        {
            Vector3 rest = Bone(knee).position + seat.up * .07f - seat.forward * .06f;
            Vector3 target = Vector3.Lerp(rest, grip.position, Brace);
            Reach(Bone(upper), Bone(lower), Bone(hand), target, seat.right * side - seat.forward * .5f - seat.up * .4f);
        }

        private static void Reach(Transform root, Transform middle, Transform tip, Vector3 target, Vector3 pole)
        {
            float first = Vector3.Distance(root.position, middle.position);
            float second = Vector3.Distance(middle.position, tip.position);
            Vector3 offset = target - root.position;
            float distance = Mathf.Clamp(offset.magnitude, Mathf.Abs(first - second) + .01f, first + second - .005f);
            Vector3 direction = offset.normalized;
            Vector3 end = root.position + direction * distance;
            float along = (first * first + distance * distance - second * second) / (2f * distance);
            float away = Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
            Vector3 joint = root.position + direction * along + Vector3.ProjectOnPlane(pole, direction).normalized * away;
            root.rotation = Quaternion.FromToRotation(middle.position - root.position, joint - root.position) * root.rotation;
            middle.rotation = Quaternion.FromToRotation(tip.position - middle.position, end - middle.position) * middle.rotation;
        }
    }
}
