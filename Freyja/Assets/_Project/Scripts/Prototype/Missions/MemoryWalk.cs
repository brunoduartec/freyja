using System;
using System.Collections.Generic;
using System.Linq;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// A tarde depois da cura (spec 259): quem voltou a si vai com Nilo ao lugar da lembrança que não era sua, e os dois
    /// olham juntos o que ficou lá. Dá uma palavra da aba Ilha e mais uma casa para a festa. Não fazer não custa nada.
    /// </summary>
    internal sealed class MemoryWalk : CampaignMission
    {
        internal const string Ask = "Vamos procurar o lugar dessa lembrança?";
        private const string Lead = "Passeio";
        internal const float LastStart = 17f, Curfew = 17.5f;
        private const float Gap = 2.8f, Slack = .7f, TopSpeed = 6.8f, Arrival = 7f, Lost = 24f, StepSeconds = .1f;

        internal sealed class Trip
        {
            internal Vector3 Place;
            internal string Where, Model, Title, Source;
            internal float Scale = 1f;
            internal HouseSearch.Look Look;
        }

        internal static readonly Trip[] Trips =
        {
            new()
            {
                Place = new Vector3(364.6f, 1.52f, -51.9f), Where = "o píer", Model = "Etiqueta", Title = "A mulher da mala", Source = "Etiqueta de mala", Scale = 1.4f,
                Look = new()
                {
                    First = "Uma etiqueta de mala, presa entre duas tábuas do píer. O nome apagou.",
                    Then = "No verso, a lápis, um lagarto e uma letra só: M.",
                    Note = "Achamos uma etiqueta de mala entre as tábuas do píer. No verso, um lagarto e a letra M. A mulher da lembrança chegou mesmo por aqui."
                }
            },
            new()
            {
                Place = new Vector3(410.9f, 10.3f, 9.2f), Where = "a cisterna", Model = "Pedra_Redonda", Title = "A noite da vasilha", Source = "Pedra da cisterna",
                Look = new()
                {
                    First = "Uma pedra chata, com um círculo gasto em cima. Alguma coisa ficou muito tempo apoiada ali.",
                    Then = "Embaixo, riscado à faca: “Devolvam”.",
                    Note = "Junto da cisterna há uma pedra com a marca redonda de uma vasilha. Embaixo, alguém riscou “Devolvam”. Quem cuidava da água pediu de volta o que levaram."
                }
            },
            new()
            {
                Place = new Vector3(401.3f, 7.04f, -4.4f), Where = "o largo", Model = "Papel_Dobrado", Title = "A mesa onde ninguém sentou", Source = "Papel dos lugares",
                Look = new()
                {
                    First = "Um papel velho, dobrado, enfiado debaixo do banco do largo.",
                    Then = "Dez casas desenhadas em volta de uma mesa só. Embaixo: “Quem chegar primeiro espera os outros”.",
                    Note = "Debaixo do banco do largo havia um desenho: dez casas em volta de uma mesa só, e “quem chegar primeiro espera os outros”. A mesa da lembrança era aqui."
                }
            }
        };

        /// <summary>Ao sair, ao chegar e depois de olhar. Cabem numa legenda.</summary>
        internal static readonly IReadOnlyDictionary<string, string[]> Voices = new Dictionary<string, string[]>
        {
            ["Artur Marçal"] = new[] { "Vamos. Você na frente, visitante. Eu não vou contar os passos.", "Foi aqui. Eu sei sem ter estado. Olha entre as tábuas.", "M. … Alguém devia ter respondido o bom-dia dela." },
            ["Rosa Marçal"] = new[] { "Vamos logo, criatura, antes que eu pense duas vezes.", "É esse chão. Eu senti esse chão no pé. Procura nas tábuas.", "Ela chegou sozinha, e a gente cochichando. Que vergonha." },
            ["Nuno Pires"] = new[] { "Vamos, seu Nilo. Tecnicamente, é uma vistoria.", "Era este cais. Confere comigo entre as tábuas.", "Uma bagagem sem registro. Vou registrar hoje." },
            ["Rita Nogueira"] = new[] { "Vou. Dez minutos. Anotado.", "É aqui. Olha entre as tábuas, que eu já olhei o resto.", "M. Falta o resto do nome. Agora eu não durmo, zero compras." },
            ["Luana Batista"] = new[] { "Vamos. Se eu parar no caminho, espera eu dizer por quê.", "Era aqui. A vasilha ficava perto do chão. Procura comigo.", "“Devolvam.” Essa palavra eu gritei. E não era minha." },
            ["Ivo Batista"] = new[] { "Vamos, menino. Devagar, que os degraus são meus amigos.", "A mesa ia daqui até ali. Dá uma olhada debaixo do banco.", "Dez casas! Ela desenhou a minha também. Essa me pegou." }
        };

        private readonly bool[] walked = new bool[Prototype.Campaign.LastDay];
        private readonly Dictionary<int, GameObject> things = new Dictionary<int, GameObject>();
        private readonly CompanionTrail trail = new CompanionTrail();
        private NpcActivityController host;
        private IslandWaypointWalker walker;
        private string person;
        private int trip = -1;
        private bool there, moving;
        private float nextStep, nextLead;

        /// <summary>Nilo foi com a pessoa daquele dia ao lugar da lembrança.</summary>
        internal bool Walked(int day) => day > 0 && day <= walked.Length && walked[day - 1];

        // Os dois do continente não cortam o passeio no lugar em que ele acaba.
        internal override QuietZone? Quiet => trip >= 0 && Near(Trips[trip].Place, 14f) ? new QuietZone(Trips[trip].Place, 12f, true) : (QuietZone?)null;

        private bool InTime(float until) => Campaign.Day <= Prototype.Campaign.LastDay && Clock.Hour >= CoastalDayNight.DayStart && Clock.Hour < until;

        private bool Cured(int day) => Scenes.HasPlayed(Prototype.Campaign.Cure(day));

        private bool Offers(int day, string name) => trip < 0 && !walked[day - 1] && Prototype.Campaign.Possessed(day) == name && Cured(day) &&
            Dialogue.HasEntry(MemoryVoices.Record(day, true)) && !Campaign.Owes(name) && InTime(LastStart);

        protected override void Prepare()
        {
            for (int day = 1; day <= Trips.Length; day++)
            {
                int index = day - 1;
                foreach (string name in Voices.Keys)
                {
                    if (day == 1 ? Array.IndexOf(Prototype.Campaign.Suspects, name) < 0 : Prototype.Campaign.Possessed(day) != name) continue;
                    Talk(name, Ask, "", null, () => Offers(index + 1, name), instead: () => Begin(index, name));
                }
                GameObject thing = Put(Trips[index].Model, Ground(Trips[index].Place), 35f, null, Trips[index].Scale);
                things[index] = thing;
                thing.SetActive(false);
                Spot(() => thing.transform.position, 2.2f, () => trip == index && there ? "Olhar juntos" : null, () => Look(index), reaching: true)
                    .Thing = () => thing.transform;
            }
        }

        private void Begin(int index, string name)
        {
            Animator model = Dialogue.ResidentModel(name);
            NpcActivityController routine = model != null ? model.GetComponentInParent<NpcActivityController>() : null;
            if (routine == null || !routine.TryGetComponent(out IslandWaypointWalker feet)) return;
            // A chuva já cuida dele: fica para quando passar.
            if (routine.Suspended)
            {
                Dialogue.Tell("Agora não dá. Melhor esperar a chuva passar.");
                return;
            }
            host = routine;
            walker = feet;
            person = name;
            trip = index;
            there = moving = false;
            trail.Clear();
            host.Suspend("lembrança");
            things[index].SetActive(true);
            Scenes.Voice.Say(First, Voices[name][0]);
            Follow();
        }

        private string First => person.Split(' ')[0];

        private void Look(int index)
        {
            Trip place = Trips[index];
            bool seen = false;
            var screen = new LookScreen(things[index].transform, true, things[index].transform.position, Player.position, place.Look, () =>
            {
                seen = true;
                MissionBoard.Sound("Lapis_Escrever", .6f);
                Dialogue.Note("passeio_" + (index + 1), false, place.Source, char.ToUpper(place.Where[2]) + place.Where.Substring(3), place.Look.Note);
            });
            Action loose = screen.Closed;
            screen.Closed = () =>
            {
                loose?.Invoke();
                if (!seen || trip != index) return;
                walked[index] = true;
                Board.Win(place.Title, First + " lembra com você", place.Place);
                Scenes.Voice.Say(First, Voices[person][2]);
                End();
            };
            MissionBoard.Sound("Item_Pano", .5f);
            Dialogue.OpenScreen(screen);
        }

        private void End(string notice = null)
        {
            if (trip < 0) return;
            if (!walked[trip]) things[trip].SetActive(false);
            trip = -1;
            if (host != null)
            {
                if (walker != null) walker.EndFollowing();
                host.EndSuspension();
            }
            host = null;
            walker = null;
            if (notice != null) Dialogue.Tell(notice);
            Follow();
        }

        private void Update()
        {
            if (Time.unscaledTime >= nextLead)
            {
                nextLead = Time.unscaledTime + .5f;
                Follow();
            }
            if (trip < 0) return;
            if (!InTime(Curfew) || host == null || !host.gameObject.activeInHierarchy)
            {
                End(Scenes.Free ? "Está ficando tarde. A lembrança fica para outro dia." : null);
                return;
            }
            if (Time.time < nextStep) return;
            nextStep = Time.time + StepSeconds;
            if (!host.Suspended) host.Suspend("lembrança");
            // Termina de soltar o que tinha nas mãos antes de andar.
            if (host.TryGetComponent(out NpcAnimationDriver motion) && motion.IsPerformingAction ||
                host.CurrentActivitySnapshot?.HasResidualOwnership == true) return;
            walker.BeginFollowing(55);
            if (Board.Paused || Scenes.Staged || Dialogue.Partner == host.transform)
            {
                walker.Halt();
                return;
            }
            Walk();
            if (there || !Near(Trips[trip].Place, Arrival) || Flat(host.transform.position, Player.position) > Arrival) return;
            there = true;
            Scenes.Voice.Say(First, Voices[person][1]);
            Follow();
        }

        // Por onde Nilo passou, atrás de Lara e Breno. Se ficar longe demais e fora da tela, alcança os três.
        private void Walk()
        {
            Vector3 nilo = Player.position, here = host.transform.position;
            trail.Record(nilo);
            float gap = Flat(here, nilo);
            moving = gap > Gap + (moving ? 0f : Slack) || Mathf.Abs(here.y - nilo.y) > 1.4f;
            if (!moving)
            {
                walker.Halt();
                return;
            }
            Vector3 goal = trail.Behind(nilo, Gap, out Vector3 behind, out Vector3 heading) ? behind : nilo;
            if (gap > Lost && !InSight(here) && !InSight(goal) &&
                walker.PlaceAt(goal, Quaternion.LookRotation(heading.sqrMagnitude > .01f ? heading : Vector3.forward))) return;
            walker.Steer(goal, Mathf.Clamp(1.6f + 1.4f * (gap - Gap), 1.6f, TopSpeed), true);
        }

        private static bool InSight(Vector3 feet)
        {
            Camera view = Camera.main;
            if (view == null) return false;
            Vector3 at = view.WorldToViewportPoint(feet + Vector3.up);
            return at.z > 0f && at.x > -.05f && at.x < 1.05f && at.y > -.05f && at.y < 1.1f;
        }

        private void Follow()
        {
            string next = null;
            if (trip >= 0) next = there ? "Olhar com " + First + " o que ficou ali." : $"Ir com {First} até {Trips[trip].Where}. A lembrança é de lá.";
            else if (InTime(LastStart) && !Scenes.AtNight)
                for (int day = Campaign.Day; day >= 1 && next == null; day--)
                {
                    string name = Prototype.Campaign.Possessed(day);
                    if (walked[day - 1] || !Cured(day) || Campaign.Owes(name)) continue;
                    next = Dialogue.HasEntry(MemoryVoices.Record(day, true)) ? $"Chamar {name.Split(' ')[0]} para procurar o lugar da lembrança, antes das 17h."
                        : $"Perguntar a {name.Split(' ')[0]} se ficou alguma lembrança daquele dia.";
                }
            Dialogue.SetLead(Lead, next);
        }

        internal override CompanionHints.Hint HintFor(string lead) => lead != Lead ? null : CompanionHints.Make("Passeio",
            CompanionHints.Says("Lara", "Quem voltou lembra de coisa que não viveu. Pergunta, gênio."),
            CompanionHints.Says("Breno", "Leva a pessoa até lá, Nilão. Junto é mais fácil lembrar.")).Toward(() => trip >= 0 ? Trips[trip].Place + Vector3.up : (Vector3?)null);

        internal override void Capture(SavedPage page)
        {
            for (int i = 0; i < walked.Length; i++) page.Write("foi" + i, walked[i]);
        }

        /// <summary>Um passeio em andamento recomeça da conversa.</summary>
        internal override void Restore(SavedPage page)
        {
            End();
            for (int i = 0; i < walked.Length; i++)
            {
                walked[i] = page.Is("foi" + i);
                things[i].SetActive(walked[i]);
            }
        }

        internal override IEnumerable<(string Name, Action Go)> Rehearsals
        {
            get
            {
                yield return ("Passeio: começar o do dia", () =>
                {
                    string name = Prototype.Campaign.Possessed(Mathf.Min(Campaign.Day, Prototype.Campaign.LastDay));
                    if (trip < 0) Begin(Mathf.Min(Campaign.Day, Prototype.Campaign.LastDay) - 1, name);
                });
            }
        }
    }
}
