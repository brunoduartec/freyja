using System;
using System.Collections.Generic;
using Freyja.Environment;
using Freyja.SmartObjects;
using UnityEngine;
using UnityEngine.AI;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// As tarefas de Lara e Breno (spec 257): um deles propõe, Nilo responde na conversa, um vai, trabalha à vista de quem
    /// passar e volta para contar. Nenhuma escreve prova no caderno: isso só acontece quando Nilo mexe ou pergunta.
    /// </summary>
    public sealed class CompanionTasks : CampaignMission
    {
        private enum Phase { Home, Out, Back }

        private const float CheckSeconds = .5f, OfferRest = 55f, AnswerDistance = 7f, PassingDistance = 9f, LastHour = 17.5f, Margin = 1.2f;
        private static readonly string[] Friends = { CompanionHints.Lara, CompanionHints.Breno };

        private sealed class Progress
        {
            public bool Offered, Refused, Done, Passed;
        }

        private readonly Dictionary<CompanionTask, Progress> progress = new();
        private readonly Dictionary<CompanionTask, GameObject> finds = new();
        // O que cada um viu entrar no caderno e com quem viu Nilo falar. Quem está fora não sabe do resto.
        private readonly Dictionary<string, HashSet<string>> memory = new() { [CompanionHints.Lara] = new(), [CompanionHints.Breno] = new() };
        private readonly Dictionary<string, (CompanionTask Task, float Score)> picks = new();
        private readonly Dictionary<string, int> wronged = new();

        private CompanionTask current, pending, objected;
        private string goer, pendingGoer;
        private Phase phase;
        private float left, endsBy, lastHour, nextCheck, offeredAt = float.NegativeInfinity, objectAt;
        private int ignored, missed;
        private CompanionTask unanswered;

        /// <summary>Chamados que Nilo ignorou em seguida.</summary>
        internal int Ignored => ignored;
        internal int Missed => missed;
        /// <summary>Quem está fora, ou nulo.</summary>
        internal string Away => phase == Phase.Home ? null : goer;

        private Progress Of(CompanionTask task) => progress[task];
        private int Today => Campaign.Day;
        private CompanionParty Party => Scenes.Party;

        protected override void Prepare()
        {
            foreach (CompanionTask task in CompanionTaskList.All)
            {
                CompanionTask one = task;
                progress[one] = new Progress();
                Talk(one.Friend, one.Send, one.Leave, when: () => Picked(one), then: () => Depart(one, one.Friend));
                Talk(one.Other, one.Swap, one.LeaveOther, when: () => Picked(one) && Of(one).Offered, then: () => Depart(one, one.Other));
                Talk(one.Friend, "Agora não.", one.Stay, when: () => Picked(one) && Of(one).Offered, then: () => Refuse(one));
                if (one.AskTo != null)
                    Talk(one.AskTo, one.Question, one.Answer, one.AnswerRecord, () => Of(one).Done && Today == one.Day && Ready(one),
                        () => Dialogue.CloseLead(LeadOf(one)), plain: one.Plain);
                if (one.Model != null)
                    Spot(() => finds.TryGetValue(one, out GameObject thing) ? thing.transform.position : Vector3.down * 900f, 2.4f,
                        () => Showing(one) ? one.FindLabel : null, () => Read(one), reaching: true).Thing = () => finds[one].transform;
            }
            foreach (string friend in Friends)
            {
                string who = friend;
                Dialogue.AddMood(who, () => Pick(who) is CompanionTask task ? task.Offer : null);
            }
        }

        private static string LeadOf(CompanionTask task) => CompanionTask.LeadPrefix + task.Id;
        private bool Showing(CompanionTask task) => finds.TryGetValue(task, out GameObject thing) && thing.activeSelf && !Dialogue.HasEntry(task.FindRecord);
        // Quem trouxe um achado precisa que Nilo o veja antes de perguntar por ele.
        private bool Ready(CompanionTask task) => task.FindRecord == null || Dialogue.HasEntry(task.FindRecord);

        // Pensar

        private CompanionTask Pick(string friend) => phase == Phase.Home && pending == null && picks.TryGetValue(friend, out var pick) ? pick.Task : null;
        private bool Picked(CompanionTask task) => Pick(task.Friend) == task && Open(task);

        private bool Open(CompanionTask task) => task.Day == Today && !Of(task).Done && !Of(task).Refused && Clock.Hour >= task.From && Clock.Hour <= task.Until &&
            (task.With == null || !Campaign.IsDead(task.With) && Dialogue.Whereabouts(task.With) != null) && Station(task) != null;

        private bool CanSend => phase == Phase.Home && pending == null && !Party.OnErrand && !Party.Waiting && !IslandWeather.Raining && !Scenes.Rain.Ongoing &&
            (Today > 1 || Dialogue.MissionStep > FirstMission.Step.Luana) && !Scenes.PatrolWithin(Player.position, 24f) &&
            Clock.Hour >= CoastalDayNight.DayStart && Clock.Hour < CoastalDayNight.DayEnd;

        private void Think()
        {
            picks.Clear();
            if (!CanSend) return;
            string day = $"Dia {Today} ";
            foreach (string friend in Friends)
            {
                if (!Party.CanTalk(friend, Player.position, CompanionVoice.EarshotDistance)) continue;
                // O que ele já propôs em voz alta vale até Nilo responder ou passar a hora.
                CompanionTask said = Array.Find(CompanionTaskList.All, one => one.Friend == friend && Of(one).Offered && Open(one));
                if (said != null)
                {
                    picks[friend] = (said, 0f);
                    continue;
                }
                HashSet<string> seen = memory[friend];
                int known = 0;
                foreach (string id in Dialogue.RecordsOf(day)) if (seen.Contains(id)) known++;
                CompanionTask task = CompanionMind.Choose(friend, CompanionTaskList.All, one => new CompanionMind.View
                {
                    Hour = Clock.Hour, Distance = Station(one) is Vector3 place ? Flat(place, Player.position) : 120f,
                    Trust = TrustOf(one.House), Met = one.With != null && seen.Contains(one.With), Known = known,
                    Refused = !Open(one), Missed = missed
                }, out float score);
                if (task != null) picks[friend] = (task, score);
            }
        }

        private void Remember()
        {
            foreach (string friend in Friends)
                if (friend != Away && Party.CanTalk(friend, Player.position, CompanionVoice.EarshotDistance)) Learn(friend);
        }

        private void Learn(string friend)
        {
            foreach (string id in Dialogue.RecordsOf(null)) memory[friend].Add(id);
            if (Dialogue.PartnerName is { } partner) memory[friend].Add(partner);
        }

        // Propor

        private void Propose()
        {
            CompanionVoice voice = Scenes.Voice;
            if (objected != null && Time.unscaledTime >= objectAt)
            {
                CompanionTask other = objected;
                if (voice.Spoken != null) return;
                objected = null;
                if (!Picked(other)) return;
                Of(other).Offered = true;
                CompanionHints.Line line = CompanionMind.Objection(other.Friend);
                voice.Say(line.Speaker, line.Text);
                return;
            }
            if (Time.unscaledTime - offeredAt < CompanionMind.Rest(OfferRest, ignored) || !voice.Rested(25f)) return;
            (CompanionTask best, float score) = (null, CompanionMind.Never);
            foreach (var pick in picks.Values)
                if (!Of(pick.Task).Offered && pick.Score > score) (best, score) = pick;
            if (best == null) return;
            // A proposta anterior ficou sem resposta.
            if (unanswered != null) ignored++;
            unanswered = best;
            offeredAt = Time.unscaledTime;
            Of(best).Offered = true;
            voice.Say(best.Friend, best.Offer, () => Station(best));
            foreach (var pick in picks.Values)
                if (CompanionMind.Disagree(Today, best, score, pick.Task, pick.Score))
                {
                    objected = pick.Task;
                    objectAt = Time.unscaledTime + 6.5f;
                }
        }

        /// <summary>Um chamado para ver uma pista: atendido ou não.</summary>
        internal void Called(bool came) => ignored = came ? 0 : ignored + 1;

        /// <summary>Nilo passou por uma pista sem olhar.</summary>
        internal void PassedBy() => missed++;

        private void Refuse(CompanionTask task)
        {
            Of(task).Refused = true;
            unanswered = null;
            ignored = 0;
        }

        private void Depart(CompanionTask task, string who)
        {
            pending = task;
            pendingGoer = who;
            unanswered = null;
            ignored = 0;
        }

        // Ir, trabalhar e voltar

        private void Leave()
        {
            (current, goer, pending) = (pending, pendingGoer, null);
            phase = Phase.Out;
            left = current.Hours;
            lastHour = Clock.Hour;
            endsBy = Clock.Hour + current.Hours + Margin;
            SendOff();
            Dialogue.Tell($"{goer} volta em mais ou menos uma hora.");
        }

        private void SendOff()
        {
            CompanionTask task = current;
            Party.Work(goer, () => Station(task));
        }

        private void Work()
        {
            float passed = Mathf.Max(0f, Clock.Hour - lastHour);
            lastHour = Clock.Hour;
            Transform worker = Dialogue.ResidentModel(goer) is { } model ? model.transform : null;
            bool there = worker != null && Party.Working(goer);
            // Chuva forte e os dois policiais por perto param o trabalho.
            bool held = worker != null && (IslandWeather.Raining && !Scenes.Shelter.Covered(worker.position) || Scenes.PatrolWithin(worker.position, 7f));
            if (there && !held) left -= passed;
            if (there && worker != null) Overhear(worker.position);
            if (left > 0f && Clock.Hour < endsBy && Clock.Hour < LastHour) return;
            phase = Phase.Back;
            Party.ComeBack(goer);
        }

        // Quem passa por lá ouve um pedaço do trabalho, uma vez.
        private void Overhear(Vector3 place)
        {
            if (Of(current).Passed || current.Passing == null || Dialogue.OutOfSorts(current.PassingBy) || !Near(place, PassingDistance) || Scenes.Voice.Spoken != null || !Dialogue.ReadyForCinematic ||
                Scenes.LiveInEarshot || !(Dialogue.Whereabouts(current.PassingBy) is Vector3 speaker) || Flat(speaker, place) > PassingDistance) return;
            Of(current).Passed = true;
            Scenes.Voice.Say(current.PassingBy.Split(' ')[0], current.Passing);
        }

        private void Report()
        {
            if (!Party.CanTalk(goer, Player.position, AnswerDistance) || !Dialogue.ReadyForCinematic || Scenes.Staged || Scenes.LiveInEarshot || Scenes.Voice.Spoken != null) return;
            CompanionTask task = current;
            string who = goer;
            Finish();
            System.Func<Vector3?> spot = () => task.Model != null ? finds[task].transform.position : Station(task);
            Scenes.Voice.Say(who, who == task.Friend ? task.Back : task.BackOther, spot);
            // Nilo conta o que houve enquanto ele estava fora.
            Learn(who);
            Follow(task, who);
        }

        /// <summary>A ajuda já foi dada, com ou sem conversa na volta.</summary>
        private void Finish()
        {
            Of(current).Done = true;
            if (current.Heard != null) Dialogue.Wonder($"{goer} ouviu: {current.Heard} De segunda mão: falta confirmar.");
            if (current.Model != null && current.Day == Today) Lay(current);
            (current, goer, phase) = (null, null, Phase.Home);
            offeredAt = Time.unscaledTime;
        }

        private void Follow(CompanionTask task, string who)
        {
            string step = task.Model != null && !Dialogue.HasEntry(task.FindRecord) ? $"Ver o que {who} achou {CompanionIdeas.Where(task.FindPlace)}."
                : task.AskTo != null ? $"Falar com {task.AskTo.Split(' ')[0]}{Found(task.AskTo)}. “{task.Question}”" : null;
            Dialogue.SetLead(LeadOf(task), step);
        }

        private string Found(string person) => Dialogue.PlaceOf(person) is { } place ? ", " + CompanionIdeas.Where(place) : string.Empty;

        // O achado

        private void Lay(CompanionTask task)
        {
            if (finds.ContainsKey(task) || !(Post(task.FindAt) is Vector3 post)) return;
            Vector3 place = Beside(post);
            GameObject thing = task.Model == "gorro" ? Hat(place) : Put(task.Model, place, 25f);
            finds[task] = thing;
        }

        // No chão, ao lado do posto, onde se chega e sem entrar em móvel.
        private static Vector3 Beside(Vector3 post)
        {
            for (float away = .9f; away <= 2f; away += .55f)
                for (int turn = 0; turn < 8; turn++)
                {
                    Vector3 sample = post + Quaternion.Euler(0f, turn * 45f, 0f) * Vector3.forward * away;
                    if (NavMesh.SamplePosition(sample, out NavMeshHit hit, .35f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - post.y) < 1f &&
                        !Physics.CheckSphere(hit.position + Vector3.up * .45f, .2f, ~0, QueryTriggerInteraction.Ignore)) return Ground(hit.position, .5f);
                }
            return Ground(post, .5f);
        }

        // Um gorro de lã: copa baixa e barra dobrada.
        private static GameObject Hat(Vector3 place)
        {
            var hat = new GameObject("Gorro do marinheiro");
            hat.transform.position = place;
            var wool = new Material(Resources.Load<Material>("Missions/Missoes243")) { mainTexture = null, color = new Color(.13f, .2f, .32f) };
            void Part(PrimitiveType shape, Vector3 at, Vector3 size)
            {
                GameObject part = GameObject.CreatePrimitive(shape);
                Destroy(part.GetComponent<Collider>());
                part.transform.SetParent(hat.transform, false);
                part.transform.localPosition = at;
                part.transform.localScale = size;
                part.GetComponent<Renderer>().sharedMaterial = wool;
            }
            Part(PrimitiveType.Cylinder, new Vector3(0f, .045f, 0f), new Vector3(.27f, .045f, .23f));
            Part(PrimitiveType.Sphere, new Vector3(0f, .1f, 0f), new Vector3(.24f, .16f, .2f));
            return hat;
        }

        private void Read(CompanionTask task)
        {
            MissionBoard.Sound("Bolsa", .6f);
            Dialogue.OpenScreen(new PaperScreen(NotebookTitles.ById[task.FindRecord], task.FindPlace, task.Found));
            Dialogue.Note(task.FindRecord, false, task.FindPlace, task.FindPlace, task.Found);
            Dialogue.SetLead(LeadOf(task), null);
            if (task.AskTo != null) Follow(task, task.Friend);
        }

        // Lugares

        private Vector3? Station(CompanionTask task) => task.Spot != null ? Post(task.Spot) : task.With != null ? Dialogue.Whereabouts(task.With) : null;

        private static Vector3? Post(string id)
        {
            if (id == null) return null;
            IReadOnlyList<SmartObject> posts = SmartObjectRegistry.GetRegisteredObjects(objectId: id);
            return posts.Count > 0 ? posts[0].transform.position : (Vector3?)null;
        }

        // Confiança das casas

        /// <summary>O que a casa pensa deles, pelo nome dela em <see cref="HouseAccess"/>.</summary>
        internal HouseTrust TrustOf(string house)
        {
            if (string.IsNullOrEmpty(house)) return HouseTrust.Confia;
            int helped = Kindness(house);
            foreach (var (task, state) in progress)
                if (state.Done && task.House == house) helped++;
            wronged.TryGetValue(house, out int times);
            return HouseTrusts.Of(helped, times, Campaign.Grudge(Prototype.Campaign.HouseOf(HouseAccess.Residents[house][0])) != null);
        }

        // O que Nilo fez por cada família com as próprias mãos.
        private int Kindness(string house)
        {
            int good = 0;
            switch (house)
            {
                case "Casa dos Batista":
                    if (Board.Get<StepMission>().Firm) good++;
                    if (Scenes.Lunch != null && Scenes.Lunch.Delivered) good++;
                    break;
                case "Casa dos Neves":
                    if (Board.Get<SluiceMission>().Watered) good++;
                    break;
                case "Casa dos Seixas":
                    if (Dialogue.HasEntry(PumpMission.Canal)) good++;
                    break;
                case "Casa de Amélia Faria":
                    if (Board.Get<VoiceMission>().Solved) good++;
                    break;
                case "Casa dos Gomes":
                    if (Board.Get<FishingMission>().Told) good++;
                    break;
            }
            return good;
        }

        /// <summary>O lagarto foi parar na mão errada: a casa se ressente.</summary>
        internal void Wronged(string resident)
        {
            string house = HouseAccess.HomeOf(resident);
            if (house == null) return;
            wronged.TryGetValue(house, out int times);
            wronged[house] = times + 1;
        }

        // O dia

        private int day = -1;

        private void Update()
        {
            if (Board == null || Dialogue == null || Party == null || Campaign == null) return;
            if (day != Today) Dawn();
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + CheckSeconds;
            // À noite os dois dormem a bordo (spec 258): quem estava fora conta ao amanhecer.
            if (Scenes.Staged || Scenes.AtNight || Campaign.Police.Sleeping) return;
            Remember();
            if (Dialogue.PartnerName != null || Dialogue.ScreenOpen) return;
            switch (phase)
            {
                case Phase.Out: Work(); return;
                case Phase.Back: Report(); return;
            }
            if (pending != null)
            {
                if (Dialogue.ReadyForCinematic) Leave();
                return;
            }
            Think();
            if (Dialogue.ReadyForCinematic && !Scenes.LiveInEarshot) Propose();
        }

        // Quem ficou fora até o sol cair já voltou: a ajuda vale, sem cobrar o passo de ontem.
        private void Dawn()
        {
            bool first = day < 0;
            day = Today;
            if (first) return;
            if (phase != Phase.Home)
            {
                Party.ComeBack(goer);
                Finish();
            }
            pending = objected = unanswered = null;
            foreach (CompanionTask task in progress.Keys)
                if (task.Day != Today)
                {
                    if (Dialogue.HasLead(LeadOf(task))) Dialogue.SetLead(LeadOf(task), null);
                    if (finds.TryGetValue(task, out GameObject thing)) thing.SetActive(false);
                }
        }

        // Partida guardada

        internal override void Capture(SavedPage page)
        {
            foreach (var (task, state) in progress)
            {
                page.Write(task.Id + " proposta", state.Offered);
                page.Write(task.Id + " recusada", state.Refused);
                page.Write(task.Id + " feita", state.Done);
                page.Write(task.Id + " ouvida", state.Passed);
            }
            CompanionTask away = current ?? pending;
            if (away != null)
            {
                page.Write("fora", Array.IndexOf(CompanionTaskList.All, away) + 1);
                page.Write("vai " + (current != null ? goer : pendingGoer), true);
                page.Write("volta", phase == Phase.Back);
                page.Write("falta", current != null ? left : away.Hours);
                page.Write("prazo", current != null ? endsBy : Clock.Hour + away.Hours + Margin);
            }
            page.Write("ignorados", ignored);
            page.Write("deixados", missed);
            foreach (var (house, times) in wronged) page.Write("erro " + house, times);
            foreach (string friend in Friends)
                foreach (string known in memory[friend]) page.Write(friend + " sabe " + known, true);
        }

        internal override void Restore(SavedPage page)
        {
            day = Today;
            foreach (var (task, state) in progress)
            {
                state.Offered = page.Is(task.Id + " proposta");
                state.Refused = page.Is(task.Id + " recusada");
                state.Done = page.Is(task.Id + " feita");
                state.Passed = page.Is(task.Id + " ouvida");
            }
            ignored = page.Count("ignorados");
            missed = page.Count("deixados");
            wronged.Clear();
            foreach (string house in HouseAccess.Residents.Keys)
                if (page.Count("erro " + house) is var times && times > 0) wronged[house] = times;
            foreach (string friend in Friends)
            {
                memory[friend].Clear();
                foreach (string known in Dialogue.RecordsOf(null)) if (page.Is(friend + " sabe " + known)) memory[friend].Add(known);
                foreach (string[] people in HouseAccess.Residents.Values)
                    foreach (string person in people) if (page.Is(friend + " sabe " + person)) memory[friend].Add(person);
            }
            foreach (CompanionTask task in CompanionTaskList.All)
                if (task.Model != null && Of(task).Done && task.Day == Today) Lay(task);
            int away = page.Count("fora");
            if (away <= 0 || away > CompanionTaskList.All.Length) return;
            current = CompanionTaskList.All[away - 1];
            goer = page.Is("vai " + CompanionHints.Lara) ? CompanionHints.Lara : CompanionHints.Breno;
            left = page.Number("falta");
            endsBy = page.Number("prazo");
            lastHour = Clock.Hour;
            phase = page.Is("volta") ? Phase.Back : Phase.Out;
            // Quem já voltava aparece junto de Nilo e conta.
            if (phase == Phase.Out) SendOff();
        }

        internal override IEnumerable<(string Name, Action Go)> Rehearsals
        {
            get
            {
                yield return ("257: propor agora", () =>
                {
                    Think();
                    foreach (var pick in picks.Values) Of(pick.Task).Offered = false;
                    offeredAt = float.NegativeInfinity;
                    if (picks.Count == 0) Dialogue.Announce("Nenhuma tarefa cabe agora.");
                });
                yield return ("257: terminar a tarefa", () =>
                {
                    if (phase == Phase.Out) left = 0f;
                    else Dialogue.Announce("Ninguém está fora.");
                });
            }
        }
    }
}
