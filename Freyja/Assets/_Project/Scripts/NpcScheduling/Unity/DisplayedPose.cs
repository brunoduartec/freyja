using UnityEngine;

namespace Freyja.NpcScheduling.Unity
{
    /// <summary>Reconhece o quadro em que o Animator não escreveu a pose, com o corpo fora da câmera ou o jogo parado.</summary>
    internal sealed class DisplayedPose
    {
        private static readonly HumanBodyBones[] Probes =
        {
            HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm
        };

        private readonly Quaternion[] rotations = new Quaternion[Probes.Length];
        private Transform[] bones;
        private Vector3 hipsPosition;
        private bool remembered;

        internal bool IsStale(Animator animator)
        {
            if (!animator || !animator.isHuman) return false;
            bones ??= System.Array.ConvertAll(Probes, animator.GetBoneTransform);
            if (!remembered) return false;
            if (!bones[0] || !bones[0].localPosition.Equals(hipsPosition)) return false;
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] && !bones[i].localRotation.Equals(rotations[i])) return false;
            return true;
        }

        internal void Remember(bool corrected)
        {
            remembered = corrected && bones != null;
            if (!remembered) return;
            hipsPosition = bones[0].localPosition;
            for (int i = 0; i < bones.Length; i++)
                if (bones[i]) rotations[i] = bones[i].localRotation;
        }
    }
}
