using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    // Acabamento de cada material do cenário: textura, o que aparece onde ela gasta e quanto brilha.
    internal sealed partial class HotelEscape
    {
        private const int LampLimit = 20;
        private static readonly int Awake_ = Shader.PropertyToID("_HotelAwake");
        private static readonly int Lamps = Shader.PropertyToID("_HotelLamps"), Tints = Shader.PropertyToID("_HotelTints");
        private readonly Vector4[] lampAt = new Vector4[LampLimit], lampTint = new Vector4[LampLimit];
        private readonly List<(Light light, float strength)> lamps = new List<(Light, float)>();
        private Shader scenery;

        private Texture2D Pattern(string name) => Resources.Load<Texture2D>("Hotel248/Texturas/" + name);

        private Material Finish(string kind, Color color) => Finish(Own(new Material(scenery) { name = kind, color = color }));

        private Material Finish(Material source)
        {
            if (!scenery) scenery = Resources.Load<Shader>("Hotel248/Cenario");
            var mat = Own(new Material(scenery) { name = source.name, color = source.color });

            void Coat(string texture, float metres, float shine = .08f, float wax = 0)
            {
                mat.mainTexture = Pattern(texture);
                mat.SetFloat("_Metres", metres);
                mat.SetFloat("_Shine", shine);
                mat.SetFloat("_Wax", wax);
            }

            void Worn(string texture, float metres, string hex, float wear, float rim)
            {
                ColorUtility.TryParseHtmlString("#" + hex, out var color);
                mat.SetTexture("_UnderTex", Pattern(texture));
                mat.SetFloat("_UnderMetres", metres);
                mat.SetColor("_Under", color);
                mat.SetFloat("_Wear", wear);
                mat.SetFloat("_Rim", rim);
            }

            string kind = source.name.TrimEnd('1', '2', '3', '4');
            switch (kind)
            {
                case "Cal" or "Sombra" or "Nuvem":
                    Coat("Reboco", 5.333f);
                    Worn("Tijolo", 2.667f, "8c5038", .05f, 0);
                    break;
                case "Areia" or "Cantaria" or "Junta":
                    Coat("Pedra", 2.667f, .12f);
                    Worn("Pedra", 2.667f, "5b6047", .05f, .2f);
                    break;
                case "Laje":
                    Coat("Pedra", 2.667f, .42f, .5f);
                    Worn("Pedra", 2.667f, "4b443f", .035f, .24f);
                    break;
                case "Costa" or "Monte":
                    Coat("Encosta", 30, 0);
                    Worn("Pedra", 14, kind == "Costa" ? "5a6478" : "46566c", .16f, 0);
                    break;
                case "Pinho" or "Verde" or "Sulco" or "Boia" or "Branco" or "Anil":
                    Coat("Pintura", 2.667f, .3f);
                    Worn("Madeira", 2.667f, kind is "Branco" or "Boia" or "Anil" ? "7d5b41" : "8a6746", .045f, .3f);
                    break;
                case "Noz" or "Cedro" or "Couro":
                    Coat("Madeira", 2.667f, .3f, .28f);
                    Worn("Madeira", 2.667f, kind == "Noz" ? "7a5747" : "a87953", .03f, .3f);
                    break;
                case "Tabua":
                    Coat("Madeira", 2.667f, .4f, .4f);
                    Worn("Madeira", 2.667f, "3a2d31", .03f, .34f);
                    break;
                case "Telha" or "Vaso":
                    Coat("Barro", 1.333f, .1f, .35f);
                    Worn("Pedra", 2.667f, "6b7156", .06f, .16f);
                    break;
                case "Esmalte" or "Marfim" or "Cobalto" or "Azul":
                    Coat("Louca", 1.333f, .52f);
                    Worn("Pedra", 2.667f, "8d7a68", .02f, .13f);
                    break;
                case "Ferro" or "Bronze" or "Ouro" or "AcoFrio":
                    Coat("Metal", 1.333f, .46f);
                    mat.SetFloat("_Metallic", .35f);
                    Worn("Barro", 1.333f, "7a4630", kind == "Ferro" ? .1f : .05f, .12f);
                    break;
                case "TelaMar" or "TelaSombra" or "TelaPele" or "TelaClara" or "Ceu" or "Tinta":
                    Coat("Tecido", .8f, .3f);
                    Worn("Tecido", .8f, "5b4a3c", 0, 0);
                    break;
                case "Folha" or "Lima" or "Musgo" or "Rosa" or "Flor":
                    Coat("Folha", .8f, .22f);
                    Worn("Folha", .8f, "33402c", 0, 0);
                    break;
                case "Vidro" or "Chama":
                    Coat("Louca", 1.333f, .5f);
                    Worn("Louca", 1.333f, "ffffff", 0, 0);
                    mat.SetColor("_Glow", kind == "Chama" ? new Color(6.4f, 3.7f, 1.35f) : new Color(1.25f, .74f, .32f));
                    mat.SetFloat("_Pane", kind == "Vidro" ? 1 : 0);
                    break;
                case "Vidraca":
                    Coat("Louca", 1.333f, .86f);
                    Worn("Louca", 1.333f, "ffffff", 0, 0);
                    mat.SetColor("_Glow", new Color(.05f, .11f, .17f));
                    mat.SetFloat("_Pane", 1);
                    break;
                default:
                    Coat("Tecido", .8f, .04f);
                    mat.SetFloat("_Wet", .3f);
                    Worn("Tecido", .8f, "5b4a3c", 0, 0);
                    break;
            }
            return mat;
        }

        // O chão molhado e o piso encerado repetem os lampiões. A chama oscila junto com a luz.
        private void ShineLamps()
        {
            float t = Time.time;
            for (int i = 0; i < lamps.Count; i++)
            {
                var (lamp, strength) = lamps[i];
                float flame = 1 + .09f * (Mathf.PerlinNoise(t * 5.3f, i * 7.1f) - .5f) + .16f * (Mathf.PerlinNoise(t * 1.1f, i * 3.7f + 40) - .5f);
                lamp.intensity = strength * flame;
                if (i >= LampLimit - 1) continue;
                Vector3 at = lamp.transform.position;
                Vector3 local = at - origin;
                lampAt[i] = new Vector4(at.x, at.y, at.z, local.z > 6.9f || local.x > 4.2f ? 1 : 0);
                lampTint[i] = lamp.color.linear * (1.5f * flame);
            }
            Vector3 ghost = halo.transform.position;
            lampAt[LampLimit - 1] = new Vector4(ghost.x, ghost.y + .3f, ghost.z, ghost.z - origin.z > 6.9f ? 1 : 0);
            lampTint[LampLimit - 1] = new Color(.12f, .55f, 1) * halo.intensity;
            Shader.SetGlobalVectorArray(Lamps, lampAt);
            Shader.SetGlobalVectorArray(Tints, lampTint);
        }
    }
}
