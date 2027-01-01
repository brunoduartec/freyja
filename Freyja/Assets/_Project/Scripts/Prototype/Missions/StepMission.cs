using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Freyja.Prototype.Cinematics;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// M01 · Trinta e três: três pedras soltas do degrau de Ivo, cada uma no vão do seu formato, e a cunha que está
    /// com Mauro para travar a última.
    /// </summary>
    internal sealed class StepMission : CampaignMission
    {
        internal const string Wedge = "Cunha", Shortcut = "M01_Atalho";
        private const string Lead = "M01_Degrau", Ribbon = "M01_Tira", Task = "Posso ajudar com o degrau?";
        private const float Reach = 1.35f, Astray = 16f;
        private static readonly Vector3 Step = new Vector3(405.5f, 6.97f, 2.15f);

        internal enum Shape { Triangular, Quadrada, Redonda }

        private sealed class Stone
        {
            internal Shape Shape;
            internal Vector3 Rest;
            internal Transform Body;
            internal bool Set;
        }

        // O modelo espelha em X: o vão triangular fica à direita.
        private static readonly (Shape Shape, float X)[] Gaps = { (Shape.Redonda, -.72f), (Shape.Quadrada, 0f), (Shape.Triangular, .72f) };
        private readonly Stone[] stones =
        {
            new Stone { Shape = Shape.Triangular, Rest = new Vector3(408.8f, 7f, .4f) },
            new Stone { Shape = Shape.Quadrada, Rest = new Vector3(403.9f, 7f, -.8f) },
            new Stone { Shape = Shape.Redonda, Rest = new Vector3(400.9f, 7f, 1.2f) }
        };

        private Stone held;
        private bool asked, firm, busy;
        private float nextCheck;

        internal bool Firm => firm;
        /// <summary>Falta a cunha, e Nilo já sabe que ela está com Mauro.</summary>
        internal bool SeekingWedge => asked && !firm && !Dialogue.Has(Wedge) && !Campaign.IsDead("Mauro Neves");
        internal bool Holding => held != null;
        private int Placed => stones.Count(stone => stone.Set);
        internal static bool Fits(Shape stone, int gap) => Gaps[gap].Shape == stone;
        private static Vector3 Gap(int index) => Step + new Vector3(Gaps[index].X, .26f, 0f);

        // Com uma pedra na mão, ninguém interroga Nilo ao pé da escadaria.
        internal override QuietZone? Quiet => firm || !Near(Step, 12f) || !Holding && Placed == 0 ? (QuietZone?)null : new QuietZone(Step, 8f, Holding);

        protected override void Prepare()
        {
            GameObject step = Put("Degrau", Step);
            step.AddComponent<BoxCollider>();
            foreach (Stone each in stones)
            {
                Stone stone = each;
                stone.Rest = Ground(stone.Rest);
                stone.Body = Put("Pedra_" + stone.Shape, stone.Rest, 25f).transform;
                Spot(() => stone.Body.position, 1.7f, () => held == null && !busy && !stone.Set && !Board.Get<VoiceMission>().Listening ? $"Pegar a pedra {stone.Shape.ToString().ToLowerInvariant()}" : null, () => Lift(stone), reaching: true).Thing = () => stone.Body;
            }
            for (int i = 0; i < Gaps.Length; i++)
            {
                int gap = i;
                Spot(Gap(i) + Vector3.up * .2f, Reach, () => busy || held == null || stones.Any(stone => stone.Set && stone.Shape == Gaps[gap].Shape) ? null
                    : $"Encaixar no vão {Gaps[gap].Shape.ToString().ToLowerInvariant().Replace("quadrada", "quadrado").Replace("redonda", "redondo")}", () => StartCoroutine(Try(gap)), reaching: true).Thing = () => step.transform;
            }
            Spot(Step + Vector3.up * .3f, 1.7f, () => !firm && !busy && Placed == Gaps.Length ? Dialogue.Has(Wedge) ? "Travar com a cunha" : "Examinar o degrau" : null, Lock, reaching: true).Thing = () => step.transform;

            Talk("Ivo Batista", Task,
                "Pode, menino. São três pedras, e cada uma só aceita o vão dela. Pedra é teimosa, puxou a Helena. A cunha que trava a última tá com o Mauro, na horta. Sem ela, o degrau volta a dançar. E dança mal.", null,
                () => Campaign.Day <= Prototype.Campaign.LastDay && !firm && !Dialogue.Has(Wedge), () =>
                {
                    asked = true;
                    Follow();
                }, plain: "Pode. São três pedras, e cada uma só aceita o vão dela. A cunha que trava a última está com Mauro, na horta. Sem ela, o degrau volta a dançar.");
            Talk("Ivo Batista", Task,
                "Você trouxe a cunha! São três pedras, menino, e cada uma só aceita o vão dela. A cunha entra por último, que nem convidado importante.", null,
                () => Campaign.Day <= Prototype.Campaign.LastDay && !firm && Dialogue.Has(Wedge), () =>
                {
                    asked = true;
                    Follow();
                }, plain: "São três pedras, e cada uma só aceita o vão dela. A cunha entra por último.");
            Talk("Mauro Neves", "Ivo deixou alguma coisa com você?",
                "A cunha dele. Calcei o portão com ela e ia devolver no dia seguinte. Faz um tempinho. Leva, chefe, sem isso a última pedra dele não para no lugar. Fala que foi sem querer. Tudo bem?", null,
                () => !Campaign.IsDead("Mauro Neves") && !firm && !Dialogue.Has(Wedge), () =>
                {
                    Dialogue.Give(Wedge, "Cunha de Ivo", "Madeira dura, gasta de um lado só.");
                    Follow();
                });
            Kept(Wedge, "Cunha de Ivo", "Pegar a cunha de Ivo", new Vector3(376.85f, 19.475f, 32.40f), 70f, "Madeira dura, gasta de um lado só.",
                () => Known, () => firm, Follow);
            Talk("Ivo Batista", "E essa tira na sua manga?",
                "Bonita, né? Presente. Prenderam enquanto eu assentava pedra. Quem usa a tira já foi escolhido. A vila inteira viu antes de mim. A Rita tava na reunião, menino, se quer saber como foi.", Ribbon,
                () => firm && Campaign.Day <= Prototype.Campaign.LastDay, Follow,
                plain: "Prenderam enquanto eu assentava pedra. Quem usa a tira já foi escolhido. A vila inteira viu antes de mim. A Rita tava na reunião.");
            Talk("Ivo Batista", "Dá pra subir do cais sem passar pelo largo?",
                "Quase. Da praia sai uma subida por trás da padaria. Firmei aquelas pedras quando a Helena passou a andar mais devagar. Quem sobe direto do cais nem repara nela.",
                Shortcut, () => firm && !Dialogue.HasEntry(Shortcut) && Campaign.Day <= Prototype.Campaign.LastDay, () =>
                {
                    Dialogue.Reveal("Praia");
                    Dialogue.Reveal("Padaria");
                });
        }

        private void Lift(Stone stone)
        {
            held = stone;
            MissionBoard.Sound("Pedra_Solta", .6f);
            stone.Body.SetParent(Player, true);
            stone.Body.localPosition = new Vector3(0f, .92f, .40f);
            stone.Body.localRotation = Quaternion.identity;
        }

        private static Vector3 Home(Stone stone, int gap) =>
            Gap(gap) + Vector3.up * (.045f - stone.Body.GetComponentInChildren<Renderer>().bounds.size.y);

        private static void PutWedge() => Put(Wedge, Step + new Vector3(.36f, .22f, -.30f), 180f);

        internal override void Capture(SavedPage page)
        {
            page.Write("pediu", asked);
            page.Write("firme", firm);
            foreach (Stone stone in stones) page.Write(stone.Shape.ToString(), stone.Set);
        }

        /// <summary>A pedra que estava na mão volta para perto do degrau.</summary>
        internal override void Restore(SavedPage page)
        {
            asked = page.Is("pediu");
            firm = page.Is("firme");
            foreach (Stone stone in stones)
            {
                if (!page.Is(stone.Shape.ToString())) continue;
                stone.Set = true;
                stone.Body.rotation = Quaternion.identity;
                stone.Body.position = Home(stone, Array.FindIndex(Gaps, gap => gap.Shape == stone.Shape));
            }
            if (firm) PutWedge();
        }

        private IEnumerator Try(int gap)
        {
            busy = true;
            Stone stone = held;
            bool fits = Fits(stone.Shape, gap);
            Vector3 from = stone.Body.position, over = Gap(gap) + Vector3.up * .28f;
            stone.Body.SetParent(null, true);
            Quaternion turned = stone.Body.rotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / .35f)
            {
                stone.Body.SetPositionAndRotation(Vector3.Lerp(from, over, Mathf.SmoothStep(0f, 1f, t)), Quaternion.Slerp(turned, Quaternion.identity, t));
                yield return null;
            }
            if (fits)
            {
                // Só a face de cima fica à vista, rente à laje.
                Vector3 home = Home(stone, gap);
                for (float t = 0f; t < 1f; t += Time.deltaTime / .14f)
                {
                    stone.Body.position = Vector3.Lerp(over, home, t * t);
                    yield return null;
                }
                stone.Body.position = home;
                stone.Set = true;
                held = null;
                MissionBoard.Sound("Pedra_Encaixe");
                MissionBurst.Dust(home, 10);
                if (Placed == Gaps.Length) Dialogue.Tell(Dialogue.Has(Wedge) ? "As três estão no lugar. Falta a cunha." : "As três estão no lugar, mas a última balança. Falta a cunha de Ivo.");
                else Dialogue.Tell(Placed == 1 ? "Entrou certinho. Faltam duas." : "Entrou certinho. Falta uma.");
            }
            else
            {
                MissionBoard.Sound("Pedra_Solta");
                for (float t = 0f; t < 1f; t += Time.deltaTime / .45f)
                {
                    stone.Body.rotation = Quaternion.Euler(0f, 0f, 16f * Mathf.Sin(t * 22f) * (1f - t));
                    yield return null;
                }
                stone.Body.SetParent(Player, true);
                stone.Body.localPosition = new Vector3(0f, .92f, .40f);
                stone.Body.localRotation = Quaternion.identity;
                Dialogue.Tell(stone.Shape switch
                {
                    Shape.Redonda => "Dança no vão. Falta canto na pedra, ou sobra no buraco.",
                    Shape.Quadrada => "Entala de quina. Este vão não tem quatro lados.",
                    _ => "Sobra espaço de um lado. Este vão não tem três pontas."
                });
            }
            busy = false;
            Follow();
        }

        private void Lock()
        {
            if (!Dialogue.Has(Wedge))
            {
                MissionBoard.Sound("Pedra_Solta", .6f);
                Dialogue.Tell(Campaign.IsDead("Mauro Neves")
                    ? "A última pedra balança. A cunha de Ivo está na mesa da casa dos Neves."
                    : "A última pedra balança. A cunha de Ivo está com Mauro, na horta.");
                asked = true;
                Follow();
                return;
            }
            Dialogue.Take(Wedge);
            firm = true;
            PutWedge();
            MissionBoard.Sound("Tabua_Estalo");
            MissionBoard.Sound("Pedra_Encaixe");
            MissionBurst.Dust(Step + Vector3.up * .3f, 16);
            Board.Win("Degrau firme", "A escadaria aguenta quem sobe e quem fica", Step + Vector3.up * .5f);
            Follow();
        }

        private void Update()
        {
            // Pedra esquecida na mão volta para onde estava.
            if (held != null && !busy && !Near(Step, Astray))
            {
                held.Body.SetParent(null, true);
                held.Body.SetPositionAndRotation(held.Rest, Quaternion.Euler(0f, 25f, 0f));
                held = null;
                Dialogue.Tell("A pedra pesa demais para ir longe. Ficou perto do degrau.");
            }
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + .5f;
            Follow();
        }

        private bool Known => asked || Dialogue.Has(Wedge) || Placed > 0 || Dialogue.HasEntry("IvoDeparture");

        private void Follow()
        {
            // O passo do caderno cita a horta; o mapa precisa saber qual é.
            if (SeekingWedge) Dialogue.Reveal("Horta");
            Dialogue.SetLead(Lead, Campaign.Day > Prototype.Campaign.LastDay || !Known ? null
                : !firm ? !Dialogue.Has(Wedge) ? "Buscar a cunha de Ivo com Mauro, na horta, ou na mesa da casa dele."
                    : Placed < Gaps.Length ? "Assentar as três pedras do degrau, ao pé da escadaria." : "Travar o degrau com a cunha."
                : !Dialogue.HasEntry(Ribbon) && Campaign.Day == 1 ? "Perguntar a Ivo sobre a tira azul na manga." : null);
        }

        internal override CompanionHints.Hint HintFor(string lead) => lead == CinematicDirector.PierLead
            ? Dialogue.HasEntry(Shortcut)
                ? CompanionHints.Make("M01-atalho", CompanionHints.Says("Breno", "Pela praia, atrás da padaria. O Ivo firmou aquelas pedras."),
                    CompanionHints.Says("Lara", "Eles foram para o Armazém. A praia ficou livre."))
                : CompanionHints.Make("M05-cais", CompanionHints.Says("Lara", "Espera virarem as costas. Depois, pelos fundos até a escola."),
                    CompanionHints.Says("Breno", "Andam sempre juntos. Onde um para, o outro para."))
            : lead != Lead || firm ? null
            : Dialogue.Has(Wedge) || Placed > 0 ? CompanionHints.Make("M01-pedras", CompanionHints.Says("Breno", "Pedra redonda em buraco de três pontas não vai. Eu testei com o pé. Perdi.")).Toward(Step)
            : CompanionHints.Make("M01-cunha", CompanionHints.Says("Lara", "A cunha tá com o Mauro, na horta, lá em cima. Ele devolve. Com três desculpas."));

        internal override IEnumerable<(string Name, Action Go)> Rehearsals
        {
            get { yield return ("M01: cunha", () => Dialogue.Give(Wedge, "Cunha de Ivo", "Madeira dura, gasta de um lado só.")); }
        }
    }
}
