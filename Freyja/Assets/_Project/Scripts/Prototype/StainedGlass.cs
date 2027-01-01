using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Prototype
{
    /// <summary>
    /// Vitrais da igreja. De dia projeta as cores dos vidros no piso, nos bancos e em quem estiver na nave,
    /// seguindo o sol; à noite os vidros brilham por dentro. Não cria luzes. As peças saem de Tools/Igreja180/vitrais.py.
    /// </summary>
    [DefaultExecutionOrder(210)]
    public sealed class StainedGlass : MonoBehaviour
    {
        public const int MaxPanes = 8; // Igual ao tamanho das listas em Vitrais.shader.

        [Serializable]
        public struct Pane
        {
            [Tooltip("Centro do vidro, no espaço da igreja.")] public Vector3 Center;
            [Tooltip("Direita de quem olha o vidro de fora.")] public Vector3 Right;
            [Tooltip("Tamanho da mancha de luz: o vidro mais a folga do desfoque.")] public Vector2 Size;
            [Tooltip("Canto e tamanho na textura desfocada.")] public Vector4 Atlas;
        }

        public Pane[] Panes = Array.Empty<Pane>();
        [SerializeField] private Renderer glass;
        [SerializeField] private Renderer projection;
        [Tooltip("Somem com as paredes e o telhado quando Nilo entra.")]
        [SerializeField] private Renderer[] shell = Array.Empty<Renderer>();
        [SerializeField, ColorUsage(false, true)] private Color dayGlow = new Color(0.30f, 0.30f, 0.30f);
        [SerializeField, ColorUsage(false, true)] private Color nightGlow = new Color(1.25f, 0.95f, 0.62f);

        private const float FullSun = 1.16f; // CoastalDayNight ao meio-dia.
        private static readonly int CenterId = Shader.PropertyToID("_PaneCenter");
        private static readonly int AxisId = Shader.PropertyToID("_PaneAxis");
        private static readonly int AtlasId = Shader.PropertyToID("_PaneAtlas");
        private static readonly int CountId = Shader.PropertyToID("_PaneCount");
        private static readonly int SunId = Shader.PropertyToID("_SunDirection");
        private static readonly int SunColorId = Shader.PropertyToID("_SunColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private BuildingReveal reveal;
        private MaterialPropertyBlock light, glow;
        private Camera view;

        private void OnEnable()
        {
            reveal = GetComponentInParent<BuildingReveal>();
            view = Camera.main;
            if (glass == null || projection == null)
            {
                enabled = false;
                return;
            }
            if (view != null) view.depthTextureMode |= DepthTextureMode.Depth;
            glow = new MaterialPropertyBlock();
            light = new MaterialPropertyBlock();
            var centers = new Vector4[MaxPanes];
            var axes = new Vector4[MaxPanes];
            var atlas = new Vector4[MaxPanes];
            int count = Mathf.Min(Panes.Length, MaxPanes);
            for (int i = 0; i < count; i++)
            {
                Pane pane = Panes[i];
                centers[i] = pane.Center;
                axes[i] = new Vector4(pane.Right.x, pane.Right.z, 1f / pane.Size.x, 1f / pane.Size.y);
                atlas[i] = pane.Atlas;
            }
            light.SetVectorArray(CenterId, centers);
            light.SetVectorArray(AxisId, axes);
            light.SetVectorArray(AtlasId, atlas);
            light.SetFloat(CountId, count);
            projection.shadowCastingMode = ShadowCastingMode.Off;
            projection.enabled = false;
        }

        private void OnDisable()
        {
            if (projection != null) projection.enabled = false;
            foreach (Renderer part in shell) if (part != null) part.enabled = true;
        }

        private void LateUpdate()
        {
            bool open = reveal != null && reveal.RevealAmount > 0f;
            foreach (Renderer part in shell)
                if (part != null && part.enabled == open) part.enabled = !open;

            Light sun = RenderSettings.sun;
            float daylight = sun != null && sun.enabled ? Mathf.Clamp01(sun.intensity / FullSun) : 0f;
            glow.SetColor(EmissionId, Glow(daylight));
            glass.SetPropertyBlock(glow);

            // Com o telhado no lugar, a câmera do jogo não vê a nave. A das cenas pode estar dentro dela.
            bool seen = daylight > 0.01f && (open || view != null && !view.orthographic);
            if (projection.enabled != seen) projection.enabled = seen;
            if (!seen) return;
            light.SetVector(SunId, projection.transform.InverseTransformDirection(-sun.transform.forward));
            light.SetColor(SunColorId, sun.color * daylight);
            projection.SetPropertyBlock(light);
        }

        private Color Glow(float daylight) => Color.Lerp(nightGlow, dayGlow, Mathf.SmoothStep(0f, 1f, daylight));
    }
}
