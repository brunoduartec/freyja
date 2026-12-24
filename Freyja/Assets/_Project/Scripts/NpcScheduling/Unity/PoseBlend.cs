using System.Collections.Generic;
using UnityEngine;

namespace Freyja.NpcScheduling.Unity
{
    /// <summary>
    /// Troca de clipe sem corte (spec 245). Guarda a última pose exibida e soma a diferença ao clipe novo, que já
    /// começa em movimento. A diferença some aos poucos: quanto mais longe a mão estava, mais tempo leva.
    /// </summary>
    internal sealed class PoseBlend
    {
        // Metros por segundo que a transição acrescenta à mão ou ao pé, no máximo.
        internal const float Pace = .65f;
        internal const float Shortest = .15f, Longest = 1.2f;
        private static readonly HumanBodyBones[] Ends =
        {
            HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot,
            HumanBodyBones.Head
        };

        private readonly Transform root, hips;
        private readonly Transform[] bones, ends;
        private readonly Quaternion[] offsets;
        private readonly Vector3[] endPositions;
        private Vector3 hipsOffset;
        private float elapsed, duration;
        private bool captured;

        internal bool Active => captured || elapsed < duration;

        internal PoseBlend(Animator animator)
        {
            root = animator.transform;
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var found = new List<Transform>();
            for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
            {
                Transform bone = animator.GetBoneTransform((HumanBodyBones)i);
                if (bone) found.Add(bone);
            }
            bones = found.ToArray();
            ends = System.Array.ConvertAll(Ends, animator.GetBoneTransform);
            offsets = new Quaternion[bones.Length];
            endPositions = new Vector3[ends.Length];
        }

        /// <summary>Chamar antes de trocar o clipe: os ossos ainda têm a pose do último quadro exibido.</summary>
        internal void Capture()
        {
            if (captured) return;
            captured = true;
            for (int i = 0; i < bones.Length; i++) offsets[i] = bones[i].localRotation;
            hipsOffset = hips.localPosition;
            for (int i = 0; i < ends.Length; i++) endPositions[i] = root.InverseTransformPoint(ends[i].position);
        }

        internal void Advance(float deltaSeconds)
        {
            if (!captured && elapsed < duration) elapsed += deltaSeconds;
        }

        /// <summary>Em LateUpdate, com a pose do clipe novo já nos ossos.</summary>
        internal void Apply()
        {
            if (captured) Begin();
            if (elapsed >= duration) return;
            float weight = 1f - Mathf.SmoothStep(0f, 1f, elapsed / duration);
            hips.localPosition += hipsOffset * weight;
            for (int i = 0; i < bones.Length; i++)
                bones[i].localRotation = Quaternion.Slerp(Quaternion.identity, offsets[i], weight) * bones[i].localRotation;
        }

        private void Begin()
        {
            captured = false;
            float farthest = 0f;
            for (int i = 0; i < ends.Length; i++)
                farthest = Mathf.Max(farthest, (root.InverseTransformPoint(ends[i].position) - endPositions[i]).magnitude);
            for (int i = 0; i < bones.Length; i++)
                offsets[i] = offsets[i] * Quaternion.Inverse(bones[i].localRotation);
            hipsOffset -= hips.localPosition;
            duration = Seconds(farthest * root.lossyScale.y);
            elapsed = 0f;
        }

        // A curva suave passa a 1,5 vez a velocidade média no meio do caminho.
        internal static float Seconds(float distance) => Mathf.Clamp(1.5f * distance / Pace, Shortest, Longest);
    }
}
