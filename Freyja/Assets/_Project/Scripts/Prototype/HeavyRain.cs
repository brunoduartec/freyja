using System.Runtime.InteropServices;
using Freyja.Audio;
using Freyja.Environment;
using Freyja.Prototype.Cinematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Prototype
{
    /// <summary>
    /// Chuva forte em volta da câmera: traços inclinados pelo vento, respingos onde a gota bate, céu fechado,
    /// raios, trovões e som.
    /// Ligada por <see cref="FirstRain"/> e pelo painel F6. Luz e céu mudam só no quadro; CoastalDayNight os refaz
    /// no Update seguinte, então desligar não deixa resto.
    /// </summary>
    [DefaultExecutionOrder(150)] // depois da câmera e do relógio, antes da gruta (1000)
    [DisallowMultipleComponent]
    public sealed class HeavyRain : MonoBehaviour
    {
        private const int MaxDrops = 18000, MaxVertices = 160000;
        private const float DropsPerSquareMeter = 16f;
        private const float FallSpeed = 15f, FallHeight = 10f, RoofSearch = 20f, GroundSearch = 12f;
        private const float StreakLength = 1f, StreakWidth = 0.02f;
        private const float SplashSeconds = 0.22f;
        internal const float FadeSeconds = 1.5f;
        private const float Margin = 3f, CutDistance = 8f, RoomMargin = 0.6f;
        private const float NoonSun = 1.16f; // intensidade máxima do sol em CoastalDayNight
        private const int CaveLayer = 11;
        private const float FlashSeconds = 1.2f, BoltHeight = 30f, BoltClearance = 6f;
        private const int BoltPoints = 14;
        private const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices |
            MeshUpdateFlags.DontNotifyMeshUsers;

        private static readonly int WeatherId = Shader.PropertyToID("_FreyjaWeather");
        private static readonly int SolarDirectionId = Shader.PropertyToID("_SolarDirection");
        // Céu fechado: propriedade, cor de noite (a mesma da tempestade da abertura) e cor de dia.
        private static readonly (int Id, Color Night, Color Day)[] SkyColors =
        {
            (Shader.PropertyToID("_Zenith"), new Color(.018f, .026f, .045f), new Color(.30f, .35f, .42f)),
            (Shader.PropertyToID("_Middle"), new Color(.035f, .052f, .080f), new Color(.42f, .47f, .53f)),
            (Shader.PropertyToID("_Horizon"), new Color(.060f, .085f, .115f), new Color(.55f, .59f, .63f)),
            (Shader.PropertyToID("_CloudLight"), new Color(.085f, .105f, .140f), new Color(.58f, .62f, .67f)),
            (Shader.PropertyToID("_CloudShade"), new Color(.030f, .042f, .065f), new Color(.30f, .34f, .40f)),
            (Shader.PropertyToID("_SolarTint"), Color.black, Color.black)
        };

        [StructLayout(LayoutKind.Sequential)]
        private struct Vertex
        {
            public Vector3 Position;
            public Color32 Color;
        }

        private struct Drop
        {
            public Vector3 Land, Normal;
            public float Left; // segundos até bater; negativo durante o respingo
            public float Size, Turn;
            public bool Alive, Splashes;
        }

        /// <summary>Chove na ilha: os moradores também leem isto (spec 245).</summary>
        public bool Raining
        {
            get => IslandWeather.Raining;
            set => IslandWeather.Raining = value;
        }
        public float Amount { get; set; } = 1f;
        public float Opacity { get; set; } = 0.42f;
        public float Wind { get; set; } = 3.5f;
        public float Overcast { get; set; } = 1f;
        public float StrikesPerMinute { get; set; } = 4f;

        private readonly Drop[] drops = new Drop[MaxDrops];
        private readonly Vertex[] vertices = new Vertex[MaxVertices];
        private int vertexCount;
        private Mesh mesh;
        private Material material;
        private CaisCameraRig rig;
        private CoastalDayNight clock;
        private OpeningSequence opening;
        private GrutaDaMina cave;
        private CinematicDirector scenes;
        private float seaLevel;
        private float weight, daylight = 1f;
        private bool firstShower;
        private WetGround ground;

        internal void BeginShower(bool fromPier)
        {
            firstShower = true;
            Raining = true;
            // A iluminação da chegada cede em FadeSeconds. Mesmo se a leitura
            // interromper a entrada, o céu não pode abrir no quadro seguinte.
            if (fromPier) weight = Mathf.Max(weight, .65f);
        }

        private readonly Vector3[] bolt = new Vector3[BoltPoints];
        private float strikeAge = FlashSeconds, nextStrike = 3f, flash;
        private bool strikeRequested, boltInView;
        private GlobalWindController breeze;
        private GlobalWindController.Preset calmPreset;

        // Região de queda deste quadro, no chão visível.
        private Vector3 center, previousCenter, velocity, heading, right, up, forward;
        private float halfWidth, nearDepth, farDepth, halfScreenWidth, halfScreenHeight;
        private BuildingReveal room;
        private int solid;

        private void Awake()
        {
            Shader shader = Shader.Find("Sprites/Default"); // sem luz, com a cor do vértice, e aceita câmera ortográfica
            if (shader == null)
            {
                Debug.LogError("HeavyRain: shader Sprites/Default não encontrado.", this);
                enabled = false;
                return;
            }
            material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 3020 }; // sobre a água
            solid = Physics.DefaultRaycastLayers & ~(1 << CaveLayer | LayerMask.GetMask("CaisPlayer", "Water"));

            mesh = new Mesh { name = "Chuva forte", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertexBufferParams(MaxVertices,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4));
            var indices = new int[MaxVertices / 4 * 6];
            for (int i = 0, v = 0; i < indices.Length; i += 6, v += 4)
            {
                indices[i] = v;
                indices[i + 1] = v + 1;
                indices[i + 2] = v + 2;
                indices[i + 3] = v + 2;
                indices[i + 4] = v + 1;
                indices[i + 5] = v + 3;
            }
            mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt32);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Length, Quiet);

            rig = FindFirstObjectByType<CaisCameraRig>();
            clock = FindFirstObjectByType<CoastalDayNight>();
            ground = WetGround.Shared();
            opening = FindFirstObjectByType<OpeningSequence>();
            cave = FindFirstObjectByType<GrutaDaMina>();
            scenes = FindFirstObjectByType<CinematicDirector>();
            seaLevel = IslandWeather.FindSeaLevel();
        }

        /// <summary>A chuva da cena, criada no primeiro uso.</summary>
        internal static HeavyRain Shared()
        {
            var rain = FindFirstObjectByType<HeavyRain>();
            return rain != null ? rain : new GameObject("Chuva").AddComponent<HeavyRain>();
        }

        private void OnDisable()
        {
            Raining = false; // reiniciar a partida não herda a chuva
            ReleaseWind();
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
        }

        // Nas cenas não chove (spec 245): imagem, som, vento e raios param juntos e voltam no fim.
        private bool Suspended => (opening != null && opening.IsPlaying) || (cave != null && cave.Dentro) ||
            (scenes != null && scenes.Staged);

        private void Update()
        {
            float fade = firstShower && !Raining ? 6f : FadeSeconds;
            weight = Mathf.MoveTowards(weight, Raining ? 1f : 0f, Time.deltaTime / fade);
            if (weight <= 0f) firstShower = false;
            BlowWind(Raining && !Suspended);
            // Parada numa cena, a chuva não pinga, mas o chão continua molhado.
            if (Raining && ground != null) ground.Pour(Suspended ? 0f : weight);
            if (weight <= 0f || Suspended) return;
            bool indoors = rig != null && rig.OccupiedBuilding != null;
            FreyjaAudio.SetBed("Tempestade", weight * (indoors ? 0.4f : 0.8f), 1f);
            FreyjaAudio.SetBed("Campo_Vento", weight * (indoors ? 0.25f : 0.6f), 1f);
        }

        // Rajadas fortes nas plantas e no mar enquanto chove. O vento de antes volta quando a chuva para.
        private void BlowWind(bool on)
        {
            if (!on)
            {
                ReleaseWind();
                return;
            }
            if (breeze != null || GlobalWindController.Active == null) return;
            breeze = GlobalWindController.Active;
            calmPreset = breeze.CurrentPreset;
            breeze.CurrentPreset = GlobalWindController.Preset.Strong;
        }

        private void ReleaseWind()
        {
            if (breeze != null) breeze.CurrentPreset = calmPreset;
            breeze = null;
        }

        /// <summary>Pede um raio já no próximo quadro.</summary>
        public void Strike() => strikeRequested = true;

        // Dois clarões por raio, no máximo; os raios ficam a segundos um do outro.
        private void Thunder(float delta)
        {
            strikeAge += delta;
            if (StrikesPerMinute > 0f && Raining && weight >= 1f) nextStrike -= delta;
            if (strikeRequested || nextStrike <= 0f && strikeAge >= FlashSeconds)
            {
                strikeRequested = false;
                nextStrike = 60f / Mathf.Max(0.1f, StrikesPerMinute) * Random.Range(0.6f, 1.4f);
                strikeAge = 0f;
                boltInView = room == null && PlaceBolt();
                float volume = room != null ? 0.45f : 0.9f;
                // Raio à vista estala perto. Sem raio, só o clarão e o ronco que chega depois.
                if (boltInView) FreyjaAudio.Play("Trovao", AudioBus.Ambient, volume, 0.06f, 0f, 0.3f);
                else FreyjaAudio.Play("Trovao_Rumor", AudioBus.Ambient, volume, 0.08f, 0f, Random.Range(0.8f, 2.5f));
            }
            flash = strikeAge >= FlashSeconds ? 0f : Mathf.Max(Mathf.Exp(-strikeAge * 10f),
                strikeAge > 0.16f ? 0.85f * Mathf.Exp(-(strikeAge - 0.16f) * 6f) : 0f) * weight;
        }

        // Cai de preferência no mar, dentro do quadro e nunca em cima de Nilo.
        private bool PlaceBolt()
        {
            bool found = false;
            Vector3 foot = Vector3.zero;
            float reach = farDepth - Margin;
            for (int i = 0; i < 16; i++)
            {
                Vector3 aim = center + right * Random.Range(-halfScreenWidth, halfScreenWidth) + heading * Random.Range(-reach, reach);
                if ((aim - rig.Target.position).sqrMagnitude < BoltClearance * BoltClearance) continue;
                if (!Physics.Raycast(aim + Vector3.up * BoltHeight, Vector3.down, out RaycastHit hit,
                        BoltHeight + GroundSearch, solid, QueryTriggerInteraction.Ignore)) continue;
                bool sea = hit.point.y < seaLevel;
                if (found && !sea) continue;
                foot = sea ? new Vector3(hit.point.x, seaLevel, hit.point.z) : hit.point;
                found = true;
                if (sea) break;
            }
            if (!found) return false;
            float drift = 0f;
            for (int i = 0; i < BoltPoints; i++)
            {
                bolt[i] = foot + right * drift + Vector3.up * (BoltHeight * i / (BoltPoints - 1f));
                drift += Random.Range(-0.9f, 0.9f);
            }
            return true;
        }

        private void DrawBolt()
        {
            if (!boltInView || !(strikeAge < 0.07f || strikeAge > 0.16f && strikeAge < 0.3f)) return;
            var core = new Color(1f, 1f, 1f, 1f);
            var glow = new Color(.62f, .76f, 1f, .28f);
            for (int i = 1; i < BoltPoints; i++)
            {
                Vector3 side = Vector3.Cross(bolt[i] - bolt[i - 1], forward).normalized;
                Quad(bolt[i - 1] - side * 0.14f, bolt[i - 1] + side * 0.14f, bolt[i] - side * 0.14f, bolt[i] + side * 0.14f, glow, glow);
                Quad(bolt[i - 1] - side * 0.035f, bolt[i - 1] + side * 0.035f, bolt[i] - side * 0.035f, bolt[i] + side * 0.035f, core, core);
            }
        }

        private void LateUpdate()
        {
            if (weight <= 0f || rig == null || rig.ViewCamera == null || rig.Target == null)
            {
                Clear();
                return;
            }
            if (Suspended)
            {
                // A primeira chuva termina de se abrir durante a cena que vier: sem isto, o sol voltaria num quadro só.
                if (firstShower && !Raining && (cave == null || !cave.Dentro))
                    CloseSky(Mathf.SmoothStep(0f, 1f, weight) * Overcast);
                Clear();
                return;
            }
            Frame(rig.ViewCamera, rig.Target.position.y);
            Thunder(Time.deltaTime);
            CloseSky(Mathf.SmoothStep(0f, 1f, weight) * Overcast);
            Simulate(Time.deltaTime);
            DrawBolt();
            if (vertexCount == 0) return;
            mesh.SetVertexBufferData(vertices, 0, 0, vertexCount, 0, Quiet);
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, vertexCount / 4 * 6), Quiet);
            mesh.bounds = new Bounds(center, Vector3.one * 200f);
            Graphics.DrawMesh(mesh, Matrix4x4.identity, material, 0, rig.ViewCamera, 0, null, ShadowCastingMode.Off, false);
        }

        private void Clear()
        {
            for (int i = 0; i < drops.Length; i++) drops[i].Alive = false;
        }

        // O equador do ambiente fica como está: ele controla exposição, luz dos personagens e bloom da noite.
        private void CloseSky(float amount)
        {
            Light sun = RenderSettings.sun;
            // Sem o relógio ninguém refaria a luz, e o escurecimento se acumularia a cada quadro.
            if (clock == null || !clock.isActiveAndEnabled || sun == null) return;
            daylight = Mathf.Clamp01(sun.intensity / NoonSun);
            sun.intensity *= Mathf.Lerp(1f, 0.32f, amount);
            sun.shadowStrength *= Mathf.Lerp(1f, 0.4f, amount);
            sun.color = Color.Lerp(sun.color, new Color(.80f, .87f, .96f), amount);
            RenderSettings.ambientSkyColor = Cool(RenderSettings.ambientSkyColor, 0.88f, amount);
            RenderSettings.ambientGroundColor = Cool(RenderSettings.ambientGroundColor, 0.85f, amount);

            if (flash > 0f)
            {
                // De noite o sol está sob a ilha: o clarão precisa vir do alto. O relógio o devolve no Update.
                if (daylight < 0.3f)
                {
                    sun.transform.rotation = Quaternion.LookRotation(Vector3.down * 1.2f - right * 0.6f + heading * 0.5f);
                    sun.shadowStrength = 0.6f;
                }
                sun.color = Color.Lerp(sun.color, new Color(.80f, .88f, 1f), flash);
                sun.intensity += flash * 1.2f;
                RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, new Color(.75f, .82f, 1f), flash * 0.6f);
            }

            Vector4 weather = Shader.GetGlobalVector(WeatherId);
            weather.y *= 1f - amount; // sem raios de sol entre as copas
            Shader.SetGlobalVector(WeatherId, weather);

            Material sky = RenderSettings.skybox;
            if (sky == null || !sky.HasProperty(SolarDirectionId)) return;
            foreach ((int id, Color night, Color day) in SkyColors)
                sky.SetColor(id, Color.Lerp(sky.GetColor(id), Color.Lerp(night, day, daylight), amount));
            if (amount < 0.5f) return;
            // Como na abertura: sol fictício rente ao horizonte e atrás da câmera, sem disco, lua nem estrelas.
            Vector3 back = -rig.ViewCamera.transform.forward;
            sky.SetVector(SolarDirectionId, new Vector3(back.x, .06f, back.z).normalized);
        }

        private static Color Cool(Color color, float level, float amount)
        {
            Color target = new Color(.90f, 1f, 1.12f) * (color.grayscale * level);
            target.a = color.a;
            return Color.Lerp(color, target, amount);
        }

        private void Frame(Camera view, float ground)
        {
            Transform eye = view.transform;
            forward = eye.forward;
            right = eye.right;
            up = eye.up;
            heading = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            // Entre o rumo do vento da ilha e a lateral da câmera, para a inclinação aparecer na tela. Varia com a rajada.
            velocity = new Vector3(Wind * (0.7f + 0.6f * Mathf.PerlinNoise(Time.time * 0.35f, 0f)), -FallSpeed, 0f);
            room = rig.OccupiedBuilding;

            float distance = forward.y < -0.2f ? (ground - eye.position.y) / forward.y : 12f;
            distance = Mathf.Clamp(distance, 4f, 40f);
            center = eye.position + forward * distance;
            center.y = ground;
            halfScreenHeight = view.orthographic ? view.orthographicSize :
                distance * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
            halfScreenWidth = halfScreenHeight * view.aspect;

            // Uma gota no alto aparece mais acima na tela: a faixa perto da câmera cobre a queda inteira.
            float slope = Mathf.Clamp(-forward.y, 0.35f, 1f);
            float reach = Mathf.Min(halfScreenHeight / slope, 25f) + Margin;
            halfWidth = Mathf.Min(halfScreenWidth, 30f) + Margin;
            farDepth = reach;
            nearDepth = reach + FallHeight * Mathf.Sqrt(1f - slope * slope) / slope;

            if ((center - previousCenter).sqrMagnitude > CutDistance * CutDistance) Clear(); // corte de câmera
            previousCenter = center;
        }

        private void Simulate(float delta)
        {
            vertexCount = 0;
            float area = 2f * halfWidth * (nearDepth + farDepth);
            float density = firstShower ? .55f : 1f;
            int wanted = Mathf.Min(MaxDrops, Mathf.RoundToInt(area * DropsPerSquareMeter * Amount * weight * density));
            Vector3 along = velocity.normalized;
            Vector3 side = Vector3.Cross(along, forward).normalized * (StreakWidth * 0.5f);
            // Traço sem luz própria: de noite a cor cai junto, senão a chuva brilharia no escuro.
            Color tint = Color.Lerp(new Color(.32f, .38f, .50f), new Color(.80f, .87f, .94f), daylight);
            bool cull = rig.ViewCamera.orthographic;
            Vector3 eye = rig.ViewCamera.transform.position;

            for (int i = 0; i < drops.Length; i++)
            {
                ref Drop drop = ref drops[i];
                if (!drop.Alive)
                {
                    if (i >= wanted) continue;
                    Spawn(ref drop, along, 0f, true);
                }
                else
                {
                    drop.Left -= delta;
                    float overdue = drop.Left + (drop.Splashes ? SplashSeconds : 0f);
                    if (overdue <= 0f)
                    {
                        drop.Alive = false;
                        if (i >= wanted) continue;
                        Spawn(ref drop, along, overdue, false);
                    }
                }
                if (!drop.Alive) continue;

                Vector3 head = drop.Left > 0f ? drop.Land - velocity * drop.Left : drop.Land;
                if (cull)
                {
                    Vector3 offset = head - eye;
                    if (Mathf.Abs(Vector3.Dot(offset, right)) > halfScreenWidth + 1f ||
                        Mathf.Abs(Vector3.Dot(offset, up)) > halfScreenHeight + 1f) continue;
                }
                if (drop.Left > 0f)
                {
                    Vector3 tail = head - along * (StreakLength * drop.Size);
                    Color faint = tint, strong = tint;
                    strong.a = Opacity * drop.Size;
                    if (firstShower)
                    {
                        // Menos riscos na faixa das legendas e no centro da câmera.
                        float y = Vector3.Dot(head - eye, up) / halfScreenHeight;
                        float x = Vector3.Dot(head - eye, right) / halfScreenWidth;
                        float edge = Mathf.SmoothStep(0f, 1f, Mathf.Max(Mathf.Abs(x), y) * 1.4f);
                        strong.a *= weight * Mathf.Lerp(.22f, .85f, edge);
                    }
                    faint.a = strong.a * 0.15f;
                    Quad(tail - side, tail + side, head - side, head + side, faint, strong);
                }
                else DrawSplash(drop, i, tint);
            }
        }

        private void Spawn(ref Drop drop, Vector3 along, float overdue, bool scattered)
        {
            Vector3 aim = center + right * Random.Range(-halfWidth, halfWidth) + heading * Random.Range(-nearDepth, farDepth);
            Vector3 start = aim - velocity * (FallHeight / FallSpeed);
            float slant = velocity.magnitude / FallSpeed; // metros percorridos por metro de queda
            Vector3 land = aim + velocity * (GroundSearch / FallSpeed), normal = Vector3.up;
            bool hits = Physics.Raycast(start - along * (RoofSearch * slant), along, out RaycastHit hit,
                (RoofSearch + FallHeight + GroundSearch) * slant, solid, QueryTriggerInteraction.Ignore);
            if (hits)
            {
                land = hit.point;
                normal = hit.normal;
            }
            if (land.y < seaLevel) // o mar não tem colisor: o raio acha o fundo
            {
                land -= velocity * ((seaLevel - land.y) / FallSpeed);
                normal = Vector3.up;
                hits = true;
            }

            float fall = (start.y - land.y) / FallSpeed;
            drop.Alive = fall > 0f && !CrossesRoom(land, start) && !(room != null && hits &&
                hit.collider != null && hit.collider.transform.IsChildOf(room.transform));
            if (!drop.Alive) return; // tenta de novo no próximo quadro
            drop.Land = land + normal * 0.03f;
            drop.Normal = normal;
            // O atraso passa para a próxima queda: sem isso, um engasgo alinharia as gotas numa cortina só.
            drop.Left = scattered || fall + overdue <= 0f ? fall * Random.value : fall + overdue;
            drop.Size = Random.Range(0.7f, 1.3f);
            drop.Turn = Random.value * Mathf.PI * 2f;
            drop.Splashes = hits && normal.y > 0.5f;
        }

        // Dentro de casa o telhado some. Fora a gota que, vista da câmera, passaria sobre o interior aberto.
        private bool CrossesRoom(Vector3 land, Vector3 start)
        {
            if (room == null) return false;
            Bounds interior = room.EntryBounds;
            interior.Expand(new Vector3(RoomMargin * 2f, 0f, RoomMargin * 2f));
            float floor = room.transform.TransformPoint(interior.center).y;
            float slope = Mathf.Min(forward.y, -0.2f);
            for (int i = 0; i <= 6; i++)
            {
                Vector3 point = Vector3.Lerp(land, start, i / 6f);
                Vector3 local = room.transform.InverseTransformPoint(point + forward * ((floor - point.y) / slope));
                if (local.x > interior.min.x && local.x < interior.max.x &&
                    local.z > interior.min.z && local.z < interior.max.z) return true;
            }
            return false;
        }

        private void DrawSplash(in Drop drop, int index, Color tint)
        {
            float age = Mathf.Clamp01(-drop.Left / SplashSeconds);
            tint.a = Mathf.Min(1f, Opacity * 1.5f) * (1f - age);
            Vector3 a = Vector3.Cross(drop.Normal, Vector3.forward).normalized, b = Vector3.Cross(a, drop.Normal);
            if ((index & 1) == 0)
            {
                // Anel de seis lados que se abre no chão ou na água.
                float outer = Mathf.Lerp(0.03f, 0.12f, age) * drop.Size, inner = Mathf.Max(0f, outer - 0.016f);
                Vector3 from = a * Mathf.Cos(drop.Turn) + b * Mathf.Sin(drop.Turn);
                for (int i = 1; i <= 6; i++)
                {
                    float angle = drop.Turn + i * Mathf.PI / 3f;
                    Vector3 to = a * Mathf.Cos(angle) + b * Mathf.Sin(angle);
                    Quad(drop.Land + from * inner, drop.Land + to * inner,
                        drop.Land + from * outer, drop.Land + to * outer, tint, tint);
                    from = to;
                }
                return;
            }
            // Três gotículas que saltam e caem.
            Vector3 x = right * (0.013f * drop.Size), y = up * (0.013f * drop.Size);
            for (int i = 0; i < 3; i++)
            {
                float angle = drop.Turn + i * Mathf.PI * 2f / 3f;
                Vector3 at = drop.Land + (a * Mathf.Cos(angle) + b * Mathf.Sin(angle)) * (0.14f * age * drop.Size) +
                    drop.Normal * (0.56f * age * (1f - age) * drop.Size);
                Quad(at - x - y, at + x - y, at - x + y, at + x + y, tint, tint);
            }
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 first, Color32 last)
        {
            if (vertexCount + 4 > MaxVertices) return;
            vertices[vertexCount++] = new Vertex { Position = a, Color = first };
            vertices[vertexCount++] = new Vertex { Position = b, Color = first };
            vertices[vertexCount++] = new Vertex { Position = c, Color = last };
            vertices[vertexCount++] = new Vertex { Position = d, Color = last };
        }
    }
}
