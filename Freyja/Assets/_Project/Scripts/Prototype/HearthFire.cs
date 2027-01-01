using System;
using System.Collections.Generic;
using Freyja.Environment;
using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Prototype
{
    /// <summary>
    /// Fogo dentro das casas (spec 242): forno, fogões, vapor das panelas e velas. Fogão e forno seguem a chaminé
    /// da casa. Não cria luzes: só faz tremular as que já existem.
    /// </summary>
    [DefaultExecutionOrder(210)]
    public sealed class HearthFire : MonoBehaviour
    {
        public enum Shape { Oven, Grate, Plate, Candle, Steam }

        [Serializable]
        public sealed class Fire
        {
            public Shape Shape;
            [Tooltip("O fogo aparece e some junto com esta peça.")] public Renderer Host;
            [Tooltip("Chaminé que diz se está aceso. Vazio: sempre aceso.")] public Renderer Stack;
            [Tooltip("Luz que tremula com o fogo.")] public Light Light;
            public Vector3 Position;
            public Quaternion Rotation = Quaternion.identity;
            public Vector3 Scale = Vector3.one;
        }

        public Fire[] Fires = Array.Empty<Fire>();
        [SerializeField] private Material fireMaterial;
        [SerializeField] private Material steamMaterial;

        private const float CheckSeconds = 0.25f;
        private const float KindleSeconds = 3f;
        private const float SettleSeconds = 5f; // Ao abrir a ilha, o fogo já estava aceso.
        private const float RestingFlames = 0.5f;
        private const int OutlinePass = 2;
        private static readonly int FireId = Shader.PropertyToID("_Fogo");
        private static readonly int FlowId = Shader.PropertyToID("_Fluxo");
        private static readonly int LifeId = Shader.PropertyToID("_Life");

        private sealed class Flame
        {
            internal Fire Source;
            internal MeshRenderer Renderer;
            internal SmokeFlow Steam;
            internal float Level = -1f, Target, Intensity, Seed;
        }

        private readonly List<Flame> flames = new List<Flame>();
        private readonly List<Mesh> meshes = new List<Mesh>();
        private MaterialPropertyBlock properties;
        private CommandBuffer outline;
        private ChimneySmoke smoke;
        private CoastalDayNight clock;
        private Camera view;
        private float nextCheck;

        private void OnEnable()
        {
            smoke = FindFirstObjectByType<ChimneySmoke>();
            clock = FindFirstObjectByType<CoastalDayNight>();
            view = Camera.main;
            if (fireMaterial == null || steamMaterial == null || smoke == null || clock == null || view == null)
            {
                enabled = false;
                return;
            }
            properties = new MaterialPropertyBlock();
            var shapes = new Dictionary<Shape, Mesh>();
            foreach (Fire fire in Fires)
            {
                if (fire.Host == null) continue;
                bool steam = fire.Shape == Shape.Steam;
                if (!shapes.TryGetValue(fire.Shape, out Mesh mesh))
                {
                    mesh = shapes[fire.Shape] = steam
                        ? ChimneySmoke.BuildPuffs(new Bounds(Vector3.up * 0.35f, new Vector3(0.5f, 0.9f, 0.5f)))
                        : FireMeshes.Build(fire.Shape);
                    meshes.Add(mesh);
                }
                var part = new GameObject(fire.Shape.ToString()) { hideFlags = HideFlags.DontSave, layer = gameObject.layer };
                part.transform.SetParent(transform, false);
                part.transform.SetPositionAndRotation(fire.Position, fire.Rotation);
                part.transform.localScale = fire.Scale;
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = steam ? steamMaterial : fireMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.enabled = false;
                flames.Add(new Flame
                {
                    Source = fire, Renderer = renderer, Steam = new SmokeFlow(steamMaterial.GetFloat(LifeId)),
                    Intensity = fire.Light != null ? fire.Light.intensity : 0f, Seed = flames.Count * 0.37f
                });
            }
            outline = new CommandBuffer { name = "Contorno do fogo" };
            view.AddCommandBuffer(CameraEvent.AfterDepthNormalsTexture, outline);
            nextCheck = 0f;
        }

        private void OnDisable()
        {
            if (view != null && outline != null) view.RemoveCommandBuffer(CameraEvent.AfterDepthNormalsTexture, outline);
            outline?.Release();
            outline = null;
            foreach (Flame flame in flames)
            {
                if (flame.Source.Light != null) flame.Source.Light.intensity = flame.Intensity;
                if (flame.Renderer != null) Destroy(flame.Renderer.gameObject);
            }
            flames.Clear();
            foreach (Mesh mesh in meshes) if (mesh != null) Destroy(mesh);
            meshes.Clear();
        }

        private void LateUpdate()
        {
            float now = Time.timeSinceLevelLoad; // O tempo do shader (_Time.y).
            bool settled = now < SettleSeconds;
            if (now >= nextCheck)
            {
                nextCheck = now + CheckSeconds;
                foreach (Flame flame in flames) Check(flame, now, settled);
            }

            outline.Clear();
            bool drawn = (view.cullingMask & 1 << gameObject.layer) != 0;
            foreach (Flame flame in flames)
            {
                Fire source = flame.Source;
                bool lit;
                if (source.Shape == Shape.Steam) lit = flame.Steam.Alive(now);
                else
                {
                    float level = settled ? flame.Target : Mathf.MoveTowards(flame.Level, flame.Target, Time.deltaTime / KindleSeconds);
                    if (level != flame.Level) SetLevel(flame, level);
                    lit = level > 0f || source.Shape == Shape.Oven;
                }
                bool visible = lit && ChimneySmoke.IsShown(source.Host);
                if (flame.Renderer.enabled != visible) flame.Renderer.enabled = visible;
                // O traço comeria a chama da vela, que tem poucos pixels.
                if (visible && drawn && source.Shape != Shape.Candle) outline.DrawRenderer(flame.Renderer, flame.Renderer.sharedMaterial, 0, OutlinePass);
                if (source.Light != null && source.Light.enabled)
                    source.Light.intensity = flame.Intensity * Mathf.Lerp(0.6f, 1f, flame.Level) * Flicker(now, flame.Seed);
            }
        }

        /// <summary>Há fogo aceso perto deste lugar.</summary>
        internal bool BurnsNear(Vector3 place, float reach) => flames.Exists(flame => flame.Source.Shape != Shape.Steam &&
            flame.Source.Shape != Shape.Candle && flame.Level > .4f && (flame.Source.Position - place).sqrMagnitude < reach * reach);

        private void Check(Flame flame, float now, bool settled)
        {
            Fire source = flame.Source;
            bool burning = source.Stack == null || smoke.IsBurning(source.Stack);
            flame.Target = source.Shape == Shape.Oven ? OvenLevel(burning, clock.VisualHour) : burning ? 1f : 0f;
            if (source.Shape != Shape.Steam || !flame.Steam.Update(burning, now, settled)) return;
            properties.Clear();
            properties.SetVector(FlowId, new Vector4(flame.Steam.From, flame.Steam.Until, 1f, flame.Seed));
            flame.Renderer.SetPropertyBlock(properties);
        }

        private void SetLevel(Flame flame, float level)
        {
            flame.Level = level;
            // No forno a brasa dura a noite toda. No fogão ela apaga com o fogo.
            float embers = flame.Source.Shape == Shape.Oven ? Mathf.Lerp(0.6f, 1f, level) : level;
            properties.Clear();
            properties.SetVector(FireId, new Vector4(level, embers, flame.Seed, 0f));
            flame.Renderer.SetPropertyBlock(properties);
        }

        /// <summary>Altura das chamas do forno: cheia com alguém assando, baixa durante o dia, só brasa à noite.</summary>
        public static float OvenLevel(bool baking, float hour) => baking ? 1f : hour >= 6f && hour < 19f ? RestingFlames : 0f;

        private static float Flicker(float now, float seed) =>
            0.86f + 0.2f * Mathf.PerlinNoise(now * 5.3f, seed * 11f) + 0.08f * Mathf.PerlinNoise(now * 13f, seed * 7f);
    }
}
