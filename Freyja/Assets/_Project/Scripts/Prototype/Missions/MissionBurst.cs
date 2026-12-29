using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>Punhado de cubinhos que salta e cai: poeira, faísca, respingo. Combina com os pixels do jogo.</summary>
    internal sealed class MissionBurst : MonoBehaviour
    {
        // TransparentFX: a gruta esconde as outras camadas.
        private const int Layer = 1;
        private static readonly Color Gold = new Color(1f, .8f, .36f), Dirt = new Color(.62f, .52f, .4f), Water = new Color(.55f, .82f, .88f);
        private static readonly Dictionary<Color, Material> inks = new Dictionary<Color, Material>();

        private readonly List<(Transform Bit, Vector3 Speed, float Size)> bits = new List<(Transform, Vector3, float)>();
        private float age, seconds, weight;

        internal static void Sparks(Vector3 at, int count = 14) => Make(at, count, Gold, 3.2f, .09f, 1.1f, 5f, true);
        internal static void Dust(Vector3 at, int count = 14) => Make(at, count, Dirt, 1.7f, .13f, .9f, 2.2f, false);
        internal static void Splash(Vector3 at, int count = 14) => Make(at, count, Water, 2.6f, .09f, .8f, 8f, false);

        private static void Make(Vector3 at, int count, Color color, float speed, float size, float seconds, float weight, bool glow)
        {
            var burst = new GameObject("Estouro").AddComponent<MissionBurst>();
            burst.transform.position = at;
            burst.seconds = seconds;
            burst.weight = weight;
            for (int i = 0; i < count; i++)
            {
                GameObject bit = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(bit.GetComponent<Collider>());
                bit.layer = Layer;
                bit.transform.SetParent(burst.transform, false);
                bit.transform.localRotation = Random.rotation;
                var renderer = bit.GetComponent<Renderer>();
                renderer.sharedMaterial = Ink(color, glow);
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Vector3 way = Random.onUnitSphere;
                way.y = Mathf.Abs(way.y) + .5f;
                burst.bits.Add((bit.transform, way * speed * Random.Range(.5f, 1f), size * Random.Range(.6f, 1.2f)));
            }
        }

        /// <summary>Dourado que brilha: linhas e marcas no chão.</summary>
        internal static Material Bright => Ink(Gold, true);

        /// <summary>Água rasa, para calhas e poças.</summary>
        internal static Material Wet => Ink(new Color(.30f, .62f, .74f), true, .35f);
        internal static Material Foam => Ink(new Color(.78f, .93f, .96f), true, .5f);

        private static Material Ink(Color color, bool glow, float light = 1.2f)
        {
            if (inks.TryGetValue(color, out Material ink) && ink != null) return ink;
            ink = new Material(Resources.Load<Material>("Missions/Missoes243")) { hideFlags = HideFlags.DontSave, mainTexture = null, color = color };
            if (glow)
            {
                ink.EnableKeyword("_EMISSION");
                ink.SetColor("_EmissionColor", color * light);
            }
            return inks[color] = ink;
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= seconds)
            {
                Destroy(gameObject);
                return;
            }
            float left = 1f - age / seconds;
            for (int i = 0; i < bits.Count; i++)
            {
                (Transform bit, Vector3 speed, float size) = bits[i];
                bit.position += speed * Time.deltaTime;
                bit.localScale = Vector3.one * size * Mathf.Sqrt(left);
                bits[i] = (bit, speed + Vector3.down * weight * Time.deltaTime, size);
            }
        }
    }
}
