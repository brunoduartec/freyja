using System;
using System.Collections.Generic;
using Freyja.Environment;
using Freyja.NpcScheduling.Execution;
using Freyja.NpcScheduling.Unity;
using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Prototype
{
    /// <summary>
    /// Fumaça das chaminés (spec 242). Três seguem a atividade de quem cozinha; as outras, o café e o jantar.
    /// Fica fora das casas porque o corte e a janela circular medem cada casa pelos objetos filhos.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class ChimneySmoke : MonoBehaviour
    {
        [Serializable]
        public sealed class Chimney
        {
            [Tooltip("A fumaça sai do topo desta peça e some junto com ela.")] public Renderer Stack;
            [Tooltip("Quem cozinha aqui. Vazio: a casa só acende no café e no jantar.")] public NpcActivityController Cook;
            [Tooltip("Ponto de trabalho em que a pessoa cozinha.")] public string Workplace;
        }

        public Chimney[] Chimneys = Array.Empty<Chimney>();
        [SerializeField] private Material material;
        [SerializeField, Range(0f, 1f)] private float cookingVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float mealVolume = 0.72f;

        private const int Puffs = 16;
        private const float CheckSeconds = 0.25f;
        private const float AwaySeconds = 3f; // Ajeitar uma peça ou responder a Nilo não apaga o fogão.
        private const float SettleSeconds = 5f; // Ao abrir a ilha, o fogo já estava aceso.
        private const float JumpHours = 0.2f;
        private const float ClearRadius = 3f; // Nilo e quem conversa com ele, a até 2,5 m.
        private const int OutlinePass = 2;
        private static readonly Color Violet = new Color(0.93f, 0.82f, 1f);

        private static readonly int FlowId = Shader.PropertyToID("_Fluxo");
        private static readonly int PlayerId = Shader.PropertyToID("_FumacaNilo");
        private static readonly int LifeId = Shader.PropertyToID("_Life");
        private static readonly int LightId = Shader.PropertyToID("_Light");
        private static readonly int ShadeId = Shader.PropertyToID("_Shade");
        private static readonly int CloudLightId = Shader.PropertyToID("_CloudLight");
        private static readonly int CloudShadeId = Shader.PropertyToID("_CloudShade");

        private sealed class Plume
        {
            internal Chimney Source;
            internal MeshRenderer Renderer;
            internal SmokeFlow Flow;
            internal float LastWorked = float.NegativeInfinity;
        }

        private readonly List<Plume> plumes = new List<Plume>();
        private Material shared;
        private Mesh puffs;
        private MaterialPropertyBlock properties;
        private CommandBuffer outline;
        private CoastalDayNight clock;
        private Camera view;
        private CaisPlayerController player;
        private float nextCheck, lastHour, settledUntil;

        private void OnEnable()
        {
            clock = FindFirstObjectByType<CoastalDayNight>();
            player = FindFirstObjectByType<CaisPlayerController>();
            view = Camera.main;
            if (material == null || clock == null || view == null) { enabled = false; return; }
            shared = new Material(material) { hideFlags = HideFlags.DontSave };
            // Os tufos se afastam até três metros da boca em qualquer rumo do vento.
            puffs = BuildPuffs(new Bounds(Vector3.up * 1.8f, new Vector3(6f, 4.6f, 6f)));
            properties = new MaterialPropertyBlock();
            float life = shared.GetFloat(LifeId);
            for (int i = 0; i < Chimneys.Length; i++)
            {
                Chimney chimney = Chimneys[i];
                if (chimney.Stack == null) continue;
                var smoke = new GameObject("Fumaça") { hideFlags = HideFlags.DontSave, layer = gameObject.layer };
                smoke.transform.SetParent(transform, false);
                Bounds stack = chimney.Stack.bounds;
                smoke.transform.position = new Vector3(stack.center.x, stack.max.y - 0.08f, stack.center.z);
                smoke.AddComponent<MeshFilter>().sharedMesh = puffs;
                var renderer = smoke.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = shared;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.enabled = false;
                plumes.Add(new Plume { Source = chimney, Renderer = renderer, Flow = new SmokeFlow(life) });
            }
            outline = new CommandBuffer { name = "Contorno da fumaça" };
            view.AddCommandBuffer(CameraEvent.AfterDepthNormalsTexture, outline);
            lastHour = clock.VisualHour;
            nextCheck = 0f;
            settledUntil = Time.timeSinceLevelLoad + SettleSeconds;
        }

        private void OnDisable()
        {
            if (view != null && outline != null) view.RemoveCommandBuffer(CameraEvent.AfterDepthNormalsTexture, outline);
            outline?.Release();
            outline = null;
            foreach (Plume plume in plumes) if (plume.Renderer != null) Destroy(plume.Renderer.gameObject);
            plumes.Clear();
            if (shared != null) Destroy(shared);
            if (puffs != null) Destroy(puffs);
        }

        private void LateUpdate()
        {
            // O tempo do shader (_Time.y).
            float now = Time.timeSinceLevelLoad;
            if (now >= nextCheck)
            {
                nextCheck = now + CheckSeconds;
                Check(now);
            }

            Material sky = RenderSettings.skybox;
            if (sky != null && sky.HasProperty(CloudLightId))
            {
                shared.SetColor(LightId, sky.GetColor(CloudLightId));
                // Ao meio-dia a sombra das nuvens é azul; perto dos telhados, puxa para o violeta.
                Color shade = sky.GetColor(CloudShadeId);
                shared.SetColor(ShadeId, Color.Lerp(shade, Violet * shade.maxColorComponent, 0.65f));
            }
            Vector3 body = player != null ? player.transform.position + Vector3.up : Vector3.zero;
            shared.SetVector(PlayerId, new Vector4(body.x, body.y, body.z, player != null ? ClearRadius : 0f));

            outline.Clear();
            bool outdoors = (view.cullingMask & 1 << gameObject.layer) != 0;
            foreach (Plume plume in plumes)
            {
                bool visible = plume.Flow.Alive(now) && IsShown(plume.Source.Stack);
                if (plume.Renderer.enabled != visible) plume.Renderer.enabled = visible;
                if (visible && outdoors) outline.DrawRenderer(plume.Renderer, shared, 0, OutlinePass);
            }
        }

        private void Check(float now)
        {
            float hour = clock.VisualHour;
            bool settled = now < settledUntil || Mathf.Abs(Mathf.DeltaAngle(lastHour * 15f, hour * 15f)) > JumpHours * 15f;
            lastHour = hour;
            for (int i = 0; i < plumes.Count; i++)
            {
                Plume plume = plumes[i];
                bool cooks = plume.Source.Cook != null;
                if (cooks && IsCooking(plume.Source.Cook, plume.Source.Workplace)) plume.LastWorked = now;
                bool wanted = cooks ? now - plume.LastWorked <= AwaySeconds : IsMealTime(hour);
                if (!plume.Flow.Update(wanted, now, settled)) continue;
                properties.SetVector(FlowId, new Vector4(plume.Flow.From, plume.Flow.Until,
                    cooks ? cookingVolume : mealVolume, i * 0.37f));
                plume.Renderer.SetPropertyBlock(properties);
            }
        }

        /// <summary>O fogo desta chaminé está aceso. A última fumaça ainda pode estar no ar com ele apagado.</summary>
        internal bool IsBurning(Renderer stack)
        {
            foreach (Plume plume in plumes) if (plume.Source.Stack == stack) return plume.Flow.Running;
            return false;
        }

        public static bool IsMealTime(float hour) => hour >= 6f && hour < 7.5f || hour >= 19f && hour < 21f;

        private static bool IsCooking(NpcActivityController cook, string workplace)
        {
            ActivitySnapshot activity = cook.isActiveAndEnabled ? cook.CurrentActivitySnapshot : null;
            return activity != null && activity.State == ActivityState.Executing && !activity.IsFallback &&
                (activity.EffectiveTargetId ?? activity.TargetId) == workplace;
        }

        // O corte das casas deixa só a sombra; a janela circular e as cenas usam forceRenderingOff.
        internal static bool IsShown(Renderer stack) => stack != null && stack.enabled && stack.gameObject.activeInHierarchy &&
            !stack.forceRenderingOff && stack.shadowCastingMode != ShadowCastingMode.ShadowsOnly;

        // Uma esfera de 80 faces por tufo. O índice do tufo vai na UV e o shader faz o resto.
        internal static Mesh BuildPuffs(Bounds reach)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var corners = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            int[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            for (int i = 0; i < corners.Count; i++) corners[i] = corners[i].normalized;
            var middles = new Dictionary<(int, int), int>();
            int Middle(int a, int b)
            {
                var edge = (Mathf.Min(a, b), Mathf.Max(a, b));
                if (middles.TryGetValue(edge, out int index)) return index;
                corners.Add(((corners[a] + corners[b]) * 0.5f).normalized);
                return middles[edge] = corners.Count - 1;
            }
            var ball = new List<int>();
            for (int i = 0; i < faces.Length; i += 3)
            {
                int a = faces[i], b = faces[i + 1], c = faces[i + 2];
                int ab = Middle(a, b), bc = Middle(b, c), ca = Middle(c, a);
                ball.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }

            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            for (int puff = 0; puff < Puffs; puff++)
            {
                int first = vertices.Count;
                vertices.AddRange(corners);
                for (int i = 0; i < corners.Count; i++) uv.Add(new Vector2(puff, Puffs));
                foreach (int index in ball) triangles.Add(first + index);
            }
            var mesh = new Mesh { name = "Tufos de fumaça", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = reach;
            return mesh;
        }
    }

    /// <summary>
    /// Intervalo em que nascem tufos. Parar deixa os que já subiram terminarem, e recomeçar espera por eles,
    /// para nenhum tufo surgir ou sumir no meio do ar.
    /// </summary>
    public struct SmokeFlow
    {
        private const float Never = 1e6f;
        // Igual a FadeOut em Fumaca.shader: só os tufos que nascem depois da parada saem menores.
        public const float FadeOut = 1.6f;
        private readonly float life;

        public float From { get; private set; }
        public float Until { get; private set; }

        public SmokeFlow(float life)
        {
            this.life = life;
            From = Until = -Never;
        }

        public bool Running => Until >= Never;
        public bool Alive(float now) => now < Until + life;

        /// <param name="settled">A hora saltou ou a ilha acabou de abrir: vale o estado final, sem transição.</param>
        /// <returns>Verdadeiro se o intervalo mudou.</returns>
        public bool Update(bool wanted, float now, bool settled)
        {
            if (wanted == Running) return false;
            if (!wanted)
            {
                Until = settled ? now - life : now + FadeOut;
                return true;
            }
            if (!settled && Alive(now)) return false;
            From = settled ? now - 2f * life : now;
            Until = Never;
            return true;
        }
    }
}
