using System;
using System.Collections;
using System.Collections.Generic;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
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
    public sealed class CinematicDirector : MonoBehaviour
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
        private CinematicTake take;
        private bool skipped;
        private float nextCheck, restUntil, startedAt, shade;

        /// <summary>Eventos que acontecem com o jogador no controle (spec 232).</summary>
        internal WorldEventDirector Events { get; private set; }
        /// <summary>Posse do lagarto rosa (spec 236).</summary>
        internal LizardKeeper Lizard { get; private set; }
        public bool IsPlaying => take != null;
        public bool HasPlayed(string id) => played.Contains(id);
        public void MarkPlayed(string id) => played.Add(id);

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
            gameObject.AddComponent<FirstMissionGuide>().Init(this, panels, clock);
        }

        private void Update()
        {
            if (IsPlaying)
            {
                if (Time.unscaledTime - startedAt >= .5f && OpeningSequence.SkipPressed()) skipped = true;
                return;
            }
            if (waiting.Count == 0 || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + CheckSeconds;
            HappenUnseen();
            if (opening != null && opening.IsPlaying) restUntil = Time.unscaledTime + RestSeconds;
            if (!Free || Time.unscaledTime < restUntil) return;
            BuildingReveal building = session.CameraRig.OccupiedBuilding;
            string place = building != null ? building.DisplayName : null;
            for (int i = 0; i < waiting.Count; i++)
            {
                CinematicScript script = waiting[i];
                if (!script.Start.Met(panels.Player.position, place, clock.Hour, played)) continue;
                waiting.RemoveAt(i);
                windows.RemoveAt(i);
                StartCoroutine(Play(script));
                return;
            }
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
            }
        }

        private bool Free => session != null && session.IsInitialized && !session.IsModalOpen && session.CameraRig != null &&
            panels != null && panels.Player != null && panels.Dialogue != null && panels.Dialogue.ReadyForCinematic &&
            clock != null && (opening == null || !opening.IsPlaying) && (dawn == null || !dawn.IsPlaying);

        /// <summary>Toca uma cena por ação do jogador (spec 236).</summary>
        /// <param name="settled">Aplica o resultado, vista ou pulada, antes de o jogador reaparecer.</param>
        internal bool Perform(string id, Action settled)
        {
            var script = Resources.Load<CinematicScript>("Cinematics/" + id);
            if (script == null || IsPlaying || !Free) return false;
            StartCoroutine(Play(script, settled));
            return true;
        }

        private IEnumerator Play(CinematicScript script, Action settled = null)
        {
            Dictionary<string, Animator> cast = Cast(script, panels, panels.Dialogue);
            foreach (CinematicScript.Actor role in script.Actors)
                if (role.Optional && cast.TryGetValue(role.Role, out Animator model) &&
                    (model.transform.position - script.Anchor - role.Position).sqrMagnitude > PresenceRadius * PresenceRadius)
                    cast.Remove(role.Role);
            session.SetModalOpen(true);
            skipped = false;
            startedAt = Time.unscaledTime;
            MarkPlayed(script.Id);
            // Nilo nunca aparece em dobro: o jogador some enquanto a cena toca.
            var absent = new List<Transform> { panels.Player };
            NpcActivityController[] passers = script.ClearRadius > 0f
                ? FindObjectsByType<NpcActivityController>(FindObjectsSortMode.None) : Array.Empty<NpcActivityController>();
            take = new CinematicTake(script, script.Anchor, cast, absent);
            Clear(script, passers);
            take.Advance(0f, session.CameraRig);
            session.CameraRig.CloseInteriorAwayFrom(script.Anchor);
            shade = take.Shade;
            yield return null;
            while (!skipped && !take.Finished)
            {
                Clear(script, passers);
                take.Advance(Time.deltaTime, session.CameraRig);
                shade = take.Shade;
                yield return null;
            }

            var lingering = new List<NpcActivityController>();
            foreach (CinematicScript.Actor role in script.Actors)
                if (role.Stays && take.Actor(role.Role) is { } actor) Settle(role.Role, cast[role.Role], actor.transform, role.Leaves ? null : lingering);
            settled?.Invoke();
            if (skipped) panels.Dialogue.AddLead(script.Id, script.Objective);
            Release();
            Leave(script);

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

        // A rotina segue durante a cena: quem chega perto depois do começo também some.
        private void Clear(CinematicScript script, NpcActivityController[] passers)
        {
            foreach (NpcActivityController passer in passers)
                if (passer != null && (passer.transform.position - script.Anchor).sqrMagnitude <= script.ClearRadius * script.ClearRadius)
                    take.Hide(passer.transform);
        }

        // O rastro fica no mundo pelo resto da partida, no lugar em que a cena o deixou.
        private static void Leave(CinematicScript script)
        {
            CinematicScript.Trace trace = script.Left;
            if (trace.Prefab == null) return;
            ReadableClue clue = Instantiate(trace.Prefab, CinematicTake.Ground(script.Anchor + trace.Position),
                Quaternion.Euler(0f, trace.Yaw, 0f));
            clue.name = trace.Prefab.name;
            clue.Scene = script.Id;
        }

        private void Release()
        {
            take?.Dispose();
            take = null;
            restUntil = Time.unscaledTime + RestSeconds;
            if (session == null) return;
            if (session.CameraRig != null) session.CameraRig.EndConversation();
            session.SetModalOpen(false);
        }

        private void Settle(string role, Animator original, Transform spot, List<NpcActivityController> lingering)
        {
            if (role == "Nilo")
            {
                if (panels.Player.TryGetComponent(out CaisPlayerController player)) player.ResetTo(spot.position, spot.rotation);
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

        /// <summary>Modelos que o jogador conhece, um por papel do roteiro.</summary>
        internal static Dictionary<string, Animator> Cast(CinematicScript script, IslandInterfacePanels panels,
            IslandDialogue dialogue)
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
                    _ => dialogue != null ? dialogue.ResidentModel(actor.Role) : null
                };
                if (model != null) cast[actor.Role] = model;
            }
            return cast;
        }

        private void OnDisable()
        {
            if (IsPlaying) Release();
            shade = 0f;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !IsPlaying && shade <= 0f) return;
            GUI.depth = -110;
            if (shade > 0f)
                IslandUiArt.Fill(new Rect(0f, 0f, Screen.width, Screen.height),
                    new Color(Night.r, Night.g, Night.b, Mathf.Clamp01(shade)));
            if (!IsPlaying) return;
            IslandUiArt.BottomShade(new Rect(0, Screen.height * .62f, Screen.width, Screen.height * .38f));
            CinematicSubtitles.Draw(take.Lines, take.Elapsed);
            CinematicSubtitles.DrawSkipHint(Time.unscaledTime - startedAt);
        }
    }
}
