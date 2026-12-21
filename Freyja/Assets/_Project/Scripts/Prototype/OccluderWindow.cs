using System.Collections.Generic;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Prototype
{
    // Abre uma janela nas construções e árvores que encobrem o jogador ou quem conversa com ele (spec 216).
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
        private const string WallsName = "Muros de arrimo";
        private static readonly string[] TreesNames = { "Matas", "Coqueiros da praia" };
        private const float LeavesToCover = 2f; // área de folhas por área do raio que esconde o corpo
        private const float LeavesToJoin = 0.5f;
        // Nove amostras do corpo: três alturas, no eixo e nos dois ombros.
        private static readonly float[] BodyHeights = { 0.3f, 0.9f, 1.5f };
        private static readonly float[] BodySides = { -0.18f, 0f, 0.18f };
        private const int CoveredToOpen = 5;
        private const int BlockedToJoin = 2;
        private const int SolidToKeep = 3;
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
        private readonly RaycastHit[] hits = new RaycastHit[64];
        private readonly HashSet<Group> blocking = new HashSet<Group>();
        private MeshRenderer[] sceneMeshes;
        private NpcActivityController[] residents;
        private Transform walls;
        private readonly float[] solidTime = new float[2];
        private readonly float[] solidHold = new float[2];
        private bool attached;
        private int sample;

        internal bool IsOpen => open.Count > 0;

        // Relevo ou muro cobre o personagem e a janela não resolve: cabe à silhueta (spec 218).
        internal bool NeedsSilhouette(int actor) => solidHold[actor] > 0f;

        internal OccluderWindow(Camera camera)
        {
            this.camera = camera;
            shader = Resources.Load<Shader>("OccluderWindow");
            FindBuildings();
        }

        // Toda construção da ilha entra aqui: as que têm interior revelável e as demais filhas dos lotes.
        private void FindBuildings()
        {
            foreach (BuildingReveal reveal in Object.FindObjectsByType<BuildingReveal>(FindObjectsSortMode.None))
                AddGroup(reveal.transform, reveal);
            GameObject retaining = GameObject.Find(WallsName);
            if (retaining != null) walls = retaining.transform;
            foreach (string name in TreesNames)
            {
                GameObject trees = GameObject.Find(name);
                if (trees == null) continue;
                foreach (Transform tree in trees.transform)
                {
                    TreeCover cover = tree.gameObject.activeInHierarchy ? TreeCover.Create(tree) : null;
                    if (cover != null && !groups.ContainsKey(tree)) groups.Add(tree, new Group(tree, null, shader, cover));
                }
            }
            GameObject lots = GameObject.Find(LotsName);
            if (lots == null) return;
            foreach (Transform lot in lots.transform)
            {
                if (lot.GetComponentInChildren<BuildingReveal>(true) == null)
                {
                    AddGroup(lot, null);
                    continue;
                }
                foreach (Transform part in lot)
                    if (part.GetComponentInChildren<BuildingReveal>(true) == null) AddGroup(part, null);
            }
        }

        private void AddGroup(Transform root, BuildingReveal reveal)
        {
            // As versões antigas das casas continuam desativadas na cena.
            if (root.gameObject.activeInHierarchy && !groups.ContainsKey(root)) groups.Add(root, new Group(root, reveal, shader));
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
                int solid = 0;
                // Ao sair da conversa, o recorte do morador fecha no último lugar dele.
                if (actor != null) centers[k] = actor.position + Vector3.up * 0.95f;
                if (allowed && actor != null)
                    foreach (float height in BodyHeights)
                        foreach (float side in BodySides)
                        {
                            Cover cover = FindBlockers(actor, actor.position + Vector3.up * height +
                                camera.transform.right * side, mask);
                            if (cover == Cover.Building) covered++;
                            else if (cover == Cover.Solid) solid++;
                        }
                bool windowOpen = false;
                foreach (Group group in open) windowOpen |= group.Open[k] > 0f;
                // A maioria decide entre abrir a casa e desenhar a silhueta.
                bool hidden = covered + solid >= CoveredToOpen;
                coveredTime[k] = hidden && covered >= solid ? coveredTime[k] + dt : 0f;
                solidTime[k] = hidden && solid > covered ? solidTime[k] + dt : 0f;
                if (coveredTime[k] >= DelaySeconds || !allowed || actor == null) solidHold[k] = 0f;
                else if (solidTime[k] >= DelaySeconds || (solidHold[k] > 0f && solid >= SolidToKeep))
                    solidHold[k] = HoldSeconds;
                else solidHold[k] -= dt;
                // Com a silhueta, a janela dá lugar a ela.
                if (solidHold[k] > 0f)
                    foreach (Group group in open) group.Hold[k] = 0f;
                foreach (Group group in blocking)
                {
                    int blocked = group.Blocked;
                    group.Blocked = 0;
                    if (solidHold[k] > 0f) continue;
                    // Com a janela já aberta, a casa vizinha que cobre parte do corpo se junta a ela.
                    if (group.Open[k] <= 0f && (blocked < BlockedToJoin ||
                        (!windowOpen && coveredTime[k] < DelaySeconds))) continue;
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
            solidHold[0] = solidHold[1] = solidTime[0] = solidTime[1] = 0f;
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

        private Cover FindBlockers(Transform actor, Vector3 point, LayerMask mask)
        {
            Vector3 offset = point - camera.transform.position;
            Vector3 direction = camera.orthographic ? camera.transform.forward : offset.normalized;
            float distance = Mathf.Min(CoveredFar, Vector3.Dot(offset, direction));
            // Com um morro ou muro na frente, recortar a casa não mostraria o personagem.
            int count = Physics.RaycastNonAlloc(point - direction * distance, direction, hits, distance - 0.25f, mask,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (IsSolid(hits[i].collider)) return Cover.Solid;
            sample++;
            bool found = false;
            for (int i = 0; i < count; i++)
                if (!hits[i].collider.transform.IsChildOf(actor)) found |= Block(GroupFor(hits[i].collider));
            // Telhados, empenas e toldos não têm colisor: vale a forma visível.
            var ray = new Ray(point, -direction);
            float leaves = 0f;
            foreach (Group group in groups.Values)
            {
                if (group.Sample == sample) continue;
                if (group.Tree == null)
                {
                    if (group.Covers(ray, distance)) found |= Block(group);
                    continue;
                }
                // Copas ralas escondem juntas o que cada uma deixaria ver.
                float along = group.Tree.Along(ray, distance);
                leaves += along;
                if (along >= LeavesToJoin) Block(group);
            }
            found |= leaves >= LeavesToCover;
            return found ? Cover.Building : Cover.None;
        }

        // Só relevo e muros de arrimo. Móveis, redes e guinchos soltos não contam (spec 218).
        private bool IsSolid(Collider collider)
        {
            return collider is TerrainCollider || (walls != null && collider.transform.IsChildOf(walls));
        }

        private bool Block(Group group)
        {
            if (group == null) return false;
            if (group.Sample == sample) return true;
            group.Sample = sample;
            group.Blocked++;
            blocking.Add(group);
            return true;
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
            for (Transform t = collider.transform; t != null && group == null; t = t.parent)
                groups.TryGetValue(t, out group);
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

        private enum Cover { None, Building, Solid }

        private sealed class Group
        {
            internal readonly BuildingReveal Reveal;
            internal readonly TreeCover Tree;
            internal readonly float[] Open = new float[2];
            internal readonly float[] Hold = new float[2];
            internal readonly float[] Floor = { -100000f, -100000f };
            internal float ResidentTimer;
            internal int Sample;
            internal int Blocked;
            internal bool Collected => parts != null;
            private readonly Transform root;
            private readonly Shader shader;
            private readonly Dictionary<Material, Material> cuts = new Dictionary<Material, Material>();
            private readonly Dictionary<Transform, List<Part>> inside = new Dictionary<Transform, List<Part>>();
            private readonly List<Solid> solids = new List<Solid>();
            private readonly Bounds solidBounds;
            private List<Part> parts;
            private bool shown;

            internal Group(Transform root, BuildingReveal reveal, Shader shader, TreeCover tree = null)
            {
                this.root = root;
                this.shader = shader;
                Reveal = reveal;
                Tree = tree;
                if (tree != null) return;
                foreach (MeshRenderer mesh in root.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!mesh.enabled || !mesh.gameObject.activeInHierarchy || !Solid.IsLarge(mesh.bounds.size) || HasCollider(mesh.transform)) continue;
                    if (solids.Count == 0) solidBounds = mesh.bounds;
                    else solidBounds.Encapsulate(mesh.bounds);
                    solids.Add(new Solid(mesh));
                }
            }

            private bool HasCollider(Transform part)
            {
                for (Transform t = part; t != null; t = t.parent)
                {
                    if (t.TryGetComponent(out Collider collider) && !collider.isTrigger) return true;
                    if (t == root) break;
                }
                return false;
            }

            internal bool Covers(Ray ray, float distance)
            {
                if (solids.Count == 0 || !solidBounds.IntersectRay(ray, out float near) || near > distance) return false;
                foreach (Solid solid in solids)
                    if (solid.Blocks(ray, distance)) return true;
                return false;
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
                cut.SetOverrideTag("RenderType", "OccluderWindow");
                cut.renderQueue = source.renderQueue;
            }
        }

        // Caixa orientada de uma peça visível. Acompanha a inclinação de cada água do telhado.
        private readonly struct Solid
        {
            private const float Skin = 0.05f;
            private readonly Matrix4x4 toLocal;
            private readonly Vector3 min;
            private readonly Vector3 max;

            internal Solid(MeshRenderer mesh)
            {
                toLocal = mesh.transform.worldToLocalMatrix;
                min = mesh.localBounds.min;
                max = mesh.localBounds.max;
            }

            // Postes, vasos e molduras não escondem um corpo.
            internal static bool IsLarge(Vector3 size)
            {
                float largest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                float smallest = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
                return largest > 0.8f && size.x + size.y + size.z - largest - smallest > 0.5f;
            }

            internal bool Blocks(Ray ray, float distance)
            {
                // Sem normalizar a direção local, a distância continua em metros do mundo.
                Vector3 origin = toLocal.MultiplyPoint3x4(ray.origin);
                Vector3 direction = toLocal.MultiplyVector(ray.direction);
                float near = float.NegativeInfinity;
                float far = float.PositiveInfinity;
                for (int axis = 0; axis < 3; axis++)
                {
                    if (Mathf.Abs(direction[axis]) < 1e-7f)
                    {
                        if (origin[axis] < min[axis] || origin[axis] > max[axis]) return false;
                        continue;
                    }
                    float a = (min[axis] - origin[axis]) / direction[axis];
                    float b = (max[axis] - origin[axis]) / direction[axis];
                    near = Mathf.Max(near, Mathf.Min(a, b));
                    far = Mathf.Min(far, Mathf.Max(a, b));
                }
                return near <= far && near > Skin && near < distance;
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
                    if (originals[i].shader.name != "Standard" && !originals[i].HasProperty("_PlantBend"))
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
