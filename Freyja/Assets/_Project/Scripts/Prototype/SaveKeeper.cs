using System.Collections;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using Freyja.Prototype.Cinematics;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.Prototype
{
    /// <summary>
    /// Guarda e devolve a partida (spec 245). Salva quando algo muda, a cada dois minutos e ao pausar, sempre com o
    /// jogador livre. Continuar recarrega a cena e aplica o estado antes do primeiro passo das rotinas.
    /// Criado pelo <see cref="CinematicDirector"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SaveKeeper : MonoBehaviour
    {
        private const float CheckSeconds = .25f, IntervalSeconds = 120f;
        // Escuro da volta: o bastante para cada morador chegar ao lugar da hora.
        private const float DarkLeast = .8f, DarkMost = 2.5f, RevealSeconds = .6f;
        private const int DarkFrames = 12, FloorFrames = 4;
        private static readonly Color Night = new Color(.003f, .005f, .008f, 1f);

        private static SavedGame resuming;

        private CinematicDirector scenes;
        private IslandInterfacePanels panels;
        private CoastalDayNight clock;
        private CaisSessionController session;
        private NpcWorldRuntimeDriver calendar;
        private IslandInventory inventory;
        private CaisPlayerController player;
        private Vector3 ground;
        private bool grounded, recording;
        private (int, int, int, int, int, bool) mark;
        private float nextCheck, savedAt, shade;

        private const float NoticeSeconds = 1.8f;
        private float noticeUntil;
        private bool refused;

        /// <summary>Aviso do canto da tela logo depois de gravar, ou nulo.</summary>
        internal string Notice => Time.unscaledTime >= noticeUntil ? null : refused ? "A partida não foi salva" : "Partida salva";

        /// <summary>A história acabou e a partida foi apagada.</summary>
        internal bool Finished { get; private set; }

        /// <summary>Momento da última gravação desta sessão (“Dia 1 · 14:20”), ou nulo.</summary>
        internal string LastSaved { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ForgetResume() => resuming = null;

        internal void Init(CinematicDirector director, IslandInterfacePanels owner, CoastalDayNight time, CaisSessionController current)
        {
            scenes = director;
            panels = owner;
            clock = time;
            session = current;
            calendar = FindFirstObjectByType<NpcWorldRuntimeDriver>();
            inventory = FindFirstObjectByType<IslandInventory>();
            if (panels != null && panels.Player != null) panels.Player.TryGetComponent(out player);
        }

        /// <summary>
        /// Uma partida começou pelo menu. Sem isto nada é gravado: testes e demonstrações abrem a ilha sem tocar no arquivo.
        /// </summary>
        internal void Begin()
        {
            recording = true;
            savedAt = Time.unscaledTime;
        }

        /// <summary>
        /// A história chegou ao fim, bem ou mal: não há mais o que continuar (cânone v0.7). Fora de uma partida começada
        /// pelo menu, o arquivo é de outra pessoa e fica como está.
        /// </summary>
        internal void Finish()
        {
            if (!recording) return;
            recording = false;
            Finished = true;
            LastSaved = null;
            SaveFile.Erase();
        }

        /// <summary>Recarrega a ilha na partida guardada.</summary>
        internal void Continue(SavedGame game)
        {
            resuming = game;
            SceneManager.LoadScene(gameObject.scene.buildIndex);
        }

        private void Update()
        {
            if (player == null || clock == null) return;
            if (player.Body != null && player.Body.isGrounded)
            {
                ground = player.transform.position;
                grounded = true;
            }
            if (!recording || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + CheckSeconds;
            if (Mark != mark || Time.unscaledTime - savedAt >= IntervalSeconds) Save();
        }

        private (int, int, int, int, int, bool) Mark => (panels.Dialogue.SaveMark, scenes.PlayedCount, scenes.Campaign.Day,
            inventory != null ? inventory.CollectedCount : 0, inventory != null ? inventory.ItemTypeCount : 0, scenes.Lizard.Held);

        // Conversa, cena, virada, travessia da mina, desafio com tempo, perseguição ou passo pendente da campanha adiam a gravação.
        private bool Stable => recording && grounded && scenes.Quiet && !scenes.Pursued && scenes.Campaign.Settled && !PassagemMina.Crossing;

        /// <returns>Falso se não é hora ou se o disco recusou.</returns>
        internal bool Save()
        {
            if (panels == null || panels.Dialogue == null || player == null || !Stable) return false;
            SavedGame game = Capture();
            mark = Mark;
            savedAt = Time.unscaledTime;
            refused = !SaveFile.Write(game);
            noticeUntil = Time.unscaledTime + NoticeSeconds;
            if (refused) return false;
            LastSaved = game.Label;
            return true;
        }

        internal SavedGame Capture()
        {
            var game = new SavedGame
            {
                Hour = clock.Hour,
                Position = ground,
                Yaw = player.transform.eulerAngles.y,
                LaraGuided = scenes.Guide.Guided
            };
            if (calendar != null) calendar.Capture(out game.CalendarDay, game.DayFlags);
            scenes.Capture(game);
            scenes.Events.Capture(game);
            scenes.Campaign.Capture(game);
            scenes.Lizard.Capture(game);
            scenes.Party.Capture(game);
            scenes.Voice.Capture(game);
            panels.Dialogue.Capture(game);
            if (inventory != null) inventory.Capture(game);
            scenes.Rain.Capture(new SavedPage(game, "chuva"));
            scenes.Lunch.Capture(new SavedPage(game, "marmita"));
            scenes.Crabs.Capture(new SavedPage(game, "caranguejos"));
            scenes.Missions.Capture(game);
            return game;
        }

        /// <summary>
        /// Aplica a partida escolhida em Continuar. Chamado no primeiro quadro da cena: tudo já começou e nenhuma rotina
        /// andou ainda.
        /// </summary>
        internal bool TryResume()
        {
            SavedGame game = resuming;
            resuming = null;
            if (game == null || player == null || panels.Dialogue == null || clock == null) return false;
            session.SetModalOpen(true);
            shade = 1f;

            clock.SetHour(game.Hour);
            if (calendar != null) calendar.Restore(game.CalendarDay, game.DayFlags);
            scenes.Lunch.Restore(new SavedPage(game, "marmita"), game.Played.Contains(LunchErrand.Scene));
            scenes.Restore(game);
            scenes.Events.Restore(game);
            scenes.Campaign.Restore(game);
            if (inventory != null) inventory.Restore(game);
            panels.Dialogue.Restore(game);
            scenes.Voice.Restore(game);
            scenes.Guide.Guided = game.LaraGuided;
            scenes.Rain.Restore(new SavedPage(game, "chuva"));
            scenes.Crabs.Restore(new SavedPage(game, "caranguejos"));

            player.ResetTo(game.Position, Quaternion.Euler(0f, game.Yaw, 0f));
            Physics.SyncTransforms();
            session.CameraRig.ResetView(game.Yaw);
            ground = game.Position;
            grounded = true;
            scenes.Missions.Restore(game);
            // Depois de Nilo, que o leva no ombro.
            scenes.Lizard.Restore(game);
            scenes.Party.Restore(game);
            scenes.ResumePatrol();

            LastSaved = game.Label;
            mark = Mark;
            Begin();
            StartCoroutine(Reveal(game));
            return true;
        }

        private IEnumerator Reveal(SavedGame game)
        {
            IslandWaypointWalker.ArrivesAtOnce = true;
            float dark = 0f;
            for (int frame = 0; frame < DarkFrames || dark < DarkLeast || dark < DarkMost && !scenes.Party.Gathered; frame++)
            {
                yield return null;
                // O piso da gruta só é ligado depois que ela vê Nilo dentro: até lá ele cairia.
                if (frame < FloorFrames) player.ResetTo(game.Position, Quaternion.Euler(0f, game.Yaw, 0f));
                // O primeiro quadro carrega a cena e não pode gastar o prazo sozinho.
                dark += Mathf.Min(Time.unscaledDeltaTime, .1f);
            }
            IslandWaypointWalker.ArrivesAtOnce = false;
            scenes.Party.EndGathering();
            session.SetModalOpen(false);
            for (; shade > 0f; shade -= Time.unscaledDeltaTime / RevealSeconds) yield return null;
            shade = 0f;
        }

        private void OnDisable() => IslandWaypointWalker.ArrivesAtOnce = false;

        private void OnGUI()
        {
            if (shade <= 0f || Event.current.type != EventType.Repaint) return;
            GUI.depth = -120;
            IslandUiArt.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(Night.r, Night.g, Night.b, Mathf.Clamp01(shade)));
        }
    }
}
