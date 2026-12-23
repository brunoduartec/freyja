using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>Lugar do lagarto no ombro direito de quem o carrega (spec 236).</summary>
    internal static class ShoulderPerch
    {
        /// <summary>No chão ele tem 82 cm; no ombro encolhe para não esconder o rosto.</summary>
        public const float Scale = .62f;

        /// <summary>Pose no mundo, tirada dos ossos no quadro atual.</summary>
        public static void Pose(Animator host, out Vector3 position, out Quaternion rotation)
        {
            Transform body = host.transform;
            Vector3 arm = host.GetBoneTransform(HumanBodyBones.RightUpperArm).position;
            position = arm + body.up * .045f + body.right * .035f;
            rotation = body.rotation * Quaternion.Euler(-8f, 14f, -6f);
        }

        /// <summary>Prende ao tronco: o ombro balança com o braço e sacudiria o animal.</summary>
        public static void Attach(Animator host, Transform rider)
        {
            Pose(host, out Vector3 position, out Quaternion rotation);
            Transform chest = host.GetBoneTransform(HumanBodyBones.UpperChest);
            if (chest == null) chest = host.GetBoneTransform(HumanBodyBones.Chest);
            rider.SetParent(null, true);
            rider.localScale = Vector3.one * Scale;
            rider.SetPositionAndRotation(position, rotation);
            rider.SetParent(chest, true);
        }
    }
}
