using System;
using System.Collections.Generic;
using Freyja.Environment;
using UnityEngine;
using static Freyja.Prototype.CompanionHints;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// M02 · O caderno aberto: comparar a folha com o registro e atrair o lagarto com uma fruta. Ele come e, de vez em
    /// quando, levanta a cabeça: quem corre, chega pela frente ou anda nessa hora o manda para outro canteiro.
    /// </summary>
    internal sealed class LureMission : CampaignMission
    {
        internal const string Fruit = "Fruta";
        private const string Lead = "M02", Page = "E11", Compared = "M02_Registro";
        internal const string Shelter = "M02_Abrigo", Bill = "M02_Conta", Sighting = "M02_Bote";
        private const float Startle = 2.3f, Distance = 3.4f, Hear = 7f;

        private static readonly Vector3 Middle = new Vector3(379.4f, 18.52f, 28f), Book = new Vector3(369.35f, 2.85f, -41.42f),
            Stall = new Vector3(393f, 8f, -2f);
        private static readonly Vector3[] Beds = { new Vector3(381.6f, 18.52f, 26.9f), new Vector3(375.4f, 18.52f, 28.6f), new Vector3(372.3f, 18.52f, 29f) };

        internal enum Mood { Hidden, Coming, Eating, Watching, Fleeing }

        private readonly Transform[] leaves = new Transform[3];
        private GameObject fruit, alert;
        private Mood mood;
        private int bed;
        private float alarm, until, rest, frights;
        private bool leading, finished, told, fromMauro, fromStall;

        private LizardKeeper Keeper => Scenes.Lizard;
        private LizardPatrol Animal => Keeper.Animal;
        private bool HuntOpen => !finished && Campaign.Day == 1 && !Keeper.Held && !Scenes.HasPlayed(LizardKeeper.Scene);
        private bool Wanted => HuntOpen && Scenes.Events != null &&
            Scenes.Events.LizardGarden != null && Clock.Hour >= CoastalDayNight.DayStart && Clock.Hour < CoastalDayNight.DayEnd;
        internal bool ToCompare => Dialogue.HasEntry(Page) && !Dialogue.HasEntry(Compared);
        internal bool Tempted => mood is Mood.Eating or Mood.Watching;

        internal override MissionMeter? Meter
        {
            get
            {
                if (!leading || fruit == null || !Near(Middle, 12f)) return null;
                string text = mood switch
                {
                    Mood.Eating => "Pode ir, por trás",
                    Mood.Watching => "Parado!",
                    Mood.Coming => "Ele sentiu o cheiro",
                    Mood.Fleeing => "Fugiu para outro canteiro",
                    _ => Near(fruit.transform.position, Distance) ? "Afaste-se da fruta" : "Espere ele sair"
                };
                return new MissionMeter("Item_" + Fruit, text, share: Tempted ? 1f - alarm : -1f);
            }
        }

        protected override void Prepare()
        {
            for (int i = 0; i < Beds.Length; i++) leaves[i] = Put("Canteiro", Ground(Beds[i]), 25f * i - 20f).transform;
            alert = Put("Marcador", Middle, 0f, null, .8f);
            Glow(alert);
            alert.SetActive(false);

            Spot(Book, 1.9f, () => ToCompare ? "Comparar a folha com o registro" : null, Compare).Thing = () => Dialogue.UsePropNear(Book);
            Transform oranges = MissionBoard.Locate("INT-112_caixa_laranjas", Stall);
            Spot(Stall, 2.4f, () => CanCarry ? "Pegar uma fruta da banca" : null, () =>
            {
                fromStall = true;
                TakeFruit("Uma laranja madura. Rita já anotou na conta.");
            }, reaching: true).Thing = () => oranges;
            Spot(() => Player.position, .5f, () => leading && fruit == null && Dialogue.Has(Fruit) && Near(Middle, Distance) ? "Deixar a fruta" : null, Leave, reaching: true).Bait = true;
            MissionSpot pickup = Spot(() => fruit != null ? fruit.transform.position : Vector3.down * 900f, 1.4f,
                () => Tempted || Keeper.Held ? null : "Recolher a fruta", PickUp, reaching: true);
            pickup.Bait = true;
            pickup.Thing = () => fruit != null ? fruit.transform : null;
            Talk("Mauro Neves", "Tem alguma fruta madura?",
                "Leva essa laranja, chefe, imagina. Caiu hoje cedo. Se abrir perto dos canteiros, vai ter companhia. Tem um bicho que sente o cheiro de longe. Ele come a horta toda. Tudo bem.",
                when: () => CanCarry, then: () =>
                {
                    fromMauro = true;
                    TakeFruit("Guardada: fruta madura.");
                });
            PrepareFriends();
        }

        // A fruta abre duas portas, e o barco de mantimentos explica como a notícia chegou ao continente (spec 249).
        private void PrepareFriends()
        {
            Talk("Mauro Neves", "Se a gente precisar de um teto, pode bater na sua casa?",
                "Pode entrar sem bater. A porta fica no trinco. A Elisa vai reclamar do barro e servir figo pros três.", Shelter,
                () => fromMauro && Campaign.Day <= Prototype.Campaign.LastDay);
            Talk("Rita Nogueira", "Peguei uma laranja da banca. Quanto devo?",
                "Já anotei. Laranja, uma. Visitantes, três. Minha mãe viu vocês encharcados e perguntou por que ninguém tinha oferecido a casa. Estou oferecendo. Fica ao lado da padaria.",
                Bill, () => fromStall && !Campaign.IsDead("Joana Nogueira") && Campaign.Day <= Prototype.Campaign.LastDay);
            Talk("Nuno Pires", "Alguém de fora viu o nosso barco?",
                "O barco de mantimentos passou ao largo logo depois da chuva. Da amurada, um deles apontou pro barco de vocês. Isso eu vi. O que eles contam do outro lado, eu não tenho como registrar.",
                Sighting, () => Campaign.Day == 1 && Dialogue.HasEntry("NextBoat"));
            Talk("Nuno Pires", "Como eles souberam que a gente estava aqui?",
                "Eu não mandei recado. No dia em que vocês chegaram, o barco de mantimentos passou ao largo e um tripulante apontou pro barco. Se foi ele que contou, não sei.",
                Sighting, () => Campaign.Day > 1 && Campaign.Police.Present && !Dialogue.HasEntry(Sighting));
        }

        private bool CanCarry => HuntOpen && !Dialogue.Has(Fruit) && fruit == null;

        private void TakeFruit(string notice)
        {
            Dialogue.Give(Fruit, "Fruta madura", notice);
            MissionBoard.Sound("Bolsa");
            Follow();
        }

        private void Compare()
        {
            Dialogue.OpenScreen(new PaperScreen("Manhã da chegada · Dia 1", "Todos os nomes riscados na folha de Artur estão nesta conta.",
                "33 em terra na manhã do Dia 1.", "Trinta da ilha. Três do barco que a tempestade trouxe.", "Caio Marçal, no cais desde cedo.", "Nenhuma partida naquela manhã."));
            Dialogue.Note(Compared, false, "Registro do cais", "Armazém do cais",
                "Na manhã da chegada, Dia 1, o registro contou 33 em terra. Os nomes que Artur riscou na folha estão na conta, inclusive o de Caio. Ninguém partiu naquela manhã.");
        }

        private void Follow()
        {
            if (!leading) return;
            Dialogue.SetLead(Lead, fruit != null
                ? "Esperar longe da fruta e chegar por trás enquanto o lagarto come. Parar quando levantar a cabeça."
                : Dialogue.Has(Fruit) ? "Deixar a fruta entre os canteiros, ao lado da casa dos Neves, e me afastar."
                : told ? "O lagarto foge de quem chega direto. Conseguir uma fruta madura com Mauro ou na banca da venda." : null);
        }

        internal Hint GardenHint
        {
            get
            {
                if (!leading || !Wanted) return null;
                bool carrying = Dialogue.Has(Fruit);
                if (!carrying && fruit == null && !told && !Near(Middle, 12f)) return null;
                Hint hint = HuntHint(mood, carrying, fruit != null, fruit != null && Near(fruit.transform.position, Distance));
                // Sem fruta na mão nem no chão, a própria fala manda à venda.
                return hint == FindFruit ? hint : hint.Toward(HuntSpot);
            }
        }

        private Vector3? HuntSpot() => fruit == null ? Middle
            : mood is Mood.Coming or Mood.Eating or Mood.Watching && Animal != null ? Animal.transform.position + Vector3.up * .2f : fruit.transform.position;

        internal static Hint HuntHint(Mood state, bool carrying, bool placed, bool close)
        {
            if (!placed) return carrying ? PlaceFruit : FindFruit;
            return state switch
            {
                Mood.Coming => Coming,
                Mood.Eating => Approach,
                Mood.Watching => Freeze,
                Mood.Fleeing => Fled,
                _ => close ? BackAway : Wait
            };
        }

        private static readonly Hint FindFruit = Make("M02-fruta", Says(Breno, "Pede uma fruta pro Mauro ou pega uma na banca da venda."),
            Says(Breno, "Com uma fruta do Mauro eu aposto que ele sai do canteiro."),
            Says(Lara, "E se a gente desse uma olhada na banca de frutas?"));
        private static readonly Hint PlaceFruit = Make("M02-isca", Says(Lara, "Deixa a fruta na horta dos Neves e dá uns passos pra trás."),
            Says(Breno, "Põe a fruta entre os canteiros dos Neves, Nilão."),
            Says(Lara, "Vai deixar a fruta lá ou esperar ela virar suco na bolsa?"));
        private static readonly Hint BackAway = Make("M02-afastar", Says(Breno, "Afasta mais um pouco da fruta, sem correr."),
            Says(Lara, "Dá espaço, gênio. Ele tá de olho na fruta."),
            Says(Breno, "Daqui ele sente o cheiro da gente também. Mais pra trás."));
        private static readonly Hint Wait = Make("M02-espera", Says(Lara, "Espera aí. Deixa ele sair do canteiro."),
            Says(Breno, "Agora espera. Eu sei, também tô com fome."),
            Says(Lara, "A fruta tá lá. Vamos ver quanto tempo ele aguenta."));
        private static readonly Hint Coming = Make("M02-cheiro", Says(Lara, "Espera ele começar a comer antes de chegar perto."),
            Says(Breno, "Ele vem vindo! Espera, Nilão. Deixa ele dar uma mordida."),
            Says(Lara, "Olha o focinho dele. Já sentiu o cheiro."));
        private static readonly Hint Approach = Make("M02-comendo", Says(Breno, "Vai por trás, andando. Se ele olhar, para."),
            Says(Lara, "Ele tá comendo. Agora, por trás, sem correr."),
            Says(Breno, "Vai devagar. Bicho escuta corrida. E barriga roncando."));
        private static readonly Hint Freeze = Make("M02-alerta", Says(Lara, "Fica parado até ele voltar a comer."),
            Says(Breno, "Parado, Nilão! Ele levantou a cabeça."),
            Says(Lara, "Ele tá olhando. Vira estátua."));
        private static readonly Hint Fled = Make("M02-fuga", Says(Breno, "Afasta da fruta e espera ele voltar. Nada de correr."),
            Says(Lara, "Fugiu! Deixa a fruta lá e dá espaço pra ele voltar."),
            Says(Breno, "Ele mudou de canteiro. A fruta ainda tá lá."));

        // A isca

        private void Leave()
        {
            Dialogue.Take(Fruit);
            Vector3 ahead = Player.position + Player.forward * .55f;
            fruit = Put(Fruit, Ground(ahead), 30f);
            MissionBoard.Sound("Bolsa");
            Dialogue.Tell("Agora, longe e em silêncio.");
            until = Time.time + 1.2f;
            Follow();
        }

        private void PickUp()
        {
            Destroy(fruit);
            fruit = null;
            Dialogue.Give(Fruit, "Fruta madura", "Fruta recolhida.");
            if (mood == Mood.Coming) Hide(bed, 1.6f);
            Follow();
        }

        private void Update()
        {
            if (leading && Keeper.Held) FinishHunt();
            if (finished || Board.Paused || Scenes.IsPlaying || Animal == null) return;
            if (Wanted != leading)
            {
                if (leading) FinishHunt();
                else Begin();
            }
            if (!leading) return;
            float reach = Flat(Player.position, Animal.transform.position);
            float pace = PlayerPace;
            switch (mood)
            {
                case Mood.Hidden:
                    Rustle();
                    if (Near(Animal.transform.position, Startle)) Flee(fruit == null);
                    else if (fruit != null && Time.time >= until && !Near(fruit.transform.position, Distance))
                    {
                        mood = Mood.Coming;
                        Vector3 side = Animal.transform.position - fruit.transform.position;
                        side.y = 0f;
                        Animal.Lead(Ground(fruit.transform.position + side.normalized * .3f), 1.5f);
                    }
                    break;
                case Mood.Coming:
                    if (fruit == null) break;
                    if (reach < Startle || reach < Hear && pace > 1.2f) Flee(false);
                    else if (Animal.Arrived) Eat();
                    break;
                case Mood.Eating:
                case Mood.Watching:
                    Dine(reach, pace);
                    break;
                case Mood.Fleeing:
                    if (Animal.Arrived)
                    {
                        mood = Mood.Hidden;
                        until = Time.time + 2.2f;
                    }
                    break;
            }
            alert.SetActive(mood == Mood.Watching);
            if (alert.activeSelf)
                alert.transform.SetPositionAndRotation(Animal.transform.position + Vector3.up * (.5f + .06f * Mathf.Sin(Time.time * 12f)), Quaternion.Euler(0f, Time.time * 180f, 0f));
        }

        // Passo normal: 1. Correndo: 1,8.
        private float PlayerPace
        {
            get
            {
                if (motor == null) motor = Player.GetComponent<CaisPlayerController>();
                return motor != null ? motor.GroundSpeed / Mathf.Max(.1f, motor.MoveSpeed) : 0f;
            }
        }
        private CaisPlayerController motor;

        private void Eat()
        {
            mood = Mood.Eating;
            until = Time.time + UnityEngine.Random.Range(1.1f, 2f);
            Animal.Gaze(fruit.transform.position - Animal.transform.position);
        }

        private void Dine(float reach, float pace)
        {
            bool watching = mood == Mood.Watching;
            Vector3 way = Player.position - Animal.transform.position;
            way.y = 0f;
            bool ahead = Vector3.Dot(way.normalized, Animal.transform.forward) > .35f;
            float fright = 0f;
            if (reach < Hear && pace > 1.2f) fright = 3.4f;
            else if (watching && reach < 6f && pace > .15f && Time.time > rest) fright = 1.9f;
            else if (!watching && ahead && reach < 3f && pace > .15f) fright = 1.1f;
            alarm = Mathf.Clamp01(alarm + (fright > 0f ? fright : -.3f) * Time.deltaTime);
            if (alarm >= 1f)
            {
                Flee(false);
                return;
            }
            if (Time.time < until) return;
            if (watching)
            {
                Eat();
                return;
            }
            mood = Mood.Watching;
            until = Time.time + 1.4f;
            // Um instante de folga para parar o passo.
            rest = Time.time + .3f;
            Animal.Gaze(Quaternion.Euler(0f, UnityEngine.Random.Range(-70f, 70f), 0f) * Animal.transform.forward);
            MissionBoard.Sound("Lagarto_Alerta", .6f);
        }

        private void Flee(bool baitless)
        {
            alarm = 0f;
            int far = bed;
            float best = -1f;
            for (int i = 0; i < Beds.Length; i++)
                if (i != bed && Flat(Beds[i], Player.position) > best)
                {
                    best = Flat(Beds[i], Player.position);
                    far = i;
                }
            Hide(far, 4.6f);
            mood = Mood.Fleeing;
            MissionBoard.Sound("Lagarto_Fuga", .7f);
            MissionBurst.Dust(Animal.transform.position + Vector3.up * .1f, 8);
            if (baitless)
            {
                told = true;
                Dialogue.Tell(Dialogue.Has(Fruit) ? "Arisco. Com a fruta no chão, ele vem sozinho." : ++frights > 1f ? "De novo. Ele só fica quieto quando come." : "Fugiu para outro canteiro. Assim eu não chego perto.");
                Follow();
            }
            else Dialogue.Tell("Assustou. A fruta ainda está lá: ele volta.");
        }

        private void Hide(int index, float speed)
        {
            bed = index;
            mood = Mood.Hidden;
            until = Time.time + 1.5f;
            Animal.Lead(Ground(Beds[index]), speed);
        }

        private void Rustle()
        {
            if (!Near(Beds[bed], 12f)) return;
            float beat = Mathf.Max(0f, Mathf.Sin(Time.time * 2.1f) - .72f) * 3.5f;
            leaves[bed].localScale = new Vector3(1f + .05f * beat * Mathf.Sin(Time.time * 38f), 1f + .08f * beat * Mathf.Sin(Time.time * 31f), 1f);
        }

        private void Begin()
        {
            leading = true;
            bed = 0;
            mood = Mood.Hidden;
            Keeper.Shy = () => leading && !Tempted;
            Animal.LeadFrom(Ground(Beds[0]));
            Follow();
        }

        internal void FinishHunt()
        {
            if (finished) return;
            finished = true;
            Dialogue.CloseLead(Lead);
            if (!leading) return;
            leading = false;
            alert.SetActive(false);
            if (fruit != null) Destroy(fruit);
            fruit = null;
            if (Keeper.Held) Board.Win("O lagarto veio", "Ele sossegou na sua mão", Player.position + Vector3.up * .6f);
            else
            {
                Keeper.Shy = null;
                Animal.Release();
            }
        }

        internal override void Capture(SavedPage page)
        {
            page.Write("acabou", finished);
            page.Write("contou", told);
            page.Write("mauro", fromMauro);
            page.Write("banca", fromStall);
            page.Write("isca", fruit != null);
        }

        /// <summary>A fruta que estava no chão volta à bolsa, e o lagarto ao primeiro canteiro.</summary>
        internal override void Restore(SavedPage page)
        {
            finished = page.Is("acabou");
            told = page.Is("contou");
            fromMauro = page.Is("mauro");
            fromStall = page.Is("banca");
            if (page.Is("isca") && !Dialogue.Has(Fruit)) Dialogue.Inventory.Give(Fruit, "Fruta madura", "Horta");
        }

        internal override IEnumerable<(string Name, Action Go)> Rehearsals
        {
            get { yield return ("M02: fruta na bolsa", () => { if (CanCarry) TakeFruit("Guardada: fruta madura."); }); }
        }
    }
}
