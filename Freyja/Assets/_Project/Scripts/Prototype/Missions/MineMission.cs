using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// M04 · O menino das estações: o dia de Celina no registro, as tábuas da mina, a luz (spec 253), o vagonete da galeria norte e
    /// Joaquim na ilhota. Tábuas e vagonete ficam como foram deixados.
    /// </summary>
    internal sealed class MineMission : CampaignMission
    {
        internal const string Crowbar = "Pe_De_Cabra", PaleEarth = "Terra_Clara";
        internal const string Register = "M04_Registro", Maura = "M04_Maura";
        private const string SamePier = "M04_MesmoPier", Lead = "M04", Date = "M04_Data", Lizard = "M04_Lagarto", Earth = "M04_Terra",
            Hut = "M04_Casebre", Nail = "M04_Prego";
        private const int PlankCount = 4;
        private const float RollSpeed = 3.4f, Clearance = 1f;

        private static readonly Vector3 Bench = new Vector3(402.3f, 24.36f, 41.3f), Boards = new Vector3(405.93f, 19.3f, 37.9f),
            Inside = new Vector3(405.9f, -23.9f, 40.3f),
            Book = new Vector3(369.35f, 2.85f, -41.42f), NoteAt = new Vector3(397.95f, -23.94f, 23.55f), Islet = new Vector3(399.7f, 3.29f, 93.9f),
            // No chão, ao pé do poste dos vagonetes.
            LightLever = new Vector3(392.7f, -24f, 21.3f);

        // Trilhos da junção norte, no piso das escoras. O vagonete para em H; os dois desvios escolhem o fim.
        private const float Floor = -24f;
        private static readonly Vector3 Home = On(412.75f, 40.35f), First = On(413.2f, 38.2f), Second = On(413.55f, 36.7f);
        private static readonly Vector3[][] Routes =
        {
            new[] { Home, First, On(411.8f, 37.2f), On(410.7f, 36.6f) },
            new[] { Home, First, Second, On(414.9f, 36.3f), On(416.7f, 35.8f) },
            new[] { Home, First, Second, On(414.1f, 35.7f), On(415.3f, 35.25f) }
        };
        private static Vector3 On(float x, float z) => new Vector3(x, Floor, z);

        private Transform barricade, mouth, wayBack;
        // A última da lista sai primeiro: é a inclinada, pregada por cima das outras.
        private readonly Transform[] boards = new Transform[PlankCount];
        private GameObject crowbar, wagon, blocker;
        private GrutaDaMina mine;
        private readonly Transform[] levers = new Transform[2];
        private readonly Quaternion[] leverRests = new Quaternion[2];
        private Transform lightBar;
        private Quaternion lightRest;
        private readonly bool[] turned = new bool[2];
        private readonly List<(Transform Arrow, int Route)> arrows = new List<(Transform, int)>();
        private int planks = PlankCount;
        private bool upright, rolling, sided, warned, triedBoards, heardMaura, earthTaken, peeked, toldDark;
        private float nextLook;

        internal bool MineOpen => planks == 0;
        internal bool NorthOpen => sided;
        /// <summary>Os lampiões da mina estão acesos.</summary>
        internal bool Lit => mine == null || mine.Acesa;
        // A planta vem no chapéu de Tomás e diz qual das alavancas é a da luz.
        private bool HasPlan => Dialogue.HasEntry(IslandDialogue.MinePlan);
        /// <summary>O que Lara e Breno dizem diante da boca da mina, enquanto o caminho até Joaquim não abre.</summary>
        internal CompanionHints.Hint MouthHint => enabled && !sided && Near(Boards, 14f) ? HintFor(Lead) : null;

        protected override void Prepare()
        {
            barricade = Board.Locate("Mina_Barricada");
            mouth = Board.Locate("Passagem — boca da mina (ruína)");
            wayBack = Board.Locate("Passagem — volta à encosta");
            mine = FindFirstObjectByType<GrutaDaMina>();
            if (barricade == null || mouth == null || wayBack == null || mine == null)
            {
                enabled = false;
                return;
            }
            NailBoards();
            Close(true);
            mine.Apagar();

            crowbar = Item(Crowbar, "Pé de cabra", "Pegar o pé de cabra", Bench, 24f, "Pé de cabra: solta tábuas e endireita o que tombou.",
                "Metal", after: Follow, range: 2f, scale: 1.25f);
            Spot(Boards, 2.3f, BoardsLabel, PullPlank, reaching: true).Thing = () => MineOpen ? null : boards[planks - 1];
            Spot(Inside, 2f, BoardsLabel, PullPlank, reaching: true);
            Spot(Book, 1.9f, () => Board.Get<LureMission>().ToCompare ? null : "Ler o registro antigo", ReadRegister).Thing = () => Dialogue.UsePropNear(Book);
            Spot(Bench, 2f, () => Dialogue.Has(Crowbar) && !HasPlan && !Dialogue.HasEntry(Nail) ? "Examinar a bancada" : null, FindNail, reaching: true);
            Transform note = Board.Locate("Pista_Nota_do_Mineiro");
            Spot(NoteAt, 1.8f, () => "Ler a nota do mineiro", ReadNote, reaching: true).Thing = () => note;
            LayTracks();
            LayLight();
            PrepareTalk();
        }

        // O registro e Rosa

        private void PrepareTalk()
        {
            Talk("Elisa Neves", "Como eu chego ao casebre do Joaquim?",
                "Ele mora na ilhota, no meio das mudas, de teimoso. Barco não encosta lá, meu filho. O caminho é por dentro da mina, e pregaram tábua na boca. Procura um ferro na oficina em ruínas. Ele tem uma história de lagarto rosa. Eu mandei comer.",
                Hut, () => Dialogue.HasEntry("VillageBelief") || Dialogue.CaughtLizard || Campaign.Day >= 2, () =>
                {
                    Dialogue.Reveal("Ilhota");
                    Dialogue.Reveal("Entrada da mina");
                    Follow();
                });
            Talk("Rosa Marçal", "A Celina deixou a rede daquele jeito em que dia?",
                "Antes de clarear, um barco encostou. Uma mulher pediu socorro. Depois ouvi o galo. Pra mim foi aquele canto que levou a Celina. A data tá no registro do cais. Eu abro peixe, criatura. Aquele livro eu nunca abri.",
                Date, () => Dialogue.HasEntry("Celina"), Follow);
            Talk("Joaquim Neves", "O registro conta trinta e um naquela manhã.",
                "Trinta e um. Eu lembro de uma mulher pedindo socorro. Sabe quem foi acudir, doutor? A Maura. Quando contam a história, pulam essa parte. E o doido sou eu.",
                Maura, () => Dialogue.HasEntry(Register), Hear);
            Talk("Joaquim Neves", "Quem era Maura?",
                "Cuidava da água e da gente. Ria alto, dava pra ouvir do largo. Tinha um lagarto rosa que dormia no ombro dela. Depois que ela se foi, ele só sobe em quem escolhe. … Hoje eu não termino a piada, doutor.",
                Lizard, () => Dialogue.HasEntry(Maura));
            Talk("Joaquim Neves", "Para que tanta terra em vaso?",
                "É a minha coleção, doutor. Cada uma de um canto da ilha. Essa clara só existe onde passa a água da cisterna. Leva um punhado. Quando vir dela no chão, vai saber de onde a água veio. E que eu não sou tão doido.",
                Earth, then: TakeEarth);
        }

        private void Hear()
        {
            heardMaura = true;
            Follow();
        }

        private void ReadRegister()
        {
            // No terceiro dia, basta procurar as manhãs em que a conta passou de trinta. À noite, o livro ficou aberto na página.
            if (!Scenes.AtNight && !Dialogue.HasEntry(Date) && !Board.Get<PierMission>().Arguing)
            {
                Dialogue.Tell(Dialogue.HasEntry("Celina") ? "Anos de chegadas. Rosa deve lembrar o dia." : "Anos de chegadas e partidas. Sem um dia, não sei o que procurar.");
                return;
            }
            Dialogue.OpenScreen(new PaperScreen("Registro do cais", "A mulher pisou no cais antes de o sol nascer. A criança, no convés, não entrou na conta.",
                "Barco sem nome, antes do sol. Uma mulher pediu socorro no cais.", "A criança ficou no convés. Não contar.", "Em terra, de manhã: 31.",
                "~Rede da Celina, entrega sexta.", "De tarde, a mulher voltou a bordo.", "Em terra, de tarde: 30.", "Daqui em diante, carga se entrega sem desembarque."));
            if (Dialogue.Note(Register, false, "Registro do cais", "Armazém do cais",
                    "No dia em que Celina se foi, havia 31 pessoas em terra de manhã e 30 à tarde. A mulher do barco pisou no cais antes do sol. A criança ficou a bordo e não contou."))
                Dialogue.Wonder(IslandDialogue.CelinaQuestion);
            Follow();
        }

        /// <summary>O próximo passo, conforme o que já foi feito, em qualquer ordem.</summary>
        private void Follow()
        {
            bool dated = Dialogue.HasEntry(Date), read = Dialogue.HasEntry(Register), earth = earthTaken;
            string next = earth && heardMaura ? Campaign.Day >= 2 && !Scenes.HasPlayed(SamePier) ? "De manhã, do píer, ver até onde André rema." : null
                : earth ? read ? "Contar a Joaquim, na ilhota, o que diz o registro da manhã de Celina." : dated ? "No Armazém do cais, procurar no registro o dia de Celina."
                    : "Perguntar a Rosa, no cais, quando Celina parou a rede."
                : sided ? "Seguir a galeria norte da mina até a ilhota e falar com Joaquim."
                : MineOpen && !Lit ? HasPlan ? "Na mina, puxar a alavanca da luz. A planta a marca junto dos vagonetes."
                    : Dialogue.Has(CrabHunt.HatId) ? "Na bolsa, examinar o papel dobrado na fita do chapéu."
                    : Dialogue.HasEntry(Nail) ? "Achar a criança que levou o chapéu da oficina dos mineiros."
                    : "A mina está às escuras. Descobrir onde se acende a luz."
                : MineOpen ? "Na mina, seguir os vagonetes, a placa e as Três Escoras. A galeria do norte vai para a ilhota."
                : Dialogue.Has(Crowbar) ? "Soltar as tábuas da mina com o pé de cabra. A boca fica na encosta, abaixo da oficina em ruínas."
                : read ? "Joaquim, na ilhota, lembra desse tempo. O caminho é pela mina. Procurar uma alavanca na oficina em ruínas."
                : dated ? "No Armazém do cais, procurar no registro o dia de Celina."
                : triedBoards ? "As tábuas que fecham a mina pedem uma alavanca."
                // A mina é o único caminho até Joaquim, e sem ele não há festa.
                : Campaign.Day >= 2 ? "Falta ouvir Joaquim, na ilhota. O caminho é pela mina, na encosta, e está fechado com tábuas."
                : Dialogue.HasEntry(Hut) ? "Joaquim mora na ilhota. O caminho é pela mina, na encosta, fechada com tábuas. Procurar um ferro na oficina em ruínas."
                : Dialogue.HasEntry("VillageBelief") && !Dialogue.HasEntry("LizardCalms") ? "Perguntar a Elisa Neves, em casa, ao lado da horta, como se chega ao casebre de Joaquim, na ilhota." : null;
            Dialogue.SetLead(Lead, next);
        }

        internal override CompanionHints.Hint HintFor(string lead)
        {
            if (lead != Lead || earthTaken) return null;
            if (sided) return CompanionHints.Make("M04-ilhota", CompanionHints.Says("Breno", "O caminho do norte tá livre. A gente fica aqui fora, vigiando o sol. Difícil.")).Toward(Boards);
            if (MineOpen && !Lit)
                return HasPlan ? CompanionHints.Make("M04-luz", CompanionHints.Says("Lara", "A planta marca a alavanca da luz junto dos vagonetes. Vai devagar, gênio."),
                        CompanionHints.Says("Breno", "Vagonete fica no trilho. Se topar com um, é ali. De preferência com a canela.")).Toward(Boards)
                    : Dialogue.Has(CrabHunt.HatId) ? CompanionHints.Make("M04-chapeu", CompanionHints.Says("Lara", "Tem papel na fita desse chapéu. Abre a bolsa e lê."),
                        CompanionHints.Says("Breno", "Chapéu de mineiro, papel de mineiro. Eu leria antes de entrar."))
                    : CompanionHints.Make("M04-escuro", CompanionHints.Says("Lara", Dialogue.CrabMission is { Called: true }
                            ? "O Tomás anda de chapéu de mineiro lá na praia. Tem papel na fita."
                            : "Chapéu de mineiro? Isso é coisa do Tomás. Salão de manhã, largo depois."),
                        CompanionHints.Says("Breno", "Tá um breu aí dentro, Nilão. Mineiro nenhum trabalhava assim. Tem luz em algum canto."));
            if (MineOpen) return CompanionHints.Make("M04-mina", CompanionHints.Says("Lara", "A mina abriu. Segue os vagonetes e a placa. A gente guarda a saída. E volta, tá?"),
                CompanionHints.Says("Breno", "Vagonete anda sozinho se o trilho deixa. Olha as setas. E sai da frente.")).Toward(Boards);
            if (Dialogue.Has(Crowbar)) return CompanionHints.Make("M04-tabuas", CompanionHints.Says("Breno", "Com esse ferro, as tábuas da mina saem fácil. É logo abaixo da ruína, Nilão."));
            // Antes de saber da mina, o passo é ouvir Elisa.
            if (Campaign.Day < 2 && !triedBoards && !Near(Boards, 14f) && !Dialogue.HasEntry(Register) && !Dialogue.HasEntry(Date) && !Dialogue.HasEntry(Hut)) return null;
            if (Dialogue.HasEntry(Register) || !Dialogue.HasEntry(Date) || Near(Boards, 14f))
                return CompanionHints.Make("M04-ferro", CompanionHints.Says("Lara", "A oficina em ruínas, lá na encosta, tem ferramenta. Caindo aos pedaços, tipo o Breno."),
                    CompanionHints.Says("Breno", "Tábua pregada não sai com a mão. Eu tentei. Tem que ser com ferro.")).Toward(Bench);
            return CompanionHints.Make("M04-registro", CompanionHints.Says("Lara", "O registro fica no armazém do cais. A Rosa lembra do dia. Falta a página, gênio."));
        }

        // A luz

        private void LayLight()
        {
            float turn = Turn(On(390.2f, 21.2f) - LightLever);
            GameObject stand = Put("Alavanca_Base", LightLever, turn);
            stand.AddComponent<BoxCollider>();
            mine.Acrescentar(stand, false);
            GameObject bar = Put("Alavanca_Haste", LightLever + Vector3.up * .34f, turn);
            mine.Acrescentar(bar, false);
            lightBar = bar.transform;
            lightRest = lightBar.rotation;
            lightBar.rotation = lightRest * Quaternion.Euler(0f, 0f, 34f);
            Spot(LightLever + Vector3.up * .8f, 1.8f, () => Lit ? null : HasPlan ? "Acender a luz" : "Tatear a alavanca", PullLight, reaching: true).Thing = () => lightBar;
        }

        private void PullLight()
        {
            if (!HasPlan)
            {
                Dialogue.Tell("Uma alavanca. No escuro, não sei o que ela solta. Sem uma planta, não puxo.");
                return;
            }
            LightUp();
        }

        private void LightUp()
        {
            if (Lit) return;
            MissionBoard.Sound("Alavanca");
            StartCoroutine(Swing(lightBar, lightRest * Quaternion.Euler(0f, 0f, -34f)));
            mine.Acender(LightLever);
            MissionBoard.Sound("Lampiao_Acender");
            Board.Win("A mina acendeu", "Os lampiões mostram o caminho até a ilhota", LightLever);
            Point();
            Follow();
        }

        private void FindNail()
        {
            Dialogue.Note(Nail, false, "Prego na parede", "Oficina em ruínas",
                "Na oficina dos mineiros há um prego vazio com a palavra “planta”. Na poeira ficaram a marca de um chapéu e pegadas de criança.");
            Dialogue.Tell("Um prego vazio, escrito “planta”. Alguém levou o chapéu que ficava aqui.");
            Follow();
        }

        // Sem chapéu nem luz, a primeira passada no escuro diz o que falta.
        private void NoticeDark()
        {
            if (toldDark || Lit || !mine.Dentro) return;
            toldDark = true;
            Dialogue.Tell(HasPlan ? "Um breu. A planta marca a alavanca da luz junto dos vagonetes." : "Um breu. Sem um mapa da mina, não acho nem onde se acende a luz.");
            Follow();
        }

        // As tábuas

        private string BoardsLabel() => MineOpen ? null : !Dialogue.Has(Crowbar) ? "Examinar as tábuas" :
            planks == PlankCount ? "Soltar as tábuas" : planks == 1 ? "Soltar a última tábua" : "Soltar mais uma tábua";

        private void PullPlank()
        {
            if (!Dialogue.Has(Crowbar))
            {
                MissionBoard.Sound("Madeira_Ranger");
                Dialogue.Tell("Pregadas por fora. Preciso de uma alavanca.");
                triedBoards = true;
                Follow();
                return;
            }
            Transform board = boards[--planks];
            MissionBoard.Sound("Tabua_Estalo");
            Vector3 out_ = Player.position - barricade.position;
            out_.y = 0f;
            out_ = out_.sqrMagnitude > .01f ? out_.normalized : Vector3.forward;
            board.SetParent(null, true);
            MissionBurst.Dust(board.position, 12);
            StartCoroutine(Fly(board, out_, barricade.position.y + .08f));
            if (planks > 0)
            {
                StartCoroutine(Shake(barricade));
                return;
            }
            Close(false);
            Dialogue.Reveal("Entrada da mina");
            Board.Win("Mina aberta", "Lara e Breno esperam do lado de fora", barricade.position);
            Follow();
        }

        // As quatro tábuas tomam o lugar da barricada inteira, que segue com o colisor.
        private void NailBoards()
        {
            barricade.GetComponent<Renderer>().enabled = false;
            Transform set = Instantiate(Resources.Load<GameObject>("Missions/Mina_Tabuas"), barricade, false).transform;
            for (int i = 0; i < PlankCount; i++) boards[i] = set.Find("Tabua_" + (i + 1));
            // A malha de navegação foi feita com a boca aberta: o recuo atrás das tábuas sai dela enquanto existirem.
            var gap = barricade.gameObject.AddComponent<NavMeshObstacle>();
            gap.shape = NavMeshObstacleShape.Box;
            gap.center = new Vector3(0f, 1f, -.35f);
            gap.size = new Vector3(1.9f, 2f, 1.4f);
            gap.carving = true;
            gap.carveOnlyStationary = false;
        }

        /// <summary>Um estado só para as tábuas, as duas passagens da encosta e a travessia dos moradores. A da ilhota segue livre.</summary>
        private void Close(bool closed)
        {
            barricade.gameObject.SetActive(closed);
            mouth.gameObject.SetActive(!closed);
            wayBack.gameObject.SetActive(!closed);
            IslandWaypointWalker.MineClosed = closed;
        }

        private void OnDestroy() => IslandWaypointWalker.MineClosed = false;

        // A tábua salta, dá uma volta e some depois de cair.
        private static IEnumerator Fly(Transform plank, Vector3 way, float floor)
        {
            Vector3 speed = way * UnityEngine.Random.Range(1.8f, 2.8f) + Vector3.up * 3.2f;
            Vector3 spin = UnityEngine.Random.onUnitSphere * 320f;
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                if (plank.position.y > floor || speed.y > 0f)
                {
                    speed += Vector3.down * 12f * Time.deltaTime;
                    plank.position += speed * Time.deltaTime;
                    plank.Rotate(spin * Time.deltaTime, Space.World);
                }
                if (t > 1.2f) plank.localScale *= 1f - Time.deltaTime * 6f;
                yield return null;
            }
            Destroy(plank.gameObject);
        }

        private static IEnumerator Shake(Transform thing)
        {
            Vector3 rest = thing.localPosition;
            for (float t = 0f; t < .35f; t += Time.deltaTime)
            {
                thing.localPosition = rest + thing.localRotation * Vector3.right * (Mathf.Sin(t * 70f) * .05f * (1f - t / .35f));
                yield return null;
            }
            thing.localPosition = rest;
        }

        // O vagonete

        private void ReadNote()
        {
            if (!Lit)
            {
                Dialogue.Tell("Tem um papel aqui. Sem luz, não leio nada.");
                return;
            }
            Dialogue.OpenScreen(new PaperScreen("Nota do mineiro", null,
            "O vagonete tombou outra vez na boca da galeria norte.", "Endireitar com o ferro e soltar. Ele desce sozinho e vai para onde os dois desvios mandarem.",
            "Contra um batente, ele bate e volta.", "O recuo é o trilho curto, rente à parede, ao lado da escada. Lá ele para, e a gente passa."));
        }

        private void LayTracks()
        {
            Track(Home + new Vector3(-.4f, 0f, .4f), Home, First);
            Track(First, Second);
            foreach (Vector3[] way in Routes) Track(way[^3] == First || way[^3] == Second ? way[^3] : First, way[^2], way[^1]);
            for (int route = 0; route < 2; route++)
            {
                Vector3 end = Routes[route][^1], way = (end - Routes[route][^2]).normalized;
                GameObject stop = Put("Batente", end + way * .8f, Turn(way));
                stop.AddComponent<BoxCollider>();
                mine.Acrescentar(stop, false);
            }
            for (int route = 0; route < 3; route++)
                foreach ((Vector3 at, Vector3 way) in Along(Routes[route], 1f, .7f))
                {
                    GameObject arrow = Put("Seta", at + Vector3.up * .14f, Turn(way), null, .62f);
                    Glow(arrow);
                    mine.Acrescentar(arrow, false);
                    arrows.Add((arrow.transform, route));
                }
            Lever(0, On(414.5f, 38.7f), First, "Virar o primeiro desvio");
            Lever(1, On(412.15f, 35.55f), Second, "Virar o segundo desvio");

            wagon = Put("Vagonete", Home);
            mine.Acrescentar(wagon, false);
            blocker = new GameObject("Passagem fechada", typeof(BoxCollider));
            blocker.transform.SetPositionAndRotation(Home + Vector3.up, Quaternion.Euler(0f, 45f, 0f));
            blocker.GetComponent<BoxCollider>().size = new Vector3(1f, 2f, 3.9f);
            mine.Acrescentar(blocker, false);
            Tip();
            Spot(() => wagon.transform.position + Vector3.up * .4f, 2.4f, WagonLabel, PushWagon, reaching: true).Thing = () => wagon.transform;
            Point();
        }

        // 0 bate na parede do poente, 1 bate no corredor do nascente, 2 entra no recuo ao lado da escada.
        private int Route => !turned[0] ? 0 : !turned[1] ? 1 : 2;

        private void Track(params Vector3[] line)
        {
            foreach ((Vector3 at, Vector3 way) in Along(line, .5f, .25f)) mine.Acrescentar(Put("Trilho", at, Turn(way)), false);
        }

        private static float Turn(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;

        private static IEnumerable<(Vector3, Vector3)> Along(Vector3[] line, float step, float start)
        {
            float next = start, gone = 0f;
            for (int i = 1; i < line.Length; i++)
            {
                Vector3 way = line[i] - line[i - 1];
                float length = way.magnitude;
                for (; next <= gone + length; next += step) yield return (line[i - 1] + way * ((next - gone) / length), way);
                gone += length;
            }
        }

        private void Lever(int index, Vector3 place, Vector3 points, string label)
        {
            GameObject stand = Put("Alavanca_Base", place, Turn(points - place));
            stand.AddComponent<BoxCollider>();
            mine.Acrescentar(stand, false);
            GameObject bar = Put("Alavanca_Haste", place + Vector3.up * .34f, Turn(points - place));
            mine.Acrescentar(bar, false);
            levers[index] = bar.transform;
            Quaternion rest = leverRests[index] = bar.transform.rotation;
            bar.transform.rotation = rest * Quaternion.Euler(0f, 0f, 34f);
            MissionSpot lever = Spot(place + Vector3.up * .8f, 1.7f, () => sided || !Lit ? null : label, () =>
            {
                if (rolling)
                {
                    Dialogue.Tell("O vagonete está em cima do trilho. Espera ele parar.");
                    return;
                }
                turned[index] = !turned[index];
                MissionBoard.Sound("Alavanca");
                StartCoroutine(Swing(bar.transform, rest * Quaternion.Euler(0f, 0f, turned[index] ? -34f : 34f)));
                Point();
            }, reaching: true);
            lever.Thing = () => bar.transform;
        }

        private static IEnumerator Swing(Transform bar, Quaternion to)
        {
            Quaternion from = bar.rotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime * 5f)
            {
                bar.rotation = Quaternion.SlerpUnclamped(from, to, 1f + 1.7f * Mathf.Pow(t - 1f, 3f) + .7f * Mathf.Pow(t - 1f, 2f));
                yield return null;
            }
            bar.rotation = to;
        }

        // Só a rota escolhida fica com setas.
        private void Point()
        {
            foreach ((Transform arrow, int route) in arrows) arrow.gameObject.SetActive(!sided && Lit && route == Route);
            mine.RefazerContorno();
        }

        private string WagonLabel() => sided || rolling ? null : !Lit ? "Tatear o vagonete" : !upright ? Dialogue.Has(Crowbar) ? "Endireitar o vagonete" : "Examinar o vagonete" : "Soltar o vagonete";

        private void Tip()
        {
            wagon.transform.SetPositionAndRotation(Home + new Vector3(.38f, .5f, -.38f), Quaternion.Euler(0f, -45f, 0f) * Quaternion.Euler(94f, 0f, 0f));
        }

        private void PushWagon()
        {
            if (!Lit)
            {
                Dialogue.Tell("Um vagonete tombado fecha a galeria. No escuro não vejo os trilhos. Preciso de luz.");
                return;
            }
            if (!upright)
            {
                if (!Dialogue.Has(Crowbar))
                {
                    Dialogue.Tell("Pesado demais para erguer com a mão. Falta uma alavanca.");
                    return;
                }
                upright = true;
                StartCoroutine(Stand());
                return;
            }
            rolling = true;
            StartCoroutine(Roll());
        }

        private IEnumerator Stand()
        {
            MissionBoard.Sound("Madeira_Ranger");
            Quaternion from = wagon.transform.rotation, to = Facing(First - Home);
            Vector3 low = wagon.transform.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime * 1.6f)
            {
                float k = t * t * (3f - 2f * t);
                wagon.transform.SetPositionAndRotation(Vector3.Lerp(low, Home, k) + Vector3.up * (.35f * Mathf.Sin(k * Mathf.PI)), Quaternion.Slerp(from, to, k));
                yield return null;
            }
            wagon.transform.SetPositionAndRotation(Home, to);
            MissionBoard.Sound("Vagonete_Bater", .5f);
            MissionBurst.Dust(Home, 16);
            Dialogue.Tell("De pé. Agora os desvios dizem para onde ele vai.");
        }

        // O comprimento do modelo está em X.
        private static Quaternion Facing(Vector3 way) => Quaternion.Euler(0f, Turn(way) + 90f, 0f);

        private IEnumerator Roll()
        {
            Vector3[] line = Routes[Route];
            bool open = Route == 2;
            float length = 0f;
            for (int i = 1; i < line.Length; i++) length += (line[i] - line[i - 1]).magnitude;
            MissionBoard.Sound("Vagonete_Rolar");
            blocker.SetActive(false);
            // Um instante para quem soltou sair da frente.
            for (float t = 0f; t < .5f; t += Time.deltaTime) yield return null;
            float gone = 0f, speed = 0f;
            while (gone < length)
            {
                if (Board.Paused || InTheWay(line, gone, 1))
                {
                    speed = 0f;
                    yield return null;
                    continue;
                }
                speed = Mathf.MoveTowards(speed, open && length - gone < 1.2f ? 1f : RollSpeed, Time.deltaTime * 4f);
                gone = Mathf.Min(length, gone + speed * Time.deltaTime);
                Ride(line, gone);
                yield return null;
            }
            MissionBoard.Sound("Vagonete_Bater", open ? .7f : 1f);
            MissionBurst.Dust(wagon.transform.position + Vector3.up * .3f, 20);
            if (open)
            {
                sided = true;
                rolling = false;
                Block();
                Point();
                Board.Win("Galeria aberta", "O vagonete coube no recuo", line[^1]);
                Follow();
                yield break;
            }
            yield return new WaitForSeconds(.35f);
            Dialogue.Tell("Bateu e voltou. Outro desvio, outro caminho.");
            while (gone > 0f)
            {
                if (!Board.Paused && !InTheWay(line, gone, -1))
                {
                    gone = Mathf.Max(0f, gone - 2.6f * Time.deltaTime);
                    Ride(line, gone);
                }
                yield return null;
            }
            // Dos dois lados dá para soltá-lo de novo, e a boca fica livre enquanto ele vai e volta: ninguém fica preso.
            blocker.SetActive(true);
            rolling = false;
        }

        // Parado no recuo, o vagonete vira parede.
        private void Block()
        {
            var body = wagon.AddComponent<BoxCollider>();
            body.size = new Vector3(body.size.x * .9f, body.size.y, body.size.z * .85f);
        }

        internal override void Capture(SavedPage page)
        {
            if (!enabled) return;
            page.Write("tabuas", planks);
            page.Write("luz", Lit);
            for (int i = 0; i < turned.Length; i++) page.Write("desvio" + i, turned[i]);
            page.Write("em pe", upright);
            page.Write("livre", sided);
            page.Write("tentou", triedBoards);
            page.Write("maura", heardMaura);
            page.Write("terra", earthTaken);
            page.Write("escuro", toldDark);
        }

        /// <summary>O vagonete que ainda corria volta para a boca da galeria.</summary>
        internal override void Restore(SavedPage page)
        {
            if (!enabled) return;
            planks = Mathf.Clamp(page.Count("tabuas", PlankCount), 0, PlankCount);
            for (int i = planks; i < PlankCount; i++) boards[i].gameObject.SetActive(false);
            if (MineOpen) Close(false);
            if (page.Is("luz"))
            {
                mine.Acender(LightLever, true);
                lightBar.rotation = lightRest * Quaternion.Euler(0f, 0f, -34f);
            }
            for (int i = 0; i < turned.Length; i++)
            {
                turned[i] = page.Is("desvio" + i);
                levers[i].rotation = leverRests[i] * Quaternion.Euler(0f, 0f, turned[i] ? -34f : 34f);
            }
            upright = page.Is("em pe");
            sided = page.Is("livre");
            triedBoards = page.Is("tentou");
            heardMaura = page.Is("maura");
            earthTaken = page.Is("terra");
            toldDark = page.Is("escuro");
            if (sided)
            {
                Vector3[] line = Routes[2];
                wagon.transform.SetPositionAndRotation(line[^1], Facing(line[^1] - line[^2]));
                blocker.SetActive(false);
                Block();
            }
            else if (upright) wagon.transform.SetPositionAndRotation(Home, Facing(First - Home));
            Point();
        }

        private void Ride(Vector3[] line, float gone)
        {
            for (int i = 1; i < line.Length; i++)
            {
                Vector3 way = line[i] - line[i - 1];
                float length = way.magnitude;
                if (gone > length && i < line.Length - 1)
                {
                    gone -= length;
                    continue;
                }
                wagon.transform.position = line[i - 1] + way * Mathf.Clamp01(gone / length);
                wagon.transform.rotation = Quaternion.Slerp(wagon.transform.rotation, Facing(way), 1f - Mathf.Exp(-9f * Time.deltaTime));
                return;
            }
        }

        // O vagonete espera quem está no trilho, para não empurrar nem prender ninguém.
        private bool InTheWay(Vector3[] line, float gone, int way)
        {
            Vector3 ahead = Point(line, gone + way * .7f);
            bool close = Flat(Player.position, ahead) < Clearance && Mathf.Abs(Player.position.y - Floor) < 2f;
            if (close && !warned) Dialogue.Tell("O vagonete quer passar. Sai do trilho.");
            warned = close;
            return close;
        }

        private static Vector3 Point(Vector3[] line, float gone)
        {
            for (int i = 1; i < line.Length; i++)
            {
                Vector3 way = line[i] - line[i - 1];
                float length = way.magnitude;
                if (gone <= length || i == line.Length - 1) return line[i - 1] + way * (gone / length);
                gone -= length;
            }
            return line[0];
        }

        /// <summary>Do pé da saída, dá para ouvir se a dupla está diante das tábuas (spec 249).</summary>
        private void Peek()
        {
            if (!mine.Dentro || !Near(Inside, 8f)) peeked = false;
            else if (!peeked && Campaign.Police.Present && Near(Inside, 5f))
            {
                peeked = true;
                Dialogue.Tell(Scenes.PatrolWithin(mouth.position, 16f) ? "Passos lá fora, perto da boca da mina. Melhor esperar aqui." : "Nenhum passo lá fora. Dá para sair.");
            }
        }

        private void Update()
        {
            Peek();
            NoticeDark();
            // A conversa com Dalva, o chapéu e a planta mudam o próximo passo fora daqui.
            if ((earthTaken && heardMaura || !Lit) && Time.time >= nextLook)
            {
                nextLook = Time.time + 2f;
                Follow();
            }
            if (sided || !mine.Dentro) return;
            float beat = .5f + .5f * Mathf.Sin(Time.time * 4f);
            foreach ((Transform arrow, int route) in arrows)
                if (route == Route) arrow.position = new Vector3(arrow.position.x, Floor + .14f + .05f * beat, arrow.position.z);
        }

        // A ilhota

        private void TakeEarth()
        {
            if (earthTaken) return;
            earthTaken = true;
            Dialogue.Give(PaleEarth, "Terra clara", "Guardada: terra clara da cisterna.");
            Board.Win("Terra clara", "Só existe onde passa a água da cisterna", Player.position);
            Follow();
        }

        internal override IEnumerable<(string Name, Action Go)> Rehearsals
        {
            get
            {
                yield return ("M04: pé de cabra e mina aberta", () =>
                {
                    if (!Dialogue.Has(Crowbar)) Dialogue.Give(Crowbar, "Pé de cabra");
                    crowbar.SetActive(false);
                    while (!MineOpen) PullPlank();
                });
                yield return ("M04: luz da mina", LightUp);
                yield return ("M04: galeria norte livre", () =>
                {
                    if (sided) return;
                    LightUp();
                    upright = turned[0] = turned[1] = true;
                    StartCoroutine(Roll());
                });
            }
        }
    }
}
