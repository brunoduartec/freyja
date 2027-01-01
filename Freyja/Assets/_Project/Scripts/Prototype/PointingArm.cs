using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Estica o braço e aponta com o indicador para um ponto do mundo (spec 244). Nenhum clipe do projeto aponta, e um
    /// clipe só apontaria para a frente: o braço mira a própria pista, no chão ou na parede. Quem decide a hora é
    /// <see cref="CompanionParty"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(6)] // depois das mãos da rotina e da proteção da chuva
    internal sealed class PointingArm : MonoBehaviour
    {
        private const float RaiseSeconds = .4f, LowerSeconds = .5f, TurnSpeed = 9f;
        /// <summary>Fração do braço: o cotovelo nunca trava de todo.</summary>
        internal const float Stretch = .94f;
        /// <summary>Além destes ângulos o ombro não acompanha.</summary>
        internal const float Widest = 85f, Lowest = -58f, Highest = 50f;

        private Animator animator;
        private RainGuard rain;
        private SkinnedMeshRenderer[] skins;
        private Vector3 target, aim;
        private float weight;
        private bool ready, left, raised, posed;
        private Quaternion posedArm;

        internal static PointingArm For(Component resident)
        {
            if (!resident.TryGetComponent(out PointingArm arm)) arm = resident.gameObject.AddComponent<PointingArm>();
            return arm;
        }

        /// <summary>Aponta para lá até o próximo pedido; nulo baixa o braço.</summary>
        internal void Point(Vector3? place)
        {
            raised = place.HasValue;
            if (place.HasValue) target = place.Value;
        }

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            if (animator == null || !animator.isHuman) return;
            skins = animator.GetComponentsInChildren<SkinnedMeshRenderer>();
            ready = true;
            foreach (HumanBodyBones bone in new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
                HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftLittleProximal,
                HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
                HumanBodyBones.RightIndexProximal, HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightLittleProximal })
                ready &= animator.GetBoneTransform(bone) != null;
        }

        private void OnDisable()
        {
            raised = posed = false;
            weight = 0f;
        }

        private void LateUpdate()
        {
            if (!ready || weight <= 0f && !raised) return;
            Transform body = animator.transform;
            // O braço do lado da pista; com ela à frente, o direito. Não troca no meio do gesto.
            if (weight <= 0f)
            {
                left = Vector3.Dot(target - body.position, body.right) < -.25f;
                if (!Empty(left)) left = !left;
                aim = Vector3.zero;
            }
            if (rain == null) TryGetComponent(out rain);
            Transform upper = Bone(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm);
            bool can = raised && Empty(left) && (rain == null || !rain.Raised) && Within(body, target - upper.position);
            weight = Mathf.MoveTowards(weight, can ? 1f : 0f, Time.deltaTime / (can ? RaiseSeconds : LowerSeconds));
            if (weight <= 0f)
            {
                posed = false;
                return;
            }
            // Fora da tela ou em pausa o Animator não reescreve os ossos: a pose do quadro anterior continua neles.
            if (!Visible() || posed && upper.localRotation == posedArm) return;

            Vector3 wanted = Limit(body, target - upper.position);
            aim = aim == Vector3.zero ? wanted : Vector3.Slerp(aim, wanted, Time.deltaTime * TurnSpeed).normalized;
            Transform lower = Bone(HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm),
                hand = Bone(HumanBodyBones.LeftHand, HumanBodyBones.RightHand);
            float length = (Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, hand.position)) * Stretch;
            float ease = Mathf.SmoothStep(0f, 1f, weight);
            Vector3 elbow = body.right * (left ? -.5f : .5f) - body.up;
            HandPose.Reach(upper, lower, hand, Vector3.Lerp(hand.position, upper.position + aim * length, ease), elbow);
            HandPose.Turn(animator, left, aim, Vector3.up, ease);
            HandPose.Curl(animator, left, 62f * ease, 70f * ease, pointing: true);
            HandPose.Index(animator, left, aim, ease);
            posedArm = upper.localRotation;
            posed = true;
        }

        private static bool Within(Transform body, Vector3 way) =>
            Vector3.Angle(body.forward, Vector3.ProjectOnPlane(way, Vector3.up)) <= Widest;

        // Um papel aos pés pediria o braço colado no corpo: a mira para antes e ainda se lê de longe.
        private static Vector3 Limit(Transform body, Vector3 way)
        {
            Vector3 flat = Vector3.ProjectOnPlane(way, Vector3.up);
            if (flat.sqrMagnitude < .01f) flat = body.forward;
            float pitch = Mathf.Clamp(Mathf.Atan2(way.y, flat.magnitude) * Mathf.Rad2Deg, Lowest, Highest) * Mathf.Deg2Rad;
            return flat.normalized * Mathf.Cos(pitch) + Vector3.up * Mathf.Sin(pitch);
        }

        private Transform Bone(HumanBodyBones onLeft, HumanBodyBones onRight) => animator.GetBoneTransform(left ? onLeft : onRight);

        private bool Empty(bool side) =>
            animator.GetBoneTransform(side ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand).GetComponentInChildren<MeshRenderer>() == null;

        private bool Visible()
        {
            foreach (SkinnedMeshRenderer skin in skins)
                if (skin != null && skin.isVisible) return true;
            return false;
        }
    }
}
