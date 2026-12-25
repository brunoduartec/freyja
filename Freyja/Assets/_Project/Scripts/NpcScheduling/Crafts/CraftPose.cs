using Freyja.Prototype;
using UnityEngine;

namespace Freyja.NpcScheduling.Unity
{
    /// <summary>
    /// Põe o corpo no gesto do ofício, sobre a pose que o Animator escreveu. Os alvos são pontos do mundo, então a mão
    /// chega ao trabalho em qualquer morador, alto ou baixo. Os pés ficam onde estavam.
    /// </summary>
    internal sealed class CraftPose
    {
        private const float ReachableArm = .975f, MaxAutoLean = 32f;
        // Da palma: o centro fica a esta fração da distância entre o punho e o dedo médio.
        private const float PalmCenter = .8f, PalmDepth = .28f;
        // O polegar vai para o lado, em graus, conforme a mão abre a partir daqui.
        private const float ThumbOpening = 50f, HalfOpen = .4f;
        // Do osso do quadril ao assento, e quanto o joelho pode ficar abaixo do quadril, em pernas e em metros.
        private const float SeatedHips = .115f, KneeDrop = .03f, KneeThickness = .17f;

        private readonly Animator animator;
        private readonly Transform hips, neck, head, leftToes, rightToes;
        private readonly Transform[] spine, moved;
        private readonly Quaternion[] before;
        private readonly Limb leftArm, rightArm;
        private readonly LegReach leftLeg, rightLeg;
        private readonly float[] hand = new float[CraftMotion.HandValues], other = new float[CraftMotion.HandValues], body = new float[6], look = new float[3], step = new float[5];
        private Transform actor;
        private Vector3 origin, hipsBefore;
        private bool applied;

        /// <summary>Frente e altura do assento a partir da pose do posto.</summary>
        internal Vector2 Seat { private get; set; }

        internal CraftPose(Animator animator)
        {
            this.animator = animator;
            hips = Bone(HumanBodyBones.Hips);
            neck = Bone(HumanBodyBones.Neck);
            head = Bone(HumanBodyBones.Head);
            leftToes = Bone(HumanBodyBones.LeftToes);
            rightToes = Bone(HumanBodyBones.RightToes);
            spine = System.Array.FindAll(new[] { Bone(HumanBodyBones.Spine), Bone(HumanBodyBones.Chest), Bone(HumanBodyBones.UpperChest) }, b => b);
            leftArm = new Limb(this, true);
            rightArm = new Limb(this, false);
            leftLeg = new LegReach(animator, true);
            rightLeg = new LegReach(animator, false);
            var all = new System.Collections.Generic.List<Transform> { hips, neck, head };
            all.AddRange(spine);
            leftArm.Collect(all);
            rightArm.Collect(all);
            leftLeg.Collect(all);
            rightLeg.Collect(all);
            for (var finger = HumanBodyBones.LeftThumbProximal; finger <= HumanBodyBones.RightLittleDistal; finger++) all.Add(Bone(finger));
            all.RemoveAll(b => !b);
            moved = all.ToArray();
            before = new Quaternion[moved.Length];
        }

        private Transform Bone(HumanBodyBones bone) => animator.GetBoneTransform(bone);

        /// <param name="work">Ponto de trabalho a partir da pose do posto, em metros.</param>
        internal void Apply(CraftMotion motion, Transform actor, Vector3 work, float time, float weight)
        {
            applied = weight > 0f;
            if (!applied) return;
            this.actor = actor;
            origin = actor.position + actor.rotation * work;
            for (int i = 0; i < moved.Length; i++) before[i] = moved[i].localRotation;
            hipsBefore = hips.localPosition;

            Quaternion headBefore = head ? head.rotation : Quaternion.identity;
            Quaternion neckBefore = neck ? neck.rotation : Quaternion.identity;
            Vector3 leftStart = leftLeg.Ankle, rightStart = rightLeg.Ankle, leftAnkle = leftStart, rightAnkle = rightStart;
            Quaternion leftSoleStart = leftLeg.Foot.rotation, rightSoleStart = rightLeg.Foot.rotation;
            Quaternion leftSole = leftSoleStart, rightSole = rightSoleStart;

            if (motion.sits) Sit(ref leftAnkle, ref rightAnkle);
            else if (motion.kneels) Kneel(ref leftAnkle, ref rightAnkle, ref leftSole, ref rightSole);

            bool lefty = motion.LeftHand != null, righty = motion.RightHand != null;
            motion.LeftHand?.Sample(time, hand);
            motion.RightHand?.Sample(time, other);
            if (motion.Body != null)
            {
                motion.Body.Sample(time, body);
                hips.position += actor.rotation * new Vector3(body[0], body[1], body[2]);
                Lean(body[3], body[4], body[5]);
            }
            if (lefty || righty) LeanToReach(lefty, righty);
            if (motion.Foot != null)
            {
                motion.Foot.Sample(time, step);
                Vector3 kick = actor.position + actor.rotation * new Vector3(step[0], step[1], step[2]);
                rightAnkle = Vector3.Lerp(rightAnkle, kick + Vector3.up * (rightAnkle.y - actor.position.y), step[4]);
                rightSole = Quaternion.AngleAxis(step[3] * step[4], actor.right) * rightSole;
            }
            if (!motion.keepsClip)
            {
                leftLeg.Reach(leftAnkle, actor.forward, leftSole);
                rightLeg.Reach(rightAnkle, actor.forward, rightSole);
            }
            if (motion.Look != null && head)
            {
                motion.Look.Sample(time, look);
                Look(origin + actor.rotation * new Vector3(look[0], look[1], look[2]), headBefore, neckBefore);
            }
            if (lefty) leftArm.Reach(hand);
            if (righty) rightArm.Reach(other);

            if (weight >= 1f) return;
            hips.localPosition = Vector3.Lerp(hipsBefore, hips.localPosition, weight);
            for (int i = 0; i < moved.Length; i++)
                moved[i].localRotation = Quaternion.Slerp(before[i], moved[i].localRotation, weight);
            if (motion.keepsClip) return;
            // O pé não desliza nem afunda enquanto o quadril ainda está descendo.
            leftLeg.Reach(Vector3.Lerp(leftStart, leftAnkle, weight), actor.forward, Quaternion.Slerp(leftSoleStart, leftSole, weight));
            rightLeg.Reach(Vector3.Lerp(rightStart, rightAnkle, weight), actor.forward, Quaternion.Slerp(rightSoleStart, rightSole, weight));
        }

        // O quadril pousa no assento e o pé vai para a frente do joelho. Criança em banco alto fica com o pé no ar.
        private void Sit(ref Vector3 leftAnkle, ref Vector3 rightAnkle)
        {
            Vector3 seat = actor.position + actor.rotation * new Vector3(0f, Seat.y + rightLeg.Length * SeatedHips, Seat.x);
            Vector3 way = seat - hips.position;
            MoveHips(way);
            leftAnkle = Rest(leftLeg, leftAnkle);
            rightAnkle = Rest(rightLeg, rightAnkle);
        }

        // Os dois joelhos no chão, com os pés apoiados nos dedos.
        private void Kneel(ref Vector3 leftAnkle, ref Vector3 rightAnkle, ref Quaternion leftSole, ref Quaternion rightSole)
        {
            Quaternion onToes = Quaternion.AngleAxis(52f, actor.right);
            float leftLift = ToeLift(leftLeg, leftToes, onToes), rightLift = ToeLift(rightLeg, rightToes, onToes);
            float thigh = leftLeg.Thigh, shin = leftLeg.Shin, above = hips.position.y - leftLeg.Hip.y;
            MoveHips(actor.position + Vector3.up * (thigh * .97f + shin * KneeThickness + above) - hips.position);
            Vector3 behind = -actor.forward * (shin * .86f);
            float low = shin * .36f;
            leftAnkle = actor.position + actor.right * Vector3.Dot(leftAnkle - actor.position, actor.right) + behind + Vector3.up * Mathf.Max(low, leftLift);
            rightAnkle = actor.position + actor.right * Vector3.Dot(rightAnkle - actor.position, actor.right) + behind + Vector3.up * Mathf.Max(low, rightLift);
            leftSole = onToes * leftSole;
            rightSole = onToes * rightSole;
        }

        // Altura do tornozelo com que a ponta do pé virado fica tão perto do chão quanto estava de pé.
        private float ToeLift(LegReach leg, Transform toes, Quaternion turn)
        {
            if (!toes) return 0f;
            return toes.position.y - actor.position.y - (turn * (toes.position - leg.Ankle)).y;
        }

        private void MoveHips(Vector3 way) => hips.position += way - actor.right * Vector3.Dot(way, actor.right);

        private Vector3 Rest(LegReach leg, Vector3 ankle)
        {
            float forward = Vector3.Dot(leg.Hip - ankle, actor.forward) + leg.Thigh * .98f;
            float hanging = leg.Hip.y - KneeDrop - leg.Shin;
            ankle += actor.forward * forward;
            ankle.y = Mathf.Max(ankle.y, hanging);
            return ankle;
        }

        /// <summary>Devolve os ossos à pose anterior ao gesto, no mesmo quadro ou no seguinte.</summary>
        internal void Rewind()
        {
            if (!applied) return;
            applied = false;
            hips.localPosition = hipsBefore;
            for (int i = 0; i < moved.Length; i++) moved[i].localRotation = before[i];
        }

        /// <summary>Lugar de uma peça presa à mão, medido a partir do punho. Não muda enquanto a mão não abre.</summary>
        internal void HandFrame(bool left, out Transform wrist, out Vector3 center, out Quaternion rotation)
        {
            Limb arm = left ? leftArm : rightArm;
            wrist = arm.Wrist;
            rotation = Quaternion.LookRotation(HandPose.Fingers(animator, left), HandPose.Back(animator, left));
            center = wrist.position + rotation * new Vector3(0f, -PalmDepth, PalmCenter) * arm.Palm;
        }

        /// <summary>Fecha a mão: 0 é a mão solta e 1 é o punho cerrado. Mais aberta que a meia pinça, ela afasta o polegar.</summary>
        internal static void Close(Animator animator, bool left, float fist)
        {
            HandPose.Bend(animator, left, 12f + fist * 62f, 28f + fist * 70f);
            HandPose.OpenThumb(animator, left, Mathf.InverseLerp(HalfOpen, 0f, fist) * ThumbOpening);
        }

        // O quadril leva um terço da inclinação, como em quem se curva sobre a mesa. A coluna divide o resto.
        private void Lean(float forward, float twist, float side)
        {
            Turn(hips, forward * .34f, twist * .25f, side * .3f);
            float share = 1f / Mathf.Max(1, spine.Length);
            foreach (Transform bone in spine) Turn(bone, forward * .66f * share, twist * .75f * share, side * .7f * share);
        }

        private void Turn(Transform bone, float forward, float twist, float side) => bone.rotation =
            actor.rotation * Quaternion.Euler(forward, twist, side) * Quaternion.Inverse(actor.rotation) * bone.rotation;

        // Quem é mais baixo, ou está mais longe, se curva mais até a mão alcançar.
        private void LeanToReach(bool lefty, bool righty)
        {
            float total = 0f;
            for (int pass = 0; pass < 3 && total < MaxAutoLean; pass++)
            {
                float excess = Mathf.Max(lefty ? leftArm.Excess(hand) : 0f, righty ? rightArm.Excess(other) : 0f);
                if (excess <= .001f) return;
                float height = Mathf.Max(.1f, leftArm.Shoulder.y - hips.position.y);
                float lean = Mathf.Min(excess / height * Mathf.Rad2Deg * 1.1f, MaxAutoLean - total);
                Lean(lean, 0f, 0f);
                total += lean;
            }
        }

        private void Look(Vector3 point, Quaternion headBefore, Quaternion neckBefore)
        {
            Vector3 way = Quaternion.Inverse(actor.rotation) * (point - head.position);
            float yaw = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -65f, 65f);
            float pitch = Mathf.Clamp(-Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -35f, 58f);
            Quaternion aim = actor.rotation * Quaternion.Euler(pitch * .85f, yaw, 0f) * Quaternion.Inverse(actor.rotation);
            if (neck) neck.rotation = Quaternion.Slerp(neck.rotation, aim * neckBefore, .5f);
            head.rotation = aim * headBefore;
        }

        private sealed class Limb
        {
            private readonly CraftPose owner;
            private readonly bool left;
            private readonly Transform arm, elbow;
            internal readonly Transform Wrist;
            private readonly float length;
            internal readonly float Palm;

            internal Limb(CraftPose owner, bool left)
            {
                this.owner = owner;
                this.left = left;
                arm = owner.Bone(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                elbow = owner.Bone(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                Wrist = owner.Bone(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                length = Vector3.Distance(arm.position, elbow.position) + Vector3.Distance(elbow.position, Wrist.position);
                Palm = HandPose.Palm(owner.animator, left);
            }

            internal Vector3 Shoulder => arm.position;

            internal void Collect(System.Collections.Generic.List<Transform> bones)
            {
                bones.Add(arm);
                bones.Add(elbow);
                bones.Add(Wrist);
            }

            internal float Excess(float[] key) => Vector3.Distance(arm.position, Target(key, out _, out _)) - length * ReachableArm;

            private Vector3 Target(float[] key, out Vector3 fingers, out Vector3 back)
            {
                Quaternion facing = owner.actor.rotation;
                fingers = facing * new Vector3(key[3], key[4], key[5]).normalized;
                back = Vector3.ProjectOnPlane(facing * new Vector3(key[6], key[7], key[8]), fingers).normalized;
                return owner.origin + facing * new Vector3(key[0], key[1], key[2]) + (back * PalmDepth - fingers * PalmCenter) * Palm;
            }

            internal void Reach(float[] key)
            {
                Vector3 target = Target(key, out Vector3 fingers, out Vector3 back);
                // Cotovelo para fora e para baixo; com a mão acima do ombro, mais para fora. O gesto pode abri-lo mais.
                float raised = Mathf.InverseLerp(-.15f, .25f, target.y - arm.position.y);
                Vector3 pole = owner.actor.rotation * new Vector3(left ? -.5f : .5f, Mathf.Lerp(-.8f, -.35f, raised), Mathf.Lerp(-.35f, 0f, raised));
                HandPose.Reach(arm, elbow, Wrist, target, Quaternion.AngleAxis(left ? -key[10] : key[10], target - arm.position) * pole);
                HandPose.Turn(owner.animator, left, fingers, back);
                Close(owner.animator, left, key[9]);
            }
        }
    }
}
