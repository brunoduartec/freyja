using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Prototype
{
    /// <summary>
    /// Contorno do objeto que a tecla de ação vai pegar ou examinar (spec 245). Um por vez, desenhado por cima da cena.
    /// </summary>
    internal sealed class InteractionHighlight
    {
        private const float FadeSeconds = .12f;
        // Em linhas de 1080, para ter a mesma espessura em toda resolução.
        private const float Thickness = 2.5f;
        private const int Directions = 8;
        private const int MarkPass = 0, EdgePass = 1;
        private static readonly int OffsetId = Shader.PropertyToID("_HighlightOffset");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly CommandBuffer buffer = new CommandBuffer { name = "Contorno do objeto ao alcance" };
        private readonly Material material;
        private Camera camera;
        private Transform target;
        private Renderer[] renderers;
        private float weight;
        private int height;
        private bool attached;

        internal InteractionHighlight()
        {
            var shader = Resources.Load<Shader>("InteractionHighlight");
            if (shader != null && shader.isSupported) material = new Material(shader) { hideFlags = HideFlags.DontSave };
        }

        /// <param name="next">Objeto anunciado na placa de ação, ou nulo.</param>
        internal void Refresh(Camera view, Transform next, float deltaTime)
        {
            if (material == null) return;
            if (next == null || view == null)
            {
                Clear();
                return;
            }
            if (next != target)
            {
                target = next;
                renderers = next.GetComponentsInChildren<Renderer>();
                weight = 0f;
                height = 0;
            }
            if (view != camera)
            {
                Detach();
                camera = view;
            }
            weight = Mathf.MoveTowards(weight, 1f, deltaTime / FadeSeconds);
            Color color = IslandUiArt.Ivory;
            color.a = weight;
            material.SetColor(ColorId, color);
            if (height != view.pixelHeight) Build(view.pixelWidth, height = view.pixelHeight);
            if (attached) return;
            camera.AddCommandBuffer(CameraEvent.AfterForwardAlpha, buffer);
            attached = true;
        }

        internal void Clear()
        {
            Detach();
            target = null;
            renderers = null;
            weight = 0f;
        }

        internal void Dispose()
        {
            Clear();
            buffer.Release();
            Object.Destroy(material);
        }

        private void Detach()
        {
            if (attached && camera != null) camera.RemoveCommandBuffer(CameraEvent.AfterForwardAlpha, buffer);
            attached = false;
        }

        // Marca o objeto no estêncil e o repete deslocado em volta, só onde não há marca: vale também para papel no chão.
        private void Build(int width, int lines)
        {
            buffer.Clear();
            Draw(MarkPass);
            float pixels = Mathf.Max(1f, Thickness * lines / 1080f);
            for (int i = 0; i < Directions; i++)
            {
                float angle = i * 2f * Mathf.PI / Directions;
                buffer.SetGlobalVector(OffsetId, new Vector4(Mathf.Cos(angle) * pixels * 2f / width, Mathf.Sin(angle) * pixels * 2f / lines));
                Draw(EdgePass);
            }
        }

        private void Draw(int pass)
        {
            foreach (Renderer part in renderers)
            {
                if (part == null || !part.enabled || !(part is MeshRenderer || part is SkinnedMeshRenderer)) continue;
                for (int i = 0; i < part.sharedMaterials.Length; i++) buffer.DrawRenderer(part, material, i, pass);
            }
        }
    }
}
