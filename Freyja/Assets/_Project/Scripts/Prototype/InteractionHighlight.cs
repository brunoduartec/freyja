using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Prototype
{
    /// <summary>
    /// Contorno do objeto que a tecla de ação vai pegar ou examinar (spec 245), desenhado por cima da cena. Os outros
    /// objetos usáveis em volta ganham um mais fino e fraco.
    /// </summary>
    internal sealed class InteractionHighlight
    {
        private const float FadeSeconds = .12f;
        // Em linhas de 1080, para ter a mesma espessura em toda resolução.
        private const float Thickness = 2.5f, FaintThickness = 1.5f;
        private const int Directions = 8;
        private const int MarkPass = 0, EdgePass = 1;
        private static readonly int OffsetId = Shader.PropertyToID("_HighlightOffset");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        /// <summary>Um objeto contornado. Cada um tem o próprio material, para a opacidade mudar sem refazer os comandos.</summary>
        private sealed class Slot
        {
            internal Material Paint;
            internal Transform Thing;
            internal Vector3 Place;
            internal Renderer[] Parts;
            internal float Weight;
        }

        private readonly CommandBuffer buffer = new CommandBuffer { name = "Contorno dos objetos ao alcance" };
        // O primeiro é o anunciado; os demais, os em volta.
        private readonly Slot[] slots = new Slot[NearbyHighlights.Limit + 1];
        private Camera camera;
        private int height;
        private bool attached, stale;

        internal InteractionHighlight()
        {
            var shader = Resources.Load<Shader>("InteractionHighlight");
            if (shader == null || !shader.isSupported) return;
            for (int i = 0; i < slots.Length; i++)
                slots[i] = new Slot { Paint = new Material(shader) { hideFlags = HideFlags.DontSave } };
        }

        private bool Supported => slots[0] != null;

        /// <summary>Troca os objetos em volta. Quem continua na lista não recomeça a aparecer.</summary>
        internal void SetAround(List<HighlightCandidate> around)
        {
            if (!Supported) return;
            for (int i = 1; i < slots.Length; i++)
                if (slots[i].Thing != null && IndexOf(around, slots[i].Thing) < 0) Assign(slots[i], null);
            foreach (HighlightCandidate each in around)
            {
                Slot slot = null;
                for (int i = 1; i < slots.Length; i++)
                {
                    if (slots[i].Thing == each.Thing)
                    {
                        slot = slots[i];
                        break;
                    }
                    if (slot == null && slots[i].Thing == null) slot = slots[i];
                }
                if (slot == null) continue;
                if (slot.Thing != each.Thing) Assign(slot, each.Thing);
                slot.Place = each.Place;
            }
        }

        private static int IndexOf(List<HighlightCandidate> list, Transform thing)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i].Thing == thing) return i;
            return -1;
        }

        /// <param name="next">Objeto anunciado na placa de ação, ou nulo.</param>
        internal void Refresh(Camera view, Transform next, Vector3 player, float deltaTime)
        {
            if (!Supported) return;
            if (view == null)
            {
                Clear();
                return;
            }
            if (next != slots[0].Thing) Assign(slots[0], next);
            if (view != camera)
            {
                Detach();
                camera = view;
                stale = true;
            }
            bool any = false;
            for (int i = 0; i < slots.Length; i++)
            {
                Slot slot = slots[i];
                if (slot.Parts == null) continue;
                // Pego, gasto ou desligado: o contorno não fica no ar.
                if (slot.Thing == null || !slot.Thing.gameObject.activeInHierarchy)
                {
                    Assign(slot, null);
                    continue;
                }
                any = true;
                slot.Weight = Mathf.MoveTowards(slot.Weight, 1f, deltaTime / FadeSeconds);
                Color color = IslandUiArt.Ivory;
                color.a = slot.Weight * (i == 0 ? 1f : NearbyHighlights.Alpha(Vector3.Distance(player, slot.Place)));
                slot.Paint.SetColor(ColorId, color);
            }
            if (!any)
            {
                Detach();
                return;
            }
            if (stale || height != view.pixelHeight) Build(view.pixelWidth, height = view.pixelHeight);
            if (attached) return;
            camera.AddCommandBuffer(CameraEvent.AfterForwardAlpha, buffer);
            attached = true;
        }

        internal void Clear()
        {
            Detach();
            if (!Supported) return;
            foreach (Slot slot in slots) Assign(slot, null);
        }

        internal void Dispose()
        {
            Clear();
            buffer.Release();
            if (!Supported) return;
            foreach (Slot slot in slots) Object.Destroy(slot.Paint);
        }

        private void Assign(Slot slot, Transform thing)
        {
            slot.Thing = thing;
            slot.Parts = thing != null ? thing.GetComponentsInChildren<Renderer>() : null;
            slot.Weight = 0f;
            stale = true;
        }

        private void Detach()
        {
            if (attached && camera != null) camera.RemoveCommandBuffer(CameraEvent.AfterForwardAlpha, buffer);
            attached = false;
        }

        // Marca os objetos no estêncil e os repete deslocados em volta, só onde não há marca: vale também para papel no chão.
        private void Build(int width, int lines)
        {
            stale = false;
            buffer.Clear();
            foreach (Slot slot in slots) Draw(slot, MarkPass);
            // O anunciado vem primeiro e fica com os pontos que os vizinhos também pintariam.
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].Parts == null) continue;
                float pixels = Mathf.Max(1f, (i == 0 ? Thickness : FaintThickness) * lines / 1080f);
                for (int turn = 0; turn < Directions; turn++)
                {
                    float angle = turn * 2f * Mathf.PI / Directions;
                    buffer.SetGlobalVector(OffsetId, new Vector4(Mathf.Cos(angle) * pixels * 2f / width, Mathf.Sin(angle) * pixels * 2f / lines));
                    Draw(slots[i], EdgePass);
                }
            }
        }

        private void Draw(Slot slot, int pass)
        {
            // O anunciado não se repete entre os vizinhos.
            if (slot.Parts == null || slot != slots[0] && slot.Thing == slots[0].Thing) return;
            foreach (Renderer part in slot.Parts)
            {
                if (part == null || !part.enabled || !(part is MeshRenderer || part is SkinnedMeshRenderer)) continue;
                for (int i = 0; i < part.sharedMaterials.Length; i++) buffer.DrawRenderer(part, slot.Paint, i, pass);
            }
        }
    }
}
