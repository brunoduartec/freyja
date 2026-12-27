using UnityEngine;

namespace Freyja.Prototype
{
    internal static class PoliceDock
    {
        public static readonly Vector3 Cover = new(362.2f, 1.52f, -50.06f);

        internal static void StackCrates(Transform parent)
        {
            // A mesma caixa de pesca do galpão. Mantém livre o corredor até a porta.
            var box = GameObject.Find("pier_caixa_de_pesca_reaproveitada_06");
            if (!box) return;
            for (int i = 0; i < 4; i++)
            {
                var basePoint = new Vector3(363.08f, 1.50f + i * .448f, -50.12f);
                var copy = Object.Instantiate(box, basePoint, Quaternion.Euler(0, (i % 2 == 0 ? -4 : 3), 0), parent);
                copy.name = "Caixa de pesca " + (i + 1);
            }
        }

        public static readonly Vector3 Lead = new(367.3f, 1.52f, -48.9f);
        public static readonly Vector3 Second = new(366.3f, 1.52f, -49.45f);
    }
}
