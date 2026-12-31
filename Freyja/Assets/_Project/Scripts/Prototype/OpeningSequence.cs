using System;
using System.Collections;
using System.Collections.Generic;
using Freyja.Environment;
using Freyja.Prototype.Cinematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Freyja.Prototype
{
    /// <summary>
    /// Abertura do jogo (248/222/246): fuga, tempestade, chegada sob chuva, desembarque no píer e, só com
    /// os três em terra, o galo vermelho e o resgate de Breno no cais (M01).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class OpeningSequence : MonoBehaviour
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
        [Tooltip("Registra as cenas do cais, que liberam as seguintes.")]
        [SerializeField] private CinematicDirector director;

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
        private readonly List<Transform> hiddenRoots = new List<Transform>();
        private readonly List<Renderer> scan = new List<Renderer>();
        private Action finished;
        private Material sea;
        private Mesh seaMesh, maskMesh;
        private GameObject seaPatch, mask;
        private bool storm, holdsSession, handedOver, recapture;
        private float flash, shade, white, startedAt, stormTime, stormElapsed;
        private IslandInterfacePanels panels;
        private const string CountScene = "Cinematics/M01_TrintaETres";
        private const string ArgumentScene = "Cinematics/M01_DiscussaoNoCais";
        private bool skipped, atPier, inConversation;
        private CinematicTake take;
        private PierRescue rescue;
        private HotelEscape hotel;
        private ArrivalRain rain;
        private OutboardMotor motor, mooredMotor;
        private CabinBoat cabin, mooredCabin;
        private StormOar oar;
        private const float BeforeDawn = 3.6f;
        private const float StormSeconds = 6.6f, OarCut = 3.55f;
        private static readonly Shot OarShot = new Shot
        {
            From = new Vector3(-3.35f, 1.95f, 1.75f), To = new Vector3(-3.05f, 1.85f, 1.35f), Focus = new Vector3(-.42f, .84f, -.42f), Fov = 42f
        };

        internal MooredBoat Berth => mooredBoat;
        internal Transform Vessel => boat;
        internal Mesh Intact => intactHull;
        public bool IsPlaying { get; private set; }

        // O motor vai na popa dos dois botes: o do palco, que o hotel também usa, e o que fica no píer.
        private void Awake()
        {
            if (boat != null)
            {
                cabin = CabinBoat.Mount(boat, Vector3.forward, hull.GetComponent<Renderer>());
                motor = OutboardMotor.Mount(boat, Vector3.forward);
                if (lantern != null) lantern.transform.localPosition = new Vector3(.65f, 1.15f, .68f);
                foreach (var passenger in passengers)
                {
                    Vector3 seat = passenger.name switch
                    {
                        "Nilo" => new Vector3(-.43f, .69f, .22f),
                        "Lara" => new Vector3(.43f, .69f, .22f),
                        _ => new Vector3(0, .69f, -.73f)
                    };
                    passenger.PrepareSeat(boat, seat);
                }
            }
            if (mooredBoat != null)
            {
                mooredBoat.BerthOffset = new Vector3(-.4f, .22f, 0);
                mooredCabin = CabinBoat.Mount(mooredBoat.transform, Vector3.right, mooredBoat.GetComponentInChildren<MeshRenderer>());
                mooredMotor = OutboardMotor.Mount(mooredBoat.transform, Vector3.right);
                TendMotor();
            }
        }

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

            if (rain != null) Destroy(rain.gameObject);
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
            clock.PreviewHour = 5.35f;
            hotel = new GameObject("Fuga do hotel").AddComponent<HotelEscape>();
            bool withHotel = hotel.Begin(session, panels, openSea + Vector3.up * 42, boat, intactHull,
                weather.GetComponentInChildren<ParticleSystem>(true));
            if (withHotel)
            {
                shade = 0;
                PlayLoop(stormLoop);
                while (!hotel.Advance()) yield return null;
            }
            CloseHotel();
            startedAt = Time.unscaledTime;
            stage.SetActive(true);
            StartStorm();
            float length = 0f;
            foreach (Shot shot in stormShots) length += shot.Seconds;
            StartCoroutine(Strike(StormSeconds));
            float pace = length / StormSeconds;
            float elapsed = 0f;
            bool lost = false;
            foreach (Shot shot in stormShots)
                for (float time = 0f; time < shot.Seconds; time += Time.deltaTime * pace, elapsed += Time.deltaTime)
                {
                    stormElapsed = elapsed;
                    if (withHotel) white = 1f - Mathf.SmoothStep(0f, 1f, elapsed / .28f);
                    else shade = 1f - Mathf.SmoothStep(0f, 1f, elapsed / 1.2f);
                    RideStorm();
                    oar.Tick(elapsed, Time.deltaTime, waveHeight * .12f);
                    if (elapsed < OarCut)
                    {
                        Aim(shot, time / shot.Seconds, openSea, Quaternion.Euler(0f, stormHeading, 0f), time <= 0f, .45f);
                        yield return null;
                        continue;
                    }
                    // Lara grita: a câmera chega perto de Nilo e desce com o remo.
                    Shot close = OarShot;
                    close.Focus = Vector3.Lerp(close.Focus, Quaternion.Euler(0f, -stormHeading, 0f) * (oar.Place - boat.position), oar.Pull * .5f);
                    Aim(close, (elapsed - OarCut) / (StormSeconds - OarCut), openSea, Quaternion.Euler(0f, stormHeading, 0f), !lost, .3f);
                    lost = true;
                    yield return null;
                }

            // O raio final cega a tela. Tudo muda no auge do branco.
            for (float time = 0f; time < .12f; time += Time.deltaTime)
            {
                white = time / .12f;
                RideStorm();
                oar.Tick(StormSeconds + time, Time.deltaTime, waveHeight * .12f);
                yield return null;
            }
            white = 1f;
            EndStorm();
            StartArrival();
            const float approachSeconds = 4.6f;
            for (float time = 0f; time < approachSeconds; time += Time.deltaTime)
            {
                white = 1f - Mathf.SmoothStep(0f, 1f, (time - .5f) / 1.4f);
                Sail(time / (approachSeconds - .5f));
                Aim(arrivalShot, time / approachSeconds, mooredBoat.Berth, Heading, time <= 0f, 0f);
                yield return null;
            }
            white = 0f;
            yield return WitnessArrival();
            HandOver();
        }

        private Quaternion Heading => Quaternion.LookRotation(mooredBoat.Heading * Vector3.right);

        private void Update()
        {
            // A rotina dos moradores ausentes segue: vara ou cesto equipado depois também some.
            foreach (Transform root in hiddenRoots) HideParts(root);
            TendMotor();
            if (hotel != null || rescue != null) return; // A também é o comando de puxar.
            if (!IsPlaying || inConversation || skipped || Time.unscaledTime - startedAt < .5f || !SkipPressed()) return;
            skipped = true;
            IslandInput.Use();
            if (atPier)
            {
                StopAllCoroutines();
                Complete();
                return;
            }
            if (!handedOver) HandOver();
            dawn.SkipDawn();
        }

        // Avariado até o quarto amanhecer, quando o bote aparece consertado. No primeiro dia ainda solta fumaça.
        private void TendMotor()
        {
            if (mooredMotor == null) return;
            int day = director != null && director.Campaign != null ? director.Campaign.Day : 1;
            mooredMotor.Broken = day <= Campaign.LastDay;
            mooredCabin.Condition(mooredMotor.Broken, !mooredMotor.Broken);
            mooredMotor.Smoke(day == 1 ? .62f : 0f, 6f);
        }

        internal static bool SkipPressed()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            return keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
                       keyboard.escapeKey.wasPressedThisFrame) ||
                   pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame);
        }

        // O galo depois do desembarque, que avança o calendário antes da contagem no cais.
        private void HandOver()
        {
            Dismantle();
            ReleaseSession();
            handedOver = true;
            bool pier = panels != null && panels.NoticeAnchor != null;
            if (dawn.PlayDawn(true, AfterDawn, endInBlack: pier)) return;
            Debug.LogError("Abertura: o galo do amanhecer não pôde tocar.", this);
            Complete();
        }

        private void AfterDawn()
        {
            if (!IsPlaying) return;
            if (panels == null || panels.NoticeAnchor == null)
            {
                Complete();
                return;
            }

            session.SetModalOpen(true);
            holdsSession = atPier = true;
            startedAt = Time.unscaledTime;
            StartRain();
            Hide(mooredBoat.transform);
            foreach (Transform group in absent) Hide(group);
            stage.SetActive(true);
            cabin.Condition(true);
            BreakMotor(.8f);
            if (lantern != null) lantern.enabled = true;
            foreach (BoatPassenger passenger in passengers) Hide(passenger.transform);
            Sail(1f);
            var count = Resources.Load<CinematicScript>(CountScene);
            var cast = CinematicDirector.Cast(count, panels, panels.Dialogue);
            rescue = gameObject.AddComponent<PierRescue>();
            if (!rescue.Begin(session.CameraRig, cast, mooredBoat, boat, landings[0].position.y, skipped))
            {
                Debug.LogError("Falta um dos quatro personagens do resgate.", this);
                EndRescue();
                return;
            }
            StartCoroutine(WaitForRescue());
        }

        private IEnumerator WaitForRescue()
        {
            while (rescue != null && !rescue.Finished)
            {
                if (rain != null) rain.SoundLevel = rescue.RainSound;
                yield return null;
            }
            if (rain != null) rain.SoundLevel = 1;
            EndRescue();
        }

        private void EndRescue()
        {
            if (director != null) director.MarkPlayed("M01_TrintaETres");
            if (!panels.Dialogue.HasEntry("RescueCount") && panels.Player.TryGetComponent(out CaisPlayerController nilo))
            {
                // De volta ao jogo, Nuno e o aviso estão dos dois lados da saída do píer.
                Vector3 pier = landings[0].position;
                nilo.ResetTo(new Vector3(pier.x - .3f, pier.y + .04f, pier.z + 4.55f), Quaternion.Euler(0, 25, 0));
                panels.GetComponent<FirstMissionGuide>()?.WaitAtPier();
            }
            panels.Dialogue.RegisterArrivalDeath();
            panels.Dialogue.RegisterRescue();
            if (rain != null) rain.ClearAtLargo(panels.Player);
            Dismantle();
            Complete();
        }

        private void StartRain()
        {
            if (rain != null) return;
            rain = new GameObject("Chuva no cais").AddComponent<ArrivalRain>();
            rain.Begin(session.CameraRig, weather.GetComponentInChildren<ParticleSystem>(true),
                mooredBoat.Berth, landings[0].position.y, stormLoop);
        }

        // A âncora das cenas do cais é o aviso que o jogador examina com E. Cada papel do roteiro usa o modelo
        // que o jogador conhece: Artur e Nuno, os amigos Lara e Breno e o próprio Nilo.
        private bool StartTake(string path, IslandDialogue dialogue)
        {
            var script = Resources.Load<CinematicScript>(path);
            if (script == null || panels == null || panels.NoticeAnchor == null)
            {
                Debug.LogError($"Abertura: cinemática {path} ausente.", this);
                return false;
            }
            // Nilo nunca aparece em dobro: o jogador some enquanto a cena toca, e quem anda com ele também.
            var absent = new List<Transform>();
            if (panels.Player != null) absent.Add(panels.Player);
            if (director != null && director.Party != null) absent.AddRange(director.Party.Bodies());
            take = new CinematicTake(script, panels.NoticeAnchor.position, CinematicDirector.Cast(script, panels, dialogue), absent);
            take.PrepareDialogue(dialogue.Memory);
            take.Advance(0f, session.CameraRig);
            shade = take.Shade;
            if (director != null) director.MarkPlayed(script.Id);
            return true;
        }

        private IEnumerator RunTake(Action after)
        {
            yield return null;
            while (take != null && !take.Finished)
            {
                take.Advance(Time.deltaTime, session.CameraRig);
                shade = take.Shade;
                yield return null;
            }
            after();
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
            if (!StartTake(ArgumentScene, dialogue))
            {
                IsPlaying = holdsSession = atPier = false;
                return false;
            }
            PlayLoop(calmLoop);
            StartCoroutine(RunTake(() =>
            {
                inConversation = dialogue != null && dialogue.BeginPierConversation(this);
                if (!inConversation) Complete();
            }));
            return true;
        }

        internal void EndPierConversation()
        {
            if (inConversation) Complete();
        }

        private void ClearPier()
        {
            if (!atPier) return;
            atPier = inConversation = false;
            take?.Dispose();
            take = null;
            RestoreHidden();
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
            // Um dos dois remos está nas mãos de Nilo.
            cabin.Condition(true);
            cabin.Open(0);
            cabin.Light(true);
            BreakMotor(1f);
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
            oar = new StormOar(boat, Passenger("Nilo"), Passenger("Lara"), Passenger("Breno"));
            RideStorm();
            PlayLoop(stormLoop);
        }

        private BoatPassenger Passenger(string role) => Array.Find(passengers, one => one.name == role) ?? passengers[0];

        // Parado desde o tiro, com a cana erguida para Lara caber no banco da popa.
        private void BreakMotor(float smoke)
        {
            motor.Running = false;
            motor.Folded = motor.Broken = true;
            // Só a tempestade tem vento próprio. Pular a abertura não pode levá-lo para o resgate.
            motor.Gale = Vector3.zero;
            motor.Smoke(smoke, 6f);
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
            // O vento da chuva deita a fumaça para longe da câmera.
            motor.Gale = Quaternion.Euler(0f, stormHeading, 0f) * new Vector3(1.9f, -.75f, -2.3f);
        }

        private void EndStorm()
        {
            storm = false;
            flash = 0f;
            oar?.Clear();
            oar = null;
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
            // Eles atracam ainda no escuro: é nessa hora que alguém grita na vila (spec 252).
            clock.PreviewHour = Mathf.Min(arrivalHour, BeforeDawn);
            StartRain();
            if (lantern != null) lantern.enabled = true;
            cabin.Condition(true);
            BreakMotor(1f);
            foreach (BoatPassenger passenger in passengers) passenger.Brace = 0f;
            Sail(0f);
            if (ambience != null) ambience.Stop();
        }

        private void Sail(float progress)
        {
            float left = 1f - Mathf.Clamp01(progress);
            Vector3 position = mooredBoat.Berth + Heading * (approach * (left * left));
            SeaSwell.Float(boat, position, Heading, mooredBoat.Amplitude, Time.timeSinceLevelLoad);
        }

        private void Aim(Shot shot, float progress, Vector3 origin, Quaternion heading, bool cut, float shake)
        {
            float ease = Mathf.SmoothStep(0f, 1f, progress);
            Vector3 eye = origin + heading * Vector3.Lerp(shot.From, shot.To, ease);
            Vector3 focus = boat.position + heading * shot.Focus;
            // Evita enquadrar a tripulação através da cabine.
            Vector3 localEye = Quaternion.Inverse(heading) * (eye - boat.position);
            if (localEye.z > .72f && Mathf.Abs(localEye.x) < 2.6f)
            {
                localEye.x = (localEye.x < 0 ? -1 : 1) * Mathf.Max(2.8f, localEye.z * 2.3f);
                eye = boat.position + heading * localEye;
            }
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
                if (moment >= length - 1f) break;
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
            if (arrivalTime >= 0f) PoseArrival();
            if (!storm && !hotel) return;
            Material sky = RenderSettings.skybox;
            if (sky == null) return;
            if (hotel) flash = hotel.Lightning;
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
        internal static Mesh BuildSea(float halfSize, int cells)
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
            var outline = new[] { new Vector2(4.2f, .03f), new Vector2(3.98f, .4f), new Vector2(3.62f, .74f),
                new Vector2(3.27f, .92f), new Vector2(2.75f, 1.04f), new Vector2(1.43f, 1.1f),
                new Vector2(-.27f, 1.06f), new Vector2(-1.12f, .98f), new Vector2(-1.73f, .89f) };
            var vertices = new Vector3[outline.Length * 2];
            var triangles = new List<int>();
            for (int i = 0; i < outline.Length; i++)
            {
                vertices[i * 2] = new Vector3(-outline[i].y, .72f, outline[i].x);
                vertices[i * 2 + 1] = new Vector3(outline[i].y, .72f, outline[i].x);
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
            if (root == null || hiddenRoots.Contains(root)) return;
            hiddenRoots.Add(root);
            HideParts(root);
        }

        private void HideParts(Transform root)
        {
            if (root == null) return;
            root.GetComponentsInChildren(true, scan);
            foreach (Renderer part in scan)
            {
                if (part.forceRenderingOff) continue;
                part.forceRenderingOff = true;
                hidden.Add(part);
            }
        }

        private void CloseHotel()
        {
            if (!hotel) return;
            hotel.gameObject.SetActive(false);
            Destroy(hotel.gameObject);
            hotel = null;
        }

        private void Dismantle()
        {
            CloseHotel();
            StopAllCoroutines();
            ClearArrival();
            if (rescue != null)
            {
                rescue.Close();
                Destroy(rescue);
                rescue = null;
            }
            if (lantern != null) lantern.enabled = false;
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
            hiddenRoots.Clear();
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
            if (rain != null) Destroy(rain.gameObject);
            if (!IsPlaying) return;
            ClearPier();
            Dismantle();
            ReleaseSession();
            IsPlaying = false;
            finished = null;
        }

        private void OnGUI()
        {
            if (!IsPlaying || inConversation || Event.current.type != EventType.Repaint) return;
            GUI.depth = -110;
            if (hotel != null) { hotel.Draw(); return; }
            var screen = new Rect(0f, 0f, Screen.width, Screen.height);
            if (shade > 0f) IslandUiArt.Fill(screen, new Color(Night.r, Night.g, Night.b, Mathf.Clamp01(shade)));
            if (arrivalTime >= 0f) DrawArrival();
            if (storm && lines.Length > 0)
            {
                Subtitle first = lines[0], last = lines[lines.Length - 1];
                CinematicSubtitles.Draw(first.Speaker, first.Text, stormElapsed - .8f, 2.4f);
                CinematicSubtitles.Draw(last.Speaker, last.Text, stormElapsed - 3.65f, 2.95f);
            }
            if (atPier)
            {
                IslandUiArt.BottomShade(new Rect(0, Screen.height * .62f, Screen.width, Screen.height * .38f));
                if (take != null) CinematicSubtitles.Draw(take.Lines, take.Elapsed, memory: panels.Dialogue.Memory);
            }
            if (white > 0f) IslandUiArt.Fill(screen, new Color(1f, 1f, 1f, Mathf.Clamp01(white)));

            if (rescue != null) rescue.Draw(panels.Dialogue.Memory);
            else CinematicSubtitles.DrawSkipHint(Time.unscaledTime - startedAt);
        }
    }
}
