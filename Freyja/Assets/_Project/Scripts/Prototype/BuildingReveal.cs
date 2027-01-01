using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Prototype
{
    [DisallowMultipleComponent]
    public sealed class BuildingReveal : MonoBehaviour
    {
        private const float OccupancyMargin = 0.08f;
        private const float CameraMargin = 0.35f;
        private const float ExitCameraMargin = 1.5f;
        private const float TransitionSeconds = 0.3f;
        private const float WallHeight = 2.6f;
        private const float RevealedHeight = 0.2f;
        private const float FloorSwitchMargin = 0.14f;

        private static readonly List<BuildingReveal> ActiveBuildings = new List<BuildingReveal>();

        [Tooltip("Volume local dos pés do personagem. Inclua tolerância vertical em torno do piso.")]
        public Bounds Interior;
        public bool AdjustOnEntry;
        public float LocalViewYaw;
        [Tooltip("Nome mostrado na tela enquanto o jogador está dentro. Vazio usa o nome do lote.")]
        public string PlaceName;

        public string DisplayName
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(PlaceName)) return PlaceName;
                return transform.parent != null ? transform.parent.name : name;
            }
        }
        public float RevealAmount => Mathf.SmoothStep(0f, 1f, progress);

        [System.Flags]
        public enum Face { Always = 0, Left = 1, Right = 2, Front = 4, Back = 8 }

        [System.Serializable]
        public sealed class Section
        {
            public Face Faces;
            public Renderer[] Structure = System.Array.Empty<Renderer>();
            public Transform[] LowWalls = System.Array.Empty<Transform>();
        }

        [System.Serializable]
        public sealed class Floor
        {
            public Bounds Interior;
            public float Elevation;
            public Bounds[] Areas = System.Array.Empty<Bounds>();
            public Transform[] Details = System.Array.Empty<Transform>();
            public Renderer[] Hidden = System.Array.Empty<Renderer>();
            public Transform[] LowWalls = System.Array.Empty<Transform>();
            public Section[] Sections = System.Array.Empty<Section>();
        }

        [System.Serializable]
        public sealed class Foreground
        {
            public Transform Building;
            public Transform[] Windows;
            private Bounds bounds;
            private Renderer[] meshes;
            private readonly List<RendererState> hidden = new List<RendererState>();

            public void Check(Camera camera, Vector3 feet, Vector3 center, Vector3 halfWidth, Vector3 halfDepth)
            {
                if (Building == null) return;
                if (meshes == null)
                {
                    var parts = new List<Renderer>(Building.GetComponentsInChildren<Renderer>());
                    if (parts.Count == 0) return;
                    bounds = parts[0].bounds;
                    foreach (Renderer part in parts) bounds.Encapsulate(part.bounds);
                    bounds.Expand(0.4f);
                    if (Windows != null)
                        foreach (Transform window in Windows)
                            if (window != null) parts.AddRange(window.GetComponentsInChildren<Renderer>(true));
                    meshes = parts.ToArray();
                }

                Vector3 x = halfWidth * 0.96f;
                Vector3 z = halfDepth * 0.96f;
                if (!Occludes(camera, feet) &&
                    !Occludes(camera, center) &&
                    !Occludes(camera, center + x + z) &&
                    !Occludes(camera, center + x - z) &&
                    !Occludes(camera, center - x + z) &&
                    !Occludes(camera, center - x - z))
                {
                    Restore();
                    return;
                }
                if (hidden.Count != 0) return;
                foreach (Renderer mesh in meshes)
                {
                    if (mesh == null) continue;
                    var state = new RendererState(mesh, Face.Always);
                    hidden.Add(state);
                    state.SetHidden(true);
                }
            }

            private bool Occludes(Camera camera, Vector3 point)
            {
                Vector3 offset = camera.transform.position - point;
                Vector3 direction = camera.orthographic ? -camera.transform.forward : offset.normalized;
                float distance = Vector3.Dot(offset, direction);
                return distance > 0f &&
                    bounds.IntersectRay(new Ray(point, direction), out float hitDistance) && hitDistance < distance;
            }

            public void Restore()
            {
                if (hidden.Count == 0) return;
                foreach (RendererState state in hidden) state.SetHidden(false);
                hidden.Clear();
            }
        }

        [Tooltip("Vizinhos da instância que podem encobrir o personagem durante a órbita.")]
        public Foreground[] Neighbors = System.Array.Empty<Foreground>();
        public Transform[] SceneWindows = System.Array.Empty<Transform>();
        public Section[] Sections = System.Array.Empty<Section>();
        public Floor[] Floors = System.Array.Empty<Floor>();
        [Tooltip("Interior que a câmera do jogo não mostra com a casa fechada. Menu Freyja/Casas/Refazer interiores ocultos.")]
        public Renderer[] Concealed = System.Array.Empty<Renderer>();
        [Tooltip("Interior que só se percebe de perto, pelas janelas e portas. Mesmo menu.")]
        public Renderer[] Distant = System.Array.Empty<Renderer>();
        private readonly List<RendererState> renderers = new List<RendererState>();
        private readonly List<WallState> details = new List<WallState>();
        private readonly List<WallState> walls = new List<WallState>();
        private Face visibleCuts;
        private float appliedProgress = -1f;
        private Transform lastTarget;
        private bool occupied;
        private float progress;
        private Floor activeFloor;
        private bool HasFloors => Floors != null && Floors.Length > 0;

        private void OnEnable()
        {
            ActiveBuildings.Add(this);
        }

        private void OnDisable()
        {
            ActiveBuildings.Remove(this);
            RestoreVisuals();
            lastTarget = null;
            occupied = false;
            progress = 0f;
            activeFloor = null;
        }

        // True enquanto a câmera elevada deve ignorar o fallback de interior.
        public static bool UpdateFor(Transform target, bool elevated, float dt, bool immediate, out BuildingReveal framing)
        {
            framing = null;
            bool keepElevated = false;
            BuildingReveal nextBuilding = null;
            if (elevated && target != null)
            {
                foreach (BuildingReveal building in ActiveBuildings)
                {
                    if (!building.ContainsTarget(target)) continue;
                    nextBuilding = building;
                    if (building.occupied) break;
                }
            }

            // Restore a previous foreground cut before capturing the next building's renderers.
            if (nextBuilding != null)
                foreach (BuildingReveal building in ActiveBuildings)
                    if (building != nextBuilding && building.progress > 0f)
                        building.UpdateReveal(null, false, 0f, true);

            foreach (BuildingReveal building in ActiveBuildings)
            {
                Transform allowed = nextBuilding == null || nextBuilding == building ? target : null;
                keepElevated |= building.UpdateReveal(allowed, elevated, dt, immediate);
                if (building.progress > 0f &&
                    (framing == null || (building.occupied != framing.occupied
                        ? building.occupied : building.progress > framing.progress)))
                    framing = building;
            }
            return keepElevated;
        }

        private bool ContainsTarget(Transform target)
        {
            Vector3 feet = transform.InverseTransformPoint(target.position);
            float margin = occupied && target == lastTarget ? OccupancyMargin : -OccupancyMargin;
            return HasFloors ? FindFloor(feet, margin) != null : ContainsFeet(Interior, feet, margin);
        }

        /// <summary>Interior do piso de entrada, no espaço da construção.</summary>
        internal Bounds EntryBounds
        {
            get
            {
                Floor entry = null;
                foreach (Floor floor in Floors)
                    if (floor != null && (entry == null || floor.Elevation < entry.Elevation)) entry = floor;
                return entry != null ? entry.Interior : Interior;
            }
        }

        /// <summary>A construção ativa com este nome, ou nulo.</summary>
        internal static BuildingReveal Named(string name) => ActiveBuildings.Find(building => building != null && building.DisplayName == name);

        /// <summary>Construção que contém este ponto, ou null do lado de fora.</summary>
        internal static BuildingReveal At(Vector3 point)
        {
            foreach (BuildingReveal building in ActiveBuildings)
                if (building.ContainsPoint(point)) return building;
            return null;
        }

        /// <summary>Quem está em <paramref name="feet"/> está dentro da construção que guarda <paramref name="thing"/>, em qualquer altura.</summary>
        internal static bool Shares(Vector3 feet, Vector3 thing)
        {
            foreach (BuildingReveal building in ActiveBuildings)
                if (building.ContainsPoint(feet) && building.ContainsColumn(thing, 0f)) return true;
            return false;
        }

        /// <summary>Diz se <paramref name="feet"/> está em alguma construção, se alguma guarda <paramref name="thing"/> e se é a mesma.</summary>
        internal static void Roofs(Vector3 feet, Vector3 thing, out bool inside, out bool kept, out bool shared)
        {
            inside = kept = shared = false;
            foreach (BuildingReveal building in ActiveBuildings)
            {
                bool here = building.ContainsPoint(feet), holds = building.ContainsColumn(thing, 0f, 2.5f);
                inside |= here;
                kept |= holds;
                shared |= here && holds;
            }
        }

        internal static bool SameInterior(Vector3 from, Vector3 to)
        {
            foreach (var building in ActiveBuildings)
                if (building.ContainsPoint(from) != building.ContainsPoint(to)) return false;
            return true;
        }

        internal bool ContainsPoint(Vector3 world)
        {
            Vector3 feet = transform.InverseTransformPoint(world);
            if (!HasFloors) return ContainsFeet(Interior, feet, OccupancyMargin);
            foreach (Floor floor in Floors)
                if (floor != null && ContainsFloor(floor, feet, OccupancyMargin)) return true;
            return false;
        }

        // Só a planta: serve para objetos acima ou abaixo da altura dos pés.
        internal bool ContainsColumn(Vector3 world, float margin, float height = 100f)
        {
            Vector3 point = transform.InverseTransformPoint(world);
            if (!HasFloors) return ContainsFeet(Interior, point, margin, height);
            foreach (Floor floor in Floors)
                if (floor != null && ContainsFloor(floor, point, margin, height)) return true;
            return false;
        }

        /// <summary>Caixa de mundo que cobre a planta de todos os pisos.</summary>
        internal Bounds Footprint(float margin)
        {
            var plan = new Bounds(transform.TransformPoint(HasFloors ? Vector3.zero : Interior.center), Vector3.zero);
            if (!HasFloors) Cover(ref plan, Interior, margin);
            else
                foreach (Floor floor in Floors)
                {
                    if (floor == null) continue;
                    Cover(ref plan, floor.Interior, margin);
                    foreach (Bounds area in floor.Areas) Cover(ref plan, area, margin);
                }
            return plan;
        }

        private void Cover(ref Bounds plan, Bounds area, float margin)
        {
            area.Expand(margin * 2f);
            for (int corner = 0; corner < 8; corner++)
                plan.Encapsulate(transform.TransformPoint(area.center + Vector3.Scale(area.extents,
                    new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f))));
        }

        private bool UpdateReveal(Transform target, bool elevated, float dt, bool immediate)
        {
            bool hasTarget = target != null;
            Vector3 feet = hasTarget ? transform.InverseTransformPoint(target.position) : Vector3.zero;
            if (target != lastTarget)
            {
                lastTarget = target;
                occupied = false;
            }

            float margin = occupied ? OccupancyMargin : -OccupancyMargin;
            Floor nextFloor = hasTarget && HasFloors ? FindFloor(feet, margin) : null;
            occupied = hasTarget && (HasFloors ? nextFloor != null : ContainsFeet(Interior, feet, margin));
            if (elevated && nextFloor != null && nextFloor != activeFloor)
            {
                RestoreVisuals();
                activeFloor = nextFloor;
                if (progress > 0f) CaptureVisuals();
            }
            float endpoint = elevated && occupied ? 1f : 0f;
            float next = immediate ? endpoint : Mathf.MoveTowards(progress, endpoint,
                Mathf.Max(0f, dt) / TransitionSeconds);
            if (next != progress)
            {
                if (next == 0f)
                {
                    RestoreVisuals();
                    activeFloor = null;
                }
                else if (progress == 0f)
                    CaptureVisuals();
                progress = next;
            }

            float cameraMargin = progress > 0f ? ExitCameraMargin : CameraMargin;
            if (!elevated || !hasTarget) return false;
            if (!HasFloors) return ContainsFeet(Interior, feet, cameraMargin);
            foreach (Floor floor in Floors)
                if (floor != null && ContainsFloor(floor, feet, cameraMargin)) return true;
            return false;
        }

        private Floor FindFloor(Vector3 feet, float margin)
        {
            Floor best = null;
            float bestDistance = float.PositiveInfinity;
            foreach (Floor floor in Floors)
            {
                if (floor == null) continue;
                bool retaining = occupied && floor == activeFloor;
                if (!ContainsFloor(floor, feet, margin, retaining ? FloorSwitchMargin : 0f)) continue;
                float distance = Mathf.Abs(feet.y - floor.Elevation);
                if (retaining) distance -= 2f * FloorSwitchMargin;
                if (distance >= bestDistance) continue;
                best = floor;
                bestDistance = distance;
            }
            return best;
        }

        private static bool ContainsFloor(Floor floor, Vector3 feet, float margin, float verticalMargin = 0f)
        {
            if (floor.Areas.Length == 0)
                return ContainsFeet(floor.Interior, feet, margin, verticalMargin);
            foreach (Bounds area in floor.Areas)
                if (ContainsFeet(area, feet, margin, verticalMargin)) return true;
            return false;
        }

        private static bool ContainsFeet(Bounds interior, Vector3 feet, float margin, float verticalMargin = 0f)
        {
            Vector3 offset = feet - interior.center;
            Vector3 extents = interior.extents;
            return Mathf.Abs(offset.x) <= Mathf.Max(0f, extents.x + margin)
                && Mathf.Abs(offset.y) <= extents.y + verticalMargin
                && Mathf.Abs(offset.z) <= Mathf.Max(0f, extents.z + margin);
        }

        internal bool TryGetFraming(out Vector3 center, out Vector3 halfWidth, out Vector3 halfDepth)
        {
            center = halfWidth = halfDepth = Vector3.zero;
            if (activeFloor == null) return false;
            Bounds bounds = activeFloor.Interior;
            Vector3 localCenter = bounds.center;
            localCenter.y = activeFloor.Elevation;
            center = transform.TransformPoint(localCenter);
            halfWidth = transform.TransformVector(Vector3.right * bounds.extents.x);
            halfDepth = transform.TransformVector(Vector3.forward * bounds.extents.z);
            return true;
        }

        private void CaptureVisuals()
        {
            if (activeFloor != null)
            {
                CaptureSection(Face.Always, activeFloor.Hidden, activeFloor.LowWalls);
                foreach (Transform detail in activeFloor.Details)
                {
                    if (detail == null) continue;
                    details.Add(new WallState(detail, Face.Always));
                    detail.gameObject.SetActive(true);
                }
                foreach (Section section in activeFloor.Sections)
                    if (section != null) CaptureSection(section.Faces, section.Structure, section.LowWalls);
            }
            else
            {
                foreach (Section section in Sections)
                    if (section != null) CaptureSection(section.Faces, section.Structure, section.LowWalls);
            }

            // Os vidros iluminados são objetos da cena, fora da hierarquia do imóvel.
            Bounds interior = activeFloor != null ? activeFloor.Interior : Interior;
            foreach (Transform window in SceneWindows)
            {
                if (window == null) continue;
                foreach (Renderer glass in window.GetComponentsInChildren<Renderer>(true))
                {
                    Vector3 offset = transform.InverseTransformPoint(glass.bounds.center) - interior.center;
                    // Vidros de pisos superiores devem estar nos renderizadores explícitos de cada piso.
                    if (activeFloor != null && Mathf.Abs(offset.y) > interior.extents.y) continue;
                    float dx = interior.extents.x - Mathf.Abs(offset.x);
                    float dz = interior.extents.z - Mathf.Abs(offset.z);
                    Face side = dx < dz ? (offset.x < 0 ? Face.Left : Face.Right)
                        : (offset.z < 0 ? Face.Front : Face.Back);
                    renderers.Add(new RendererState(glass, side));
                }
            }
        }

        private void CaptureSection(Face faces, Renderer[] structure, Transform[] shortWalls)
        {
            foreach (Renderer renderer in structure)
            {
                if (renderer == null) continue;
                renderers.Add(new RendererState(renderer, faces));
                // A instância da ilha pode substituir a malha original por filhos visuais.
                if (renderer.enabled || renderer.transform.childCount == 0) continue;
                foreach (Renderer replacement in renderer.GetComponentsInChildren<Renderer>(true))
                    if (replacement != renderer) renderers.Add(new RendererState(replacement, faces));
            }
            foreach (Transform wall in shortWalls)
                if (wall != null) walls.Add(new WallState(wall, faces));
        }

        public void FaceCamera(Camera camera)
        {
            Vector3 toCamera = -camera.transform.forward;
            if (lastTarget != null && Neighbors.Length != 0)
            {
                Vector3 feet = lastTarget.position + Vector3.up * 0.25f;
                if (!TryGetFraming(out Vector3 center, out Vector3 halfWidth, out Vector3 halfDepth))
                    center = feet;
                else
                    center += Vector3.up * 0.25f;
                foreach (Foreground neighbor in Neighbors)
                    neighbor.Check(camera, feet, center, halfWidth, halfDepth);
            }
            Vector3 dir = transform.InverseTransformDirection(toCamera);
            Face cuts = Face.Always;
            // Perto de uma vista de perfil, baixar ambas as faces para liberar a soleira.
            const float edge = 0.12f;
            if (dir.x < edge) cuts |= Face.Left;
            if (dir.x > -edge) cuts |= Face.Right;
            if (dir.z < edge) cuts |= Face.Front;
            if (dir.z > -edge) cuts |= Face.Back;
            if (cuts != visibleCuts || appliedProgress < 0f)
            {
                foreach (RendererState state in renderers)
                    state.SetHidden(state.Faces == Face.Always || (state.Faces & cuts) != 0);
            }
            else if (progress == appliedProgress) return;

            visibleCuts = cuts;
            appliedProgress = progress;
            float height = Mathf.Lerp(WallHeight, RevealedHeight, RevealAmount);
            foreach (WallState state in walls)
            {
                if (state.Wall == null) continue;
                bool active = state.Faces == Face.Always || (state.Faces & cuts) != 0;
                Vector3 scale = state.Scale;
                if (active) scale.y = height;
                state.Wall.localScale = scale;
                state.Wall.gameObject.SetActive(active);
            }
        }

        private void RestoreVisuals()
        {
            foreach (Foreground neighbor in Neighbors) neighbor.Restore();
            foreach (WallState detail in details)
                if (detail.Wall != null) detail.Wall.gameObject.SetActive(detail.Active);
            details.Clear();
            foreach (WallState state in walls)
            {
                if (state.Wall == null) continue;
                state.Wall.gameObject.SetActive(state.Active);
                state.Wall.localScale = state.Scale;
            }
            foreach (RendererState state in renderers) state.SetHidden(false);
            walls.Clear();
            renderers.Clear();
            appliedProgress = -1f;
        }

        private readonly struct RendererState
        {
            public readonly Renderer Renderer;
            public readonly ShadowCastingMode ShadowMode;
            public readonly bool RenderingOff;

            public readonly Face Faces;

            public void SetHidden(bool hidden)
            {
                if (Renderer == null) return;
                Renderer.shadowCastingMode = hidden && ShadowMode != ShadowCastingMode.Off
                    ? ShadowCastingMode.ShadowsOnly : ShadowMode;
                Renderer.forceRenderingOff = RenderingOff || (hidden && ShadowMode == ShadowCastingMode.Off);
            }

            public RendererState(Renderer renderer, Face faces)
            {
                Faces = faces;
                Renderer = renderer;
                ShadowMode = renderer.shadowCastingMode;
                RenderingOff = renderer.forceRenderingOff;
            }
        }

        private readonly struct WallState
        {
            public readonly Transform Wall;
            public readonly Vector3 Scale;
            public readonly bool Active;

            public readonly Face Faces;

            public WallState(Transform wall, Face faces)
            {
                Faces = faces;
                Wall = wall;
                Scale = wall.localScale;
                Active = wall.gameObject.activeSelf;
            }
        }
    }
}
