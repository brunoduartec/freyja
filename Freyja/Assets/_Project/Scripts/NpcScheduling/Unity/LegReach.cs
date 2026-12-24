using System.Collections.Generic;
using Freyja.Prototype;
using UnityEngine;

namespace Freyja.NpcScheduling.Unity
{
    /// <summary>Uma perna humanoide: leva o tornozelo a um ponto sem mudar o comprimento nem a direção do pé.</summary>
    internal readonly struct LegReach
    {
        private readonly Transform thigh, knee;
        internal readonly Transform Foot;

        internal LegReach(Animator animator, bool left)
        {
            thigh = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
            knee = animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
            Foot = animator.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
        }

        internal Vector3 Ankle => Foot.position;
        internal Vector3 Hip => thigh.position;
        internal float Thigh => Vector3.Distance(thigh.position, knee.position);
        internal float Shin => Vector3.Distance(knee.position, Foot.position);
        internal float Length => Thigh + Shin;
        internal float Extension => Vector3.Distance(thigh.position, Foot.position) / Length;

        internal void Collect(List<Transform> bones)
        {
            bones.Add(thigh);
            bones.Add(knee);
            bones.Add(Foot);
        }

        /// <summary>Quanto o quadril sobe para a perna manter a mesma flexão com o pé no lugar novo.</summary>
        internal float Lift(Vector3 ankle, Vector3 up)
        {
            float reach = Vector3.Distance(thigh.position, Foot.position);
            Vector3 offset = thigh.position - ankle;
            float side = Vector3.ProjectOnPlane(offset, up).magnitude;
            return Mathf.Sqrt(Mathf.Max(0f, reach * reach - side * side)) - Vector3.Dot(offset, up);
        }

        internal void Reach(Vector3 ankle, Vector3 forward, Quaternion footRotation)
        {
            // Com a perna quase reta o joelho não diz para onde dobra: vai para a frente.
            Vector3 pole = knee.position - (thigh.position + Foot.position) * .5f + forward * .04f;
            HandPose.Reach(thigh, knee, Foot, ankle, pole);
            Foot.rotation = footRotation;
        }
    }
}
