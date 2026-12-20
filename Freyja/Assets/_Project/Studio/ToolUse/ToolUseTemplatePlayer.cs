using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Freyja.Studio.ToolUse
{
    /// <summary>
    /// Reproduz um ToolUseTemplate num personagem humanoide: prende o prop à mão e toca o clip.
    /// O estado de execução fica neste componente; o asset do template não é alterado.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class ToolUseTemplatePlayer : MonoBehaviour
    {
        [SerializeField] private ToolUseTemplate template;
        [SerializeField] private bool playOnStart = true;

        private PlayableGraph graph;
        private GameObject propInstance;
        private StudioPoseGrounding grounding;
        private Animator groundedAnimator;
        private bool previousRootMotion;

        public ToolUseTemplate Template { get => template; set => template = value; }
        public GameObject PropInstance => propInstance;
        public bool IsPlaying => graph.IsValid() && graph.IsPlaying();

        private void Start()
        {
            if (playOnStart && template) Play();
        }

        public void Play()
        {
            Stop();
            if (!template)
            {
                Debug.LogWarning("ToolUseTemplatePlayer sem template em " + name + ".", this);
                return;
            }
            var animator = GetComponent<Animator>();
            propInstance = template.AttachProp(animator);
            grounding = StudioPoseGrounding.ForClip(animator, template.Clip);
            if (grounding != null)
            {
                groundedAnimator = animator;
                previousRootMotion = animator.applyRootMotion;
                animator.applyRootMotion = false;
            }
            var clipPlayable = AnimationPlayableUtilities.PlayClip(animator, template.Clip, out graph);
            if (!template.Clip.isLooping) clipPlayable.SetDuration(template.Clip.length);
        }

        private void LateUpdate() => grounding?.Apply();

        public void Stop()
        {
            grounding?.Dispose();
            grounding = null;
            if (graph.IsValid()) graph.Destroy();
            if (groundedAnimator) groundedAnimator.applyRootMotion = previousRootMotion;
            groundedAnimator = null;
            if (propInstance)
            {
                if (Application.isPlaying) Destroy(propInstance);
                else DestroyImmediate(propInstance);
            }
            propInstance = null;
        }

        private void OnDisable() => Stop();
    }

    // Estes clipes perdem a descida do corpo na reprodução sem root motion.
    // Corrige apenas o quadril, depois de o Animator avaliar a pose retargetada.
    public sealed class StudioPoseGrounding : System.IDisposable
    {
        private readonly Transform root, hips;
        private readonly SkinnedMeshRenderer[] skins;
        private readonly Mesh mesh = new Mesh { name = "Studio ground probe" };
        private readonly List<Vector3> vertices = new();
        private readonly RaycastHit[] hits = new RaycastHit[8];
        private Vector3 original, corrected;
        private bool applied;

        public static StudioPoseGrounding ForClip(Animator animator, AnimationClip clip)
        {
            switch (clip.name)
            {
                case "Fixing_Kneeling":
                case "Farm_Harvest":
                case "Farm_PlantSeed":
                case "Armature|Fixing_Kneeling":
                case "Armature|Farm_Harvest":
                case "Armature|Farm_PlantSeed":
                    return new StudioPoseGrounding(animator);
                default:
                    return null;
            }
        }

        private StudioPoseGrounding(Animator animator)
        {
            root = animator.transform;
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            // Apenas malhas do corpo. Objetos presos às mãos não definem o piso.
            var left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var right = animator.GetBoneTransform(HumanBodyBones.RightHand);
            skins = System.Array.FindAll(root.GetComponentsInChildren<SkinnedMeshRenderer>(),
                r => r.sharedMesh && (!left || !r.transform.IsChildOf(left)) && (!right || !r.transform.IsChildOf(right)));
        }

        public void Dispose()
        {
            Restore();
            if (Application.isPlaying) Object.Destroy(mesh);
            else Object.DestroyImmediate(mesh);
        }

        public void Apply()
        {
            if (!hips || hips == root) return;
            Restore();
            // Joelhos dobrados recebem pesos de vários ossos. Usar a superfície
            // deformada evita que a perna fique suspensa ao girar a canela.
            var lowest = new Vector3(0, float.PositiveInfinity, 0);
            foreach (var skin in skins)
            {
                if (!skin || !skin.enabled || !skin.gameObject.activeInHierarchy) continue;
                skin.BakeMesh(mesh);
                mesh.GetVertices(vertices);
                var matrix = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
                for (int i = 0; i < vertices.Count; ++i)
                {
                    var v = vertices[i];
                    float y = matrix.m10 * v.x + matrix.m11 * v.y + matrix.m12 * v.z + matrix.m13;
                    if (y < lowest.y) lowest = matrix.MultiplyPoint3x4(v);
                }
            }
            if (!float.IsFinite(lowest.y)) return;

            // A raiz da navegação pode ficar alguns centímetros acima do piso.
            const float reach = 0.15f;
            float floor = root.position.y;
            var origin = new Vector3(lowest.x, floor + reach, lowest.z);
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, hits, reach * 2f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float closest = float.PositiveInfinity;
            for (int i = 0; i < count; ++i)
            {
                var hit = hits[i];
                if (hit.distance >= closest || hit.normal.y < 0.6f || hit.transform.IsChildOf(root)) continue;
                closest = hit.distance;
                floor = hit.point.y;
            }

            original = hips.localPosition;
            hips.position += Vector3.up * (floor - lowest.y);
            corrected = hips.localPosition;
            applied = true;
        }

        private void Restore()
        {
            if (applied && hips && hips.localPosition == corrected) hips.localPosition = original;
            applied = false;
        }
    }
}
