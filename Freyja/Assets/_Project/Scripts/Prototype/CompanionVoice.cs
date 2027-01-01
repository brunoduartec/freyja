using System.Collections.Generic;
using Freyja.Environment;
using Freyja.Prototype.Cinematics;
using Freyja.Prototype.Missions;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Quando Lara e Breno falam (spec 244): a pedido do jogador, depois de um tempo sem avanço ou quando ele deixa uma
    /// pista para trás. A fala sai na legenda das cenas ao vivo e não para o jogo. Criado pelo
    /// <see cref="CinematicDirector"/>, vive na cena: reiniciar zera tudo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CompanionVoice : MonoBehaviour
    {
        private const float CheckSeconds = .25f;
        internal const float EarshotDistance = 15f;
        /// <summary>Intervalo mínimo entre duas falas que ninguém pediu.</summary>
        internal const float SpacingSeconds = 60f;
        /// <summary>Depois de uma conversa, o tempo de Lara ligar o que acabou de ouvir.</summary>
        private const float LinkSeconds = 8f;
        private const float FirstSeconds = 40f, DirectionSeconds = 120f, IdeaSeconds = 45f;
        // Chamar para ver uma pista: o tempo que Nilo tem para reparar sozinho, e o descanso depois de outra fala.
        private const float NoticeSeconds = 6f, FetchRest = 20f, FetchDistance = 14f;
        // Uma pista passa a contar de perto e fica para trás quando Nilo se afasta.
        private const float PassingDistance = 4f, LeavingDistance = 7f, SameFloor = 2.5f;
        // Duas linhas na legenda maior ainda cabem acima do aviso do caderno e da ação do E.
        private const float Lift = .155f;
        private const string Memory = "Nilo lembra";

        private readonly HashSet<string> approached = new HashSet<string>(), commented = new HashSet<string>();
        private CinematicDirector scenes;
        private IslandInterfacePanels panels;
        private CoastalDayNight clock;
        private CompanionHints.Hint hint;
        private LureMission garden;
        private CompanionHints.Hint gardenSpeech;
        private Vector3Int progress;
        // Falas espontâneas já feitas neste passo desde o último avanço: as observações e, por fim, a direção.
        private int turn;
        private readonly HashSet<(string Step, string Text)> volunteered = new();
        // Ligações que Lara já comentou sem ninguém pedir.
        private readonly HashSet<string> linked = new();
        private readonly Dictionary<string, float> unnoticed = new();
        private bool heard, directed;
        private float idle, lastUnasked = float.NegativeInfinity, nextCheck, lastCheck;
        private string lastText, lastKey;
        private string speaker, speech;
        private float saidAt, seconds;

        /// <summary>O jogador já pediu uma dica.</summary>
        internal bool Asked { get; private set; }

        /// <summary>Há dica e alguém por perto para falar.</summary>
        internal bool Available => scenes != null && scenes.AtNight || hint != null && !hint.Quiet &&
            (Near(CompanionHints.Lara) != null || Near(CompanionHints.Breno) != null);

        /// <summary>Faz este tempo que ninguém fala sem ser chamado, e a legenda está livre.</summary>
        internal bool Rested(float seconds) => Spoken == null && Exploring && Time.unscaledTime - lastUnasked >= seconds;

        private CompanionTasks Tasks => panels.Dialogue.Missions?.Get<CompanionTasks>();
        // A pista para a qual um dos dois chamou, até Nilo ler ou o amigo desistir.
        private string called;

        private bool Read(string clue) => clue == CompanionHints.Notice ? panels.Dialogue.NoticeRead : panels.Dialogue.HasEntry(clue);

        private void Answered()
        {
            if (called == null || !Read(called) && scenes.Party.OnErrand) return;
            Tasks?.Called(Read(called));
            called = null;
        }

        /// <summary>A fala na tela, ou nulo.</summary>
        internal string Spoken => speech != null && Time.unscaledTime - saidAt <= seconds ? speaker + ": " + speech : null;

        internal void Init(CinematicDirector director, IslandInterfacePanels owner, CoastalDayNight time)
        {
            scenes = director;
            panels = owner;
            clock = time;
        }

        internal void Capture(SavedGame game)
        {
            game.HintAsked = Asked;
            game.Commented.AddRange(commented);
        }

        internal void Restore(SavedGame game)
        {
            Asked = game.HintAsked;
            commented.UnionWith(game.Commented);
        }

        private bool Exploring => panels.Dialogue.Exploring && !scenes.Staged && !scenes.LiveInEarshot;

        private void Update()
        {
            if (panels == null || panels.Dialogue == null || panels.Player == null || clock == null) return;
            if (!Exploring)
            {
                // Conversa, leitura, cena e menu calam os dois, e o tempo ali não conta como estar perdido.
                speech = null;
                lastCheck = Time.unscaledTime;
                return;
            }
            if (IslandInput.Hint && !IslandInput.Used)
            {
                Refresh();
                Ask();
            }
            if (Time.unscaledTime < nextCheck) return;
            float elapsed = Mathf.Min(Time.unscaledTime - lastCheck, 2f * CheckSeconds);
            lastCheck = Time.unscaledTime;
            nextCheck = Time.unscaledTime + CheckSeconds;
            Refresh();
            if (hint == null) return;
            WatchClues();
            Answered();
            if (!panels.Dialogue.ReadyForCinematic) return;
            idle += elapsed;
            if (!FetchClue(elapsed)) Volunteer();
        }

        private void Refresh()
        {
            IslandDialogue dialogue = panels.Dialogue;
            CompanionHints.Hint next = dialogue.FirstMissionStarted ? CompanionHints.For(dialogue.Hints(clock.Hour)) : null;
            Vector3Int now = dialogue.Progress;
            bool changed = next?.Key != hint?.Key;
            hint = next;
            if (!changed && now == progress) return;
            progress = now;
            idle = 0f;
            turn = 0;
            heard &= !changed;
            directed &= !changed;
        }

        // A pedido

        private void Ask()
        {
            // De noite os dois dormem a bordo: Nilo segue o que anotou.
            if (scenes.AtNight)
            {
                Show("Próximo passo", scenes.Nights.Step);
                return;
            }
            if (hint == null) return;
            Asked = true;
            // Quem já sabe aonde ir e pergunta de novo ouve o que mais a dupla deduziu.
            if (directed && !hint.Quiet && Think()) return;
            bool direct = heard || hint.DirectionFirst;
            CompanionHints.Line line = direct ? hint.Direction : Remark(0);
            if (Near(line.Speaker) == null)
            {
                // Se só um amigo está junto, ele pode dar a própria observação.
                // A direção continua acessível como anotação, sem trocar o dono da fala.
                foreach (var remark in hint.Remarks)
                    if (!direct && Near(remark.Speaker) != null)
                    {
                        Tell(remark);
                        idle = 0f;
                        return;
                    }
                if (hint.DirectionFirst || Near(CompanionHints.Lara) != null || Near(CompanionHints.Breno) != null)
                {
                    idle = 0f;
                    directed = true;
                    Show("Próximo passo", hint.Direction.Text, hint);
                    return;
                }
                Recall();
                return;
            }
            // Quem já ouviu aonde ir não precisa que insistam.
            if (!hint.DirectionFirst) turn = heard ? hint.Remarks.Length + 1 : Mathf.Max(turn, 1);
            idle = 0f;
            directed |= direct;
            Tell(line);
        }

        /// <summary>A próxima dedução ainda não dita neste passo. Ditas todas, a vez volta à direção.</summary>
        private bool Think()
        {
            CompanionHints.Line[] ideas = panels.Dialogue.Ideas(clock.Hour);
            foreach (CompanionHints.Line idea in ideas)
            {
                if (volunteered.Contains((hint.Key, idea.Text)) || Near(idea.Speaker) == null) continue;
                Suggest(idea);
                return true;
            }
            foreach (CompanionHints.Line idea in ideas) volunteered.Remove((hint.Key, idea.Text));
            return false;
        }

        private void Suggest(CompanionHints.Line idea)
        {
            idle = 0f;
            volunteered.Add((hint.Key, idea.Text));
            panels.Dialogue.NameCited(idea.Text);
            var person = panels.Dialogue.Witness(idea);
            Show(idea.Speaker, idea.Text, null, person?.Where);
            panels.Dialogue.Mark(idea);
            // Breno não só diz quem falta ouvir: vai na frente até a pessoa.
            if (person is { } witness)
                scenes.Party.Guide(idea.Speaker, witness.Where, () =>
                {
                    CompanionHints.Line led = CompanionIdeas.Led(witness.Name);
                    Say(led.Speaker, led.Text);
                });
        }

        // Nilo está perto de uma pista e não repara nela: um dos dois vai até lá e chama. Uma vez por pista.
        private bool FetchClue(float elapsed)
        {
            if (hint.Quiet || scenes.Party == null || scenes.Party.OnErrand || Time.unscaledTime - lastUnasked < CompanionMind.Rest(FetchRest, Tasks != null ? Tasks.Ignored : 0) || Spoken != null ||
                scenes.PatrolWithin(panels.Player.position, 24f)) return false;
            if (!panels.Dialogue.NoticeRead && panels.NoticeAnchor is { } notice && notice != null &&
                Fetch(CompanionHints.Notice, notice, () => !panels.Dialogue.NoticeRead, elapsed)) return true;
            foreach (ReadableClue clue in ReadableClue.Active)
                if (panels.Dialogue.Shareable(clue.Id) && !panels.Dialogue.HasEntry(clue.Id) &&
                    Fetch(clue.Id, clue.transform, () => clue != null && clue.isActiveAndEnabled && !panels.Dialogue.HasEntry(clue.Id), elapsed)) return true;
            return false;
        }

        private bool Fetch(string clue, Transform place, System.Func<bool> unread, float elapsed)
        {
            if (commented.Contains(clue)) return false;
            Vector3 offset = panels.Player.position - place.position;
            // Atrás de uma parede, nem eles teriam visto.
            if (CompanionTrail.Flat(offset).magnitude > FetchDistance || Mathf.Abs(offset.y) > SameFloor ||
                BuildingReveal.At(place.position) != BuildingReveal.At(panels.Player.position)) return false;
            unnoticed.TryGetValue(clue, out float seen);
            unnoticed[clue] = seen += elapsed;
            if (seen < NoticeSeconds) return false;
            CompanionHints.Line line = CompanionHints.Fetched(clue);
            if (Near(line.Speaker) == null || !scenes.Party.Fetch(line.Speaker, () => place != null && unread() ? place.position : (Vector3?)null))
            {
                // Sem caminho agora: tenta de novo daqui a pouco, e não a cada checagem.
                unnoticed[clue] = 0f;
                return false;
            }
            commented.Add(clue);
            called = clue;
            Say(line.Speaker, line.Text, () => place != null ? place.position : (Vector3?)null);
            return true;
        }

        // Longe dos dois, Nilo só tem o que já ouviu.
        private void Recall()
        {
            if (lastText != null && lastKey == hint.Key) Show(Memory, lastText, hint);
            else if (panels.Dialogue.PierObjective != null) panels.RemindObjective();
            else panels.Dialogue.Announce("Lara e Breno estão longe.");
        }

        // Sem pedido

        private void Volunteer()
        {
            int remarks = hint.Remarks.Length;
            if (hint.Quiet || Time.unscaledTime - lastUnasked < SpacingSeconds) return;
            if (idle >= LinkSeconds && panels.Dialogue.FreshLink is { } link && Near(link.Speaker) != null && linked.Add(link.Text))
            {
                lastUnasked = Time.unscaledTime;
                Suggest(link);
                return;
            }
            if (turn > remarks)
            {
                if (idle < IdeaSeconds || scenes.Party.OnErrand) return;
                foreach (CompanionHints.Line idea in panels.Dialogue.Ideas(clock.Hour))
                {
                    if (volunteered.Contains((hint.Key, idea.Text)) || Near(idea.Speaker) == null) continue;
                    lastUnasked = Time.unscaledTime;
                    Suggest(idea);
                    return;
                }
                return;
            }
            float wait = turn == 0 ? FirstSeconds : turn < remarks ? SpacingSeconds : DirectionSeconds;
            if (idle < wait) return;
            CompanionHints.Line line = turn < remarks ? Remark(turn) : hint.Direction;
            if (Near(line.Speaker) == null || volunteered.Contains((hint.Key, line.Text)))
            {
                turn++;
                return;
            }
            turn++;
            idle = 0f;
            lastUnasked = Time.unscaledTime;
            Tell(line);
        }

        private void WatchClues()
        {
            if (!panels.Dialogue.NoticeRead && panels.NoticeAnchor != null) Watch(CompanionHints.Notice, panels.NoticeAnchor.position);
            foreach (ReadableClue clue in ReadableClue.Active)
                if (!panels.Dialogue.HasEntry(clue.Id)) Watch(clue.Id, clue.transform.position);
        }

        private void Watch(string clue, Vector3 place)
        {
            if (commented.Contains(clue)) return;
            Vector3 offset = panels.Player.position - place;
            float distance = CompanionTrail.Flat(offset).magnitude;
            if (distance <= PassingDistance && Mathf.Abs(offset.y) <= SameFloor) approached.Add(clue);
            else if (distance >= LeavingDistance && approached.Remove(clue))
            {
                Tasks?.PassedBy();
                // Se não é hora de falar, fica para a próxima vez que ele passar.
                if (Time.unscaledTime - lastUnasked < SpacingSeconds || Spoken != null ||
                    !(CompanionHints.Passed(clue) is CompanionHints.Line line) || Near(line.Speaker) == null) return;
                commented.Add(clue);
                lastUnasked = Time.unscaledTime;
                Show(Near(line.Speaker), line.Text, null, () => place);
            }
        }

        // Falar

        /// <summary>A observação pedida, ou a outra, se ela foi a última coisa dita.</summary>
        private CompanionHints.Line Remark(int index)
        {
            CompanionHints.Line line = hint.Remarks[index];
            return line.Text == lastText ? hint.Remarks[(index + 1) % hint.Remarks.Length] : line;
        }

        private void Tell(CompanionHints.Line line)
        {
            heard = true;
            volunteered.Add((hint.Key, line.Text));
            lastText = line.Text;
            lastKey = hint.Key;
            panels.Dialogue.NameCited(line.Text);
            Show(Near(line.Speaker), line.Text, hint);
        }

        /// <summary>Uma fala solta de Lara ou Breno, na mesma legenda das dicas.</summary>
        internal void Say(string name, string text, System.Func<Vector3?> spot = null)
        {
            lastUnasked = Time.unscaledTime;
            Show(name, text, null, spot);
        }

        // Quem fala de um lugar, de alguém ou de uma pista aponta para lá.
        private void Show(string name, string text, CompanionHints.Hint source = null, System.Func<Vector3?> spot = null)
        {
            if (source != null && garden == null) garden = panels.Dialogue.Missions?.Get<LureMission>();
            gardenSpeech = source != null && garden != null && source == garden.GardenHint ? source : null;
            speaker = name;
            speech = text;
            saidAt = Time.unscaledTime;
            seconds = Mathf.Clamp(1.6f + text.Length * .055f, 3f, 6f);
            if (scenes.Party == null) return;
            // O comentário da dica nem sempre cita um lugar: o braço já mostra o rumo que a direção vai dizer.
            spot ??= source != null ? panels.Dialogue.Aim(source, text, panels.NoticeAnchor) : panels.Dialogue.Spot(text, panels.NoticeAnchor);
            // “Próximo passo” e “Nilo lembra” não são de ninguém: aponta quem estiver por perto. Fala de outra pessoa, como Vítor no barco, não move os dois.
            string friend = name is CompanionHints.Lara or CompanionHints.Breno ? name : source != null ? Near(CompanionHints.Breno) ?? Near(CompanionHints.Lara) : null;
            if (spot != null && friend != null) scenes.Party.PointOut(friend, spot, Mathf.Min(seconds, 4f));
        }

        /// <summary>Atalhos do F3 para ver os gestos sem esperar a hora certa. Não mexem no caderno nem contam como dica.</summary>
        internal IEnumerable<(string Name, System.Action Go)> Rehearsals
        {
            get
            {
                yield return ("Apontar para o largo", () =>
                {
                    Say(CompanionHints.Lara, "O largo é pra lá, gênio.");
                    scenes.Party.PointOut(CompanionHints.Breno, panels.Dialogue.Spot("O largo é pra lá.", null) ?? (() => null), 4f);
                });
                yield return ("Ir até a pista mais perto", () =>
                {
                    ReadableClue nearest = null;
                    foreach (ReadableClue clue in ReadableClue.Active)
                        if (!panels.Dialogue.HasEntry(clue.Id) && (nearest == null || Away(clue) < Away(nearest))) nearest = clue;
                    if (nearest == null) { panels.Dialogue.Announce("Nenhuma pista por ler agora."); return; }
                    CompanionHints.Line line = CompanionHints.Fetched(nearest.Id);
                    Try(line, scenes.Party.Fetch(line.Speaker, () => nearest != null && !panels.Dialogue.HasEntry(nearest.Id) ? nearest.transform.position : (Vector3?)null),
                        "a pista está longe ou sem caminho");
                });
                yield return ("Breno guia até alguém", () =>
                {
                    foreach (var (name, where) in panels.Dialogue.Neighbours())
                    {
                        CompanionHints.Line led = CompanionIdeas.Led(name);
                        if (!scenes.Party.Guide(CompanionHints.Breno, where, () => Say(led.Speaker, led.Text))) continue;
                        Show(CompanionHints.Breno, $"Vem, Nilão. {name.Split(' ')[0]} tá pra cá.", null, where);
                        return;
                    }
                    panels.Dialogue.Announce("Breno não pode guiar agora.");
                });
            }
        }

        private float Away(ReadableClue clue) => (clue.transform.position - panels.Player.position).sqrMagnitude;

        private void Try(CompanionHints.Line line, bool started, string why)
        {
            if (started) Say(line.Speaker, line.Text);
            else panels.Dialogue.Announce("Não deu: " + why + ".");
        }

        // O lagarto pode erguer a cabeça antes do fim de “vai por trás”.
        private void LateUpdate()
        {
            if (gardenSpeech == null) return;
            if (speech == null || Time.unscaledTime - saidAt > seconds || garden == null || garden.GardenHint != gardenSpeech)
            {
                gardenSpeech = null;
                speech = null;
            }
        }

        private string Near(string name) => scenes.Party != null &&
            scenes.Party.CanTalk(name, panels.Player.position, EarshotDistance) ? name : null;

        private void OnGUI()
        {
            if (speech == null || Event.current.type != EventType.Repaint || !Exploring) return;
            CinematicSubtitles.Draw(speaker, speech, Time.unscaledTime - saidAt, seconds, Lift);
        }
    }
}
