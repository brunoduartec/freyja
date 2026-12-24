using System;
using UnityEngine;

namespace Freyja.NpcScheduling.Unity
{
    /// <summary>As ferramentas e peças de trabalho, todas num só modelo: Resources/Oficios/Pecas.fbx.</summary>
    internal static class CraftKit
    {
        private const string Path = "Oficios/Pecas", Paint = "Oficios/Tinta";
        private static GameObject kit;
        private static Material paint;

        internal static GameObject Create(string name, Transform parent)
        {
            if (!kit) kit = Resources.Load<GameObject>(Path);
            if (!paint) paint = Resources.Load<Material>(Paint);
            Transform model = kit ? kit.transform.Find(name) : null;
            if (!model)
            {
                Debug.LogError("Peça de ofício ausente em Resources/" + Path + ".fbx: " + name);
                return null;
            }
            // O modelo guarda o giro e a escala do import. Quem se move é o suporte, com eixos limpos.
            var piece = new GameObject(name);
            piece.transform.SetParent(parent, false);
            GameObject shape = UnityEngine.Object.Instantiate(model.gameObject, piece.transform);
            shape.transform.localPosition = Vector3.zero;
            foreach (Transform part in piece.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = parent.gameObject.layer;
            if (paint)
                foreach (Renderer part in shape.GetComponentsInChildren<Renderer>(true)) part.sharedMaterial = paint;
            return piece;
        }

        /// <summary>O osso da mão e a raiz do morador têm escalas diferentes entre si. A peça mantém o tamanho dela.</summary>
        internal static void Place(Transform piece, Vector3 position, Quaternion rotation, float scale)
        {
            piece.SetPositionAndRotation(position, rotation);
            Vector3 parent = piece.parent ? piece.parent.lossyScale : Vector3.one;
            piece.localScale = new Vector3(scale / parent.x, scale / parent.y, scale / parent.z);
        }
    }
}
