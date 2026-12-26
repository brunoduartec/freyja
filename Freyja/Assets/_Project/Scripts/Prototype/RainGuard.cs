using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Mãos em viseira sobre a testa enquanto o morador toma chuva (spec 245). A pose é medida na própria cabeça, com
    /// cabelo e chapéu, e segue os ossos dela. Quem decide a hora é <see cref="RainShelter"/> ou <see cref="CompanionParty"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(5)] // depois das mãos da rotina
    internal sealed class RainGuard : MonoBehaviour
    {
        private const float RaiseSeconds = .3f, LowerSeconds = .45f;
        // Conferidos na malha dos 31 moradores, sem a mão entrar na cabeça.
        private const float Nod = 10f, BrowHeight = .62f, HalfGap = .035f, TopHandLift = .02f;
        private const float Clearance = .03f, ClearancePerPalm = .72f;
        private const float ArmReach = .97f, UprightPace = 1.5f;

        private static readonly List<Vector3> Vertices = new List<Vector3>();
        private static Mesh baked;

        private Animator animator;
        private Transform head;
        private SkinnedMeshRenderer[] skins;
        private readonly Arm left = new Arm(), right = new Arm();
        private Quaternion posedHead;
        private float weight;
        private bool ready, measured, posed;
        // No referencial da cabeça: eixos do corpo e a testa, já com a folga da superfície.
        private Vector3 localRight, localUp, localForward;
        private float browHeight, browFront;

        private sealed class Arm
        {
            public Transform Upper, Lower, Hand;
            public float Palm, Upright = -1f;
            public bool Left, Free;
        }

        /// <summary>O morador está na chuva e com as mãos livres para se proteger.</summary>
        internal bool Raised { get; set; }

        /// <summary>Nas cenas não chove: ninguém ao fundo protege o rosto.</summary>
        internal static bool Paused { get; set; }

        internal static RainGuard For(Component resident)
        {
            if (!resident.TryGetComponent(out RainGuard guard)) guard = resident.gameObject.AddComponent<RainGuard>();
            return guard;
        }

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            if (animator == null || !animator.isHuman) return;
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            skins = animator.GetComponentsInChildren<SkinnedMeshRenderer>();
            ready = head != null && skins.Length > 0 && Find(left, true) && Find(right, false);
        }

        private bool Find(Arm arm, bool isLeft)
        {
            arm.Left = isLeft;
            arm.Upper = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            arm.Lower = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            arm.Hand = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            return arm.Upper != null && arm.Lower != null && arm.Hand != null &&
                animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal) != null &&
                animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal) != null &&
                animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal) != null;
        }

        private void OnDisable()
        {
            Raised = posed = false;
            weight = 0f;
        }

        private void LateUpdate()
        {
            bool raise = Raised && !Paused;
            if (!ready || weight <= 0f && !raise) return;
            if (weight <= 0f)
            {
                left.Free = Empty(left);
                right.Free = Empty(right);
                left.Upright = right.Upright = -1f;
            }
            weight = Mathf.MoveTowards(weight, raise ? 1f : 0f, Time.deltaTime / (raise ? RaiseSeconds : LowerSeconds));
            if (weight <= 0f)
            {
                posed = false;
                return;
            }
            // Fora da tela ou em pausa o Animator não reescreve os ossos: a pose do quadro anterior continua neles.
            if (!Visible() || posed && Same(head.localRotation, posedHead)) return;
            if (!measured && !Measure()) return;

            float ease = Mathf.SmoothStep(0f, 1f, weight);
            head.rotation = Quaternion.AngleAxis(Nod * ease, head.rotation * localRight) * head.rotation;
            posedHead = head.localRotation;
            posed = true;
            if (left.Free) Shield(left, ease);
            if (right.Free) Shield(right, ease);
        }

        private void Shield(Arm arm, float ease)
        {
            float missing = Aim(arm, 0f, out _, out _, out _);
            // Braço curto não alcança a testa com a mão deitada: os dedos sobem e a palma fica diante do rosto.
            float upright = Mathf.Clamp01(missing / (arm.Palm * 1.2f));
            // Aos poucos, para a mão não abanar com o balanço da corrida.
            arm.Upright = arm.Upright < 0f ? upright : Mathf.MoveTowards(arm.Upright, upright, Time.deltaTime * UprightPace);
            missing = Aim(arm, arm.Upright, out Vector3 wrist, out Vector3 fingers, out Vector3 back);
            wrist.y -= Mathf.Max(0f, missing);

            Transform body = animator.transform;
            Vector3 elbow = body.right * (arm.Left ? -1f : 1f) - body.up * .55f + body.forward * .35f;
            HandPose.Reach(arm.Upper, arm.Lower, arm.Hand, Vector3.Lerp(arm.Hand.position, wrist, ease), elbow);
            HandPose.Turn(animator, arm.Left, fingers, back, ease);
            HandPose.Curl(animator, arm.Left, 8f * ease, 10f * ease);
        }

        // Punho, dedos e dorso, da viseira (0) à palma diante do rosto (1). Devolve quanto falta de braço, para cima.
        private float Aim(Arm arm, float upright, out Vector3 wrist, out Vector3 fingers, out Vector3 back)
        {
            Quaternion facing = head.rotation;
            Vector3 side = facing * localRight * (arm.Left ? -1f : 1f), up = facing * localUp, ahead = facing * localForward;
            fingers = (up * (.25f + .75f * upright) + (ahead * .18f - side) * (1f - upright)).normalized;
            back = (up * (1f - .75f * upright) + ahead * (.55f + .45f * upright)).normalized;
            wrist = head.position + side * (HalfGap + .015f * upright) + up * (browHeight + (arm.Left ? 0f : TopHandLift)) +
                ahead * (browFront + Clearance + ClearancePerPalm * arm.Palm * (1f - .45f * upright)) - fingers * arm.Palm;
            Vector3 offset = wrist - arm.Upper.position;
            float reach = (Vector3.Distance(arm.Upper.position, arm.Lower.position) +
                Vector3.Distance(arm.Lower.position, arm.Hand.position)) * ArmReach;
            return offset.y - Mathf.Sqrt(Mathf.Max(.0004f, reach * reach - offset.x * offset.x - offset.z * offset.z));
        }

        // Uma vez por morador: até onde vão a testa, o cabelo e a aba do chapéu.
        private bool Measure()
        {
            Transform body = animator.transform;
            float scale = Mathf.Max(.1f, body.lossyScale.y);
            if (baked == null) baked = new Mesh { name = "Medida da cabeça", hideFlags = HideFlags.HideAndDontSave };
            float top = 0f, front = 0f;
            // Primeiro a altura, depois a frente na faixa da testa.
            for (int pass = 0; pass < 2; pass++)
                foreach (SkinnedMeshRenderer skin in skins)
                {
                    if (skin == null || !skin.enabled || !skin.gameObject.activeInHierarchy) continue;
                    skin.BakeMesh(baked);
                    baked.GetVertices(Vertices);
                    Matrix4x4 place = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
                    foreach (Vector3 vertex in Vertices)
                    {
                        Vector3 point = Quaternion.Inverse(body.rotation) * (place.MultiplyPoint3x4(vertex) - head.position);
                        // Longe disso é mão ou objeto erguido.
                        if (point.y <= 0f || Mathf.Abs(point.x) > .17f * scale || Mathf.Abs(point.z) > .32f * scale) continue;
                        if (pass == 0)
                        {
                            if (Mathf.Abs(point.x) < .12f * scale) top = Mathf.Max(top, point.y);
                        }
                        else if (point.y > top * .35f) front = Mathf.Max(front, point.z);
                    }
                }
            if (top <= 0f || front <= 0f)
            {
                Debug.LogWarning("RainGuard: cabeça sem medida em " + name + ".", this);
                ready = false;
                return false;
            }
            Quaternion local = Quaternion.Inverse(head.rotation);
            localRight = local * body.right;
            localUp = local * body.up;
            localForward = local * body.forward;
            browHeight = top * BrowHeight;
            browFront = front;
            left.Palm = HandPose.Palm(animator, true);
            right.Palm = HandPose.Palm(animator, false);
            measured = true;
            return true;
        }

        private bool Visible()
        {
            foreach (SkinnedMeshRenderer skin in skins)
                if (skin != null && skin.isVisible) return true;
            return false;
        }

        // Quem carrega algo protege o rosto só com a mão livre.
        private static bool Empty(Arm arm) => arm.Hand.GetComponentInChildren<MeshRenderer>() == null;

        private static bool Same(Quaternion first, Quaternion second) =>
            first.x == second.x && first.y == second.y && first.z == second.z && first.w == second.w;
    }
}
