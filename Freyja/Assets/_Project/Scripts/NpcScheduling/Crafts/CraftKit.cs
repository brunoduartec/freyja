using System;
using UnityEngine;

namespace Freyja.NpcScheduling.Unity
{
    /// <summary>As ferramentas e peças de trabalho, todas num só modelo: Resources/Oficios/Pecas.fbx.</summary>
    internal static class CraftKit
    {
        private const string Path = "Oficios/Pecas";
        private static GameObject kit;

        internal static GameObject Create(string name, Transform parent)
        {
            if (!kit) kit = Resources.Load<GameObject>(Path);
            Transform model = kit ? kit.transform.Find(name) : null;
            if (!model)
            {
                Debug.LogError("Peça de ofício ausente em Resources/" + Path + ".fbx: " + name);
                return null;
            }
            GameObject piece = UnityEngine.Object.Instantiate(model.gameObject, parent);
            piece.name = name;
            foreach (Transform part in piece.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = parent.gameObject.layer;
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
