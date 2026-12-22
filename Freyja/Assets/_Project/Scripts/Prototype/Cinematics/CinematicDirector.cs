using System.Collections;
using System.Collections.Generic;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using UnityEngine;
using UnityEngine.AI;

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
        private static readonly Color Night = new Color(.003f, .005f, .008f, 1f);

        [SerializeField] private CaisSessionController session;
        [SerializeField] private IslandInterfacePanels panels;
        [SerializeField] private CoastalDayNight clock;
        [SerializeField] private OpeningSequence opening;
        [SerializeField] private DayTransitionSequence dawn;

        private readonly List<CinematicScript> waiting = new List<CinematicScript>();
        private readonly HashSet<string> played = new HashSet<string>();
        private CinematicTake take;
        private bool skipped;
        private float nextCheck, startedAt, shade;

        public bool IsPlaying => take != null;
        public bool HasPlayed(string id) => played.Contains(id);
        public void MarkPlayed(string id) => played.Add(id);

        private void Awake()
        {
            foreach (CinematicScript script in Resources.LoadAll<CinematicScript>("Cinematics"))
                if (script.Start.IsSet) waiting.Add(script);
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
            if (!Free) return;
            BuildingReveal building = session.CameraRig.OccupiedBuilding;
            string place = building != null ? building.DisplayName : null;
            for (int i = 0; i < waiting.Count; i++)
            {
                CinematicScript script = waiting[i];
                if (!script.Start.Met(panels.Player.position, place, clock.Hour, played)) continue;
                waiting.RemoveAt(i);
                StartCoroutine(Play(script));
                return;
            }
        }

        private bool Free => session != null && session.IsInitialized && !session.IsModalOpen && session.CameraRig != null &&
            panels != null && panels.Player != null && panels.Dialogue != null && panels.Dialogue.ReadyForCinematic &&
            clock != null && (opening == null || !opening.IsPlaying) && (dawn == null || !dawn.IsPlaying);

        private IEnumerator Play(CinematicScript script)
        {
            Dictionary<string, Animator> cast = Cast(script, panels, panels.Dialogue);
            session.SetModalOpen(true);
            skipped = false;
            startedAt = Time.unscaledTime;
            MarkPlayed(script.Id);
            // Nilo nunca aparece em dobro: o jogador some enquanto a cena toca.
            take = new CinematicTake(script, script.Anchor, cast, new[] { panels.Player });
            take.Advance(0f, session.CameraRig);
            shade = take.Shade;
            yield return null;
            while (!skipped && !take.Finished)
            {
                take.Advance(Time.deltaTime, session.CameraRig);
                shade = take.Shade;
                yield return null;
            }

            var lingering = new List<NpcActivityController>();
            foreach (CinematicScript.Actor role in script.Actors)
                if (role.Stays && take.Actor(role.Role) is { } actor) Settle(role.Role, cast[role.Role], actor.transform, lingering);
            if (skipped) panels.Dialogue.AddLead(script.Id, script.Objective);
            Release();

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

        private void Release()
        {
            take?.Dispose();
            take = null;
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
            if (routine.CancelExternal("cinematic") != null) lingering.Add(routine);
            if (!routine.TryGetComponent(out NavMeshAgent agent) || !agent.enabled || !agent.Warp(spot.position))
                routine.transform.position = spot.position;
            routine.transform.rotation = spot.rotation;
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
