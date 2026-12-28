using System;
using System.Collections.Generic;
using Freyja.Environment;
using UnityEngine;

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

        private enum Mood { Hidden, Coming, Eating, Watching, Fleeing }

        private readonly Transform[] leaves = new Transform[3];
        private GameObject fruit, alert;
        private Mood mood;
        private int bed;
        private float alarm, until, rest, frights;
        private bool leading, told, fromMauro, fromStall;

        private LizardKeeper Keeper => Scenes.Lizard;
        private LizardPatrol Animal => Keeper.Animal;
        private bool Wanted => Campaign.Day == 1 && !Keeper.Held && !Scenes.HasPlayed(LizardKeeper.Scene) && Scenes.Events != null &&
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
            Spot(() => Player.position, .5f, () => leading && fruit == null && Dialogue.Has(Fruit) && Near(Middle, 3.4f) ? "Deixar a fruta" : null, Leave, reaching: true);
            Spot(() => fruit != null ? fruit.transform.position : Vector3.down * 900f, 1.4f, () => Tempted || Keeper.Held ? null : "Recolher a fruta", PickUp, reaching: true)
                .Thing = () => fruit != null ? fruit.transform : null;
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
            Talk("Nuno Pires", "Alguém de fora viu o nosso bote?",
                "O barco de mantimentos passou ao largo logo depois da chuva. Da amurada, um deles apontou pro bote de vocês. Isso eu vi. O que eles contam do outro lado, eu não tenho como registrar.",
                Sighting, () => Campaign.Day == 1 && Dialogue.HasEntry("NextBoat"));
            Talk("Nuno Pires", "Como eles souberam que a gente estava aqui?",
                "Eu não mandei recado. No dia em que vocês chegaram, o barco de mantimentos passou ao largo e um tripulante apontou pro bote. Se foi ele que contou, não sei.",
                Sighting, () => Campaign.Day > 1 && Campaign.Police.Present && !Dialogue.HasEntry(Sighting));
        }

        private bool CanCarry => Campaign.Day == 1 && !Dialogue.Has(Fruit) && fruit == null && !Scenes.HasPlayed(LizardKeeper.Scene);

        private void TakeFruit(string notice)
        {
            Dialogue.Give(Fruit, "Fruta madura", notice);
            MissionBoard.Sound("Bolsa");
            Follow();
        }

        private void Compare()
        {
            Dialogue.OpenScreen(new PaperScreen("Registro de hoje", "Todos os nomes riscados na folha de Artur estão nesta conta.",
                "Em terra, de manhã: 33.", "Trinta da ilha. Três do bote que a tempestade trouxe.", "Caio Marçal, no cais desde cedo.", "Partidas de hoje: nenhuma."));
            Dialogue.Note(Compared, false, "Registro do cais", "Armazém do cais",
                "O registro conta em terra, hoje, a gente que Artur riscou na folha. Caio é um deles. Ninguém partiu.");
        }

        private void Follow()
        {
            if (!leading)
            {
                if (Scenes.HasPlayed(LizardKeeper.Scene) || Campaign.Day != 1) Dialogue.SetLead(Lead, null);
                return;
            }
            Dialogue.SetLead(Lead, fruit != null || Dialogue.Has(Fruit)
                ? "Deixar a fruta entre os canteiros, ao lado da casa dos Neves, e chegar por trás enquanto o lagarto come."
                : told ? "O lagarto foge de quem chega direto. Conseguir uma fruta madura com Mauro ou na banca da venda." : null);
        }

        internal override CompanionHints.Hint HintFor(string lead) => lead != Lead ? null : fruit != null || Dialogue.Has(Fruit)
            ? CompanionHints.Make("M02-isca", CompanionHints.Says("Lara", "Larga a fruta no meio dos canteiros e sai. Ele levantou a cabeça? Vira estátua."),
                CompanionHints.Says("Breno", "Por trás e andando. Bicho escuta corrida. E barriga roncando. Eu fico aqui."))
            : CompanionHints.Make("M02-fruta", CompanionHints.Says("Breno", "Ele foge da gente, não de comida. Respeito. O Mauro tem fruta, a venda também."),
                CompanionHints.Says("Lara", "A mordida naquela fruta diz do que ele gosta. Bicho mais sincero que a vila."));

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
            if (Board.Paused || Scenes.IsPlaying || Animal == null) return;
            if (Wanted != leading)
            {
                if (leading) Stop();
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

        private void Stop()
        {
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
            Follow();
        }

        internal override IEnumerable<(string Name, Action Go)> Rehearsals
        {
            get { yield return ("M02: fruta na bolsa", () => { if (CanCarry) TakeFruit("Guardada: fruta madura."); }); }
        }
    }
}
