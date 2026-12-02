using UnityEngine;

namespace Freyja.Studio.ToolUse
{
    /// <summary>
    /// Template de uso de ferramenta: uma animação humanoide, um prop e como ele fica preso na mão.
    /// Gerado pelo importador de arquivos .tooluse salvos pelo Freyja Studio; vale para qualquer humanoide.
    /// </summary>
    public sealed class ToolUseTemplate : ScriptableObject
    {
        [SerializeField] private string templateId = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private string revision = "";
        [SerializeField] private AnimationClip clip;
        [SerializeField] private GameObject prop;
        [SerializeField] private HumanBodyBones hand = HumanBodyBones.RightHand;
        [SerializeField] private Vector3 localPosition;
        [SerializeField] private Quaternion localRotation = Quaternion.identity;
        [SerializeField] private Vector3 localScale = Vector3.one;
        [SerializeField] private float preparedScaleFactor = 1f;
        // Spec 126: ponto de giro do prop, em metros do próprio prop (sem a escala da mão). Zero = origem do modelo.
        [SerializeField] private Vector3 localPivot = Vector3.zero;

        public string TemplateId => templateId;
        public string DisplayName => displayName;
        public string Revision => revision;
        public AnimationClip Clip => clip;
        public GameObject Prop => prop;
        public HumanBodyBones Hand => hand;
        public Vector3 LocalPosition => localPosition;
        public Quaternion LocalRotation => localRotation;
        /// <summary>Tamanho do prop no referencial da mão (1 = tamanho real) × fator de preparação.</summary>
        public Vector3 EffectiveLocalScale => localScale * preparedScaleFactor;
        public Vector3 LocalPivot => localPivot;

        public bool IsValid => clip && prop && (hand == HumanBodyBones.RightHand || hand == HumanBodyBones.LeftHand);

        public static ToolUseTemplate Create(string id, string name, string revision, AnimationClip clip, GameObject prop,
            HumanBodyBones hand, Vector3 position, Quaternion rotation, Vector3 scale, float preparedScaleFactor,
            Vector3 pivot = default)
        {
            var template = CreateInstance<ToolUseTemplate>();
            template.templateId = id;
            template.displayName = name;
            template.revision = revision;
            template.clip = clip;
            template.prop = prop;
            template.hand = hand;
            template.localPosition = position;
            template.localRotation = rotation;
            template.localScale = scale;
            template.preparedScaleFactor = preparedScaleFactor > 0f ? preparedScaleFactor : 1f;
            template.localPivot = pivot;
            return template;
        }

        /// <summary>
        /// Instancia o prop preso à mão do animator. Espelha a prévia do Studio (applyAttachmentTransform):
        /// contêiner no osso com a origem do pivô, e o modelo deslocado por -pivô dentro dele.
        /// Quem chama é dono da instância (o contêiner) e deve destruí-la.
        /// </summary>
        public GameObject AttachProp(Animator animator)
        {
            if (!IsValid) throw new System.InvalidOperationException("Template de ferramenta incompleto: " + name);
            if (!animator || !animator.isHuman) throw new System.ArgumentException("O personagem precisa de Animator humanoide.");
            var bone = animator.GetBoneTransform(hand);
            if (!bone) throw new System.InvalidOperationException("O rig não tem o osso " + hand + ".");
            // O template está em metros no referencial da mão; ossos Mixamo costumam ter escala ~100.
            var handScale = HandScale(animator.transform, bone);
            ToBoneLocal(localPosition, EffectiveLocalScale, handScale, out var bonePosition, out var scale);
            var rotation = localRotation;
            // Mesma conta do Studio: a origem do contêiner fica em posição + rotação·(pivô ⊙ escala).
            var pivotOffset = rotation * Vector3.Scale(localPivot, scale);
            var container = new GameObject(name + " (pivô)");
            container.transform.SetParent(bone, false);
            container.transform.SetLocalPositionAndRotation(bonePosition + pivotOffset, rotation);
            container.transform.localScale = scale;
            var instance = Instantiate(prop, container.transform, false);
            instance.name = prop.name + " (" + displayName + ")";
            instance.transform.SetLocalPositionAndRotation(-localPivot, Quaternion.identity);
            instance.transform.localScale = Vector3.one;
            WarnIfLargerThanCharacter(animator, container);
            return container;
        }

        /// <summary>
        /// Spec 125: o Studio garante prop ≤ altura do Ivo; num personagem mais baixo o mesmo template pode passar.
        /// Só avisa (o template não muda). Compara a diagonal dos bounds do prop com a altura dos renderers do personagem.
        /// </summary>
        private void WarnIfLargerThanCharacter(Animator animator, GameObject propInstance)
        {
            var propSize = PropDiagonalMeters(propInstance.transform);
            var height = CharacterHeightMeters(animator);
            if (propSize <= 0f || height <= 0f) return;
            if (IsLargerThanCharacter(propSize, height))
                Debug.LogWarning($"Template {name}: o prop {prop.name} fica com {propSize:0.00} m, maior que {animator.name} ({height:0.00} m). " +
                                 "Reduza o tamanho no Studio ou use outro template para este personagem.", propInstance);
        }

        /// <summary>
        /// Diagonal do prop no próprio espaço local (sem a rotação da mão), em metros de mundo — o mesmo referencial
        /// das dimensões preparadas que o Studio usa. Bounds de mundo cresceriam com a inclinação do prop.
        /// </summary>
        public static float PropDiagonalMeters(Transform propRoot)
        {
            var hasBounds = false;
            var local = new Bounds();
            foreach (var renderer in propRoot.GetComponentsInChildren<Renderer>())
            {
                var b = renderer.localBounds;
                for (var i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var point = propRoot.InverseTransformPoint(renderer.transform.TransformPoint(corner));
                    if (!hasBounds) { local = new Bounds(point, Vector3.zero); hasBounds = true; } else local.Encapsulate(point);
                }
            }
            return hasBounds ? Vector3.Scale(local.size, propRoot.lossyScale).magnitude : 0f;
        }

        /// <summary>
        /// Altura do personagem pela malha em pose de repouso (limites da sharedMesh no espaço da raiz), a mesma base
        /// que o catálogo do Studio usa para referenceCharacterHeightMeters. Não depende da pose animada.
        /// </summary>
        public static float CharacterHeightMeters(Animator animator)
        {
            var root = animator.transform;
            var hasBounds = false;
            var local = new Bounds();
            foreach (var skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skinned.sharedMesh) continue;
                var b = skinned.sharedMesh.bounds;
                for (var i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var point = root.InverseTransformPoint(skinned.transform.TransformPoint(corner));
                    if (!hasBounds) { local = new Bounds(point, Vector3.zero); hasBounds = true; } else local.Encapsulate(point);
                }
            }
            return hasBounds ? local.size.y * Mathf.Abs(root.lossyScale.y) : 0f;
        }

        /// <summary>
        /// Spec 129: conversão template → osso (a mesma de templateToBoneLocal em template-fit.js do Studio).
        /// Posição e escala são metros no referencial da mão; divide-se pela escala relativa do osso.
        /// O pivô não entra aqui: é em metros do próprio prop.
        /// </summary>
        public static void ToBoneLocal(Vector3 position, Vector3 scale, float handScale, out Vector3 bonePosition, out Vector3 boneScale)
        {
            var divisor = handScale > 0f ? handScale : 1f;
            bonePosition = position / divisor;
            boneScale = scale / divisor;
        }

        public static bool IsLargerThanCharacter(float propDiagonalMeters, float characterHeightMeters) =>
            characterHeightMeters > 0f && propDiagonalMeters > characterHeightMeters + 1e-4f;

        /// <summary>Escala do osso em relação à raiz do personagem.</summary>
        public static float HandScale(Transform characterRoot, Transform bone)
        {
            var root = characterRoot ? Mathf.Abs(characterRoot.lossyScale.x) : 1f;
            var hand = Mathf.Abs(bone.lossyScale.x);
            var relative = root > 1e-6f ? hand / root : hand;
            return relative > 1e-6f ? relative : 1f;
        }
    }
}
