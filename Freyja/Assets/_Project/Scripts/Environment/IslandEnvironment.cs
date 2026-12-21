using System.Collections.Generic;
using Freyja.Prototype;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Freyja.Environment
{
    // Transient resources owned by the island clock. No scene or source materials are edited.
    internal sealed class IslandEnvironment
    {
        internal static readonly int Coast = Shader.PropertyToID("_FreyjaLivingCoast");
        private static readonly int Weather = Shader.PropertyToID("_FreyjaWeather");
        private static readonly int Mist = Shader.PropertyToID("_FreyjaMist");
        private static readonly int Sun = Shader.PropertyToID("_FreyjaSunbeam");
        private static readonly int Crown = Shader.PropertyToID("_FreyjaCrown");
        private readonly Light sun;
        private readonly Camera camera;
        private readonly CaisCameraRig rig;
        private readonly List<Vector4> crowns = new();
        private readonly List<(MeshRenderer renderer, Material[] original)> plants = new();
        private readonly Dictionary<(Material, Mesh), Material> variants = new();
        private readonly Material shadows;
        private readonly CommandBuffer capture, filter;
        private readonly Terrain terrain;
        private GlobalWindController breeze;
        private bool filtering;
        private Vector3 direction;
        private float fog, shafts, night;

        internal IslandEnvironment(Light sun)
        {
            this.sun = sun;
            camera = Camera.main;
            if (camera == null || !camera.TryGetComponent(out rig)) return;
            terrain = Terrain.activeTerrain;
            if (terrain != null)
            {
                TerrainData data = terrain.terrainData;
                Vector3 p = terrain.transform.position, size = data.size;
                Shader.SetGlobalTexture("_FreyjaHeights", data.heightmapTexture);
                Shader.SetGlobalVector("_FreyjaTerrain", new Vector4(p.x, p.z, 1f / size.x, 1f / size.z));
                Shader.SetGlobalVector("_FreyjaRelief", new Vector4(p.y, size.y * 2f, 0, 0));
            }

            Shader plant = Resources.Load<Shader>("OccluderWindow");
            if (plant && plant.isSupported)
            {
                BindPlants("Matas", plant, false);
                BindPlants("Coqueiros da praia", plant, false);
                BindPlants("Arbustos", plant, true);
            }

            Shader soft = Resources.Load<Shader>("CoastalShadows");
            if (!soft || !soft.isSupported) return;
            shadows = new Material(soft) { hideFlags = HideFlags.HideAndDontSave };
            // CurrentActive refers to the last blit target within each buffer.
            // A separate buffer restores the engine's shadow mask as destination.
            capture = new CommandBuffer { name = "Freyja • máscara solar" };
            filter = new CommandBuffer { name = "Freyja • penumbra" };
            int copy = Shader.PropertyToID("_FreyjaShadowCopy");
            capture.GetTemporaryRT(copy, -1, -1, 0, FilterMode.Bilinear, RenderTextureFormat.R8, RenderTextureReadWrite.Linear);
            capture.Blit(BuiltinRenderTextureType.CurrentActive, copy);
            filter.Blit(copy, BuiltinRenderTextureType.CurrentActive, shadows);
            filter.ReleaseTemporaryRT(copy);
        }

        private void BindPlants(string group, Shader shader, bool shrub)
        {
            GameObject root = GameObject.Find(group);
            if (!root) return;
            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!renderer.TryGetComponent(out MeshFilter filter) || !filter.sharedMesh) continue;
                Mesh mesh = filter.sharedMesh;
                Bounds b = renderer.bounds;
                if (!shrub)
                    crowns.Add(new Vector4(b.center.x, b.center.y + b.extents.y * .48f,
                        b.center.z, Mathf.Max(b.extents.x, b.extents.z)));
                Material[] original = renderer.sharedMaterials;
                var instance = (Material[])original.Clone();
                for (int i = 0; i < original.Length; ++i)
                {
                    Material source = original[i];
                    if (!source || source.shader.name != "Standard") continue;
                    var key = (source, mesh);
                    if (!variants.TryGetValue(key, out Material material))
                    {
                        material = new Material(source) { shader = shader, renderQueue = source.renderQueue,
                            enableInstancing = true, hideFlags = HideFlags.HideAndDontSave };
                        material.SetOverrideTag("RenderType", source.GetTag("RenderType", false, "Opaque"));
                        // Height in unscaled model units, including palms whose local up is Z.
                        float height = (b.max.y - renderer.transform.position.y) /
                            Mathf.Max(.001f, renderer.transform.lossyScale.y);
                        material.SetVector("_PlantBend", new Vector4(height, shrub ? .065f : .18f,
                            shrub ? .03f : .32f, 0f));
                        variants.Add(key, material);
                    }
                    instance[i] = material;
                }
                plants.Add((renderer, original));
                renderer.sharedMaterials = instance;
            }
        }

        internal void SetLight(float hour, Vector3 toSun, float daylight, Color horizon, Color light,
            bool atmosphere, bool finishing)
        {
            if (!rig) return;
            direction = toSun;
            night = 1f - daylight;
            float dawn = Mathf.Clamp01(1f - Mathf.Abs(hour - 6.25f) / 2.25f);
            fog = atmosphere ? Mathf.SmoothStep(0f, .13f, dawn) : 0f;
            shafts = finishing ? daylight * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.08f, .28f, toSun.y)) : 0f;
            Shader.SetGlobalColor(Mist, Color.Lerp(horizon, new Color(.66f, .8f, .89f), .64f));
            Shader.SetGlobalVector(Sun, new Vector4(toSun.x, toSun.y, toSun.z, light.g));
        }

        internal void Update(bool coast, bool atmosphere, bool finishing)
        {
            if (!rig)
            {
                DetachShadows();
                Shader.SetGlobalVector(Weather, Vector4.zero);
                Shader.SetGlobalFloat(Coast, 0f);
                if (breeze) breeze.enabled = false;
                return;
            }
            if (coast && !GlobalWindController.Active && !breeze)
                breeze = sun.gameObject.AddComponent<GlobalWindController>();
            if (breeze && breeze.enabled != coast) breeze.enabled = coast;
            Shader.SetGlobalFloat(Coast, coast ? 1f : 0f);
            bool soften = atmosphere && sun && sun.shadows == LightShadows.Soft && filter != null;
            if (filtering != soften)
            {
                if (soften)
                {
                    sun.AddCommandBuffer(LightEvent.AfterScreenspaceMask, capture);
                    sun.AddCommandBuffer(LightEvent.AfterScreenspaceMask, filter);
                    filtering = true;
                }
                else DetachShadows();
            }

            bool outdoor = rig.OccupiedBuilding == null;
            float rays = outdoor && finishing ? shafts : 0f;
            if (rays > 0f) rays *= SelectCrown();
            if (filtering)
            {
                float half = camera.orthographic ? camera.orthographicSize :
                    Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f);
                Vector3 local = camera.worldToCameraMatrix.MultiplyVector(direction);
                shadows.SetVector("_LightView", local);
                shadows.SetVector("_ReceiverScale", new Vector4(.5f / (half * camera.aspect), .5f / half, 0, 0));
            }
            Shader.SetGlobalVector(Weather, new Vector4(outdoor && atmosphere ? fog : 0f,
                rays, finishing ? night : 0f, outdoor && finishing && terrain ? 1f : 0f));
        }

        private float SelectCrown()
        {
            Vector3 focus = rig.Target ? rig.Target.position : camera.transform.position;
            float best = 64f, next = 64f;
            Vector4 nearest = Vector4.zero;
            foreach (Vector4 crown in crowns)
            {
                Vector3 delta = (Vector3)crown - focus;
                float distance = (delta - direction * Mathf.Clamp(Vector3.Dot(delta, direction), 0f, 7f)).sqrMagnitude;
                if (distance >= best)
                {
                    next = Mathf.Min(next, distance);
                    continue;
                }
                next = best;
                nearest = crown;
                best = distance;
            }
            Shader.SetGlobalVector(Crown, nearest);
            // Fade through zero as the nearest shaft changes, even when the sun moves.
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((next - best) / 4f));
        }

        private void DetachShadows()
        {
            if (!filtering || !sun) return;
            sun.RemoveCommandBuffer(LightEvent.AfterScreenspaceMask, capture);
            sun.RemoveCommandBuffer(LightEvent.AfterScreenspaceMask, filter);
            filtering = false;
        }

        internal void Dispose()
        {
            DetachShadows();
            capture?.Release();
            filter?.Release();
            if (shadows) Object.Destroy(shadows);
            if (breeze) Object.Destroy(breeze);
            foreach (var plant in plants)
                if (plant.renderer) plant.renderer.sharedMaterials = plant.original;
            foreach (var material in variants.Values) Object.Destroy(material);
        }
    }
}
