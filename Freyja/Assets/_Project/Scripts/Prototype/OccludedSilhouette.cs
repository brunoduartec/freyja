using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Prototype
{
    // Mostra a silhueta do jogador ou de quem conversa com ele atrás de relevo e muros (spec 218).
    internal sealed class OccludedSilhouette
    {
        private const float FadeSeconds = 0.2f;
        private static readonly int BodyId = Shader.PropertyToID("_SilhouetteBody");
        private static readonly int SizeId = Shader.PropertyToID("_SilhouetteSize");
        private static readonly int WeightId = Shader.PropertyToID("_Weight");

        private readonly Camera camera;
        private readonly Shader shader;
        private readonly Actor[] actors = { new Actor(), new Actor() };
        private readonly CommandBuffer body = new CommandBuffer { name = "Silhueta: corpo" };
        private readonly CommandBuffer normals = new CommandBuffer { name = "Silhueta: normais" };
        private readonly CommandBuffer compose = new CommandBuffer { name = "Silhueta: compor" };
        private Material screen;
        private RenderTexture target;
        private bool attached;

        internal bool IsVisible => attached;

        internal OccludedSilhouette(Camera camera)
        {
            this.camera = camera;
            shader = Resources.Load<Shader>("OccludedSilhouette");
        }

        internal void Tick(Transform player, bool playerHidden, Transform partner, bool partnerHidden, float dt)
        {
            if (shader == null || !shader.isSupported) return;
            float step = Mathf.Max(0f, dt) / FadeSeconds;
            bool visible = Step(actors[0], player, playerHidden, step);
            visible |= Step(actors[1], partner, partnerHidden, step);
            Attach(visible);
        }

        private bool Step(Actor actor, Transform root, bool hidden, float step)
        {
            // Ao fim da conversa, a silhueta do morador termina de sumir sobre ele.
            if (root != null && actor.Root != root)
            {
                actor.Root = root;
                actor.Weight = 0f;
                actor.Renderers = root.GetComponentsInChildren<Renderer>(true);
            }
            actor.Weight = Mathf.MoveTowards(actor.Weight, hidden && root != null ? 1f : 0f, step);
            if (actor.Weight <= 0f) return false;
            if (actor.Material == null) actor.Material = new Material(shader) { hideFlags = HideFlags.DontSave };
            actor.Material.SetFloat(WeightId, Mathf.SmoothStep(0f, 1f, actor.Weight));
            return true;
        }

        internal void Clear()
        {
            foreach (Actor actor in actors) actor.Weight = 0f;
            Attach(false);
        }

        internal void Dispose()
        {
            Clear();
            foreach (Actor actor in actors) Object.Destroy(actor.Material);
            Object.Destroy(screen);
            ReleaseTarget();
            body.Release();
            normals.Release();
            compose.Release();
        }

        private void Attach(bool value)
        {
            if (value == attached) return;
            attached = value;
            if (value)
            {
                if (screen == null) screen = new Material(shader) { hideFlags = HideFlags.DontSave };
                Camera.onPreCull += BeforeCull;
                if (camera == null) return;
                camera.AddCommandBuffer(CameraEvent.AfterDepthTexture, body);
                camera.AddCommandBuffer(CameraEvent.AfterDepthNormalsTexture, normals);
                camera.AddCommandBuffer(CameraEvent.AfterForwardAlpha, compose);
                return;
            }
            Camera.onPreCull -= BeforeCull;
            if (camera != null)
            {
                camera.RemoveCommandBuffer(CameraEvent.AfterDepthTexture, body);
                camera.RemoveCommandBuffer(CameraEvent.AfterDepthNormalsTexture, normals);
                camera.RemoveCommandBuffer(CameraEvent.AfterForwardAlpha, compose);
            }
            ReleaseTarget();
        }

        private void BeforeCull(Camera rendering)
        {
            if (rendering != camera) return;
            int width = camera.pixelWidth;
            int height = camera.pixelHeight;
            if (target == null || target.width != width || target.height != height)
            {
                ReleaseTarget();
                target = new RenderTexture(width, height, 24, RenderTextureFormat.RGFloat, RenderTextureReadWrite.Linear)
                {
                    name = "Silhueta dos encobertos",
                    filterMode = FilterMode.Point,
                    hideFlags = HideFlags.DontSave
                };
            }

            body.Clear();
            body.SetRenderTarget(target);
            body.ClearRenderTarget(true, true, Color.clear);
            foreach (Actor actor in actors)
            {
                if (actor.Weight <= 0f || actor.Root == null) continue;
                foreach (Renderer renderer in actor.Renderers)
                {
                    if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy ||
                        renderer.forceRenderingOff || renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly ||
                        !(renderer is MeshRenderer || renderer is SkinnedMeshRenderer)) continue;
                    for (int i = 0; i < renderer.sharedMaterials.Length; i++)
                        body.DrawRenderer(renderer, actor.Material, i, 0);
                }
            }
            body.SetGlobalTexture(BodyId, target);
            body.SetGlobalVector(SizeId, new Vector4(width, height, Mathf.Max(1f, Mathf.Round(height / 270f))));

            normals.Clear();
            normals.DrawProcedural(Matrix4x4.identity, screen, 1, MeshTopology.Triangles, 3);
            compose.Clear();
            compose.DrawProcedural(Matrix4x4.identity, screen, 2, MeshTopology.Triangles, 3);
        }

        private void ReleaseTarget()
        {
            if (target == null) return;
            target.Release();
            Object.Destroy(target);
            target = null;
        }

        private sealed class Actor
        {
            internal Transform Root;
            internal Renderer[] Renderers;
            internal Material Material;
            internal float Weight;
        }
    }
}
