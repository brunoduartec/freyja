using System;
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
        private bool staying, spent;
        // Depois do primeiro dia o lagarto aparece em outro lugar, sem Caio.
        private Vector3? home;
        private const float HomeRadius = .6f;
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
        private Vector3? Place => home ?? (Garden != null ? Garden.LizardPosition : (Vector3?)null);
        private float Until => home.HasValue || Garden == null ? CoastalDayNight.DayEnd : Garden.UntilHour;

        /// <summary>Curou alguém: some até o dia seguinte.</summary>
        internal void Spend()
        {
            Release();
            spent = true;
            lizard.gameObject.SetActive(false);
        }

        /// <summary>Foge de quem não precisava dele e volta para o lugar do dia.</summary>
        internal void Escape()
        {
            Release();
            panels.Dialogue.LoseLizard(home.HasValue);
        }

        /// <summary>Novo dia, novo lugar.</summary>
        internal void Renew(Vector3 place)
        {
            Release();
            spent = false;
            Shy = null;
            home = place;
            lizard.gameObject.SetActive(true);
            lizard.Appear(place);
            staying = false;
        }

        private void Release()
        {
            if (!Held) return;
            Held = false;
            staying = false;
            lizard.Dismount(Place ?? lizard.transform.position);
        }

        internal void Capture(SavedGame game)
        {
            game.LizardHeld = Held;
            game.LizardSpent = spent;
            game.LizardMoved = home.HasValue;
            game.LizardHome = home ?? default;
        }

        /// <summary>Volta ao ombro, ao lugar do dia ou some, sem repetir a cena nem o registro no caderno.</summary>
        internal void Restore(SavedGame game)
        {
            home = game.LizardMoved ? game.LizardHome : (Vector3?)null;
            spent = game.LizardSpent;
            staying = false;
            if (lizard == null) return;
            if (spent) lizard.gameObject.SetActive(false);
            else if (game.LizardHeld)
            {
                Held = true;
                lizard.Ride(panels.Player.GetComponentInChildren<Animator>());
            }
            else if (Place.HasValue && StaysInGarden(true, false, clock.Hour, Until)) lizard.Appear(Place.Value);
        }

        /// <summary>Já saiu da horta: no ombro, gasto numa cura ou em outro lugar num dia seguinte.</summary>
        internal bool Taken => Held || spent || home.HasValue;

        internal Vector3 Position => lizard.transform.position;
        internal LizardPatrol Animal => lizard;

        /// <summary>Uma missão diz quando ele ainda foge de quem chega perto (spec 243).</summary>
        internal Func<bool> Shy;

        internal bool InReach(Vector3 player) => Takeable && (Position - player).sqrMagnitude <= Reach * Reach;

        /// <summary>Ele se deixa pegar agora, por quem chegar perto.</summary>
        internal bool Takeable
        {
            get
            {
                if (lizard == null || clock == null) return false;
                Vector3? garden = Place;
                if (!garden.HasValue || spent || !CanBeTaken(true, Held, clock.Hour)) return false;
                // Conduzido por uma missão, é ela quem diz se ele se deixa pegar, onde estiver.
                if (Shy != null) return !Shy();
                return (Position - garden.Value).sqrMagnitude <= GardenRadius * GardenRadius;
            }
        }

        /// <summary>Na primeira vez toca a cena; nas outras ele sobe direto.</summary>
        internal bool Take()
        {
            if (Held || !InReach(panels.Player.position)) return false;
            // A cena da primeira vez é na horta de Mauro; em outro lugar ele só sobe.
            if (home.HasValue || scenes.HasPlayed(Scene))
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
            Shy = null;
            lizard.Ride(panels.Player.GetComponentInChildren<Animator>());
            panels.Dialogue.RegisterLizard(accompanied);
        }

        private void Update()
        {
            if (lizard == null || clock == null || panels == null || panels.Player == null ||
                Time.unscaledTime < nextCheck || scenes.IsPlaying) return;
            nextCheck = Time.unscaledTime + CheckSeconds;
            if (!Place.HasValue || spent) return;
            if (Held && (clock.Hour >= CoastalDayNight.DayEnd || clock.Hour < CoastalDayNight.DayStart)) Escape();
            bool stay = StaysInGarden(true, Held, clock.Hour, Until);
            if (stay == staying) return;
            staying = stay;
            if (stay) lizard.StayNear(Place.Value, home.HasValue ? HomeRadius : Garden.LizardRadius, panels.Player);
            else if (!Held) lizard.Roam();
        }
    }
}
