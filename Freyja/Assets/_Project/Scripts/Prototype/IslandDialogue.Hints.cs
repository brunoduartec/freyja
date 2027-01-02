using Freyja.Prototype.Missions;
using Freyja.NpcScheduling.Unity;
using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    // O que Lara e Breno podem ler do caderno para dar uma dica (spec 244). Nada aqui escreve nele.
    public sealed partial class IslandDialogue
    {
        // O segredo de Joaquim é só de Nilo (M08), e o aviso do sino das quatro já aponta o possuído do dia. Quem matou, só Nilo sabe (spec 258).
        private static readonly string[] unshared = { "C16", "E03", "vi_1", "vi_2", "vi_3", "faca_1", "faca_2", "faca_3" };

        /// <summary>O jogador anda pela ilha ou usa um banco, sem painel nem conversa.</summary>
        internal bool Exploring => CanExplore;

        /// <summary>Lara ou Breno pode responder agora, e o atalho vale ser lembrado.</summary>
        internal bool OffersHints => cinematics != null && cinematics.Voice != null && cinematics.Voice.Available;
        internal bool HintAsked => cinematics != null && cinematics.Voice != null && cinematics.Voice.Asked;

        internal bool HasEntry(string id) => notebook.Exists(entry => entry.Id == id);

        /// <summary>Cresce ou muda sempre que Nilo descobre algo ou chega a um lugar novo.</summary>
        internal Vector3Int Progress => new Vector3Int(notebook.Count, visitedPlaces.Count, leads.Count);

        // Nuno pode deixar o píer antes das nove. O lugar real vem antes do turno na agenda.
        private (string Place, string Task) NunoNow()
        {
            if (nuno == null) return default;
            string place = BuildingReveal.At(nuno.position)?.DisplayName ?? FindNearestLandmark(nuno.position).Name;
            string task = nuno.TryGetComponent(out NpcActivityController routine) ? routine.CurrentIntent?.TargetId : null;
            return (place, task);
        }

        private bool LizardEscaped => leads.Exists(lead => lead.Scene == GardenLead);

        /// <summary>Nilo está com o lagarto ou já o perdeu uma vez. Abre as perguntas sobre ele a quem pulou Dalva.</summary>
        internal bool CaughtLizard => CarryingLizard || LizardEscaped;

        internal CompanionHints.Known Hints(float hour) => new CompanionHints.Known
        {
            Mission = MissionStep,
            Nuno = MissionStep == FirstMission.Step.Nuno ? NunoNow() : default,
            Hour = hour,
            SeekingWedge = SeekingWedge,
            FirstDay = Today(1),
            PageDropped = cinematics != null && cinematics.HasPlayed("M02_FolhaRasgada"),
            PageRead = HasEntry("E11"),
            RosaOnNames = Knows(EntryId.RosaCrossedNames),
            CaioOnNames = Knows(EntryId.CaioSentAway),
            RosaOnGarden = Knows(EntryId.RosaGarden),
            Trail = HasEntry("E15"),
            Garden = Missions?.Get<LureMission>()?.GardenHint,
            CaioOnLizard = Knows(EntryId.CaioLizard),
            CarryingLunch = Lunch != null && Lunch.Carrying,
            Carrying = CarryingLizard,
            Escaped = LizardEscaped,
            Cured = Cured(1),
            ArturBack = Freed("Artur Marçal"),
            RosaAfterCure = Knows(EntryId.RosaAfterCure),
            PatrolNear = cinematics != null && cinematics.PatrolWithin(player.position, 24f),
            Nearby = Missions != null ? Missions.Get<MineMission>()?.MouthHint : null,
            AskJoaquim = Knows(EntryId.VillageBelief) && !Knows(EntryId.LizardCalms),
            LizardUnexplained = CaughtLizard && !Knows(EntryId.LizardCalms) && !RulesKnown,
            Lead = LatestSharedLead.Text,
            Ideas = Ideas(hour),
            Own = Missions != null ? Missions.HintFor(LatestSharedLead.Id) : null
        };

        private const float ThinkSeconds = 2f;
        private readonly HashSet<string> compared = new();
        private CompanionHints.Line[] ideas = System.Array.Empty<CompanionHints.Line>();
        private float nextThought;
        private Vector3Int thoughtAt;

        /// <summary>O último registro combina com outro que Nilo já tinha: Lara repara logo depois da conversa.</summary>
        internal CompanionHints.Line? FreshLink { get; private set; }

        /// <summary>Deduções do momento. Refeitas a cada descoberta ou a cada dois segundos, porque as pessoas andam.</summary>
        internal CompanionHints.Line[] Ideas(float hour)
        {
            var now = new Vector3Int(notebook.Count, StoryDay, compared.Count);
            if (now == thoughtAt && Time.unscaledTime < nextThought) return ideas;
            thoughtAt = now;
            nextThought = Time.unscaledTime + ThinkSeconds;
            FreshLink = null;
            suggested = default;
            witnessed = null;
            ideas = System.Array.Empty<CompanionHints.Line>();
            // Na isca, diante da mina e perto da dupla do continente, só interessa o que está acontecendo ali.
            if (StoryDay > Campaign.LastDay || Cured(StoryDay) || Missions?.Get<LureMission>()?.GardenHint != null ||
                Missions?.Get<MineMission>()?.MouthHint != null || cinematics != null && cinematics.PatrolWithin(player.position, 24f)) return ideas;

            var thoughts = new List<CompanionHints.Line>();
            string today = $"Dia {StoryDay} ";
            int from = notebook.FindIndex(entry => entry.Time.StartsWith(today, System.StringComparison.Ordinal));
            if (from >= 0)
            {
                var links = CompanionIdeas.Links(notebook.ConvertAll(entry => entry.Id), from, compared);
                if (links.Count > 0)
                {
                    suggested = links[0];
                    thoughts.Add(CompanionIdeas.Compare(TitleOf(links[0].Old), TitleOf(links[0].New)));
                    if (links[0].New == notebook[notebook.Count - 1].Id) FreshLink = thoughts[0];
                }
            }
            if (NearestWitness() is { } witness)
            {
                witnessed = witness;
                thoughts.Add(CompanionIdeas.Unheard(witness.Name,
                    BuildingReveal.At(witness.Anchor.position)?.DisplayName ?? FindNearestLandmark(witness.Anchor.position).Name));
            }
            if ((thoughts.Count > 0 || LatestSharedLead.Text != null) && CompanionIdeas.Sun(hour) is { } sun) thoughts.Add(sun);
            return ideas = thoughts.ToArray();
        }

        // O par que Lara marcou: o caderno abre nele uma vez.
        private (string Old, string New) marked, suggested;
        private Resident witnessed;

        /// <summary>Lara marca no caderno os dois registros de que acabou de falar.</summary>
        internal void Mark(CompanionHints.Line idea)
        {
            if (suggested.Old != null && idea.Text == CompanionIdeas.Compare(TitleOf(suggested.Old), TitleOf(suggested.New)).Text) marked = suggested;
        }

        private void OpenMarked()
        {
            (string old, string late) = marked;
            marked = default;
            if (old == null || compared.Contains(CompanionIdeas.PairKey(old, late))) return;
            NotebookEntry first = notebook.Find(entry => entry.Id == old), second = notebook.Find(entry => entry.Id == late);
            if (first == null || second == null) return;
            pinnedEntry = first;
            SelectEntry(second);
        }

        /// <summary>A pessoa de quem a ideia fala e como achá-la enquanto ainda tem o que contar; nulo, a ideia não é sobre ninguém.</summary>
        internal (string Name, System.Func<Vector3?> Where)? Witness(CompanionHints.Line idea)
        {
            if (witnessed == null || witnessed.Anchor == null || !idea.Text.StartsWith($"Falta ouvir {witnessed.Name.Split(' ')[0]},", System.StringComparison.Ordinal)) return null;
            Resident who = witnessed;
            return (who.Name, () => who.Anchor != null && who.Anchor.gameObject.activeInHierarchy && !IsDeadResident(who.Name) &&
                System.Array.Exists(who.Topics, HasNews) ? who.Anchor.position : (Vector3?)null);
        }

        private const float PersonInSight = 30f, AlreadyThere = 4f;

        /// <summary>Para onde apontar enquanto a fala é dita: o primeiro lugar citado ou, sem lugar, alguém citado que esteja à vista.</summary>
        internal System.Func<Vector3?> Spot(string text, Transform notice) => PlaceIn(text, notice) ?? PersonIn(text, PersonInSight);

        /// <summary>Para onde apontar numa dica. Sem lugar na fala, vale o alvo do passo, depois o que a direção ou o caderno citam.</summary>
        internal System.Func<Vector3?> Aim(CompanionHints.Hint hint, string text, Transform notice)
        {
            if (hint.Quiet) return Spot(text, notice);
            string direction = hint.Direction.Text;
            return PlaceIn(text, notice) ?? (hint.At?.Invoke() != null ? hint.At : null) ?? PlaceIn(direction, notice) ??
                // Quem a direção manda procurar vale a qualquer distância; quem é só assunto, apenas à vista.
                PersonIn(direction, float.PositiveInfinity) ?? PersonIn(text, PersonInSight) ?? FromLead(hint, notice);
        }

        private System.Func<Vector3?> FromLead(CompanionHints.Hint hint, Transform notice)
        {
            (string id, string lead) = LatestSharedLead;
            return lead != null && Missions != null && Missions.HintFor(id)?.Key == hint.Key
                ? PlaceIn(lead, notice) ?? PersonIn(lead, float.PositiveInfinity) : null;
        }

        /// <summary>Onde este morador está agora; nulo, morto ou fora de vista.</summary>
        internal Vector3? Whereabouts(string name)
        {
            Resident who = name != null ? FindResident(name) : null;
            return who?.Anchor != null && who.Anchor.gameObject.activeInHierarchy && !IsDeadResident(name) ? who.Anchor.position : (Vector3?)null;
        }

        /// <summary>O nome do lugar em que este morador está agora.</summary>
        internal string PlaceOf(string name) => Whereabouts(name) is Vector3 there
            ? BuildingReveal.At(there)?.DisplayName ?? FindNearestLandmark(there).Name : null;

        internal string PartnerName => speaker?.Name;

        /// <summary>Ids do caderno; com <paramref name="day"/> (“Dia 2 ”), só os daquele dia.</summary>
        internal IEnumerable<string> RecordsOf(string day)
        {
            foreach (NotebookEntry entry in notebook)
                if (day == null || entry.Time.StartsWith(day, System.StringComparison.Ordinal)) yield return entry.Id;
        }

        /// <summary>O que a casa desta pessoa pensa de Nilo; nulo, ela não tem casa na ilha.</summary>
        private HouseTrust? TrustIn(string person) => HouseAccess.HomeOf(person) is { } home ? Missions?.Get<CompanionTasks>()?.TrustOf(home) : null;

        /// <summary>Quem perdeu o jeito de sempre não é ouvido de passagem.</summary>
        internal bool OutOfSorts(string person) => Subdued(person);

        /// <summary>O morador mais perto entre os que servem, ou nulo.</summary>
        internal Vector3? Nearest(System.Predicate<string> wanted)
        {
            Vector3? best = null;
            foreach (Resident one in Present(float.PositiveInfinity))
                if (wanted(one.Name) && (best == null || (one.Anchor.position - player.position).sqrMagnitude < (best.Value - player.position).sqrMagnitude))
                    best = one.Anchor.position;
            return best is Vector3 there ? there + Vector3.up * 1.1f : (Vector3?)null;
        }

        private Resident[] Present(float distance) => System.Array.FindAll(residents, resident => !IsCompanion(resident) && resident.Anchor != null &&
            resident.Anchor.gameObject.activeInHierarchy && !IsDeadResident(resident.Name) && (resident.Anchor.position - player.position).magnitude < distance);

        private System.Func<Vector3?> PlaceIn(string text, Transform notice)
        {
            string place = SpokenPlaces.First(text);
            if (place != null)
            {
                Vector3? spot = place switch
                {
                    "Galpão" => notice != null ? notice.position : (Vector3?)null,
                    "Armazém" => BuildingReveal.Named("Armazém do cais") is { } store ? store.transform.TransformPoint(store.EntryBounds.center) : (Vector3?)null,
                    _ => System.Array.Find(Landmarks, landmark => landmark.Name == place).Position + Vector3.up * 1.2f
                };
                // Quem já está lá não precisa que apontem.
                if (spot is Vector3 there && CompanionTrail.Flat(there - player.position).magnitude > AlreadyThere) return () => there;
            }
            return null;
        }

        private System.Func<Vector3?> PersonIn(string text, float distance)
        {
            Resident[] people = Present(distance);
            int who = SpokenPlaces.FirstPerson(text, System.Array.ConvertAll(people, resident => resident.Name));
            if (who < 0) return null;
            Transform anchor = people[who].Anchor;
            return () => anchor != null ? anchor.position + Vector3.up * 1.1f : (Vector3?)null;
        }

        /// <summary>Moradores a mais de 12 m, do mais perto ao mais longe, para o atalho do F3.</summary>
        internal IEnumerable<(string Name, System.Func<Vector3?> Where)> Neighbours()
        {
            var near = new List<(float Away, Resident Who)>();
            foreach (Resident one in residents)
            {
                if (IsCompanion(one) || one.Anchor == null || !one.Anchor.gameObject.activeInHierarchy || IsDeadResident(one.Name)) continue;
                float away = (one.Anchor.position - player.position).magnitude;
                if (away > 12f) near.Add((away, one));
            }
            near.Sort((a, b) => a.Away.CompareTo(b.Away));
            foreach (var (_, who) in near) yield return (who.Name, () => who.Anchor != null ? who.Anchor.position : (Vector3?)null);
        }

        /// <summary>A pista pode ser mostrada por Lara ou Breno.</summary>
        internal bool Shareable(string id) => System.Array.IndexOf(unshared, id) < 0;

        private string TitleOf(string id) => notebook.Find(entry => entry.Id == id).Title;

        // Registros que servem para comparar ou para sustentar uma entrega, de qualquer pessoa.
        private static readonly HashSet<string> telling = new(System.Linq.Enumerable.Concat(Confrontations.Records, Campaign.Signs));

        /// <summary>Quem está mais perto e já teria o que contar, se Nilo perguntasse agora.</summary>
        private Resident NearestWitness()
        {
            Resident nearest = null;
            float closest = float.PositiveInfinity;
            foreach (Resident resident in residents)
            {
                if (resident.Anchor == null || !resident.Anchor.gameObject.activeInHierarchy || IsCompanion(resident) || IsDeadResident(resident.Name)) continue;
                // À ilhota só se vai pela mina, e as dicas de Joaquim já cuidam disso.
                if (resident.Name == "Joaquim Neves" && !visitedPlaces.Contains(Islet)) continue;
                float distance = (resident.Anchor.position - player.position).sqrMagnitude;
                if (distance >= closest || !System.Array.Exists(resident.Topics, HasNews)) continue;
                nearest = resident;
                closest = distance;
            }
            return nearest;
        }

        private bool HasNews(Topic topic)
        {
            string record = topic.Record ?? (topic.Entry != EntryId.None ? topic.Entry.ToString() : null);
            return record != null && !topic.Familiar && telling.Contains(record) && !HasEntry(record) && !askedTopics.Contains(topic) && IsAvailable(topic);
        }

        private (string Id, string Text) LatestSharedLead
        {
            get
            {
                (string, string) errand = default;
                for (int i = leads.Count - 1; i >= 0; i--)
                {
                    if (System.Array.IndexOf(unshared, leads[i].Scene) >= 0) continue;
                    // O que um dos dois foi buscar não toma a vez da missão.
                    if (!leads[i].Scene.StartsWith(CompanionTask.LeadPrefix, System.StringComparison.Ordinal)) return (leads[i].Scene, leads[i].Text);
                    if (errand == default) errand = (leads[i].Scene, leads[i].Text);
                }
                return errand;
            }
        }
    }
}
