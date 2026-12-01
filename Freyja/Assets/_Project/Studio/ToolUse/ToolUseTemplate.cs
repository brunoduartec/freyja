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

        public bool IsValid => clip && prop && (hand == HumanBodyBones.RightHand || hand == HumanBodyBones.LeftHand);

        public static ToolUseTemplate Create(string id, string name, string revision, AnimationClip clip, GameObject prop,
            HumanBodyBones hand, Vector3 position, Quaternion rotation, Vector3 scale, float preparedScaleFactor)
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
            return template;
        }

        /// <summary>Instancia o prop preso à mão do animator. Quem chama é dono da instância e deve destruí-la.</summary>
        public GameObject AttachProp(Animator animator)
        {
            if (!IsValid) throw new System.InvalidOperationException("Template de ferramenta incompleto: " + name);
            if (!animator || !animator.isHuman) throw new System.ArgumentException("O personagem precisa de Animator humanoide.");
            var bone = animator.GetBoneTransform(hand);
            if (!bone) throw new System.InvalidOperationException("O rig não tem o osso " + hand + ".");
            var instance = Instantiate(prop, bone, false);
            instance.name = prop.name + " (" + displayName + ")";
            // O template está em metros no referencial da mão; ossos Mixamo costumam ter escala ~100.
            var handScale = HandScale(animator.transform, bone);
            instance.transform.SetLocalPositionAndRotation(localPosition / handScale, localRotation);
            instance.transform.localScale = EffectiveLocalScale / handScale;
            return instance;
        }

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
