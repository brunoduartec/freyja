using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// Vasculhar as casas (spec 256): objetos para olhar de perto, com as mãos. No Dia 1 o objeto é o mesmo em toda partida;
    /// no inocente mostra o segredo dele, no possuído, a mão que repete e desfaz. Nada no menu nem no título entrega quem é.
    /// </summary>
    internal sealed partial class HouseSearch : CampaignMission
    {
        internal const string Lead = "256";
        private const float CaughtReach = 7f, CaughtHours = .25f;

        internal enum Craft { Look, Order, Thread, Pages }

        internal sealed class Find
        {
            internal string Id, House, Label;
            /// <summary>Modelo de Resources/Missions; nulo, é algo que já está na cena.</summary>
            internal string Model;
            internal Vector3 Place;
            internal float Turn;
            internal int From = 1, To = Prototype.Campaign.LastDay + 1;
            internal Craft Craft;
            /// <summary>Cabe na mão: gira sozinho. Os outros, quem gira é o olhar.</summary>
            internal bool Held;
            /// <summary>De quem é. Se for o possuído do dia, valem os textos de <see cref="Guilty"/>.</summary>
            internal string Owner;
            internal Look Clear, Guilty;
            /// <summary>Só aparece com este registro no caderno.</summary>
            internal string After;
            /// <summary>Dentro de um prédio público: só se olha de dentro.</summary>
            internal bool Indoors;
            /// <summary>Origem escrita no caderno; nula, o objeto não vira registro.</summary>
            internal string Source, Where;
            internal bool Recorded => Source != null;
        }

        /// <summary>O que se vê no objeto, tira por tira ou página por página, e o que Nilo anota.</summary>
        internal sealed class Look
        {
            /// <summary>À primeira vista; nos papéis, a instrução.</summary>
            internal string First;
            /// <summary>Só depois de virar, juntar, puxar ou ler; nulo, a primeira vista basta.</summary>
            internal string Then;
            internal string[] Pieces;
            internal string Note;
        }

        private readonly HashSet<string> seen = new HashSet<string>();
        // Quem pegou Nilo mexendo nas coisas, e em que dia.
        private readonly Dictionary<string, int> caught = new Dictionary<string, int>();
        private readonly HashSet<string> reminded = new HashSet<string>();
        private readonly Dictionary<Find, GameObject> made = new Dictionary<Find, GameObject>();
        private string inside, lead;
        private float nextLook;
        private Find open;

        private int Day => Campaign.Day;
        private bool Here(Find find) => InSeason(find, Day) && (find.After == null || Dialogue.HasEntry(find.After));

        internal static bool InSeason(Find find, int day) => day >= find.From && day <= find.To;

        /// <summary>O que o objeto mostra nesta partida. O possuído de um dia só conta nos objetos daquele dia.</summary>
        internal static Look Shown(Find find) =>
            find.Guilty != null && Prototype.Campaign.Possessed(find.From) == find.Owner ? find.Guilty : find.Clear;

        protected override void Prepare()
        {
            foreach (Find find in All) Lay(find);
            PrepareTalk();
        }

        private void Lay(Find find)
        {
            Vector3 place = find.Place;
            GameObject thing = null;
            if (find.Model != null)
            {
                // O tampo de verdade, se a medida escrita errou por pouco.
                Vector3 top = Ground(place, .2f);
                if (Mathf.Abs(top.y - place.y) < .15f) place.y = top.y;
                thing = Put(find.Model, place, find.Turn);
                made[find] = thing;
                MissionItem call = thing.AddComponent<MissionItem>();
                call.Player = Player;
                call.Ready = () => Here(find) && !seen.Contains(find.Id);
                thing.SetActive(false);
            }
            MissionSpot spot = Spot(place, find.Model != null ? 2.1f : 2.5f, () => Offers(find) ? find.Label : null, () => Open(find), reaching: true);
            if (thing != null) spot.Thing = () => thing.transform;
        }

        // O que é da cena volta a ser cenário depois de visto.
        private bool Offers(Find find) => Here(find) && (find.Model != null || !seen.Contains(find.Id)) &&
            Mathf.Abs(Player.position.y - find.Place.y) < 2f && (find.House == null && !find.Indoors || BuildingReveal.Shares(Player.position, find.Place));

        private void Open(Find find)
        {
            Look look = Shown(find);
            void Done() => Saw(find, look);
            MissionScreen screen = find.Craft switch
            {
                Craft.Order => new OrderScreen(find.Label, look, Done),
                Craft.Thread => new ThreadScreen(find.Label, look, Done),
                Craft.Pages => new PagesScreen(find.Label, look, Done),
                _ => new LookScreen(made.TryGetValue(find, out GameObject thing) ? thing.transform : null, find.Held, find.Place, Player.position, look, Done)
            };
            Action loose = screen.Closed;
            open = find;
            screen.Closed = () =>
            {
                loose?.Invoke();
                open = null;
                if (seen.Contains(find.Id)) After(find);
            };
            MissionBoard.Sound(find.Craft == Craft.Look ? "Item_Pano" : "Pagina_Folha", .5f);
            Dialogue.OpenScreen(screen);
        }

        private void Saw(Find find, Look look)
        {
            if (!seen.Add(find.Id)) return;
            if (!find.Recorded) return;
            MissionBoard.Sound("Lapis_Escrever", .6f);
            Dialogue.Note(find.Id, false, find.Source, find.Where, look.Note);
        }

        private void After(Find find)
        {
            if (Surprised(find)) return;
            if (find.House == null || Array.Exists(All, other => other.House == find.House && Here(other) && !seen.Contains(other.Id))) return;
            if (reminded.Add(Day + find.House)) Dialogue.Tell("Acho que já vi o que esta casa tinha para mostrar.");
        }

        // Ser pego custa um quarto de hora e uma lembrança. Nunca apaga o que Nilo já viu.
        private bool Surprised(Find find)
        {
            if (find.Owner == null || find.House == null || caught.ContainsKey(find.Owner) || !Scolds.TryGetValue(find.Owner, out var scold)) return false;
            Animator owner = Dialogue.ResidentModel(find.Owner);
            if (owner == null || Campaign.IsDead(find.Owner) || !owner.gameObject.activeInHierarchy || !BuildingReveal.Shares(owner.transform.position, find.Place) ||
                (owner.transform.position - Player.position).sqrMagnitude > CaughtReach * CaughtReach) return false;
            caught[find.Owner] = Day;
            Clock.SetHour(Mathf.Max(Clock.Hour, Mathf.Min(Clock.Hour + CaughtHours, Environment.CoastalDayNight.DayEnd)));
            Dialogue.Tell(find.Owner.Split(' ')[0] + ": “" + scold.Now + "”");
            return true;
        }

        private void Update()
        {
            if (Time.unscaledTime < nextLook || Player == null) return;
            nextLook = Time.unscaledTime + .4f;
            if (!Dialogue.ScreenOpen) open = null;
            foreach (var (find, thing) in made)
                if (thing.activeSelf != Here(find) && open != find) thing.SetActive(Here(find));
            if (Board.Paused || Scenes.Staged) return;
            Follow();
            string now = BuildingReveal.At(Player.position)?.DisplayName;
            if (now == inside) return;
            string left = inside;
            inside = now;
            if (left == null || !Array.Exists(All, find => find.House == left && Here(find) && seen.Contains(find.Id)) ||
                !Array.Exists(All, find => find.House == left && Here(find) && find.Recorded && !seen.Contains(find.Id)) || !reminded.Add(Day + left)) return;
            Dialogue.Tell("Ficou coisa por olhar lá dentro.");
        }

        // Orientação: os lugares do dia, todos juntos, sem dizer qual importa.

        private void Follow()
        {
            string next = Scenes.Campaign.CuredToday ? null : Next(Day, Dialogue.HasEntry);
            if (next == lead) return;
            lead = next;
            Dialogue.SetLead(Lead, next);
        }

        internal static string Next(int day, Func<string, bool> has)
        {
            var left = new List<string>();
            void Ask(string id, string place)
            {
                if (!has(id)) left.Add(place);
            }
            if (day == 1 && has("FourOutside"))
            {
                if (!has("ArturTiras") || !has("RosaFio")) left.Add("a casa de Artur e Rosa");
                Ask("NunoCartas", "a de Nuno");
                Ask("RitaCaderno", "a de Rita");
            }
            else if (day == 2 && (has("C11") || has("M05_Voz")))
            {
                Ask("LuanaManha", "a casa dos Batista");
                Ask("SaraGaveta", "a de Sara");
                Ask("LuanaQuadro", "a sala de aula");
            }
            else if (day == 3 && (has("C13") || has("HelenaOnIvo") || has("DudaOnMauro")))
            {
                Ask("IvoBerco", "a casa dos Batista");
                Ask("MauroCaixas", "a dos Neves");
                Ask("IvoDegrau", "a escada do largo");
            }
            if (left.Count == 0) return null;
            return "Olhar de perto " + (left.Count == 1 ? left[0].Replace("a de ", "a casa de ").Replace("a dos ", "a casa dos ")
                : string.Join(", ", left.Take(left.Count - 1)) + " e " + left[left.Count - 1]) + ".";
        }

        internal override CompanionHints.Hint HintFor(string id)
        {
            if (id != Lead) return null;
            Find near = null;
            foreach (Find find in All)
                if (find.Recorded && find.From == find.To && Here(find) && !seen.Contains(find.Id) &&
                    (near == null || Flat(find.Place, Player.position) < Flat(near.Place, Player.position))) near = find;
            return near == null ? null : CompanionHints.Make("256-" + near.Id,
                CompanionHints.Says("Breno", "Gente guarda o que não conta, Nilão. Chão, mesa, cesto. Ali perto tem um lugar que a gente não olhou.")).Toward(near.Place + Vector3.up);
        }

        private void PrepareTalk()
        {
            foreach (var talk in Talks)
            {
                bool Open() => Dialogue.HasEntry(talk.Find) && Day >= talk.From && Day <= talk.To;
                // A resposta acompanha o que o objeto mostrou: possuído, de volta a si ou inocente.
                bool Gone() => talk.Plain != null && Prototype.Campaign.Possessed(Day) == talk.Who && !Campaign.CuredToday;
                bool Back() => talk.Back != null && Prototype.Campaign.Possessed(1) == talk.Who && !Gone();
                Talk(talk.Who, talk.Question, talk.Answer, talk.Record, () => Open() && !Gone() && !Back());
                if (talk.Plain != null) Talk(talk.Who, talk.Question, talk.Plain, talk.Record, () => Open() && Gone(), plain: talk.Plain);
                if (talk.Back != null) Talk(talk.Who, talk.Question, talk.Back, talk.Record, () => Open() && Back());
            }
            foreach (var (who, scold) in Scolds)
                Dialogue.AddMood(who, () => caught.TryGetValue(who, out int day) && Day <= day + 1 ? scold.Later : null);
        }

        // Roteiro automático

        private Find Clue(string who) => Array.Find(All, find => Here(find) && !seen.Contains(find.Id) && Prototype.Campaign.Signals(find.Id, who));

        /// <summary>O gesto que acha um objeto contra esta pessoa hoje, ainda não visto; nulo, não há.</summary>
        internal string Against(string who) => Clue(who)?.Label;

        /// <param name="approach">Leva Nilo até o lugar.</param>
        internal void Examine(string who, Func<Vector3, bool> approach)
        {
            Find find = Clue(who);
            approach(find.Place);
            Open(find);
        }

        /// <summary>Termina o objeto aberto como quem já juntou, puxou ou leu tudo.</summary>
        internal void Finish()
        {
            if (open == null) return;
            Saw(open, Shown(open));
            Dialogue.CloseScreen();
        }

        internal override void Capture(SavedPage page)
        {
            foreach (string id in seen) page.Write("visto_" + id, true);
            foreach (string note in reminded) page.Write("aviso_" + note, true);
            foreach (var (who, day) in caught) page.Write("pego_" + who, day);
        }

        internal override void Restore(SavedPage page)
        {
            seen.Clear();
            reminded.Clear();
            caught.Clear();
            open = null;
            inside = null;
            // O caderno pode ter voltado com um passo já cumprido: o próximo acerto sempre reescreve.
            lead = string.Empty;
            foreach (Find find in All)
            {
                if (page.Is("visto_" + find.Id)) seen.Add(find.Id);
                for (int day = 1; day <= Prototype.Campaign.LastDay + 1; day++)
                    if (find.House != null && page.Is("aviso_" + day + find.House)) reminded.Add(day + find.House);
            }
            foreach (string who in Scolds.Keys)
                if (page.Count("pego_" + who) is var day && day > 0) caught[who] = day;
            foreach (var (find, thing) in made) thing.SetActive(Here(find));
        }
    }
}
