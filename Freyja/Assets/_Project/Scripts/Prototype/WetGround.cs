using System;
using System.Collections.Generic;
using Freyja.Environment;
using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Prototype
{
    /// <summary>
    /// O chão da ilha na chuva: escurece, junta poças nas pedras e na terra e seca aos poucos, pelas bordas. Quem chove
    /// chama <see cref="Pour"/> a cada quadro; parou de chamar, começa a secar. O terreno é desenhado por
    /// <c>Resources/WetGround.shader</c>; escadas e tábuas do cais mudam de cor sem tocar no material.
    /// </summary>
    [DefaultExecutionOrder(160)] // depois de HeavyRain fechar o céu, que a poça reflete
    [DisallowMultipleComponent]
    public sealed class WetGround : MonoBehaviour
    {
        /// <summary>Quanta água há no chão, de 0 a 1.</summary>
        internal struct Water
        {
            internal const float SoakSeconds = 10f, FillSeconds = 40f;
            // Um ou outro, o que secar mais: o relógio às vezes para, e às vezes pula.
            internal const float DampSeconds = 150f, PuddleSeconds = 300f;
            internal const float DampHours = 2f, PuddleHours = 4f;

            internal float Damp, Puddles;

            internal bool Dry => Damp <= 0f && Puddles <= 0f;

            internal void Advance(bool raining, float seconds, float hours)
            {
                if (raining)
                {
                    Damp = Mathf.MoveTowards(Damp, 1f, seconds / SoakSeconds);
                    Puddles = Mathf.MoveTowards(Puddles, 1f, seconds / FillSeconds);
                    return;
                }
                Damp = Mathf.MoveTowards(Damp, 0f, Mathf.Max(seconds / DampSeconds, hours / DampHours));
                Puddles = Mathf.MoveTowards(Puddles, 0f, Mathf.Max(seconds / PuddleSeconds, hours / PuddleHours));
            }
        }

        private readonly struct Slab
        {
            internal readonly Renderer Renderer;
            internal readonly int Index;
            internal readonly Color Color;
            internal readonly float Gloss;

            internal Slab(Renderer renderer, int index, Material material)
            {
                Renderer = renderer;
                Index = index;
                Color = material.GetColor(ColorId);
                Gloss = material.GetFloat(GlossId);
            }
        }

        private const int RoofSize = 512, SlabSteps = 24;
        private const float Eaves = .35f, SlabDarkness = .38f, SlabGloss = .4f;
        private const string StairsName = "Escadarias", PierName = "Cais_Modular_171", DeckName = "Deque";
        // Um avanço quase de um dia inteiro é o relógio voltando um pouco, e não tempo que passou.
        private const float LongestJump = 23f;

        private static readonly int ColorId = Shader.PropertyToID("_Color"), GlossId = Shader.PropertyToID("_Glossiness");
        private static readonly int DampId = Shader.PropertyToID("_Damp"), PuddlesId = Shader.PropertyToID("_Puddles");
        private static readonly int DropsId = Shader.PropertyToID("_Drops");
        private static readonly int ZenithId = Shader.PropertyToID("_Zenith"), HorizonId = Shader.PropertyToID("_Horizon");

        private readonly List<Slab> slabs = new List<Slab>();
        private Water water;
        private CaisCameraRig rig;
        private CoastalDayNight clock;
        private Material film;
        private Mesh screen;
        private Texture2D roofs;
        private MaterialPropertyBlock block;
        private float lastHour, drops;
        private bool raining, built;
        private int slabStep;

        /// <summary>O chão molhado da cena, criado na primeira chuva.</summary>
        internal static WetGround Shared()
        {
            var ground = FindFirstObjectByType<WetGround>();
            return ground != null ? ground : new GameObject("Chão molhado").AddComponent<WetGround>();
        }

        /// <summary>Chove neste quadro. <paramref name="visibleDrops"/> é a força dos pingos no chão, de 0 a 1.</summary>
        internal void Pour(float visibleDrops)
        {
            raining = true;
            drops = Mathf.Max(drops, visibleDrops);
        }

        /// <summary>Encharca ou seca de uma vez.</summary>
        internal void Settle(bool wet) => water.Damp = water.Puddles = wet ? 1f : 0f;

        /// <summary>Horas do jogo entre dois quadros, com a virada da meia-noite.</summary>
        internal static float Elapsed(float from, float to)
        {
            float hours = Mathf.Repeat(to - from, 24f);
            return hours > LongestJump ? 0f : hours;
        }

        /// <summary>Quanto a camada do terreno escurece molhada e quanta poça segura.</summary>
        internal static (float Dark, float Hold) Soil(string layer) =>
            layer.Contains("Paving") ? (.5f, 1f) :
            layer.Contains("Terra") ? (.5f, .8f) :
            layer.Contains("Sand") ? (.42f, 0f) : (.25f, 0f);

        private void LateUpdate()
        {
            if (rig == null) rig = FindFirstObjectByType<CaisCameraRig>();
            if (clock == null)
            {
                clock = FindFirstObjectByType<CoastalDayNight>();
                if (clock != null) lastHour = clock.Hour;
            }
            float hours = clock != null ? Elapsed(lastHour, clock.Hour) : 0f;
            if (clock != null) lastHour = clock.Hour;
            water.Advance(raining, Time.deltaTime, hours);
            float falling = drops;
            raining = false;
            drops = 0f;

            if (!built && !water.Dry) Build();
            SoakSlabs();
            if (!water.Dry) Draw(falling);
        }

        private void Draw(float falling)
        {
            Camera view = rig != null ? rig.ViewCamera : null;
            if (film == null || view == null) return;
            view.depthTextureMode |= DepthTextureMode.Depth;
            film.SetFloat(DampId, water.Damp);
            film.SetFloat(PuddlesId, water.Puddles);
            film.SetFloat(DropsId, falling);
            Material sky = RenderSettings.skybox;
            if (sky != null && sky.HasProperty(ZenithId) && sky.HasProperty(HorizonId))
            {
                film.SetColor(ZenithId, sky.GetColor(ZenithId));
                film.SetColor(HorizonId, sky.GetColor(HorizonId));
            }
            Graphics.DrawMesh(screen, Matrix4x4.identity, film, 0, view, 0, null, ShadowCastingMode.Off, false);
        }

        private void Build()
        {
            built = true;
            block = new MaterialPropertyBlock();
            Collect(StairsName, null);
            Collect(PierName, DeckName);

            Terrain terrain = Terrain.activeTerrain;
            Shader shader = Resources.Load<Shader>("WetGround");
            if (terrain == null || shader == null || !shader.isSupported)
            {
                Debug.LogWarning("WetGround: sem terreno ou sem shader, o chão não molha.", this);
                return;
            }
            TerrainData data = terrain.terrainData;
            Vector3 corner = terrain.transform.position, size = data.size;
            film = new Material(shader) { hideFlags = HideFlags.DontSave };
            film.SetTexture("_Heights", data.heightmapTexture);
            film.SetVector("_Area", new Vector4(corner.x, corner.z, 1f / size.x, 1f / size.z));
            // O mapa de alturas guarda metade da escala.
            film.SetVector("_Relief", new Vector4(corner.y, size.y * 2f, data.heightmapResolution, IslandWeather.FindSeaLevel()));

            Texture2D[] splats = data.alphamapTextures;
            film.SetTexture("_Splat0", splats.Length > 0 ? splats[0] : Texture2D.blackTexture);
            // Sem a segunda textura, os pesos dela ficam em zero.
            film.SetTexture("_Splat1", splats.Length > 1 ? splats[1] : Texture2D.blackTexture);
            var dark = new Vector4[2];
            var hold = new Vector4[2];
            TerrainLayer[] layers = data.terrainLayers;
            for (int i = 0; i < layers.Length && i < 8; i++)
                (dark[i / 4][i % 4], hold[i / 4][i % 4]) = Soil(layers[i] != null ? layers[i].name : string.Empty);
            film.SetVector("_Dark0", dark[0]);
            film.SetVector("_Dark1", dark[1]);
            film.SetVector("_Hold0", hold[0]);
            film.SetVector("_Hold1", hold[1]);
            roofs = Roofs(corner, size);
            film.SetTexture("_Roofs", roofs);

            // Dois triângulos já no espaço da tela. Os limites só impedem que a câmera os descarte.
            screen = new Mesh
            {
                name = "Chão molhado",
                hideFlags = HideFlags.DontSave,
                vertices = new[] { new Vector3(-1f, -1f), new Vector3(-1f, 1f), new Vector3(1f, 1f), new Vector3(1f, -1f) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
                bounds = new Bounds(corner, Vector3.one * 4000f)
            };
        }

        // Planta das construções com o beiral. O piso de várias casas fica a 2 cm do relevo: só a altura não as separa.
        private static Texture2D Roofs(Vector3 corner, Vector3 size)
        {
            var covered = new byte[RoofSize * RoofSize];
            foreach (BuildingReveal building in FindObjectsByType<BuildingReveal>(FindObjectsSortMode.None))
            {
                Bounds plan = building.Footprint(Eaves);
                int left = Cell(plan.min.x - corner.x, size.x), right = Cell(plan.max.x - corner.x, size.x);
                int near = Cell(plan.min.z - corner.z, size.z), far = Cell(plan.max.z - corner.z, size.z);
                for (int z = near; z <= far; z++)
                    for (int x = left; x <= right; x++)
                        if (building.ContainsColumn(new Vector3(corner.x + (x + .5f) * size.x / RoofSize, plan.center.y,
                                corner.z + (z + .5f) * size.z / RoofSize), Eaves)) covered[z * RoofSize + x] = 255;
            }
            var mask = new Texture2D(RoofSize, RoofSize, TextureFormat.R8, false, true)
            {
                name = "Telhados",
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp
            };
            mask.LoadRawTextureData(covered);
            mask.Apply(false, true);
            return mask;
        }

        internal static int Cell(float along, float length) =>
            Mathf.Clamp(Mathf.FloorToInt(along / length * RoofSize), 0, RoofSize - 1);

        // Degraus e tábuas são malhas, fora do terreno. Só o que está ao ar livre.
        private void Collect(string root, string branch)
        {
            foreach (Transform item in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!item.name.StartsWith(root, StringComparison.Ordinal)) continue;
                Transform from = branch == null ? item : item.Find(branch);
                if (from == null) continue;
                foreach (MeshRenderer part in from.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!part.enabled || BuildingReveal.At(part.bounds.center) != null) continue;
                    Material[] materials = part.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                        if (materials[i] != null && materials[i].HasProperty(ColorId) && materials[i].HasProperty(GlossId))
                            slabs.Add(new Slab(part, i, materials[i]));
                }
            }
        }

        // Em degraus, para não reescrever dezenas de peças a cada quadro.
        private void SoakSlabs()
        {
            int step = Mathf.CeilToInt(water.Damp * SlabSteps);
            if (step == slabStep) return;
            slabStep = step;
            float damp = (float)step / SlabSteps;
            foreach (Slab slab in slabs)
            {
                if (slab.Renderer == null) continue;
                if (step == 0)
                {
                    slab.Renderer.SetPropertyBlock(null, slab.Index);
                    continue;
                }
                Color color = slab.Color * (1f - SlabDarkness * damp);
                color.a = slab.Color.a;
                block.Clear();
                block.SetColor(ColorId, color);
                block.SetFloat(GlossId, Mathf.Max(slab.Gloss, SlabGloss * damp));
                slab.Renderer.SetPropertyBlock(block, slab.Index);
            }
        }

        private void OnDestroy()
        {
            if (film != null) Destroy(film);
            if (screen != null) Destroy(screen);
            if (roofs != null) Destroy(roofs);
        }
    }
}
