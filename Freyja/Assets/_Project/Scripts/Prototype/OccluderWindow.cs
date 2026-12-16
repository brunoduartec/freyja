using System.Collections.Generic;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Prototype
{
    // Abre uma janela nas construções que encobrem o jogador ou quem conversa com ele (spec 216).
    internal sealed class OccluderWindow
    {
        private const float FadeSeconds = 0.3f;
        private const float HoldSeconds = 0.2f;
        private const float DelaySeconds = 0.12f; // passar rente a uma quina não abre a janela
        private const float ResidentCheckSeconds = 0.25f;
        private const float GlassMargin = 0.5f;
        private const float CoveredFar = 60f;
        private const int DepthNormalsPass = 3;
        private const string LotsName = "Lotes";
        private static readonly float[] BodyHeights = { 0.3f, 0.9f, 1.5f };
        private static readonly Vector2 Radius = new Vector2(1.3f, 1.55f);

        private static readonly int ViewProjectionId = Shader.PropertyToID("_WindowViewProjection");
        private static readonly int EyeId = Shader.PropertyToID("_WindowEye");
        private static readonly int ScreenId = Shader.PropertyToID("_WindowScreen");
        private static readonly int EllipsesId = Shader.PropertyToID("_WindowEllipses");
        private static readonly int OpenId = Shader.PropertyToID("_WindowOpen");
        private static readonly int FloorId = Shader.PropertyToID("_WindowFloor");

        private readonly Camera camera;
        private readonly Shader shader;
        private readonly CommandBuffer normals = new CommandBuffer { name = "Janela dos encobertos" };
        private readonly Dictionary<Collider, Group> groupOf = new Dictionary<Collider, Group>();
        private readonly Dictionary<Transform, Group> groups = new Dictionary<Transform, Group>();
        private readonly List<Group> open = new List<Group>();
        private readonly Transform[] actors = new Transform[2];
        private readonly float[] coveredTime = new float[2];
        private readonly Vector3[] centers = new Vector3[2];
        private readonly Vector4[] ellipses = new Vector4[2];
        private readonly RaycastHit[] hits = new RaycastHit[32];
        private readonly HashSet<Group> blocking = new HashSet<Group>();
        private MeshRenderer[] sceneMeshes;
        private NpcActivityController[] residents;
        private bool attached;

        internal bool IsOpen => open.Count > 0;

        internal OccluderWindow(Camera camera)
        {
            this.camera = camera;
            shader = Resources.Load<Shader>("OccluderWindow");
        }

        internal void Tick(Transform player, Transform partner, LayerMask mask, bool allowed, float dt)
        {
            if (shader == null || !shader.isSupported) return;
            dt = Mathf.Max(0f, dt);
            actors[0] = player;
            actors[1] = partner;
            for (int k = 0; k < 2; k++)
            {
                blocking.Clear();
                Transform actor = actors[k];
                int covered = 0;
                // Ao sair da conversa, o recorte do morador fecha no último lugar dele.
                if (actor != null) centers[k] = actor.position + Vector3.up * 0.95f;
                if (allowed && actor != null)
                    foreach (float height in BodyHeights)
                        if (FindBlockers(actor, actor.position + Vector3.up * height, mask)) covered++;
                coveredTime[k] = covered >= 2 ? coveredTime[k] + dt : 0f;
                foreach (Group group in blocking)
                {
                    if (coveredTime[k] < DelaySeconds && group.Open[k] <= 0f) continue;
                    // Quem está dentro da própria casa não abre a casa por fora.
                    if (group.Reveal != null && group.Reveal.ContainsPoint(actor.position)) continue;
                    if (!open.Contains(group))
                    {
                        Show(group);
                        open.Add(group);
                    }
                    group.Hold[k] = HoldSeconds;
                }
            }

            for (int i = open.Count - 1; i >= 0; i--)
            {
                Group group = open[i];
                bool visible = false;
                for (int k = 0; k < 2; k++)
                {
                    bool wanted = allowed && group.Hold[k] > 0f;
                    group.Hold[k] = allowed ? group.Hold[k] - dt : 0f;
                    group.Open[k] = Mathf.MoveTowards(group.Open[k], wanted ? 1f : 0f, dt / FadeSeconds);
                    visible |= wanted || group.Open[k] > 0f;
                    if (actors[k] != null) group.Floor[k] = StandsOn(actors[k], group, mask)
                        ? actors[k].position.y + 0.06f : -100000f;
                }
                if (!visible)
                {
                    group.Restore();
                    open.RemoveAt(i);
                    continue;
                }
                UpdateResidents(group, dt);
                group.Apply();
            }
            Attach(open.Count > 0);
        }

        internal void Clear()
        {
            foreach (Group group in open) group.Restore();
            open.Clear();
            Attach(false);
        }

        internal void Dispose()
        {
            Clear();
            foreach (Group group in groups.Values) group.DestroyMaterials();
            groups.Clear();
            groupOf.Clear();
            normals.Release();
        }

        private bool FindBlockers(Transform actor, Vector3 point, LayerMask mask)
        {
            Vector3 offset = point - camera.transform.position;
            Vector3 direction = camera.orthographic ? camera.transform.forward : offset.normalized;
            float distance = Mathf.Min(CoveredFar, Vector3.Dot(offset, direction));
            // De fora para dentro: as malhas só colidem pela face externa.
            int count = Physics.RaycastNonAlloc(point - direction * distance, direction, hits, distance - 0.25f, mask,
                QueryTriggerInteraction.Ignore);
            // Com um morro na frente, recortar a casa não mostraria o personagem.
            for (int i = 0; i < count; i++)
                if (hits[i].collider is TerrainCollider) return false;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                Collider collider = hits[i].collider;
                if (collider.transform.IsChildOf(actor)) continue;
                Group group = GroupFor(collider);
                if (group == null) continue;
                blocking.Add(group);
                found = true;
            }
            return found;
        }

        private bool StandsOn(Transform actor, Group group, LayerMask mask)
        {
            int count = Physics.RaycastNonAlloc(actor.position + Vector3.up * 0.5f, Vector3.down, hits, 0.8f, mask,
                QueryTriggerInteraction.Ignore);
            float best = float.PositiveInfinity;
            bool result = false;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].distance >= best || hits[i].collider.transform.IsChildOf(actor)) continue;
                best = hits[i].distance;
                result = GroupFor(hits[i].collider) == group;
            }
            return result;
        }

        private Group GroupFor(Collider collider)
        {
            if (groupOf.TryGetValue(collider, out Group group)) return group;
            Transform root = null;
            var reveal = collider.GetComponentInParent<BuildingReveal>(true);
            if (reveal != null) root = reveal.transform;
            else
            {
                // Construções sem interior (oficina, torre, mirante) são filhas diretas dos lotes.
                Transform child = null;
                for (Transform t = collider.transform; t != null; child = t, t = t.parent)
                    if (t.parent != null && t.parent.name == LotsName)
                    {
                        bool shared = child != null && t.GetComponentInChildren<BuildingReveal>(true) != null;
                        root = shared ? child : t;
                        break;
                    }
            }
            if (root != null && !groups.TryGetValue(root, out group))
                groups.Add(root, group = new Group(root, reveal, shader));
            groupOf.Add(collider, group);
            return group;
        }

        private void Show(Group group)
        {
            if (!group.Collected)
            {
                sceneMeshes ??= Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                residents ??= Object.FindObjectsByType<NpcActivityController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                group.Collect(sceneMeshes);
            }
            group.ResidentTimer = 0f;
            group.Show();
            RebuildNormals();
        }

        // Quem está dentro da casa acompanha o recorte dela, para a janela não revelar o interior.
        private void UpdateResidents(Group group, float dt)
        {
            group.ResidentTimer -= dt;
            if (group.Reveal == null || group.ResidentTimer > 0f) return;
            group.ResidentTimer = ResidentCheckSeconds;
            bool changed = false;
            foreach (NpcActivityController resident in residents)
            {
                if (resident == null) continue;
                Transform body = resident.transform;
                bool inside = body != actors[0] && body != actors[1] && group.Reveal.ContainsPoint(body.position);
                changed |= group.SetResident(body, inside);
            }
            if (changed) RebuildNormals();
        }

        private void RebuildNormals()
        {
            normals.Clear();
            foreach (Group group in groups.Values) group.Draw(normals);
        }

        private void Attach(bool value)
        {
            if (value == attached) return;
            attached = value;
            if (value)
            {
                RebuildNormals();
                Camera.onPreCull += BeforeCull;
                if (camera != null) camera.AddCommandBuffer(CameraEvent.AfterDepthNormalsTexture, normals);
            }
            else
            {
                Camera.onPreCull -= BeforeCull;
                if (camera != null) camera.RemoveCommandBuffer(CameraEvent.AfterDepthNormalsTexture, normals);
            }
        }

        // Depois de todos os ajustes da câmera no quadro.
        private void BeforeCull(Camera rendering)
        {
            if (rendering != camera) return;
            Matrix4x4 matrix = camera.projectionMatrix * camera.worldToCameraMatrix;
            for (int k = 0; k < 2; k++)
            {
                Vector3 center = matrix.MultiplyPoint(centers[k]);
                Vector3 side = matrix.MultiplyPoint(centers[k] + camera.transform.right * Radius.x);
                Vector3 top = matrix.MultiplyPoint(centers[k] + camera.transform.up * Radius.y);
                ellipses[k] = new Vector4(center.x, center.y,
                    1f / Mathf.Max(0.0001f, Mathf.Abs(side.x - center.x)),
                    1f / Mathf.Max(0.0001f, Mathf.Abs(top.y - center.y)));
            }
            float cell = Mathf.Max(1f, Mathf.Round(camera.pixelHeight / 360f));
            Shader.SetGlobalMatrix(ViewProjectionId, matrix);
            Shader.SetGlobalVector(EyeId, camera.transform.position);
            Shader.SetGlobalVector(ScreenId, new Vector4(camera.pixelWidth / cell, camera.pixelHeight / cell));
            Shader.SetGlobalVectorArray(EllipsesId, ellipses);
        }

        private sealed class Group
        {
            internal readonly BuildingReveal Reveal;
            internal readonly float[] Open = new float[2];
            internal readonly float[] Hold = new float[2];
            internal readonly float[] Floor = { -100000f, -100000f };
            internal float ResidentTimer;
            internal bool Collected => parts != null;
            private readonly Transform root;
            private readonly Shader shader;
            private readonly Dictionary<Material, Material> cuts = new Dictionary<Material, Material>();
            private readonly Dictionary<Transform, List<Part>> inside = new Dictionary<Transform, List<Part>>();
            private List<Part> parts;
            private bool shown;

            internal Group(Transform root, BuildingReveal reveal, Shader shader)
            {
                this.root = root;
                this.shader = shader;
                Reveal = reveal;
            }

            internal void Collect(MeshRenderer[] scene)
            {
                parts = new List<Part>();
                var bounds = new Bounds(root.position, Vector3.zero);
                bool any = false;
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    parts.Add(new Part(renderer));
                    if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                    if (any) bounds.Encapsulate(renderer.bounds);
                    else bounds = renderer.bounds;
                    any = true;
                }
                if (Reveal == null) return;
                // Vidros iluminados e mobília podem ficar fora da hierarquia do imóvel.
                foreach (MeshRenderer mesh in scene)
                {
                    if (mesh == null || mesh.transform.IsChildOf(root) || !bounds.Contains(mesh.bounds.center)) continue;
                    if (mesh.GetComponentInParent<NpcActivityController>(true) != null) continue;
                    bool glass = mesh.GetComponentInParent<VillageNightLights>(true) != null;
                    if (Reveal.ContainsColumn(mesh.bounds.center, glass ? GlassMargin : 0f)) parts.Add(new Part(mesh));
                }
            }

            internal void Show()
            {
                shown = true;
                foreach (KeyValuePair<Material, Material> pair in cuts)
                    if (pair.Key != null) Copy(pair.Key, pair.Value);
                foreach (Part part in parts) part.Show(this);
            }

            internal bool SetResident(Transform resident, bool value)
            {
                if (inside.TryGetValue(resident, out List<Part> body) == value) return false;
                if (!value)
                {
                    foreach (Part part in body) part.Restore();
                    inside.Remove(resident);
                    return true;
                }
                body = new List<Part>();
                foreach (Renderer renderer in resident.GetComponentsInChildren<Renderer>(true))
                {
                    var part = new Part(renderer);
                    part.Show(this);
                    body.Add(part);
                }
                inside.Add(resident, body);
                return true;
            }

            internal void Apply()
            {
                var amount = new Vector4(Mathf.SmoothStep(0f, 1f, Open[0]), Mathf.SmoothStep(0f, 1f, Open[1]));
                var floor = new Vector4(Floor[0], Floor[1]);
                foreach (Material cut in cuts.Values)
                {
                    cut.SetVector(OpenId, amount);
                    cut.SetVector(FloorId, floor);
                }
            }

            internal void Restore()
            {
                shown = false;
                Open[0] = Open[1] = Hold[0] = Hold[1] = 0f;
                foreach (Part part in parts) part.Restore();
                foreach (List<Part> body in inside.Values)
                    foreach (Part part in body) part.Restore();
                inside.Clear();
            }

            internal void DestroyMaterials()
            {
                foreach (Material cut in cuts.Values) Object.Destroy(cut);
                cuts.Clear();
            }

            internal void Draw(CommandBuffer buffer)
            {
                if (!shown) return;
                foreach (Part part in parts) part.Draw(buffer);
                foreach (List<Part> body in inside.Values)
                    foreach (Part part in body) part.Draw(buffer);
            }

            internal Material Cut(Material source)
            {
                if (cuts.TryGetValue(source, out Material cut)) return cut;
                cut = new Material(source) { hideFlags = HideFlags.DontSave };
                Copy(source, cut);
                cuts.Add(source, cut);
                return cut;
            }

            private void Copy(Material source, Material cut)
            {
                cut.CopyPropertiesFromMaterial(source);
                cut.shader = shader;
                cut.renderQueue = source.renderQueue;
            }
        }

        private sealed class Part
        {
            private readonly Renderer renderer;
            private Material[] originals;
            private Material[] cuts;
            private bool hidden;
            private bool wasOff;

            internal Part(Renderer renderer) => this.renderer = renderer;

            internal void Show(Group group)
            {
                if (renderer == null) return;
                originals = renderer.sharedMaterials;
                cuts = new Material[originals.Length];
                for (int i = 0; i < originals.Length; i++)
                {
                    if (originals[i] == null) continue;
                    if (originals[i].shader.name != "Standard")
                    {
                        // Sem versão recortável: some junto com a janela em vez de flutuar dentro dela.
                        cuts = null;
                        hidden = true;
                        wasOff = renderer.forceRenderingOff;
                        renderer.forceRenderingOff = true;
                        return;
                    }
                    cuts[i] = group.Cut(originals[i]);
                }
                renderer.sharedMaterials = cuts;
            }

            internal void Restore()
            {
                if (renderer != null)
                {
                    if (hidden) renderer.forceRenderingOff = wasOff;
                    else if (cuts != null) renderer.sharedMaterials = originals;
                }
                hidden = false;
                cuts = null;
            }

            internal void Draw(CommandBuffer buffer)
            {
                if (cuts == null || renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy ||
                    renderer.forceRenderingOff || renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly) return;
                for (int i = 0; i < cuts.Length; i++)
                    if (cuts[i] != null && cuts[i].renderQueue <= 2500)
                        buffer.DrawRenderer(renderer, cuts[i], i, DepthNormalsPass);
            }
        }
    }
}
