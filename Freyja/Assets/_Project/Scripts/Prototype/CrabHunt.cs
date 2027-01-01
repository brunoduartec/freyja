using Freyja.Audio;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using Freyja.Prototype.Cinematics;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Missão dos caranguejos (spec 243): leva o menino à praia, cronometra a coleta e troca os cinco pelo chapéu.
    /// Criada pelo <see cref="CinematicDirector"/>, vive na cena: reiniciar zera tudo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CrabHunt : MonoBehaviour
    {
        public const string Music = "Caranguejos_Corrida";
        /// <summary>Único menino do elenco. As falas ficam em IslandDialogue.Crabs.</summary>
        public const string Boy = "Tomás Faria";
        public const string HatId = "straw-hat", HatName = "Chapéu de palha";
        private const float CheckSeconds = .25f;
        private const int WarningSeconds = 10;
        private const float ShoreRadius = 30f, WatchedRadius = 24f;

        private CinematicDirector scenes;
        private IslandInterfacePanels panels;
        private CoastalDayNight clock;
        private CaisSessionController session;
        private NpcWorldRuntimeDriver routines;
        private CrabColony colony;
        private GrutaDaMina mine;
        private NpcActivityController boy;
        private CrabChaser chaser;
        private GameObject hat;
        private CrabHuntSettings settings;
        private CrabChallenge challenge;
        private float nextCheck;
        private int calledDay = -1, startedDay, lastSecond;

        internal CrabHuntSettings Settings => settings;
        internal CrabChallenge.Stage Stage => challenge?.Current ?? CrabChallenge.Stage.Waiting;
        internal bool Running => Stage == CrabChallenge.Stage.Running;
        internal int Caught => challenge.Caught;
        internal int Goal => challenge.Goal;
        internal float Remaining => challenge.Remaining;
        internal int Misses => challenge.Misses;
        /// <summary>O gatilho já aconteceu: o menino usa o chapéu e passa os dias na praia.</summary>
        internal bool Called => challenge != null && scenes.HasPlayed(settings.After);
        /// <summary>Menu aberto ou jogo sem o controle: o tempo ativo não corre.</summary>
        internal bool Paused => session.IsModalOpen || !session.IsCaptured;
        internal bool IsBoy(string resident) => challenge != null && resident == Boy;
        /// <summary>Ele está na praia e ainda há dia pela frente.</summary>
        internal bool CanStart => Stage == CrabChallenge.Stage.Waiting && chaser != null && chaser.OnShore && !Watched && !scenes.Pursued &&
            clock.Hour < settings.LastHour && clock.Hour >= CoastalDayNight.DayStart;
        internal bool NearShore => colony != null && Flat(panels.Player.position - colony.Center) <= ShoreRadius;
        internal bool MineVisited { get; private set; }
        /// <summary>A dupla do continente ainda anda na areia: a corrida espera por ela.</summary>
        internal bool Watched => colony != null && scenes.PatrolWithin(colony.Center, WatchedRadius);
        /// <summary>Com Nilo na praia, a ronda vai para outro lado. Com o tempo correndo, ninguém o interrompe.</summary>
        internal QuietZone? Quiet => challenge == null || !Called || !Running && (Stage != CrabChallenge.Stage.Waiting || !NearShore) ? (QuietZone?)null
            : new QuietZone(colony.Center, ShoreRadius, Running);

        internal void Init(CinematicDirector director, IslandInterfacePanels owner, CoastalDayNight time, CaisSessionController controller)
        {
            settings = Resources.Load<CrabHuntSettings>("CrabHunt");
            if (settings == null || owner == null || owner.Dialogue == null || time == null)
            {
                enabled = false;
                return;
            }
            scenes = director;
            panels = owner;
            clock = time;
            session = controller;
            challenge = new CrabChallenge(settings.Goal, settings.Seconds);
            routines = FindFirstObjectByType<NpcWorldRuntimeDriver>();
            colony = FindFirstObjectByType<CrabColony>();
            mine = FindFirstObjectByType<GrutaDaMina>();
        }

        internal void Capture(SavedPage page)
        {
            page.Write("mina", MineVisited);
            if (challenge == null) return;
            page.Write("etapa", (int)Stage);
            page.Write("erros", Misses);
        }

        internal void Restore(SavedPage page)
        {
            MineVisited = page.Is("mina");
            challenge?.Resume((CrabChallenge.Stage)page.Count("etapa"), page.Count("erros"));
        }

        private void Update()
        {
            if (Running) Run();
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + CheckSeconds;
            if (mine != null && mine.Dentro && !MineVisited)
            {
                MineVisited = true;
                panels.Dialogue.CloseMineLead();
            }
            if (!Called || routines == null || !routines.IsReady) return;
            if (boy == null) Dress();
            CallToShore();
        }

        // As exceções de rotina valem só pelo dia: a cada manhã o sinal precisa voltar.
        private void CallToShore()
        {
            int day = Today;
            if (day == calledDay || boy == null || !boy.isActiveAndEnabled) return;
            calledDay = day;
            routines.RaiseForToday(settings.Flag);
        }

        private int Today => routines != null ? routines.CurrentGameTime?.AbsoluteDay ?? 1 : 1;

        private void Dress()
        {
            Animator model = panels.Dialogue.ResidentModel(Boy);
            boy = model != null ? model.GetComponentInParent<NpcActivityController>() : null;
            if (boy == null) return;
            chaser = boy.gameObject.AddComponent<CrabChaser>();
            chaser.Init(boy, colony, session, settings.Place);
            if (Stage != CrabChallenge.Stage.Done) hat = settings.PutHatOn(model.GetBoneTransform(HumanBodyBones.Head));
        }

        private void Run()
        {
            colony.Paused = Paused;
            if (Paused) return;
            // Um salto do relógio, como a virada do dia, não deixa a tentativa presa.
            if (Today != startedDay || clock.Hour < CoastalDayNight.DayStart || clock.Hour >= CoastalDayNight.DayEnd + 1f)
            {
                challenge.Miss();
                Lose();
                return;
            }
            if (challenge.Tick(Time.deltaTime))
            {
                Lose();
                return;
            }
            int second = Mathf.CeilToInt(Remaining);
            if (second != lastSecond && second <= WarningSeconds) FreyjaAudio.Play("Navegar", AudioBus.Effects, .7f, 0f);
            lastSecond = second;
        }

        /// <summary>Aceite: contador, cronômetro e música começam juntos.</summary>
        internal void Begin()
        {
            if (!CanStart || !challenge.Start()) return;
            startedDay = Today;
            lastSecond = Mathf.CeilToInt(Remaining);
            colony.Regroup();
        }

        private void Lose()
        {
            colony.Paused = false;
            colony.Regroup();
            FreyjaAudio.Play("Negar", AudioBus.Effects, .7f);
            panels.Dialogue.Announce("O tempo acabou. Os caranguejos escaparam.");
        }

        /// <summary>O caranguejo que o jogador pega se agir agora, ou nulo.</summary>
        internal ShoreCrab InReach => Running && !Paused ? colony.Nearest(panels.Player.position, settings.Reach) : null;

        /// <summary>Os da praia enquanto dá para pegar, ou nulo.</summary>
        internal System.Collections.Generic.IReadOnlyList<ShoreCrab> Loose => Running && !Paused ? colony.Crabs : null;

        internal bool TryCatch()
        {
            ShoreCrab crab = InReach;
            if (crab == null || !challenge.Catch()) return false;
            crab.Catch();
            FreyjaAudio.Play("Item_Bolsa", AudioBus.Effects, .7f);
            if (Running) FreyjaAudio.Play("Confirmar", AudioBus.Effects, .5f);
            else
            {
                FreyjaAudio.Play("Pista_Revelar", AudioBus.Effects, .7f, .04f, 0f, .15f);
                panels.Dialogue.CrabsGathered();
            }
            return true;
        }

        /// <summary>Troca os cinco pelo chapéu. Os caranguejos voltam para a praia.</summary>
        internal void Deliver()
        {
            if (!challenge.Deliver()) return;
            if (hat != null) Destroy(hat);
            hat = null;
            colony.Regroup();
            panels.Dialogue.ReceiveHat();
        }

        /// <summary>Nilo ainda não ganhou o chapéu na corrida.</summary>
        internal bool HatLoose => challenge != null && !Running && Stage != CrabChallenge.Stage.Done;

        /// <summary>Achado na areia, à noite: a troca já não faz falta.</summary>
        internal void FindHat()
        {
            if (!HatLoose) return;
            challenge.Resume(CrabChallenge.Stage.Done, Misses);
            if (hat != null) Destroy(hat);
            hat = null;
            panels.Dialogue.ReceiveHat(found: true);
        }

        private static readonly string[] Units = { "", "um", "dois", "três", "quatro", "cinco", "seis", "sete", "oito", "nove",
            "dez", "onze", "doze", "treze", "catorze", "quinze", "dezesseis", "dezessete", "dezoito", "dezenove" };
        private static readonly string[] Tens = { "", "", "vinte", "trinta", "quarenta", "cinquenta", "sessenta", "setenta", "oitenta", "noventa" };

        /// <summary>Número por extenso, para as falas acompanharem os ajustes.</summary>
        internal static string Spell(int number) => number < 1 || number > 99 ? number.ToString() :
            number < 20 ? Units[number] : Tens[number / 10] + (number % 10 == 0 ? "" : " e " + Units[number % 10]);

        private static float Flat(Vector3 offset) => new Vector2(offset.x, offset.z).magnitude;

        private void OnDisable()
        {
            if (colony != null) colony.Paused = false;
        }
    }
}
