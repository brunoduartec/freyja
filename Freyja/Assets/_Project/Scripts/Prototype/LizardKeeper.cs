using Freyja.Environment;
using Freyja.Prototype.Cinematics;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Posse do lagarto rosa (spec 236): pode ser pego na horta de dia, vai no ombro de Nilo e volta para lá às 18h.
    /// Criado pelo <see cref="CinematicDirector"/>, vive na cena: reiniciar zera tudo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LizardKeeper : MonoBehaviour
    {
        public const string Scene = "M02_LagartoRosa";
        private const string Friend = "Caio Marçal";
        private const float CheckSeconds = .25f;
        private const float Reach = 1.6f;
        // Longe da horta ele ainda está a caminho dela.
        private const float GardenRadius = 2.5f;

        private CinematicDirector scenes;
        private IslandInterfacePanels panels;
        private CoastalDayNight clock;
        private LizardPatrol lizard;
        private bool staying;
        private float nextCheck;

        /// <summary>Está no ombro do jogador.</summary>
        public bool Held { get; private set; }

        internal void Init(CinematicDirector director, IslandInterfacePanels owner, CoastalDayNight time)
        {
            scenes = director;
            panels = owner;
            clock = time;
            lizard = FindFirstObjectByType<LizardPatrol>();
        }

        /// <param name="found">Caio já chegou à horta, ou o dia dele lá já passou.</param>
        public static bool CanBeTaken(bool found, bool held, float hour) =>
            found && !held && hour >= CoastalDayNight.DayStart && hour < CoastalDayNight.DayEnd;

        /// <summary>De dia ele fica na horta, mesmo depois do dia em que Caio o mostrou.</summary>
        public static bool StaysInGarden(bool found, bool held, float hour, float untilHour) =>
            found && !held && hour >= CoastalDayNight.DayStart && hour < untilHour;

        private WorldEvent Garden => scenes.Events != null ? scenes.Events.LizardGarden : null;

        internal Vector3 Position => lizard.transform.position;

        internal bool InReach(Vector3 player)
        {
            if (lizard == null || clock == null) return false;
            WorldEvent garden = Garden;
            return garden != null && CanBeTaken(true, Held, clock.Hour) &&
                (Position - garden.LizardPosition).sqrMagnitude <= GardenRadius * GardenRadius &&
                (Position - player).sqrMagnitude <= Reach * Reach;
        }

        /// <summary>Na primeira vez toca a cena; nas outras ele sobe direto.</summary>
        internal bool Take()
        {
            if (Held || !InReach(panels.Player.position)) return false;
            if (scenes.HasPlayed(Scene))
            {
                Climb(false);
                return true;
            }
            bool accompanied = scenes.Events.IsThere(Friend);
            return scenes.Perform(Scene, () => Climb(accompanied));
        }

        private void Climb(bool accompanied)
        {
            Held = true;
            staying = false;
            lizard.Ride(panels.Player.GetComponentInChildren<Animator>());
            panels.Dialogue.RegisterLizard(accompanied);
        }

        private void Update()
        {
            if (lizard == null || clock == null || panels == null || panels.Player == null ||
                Time.unscaledTime < nextCheck || scenes.IsPlaying) return;
            nextCheck = Time.unscaledTime + CheckSeconds;
            WorldEvent garden = Garden;
            if (garden == null) return;
            if (Held && (clock.Hour >= CoastalDayNight.DayEnd || clock.Hour < CoastalDayNight.DayStart))
            {
                Held = false;
                lizard.Dismount(garden.LizardPosition);
                panels.Dialogue.LoseLizard();
            }
            bool stay = StaysInGarden(true, Held, clock.Hour, garden.UntilHour);
            if (stay == staying) return;
            staying = stay;
            if (stay) lizard.StayNear(garden.LizardPosition, garden.LizardRadius, panels.Player);
            else if (!Held) lizard.Roam();
        }
    }
}
