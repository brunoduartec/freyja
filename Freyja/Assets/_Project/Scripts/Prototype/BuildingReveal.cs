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
        [Tooltip("Inclinação mínima para enxergar por cima dos imóveis vizinhos. Zero mantém a câmera exterior.")]
        [Range(0, 85)] public float InteriorPitch;
        public float RevealAmount => Mathf.SmoothStep(0f, 1f, progress);
        public Renderer[] Structure;
        public Transform[] LowWalls;

        private RendererState[] structureStates;
        private WallState[] wallStates;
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
                if (building.InteriorPitch > 0f && building.progress > 0f &&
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
                else
                {
                    if (progress == 0f)
                        CaptureVisuals();
                    SetWallHeight(Mathf.Lerp(WallHeight, RevealedHeight, next));
                }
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
            structureStates = new RendererState[Structure?.Length ?? 0];
            for (int i = 0; i < structureStates.Length; i++)
            {
                Renderer renderer = Structure[i];
                if (renderer == null) continue;

                structureStates[i] = new RendererState(renderer);
                if (renderer.shadowCastingMode == ShadowCastingMode.Off)
                {
                    if (!renderer.forceRenderingOff) renderer.forceRenderingOff = true;
                }
                else if (renderer.shadowCastingMode != ShadowCastingMode.ShadowsOnly)
                    renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }

            wallStates = new WallState[LowWalls?.Length ?? 0];
            for (int i = 0; i < wallStates.Length; i++)
            {
                Transform wall = LowWalls[i];
                if (wall != null) wallStates[i] = new WallState(wall);
            }
        }

        private void SetWallHeight(float height)
        {
            foreach (WallState state in wallStates)
            {
                if (state.Wall == null) continue;
                Vector3 scale = state.Scale;
                scale.y = height;
                state.Wall.localScale = scale;
                if (!state.Wall.gameObject.activeSelf)
                    state.Wall.gameObject.SetActive(true);
            }
        }

        private void RestoreVisuals()
        {
            if (wallStates != null)
            {
                foreach (WallState state in wallStates)
                {
                    if (state.Wall == null) continue;
                    state.Wall.gameObject.SetActive(state.Active);
                    state.Wall.localScale = state.Scale;
                }
                wallStates = null;
            }

            if (structureStates != null)
            {
                for (int i = structureStates.Length - 1; i >= 0; i--)
                {
                    RendererState state = structureStates[i];
                    if (state.Renderer == null) continue;
                    if (state.Renderer.shadowCastingMode != state.ShadowMode)
                        state.Renderer.shadowCastingMode = state.ShadowMode;
                    if (state.Renderer.forceRenderingOff != state.RenderingOff)
                        state.Renderer.forceRenderingOff = state.RenderingOff;
                }
                structureStates = null;
            }
        }

        private readonly struct RendererState
        {
            public readonly Renderer Renderer;
            public readonly ShadowCastingMode ShadowMode;
            public readonly bool RenderingOff;

            public RendererState(Renderer renderer)
            {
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

            public WallState(Transform wall)
            {
                Wall = wall;
                Scale = wall.localScale;
                Active = wall.gameObject.activeSelf;
            }
        }
    }
}
