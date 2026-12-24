using UnityEngine;

namespace Freyja.NpcScheduling.Unity
{
    /// <summary>
    /// Os clipes de trabalho em pé vêm da mesma pose de guarda, com os pés a mais de meio metro um do outro. Aqui eles
    /// chegam mais perto (spec 245). O ajuste é medido na entrada do trecho e fica fixo, para o pé apoiado não deslizar.
    /// Sentar, ajoelhar e agachar não mudam.
    /// </summary>
    internal sealed class NaturalStance
    {
        // Medidas em comprimentos de perna: distância natural entre os tornozelos e quanto do excesso permanece.
        internal const float Natural = .34f, Kept = .2f;
        // Extensão da perna: abaixo da primeira o corpo está agachado; acima da segunda, em pé.
        private const float Crouched = .82f, Upright = .93f;
        private const float MaxLift = .05f;

        private readonly Transform root, hips;
        private readonly LegReach left, right;
        private Vector3 shift;
        private bool measured;

        internal NaturalStance(Animator animator)
        {
            root = animator.transform;
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            left = new LegReach(animator, true);
            right = new LegReach(animator, false);
        }

        internal void Reset() => measured = false;

        internal void Apply()
        {
            Vector3 up = root.up;
            float length = (left.Length + right.Length) * .5f;
            if (!measured)
            {
                measured = true;
                shift = root.InverseTransformVector(Shift(Vector3.ProjectOnPlane(right.Ankle - left.Ankle, up), length));
            }

            float weight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Crouched, Upright, Mathf.Min(left.Extension, right.Extension)));
            if (weight <= 0f || shift == Vector3.zero) return;
            Vector3 toward = Vector3.ProjectOnPlane(root.TransformVector(shift), up) * weight;
            // O clipe pode juntar os pés por conta própria: nunca cruzá-los.
            Vector3 apart = Vector3.ProjectOnPlane(right.Ankle - left.Ankle, up);
            float room = Vector3.Dot(apart, toward.normalized) - Natural * .6f * length;
            toward = Vector3.ClampMagnitude(toward, Mathf.Max(0f, room * .5f));
            if (toward == Vector3.zero) return;

            Vector3 leftAnkle = left.Ankle + toward, rightAnkle = right.Ankle - toward;
            float lift = Mathf.Clamp(Mathf.Min(left.Lift(leftAnkle, up), right.Lift(rightAnkle, up)), 0f, MaxLift * length);
            Quaternion leftFoot = left.Foot.rotation, rightFoot = right.Foot.rotation;
            hips.position += up * lift;
            left.Reach(leftAnkle, root.forward, leftFoot);
            right.Reach(rightAnkle, root.forward, rightFoot);
        }

        /// <summary>Quanto o pé esquerdo anda em direção ao direito. O direito anda o mesmo no sentido oposto.</summary>
        internal static Vector3 Shift(Vector3 apart, float legLength)
        {
            float distance = apart.magnitude;
            float excess = distance - Natural * legLength;
            return excess <= 0f ? Vector3.zero : apart / distance * (excess * (1f - Kept) * .5f);
        }
    }
}
