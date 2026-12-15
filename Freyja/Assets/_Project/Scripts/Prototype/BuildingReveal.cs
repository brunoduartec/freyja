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

        private static readonly List<BuildingReveal> ActiveBuildings = new List<BuildingReveal>();

        [Tooltip("Volume local dos pés do personagem. Inclua tolerância vertical em torno do piso.")]
        public Bounds Interior;
        public bool AdjustOnEntry;
        public float LocalViewYaw;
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
        public sealed class Foreground
        {
            public Transform Building;
            public Transform[] Windows;
            private Bounds bounds;
            private Renderer[] meshes;
            private readonly List<RendererState> hidden = new List<RendererState>();

            public void Check(Vector3 feet, Vector3 toCamera)
            {
                if (Building == null) return;
                if (meshes == null)
                {
                    var parts = new List<Renderer>(Building.GetComponentsInChildren<Renderer>());
                    if (parts.Count == 0) return;
                    bounds = parts[0].bounds;
                    foreach (Renderer part in parts) bounds.Encapsulate(part.bounds);
                    bounds.Expand(0.4f);
                    foreach (Transform window in Windows)
                        if (window != null) parts.AddRange(window.GetComponentsInChildren<Renderer>(true));
                    meshes = parts.ToArray();
                }

                if (!bounds.IntersectRay(new Ray(feet + Vector3.up * 0.25f, toCamera)))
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
        private readonly List<RendererState> renderers = new List<RendererState>();
        private readonly List<WallState> walls = new List<WallState>();
        private Face visibleCuts;
        private float appliedProgress = -1f;
        private Transform lastTarget;
        private bool occupied;
        private float progress;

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
        }

        // True enquanto a câmera elevada deve ignorar o fallback de interior.
        public static bool UpdateFor(Transform target, bool elevated, float dt, bool immediate, out BuildingReveal framing)
        {
            framing = null;
            bool keepElevated = false;
            for (int i = 0; i < ActiveBuildings.Count; i++)
            {
                BuildingReveal building = ActiveBuildings[i];
                keepElevated |= building.UpdateReveal(target, elevated, dt, immediate);
                if (building.progress > 0f &&
                    (framing == null || building.progress > framing.progress))
                    framing = building;
            }
            return keepElevated;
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

            occupied = hasTarget && ContainsFeet(feet, occupied ? OccupancyMargin : -OccupancyMargin);
            float endpoint = elevated && occupied ? 1f : 0f;
            float next = immediate ? endpoint : Mathf.MoveTowards(progress, endpoint,
                Mathf.Max(0f, dt) / TransitionSeconds);
            if (next != progress)
            {
                if (next == 0f)
                    RestoreVisuals();
                else if (progress == 0f)
                    CaptureVisuals();
                progress = next;
            }

            float cameraMargin = progress > 0f ? ExitCameraMargin : CameraMargin;
            return elevated && hasTarget && ContainsFeet(feet, cameraMargin);
        }

        private bool ContainsFeet(Vector3 feet, float margin)
        {
            Vector3 offset = feet - Interior.center;
            Vector3 extents = Interior.extents;
            return Mathf.Abs(offset.x) <= Mathf.Max(0f, extents.x + margin)
                && Mathf.Abs(offset.y) <= extents.y
                && Mathf.Abs(offset.z) <= Mathf.Max(0f, extents.z + margin);
        }

        private void CaptureVisuals()
        {
            foreach (Section section in Sections)
            {
                foreach (Renderer renderer in section.Structure)
                {
                    if (renderer == null) continue;
                    renderers.Add(new RendererState(renderer, section.Faces));
                    // A instância da ilha pode substituir a malha original por filhos visuais.
                    if (renderer.enabled || renderer.transform.childCount == 0) continue;
                    foreach (Renderer replacement in renderer.GetComponentsInChildren<Renderer>(true))
                        if (replacement != renderer) renderers.Add(new RendererState(replacement, section.Faces));
                }
                foreach (Transform wall in section.LowWalls)
                    if (wall != null) walls.Add(new WallState(wall, section.Faces));
            }

            // Os vidros iluminados são objetos da cena, fora da hierarquia do imóvel.
            foreach (Transform window in SceneWindows)
            {
                if (window == null) continue;
                foreach (Renderer glass in window.GetComponentsInChildren<Renderer>(true))
                {
                    Vector3 offset = transform.InverseTransformPoint(glass.bounds.center) - Interior.center;
                    float dx = Interior.extents.x - Mathf.Abs(offset.x);
                    float dz = Interior.extents.z - Mathf.Abs(offset.z);
                    Face side = dx < dz ? (offset.x < 0 ? Face.Left : Face.Right)
                        : (offset.z < 0 ? Face.Front : Face.Back);
                    renderers.Add(new RendererState(glass, side));
                }
            }
        }

        public void FaceCamera(Vector3 toCamera)
        {
            foreach (Foreground neighbor in Neighbors) neighbor.Check(lastTarget.position, toCamera);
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
