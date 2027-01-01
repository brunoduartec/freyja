using System;
using System.Collections.Generic;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using Freyja.Prototype.Cinematics;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Conduz os três dias e o epílogo (spec 237): entrega do lagarto, pôr do sol, morte e virada. Criado pelo
    /// <see cref="CinematicDirector"/>, vive na cena: reiniciar zera tudo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CampaignDirector : MonoBehaviour
    {
        private const float CheckSeconds = .25f;
        private const string WrongDelivery = "M02_Escapou";
        private const string Secret = "M08_Segredo";
        private const string ScreamScene = "M02_Grito";
        private static readonly Vector3 Square = new Vector3(405.2f, 7f, -4f);
        private static readonly string[] Cures = { null, "M05_CuraDeLuana", "M07_CasacoDoBebe" };
        private static readonly string[] Mornings = { null, null, "M05_TrintaEUm", "M07_MalaNoCais", "M09_AlemDaCabecaDePedra" };
        // Onde o lagarto está em cada dia; no primeiro, quem o mostra é Caio (spec 232).
        private static readonly Vector3[] Gardens = { default, new Vector3(411.6f, 10.3f, 12.6f), new Vector3(420.2f, 5.55f, -11.8f) };
        private static readonly string[] Leads =
        {
            null, "O lagarto foi visto perto da cisterna. Alguém precisa dele hoje.",
            "O lagarto foi visto na parte úmida da horta das casas altas. Alguém precisa dele hoje."
        };

        private readonly HashSet<string> dead = new HashSet<string>();
        private readonly System.Random random = new System.Random();
        private CinematicDirector scenes;
        private IslandInterfacePanels panels;
        private CoastalDayNight clock;
        private DayTransitionSequence dawn;
        private Func<bool> pending;
        private bool sunSeen;
        // Quem morreu no último pôr do sol, e o que um dos amigos diz disso de manhã.
        private string lost, remark;
        // Sorteada e gravada antes da cena: fechar o jogo não troca quem morre (spec 245).
        private string victim;
        private float nextCheck;

        /// <summary>1 a 3; 4 é o amanhecer do epílogo.</summary>
        public int Day { get; private set; } = 1;
        public bool CuredToday => scenes.HasPlayed(Campaign.Cure(Day));
        internal readonly PoliceState Police = new();
        internal string CountOnLand => Prototype.Campaign.InWords(Police.Count(dead.Count));
        public bool IsDead(string resident) => dead.Contains(resident);

        /// <summary>Quantos amanhecem em terra com Nilo, enquanto Lara e Breno dormem a bordo.</summary>
        internal string Ashore => Prototype.Campaign.InWords(31 - dead.Count);

        /// <summary>Como Nuno cita, na contagem, quem morreu na véspera; vazio se ninguém morreu.</summary>
        internal string Missing => lost == null ? "" : "Sem " + Named(lost) + ". ";

        internal static string Named(string name) =>
            (name is "Raul Marçal" or "Mauro Neves" or "Osvaldo Seixas" ? "o " : "a ") + name.Split(' ')[0];

        internal void Init(CinematicDirector director, IslandInterfacePanels owner, CoastalDayNight time, DayTransitionSequence transition)
        {
            scenes = director;
            panels = owner;
            clock = time;
            dawn = transition;
            Campaign.Draw(random);
            scenes.MarkPlayed(Campaign.Today(Day));
            gameObject.AddComponent<PossessionSigns>().Init(scenes, this, panels, clock);
            var gutter = Resources.Load<WaterRun>("Calha_Canteiro");
            if (gutter == null) return;
            channel = Instantiate(gutter);
            channel.Init(scenes);
        }

        private WaterRun channel;

        /// <summary>Nenhum passo da campanha espera a vez, e a história ainda não acabou.</summary>
        internal bool Settled => pending == null && Day <= Campaign.LastDay;

        internal void Capture(SavedGame game)
        {
            game.Day = Day;
            // Na ordem das mortes, que a última página repete.
            game.Dead.AddRange(lostNames);
            game.Victim = victim ?? string.Empty;
            game.SunSeen = sunSeen;
            game.Suspect = Campaign.Possessed(1);
            game.Lost = lost ?? string.Empty;
            game.Remark = remark ?? string.Empty;
            Police.Capture(new SavedPage(game, "polícia"));
            var page = new SavedPage(game, "campanha");
            foreach (var (day, proved) in proofs)
            {
                page.Write("cura" + day, true);
                page.Write("prova" + day, proved);
                page.Write("chute" + day, guessed.Contains(day));
                page.Write("admitiu" + day, admitted.Contains(day));
                if (reasons.TryGetValue(day, out string why)) game.Reasons.Add(new SavedGame.Said { Who = day.ToString(), Text = why });
            }
        }

        internal void Restore(SavedGame game)
        {
            Day = game.Day;
            sunSeen = game.SunSeen;
            victim = Name(game.Victim);
            lost = Name(game.Lost);
            remark = Name(game.Remark);
            // Substitui o sorteio que a cena acabou de fazer.
            if (Array.IndexOf(Campaign.Suspects, game.Suspect) >= 0) Campaign.Cast(game.Suspect);
            Police.Restore(new SavedPage(game, "polícia"));
            var page = new SavedPage(game, "campanha");
            for (int day = 1; day <= Campaign.LastDay; day++)
            {
                if (page.Is("cura" + day)) proofs[day] = page.Is("prova" + day);
                if (page.Is("chute" + day)) guessed.Add(day);
                if (page.Is("admitiu" + day)) admitted.Add(day);
            }
            // Partida antiga não guarda os motivos.
            if (game.Reasons != null)
                foreach (SavedGame.Said reason in game.Reasons)
                    if (int.TryParse(reason.Who, out int day)) reasons[day] = reason.Text;
            foreach (string resident in game.Dead)
            {
                if (dead.Add(resident)) lostNames.Add(resident);
                Remove(resident);
            }
            if (channel != null) channel.SkipDraining();
        }

        // O JSON não guarda nulo: vazio é ninguém.
        private static string Name(string saved) => string.IsNullOrEmpty(saved) ? null : saved;

        private bool SunUp => clock.Hour >= CoastalDayNight.DayStart && clock.Hour < CoastalDayNight.DayEnd;

        /// <summary>Pergunta se o jogador quer entregar o lagarto e resolve a escolha.</summary>
        internal void Offer(string resident)
        {
            Animator model = panels.Dialogue.ResidentModel(resident);
            if (model == null) return;
            var sources = panels.Dialogue.NotebookPieceSources();
            IReadOnlyList<string> pieces = panels.Dialogue.NotebookPieces();
            // Quem já foi acusado no caderno chega aqui com as duas peças; para os outros, a lista inteira.
            IReadOnlyList<int> accused = panels.Dialogue.AccusationAgainst(resident);
            if (accused != null)
            {
                panels.RequestDelivery(resident, new[] { pieces[accused[0]], pieces[accused[1]] },
                    _ => Deliver(resident, Pointed(sources, accused)), model.transform, decided: true,
                    unconvincing: _ => Unconvincing(resident, Pointed(sources, accused)));
                return;
            }
            panels.RequestDelivery(resident, pieces, marked => Deliver(resident, Pointed(sources, marked)), model.transform,
                unconvincing: marked => Unconvincing(resident, Pointed(sources, marked)));
        }

        private bool Unconvincing(string resident, List<(string Source, string Id)> pointed) =>
            panels.Dialogue.FlawOf(resident, pointed.ConvertAll(piece => piece.Id)) != Accusations.Flaw.None;

        // O preço do chute (spec 254): dias em que ninguém entendeu como Nilo sabia, e dias em que ele contou a verdade.
        private readonly HashSet<int> guessed = new(), admitted = new();
        private readonly Dictionary<int, string> reasons = new();
        private const string GuessLead = "palpite_";

        /// <summary>Esta pessoa voltou a si num chute e ainda não ouviu a verdade.</summary>
        internal bool Owes(string resident) => Owing(name => name == resident) != null;

        /// <summary>Quem a casa quer que Nilo procure antes de se sentar à mesa; nulo, ninguém.</summary>
        internal string Grudge(string house) => Owing(name => Campaign.HouseOf(name) == house);

        private string Owing(Predicate<string> match)
        {
            foreach (int day in guessed)
                if (!admitted.Contains(day) && match(Campaign.Possessed(day))) return Campaign.Possessed(day);
            return null;
        }

        /// <summary>Nilo conta que foi palpite e escuta o resto. Custa o mesmo que errar.</summary>
        internal void Admit(string resident)
        {
            foreach (int day in guessed)
                if (Campaign.Possessed(day) == resident && admitted.Add(day)) panels.Dialogue.CloseLead(GuessLead + day);
            clock.SetHour(Campaign.AfterWrongDelivery(clock.Hour, CoastalDayNight.DayEnd));
            panels.Dialogue.Tell($"Ouvi {resident.Split(' ')[0]} por mais de uma hora. A casa {Campaign.HouseOf(resident)} volta a falar comigo.");
        }

        /// <summary>Artur se cura no cais, com Caio (spec 230). Os outros, onde estiverem.</summary>
        internal static string CureOf(int day) => day > 1 ? Cures[day - 1] : Campaign.Possessed(1) switch
        {
            "Rosa Marçal" => "M02_CuraDeRosa",
            "Nuno Pires" => "M02_CuraDeNuno",
            "Rita Nogueira" => "M02_CuraDeRita",
            _ => "M02_Cura"
        };

        private static List<(string Source, string Id)> Pointed(IReadOnlyList<(string Source, string Id)> sources,
            IReadOnlyList<int> marked)
        {
            var pointed = new List<(string Source, string Id)>();
            if (marked == null) return pointed;
            foreach (int i in marked)
                if (i >= 0 && i < sources.Count) pointed.Add(sources[i]);
            return pointed;
        }

        /// <summary>Se a cura de hoje foi sustentada pelas peças; o fim do dia diz se foi prova ou palpite.</summary>
        public bool ProvedToday => proofs.TryGetValue(Day, out bool proved) && proved;

        private readonly Dictionary<int, bool> proofs = new();
        // Na ordem das mortes, para a última página.
        private readonly List<string> lostNames = new();
        private string Reckoning => Campaign.Reckoning(proofs, lostNames, reasons, admitted, day => scenes.HasPlayed(Campaign.Scream(day)));

        internal bool Deliver(string resident, IEnumerable<(string Source, string Id)> pointed = null)
        {
            if (!scenes.Lizard.Held || !SunUp) return false;
            if (Campaign.Cures(Day, resident, CuredToday))
            {
                int day = Day;
                var shown = pointed != null ? new List<(string Source, string Id)>(pointed) : new List<(string Source, string Id)>();
                bool proved = Campaign.Sustained(resident, shown), baseless = !proved && Unconvincing(resident, shown);
                string scene = CureOf(day);
                void Settle()
                {
                    proofs[day] = proved;
                    if (proved) reasons[day] = Campaign.Reason(resident, shown);
                    panels.Dialogue.RegisterDelivery(day, resident, true, proved);
                    scenes.MarkPlayed(Campaign.Cure(day));
                    scenes.Lizard.Spend();
                    panels.Dialogue.CloseCampaignLeads();
                    if (!baseless) return;
                    guessed.Add(day);
                    panels.Dialogue.AddLead(GuessLead + day,
                        $"Contar a {resident.Split(' ')[0]} que foi palpite. A casa {Campaign.HouseOf(resident)} quer saber como eu sabia.");
                }
                if (day > 1 || scene == "M02_Cura") return scenes.Perform(scene, Settle);
                SceneStage spot = SceneStage.Find(scene, Place(resident), resident);
                // Sem espaço para a câmera, a cura vale do mesmo jeito.
                if (spot == null || !scenes.Perform(scene, Settle, spot))
                {
                    Settle();
                    panels.Dialogue.RegisterScene(Resources.Load<CinematicScript>("Cinematics/" + scene).Notes);
                }
                return true;
            }
            var stage = SceneStage.Find(WrongDelivery, Place(resident), resident);
            // Sem espaço para a câmera, ele foge do mesmo jeito.
            if (stage == null || !scenes.Perform(WrongDelivery, scenes.Lizard.Escape, stage)) scenes.Lizard.Escape();
            // Errar custa tempo (spec 245): se passar das 18h, o pôr do sol chega no próximo Update.
            clock.SetHour(Campaign.AfterWrongDelivery(clock.Hour, CoastalDayNight.DayEnd));
            panels.Dialogue.RegisterDelivery(Day, resident, false, false);
            return true;
        }

        private Vector3 Place(string resident)
        {
            Animator model = panels.Dialogue.ResidentModel(resident);
            return (model != null ? model.transform : panels.Player).position;
        }

        private void Update()
        {
            if (clock == null || panels == null || panels.Dialogue == null || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + CheckSeconds;
            if (pending != null)
            {
                if (pending()) pending = null;
                return;
            }
            if (Day > Campaign.LastDay || scenes.IsPlaying || scenes.AtNight) return;
            // Escondida da dupla no cais, Lara espera para falar de quem ficou.
            if (remark != null && SunUp && scenes.Free && !panels.Dialogue.HasLead(CinematicDirector.PierLead))
            {
                scenes.Voice.Say("Lara", remark);
                remark = null;
            }
            if (SunUp)
            {
                // Só anoitece para quem jogou de dia: a abertura e o título mostram outras horas.
                if (scenes.Free) sunSeen = true;
                return;
            }
            if (!sunSeen) return;
            panels.Dialogue.StopUse();
            // A travessia da mina leva Nilo no escuro: a cena e a gravação esperam ele chegar.
            if (!scenes.Free || PassagemMina.Crossing) return;
            Sunset();
        }

        // Tenta já e repete até a cena caber: conversa ou painel aberto só adia.
        private void Next(Func<bool> step)
        {
            if (!step()) pending = step;
        }

        private void Sunset()
        {
            if (Day == 1) scenes.Missions?.Get<Missions.LureMission>()?.FinishHunt();
            if (scenes.Lizard.Held) scenes.Lizard.Escape();
            panels.Dialogue.CloseLead("PatrulhaNoCais");
            scenes.StopPatrol();
            Action after = Day == 1 ? NightAtPier : Day < Campaign.LastDay ? Night : Feast;
            lost = null;
            // O fim do dia diz se a cura foi prova ou palpite (spec 245); Lara fala de manhã, até 85 caracteres.
            if (CuredToday) remark = ProvedToday ? "Você juntou as peças antes de entregar. Deu certo por mérito."
                : "Acertou no chute. Da próxima vez, quero ver as peças antes.";
            victim = CuredToday ? null : victim ?? Campaign.DrawVictim(Day, dead, random, panels.Dialogue.HasMet);
            // Ainda com sunSeen ligado: quem continuar daqui volta a este pôr do sol.
            scenes.FinishLive();
            scenes.Saves.Save();
            sunSeen = false;
            if (victim != null)
            {
                string fallen = victim;
                SceneStage door = SceneStage.AtHome(fallen);
                Scream(() => Next(() => scenes.Perform("M02_PorDoSolMorte", () => Bury(fallen), door, after)));
            }
            // Artur e Caio na rede: só cabe quando é Artur quem voltou.
            else if (Day == 1 && Campaign.Possessed(1) == "Artur Marçal") Next(() => scenes.Perform("M02_PorDoSolCura", null, null, after));
            else after();
        }

        /// <summary>O ponto sem volta: quem ninguém curou treme e grita antes de matar.</summary>
        private void Scream(Action next)
        {
            int day = Day;
            string resident = Campaign.Possessed(day);
            void Heard()
            {
                scenes.MarkPlayed(Campaign.Scream(day));
                panels.Dialogue.RegisterScene(new CinematicScript.Record
                {
                    Id = Campaign.Scream(day), Source = resident, Location = "Vila",
                    Text = $"{resident} parou ao pôr do sol, tremeu e gritou com duas vozes. Já não dava tempo."
                });
            }
            // No largo há chão e vista; sem espaço ali, onde a pessoa estiver.
            SceneStage stage = panels.Dialogue.ResidentModel(resident) == null ? null
                : SceneStage.Find(ScreamScene, Square, resident) ?? SceneStage.Find(ScreamScene, Place(resident), resident);
            if (stage != null)
            {
                Next(() => scenes.Perform(ScreamScene, Heard, stage, next));
                return;
            }
            // Sem lugar para a câmera, o grito se ouve do mesmo jeito.
            Freyja.Audio.FreyjaAudio.Play("Grito", Freyja.Audio.AudioBus.Effects, .8f);
            Heard();
            next();
        }

        private void Bury(string fallen)
        {
            victim = null;
            if (dead.Add(fallen)) lostNames.Add(fallen);
            lost = fallen;
            scenes.MarkPlayed("morte_" + Day);
            if (Remove(fallen)) panels.Dialogue.RegisterDeath(fallen, Day);
        }

        private bool Remove(string resident)
        {
            Animator model = panels.Dialogue.ResidentModel(resident);
            if (model == null) return false;
            var routine = model.GetComponentInParent<NpcActivityController>();
            GameObject body = routine != null ? routine.gameObject : model.gameObject;
            if (routine != null)
            {
                routine.CancelExternal("campaign");
                var calendar = FindFirstObjectByType<NpcWorldRuntimeDriver>();
                if (calendar != null) calendar.Unregister(routine);
            }
            body.SetActive(false);
            return true;
        }

        private void NightAtPier() =>
            Next(() => scenes.Perform("M02_NoiteNoBote", Police.Sleep, null, Night));

        /// <summary>Nilo ganha a noite para andar sozinho (spec 258); a virada espera ele se deitar.</summary>
        private void Night()
        {
            if (scenes.Nights is { } night) Next(night.Begin);
            else Turn();
        }

        internal void EndNight() => Turn();

        private void Landing() =>
            Next(() => scenes.Perform("M05_Desembarque", null, null, () =>
            {
                Police.Reunite();
                Police.Land();
                scenes.StartPatrol(true);
            }));

        private void Turn() => Next(() => dawn.Play(null, Day + 1 <= Campaign.LastDay, BeginDay, true));

        /// <summary>Atalho do F3: amanhece no epílogo, com a festa já feita.</summary>
        internal void RehearseEpilogue()
        {
            if (Day > Campaign.LastDay) return;
            scenes.Unmark(Campaign.Today(Day));
            Day = Campaign.LastDay;
            Turn();
        }

        private void BeginDay()
        {
            scenes.Unmark(Campaign.Today(Day));
            Day++;
            panels.Dialogue.CloseLead(IslandDialogue.LossLead);
            scenes.MarkPlayed(Campaign.Today(Day));
            if (Day <= Campaign.LastDay)
            {
                scenes.Lizard.Renew(Gardens[Day - 1]);
                // Antes do passo do dia, que continua sendo o mais recente.
                if (IslandDialogue.VisitAfter(lost) is { } visit)
                {
                    panels.Dialogue.AddLead(IslandDialogue.LossLead, visit.Lead);
                    remark = $"Alguém foi ver como tá {visit.Mourner}?";
                }
                panels.Dialogue.OpenCampaignLead(Leads[Day - 1]);
            }
            else
            {
                panels.Dialogue.CloseCampaignLeads();
                foreach (int day in guessed) panels.Dialogue.CloseLead(GuessLead + day);
            }
            string morning = Mornings[Day];
            Action after = Day switch
            {
                2 => Landing,
                3 => () => scenes.StartPatrol(false),
                _ => End
            };
            if (Resources.Load<CinematicScript>("Cinematics/" + morning) == null)
            {
                after?.Invoke();
                return;
            }
            // No último amanhecer, a travessia é de Nilo; a cena de Vítor e Ivo vem depois dela.
            if (Day > Campaign.LastDay) Farewell(() => scenes.Missions.Get<Missions.CrossingMission>().Open(() => Next(() => scenes.Perform(morning, null, null, after))));
            else Next(() => scenes.Perform(morning, null, null, after));
        }

        /// <summary>A dupla sai para a costa oposta antes da travessia. Vista ou pulada, os dois deixam a conta uma vez só.</summary>
        private void Farewell(Action cross)
        {
            scenes.StopPatrol();
            if (!Police.Present)
            {
                cross();
                return;
            }
            Next(() => scenes.Perform("M09_PartidaPolicial", () =>
            {
                Police.Leave();
                cross();
            }));
        }

        // A festa só junta a vila se Nilo souber por que a mesa importa (M08).
        private void Feast()
        {
            string missing = !scenes.HasPlayed(Secret) ? "" : scenes.Missions.Get<Missions.FeastMission>().Missing;
            if (missing == null)
                Next(() => scenes.Perform("M08_Mesa", panels.Dialogue.CloseFeastLead, null, Turn));
            else
                Next(() => Conclude("Fim do terceiro dia", (missing.Length == 0 ? "A mesa ficou vazia. A maldição continua."
                    : $"Faltou gente à mesa: {missing}. A maldição continua.") + "\n\n" + Reckoning, panels.Restart));
        }

        // Só apaga a partida com o desfecho na tela: fechar o jogo antes disso ainda permite revê-lo.
        private bool Conclude(string heading, string result, Action advance)
        {
            if (!panels.PresentDayEnd(heading, result, advance)) return false;
            scenes.Saves.Finish();
            return true;
        }

        private void End() => Next(() => Conclude("O livro do que se reparte",
            "Quarto amanhecer. Trinta em terra seria só um número.\n\n" + Reckoning, () => { }));
    }
}
