using System.Collections.Generic;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using UnityEngine;

namespace Freyja.Prototype.Cinematics
{
    /// <summary>
    /// Conduz os <see cref="WorldEvent"/> uma vez por partida. Criado pelo <see cref="CinematicDirector"/>, vive na cena:
    /// reiniciar zera tudo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldEventDirector : MonoBehaviour
    {
        private const float CheckSeconds = .25f;

        private readonly List<WorldEvent> waiting = new List<WorldEvent>();
        private readonly List<WorldEvent> running = new List<WorldEvent>();
        private readonly HashSet<WorldEvent> traced = new HashSet<WorldEvent>();
        private CinematicDirector scenes;
        private IslandInterfacePanels panels;
        private CoastalDayNight clock;
        private NpcWorldRuntimeDriver routines;
        private LizardPatrol lizard;
        private float nextCheck;

        internal void Init(CinematicDirector director, IslandInterfacePanels owner, CoastalDayNight time)
        {
            scenes = director;
            panels = owner;
            clock = time;
            routines = FindFirstObjectByType<NpcWorldRuntimeDriver>();
            lizard = FindFirstObjectByType<LizardPatrol>();
            waiting.AddRange(Resources.LoadAll<WorldEvent>("WorldEvents"));
        }

        internal void Capture(SavedGame game)
        {
            foreach (WorldEvent happening in running)
                game.Events.Add(new SavedGame.Happening { Name = happening.name, Running = true, Traced = traced.Contains(happening) });
            foreach (WorldEvent happening in traced)
                if (!running.Contains(happening)) game.Events.Add(new SavedGame.Happening { Name = happening.name, Traced = true });
        }

        /// <summary>O sinal da rotina volta pelo calendário; aqui voltam o evento, o rastro e o lugar do lagarto.</summary>
        internal void Restore(SavedGame game)
        {
            foreach (SavedGame.Happening saved in game.Events)
            {
                WorldEvent happening = waiting.Find(other => other.name == saved.Name);
                if (happening == null) continue;
                waiting.Remove(happening);
                if (saved.Running) running.Add(happening);
                if (saved.Traced && traced.Add(happening)) LeaveTrace(happening);
                if (saved.Running && lizard != null && happening.LizardRadius > 0f)
                    lizard.StayNear(happening.LizardPosition, happening.LizardRadius, panels.Player);
            }
        }

        /// <summary>O morador está agora no lugar aonde um evento o levou.</summary>
        internal bool IsThere(string resident) =>
            running.Exists(happening => happening.Resident == resident && Arrived(happening));

        /// <summary>O evento que prende o lagarto a um lugar, depois que o morador chegou lá; nulo antes disso.</summary>
        internal WorldEvent LizardGarden
        {
            get
            {
                foreach (WorldEvent happening in traced)
                    if (happening.LizardRadius > 0f) return happening;
                return null;
            }
        }

        private bool Arrived(WorldEvent happening)
        {
            Animator model = panels.Dialogue != null ? panels.Dialogue.ResidentModel(happening.Resident) : null;
            return model != null && happening.Arrived(model.transform.position);
        }

        private void Update()
        {
            if (clock == null || panels == null || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + CheckSeconds;
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                WorldEvent happening = waiting[i];
                if (!happening.Starts(scenes.HasPlayed(happening.After), scenes.IsPlaying, clock.Hour)) continue;
                waiting.RemoveAt(i);
                running.Add(happening);
                if (routines != null) routines.RaiseForToday(happening.Flag);
                if (lizard != null && happening.LizardRadius > 0f)
                    lizard.StayNear(happening.LizardPosition, happening.LizardRadius, panels.Player);
            }
            for (int i = running.Count - 1; i >= 0; i--)
            {
                WorldEvent happening = running[i];
                // A madrugada também encerra, se o relógio saltar por cima da hora final.
                bool over = clock.Hour >= happening.UntilHour || clock.Hour < CoastalDayNight.DayStart;
                if ((over || Arrived(happening)) && traced.Add(happening)) LeaveTrace(happening);
                if (!over) continue;
                running.RemoveAt(i);
                if (lizard != null && happening.LizardRadius > 0f) lizard.Roam();
            }
        }

        private static void LeaveTrace(WorldEvent happening)
        {
            if (happening.Trace == null) return;
            ReadableClue clue = Instantiate(happening.Trace, CinematicTake.Ground(happening.TracePosition),
                Quaternion.Euler(0f, happening.TraceYaw, 0f));
            clue.name = happening.Trace.name;
        }
    }
}
