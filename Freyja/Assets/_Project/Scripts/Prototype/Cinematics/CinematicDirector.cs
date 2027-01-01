using System;
using System.Collections;
using System.Collections.Generic;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using Freyja.Prototype.Missions;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Freyja.Prototype.Cinematics
{
    /// <summary>
    /// Toca as cinematics que têm gatilho no próprio roteiro (spec 230), uma vez por partida. O registro vive na cena:
    /// "Reiniciar e ver abertura" a recarrega e zera tudo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class CinematicDirector : MonoBehaviour
    {
        private const float CheckSeconds = .25f;
        private const float RevealSeconds = .5f;
        // Tempo para o jogador alcançar quem ficou da cena antes de a rotina o levar embora.
        private const float LingerSeconds = 12f;
        // Respiro entre duas cenas: o jogador recupera o controle antes da próxima.
        private const float RestSeconds = 5f;
        // Ator opcional mais longe que isto do seu lugar na cena não entra nela.
        private const float PresenceRadius = 3f;
        private static readonly Color Night = new Color(.003f, .005f, .008f, 1f);

        [SerializeField] private CaisSessionController session;
        [SerializeField] private IslandInterfacePanels panels;
        [SerializeField] private CoastalDayNight clock;
        [SerializeField] private OpeningSequence opening;
        [SerializeField] private DayTransitionSequence dawn;

        private readonly List<CinematicScript> waiting = new List<CinematicScript>();
        // Janelas de horário já abertas, na mesma ordem de waiting.
        private readonly List<bool> windows = new List<bool>();
        private readonly HashSet<string> played = new HashSet<string>();
        // Cenas que deixaram uma pista no mundo, para devolvê-la com a partida (spec 245).
        private readonly List<string> left = new List<string>();
        private CinematicTake take;
        private bool skipped;
        private float nextCheck, restUntil, startedAt, shade;

        /// <summary>Eventos que acontecem com o jogador no controle (spec 232).</summary>
        internal WorldEventDirector Events { get; private set; }
        /// <summary>Posse do lagarto rosa (spec 236).</summary>
        internal LizardKeeper Lizard { get; private set; }
        /// <summary>Dias, entregas e mortes (spec 237).</summary>
        internal CampaignDirector Campaign { get; private set; }
        /// <summary>Missão dos caranguejos (spec 243).</summary>
        internal CrabHunt Crabs { get; private set; }
        /// <summary>As outras missões da campanha (spec 243).</summary>
        internal MissionBoard Missions { get; private set; }
        /// <summary>As duas noites para jogar (spec 258), ou nulo.</summary>
        internal IslandNight Nights => nights != null ? nights : nights = Missions != null ? Missions.Get<IslandNight>() : null;
        private IslandNight nights;
        internal bool AtNight => Nights != null && Nights.Active;
        /// <summary>Lara e Breno andam com Nilo (spec 244).</summary>
        internal CompanionParty Party { get; private set; }
        /// <summary>Moradores fogem da chuva (spec 245).</summary>
        internal RainShelter Shelter { get; private set; }
        /// <summary>Dicas de Lara e Breno (spec 244).</summary>
        internal CompanionVoice Voice { get; private set; }
        /// <summary>A marmita de Ivo (spec 245).</summary>
        internal LunchErrand Lunch { get; private set; }
        /// <summary>A pancada do começo da M01 (spec 245).</summary>
        internal FirstRain Rain { get; private set; }
        /// <summary>Lara na frente até o largo (spec 233).</summary>
        internal FirstMissionGuide Guide { get; private set; }
        /// <summary>Partida guardada (spec 245).</summary>
        internal SaveKeeper Saves { get; private set; }
        // Além disto, a legenda da cena ao vivo não alcança o jogador.
        private const float EarshotRadius = 14f;
        // Cena sem câmera, com o jogador no controle.
        private CinematicTake live;
        private Vector3 takeAnchor;
        /// <summary>Onde se passa a cena em andamento; nulo sem cena com lugar.</summary>
        internal Vector3? StageAnchor => take != null ? takeAnchor : live != null ? liveScript.Anchor : (Vector3?)null;
        private CinematicScript liveScript;
        public bool IsPlaying => take != null;
        public bool HasPlayed(string id) => played.Contains(id);
        public void MarkPlayed(string id) => played.Add(id);
        internal void Unmark(string id) => played.Remove(id);

        /// <summary>O morador está representado numa cena ao vivo: não conversa até ela acabar.</summary>
        internal bool Busy(string resident) => live != null && Array.Exists(liveScript.Actors, actor => actor.Role == resident);

        private void Awake()
        {
            foreach (CinematicScript script in Resources.LoadAll<CinematicScript>("Cinematics"))
            {
                if (!script.Start.IsSet) continue;
                waiting.Add(script);
                windows.Add(false);
            }
        }

        private void Start()
        {
            Events = gameObject.AddComponent<WorldEventDirector>();
            Events.Init(this, panels, clock);
            Lizard = gameObject.AddComponent<LizardKeeper>();
            Lizard.Init(this, panels, clock);
            Campaign = gameObject.AddComponent<CampaignDirector>();
            Campaign.Init(this, panels, clock, dawn);
            Party = gameObject.AddComponent<CompanionParty>();
            Party.Init(this, panels, clock, session);
            Shelter = gameObject.AddComponent<RainShelter>();
            Shelter.Init(this, panels, session);
            gameObject.AddComponent<ResidentTracks>().Init(this, panels);
            Voice = gameObject.AddComponent<CompanionVoice>();
            Voice.Init(this, panels, clock);
            Lunch = gameObject.AddComponent<LunchErrand>();
            Lunch.Init(this, panels, clock);
            Guide = gameObject.AddComponent<FirstMissionGuide>();
            Guide.Init(this, panels, clock);
            Rain = gameObject.AddComponent<FirstRain>();
            Rain.Init(this, panels, clock);
            Crabs = gameObject.AddComponent<CrabHunt>();
            Crabs.Init(this, panels, clock, session);
            Missions = gameObject.AddComponent<MissionBoard>();
            Missions.Init(this, panels, clock, session);
            Saves = gameObject.AddComponent<SaveKeeper>();
            Saves.Init(this, panels, clock, session);
        }

        internal int PlayedCount => played.Count;

        /// <summary>Jogador livre e nenhuma cena ao vivo pela metade.</summary>
        internal bool Quiet => Free && live == null;

        internal void Capture(SavedGame game)
        {
            game.Played.AddRange(played);
            game.Left.AddRange(left);
            foreach (CinematicScript script in Resources.LoadAll<CinematicScript>("Cinematics"))
                if (script.Start.IsSet && !waiting.Contains(script)) game.Spent.Add(script.Id);
            for (int i = 0; i < waiting.Count; i++)
                if (windows[i]) game.Opened.Add(waiting[i].Id);
        }

        internal void Restore(SavedGame game)
        {
            played.Clear();
            played.UnionWith(game.Played);
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                windows[i] = game.Opened.Contains(waiting[i].Id);
                if (!game.Spent.Contains(waiting[i].Id)) continue;
                waiting.RemoveAt(i);
                windows.RemoveAt(i);
            }
            foreach (string id in game.Left)
                if (Resources.Load<CinematicScript>("Cinematics/" + id) is { } script) Leave(script);
            restUntil = Time.unscaledTime + RestSeconds;
        }

        private void Update()
        {
            if (IsPlaying)
            {
                if (patrol != null) patrol.Tick(0f);
                // O roteiro automático deixa a cena montar e a pula em seguida.
                if (Time.unscaledTime - startedAt >= .5f && OpeningSequence.SkipPressed() ||
                    CaisSessionController.Unattended && Time.unscaledTime - startedAt >= 1.5f)
                {
                    // O mesmo botão conversa e examina: pular não pode abrir o que está perto.
                    skipped = true;
                    IslandInput.Use();
                }
                return;
            }
            TickPatrol();
            AdvanceLive();
            if (waiting.Count == 0 || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + CheckSeconds;
            HappenUnseen();
            if (opening != null && opening.IsPlaying) restUntil = Time.unscaledTime + RestSeconds;
            if (!Free || Pursued || Time.unscaledTime < restUntil) return;
            BuildingReveal building = session.CameraRig.OccupiedBuilding;
            string place = building != null ? building.DisplayName : null;
            for (int i = 0; i < waiting.Count; i++)
            {
                CinematicScript script = waiting[i];
                if (!script.Start.Met(panels.Player.position, place, clock.Hour, played)) continue;
                if (script.Live && live != null || Missions != null && Missions.Holds(script.Id)) continue;
                if (script.Id == LunchErrand.Scene && Lunch.HoldsScene) continue;
                waiting.RemoveAt(i);
                windows.RemoveAt(i);
                if (script.Live)
                {
                    StartLive(script);
                    return;
                }
                StartCoroutine(Play(script));
                return;
            }
        }

        private void StartLive(CinematicScript script)
        {
            MarkPlayed(script.Id);
            liveScript = script;
            live = new CinematicTake(script, script.Anchor, Cast(script, panels, panels.Dialogue));
            var others = new List<Transform> { panels.Player };
            foreach (NpcActivityController resident in FindObjectsByType<NpcActivityController>(FindObjectsSortMode.None))
                others.Add(resident.transform);
            if (script.Id == LunchErrand.Scene) Lunch.Prepare(live);
            live.Mingle(others);
            live.Advance(0f, null);
        }

        private void AdvanceLive()
        {
            if (live == null || session.IsModalOpen) return;
            live.Advance(Time.deltaTime, null);
            if (live.Finished) EndLive();
        }

        /// <summary>Encerra a cena ao vivo com tudo o que ela deixaria.</summary>
        internal void FinishLive() => EndLive();

        private void EndLive()
        {
            if (live == null) return;
            CinematicTake take = live;
            live = null;
            foreach (CinematicScript.Actor role in liveScript.Actors)
                if (role.Stays && take.Actor(role.Role) is { } actor && panels.Dialogue.ResidentModel(role.Role) is { } original)
                    Settle(role.Role, original, actor.transform, null);
            take.Dispose();
            Leave(liveScript);
            WriteDown(liveScript);
        }

        private void WriteDown(CinematicScript script)
        {
            if (!string.IsNullOrEmpty(script.Notes.Id)) panels.Dialogue.RegisterScene(script.Notes);
        }

        // Acompanha o relógio mesmo no respiro ou com outra cena na frente: a janela pode abrir e fechar nesse meio-tempo.
        private void HappenUnseen()
        {
            if (clock == null) return;
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                CinematicScript script = waiting[i];
                bool open = windows[i];
                bool lapsed = script.Start.Lapsed(clock.Hour, played, ref open);
                windows[i] = open;
                if (!lapsed) continue;
                waiting.RemoveAt(i);
                windows.RemoveAt(i);
                MarkPlayed(script.Id);
                Leave(script);
                WriteDown(script);
            }
        }

        internal bool Free => session != null && session.IsInitialized && !session.IsModalOpen && session.CameraRig != null &&
            panels != null && panels.Player != null && panels.Dialogue != null && panels.Dialogue.ReadyForCinematic &&
            clock != null && (opening == null || !opening.IsPlaying) && (dawn == null || !dawn.IsPlaying) &&
            // Cenas e pôr do sol esperam o desafio em andamento.
            (Crabs == null || !Crabs.Running) && (Missions == null || !Missions.Running);

        /// <summary>Uma cena, a abertura ou a virada do dia ocupa a tela.</summary>
        internal bool Staged => IsPlaying || opening != null && opening.IsPlaying || dawn != null && dawn.IsPlaying;

        /// <summary>Toca uma cena por ação do jogador (spec 236).</summary>
        /// <param name="settled">Aplica o resultado, vista ou pulada, antes de o jogador reaparecer.</param>
        /// <param name="stage">Lugar e papel "Alvo" das cenas sem âncora própria.</param>
        /// <param name="after">Emenda outra sequência no escuro, sem devolver o controle.</param>
        internal bool Perform(string id, Action settled, SceneStage stage = null, Action after = null)
        {
            var script = Resources.Load<CinematicScript>("Cinematics/" + id);
            if (script == null || IsPlaying || !Free) return false;
            StartCoroutine(Play(script, settled, stage, after));
            return true;
        }

        private IEnumerator Play(CinematicScript script, Action settled = null, SceneStage stage = null, Action after = null)
        {
            EndLive();
            Vector3 anchor = stage != null ? stage.Anchor : script.Anchor;
            takeAnchor = anchor;
            Dictionary<string, Animator> cast = Cast(script, panels, panels.Dialogue, stage?.Target);
            foreach (CinematicScript.Actor role in script.Actors)
                if (role.Optional && cast.TryGetValue(role.Role, out Animator model) &&
                    (model.transform.position - anchor - role.Position).sqrMagnitude > PresenceRadius * PresenceRadius)
                    cast.Remove(role.Role);
            session.SetModalOpen(true);
            skipped = false;
            startedAt = Time.unscaledTime;
            MarkPlayed(script.Id);
            // Nilo nunca aparece em dobro: o jogador some enquanto a cena toca.
            var absent = new List<Transform> { panels.Player };
            if (stage?.OpenDoor != null) absent.Add(stage.OpenDoor);
            if (script.Id == "M02_PorDoSolMorte" && stage?.BehindChair != null) absent.Add(stage.BehindChair);
            absent.AddRange(Party.Bodies());
            absent.AddRange(PatrolBodies());
            take = new CinematicTake(script, anchor, cast, absent, stage?.Yaw ?? 0f, stage?.Target, Campaign.Ashore, Campaign.Missing,
                Prototype.Campaign.Possessed(Campaign.Day));
            if (script.Id == "M08_Mesa" && Missions != null) Missions.Get<Prototype.Missions.VillageChoices>()?.Furnish(take);
            if (PoliceLanding.Directs(script.Id)) dock = PoliceLanding.Begin(take, panels, opening, Campaign);
            take.PrepareDialogue(panels.Dialogue.Memory);
            if (script.ShowHour >= 0f) clock.PreviewHour = script.ShowHour;
            take.Advance(0f, session.CameraRig);
            session.CameraRig.CloseInteriorAwayFrom(anchor);
            shade = take.Shade;
            yield return null;
            while (!skipped && !take.Finished)
            {
                take.Advance(Time.deltaTime, session.CameraRig);
                shade = take.Shade;
                yield return null;
            }

            if (skipped) take.Finish();
            var lingering = new List<NpcActivityController>();
            foreach (CinematicScript.Actor role in script.Actors)
                if (role.Stays && take.Actor(role.Role) is { } actor) Settle(role.Role, cast[role.Role], actor.transform, role.Leaves ? null : lingering);
            settled?.Invoke();
            if (skipped) panels.Dialogue.AddLead(script.Id, script.Objective);
            WriteDown(script);
            Release();
            Leave(script);

            if (after != null)
            {
                // O preto cobre a emenda com o que vem a seguir.
                shade = 1f;
                after();
                for (float time = 0f; time < RevealSeconds && !IsPlaying; time += Time.deltaTime) yield return null;
                if (!IsPlaying) shade = 0f;
                yield break;
            }
            for (shade = 1f; shade > 0f; shade -= Time.deltaTime / RevealSeconds) yield return null;
            shade = 0f;
            for (float time = 0f; time < LingerSeconds; time += Time.deltaTime)
            {
                // Uma conversa também segura a rotina e a retoma no fim.
                while (session.IsModalOpen) yield return null;
                yield return null;
            }
            foreach (NpcActivityController routine in lingering)
                if (routine != null && routine.isActiveAndEnabled && routine.CurrentIntent != null)
                    routine.Resume(routine.CurrentIntent);
        }

        // O rastro fica no mundo pelo resto da partida, no lugar em que a cena o deixou.
        private void Leave(CinematicScript script)
        {
            CinematicScript.Trace trace = script.Left;
            if (trace.Prefab == null) return;
            left.Add(script.Id);
            ReadableClue clue = Instantiate(trace.Prefab, CinematicTake.Ground(script.Anchor + trace.Position),
                Quaternion.Euler(0f, trace.Yaw, 0f));
            clue.name = trace.Prefab.name;
            clue.Scene = script.Id;
            if (script.Id == LunchErrand.Scene) Lunch.Cool(clue);
        }

        private void Release()
        {
            if (dock) dock.Close();
            dock = null;
            take?.Dispose();
            take = null;
            if (clock != null) clock.PreviewHour = null;
            restUntil = Time.unscaledTime + RestSeconds;
            if (session == null) return;
            if (session.CameraRig != null) session.CameraRig.EndConversation();
            session.SetModalOpen(false);
        }

        private void Settle(string role, Animator original, Transform spot, List<NpcActivityController> lingering)
        {
            if (role == "Nilo")
            {
                if (panels.Player.TryGetComponent(out CaisPlayerController player)) player.ResetTo(Footing(spot.position), spot.rotation);
                return;
            }
            var routine = original.GetComponentInParent<NpcActivityController>();
            if (routine == null || !routine.isActiveAndEnabled) return;
            bool cancelled = routine.CancelExternal("cinematic") != null;
            if (cancelled) lingering?.Add(routine);
            if (!routine.TryGetComponent(out NavMeshAgent agent) || !agent.enabled || !agent.Warp(spot.position))
                routine.transform.position = spot.position;
            routine.transform.rotation = spot.rotation;
            if (cancelled && lingering == null && routine.CurrentIntent != null) routine.Resume(routine.CurrentIntent);
        }

        // A marca da cena pode estar na beira do píer: quem joga volta ao chão firme mais perto dela.
        private static Vector3 Footing(Vector3 spot)
        {
            if (Stands(spot)) return spot;
            for (float reach = .2f; reach < 1.1f; reach += .2f)
                for (int side = 0; side < 8; side++)
                {
                    Vector3 place = spot + Quaternion.Euler(0f, side * 45f, 0f) * Vector3.forward * reach;
                    if (Stands(place) && !Physics.CheckCapsule(place + Vector3.up * .5f, place + Vector3.up * 1.4f, .3f, ~0, QueryTriggerInteraction.Ignore))
                        return place;
                }
            return spot;
        }

        private static bool Stands(Vector3 place)
        {
            for (int side = 0; side < 8; side++)
            {
                Vector3 edge = place + Quaternion.Euler(0f, side * 45f, 0f) * Vector3.forward * .35f + Vector3.up * .5f;
                if (!Physics.Raycast(edge, Vector3.down, 1f, ~0, QueryTriggerInteraction.Ignore)) return false;
            }
            return true;
        }

        /// <summary>Modelos que o jogador conhece, um por papel do roteiro.</summary>
        internal static Dictionary<string, Animator> Cast(CinematicScript script, IslandInterfacePanels panels,
            IslandDialogue dialogue, string target = null)
        {
            var cast = new Dictionary<string, Animator>();
            foreach (CinematicScript.Actor actor in script.Actors)
            {
                Animator model = actor.Role switch
                {
                    "Artur" => dialogue != null ? dialogue.HarbourMaster : null,
                    "Nuno" => dialogue != null ? dialogue.NunoModel : null,
                    "Lagarto" => Object.FindFirstObjectByType<LizardPatrol>() is { } lizard ? lizard.Model : null,
                    "Nilo" => panels.Player != null ? panels.Player.GetComponentInChildren<Animator>() : null,
                    "Alvo" => dialogue != null && target != null ? dialogue.ResidentModel(target) : null,
                    // Quem não está em si hoje; a cena decide se dá para ver o rosto.
                    "Possuído" => dialogue != null ? dialogue.PossessedModel : null,
                    _ => dialogue != null ? dialogue.ResidentModel(actor.Role) : null
                };
                // Quem morreu fica inativo e não volta nas cenas.
                if (model != null && model.gameObject.activeInHierarchy) cast[actor.Role] = model;
            }
            return cast;
        }

        private void OnDisable()
        {
            StopPatrol();
            live?.Dispose();
            live = null;
            if (IsPlaying) Release();
            shade = 0f;
        }

        /// <summary>Uma cena ao vivo está perto o bastante para o jogador ler as falas dela.</summary>
        internal bool LiveInEarshot => live != null && !session.IsModalOpen && panels.Player != null &&
            (panels.Player.position - liveScript.Anchor).sqrMagnitude <= EarshotRadius * EarshotRadius;

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!Staged && Free) patrol?.Draw();
            if (LiveInEarshot)
                CinematicSubtitles.Draw(live.Lines, live.Elapsed, .1f);
            if (!IsPlaying && shade <= 0f) return;
            GUI.depth = -110;
            if (IsPlaying && take.Dread > 0f)
                IslandUiArt.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(.42f, .02f, .03f, .2f * take.Dread));
            if (shade > 0f)
                IslandUiArt.Fill(new Rect(0f, 0f, Screen.width, Screen.height),
                    new Color(Night.r, Night.g, Night.b, Mathf.Clamp01(shade)));
            if (!IsPlaying) return;
            IslandUiArt.BottomShade(new Rect(0, Screen.height * .62f, Screen.width, Screen.height * .38f));
            CinematicSubtitles.Draw(take.Lines, take.Elapsed, memory: panels.Dialogue.Memory);
            CinematicSubtitles.DrawSkipHint(Time.unscaledTime - startedAt);
        }
    }
}
