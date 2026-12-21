using System;
using System.Collections;
using System.Collections.Generic;
using Freyja.Environment;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Freyja.Prototype
{
    /// <summary>
    /// Abertura do jogo (spec 222): tempestade em mar aberto, clarão, chegada calma, desembarque no píer e, só com
    /// os três em terra, o galo vermelho e a contagem de Artur no cais (M01).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OpeningSequence : MonoBehaviour
    {
        [Serializable]
        private struct Shot
        {
            [Tooltip("Posição da câmera no referencial do bote parado (Z: proa).")]
            public Vector3 From, To;
            public Vector3 Focus;
            [Range(10f, 70f)] public float Fov;
            [Min(.1f)] public float Seconds;
        }

        [Serializable]
        private struct Subtitle
        {
            public string Speaker;
            public string Text;
            [Tooltip("Segundos desde o começo da tempestade.")]
            [Min(0f)] public float Start;
            [Min(.5f)] public float Seconds;
        }

        private static readonly int WaveHeight = Shader.PropertyToID("_WaveHeight");
        private static readonly int WaterClock = Shader.PropertyToID("_PreviewTime");
        private static readonly int Wind = Shader.PropertyToID("_FreyjaWind");
        private static readonly int WindGust = Shader.PropertyToID("_FreyjaWindGust");
        private static readonly Color Night = new Color(.003f, .005f, .008f, 1f);

        [SerializeField] private CaisSessionController session;
        [SerializeField] private CoastalDayNight clock;
        [SerializeField] private DayTransitionSequence dawn;

        [Header("Elenco e bote")]
        [SerializeField] private GameObject stage;
        [SerializeField] private Transform boat;
        [SerializeField] private MeshFilter hull;
        [SerializeField] private Mesh intactHull;
        [SerializeField] private Mesh damagedHull;
        [SerializeField] private BoatPassenger[] passengers = Array.Empty<BoatPassenger>();
        [SerializeField] private MooredBoat mooredBoat;
        [Tooltip("Jogador e moradores: ninguém vê a chegada, e os três não aparecem em dobro.")]
        [SerializeField] private Transform[] absent = Array.Empty<Transform>();

        [Header("Tempestade")]
        [SerializeField] private Vector3 openSea = new Vector3(800f, 0f, -250f);
        [SerializeField, Range(0f, 360f)] private float stormHeading = 250f;
        [SerializeField] private Renderer calmSea;
        [SerializeField] private Material stormSea;
        [SerializeField] private Material boatMask;
        [SerializeField, Range(0f, 2f)] private float waveHeight = .95f;
        [SerializeField, Range(.5f, 3f)] private float waveSpeed = 1.5f;
        [SerializeField] private GameObject weather;
        [SerializeField] private LineRenderer bolt;
        [SerializeField] private Light lantern;
        [SerializeField] private Shot[] stormShots = Array.Empty<Shot>();
        [SerializeField] private float[] strikes = { 2.2f, 7.6f, 11.2f };
        [SerializeField] private Subtitle[] lines = Array.Empty<Subtitle>();

        [Header("Chegada")]
        [SerializeField, Range(0f, 24f)] private float arrivalHour = 6.4f;
        [SerializeField] private Vector3 approach = new Vector3(0f, 0f, -13f);
        [SerializeField] private Shot arrivalShot;
        [SerializeField] private Transform pierView;
        [SerializeField, Range(10f, 70f)] private float pierFov = 40f;
        [SerializeField] private Transform[] landings = Array.Empty<Transform>();
        [SerializeField, Min(.1f)] private float walkSpeed = 1f;
        [SerializeField, Min(.1f)] private float landingSeconds = 4.5f;

        [Header("Sons provisórios")]
        [SerializeField] private AudioSource ambience;
        [SerializeField] private AudioSource thunder;
        [SerializeField] private AudioClip stormLoop;
        [SerializeField] private AudioClip thunderClap;
        [SerializeField] private AudioClip calmLoop;

        private readonly List<Renderer> hidden = new List<Renderer>();
        private Action finished;
        private Material sea;
        private Mesh seaMesh, maskMesh;
        private GameObject seaPatch, mask;
        private GUIStyle hint;
        private bool storm, holdsSession, handedOver, recapture;
        private float flash, shade, white, startedAt, stormTime, stormElapsed;
        private GUIStyle speaker, speech;
        private IslandInterfacePanels panels;
        private Animator harbourMaster, nunoActor;
        private bool skipped, atPier, inConversation;
        private float pierElapsed;
        private static readonly Subtitle[] PierLines =
        {
            new Subtitle { Speaker = "Artur", Text = "Trinta… trinta e um… trinta e dois…", Start = .45f, Seconds = 3.1f },
            new Subtitle { Speaker = "Artur", Text = "Trinta e três. Vocês têm que sair antes do pôr do sol.", Start = 3.7f, Seconds = 4.1f },
            new Subtitle { Speaker = "Lara", Text = "Nilo, olha o aviso ali na porta.", Start = 8f, Seconds = 2.9f }
        };
        private static readonly Subtitle[] ArgumentLines =
        {
            new Subtitle { Speaker = "Artur", Text = "Nuno, tira esse aviso daí.", Start = .35f, Seconds = 2.4f },
            new Subtitle { Speaker = "Nuno", Text = "Ué, Artur. Foi você que mandou pôr.", Start = 2.95f, Seconds = 3f },
            new Subtitle { Speaker = "Artur", Text = "Isso foi antes de sermos trinta e três.", Start = 6.35f, Seconds = 3.15f }
        };

        public bool IsPlaying { get; private set; }

        /// <returns>Falso se outra tela estiver aberta ou se a cena estiver incompleta.</returns>
        public bool Play(Action onFinished = null)
        {
            if (IsPlaying || !isActiveAndEnabled || session == null || !session.IsInitialized || session.IsModalOpen ||
                session.CameraRig == null || clock == null || dawn == null || dawn.IsPlaying) return false;
            if (stage == null || boat == null || mooredBoat == null || pierView == null || stormShots.Length == 0 ||
                passengers.Length == 0 || landings.Length < passengers.Length)
            {
                Debug.LogError("Abertura: referência de cena ausente.", this);
                return false;
            }

            finished = onFinished;
            panels = session.GetComponent<IslandInterfacePanels>();
            skipped = false;
            recapture = session.IsCaptured;
            session.SetModalOpen(true);
            IsPlaying = holdsSession = true;
            handedOver = false;
            startedAt = Time.unscaledTime;
            shade = 1f;
            white = flash = 0f;
            StartCoroutine(Run());
            return true;
        }

        private IEnumerator Run()
        {
            Hide(mooredBoat.transform);
            foreach (Transform group in absent) Hide(group);
            stage.SetActive(true);

            StartStorm();
            float length = 0f;
            foreach (Shot shot in stormShots) length += shot.Seconds;
            StartCoroutine(Strike(length));
            float elapsed = 0f;
            foreach (Shot shot in stormShots)
                for (float time = 0f; time < shot.Seconds; time += Time.deltaTime, elapsed += Time.deltaTime)
                {
                    stormElapsed = elapsed;
                    shade = 1f - Mathf.SmoothStep(0f, 1f, elapsed / 1.2f);
                    RideStorm();
                    Aim(shot, time / shot.Seconds, openSea, Quaternion.Euler(0f, stormHeading, 0f), time <= 0f, .45f);
                    yield return null;
                }

            // O raio final cega a tela. Tudo muda no auge do branco.
            for (float time = 0f; time < .12f; time += Time.deltaTime)
            {
                white = time / .12f;
                RideStorm();
                yield return null;
            }
            white = 1f;
            EndStorm();
            StartArrival();
            for (float time = 0f; time < arrivalShot.Seconds; time += Time.deltaTime)
            {
                white = 1f - Mathf.SmoothStep(0f, 1f, (time - .5f) / 1.4f);
                Sail(time / (arrivalShot.Seconds - .8f));
                Aim(arrivalShot, time / arrivalShot.Seconds, mooredBoat.Berth, Heading, time <= 0f, 0f);
                yield return null;
            }
            white = 0f;
            yield return Fade(1f, .3f);

            StartLanding();
            for (float time = 0f; time < landingSeconds; time += Time.deltaTime)
            {
                shade = Mathf.Max(1f - time / .3f, (time - landingSeconds + .5f) / .5f);
                Sail(1f);
                yield return null;
            }
            HandOver();
        }

        private Quaternion Heading => Quaternion.LookRotation(mooredBoat.Heading * Vector3.right);

        private void Update()
        {
            if (!IsPlaying || inConversation || skipped || Time.unscaledTime - startedAt < .5f || !SkipPressed()) return;
            skipped = true;
            if (atPier)
            {
                StopAllCoroutines();
                Complete();
                return;
            }
            if (!handedOver) HandOver();
            dawn.SkipDawn();
        }

        private static bool SkipPressed()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            return keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
                       keyboard.escapeKey.wasPressedThisFrame) ||
                   pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame);
        }

        // O galo avança o calendário antes da contagem no cais.
        private void HandOver()
        {
            Dismantle();
            ReleaseSession();
            handedOver = true;
            if (dawn.PlayDawn(true, AfterDawn, endInBlack: panels != null && panels.NoticeAnchor != null)) return;
            Debug.LogError("Abertura: o galo do amanhecer não pôde tocar.", this);
            Complete();
        }

        private void AfterDawn()
        {
            if (!IsPlaying) return;
            if (skipped || panels == null || panels.NoticeAnchor == null)
            {
                Complete();
                return;
            }

            session.SetModalOpen(true);
            holdsSession = atPier = true;
            startedAt = Time.unscaledTime;
            PlayLoop(calmLoop);
            Vector3 notice = panels.NoticeAnchor.position;
            // Só a parte visual participa do plano. A agenda e o agente de navegação ficam no morador.
            Animator model = panels.HarbourMaster;
            if (model != null)
            {
                harbourMaster = PierActor(model, notice + new Vector3(1.12f, -.78f, -.68f), 64f);
            }
            StartCoroutine(CountAtPier(notice));
        }

        private IEnumerator CountAtPier(Vector3 notice)
        {
            const float duration = 11.45f;
            int previous = -1;
            for (pierElapsed = 0; pierElapsed < duration; pierElapsed += Time.deltaTime)
            {
                float t = pierElapsed;
                shade = Mathf.Clamp01(Mathf.Max(1f - t / .55f, (t - 10.9f) / .55f));
                int shot = t < 3.65f ? 0 : t < 7.95f ? 1 : 2;
                Vector3 eye, focus;
                float fov;
                if (shot == 0)
                {
                    // Por cima do ombro de Artur, os três visitantes no caminho.
                    eye = new Vector3(-1.65f + .1f * t, 1.45f, -3.75f);
                    focus = new Vector3(.82f, .22f, -.16f);
                    fov = 34f;
                }
                else if (shot == 1 && harbourMaster != null)
                {
                    eye = new Vector3(3.5f, 1.25f, -1.41f);
                    focus = new Vector3(1.11f, .55f, -.47f);
                    fov = Mathf.Lerp(34f, 28f, (t - 3.65f) / 4.3f);
                }
                else
                {
                    // A câmera termina no mesmo aviso que o jogador examina com E.
                    eye = new Vector3(.23f, 1f, -1.48f);
                    focus = new Vector3(0f, -.045f, 0f);
                    fov = Mathf.Lerp(44f, 35f, (t - 7.95f) / 3.5f);
                }
                session.CameraRig.ShowConversation(notice + eye, Quaternion.LookRotation(focus - eye), fov);
                if (shot != previous) session.CameraRig.Tick(1f);
                previous = shot;
                yield return null;
            }
            Complete();
        }

        private static Animator PierActor(Animator source, Vector3 position, float yaw)
        {
            var actor = Instantiate(source, position, Quaternion.Euler(0f, yaw, 0f));
            // Objetos carregados na rotina (por exemplo, o maço de verduras) ficam fora do plano.
            foreach (var prop in actor.GetComponentsInChildren<MeshRenderer>()) prop.enabled = false;
            actor.Rebind();
            actor.Update(0f);
            return actor;
        }

        internal bool PlayArgument(IslandInterfacePanels owner, IslandDialogue dialogue, Transform player, bool capture)
        {
            if (IsPlaying || !isActiveAndEnabled || session == null || !session.IsModalOpen ||
                session.CameraRig == null || owner.NoticeAnchor == null || dialogue == null) return false;
            Animator artur = dialogue.HarbourMaster, nuno = dialogue.NunoModel;
            if (artur == null || nuno == null) return false;

            panels = owner;
            recapture = capture;
            IsPlaying = holdsSession = atPier = true;
            skipped = false;
            startedAt = Time.unscaledTime;
            Vector3 notice = owner.NoticeAnchor.position;
            harbourMaster = PierActor(artur, notice + new Vector3(-2.74f, -.78f, -1.42f), 105f);
            nunoActor = PierActor(nuno, notice + new Vector3(-.98f, -.78f, -2.24f), 315f);
            Hide(player);
            Hide(artur.transform);
            Hide(nuno.transform);
            PlayLoop(calmLoop);
            StartCoroutine(Argument(notice, dialogue));
            return true;
        }

        private IEnumerator Argument(Vector3 origin, IslandDialogue dialogue)
        {
            void Frame(Vector3 eye, Vector3 target, float fov, bool cut)
            {
                session.CameraRig.ShowConversation(origin + eye, Quaternion.LookRotation(target - eye), fov);
                if (cut) session.CameraRig.Tick(1f);
            }

            int previous = -1;
            for (pierElapsed = 0f; pierElapsed < 10.7f; pierElapsed += Time.deltaTime)
            {
                float t = pierElapsed;
                shade = Mathf.Clamp01(1f - t / .3f);
                int shot = t < 2.88f ? 0 : t < 6.2f ? 1 : t < 9.6f ? 2 : 3;
                bool cut = shot != previous;
                if (shot == 0)
                    Frame(new Vector3(-3.7f, 1.15f, -5.25f), new Vector3(-1.8f, .42f, -1.95f), 36f - t, cut);
                else if (shot == 1)
                    Frame(new Vector3(-3.34f, 1.1f, -2.3f), new Vector3(-1f, .55f, -2.1f), 30f, cut);
                else if (shot == 2)
                    Frame(new Vector3(.34f, 1.07f, -3.3f), new Vector3(-2.6f, .59f, -1.53f), 28f - (t - 6.2f), cut);
                else
                {
                    harbourMaster.gameObject.SetActive(false);
                    nunoActor.transform.rotation = Quaternion.Euler(0f, Mathf.SmoothStep(315f, 264f, (t - 9.6f) / .9f), 0f);
                    Frame(new Vector3(-3.34f, 1.02f, -2.75f), new Vector3(-1f, .54f, -1.6f), 31f, cut);
                }
                previous = shot;
                yield return null;
            }
            inConversation = dialogue != null && dialogue.BeginPierConversation(this);
            if (!inConversation) Complete();
        }

        internal void EndPierConversation()
        {
            if (inConversation) Complete();
        }

        private void ClearPier()
        {
            if (!atPier) return;
            atPier = inConversation = false;
            if (nunoActor != null)
            {
                nunoActor.gameObject.SetActive(false);
                Destroy(nunoActor.gameObject);
                nunoActor = null;
            }
            RestoreHidden();
            if (harbourMaster != null)
            {
                harbourMaster.gameObject.SetActive(false);
                Destroy(harbourMaster.gameObject);
            }
            if (ambience != null) ambience.Stop();
            shade = 0f;
            ReleaseSession();
        }

        private void Complete()
        {
            ClearPier();
            if (panels != null) panels.ShowPierObjective();
            IsPlaying = false;
            Action callback = finished;
            finished = null;
            callback?.Invoke();
        }

        private void StartStorm()
        {
            storm = true;
            stormTime = 20f;
            stormElapsed = 0f;
            clock.PreviewHour = 0f;
            hull.sharedMesh = intactHull;
            weather.SetActive(true);
            weather.transform.position = openSea;
            if (lantern != null) lantern.enabled = true;
            if (calmSea != null && !calmSea.forceRenderingOff)
            {
                calmSea.forceRenderingOff = true;
                hidden.Add(calmSea);
            }
            sea = new Material(stormSea);
            seaMesh = BuildSea(150f, 220);
            seaPatch = Show("Mar da tempestade", seaMesh, sea, transform);
            seaPatch.transform.position = new Vector3(openSea.x, 0f, openSea.z);
            maskMesh = BuildMask();
            mask = Show("Água fora do bote", maskMesh, boatMask, boat);
            foreach (BoatPassenger passenger in passengers)
            {
                passenger.Brace = 1f;
                passenger.Sit();
            }
            RideStorm();
            PlayLoop(stormLoop);
        }

        private void RideStorm()
        {
            stormTime += Time.deltaTime * waveSpeed;
            Vector4 wind = Shader.GetGlobalVector(Wind);
            float gust = Mathf.Clamp01(Shader.GetGlobalVector(WindGust).y);
            // Mesma escala de WindAmplitudeScale() no shader, para o casco acompanhar a superfície.
            float scale = 1f + Mathf.Clamp01(wind.z) * (.12f + .04f * Mathf.Sin(wind.w) * gust);
            sea.SetFloat(WaveHeight, waveHeight);
            sea.SetFloat(WaterClock, stormTime);
            SeaSwell.Float(boat, openSea, Quaternion.Euler(0f, stormHeading, 0f), waveHeight * scale, stormTime, 1.15f);
        }

        private void EndStorm()
        {
            storm = false;
            flash = 0f;
            if (bolt != null) bolt.enabled = false;
            if (weather != null) weather.SetActive(false);
            if (lantern != null) lantern.enabled = false;
            if (calmSea != null && hidden.Remove(calmSea)) calmSea.forceRenderingOff = false;
            Destroy(seaPatch);
            Destroy(mask);
            Destroy(sea);
            Destroy(seaMesh);
            Destroy(maskMesh);
        }

        private void StartArrival()
        {
            clock.PreviewHour = arrivalHour;
            hull.sharedMesh = damagedHull;
            foreach (BoatPassenger passenger in passengers) passenger.Brace = 0f;
            Sail(0f);
            PlayLoop(calmLoop);
        }

        private void Sail(float progress)
        {
            float left = 1f - Mathf.Clamp01(progress);
            Vector3 position = mooredBoat.Berth + Heading * (approach * (left * left));
            SeaSwell.Float(boat, position, Heading, mooredBoat.Amplitude, Time.timeSinceLevelLoad);
        }

        private void StartLanding()
        {
            for (int i = 0; i < passengers.Length; i++)
            {
                passengers[i].Walk(walkSpeed);
                passengers[i].transform.SetPositionAndRotation(landings[i].position, landings[i].rotation);
            }
            session.CameraRig.ShowConversation(pierView.position, pierView.rotation, pierFov);
            session.CameraRig.Tick(1f);
        }

        private void Aim(Shot shot, float progress, Vector3 origin, Quaternion heading, bool cut, float shake)
        {
            float ease = Mathf.SmoothStep(0f, 1f, progress);
            Vector3 eye = origin + heading * Vector3.Lerp(shot.From, shot.To, ease);
            Vector3 focus = boat.position + heading * shot.Focus;
            float time = Time.time * 1.6f;
            eye += new Vector3(Mathf.PerlinNoise(time, 0f) - .5f, Mathf.PerlinNoise(0f, time) - .5f, 0f) * shake;
            if (storm) eye.y += (boat.position.y - origin.y) * .5f;
            Vector3 up = Quaternion.AngleAxis((Mathf.PerlinNoise(time * .6f, 5f) - .5f) * shake * 14f, focus - eye) * Vector3.up;
            session.CameraRig.ShowConversation(eye, Quaternion.LookRotation(focus - eye, up), shot.Fov);
            if (cut) session.CameraRig.Tick(1f);
        }

        private IEnumerator Strike(float length)
        {
            float start = Time.time;
            foreach (float moment in strikes)
            {
                while (storm && Time.time - start < moment) yield return null;
                if (!storm) yield break;
                StartCoroutine(Flash());
            }
            while (storm && Time.time - start < length - .05f) yield return null;
            if (storm && thunder != null && thunderClap != null) thunder.PlayOneShot(ThunderClip);
        }

        private IEnumerator Flash()
        {
            DrawBolt();
            bool rumbled = false;
            for (float time = 0f; storm && time < 1.2f; time += Time.deltaTime)
            {
                flash = Mathf.Max(Mathf.Exp(-time * 10f), time > .16f ? .85f * Mathf.Exp(-(time - .16f) * 6f) : 0f);
                if (bolt != null) bolt.enabled = time < .07f || time > .16f && time < .3f;
                if (!rumbled && time > .45f)
                {
                    rumbled = true;
                    if (thunder != null && thunderClap != null) thunder.PlayOneShot(ThunderClip, .7f);
                }
                yield return null;
            }
            flash = 0f;
            if (bolt != null) bolt.enabled = false;
        }

        // Atrás do bote, dentro do quadro e do alcance da câmera.
        private void DrawBolt()
        {
            if (bolt == null) return;
            Transform view = session.CameraRig.ViewCamera.transform;
            Vector3 ahead = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, ahead);
            Vector3 foot = view.position + ahead * 120f + side * UnityEngine.Random.Range(-22f, 22f);
            foot.y = 0f;
            const int points = 14;
            bolt.positionCount = points;
            float drift = 0f;
            for (int i = 0; i < points; i++)
            {
                bolt.SetPosition(i, foot + side * drift + Vector3.up * (62f * (1f - i / (points - 1f))));
                drift += UnityEngine.Random.Range(-4.5f, 4.5f);
            }
        }

        // CoastalDayNight refaz céu e luz a cada Update. O que muda aqui vale só para o quadro da tempestade.
        private void LateUpdate()
        {
            if (!storm) return;
            Material sky = RenderSettings.skybox;
            Color Lit(Color dark, Color bright) => Color.Lerp(dark, bright, flash);
            sky.SetColor("_Zenith", Lit(new Color(.018f, .026f, .045f), new Color(.40f, .46f, .62f)));
            sky.SetColor("_Middle", Lit(new Color(.035f, .052f, .080f), new Color(.60f, .68f, .84f)));
            sky.SetColor("_Horizon", Lit(new Color(.060f, .085f, .115f), new Color(.78f, .85f, .96f)));
            sky.SetColor("_CloudLight", Lit(new Color(.085f, .105f, .140f), new Color(.92f, .95f, 1f)));
            sky.SetColor("_CloudShade", Lit(new Color(.030f, .042f, .065f), new Color(.45f, .52f, .68f)));
            sky.SetColor("_SolarTint", Color.black);
            // Sol fictício logo acima do horizonte e fora do quadro: sem lua nem estrelas na tempestade.
            Vector3 back = -session.CameraRig.ViewCamera.transform.forward;
            sky.SetVector("_SolarDirection", new Vector3(back.x, .06f, back.z).normalized);

            Color ambient = Lit(new Color(.15f, .20f, .29f), new Color(.75f, .82f, 1f));
            RenderSettings.ambientSkyColor = ambient;
            RenderSettings.ambientEquatorColor = ambient * .8f;
            RenderSettings.ambientGroundColor = ambient * .55f;
            Light sun = RenderSettings.sun;
            sun.transform.rotation = Quaternion.Euler(38f, stormHeading + 130f, 0f);
            sun.color = new Color(.72f, .82f, 1f);
            sun.intensity = .16f + flash * 1.5f;
            sun.shadowStrength = .6f;
        }

        private static GameObject Show(string name, Mesh mesh, Material material, Transform parent)
        {
            var item = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(parent, false);
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return item;
        }

        // O mar da ilha tem um vértice a cada 3–4 m, pouco para ondas altas.
        private static Mesh BuildSea(float halfSize, int cells)
        {
            int row = cells + 1;
            var vertices = new Vector3[row * row];
            var triangles = new int[cells * cells * 6];
            for (int z = 0; z < row; z++)
                for (int x = 0; x < row; x++)
                    vertices[z * row + x] = new Vector3(x * 2f / cells - 1f, 0f, z * 2f / cells - 1f) * halfSize;
            for (int z = 0, t = 0; z < cells; z++)
                for (int x = 0; x < cells; x++)
                {
                    int i = z * row + x;
                    triangles[t++] = i; triangles[t++] = i + row; triangles[t++] = i + 1;
                    triangles[t++] = i + 1; triangles[t++] = i + row; triangles[t++] = i + row + 1;
                }
            var mesh = new Mesh { name = "Mar da tempestade", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(halfSize * 2f, 8f, halfSize * 2f));
            return mesh;
        }

        // Tampa invisível na altura da borda: a onda não aparece dentro do casco.
        private static Mesh BuildMask()
        {
            var outline = new[] { new Vector2(1.72f, .03f), new Vector2(1.4f, .28f), new Vector2(1f, .45f), new Vector2(.5f, .57f),
                new Vector2(0f, .61f), new Vector2(-.5f, .60f), new Vector2(-1.2f, .50f), new Vector2(-1.7f, .34f) };
            var vertices = new Vector3[outline.Length * 2];
            var triangles = new List<int>();
            for (int i = 0; i < outline.Length; i++)
            {
                vertices[i * 2] = new Vector3(-outline[i].y, .55f, outline[i].x);
                vertices[i * 2 + 1] = new Vector3(outline[i].y, .55f, outline[i].x);
                if (i == 0) continue;
                int a = i * 2 - 2;
                triangles.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 });
            }
            var mesh = new Mesh { name = "Borda do bote", vertices = vertices };
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }

        // Gravações da spec 228 substituem os provisórios quando a biblioteca de áudio existe.
        private AudioClip ThunderClip => Freyja.Audio.FreyjaAudio.Clip("Trovao") ?? thunderClap;

        private void PlayLoop(AudioClip clip)
        {
            if (ambience == null) return;
            if (clip != null && clip == stormLoop) clip = Freyja.Audio.FreyjaAudio.Clip("Tempestade") ?? clip;
            else if (clip != null && clip == calmLoop) clip = Freyja.Audio.FreyjaAudio.Clip("Mar_Dia") ?? clip;
            ambience.Stop();
            ambience.clip = clip;
            ambience.loop = true;
            if (clip != null) ambience.Play();
        }

        private IEnumerator Fade(float target, float seconds)
        {
            float from = shade;
            for (float time = 0f; time < seconds; time += Time.deltaTime)
            {
                shade = Mathf.Lerp(from, target, time / seconds);
                Sail(1f);
                yield return null;
            }
            shade = target;
        }

        private void Hide(Transform root)
        {
            if (root == null) return;
            foreach (Renderer part in root.GetComponentsInChildren<Renderer>(true))
            {
                if (part.forceRenderingOff) continue;
                part.forceRenderingOff = true;
                hidden.Add(part);
            }
        }

        private void Dismantle()
        {
            StopAllCoroutines();
            if (storm) EndStorm();
            if (ambience != null) ambience.Stop();
            if (thunder != null) thunder.Stop();
            foreach (BoatPassenger passenger in passengers) passenger.Stop();
            if (stage != null) stage.SetActive(false);
            RestoreHidden();
            shade = white = flash = 0f;
        }

        private void RestoreHidden()
        {
            foreach (Renderer part in hidden)
                if (part != null) part.forceRenderingOff = false;
            hidden.Clear();
        }

        private void ReleaseSession()
        {
            if (!holdsSession) return;
            holdsSession = false;
            if (clock != null) clock.PreviewHour = null;
            if (session == null) return;
            if (session.CameraRig != null) session.CameraRig.EndConversation();
            session.SetModalOpen(false, recapture);
        }

        private void OnDisable()
        {
            if (!IsPlaying) return;
            ClearPier();
            Dismantle();
            ReleaseSession();
            IsPlaying = false;
            finished = null;
        }

        private void DrawSubtitle(Subtitle[] subtitles, float elapsed)
        {
            foreach (Subtitle entry in subtitles)
            {
                float age = elapsed - entry.Start;
                if (age < 0f || age > entry.Seconds) continue;
                float alpha = Mathf.Clamp01(age / .2f) * Mathf.Clamp01((entry.Seconds - age) / .25f);
                float unit = Screen.height / 100f;
                float scale = IslandInterfacePanels.SubtitleScale;
                speaker ??= new GUIStyle { font = IslandUiArt.Serif, alignment = TextAnchor.LowerCenter };
                speech ??= new GUIStyle { font = IslandUiArt.Serif, alignment = TextAnchor.UpperCenter, wordWrap = true };
                speaker.fontSize = Mathf.RoundToInt(unit * 3.6f * scale);
                speech.fontSize = Mathf.RoundToInt(unit * 5.2f * scale);
                float left = Screen.width * .14f, width = Screen.width * .72f, middle = Screen.height - unit * 15f * scale;
                ShadowLabel(new Rect(left, middle - unit * 8f, width, unit * 8f), entry.Speaker, speaker, IslandUiArt.Blue, alpha);
                ShadowLabel(new Rect(left, middle, width, unit * 15f * scale), entry.Text, speech, IslandUiArt.Ivory, alpha);
            }
        }

        private static void ShadowLabel(Rect area, string text, GUIStyle style, Color color, float alpha)
        {
            float offset = Mathf.Max(1f, Screen.height * .003f);
            style.normal.textColor = new Color(Night.r, Night.g, Night.b, alpha * .85f);
            GUI.Label(new Rect(area.x + offset, area.y + offset, area.width, area.height), text, style);
            style.normal.textColor = new Color(color.r, color.g, color.b, alpha);
            GUI.Label(area, text, style);
        }

        private void OnGUI()
        {
            if (!IsPlaying || inConversation || Event.current.type != EventType.Repaint) return;
            GUI.depth = -110;
            var screen = new Rect(0f, 0f, Screen.width, Screen.height);
            if (shade > 0f) IslandUiArt.Fill(screen, new Color(Night.r, Night.g, Night.b, Mathf.Clamp01(shade)));
            if (storm) DrawSubtitle(lines, stormElapsed);
            if (atPier)
            {
                IslandUiArt.BottomShade(new Rect(0, Screen.height * .62f, Screen.width, Screen.height * .38f));
                DrawSubtitle(nunoActor != null ? ArgumentLines : PierLines, pierElapsed);
            }
            if (white > 0f) IslandUiArt.Fill(screen, new Color(1f, 1f, 1f, Mathf.Clamp01(white)));

            float age = Time.unscaledTime - startedAt;
            float visible = Mathf.Clamp01((age - 1.5f) / .6f) * Mathf.Clamp01((6f - age) / .6f) * .75f;
            if (visible <= 0f) return;
            hint ??= new GUIStyle { font = IslandUiArt.Serif, alignment = TextAnchor.LowerRight };
            hint.fontSize = Mathf.RoundToInt(Screen.height * .03f);
            Color ivory = IslandUiArt.Ivory;
            hint.normal.textColor = new Color(ivory.r, ivory.g, ivory.b, visible);
            float margin = Screen.height * .04f;
            GUI.Label(new Rect(0f, 0f, Screen.width - margin, Screen.height - margin), "Espaço para pular", hint);
        }
    }
}
