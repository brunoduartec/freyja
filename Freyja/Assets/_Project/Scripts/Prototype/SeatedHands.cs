using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Sobe as mãos até a superfície das coxas enquanto o corpo está sentado. Os clipes de sentar foram feitos para
    /// um corpo mais fino e afundam as mãos na roupa. Em pé, o gesto do clipe não muda. Usar em LateUpdate.
    /// </summary>
    internal sealed class SeatedHands
    {
        // Do osso à palma e folga até a roupa, em metros.
        private const float WristClearance = .04f, KnuckleClearance = .025f;
        private static readonly int[] States =
        {
            Animator.StringToHash("Base Layer.Sitting_Enter"),
            Animator.StringToHash("Base Layer.Sitting_Idle_Loop"),
            Animator.StringToHash("Base Layer.Sitting_Exit")
        };

        private readonly Animator animator;
        private readonly float thighTop;

        /// <param name="thighTop">Do eixo da coxa ao alto da roupa, com o corpo sentado, em metros.</param>
        public SeatedHands(Animator animator, float thighTop)
        {
            this.animator = animator;
            this.thighTop = thighTop;
        }

        public static bool IsSitting(AnimationClip clip) => clip && clip.name.Contains("Sitting_");

        public static bool IsSitting(Animator animator) => animator.runtimeAnimatorController &&
            (IsSitting(animator.GetCurrentAnimatorStateInfo(0)) ||
             animator.IsInTransition(0) && IsSitting(animator.GetNextAnimatorStateInfo(0)));

        private static bool IsSitting(AnimatorStateInfo state) => System.Array.IndexOf(States, state.fullPathHash) >= 0;

        public void Apply(float leftWeight = 1f, float rightWeight = 1f)
        {
            Rest(true, leftWeight);
            Rest(false, rightWeight);
        }

        private void Rest(bool left, float weight)
        {
            Transform hip = Bone(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
            Transform knee = Bone(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
            Transform wrist = Bone(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            Transform knuckle = Bone(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
            Transform fingertip = Bone(left ? HumanBodyBones.LeftMiddleDistal : HumanBodyBones.RightMiddleDistal);
            Vector3 thigh = knee.position - hip.position;
            float length = thigh.magnitude;
            thigh /= length;

            // Em pé a coxa aponta para baixo e a mão fica livre; o apoio cresce conforme ela se deita.
            float pitch = Mathf.Asin(Mathf.Clamp(thigh.y, -1f, 1f)) * Mathf.Rad2Deg;
            float share = weight;
            weight *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-60f, -8f, pitch));
            if (weight <= 0f) return;

            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, thigh).normalized;
            float wristHeight = Vector3.Dot(wrist.position - hip.position, up);
            float knuckleHeight = Vector3.Dot(knuckle.position - hip.position, up);
            float wristLift = Mathf.Max(0f, thighTop + WristClearance - wristHeight);
            float knuckleLift = Mathf.Max(0f, thighTop + KnuckleClearance - knuckleHeight);
            float sunk = Mathf.Clamp01(Mathf.Max(wristLift, knuckleLift) / .04f);
            // Perto do quadril, a barriga ocupa o lugar da mão: ela avança até o meio da coxa e volta ao gesto ao levantar.
            float slide = Mathf.Max(0f, length * .5f - Vector3.Dot(knuckle.position - hip.position, thigh)) *
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-45f, -8f, pitch));
            Vector3 fingers = (knuckle.position - wrist.position + up * (knuckleLift - wristLift)).normalized;
            Vector3 back = Vector3.Slerp(HandPose.Back(animator, left), up, sunk);
            Transform arm = Bone(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            Transform elbow = Bone(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            HandPose.Reach(arm, elbow, wrist, wrist.position + up * (wristLift * weight) + thigh * slide * share,
                elbow.position - arm.position);
            HandPose.Turn(animator, left, fingers, back, weight);

            // Os dedos do clipe caem abaixo da palma: estica só o que passaria da roupa.
            float reach = Vector3.Distance(knuckle.position, fingertip.position);
            float room = Vector3.Dot(knuckle.position - hip.position, up) - thighTop - .012f;
            float drop = Vector3.Dot(knuckle.position - fingertip.position, up);
            if (drop <= room) return;
            float excess = (Mathf.Asin(Mathf.Clamp(drop / reach, -1f, 1f)) - Mathf.Asin(Mathf.Clamp(room / reach, -1f, 1f))) * Mathf.Rad2Deg;
            HandPose.Curl(animator, left, -excess * weight, 0f);
        }

        private Transform Bone(HumanBodyBones bone) => animator.GetBoneTransform(bone);
    }
}
