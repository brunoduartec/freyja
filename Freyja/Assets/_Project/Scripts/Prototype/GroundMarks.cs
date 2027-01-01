using System;
using System.Collections.Generic;
using Freyja.Environment;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Marcas no chão para a investigação: pegadas que somem, e na areia afundam, rastro de patas, arrasto e mancha seca. Cada conjunto é
    /// uma malha só, rente ao relevo, desenhada por <c>Resources/GroundMarks.shader</c>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GroundMarks : MonoBehaviour
    {
        internal enum Shape { Sola, Pata, Arrasto, Mancha, Afundada }

        /// <summary>Pegadas guardadas de uma vez; a mais velha dá lugar à nova.</summary>
        internal const int Capacity = 360;
        internal const float Life = 45f;
        /// <summary>Na areia a pegada dura mais, menos na beira, onde o mar a desfaz.</summary>
        internal const float SandLife = 150f, WashedLife = 9f;
        private const float WashedHeight = .15f, SafeHeight = .55f; // metros acima do mar
        private const float RainHaste = 5f;
        private const float RunPace = 2.8f; // metros por segundo
        internal const float WalkDepth = .7f, RunDepth = 1f;
        private const float Lift = .015f;
        private const float Stride = .62f, Leap = 1.2f, FootApart = .09f;

        // Tons que multiplicam o chão: abaixo de 1 escurece, acima clareia.
        private static readonly Color Print = new Color(.5f, .45f, .4f);
        internal static readonly Color LizardPaw = new Color(.42f, .3f, .26f);
        internal static readonly Color ClayPaw = new Color(2f, 1.9f, 1.6f);
        internal static readonly Color Dragged = new Color(.52f, .42f, .36f);
        internal static readonly Color DriedBlood = new Color(.4f, .13f, .1f);

        private static readonly RaycastHit[] hits = new RaycastHit[12];
        private static GroundMarks prints, tracks;

        private Mesh mesh;
        private Material ink;
        private Vector3[] vertices;
        private Vector4[] uvs;
        private Color32[] colors;
        private int perMark, rows, next;
        private bool fading;
        private Terrain soil;
        private Func<Vector3, Vector3> onSoil;
        private float sea;
        private float clock; // corre mais depressa na chuva, que desmancha as pegadas

        /// <summary>Passada de quem não tem o próprio pé observado.</summary>
        internal struct Gait
        {
            private Vector3 last;
            private float walked, stepped;
            private bool left, primed;

            /// <summary>Velocidade do último passo, em metros por segundo.</summary>
            internal float Pace { get; private set; }

            /// <summary>Verdadeiro quando um pé toca o chão; os pés se alternam. Um salto de lugar recomeça a conta.</summary>
            internal bool Advance(Vector3 position, float now, out Vector3 heading, out bool foot)
            {
                Vector3 way = position - last;
                way.y = 0f;
                float length = way.magnitude;
                last = position;
                heading = length > 0f ? way / length : Vector3.forward;
                foot = left;
                if (!primed || length > Leap)
                {
                    primed = true;
                    walked = 0f;
                    stepped = now;
                    return false;
                }
                walked += length;
                if (walked < Stride) return false;
                walked -= Stride;
                Pace = Stride / Mathf.Max(now - stepped, .01f);
                stepped = now;
                foot = left = !left;
                return true;
            }
        }

        // Contas

        /// <summary>A força de uma marca: inteira até 60% da vida, depois some sem degrau.</summary>
        internal static float Fade(float age, float life)
        {
            float t = Mathf.Clamp01((age - life * .6f) / (life * .4f));
            return 1f - t * t * (3f - 2f * t);
        }

        /// <summary>Quanto dura uma pegada na areia a tantos metros do mar.</summary>
        internal static float SandLifeAt(float aboveSea)
        {
            float t = Mathf.Clamp01((aboveSea - WashedHeight) / (SafeHeight - WashedHeight));
            return WashedLife + (SandLife - WashedLife) * (t * t * (3f - 2f * t));
        }

        /// <summary>O que o shader precisa para dar relevo: fundura, rumo do passo e lado do pé.</summary>
        internal static Color Sunk(Vector3 heading, float depth, bool left)
        {
            heading.y = 0f;
            heading.Normalize();
            return new Color(depth, heading.x * .5f + .5f, heading.z * .5f + .5f, left ? 0f : 1f);
        }

        /// <summary>A vaga da próxima marca num buffer circular.</summary>
        internal static int Take(ref int next, int capacity)
        {
            int slot = next;
            next = (next + 1) % capacity;
            return slot;
        }

        /// <summary>Patas de um ponto a outro, alternando os lados, num caminho que serpenteia um pouco.</summary>
        internal static List<(Vector3 Position, Vector3 Heading, bool Left)> Paws(Vector3 from, Vector3 to, float step, float apart, float sway)
        {
            var paws = new List<(Vector3, Vector3, bool)>();
            Vector3 way = to - from;
            way.y = 0f;
            float length = way.magnitude;
            if (length < step) return paws;
            Vector3 forward = way / length, right = new Vector3(forward.z, 0f, -forward.x);
            int count = Mathf.FloorToInt(length / step);
            Vector3 Path(float t) => Vector3.Lerp(from, to, t) + right * (sway * Mathf.Sin(t * Mathf.PI * 2f));
            for (int i = 0; i <= count; i++)
            {
                float t = (float)i / count;
                Vector3 heading = Path(Mathf.Min(1f, t + .05f)) - Path(Mathf.Max(0f, t - .05f));
                heading.y = 0f;
                heading.Normalize();
                bool left = i % 2 == 0;
                Vector3 side = new Vector3(heading.z, 0f, -heading.x) * (left ? -apart : apart);
                paws.Add((Path(t) + side, heading, left));
            }
            return paws;
        }

        /// <summary>Até onde uma malha plana, centrada na origem, avança num rumo.</summary>
        internal static float Reach(Vector3[] outline, Vector3 direction)
        {
            float reach = 0f;
            foreach (Vector3 point in outline)
            {
                var flat = new Vector3(point.x, 0f, point.z);
                float along = Vector3.Dot(flat, direction);
                if (along > flat.magnitude * .93f) reach = Mathf.Max(reach, along);
            }
            return reach;
        }

        // Pegadas

        /// <summary>Marca o passo de quem anda sozinho pelo caminho. <paramref name="party"/>: está com Nilo.</summary>
        internal static void Walk(ref Gait gait, Transform walker, float size, bool party)
        {
            if (!gait.Advance(walker.position, Time.time, out Vector3 heading, out bool left)) return;
            Vector3 side = new Vector3(heading.z, 0f, -heading.x) * (left ? -FootApart : FootApart);
            Footprint(walker.position + side, heading, left, gait.Pace > RunPace ? RunDepth : WalkDepth, size, party);
        }

        /// <summary>
        /// Deixa a sola em areia ou terra, ao ar livre e fora da água. Na areia ela afunda até <paramref name="depth"/>, de 0
        /// a 1. Os moradores têm um conjunto só deles, para não tomarem as vagas do rastro de Nilo.
        /// </summary>
        internal static void Footprint(Vector3 foot, Vector3 heading, bool left, float depth = WalkDepth, float size = 1f, bool party = true)
        {
            ref GroundMarks set = ref party ? ref prints : ref tracks;
            if (set == null) set = Pegadas(party ? "Pegadas" : "Pegadas dos moradores");
            if (foot.y < set.sea || !Soil(foot, out Terrain terrain, out bool sand) ||
                BuildingReveal.At(foot) != null) return;
            set.soil = terrain;
            int slot = Take(ref set.next, Capacity);
            // Na areia o quadro é maior que a sola: sobra lugar para a borda empurrada.
            if (sand) set.Stamp(slot, foot, heading, new Vector2(.15f, .23f) * size, Shape.Afundada, Sunk(heading, depth, left),
                set.clock, set.onSoil, left);
            else set.Stamp(slot, foot, heading, new Vector2(.085f, .165f) * size, Shape.Sola, Half(Print), set.clock, set.onSoil, left);
        }

        private static GroundMarks Pegadas(string name)
        {
            GroundMarks made = Create(name, Capacity);
            made.fading = true;
            made.sea = IslandWeather.FindSeaLevel();
            made.ink.SetFloat("_SandLife", SandLife);
            made.ink.SetVector("_Wash", new Vector4(made.sea + WashedHeight, made.sea + SafeHeight, WashedLife, 0f));
            made.onSoil = point =>
            {
                point.y = made.soil.transform.position.y + made.soil.SampleHeight(point);
                return point;
            };
            return made;
        }

        // O que está logo abaixo é terreno de areia ou de terra? Gente não conta.
        private static bool Soil(Vector3 foot, out Terrain terrain, out bool sand)
        {
            terrain = null;
            sand = false;
            int count = Physics.RaycastNonAlloc(foot + Vector3.up * .5f, Vector3.down, hits, 1.2f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            int nearest = -1;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].collider.GetComponentInParent<Animator>() != null ||
                    hits[i].collider.GetComponentInParent<CharacterController>() != null) continue;
                if (nearest < 0 || hits[i].distance < hits[nearest].distance) nearest = i;
            }
            if (nearest < 0 || !(hits[nearest].collider is TerrainCollider) ||
                !hits[nearest].collider.TryGetComponent(out terrain)) return false;
            PlayerFootsteps.Ground ground = PlayerFootsteps.FindGround(terrain, hits[nearest].point);
            sand = ground == PlayerFootsteps.Ground.Areia;
            return sand || ground == PlayerFootsteps.Ground.Terra;
        }

        // Marcas que ficam

        /// <summary>Um conjunto vazio, com lugar para <paramref name="marks"/> marcas de <paramref name="length"/> faixas.</summary>
        internal static GroundMarks Create(string name, int marks, int length = 2)
        {
            var made = new GameObject(name).AddComponent<GroundMarks>();
            made.Build(marks, length);
            return made;
        }

        /// <summary>Patas pequenas de um ponto a outro.</summary>
        internal static GameObject PawTrail(string name, Vector3 from, Vector3 to, Color tint, float step, Func<Vector3, Vector3> ground)
        {
            List<(Vector3 Position, Vector3 Heading, bool Left)> paws = Paws(from, to, step, .055f, .06f);
            GroundMarks made = Create(name, Mathf.Max(1, paws.Count));
            foreach ((Vector3 position, Vector3 heading, bool left) in paws) made.Add(position, heading, new Vector2(.065f, .065f), Shape.Pata, tint, ground, left);
            return made.gameObject;
        }

        /// <summary>Uma marca permanente. <paramref name="half"/> é metade da largura e do comprimento.</summary>
        internal void Add(Vector3 center, Vector3 heading, Vector2 half, Shape shape, Color tint, Func<Vector3, Vector3> ground, bool mirror = false) =>
            // Nascida no futuro: nunca envelhece.
            Stamp(Take(ref next, vertices.Length / perMark), center, heading, half, shape, Half(tint), 1e9f, ground, mirror);

        // O shader multiplica por duas vezes a cor do vértice.
        private static Color Half(Color tint) => new Color(tint.r * .5f, tint.g * .5f, tint.b * .5f, 1f);

        internal static void Remove(GameObject marks)
        {
            if (marks != null) Destroy(marks);
        }

        private void Build(int marks, int length)
        {
            rows = length + 1;
            perMark = rows * 3;
            vertices = new Vector3[marks * perMark];
            uvs = new Vector4[vertices.Length];
            colors = new Color32[vertices.Length];
            var triangles = new int[marks * length * 12];
            int t = 0;
            for (int mark = 0; mark < marks; mark++)
                for (int row = 0; row < length; row++)
                    for (int column = 0; column < 2; column++)
                    {
                        int a = mark * perMark + row * 3 + column, b = a + 1, c = a + 3, d = c + 1;
                        triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                        triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
                    }
            mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = gameObject.AddComponent<MeshRenderer>();
            ink = new Material(Resources.Load<Shader>("GroundMarks")) { hideFlags = HideFlags.DontSave };
            ink.SetFloat("_Life", Life);
            renderer.sharedMaterial = ink;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // Escreve uma marca na sua vaga: uma grade de três colunas, cada vértice no chão.
        private void Stamp(int slot, Vector3 center, Vector3 heading, Vector2 half, Shape shape, Color32 color, float born,
            Func<Vector3, Vector3> ground, bool mirror)
        {
            heading.y = 0f;
            heading.Normalize();
            var right = new Vector3(heading.z, 0f, -heading.x);
            float form = (int)shape + UnityEngine.Random.Range(0f, .9f);
            for (int row = 0; row < rows; row++)
                for (int column = 0; column < 3; column++)
                {
                    float x = column - 1f, y = 2f * row / (rows - 1) - 1f;
                    int i = slot * perMark + row * 3 + column;
                    vertices[i] = ground(center + right * (x * half.x) + heading * (y * half.y)) + Vector3.up * Lift;
                    uvs[i] = new Vector4(mirror ? -x : x, y, form, born);
                    colors[i] = color;
                }
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.RecalculateBounds();
        }

        private void Update()
        {
            if (!fading) return;
            clock += Time.deltaTime * (IslandWeather.Raining ? RainHaste : 1f);
            ink.SetFloat("_Now", clock);
            Light sun = RenderSettings.sun;
            if (sun == null) return;
            // Com o sol embaixo da ilha sobra um relevo fraco, de luz espalhada.
            Vector3 light = -sun.transform.forward;
            bool day = light.y > .08f && sun.isActiveAndEnabled;
            if (!day) light = new Vector3(.5f, .8f, -.3f);
            ink.SetVector("_Light", new Vector4(light.x, Mathf.Max(light.y, .4f), light.z, day ? Mathf.Clamp(sun.intensity, .35f, .85f) : .3f));
        }

        private void OnDestroy()
        {
            Destroy(mesh);
            Destroy(ink);
        }
    }
}
