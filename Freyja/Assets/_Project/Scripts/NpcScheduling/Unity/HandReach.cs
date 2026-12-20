using UnityEngine;

namespace Freyja.NpcScheduling.Unity
{
    // O marcador identifica a superfície a tocar. A cadeia mantém os comprimentos
    // do esqueleto e a direção de flexão sugerida pela pose animada.
    internal sealed class HandReach
    {
        internal readonly Transform Target;
        readonly Transform arm, elbow, wrist, finger;
        readonly float upper, lower, palm;

        internal static HandReach Create(Animator animator, Transform target, bool left)
        {
            if (!target) return null;
            var arm = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            var elbow = animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            var wrist = animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            var finger = animator.GetBoneTransform(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
            if (!arm || !elbow || !wrist || !finger) return null;
            return new HandReach(target, arm, elbow, wrist, finger);
        }

        HandReach(Transform target, Transform arm, Transform elbow, Transform wrist, Transform finger)
        {
            Target = target;
            this.arm = arm;
            this.elbow = elbow;
            this.wrist = wrist;
            this.finger = finger;
            upper = Vector3.Distance(arm.position, elbow.position);
            lower = Vector3.Distance(elbow.position, wrist.position);
            palm = Vector3.Distance(wrist.position, finger.position) * 1.24f;
        }

        internal float Excess => Vector3.Distance(arm.position, Target.position) - upper - lower - palm;

        internal void Apply(float weight)
        {
            if (!Target) return;
            Vector3 aim = Target.position - arm.position;
            float distance = Mathf.Clamp(aim.magnitude - palm, Mathf.Abs(upper - lower) + .001f, upper + lower - .001f);
            Vector3 axis = aim.normalized;
            Vector3 bend = Vector3.ProjectOnPlane(elbow.position - arm.position, axis);
            if (bend.sqrMagnitude < .0001f) bend = Vector3.ProjectOnPlane(Vector3.down, axis);
            float along = (upper * upper - lower * lower + distance * distance) / (2f * distance);
            float height = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            var oldArm = arm.localRotation;
            var oldElbow = elbow.localRotation;
            var oldHand = wrist.localRotation;
            Vector3 forearmStart = axis * along + bend.normalized * height;
            arm.rotation = Quaternion.FromToRotation(elbow.position - arm.position, forearmStart) * arm.rotation;
            elbow.rotation = Quaternion.FromToRotation(wrist.position - elbow.position, axis * distance - forearmStart) * elbow.rotation;
            wrist.rotation = Quaternion.FromToRotation(finger.position - wrist.position, axis) * wrist.rotation;
            arm.localRotation = Quaternion.Slerp(oldArm, arm.localRotation, weight);
            elbow.localRotation = Quaternion.Slerp(oldElbow, elbow.localRotation, weight);
            wrist.localRotation = Quaternion.Slerp(oldHand, wrist.localRotation, weight);
        }
    }
}
