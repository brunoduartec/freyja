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
        [Tooltip("No topo da borda ou do banco. X para fora do corpo: para onde os dedos se dobram.")]
        [SerializeField] private Transform leftGrip;
        [SerializeField] private Transform rightGrip;
        [SerializeField] private AnimationClip sitting;
        [SerializeField] private AnimationClip walking;
        [SerializeField] private Vector3 feet = new Vector3(.13f, -.24f, .5f);
        [Tooltip("Altura do punho sobre o eixo da coxa e recuo da mão em relação ao joelho, em metros.")]
        [SerializeField, Range(0f, .2f)] private float thighHeight = .095f, kneeInset = .02f;
        [Tooltip("Altura do punho sobre a borda do bote, em metros.")]
        [SerializeField, Range(0f, .1f)] private float gripHeight = .03f;
        [SerializeField, Range(0f, 45f)] private float braceLean = 24f;
        [Tooltip("Metros por segundo do passo no clipe, medidos neste corpo. Evita pés deslizando.")]
        [SerializeField, Min(.1f)] private float strideSpeed = .8f;

        private PlayableGraph graph;
        private AnimationClipPlayable playable;
        private float walkSpeed;
        private bool seated;
        private float duck;
        private Transform sleepingBoat;
        private float berthSide, sleepBlend;
        private float seed;

        /// <summary>0: tranquilo, mãos nos joelhos. 1: agarrado à borda.</summary>
        public float Brace { get; set; }

        /// <summary>Remo no colo: +Z do objeto aponta para a pá. Nulo: mãos no banco ou na borda.</summary>
        public Transform Oar { get; set; }
        /// <summary>Onde cada mão pega o cabo, em metros a partir da origem do remo.</summary>
        public float LeftGrasp { get; set; }
        public float RightGrasp { get; set; }
        /// <summary>1: a mão está no cabo. 0: escapou.</summary>
        public float LeftHold { get; set; }
        public float RightHold { get; set; }
        /// <summary>Ponto que a mão esquerda tenta alcançar, e com quanta vontade.</summary>
        public Vector3 Grab { get; set; }
        public float Reaching { get; set; }
        /// <summary>Tronco: para a frente e para bombordo, em graus.</summary>
        public Vector2 Sway { get; set; }
        /// <summary>Quanto o quadril escorrega no banco, em metros no eixo do assento.</summary>
        public Vector3 Shift { get; set; }
        /// <summary>Para onde olhar, e quanto.</summary>
        public Vector3 Gaze { get; set; }
        public float Attention { get; set; }

        internal void PrepareSeat(Transform boat, Vector3 position)
        {
            seat.SetPositionAndRotation(boat.TransformPoint(position), boat.rotation);
            feet = new Vector3(.125f, .29f - position.y, .375f);
            // Só quem está no canto alcança a borda. As outras mãos se firmam no banco.
            void Grip(Transform grip, float side)
            {
                bool rail = position.x * side > .3f;
                Vector3 point = rail ? new Vector3(side * 1.08f, .84f, position.z + .17f)
                    : position + new Vector3(.34f * side, -.086f, .12f);
                grip.SetPositionAndRotation(boat.TransformPoint(point), boat.rotation);
            }
            Grip(leftGrip, -1);
            Grip(rightGrip, 1);
        }

        public void Sit()
        {
            sleepingBoat = null;
            duck = Attention = Reaching = 0f;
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

        // A cabine é baixa. O caminho acompanha o convés, inclusive quando o casco oscila.
        internal void StepAt(Vector3 point, Quaternion rotation, float pace, float crouch)
        {
            sleepingBoat = null;
            if (seated || !graph.IsValid()) Walk(0f);
            playable.SetSpeed(pace / strideSpeed);
            transform.SetPositionAndRotation(point, rotation);
            duck = crouch;
        }

        internal void RestOnBerth(Transform boat, float side, float blend)
        {
            StepAt(boat.TransformPoint(side, .63f, 1.52f), boat.rotation, 0f, 0f);
            playable.SetTime(0);
            sleepingBoat = boat;
            berthSide = side;
            sleepBlend = blend;
            CabinBoat.LieDown(animator, boat, side, blend);
        }

        internal void ReachFor(Vector3 point, float amount)
        {
            Transform shoulder = Bone(HumanBodyBones.RightUpperArm);
            Vector3 way = (point - shoulder.position).normalized;
            Pose(false, point - way * .065f, way, seat.up, seat.right - seat.up, amount, 12f, 18f);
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
            if (!graph.IsValid()) return;
            if (sleepingBoat != null)
            {
                CabinBoat.LieDown(animator, sleepingBoat, berthSide, sleepBlend);
                return;
            }
            if (!seated)
            {
                if (duck > 0f)
                {
                    Transform hips = Bone(HumanBodyBones.Hips);
                    hips.position -= transform.up * (.21f * duck);
                    Transform back = Bone(HumanBodyBones.Spine);
                    back.rotation = Quaternion.AngleAxis(59f * duck, transform.right) * back.rotation;
                }
                return;
            }
            float time = Time.time + seed;
            transform.rotation = seat.rotation;
            transform.position += seat.TransformPoint(Shift) - Bone(HumanBodyBones.Hips).position;

            Vector3 right = seat.right, forward = seat.forward;
            float jolt = Mathf.PerlinNoise(time * 1.7f, seed) - .5f;
            float roll = Mathf.PerlinNoise(seed, time * 1.3f) - .5f;
            // O corpo tenta ficar de pé em relação ao mundo enquanto o bote inclina.
            float counter = Mathf.Asin(Mathf.Clamp(right.y, -1f, 1f)) * Mathf.Rad2Deg;
            Quaternion torso = Quaternion.AngleAxis(Mathf.Lerp(3f, braceLean + jolt * 16f, Brace) + Sway.x, right) *
                               Quaternion.AngleAxis(roll * Mathf.Lerp(3f, 16f, Brace) - counter * .6f + Sway.y, forward);
            Transform spine = Bone(HumanBodyBones.Spine);
            spine.rotation = torso * spine.rotation;
            Transform head = Bone(HumanBodyBones.Head);
            float glance = (Mathf.PerlinNoise(time * .35f, seed + 3f) - .5f) * Mathf.Lerp(70f, 40f, Brace);
            head.rotation = Quaternion.AngleAxis(glance, seat.up) *
                            Quaternion.AngleAxis(Mathf.Lerp(-3f, -braceLean * .45f, Brace), right) * head.rotation;
            if (Attention > 0f) Watch(head);

            PlaceLeg(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, -1f);
            PlaceLeg(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 1f);
            PlaceArm(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
                HumanBodyBones.LeftLowerLeg, leftGrip, -1f);
            PlaceArm(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
                HumanBodyBones.RightLowerLeg, rightGrip, 1f);
            if (Oar != null)
            {
                HoldOar(true, LeftGrasp, LeftHold);
                HoldOar(false, RightGrasp, RightHold);
            }
            if (Reaching > 0f) Stretch();
        }

        // O pescoço leva um terço do giro. O rosto não passa de 75° para o lado.
        private void Watch(Transform head)
        {
            Transform neck = Bone(HumanBodyBones.Neck);
            Vector3 way = Quaternion.Inverse(seat.rotation) * (Gaze - head.position);
            float yaw = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -75f, 75f);
            float pitch = Mathf.Clamp(-Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -25f, 30f);
            Vector3 face = seat.rotation * Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
            // A cabeça já está inclinada com o tronco: a referência é para onde o rosto aponta agora.
            Vector3 now = Quaternion.AngleAxis(90f, seat.right) * Vector3.ProjectOnPlane(head.position - neck.position, seat.right).normalized;
            Quaternion turn = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(now, face), Attention);
            if (neck != null) neck.rotation = Quaternion.Slerp(Quaternion.identity, turn, .33f) * neck.rotation;
            head.rotation = Quaternion.Slerp(Quaternion.identity, turn, neck != null ? .67f : 1f) * head.rotation;
        }

        // Palma por cima do cabo, dedos fechados à frente e em volta dele.
        private void HoldOar(bool left, float along, float weight)
        {
            if (weight <= .001f) return;
            Vector3 shaft = Oar.forward, point = Oar.position + shaft * along;
            Vector3 up = Vector3.ProjectOnPlane(seat.up, shaft).normalized;
            Vector3 fingers = (Vector3.ProjectOnPlane(seat.forward, shaft).normalized - up * .35f).normalized;
            Vector3 back = Vector3.ProjectOnPlane(up, fingers).normalized;
            float side = left ? -1f : 1f;
            Pose(left, point + up * .034f - fingers * (HandPose.Palm(animator, left) * .92f), fingers, back,
                seat.right * (side * .7f) - seat.up - seat.forward * .25f, weight, 52f, 58f);
        }

        // Braço esticado para o que o mar levou: palma para baixo e dedos abertos.
        private void Stretch()
        {
            Transform shoulder = Bone(HumanBodyBones.LeftUpperArm);
            Vector3 way = (Grab - shoulder.position).normalized;
            float length = Vector3.Distance(shoulder.position, Bone(HumanBodyBones.LeftLowerArm).position) +
                Vector3.Distance(Bone(HumanBodyBones.LeftLowerArm).position, Bone(HumanBodyBones.LeftHand).position);
            Vector3 goal = shoulder.position + way * Mathf.Min(length * .97f, Vector3.Distance(Grab, shoulder.position));
            Pose(true, goal, way, Vector3.ProjectOnPlane(seat.up, way).normalized, seat.up * -.4f - seat.right, Reaching, 7f, 12f);
        }

        private void Pose(bool left, Vector3 goal, Vector3 fingers, Vector3 back, Vector3 pole, float weight, float knuckle, float joints)
        {
            Transform hand = Bone(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            Transform elbow = hand.parent, arm = Bone(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            Quaternion a = arm.localRotation, e = elbow.localRotation, h = hand.localRotation;
            HandPose.Reach(arm, elbow, hand, goal, pole);
            HandPose.Turn(animator, left, fingers, back);
            arm.localRotation = Quaternion.Slerp(a, arm.localRotation, weight);
            elbow.localRotation = Quaternion.Slerp(e, elbow.localRotation, weight);
            hand.localRotation = Quaternion.Slerp(h, hand.localRotation, weight);
            HandPose.Curl(animator, left, (knuckle - 30f * Brace) * weight, (joints - 38f * Brace) * weight);
        }

        private void PlaceLeg(HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones foot, float side)
        {
            Transform sole = Bone(foot);
            Quaternion flat = sole.rotation;
            Vector3 target = seat.TransformPoint(new Vector3(feet.x * side, feet.y, feet.z));
            HandPose.Reach(Bone(upper), Bone(lower), sole, target, seat.up + seat.forward * .3f + seat.right * (side * .12f));
            sole.rotation = flat;
        }

        // Joelho: palma sobre a coxa, dedos para a frente. Borda: palma no topo, dedos dobrados por fora do casco.
        private void PlaceArm(HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones hand, HumanBodyBones knee,
            Transform grip, float side)
        {
            bool left = side < 0f;
            Transform wrist = Bone(hand);
            Transform index = Bone(left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
            Vector3 up = seat.up, outward = seat.right * side;
            float palm = HandPose.Palm(animator, left);

            Vector3 kneeJoint = Bone(knee).position;
            Vector3 thigh = (kneeJoint - Bone(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg).position).normalized;
            Vector3 thighTop = Vector3.ProjectOnPlane(up, thigh).normalized;
            Vector3 restFingers = (thigh - outward * .12f - thighTop * .12f).normalized;
            Vector3 rest = kneeJoint - thigh * (palm + kneeInset) + thighTop * thighHeight;

            Vector3 gripFingers = (grip.right * side - grip.up * .45f + grip.forward * .15f).normalized;
            Vector3 hold = grip.position - gripFingers * palm + grip.up * gripHeight;

            HandPose.Reach(Bone(upper), Bone(lower), wrist, Vector3.Lerp(rest, hold, Brace), outward - seat.forward * .5f - up * .4f);

            Quaternion pose = Quaternion.Slerp(Quaternion.LookRotation(restFingers, thighTop),
                Quaternion.LookRotation(gripFingers, grip.up), Brace);
            HandPose.Turn(animator, left, pose * Vector3.forward, pose * Vector3.up);
            HandPose.Curl(animator, left, Mathf.Lerp(6f, 30f, Brace), Mathf.Lerp(8f, 38f, Brace));
            // O polegar acompanha a borda por cima; apontado para baixo, furava o casco.
            Transform thumb = Bone(left ? HumanBodyBones.LeftThumbProximal : HumanBodyBones.RightThumbProximal);
            Transform thumbTip = Bone(left ? HumanBodyBones.LeftThumbDistal : HumanBodyBones.RightThumbDistal);
            if (thumb == null || thumbTip == null) return;
            Vector3 along = (index.position - wrist.position).normalized;
            Quaternion lift = Quaternion.FromToRotation(thumbTip.position - thumb.position,
                along + Vector3.Cross(along, up) * (side * .45f));
            thumb.rotation = Quaternion.Slerp(Quaternion.identity, lift, Brace) * thumb.rotation;
        }
    }
}
