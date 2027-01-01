using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// O corpo que falha: tremor, cabeça que tomba e grito com a cabeça para trás e os braços abertos. Soma à pose
    /// que o Animator acabou de escrever, com as medidas do teste 3D (`actors.mjs`). Usar em LateUpdate.
    /// </summary>
    internal static class PossessedBody
    {
        // Tremidas por segundo. O ruído segue o relógio, e não o quadro, para tremer igual em qualquer máquina.
        private const float Rate = 13f;

        /// <param name="root">Frente do corpo.</param>
        /// <param name="fury">0 a 1: quanto do grito.</param>
        /// <param name="wild">0 a 1: quanto treme.</param>
        /// <param name="tilt">0 a 1: quanto a cabeça tomba de lado.</param>
        internal static void Pose(Animator animator, Transform root, float fury, float wild, float tilt)
        {
            Vector3 right = root.right, up = root.up, ahead = root.forward;
            Turn(animator, HumanBodyBones.Spine, right, -9f * fury + Shake(0, 7f) * wild);
            Turn(animator, HumanBodyBones.Spine, up, Shake(1, 13f) * wild);
            Turn(animator, HumanBodyBones.Spine, ahead, Shake(2, 8f) * wild);
            Turn(animator, HumanBodyBones.Head, right, -23f * fury + Shake(3, 23f) * wild);
            Turn(animator, HumanBodyBones.Head, ahead, 34f * tilt + Shake(4, 28f) * wild);
            // Cada mão treme num ritmo.
            Turn(animator, HumanBodyBones.LeftUpperArm, ahead, -62f * fury + Shake(5, 23f) * wild);
            Turn(animator, HumanBodyBones.RightUpperArm, ahead, 62f * fury + Shake(6, 23f) * wild);
            Turn(animator, HumanBodyBones.LeftHand, right, Shake(7, 40f) * wild);
            Turn(animator, HumanBodyBones.RightHand, right, Shake(8, 40f) * wild);
        }

        /// <summary>Ruído de −0,5 a 0,5 vezes a medida, diferente em cada parte do corpo.</summary>
        private static float Shake(int part, float degrees) =>
            (Mathf.Clamp01(Mathf.PerlinNoise(Time.time * (Rate + part * .7f), part * 17.3f)) - .5f) * degrees;

        private static void Turn(Animator animator, HumanBodyBones part, Vector3 axis, float degrees)
        {
            Transform bone = animator.GetBoneTransform(part);
            if (bone != null) bone.rotation = Quaternion.AngleAxis(degrees, axis) * bone.rotation;
        }
    }
}
