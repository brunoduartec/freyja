using System;
using System.Collections.Generic;
using System.Linq;
using Freyja.Environment;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// M08 · O avesso do aviso: com o segredo de Joaquim, Nilo devolve o que não é dele, desfaz a confusão da lista e
    /// chama casa por casa, sem dizer para que serve a mesa. Antes de escurecer, acende o caminho do cais ao largo.
    /// </summary>
    internal sealed class FeastMission : CampaignMission
    {
        internal const string Lighter = "Acendedor";
        private const string Lead = "M08", Secret = "M08_Segredo", RoomKey = "Chave_Sala", CisternKey = "Chave_Cisterna", Tape = "Gravador",
            Invitation = "Vai ter mesa no largo hoje. Vocês vêm?";
        private const float FlameSeconds = 24f, GustDrain = .85f, Warning = .9f, Gust = 1.8f;

        internal readonly struct Reply
        {
            internal readonly string Person, Answer, Refusal, Loss;

            internal Reply(string person, string answer, string refusal = null, string loss = null)
            {
                Person = person;
                Answer = answer;
                Refusal = refusal;
                Loss = loss;
            }
        }

        /// <summary>A resposta é de quem fala. A contribuição e a pendência são da família.</summary>
        internal sealed class House
        {
            internal readonly string Name, Brings;
            internal readonly Reply[] Replies;
            internal readonly string[] People;
            internal bool Coming, Asked;

            internal House(string name, string brings, params Reply[] replies)
            {
                Name = name;
                Brings = brings;
                Replies = replies;
                People = replies.Where(reply => reply.Loss == null).Select(reply => reply.Person).ToArray();
            }

            // Na campanha escrita, duas vítimas da mesma família são alternativas do mesmo dia.
            internal bool Applies(Reply reply, Func<string, bool> isDead)
            {
                if (isDead(reply.Person)) return false;
                foreach (string person in People)
                    if (isDead(person)) return reply.Loss == person;
                return reply.Loss == null;
            }
        }

        private readonly House[] houses =
        {
            new House("Marçal", "peixe",
                new Reply("Rosa Marçal", "Vamos. Eu limpo o peixe e você come, criatura. Sentado. Já vi que, se deixar, você só serve os outros.",
                    "Agora não. Primeiro eu quero de volta a gravação que a Lara fez quando falei da minha irmã. Peixe espera. Eu não."),
                new Reply("Caio Marçal", "Deixa comigo! Eu levo o peixe e ainda frito! Quer dizer, levar eu levo. Fritar é com a mãe.",
                    "Ih, agora não, cara. A mãe tá atrás da gravação que a Lara fez. Eu falei “deixa comigo”, mas não tá comigo. Você traz pra ela?"),
                new Reply("Raul Marçal", "Vou. Levo o peixe. E levo a minha faca, que as dos outros são uma porcaria.",
                    "Primeiro devolvam pra Rosa a gravação que a Lara fez. Pegar e não devolver é serviço porco, rapaz."),
                new Reply("Artur Marçal", "Que horas? O Caio vai querer levar o peixe sozinho. Ele consegue. … Eu vou junto. Ele consegue, mas eu vou junto.",
                    "Espera. A Rosa pediu de volta a gravação que a Lara fez. Pediu uma vez. Você não quer ver ela pedir a segunda, visitante."),
                new Reply("Nina Marçal", "Vou! Fiz uma caixa pro peixe. Meu pai pediu uma igual. Ele. Pediu. Uma igual!",
                    "Para, para. Falta uma peça. Minha tia quer a gravação que a Lara fez. Devolve a fita, aí a gente monta o resto."),
                new Reply("Rosa Marçal", "Vou levar o peixe. Deixa a caneca do Raul do lado do prato do Artur. Do lado. Não na frente.",
                    "Desde que o Raul morreu eu só penso na minha irmã. Quero a gravação da Lara de volta primeiro. Depois a gente come.", "Raul Marçal"),
                new Reply("Caio Marçal", "Vou levar o peixe com a Nina. Eu carrego a caixa. Ela leva a caneca do tio. Essa eu nem pedi pra carregar.",
                    "Depois que o tio morreu, a mãe só fala de uma gravação que a Lara fez. Consegue devolver pra ela? Eu não sei o que dizer, cara.", "Raul Marçal"),
                new Reply("Artur Marçal", "Levo o peixe. Posso pôr a caneca do meu irmão ao lado da minha? Não é ordem. Eu tô perguntando.",
                    "Já perdi meu irmão. Hoje a Rosa quer a gravação que a Lara fez sobre a irmã dela. Devolvam. … Por favor.", "Raul Marçal"),
                new Reply("Nina Marçal", "Levo o peixe. Desamassei a caneca do pai pra pôr na mesa. A asa eu deixei torta. Foi ele que entortou.",
                    "Hoje eu dava tudo pra ouvir meu pai reclamar. Devolve pra tia a gravação que a Lara fez. Aí eu vou.", "Raul Marçal")),
            new House("Pires", "o desenho dos lugares",
                new Reply("Nuno Pires", "Vamos, seu Nilo. A Bia leva o desenho dos lugares. Me pôs na ponta. Disse que é a proa. Tecnicamente, é uma promoção."),
                new Reply("Lídia Pires", "Vamos levar o desenho dos lugares. Primeiro, quem serve também senta. Segundo, quem senta também lava. Tá no desenho."),
                new Reply("Bia Pires", "Eu desenhei os lugares, moço. A mesa é um barco. Você quer ir na proa ou na popa? Se afundar, a popa vai por último."),
                new Reply("Nuno Pires", "Vamos levar o desenho da Bia. Ela me perguntou se precisava apagar o lugar da Lídia. Eu disse que não. Não perguntei a ninguém se podia.", loss: "Lídia Pires"),
                new Reply("Bia Pires", "Eu levo o desenho. Aqui é o meu lugar. Do lado é o da mãe. Esse eu fiz a tinta.", loss: "Lídia Pires")),
            new House("Batista", "o caldo",
                new Reply("Helena Batista", "Vamos! Eu faço o caldo e o Ivo segura a outra alça da panela. Quero chegar com ele. E quero que todo mundo veja!",
                    "Com o nome do meu marido riscado na lista do largo? Eu vou é riscar o de vocês! Acertem isso primeiro, Nilo."),
                new Reply("Luana Batista", "O pai tá na lista de novo? Quem escreveu? Com que letra? … Tá bom. Então vamos. Eu ajudo a mãe com o caldo.",
                    "Olha a lista no largo. Riscaram o nome do meu pai. Quem riscou? Alguém viu ele embarcar? Então."),
                new Reply("Ivo Batista", "Ainda tem lugar pra mim? Então vou. A Helena faz o caldo, eu levo a panela.",
                    "Acho que não, Nilo. Na lista do largo já riscaram o meu nome. E eu ainda tô aqui.")),
            new House("Faria", "os bancos da escola",
                new Reply("Amélia Faria", "Levaremos os bancos da escola. Tenho uma foto da última mesa. Dá para ver como eles cabem. E quem não ajudou a carregar.",
                    "Ainda não. Preciso da chave da sala dos fundos para tirar os bancos. Está num prego, na escola, com etiqueta. O senhor lê etiquetas?"),
                new Reply("Sara Faria", "Muito bem! Vamos levar os bancos da escola. O Tomás vai contar quantos cabem em cada um. Se der número quebrado, ninguém corrige.",
                    "Vamos por partes. Primeiro a chave da sala dos fundos, depois os bancos. Leva a chave da escola pra minha mãe? Obrigada, turma. … Nilo."),
                new Reply("Teresa Faria", "Levo os bancos da escola, meu bem. Se achar um livro embaixo de algum, não mostre à Amélia. É assunto antigo.",
                    "Comer em pé, meu bem? Feito cavalo? Os bancos estão trancados na escola. Leve a chave para a minha irmã Amélia e seremos gente."),
                new Reply("Clara Faria", "Vou. Deixo os bancos da escola perto de quem vai servir. Quem serve cansa primeiro e fala por último.",
                    "Os bancos estão na sala dos fundos. Leva a chave da escola pra tia Amélia. Sem banco, todo mundo come rápido e vai embora."),
                new Reply("Tomás Faria", "Vou! Eu e a vó levamos os bancos da escola. Eu pego na ponta que anda de costas, tio, que é a perigosa.",
                    "Ainda não dá, tio. A vó precisa da chave da escola. Os bancos tão trancados lá dentro. Não fui eu! Dessa vez não fui."),
                new Reply("Amélia Faria", "Vou levar os bancos da escola. Reconheço o da minha irmã pela mancha de tinta. Eu sempre reclamei dessa mancha. Esse fica vazio.",
                    "Preciso da chave da escola primeiro. Quero separar o banco da minha irmã antes que tirem os outros. Por favor.", "Teresa Faria"),
                new Reply("Sara Faria", "Vamos levar os bancos da escola. Fui explicar ao Tomás por que o da tia Teresa vai ficar vazio. Ele já sabia.",
                    "Sem a chave da escola os bancos não saem. Minha mãe quer separar o da tia Teresa. Leva pra ela? Ela não vai pedir.", "Teresa Faria"),
                new Reply("Clara Faria", "Levo os bancos da escola. Quero ficar um pouco no da minha mãe antes de todo mundo chegar. Não precisa ficar comigo.",
                    "Ainda não consigo ir buscar os bancos. A tia Amélia abre a sala se você levar a chave da escola. Vai você. Eu espero.", "Teresa Faria"),
                new Reply("Tomás Faria", "A gente leva os bancos da escola. No da tia Teresa eu vou pôr um livro. Aí ninguém senta. É a regra.",
                    "A vó quer achar o banco da tia Teresa primeiro. Você leva a chave da escola pra ela, tio? Ela tá falando pouco.", "Teresa Faria"),
                new Reply("Amélia Faria", "Levaremos os bancos da escola. Minha irmã pediu que o da Clara ficasse vazio. Eu mesma cuido disso. Ninguém mais encosta.",
                    "Antes preciso da chave da escola. Prometi à minha irmã separar o banco da Clara. E eu não atraso.", "Clara Faria"),
                new Reply("Sara Faria", "Levo os bancos da escola. Vou sentar com a tia Teresa. Ela quer deixar o da Clara livre. Eu não vou puxar assunto.",
                    "Ainda não. Quero tirar os bancos antes que a tia Teresa chegue e conte um a menos. Leva a chave da escola pra minha mãe?", "Clara Faria"),
                new Reply("Teresa Faria", "Vou com os bancos da escola. Minha filha só se sentava quando todos já tinham comido. Deixe o dela livre. Hoje ela é a primeira.",
                    "Preciso de um minuto. A Clara é que vinha comigo buscar os bancos. Leve a chave da escola para a Amélia.", "Clara Faria"),
                new Reply("Tomás Faria", "Vou levar os bancos da escola. A tia Clara sentava na ponta. Eu vou guardar a ponta pra ela. Eu sei que ela não vem. É pra guardar.",
                    "Ainda não. A vó quer pegar o banco da tia Clara. A chave da escola tá com você, tio?", "Clara Faria")),
            new House("Gomes", "a vela, para fazer sombra",
                new Reply("Vítor Gomes", "Vou. Levo a vela do barco. Dá sombra. Se ventar, eu baixo. Se tiver discurso, também."),
                new Reply("André Gomes", "Vamos. A vela do barco dá sombra. Deixa as amarras com o meu pai, amigo. Ele vai refazer as suas de qualquer jeito.")),
            new House("Nogueira", "pão e canecas",
                new Reply("Rita Nogueira", "Vou. Anotado: pão e vinte e duas canecas. Falta a coluna de quem lava. Zero compras, você é o primeiro."),
                new Reply("Bento Nogueira", "Com prazer, freguês! Pão e vinte e duas canecas, por conta da casa. … Doeu um pouco falar isso. Leva um sabonete, pra me animar."),
                new Reply("Joana Nogueira", "Levo o pão e as canecas, querido. Ajudar a cortar as fatias? Imagina, não precisa. Eu tô de pé desde as quatro, mas não precisa."),
                new Reply("Rita Nogueira", "Anotei a receita da mãe palavra por palavra e o pão saiu torto. Conferi três vezes. Vou levar assim mesmo, junto com as canecas.", loss: "Joana Nogueira"),
                new Reply("Bento Nogueira", "Levo as canecas e o pão. É a receita da Joana. Se gostar, fala pra Rita, que foi ela que fez. Ninguém vai pagar nada.", loss: "Joana Nogueira")),
            new House("Moura", "a toalha",
                new Reply("Cecília Moura", "Vou. Faz nove anos que organizo as reuniões e é a primeira vez que me convidam para a mesa. Levo a toalha. A ata fica em casa.")),
            new House("Seixas", "ovos e água da cisterna",
                new Reply("Osvaldo Seixas", "Vou. Água da cisterna numa viagem, ovos da Dalva na outra. Juntos, dá desastre. Eu avisei da última vez.",
                    "Shh. … Ouviu? A cisterna. Fechada. Sem a chave, não vou. A Cecília levou na última reunião."),
                new Reply("Dalva Seixas", "Vamos! Levo os ovos de hoje e meu irmão traz água da cisterna. Só a Cecília não vai. A galinha, meu anjo! A outra vai.",
                    "E a água, meu anjo? A Cecília levou a chave da cisterna! A gente, não a galinha. Enquanto não voltar pro meu irmão, daqui não sai nem ovo."),
                new Reply("Osvaldo Seixas", "Levo os ovos, a água e o banco da Dalva. Range quando a gente senta. Ela nunca quis que eu consertasse. Não vou consertar.",
                    "A Dalva queria água pra todos. Preciso da chave da cisterna que ficou com a Cecília. Só isso. Obrigado.", "Dalva Seixas"),
                new Reply("Dalva Seixas", "Vou levar os ovos e a água. Meu irmão ouvia de longe quando a torneira ficava pingando. Eu vou ter que ir lá olhar.",
                    "Perdi meu irmão e não sei nem onde pôr a mão. E a chave da cisterna ainda não voltou.", "Osvaldo Seixas")),
            new House("Neves", "figos e um prato a mais",
                new Reply("Elisa Neves", "Levo os figos. E mais um prato, pro Joaquim. Se ele vier, senta comigo. Se não vier, você come os dois, meu filho."),
                new Reply("Mauro Neves", "Imagina, chefe, claro que eu vou. Levo os vidros de figo pra minha mãe não pegar peso. E um prato pro pai. Se alguém achar ruim, eu… eu converso."),
                new Reply("Duda Neves", "Nossa, todo mundo na mesma mesa. Vou. A vó leva os figos e eu levo um prato pro vô. Se mandarem ele sentar longe, os figos vão junto."),
                new Reply("Elisa Neves", "Levo os figos que o Mauro colheu. E um prato pro Joaquim. Hoje eu quero meu marido do meu lado.", loss: "Mauro Neves"),
                new Reply("Duda Neves", "O pai sempre carregava os figos. Hoje eu levo. E o prato do vô também. Pesa mais do que parecia.", loss: "Mauro Neves")),
            new House("Costa", "bolo de milho",
                new Reply("Marina Costa", "Levo o bolo de milho. Se alguém perguntar, a beirada queimada é de propósito. Se ninguém perguntar, também."),
                new Reply("Inês Costa", "Vamos, e você vai comer, olheira. É bolo de milho. Guardo um pedaço pra quem chegar depois. Sempre chega alguém depois."),
                new Reply("Inês Costa", "Vou fazer o bolo de milho da Marina. Você raspa a forma comigo? Ela falava que era a única parte que prestava.", loss: "Marina Costa"))
        };

        private static readonly string[] Posts = { "Lampião do percurso 2 (v3 — Galpão do cais)", "Lampião do cais (v3)", "Poste 209 — cais meio", "Poste 209 — cais escada",
            "Lampião (v3 — cais_largo)", "Poste 209 — largo sul", "Poste 209 — largo centro" };
        private static readonly Vector3[] Extra = { new Vector3(392.2f, 5.5f, -22.6f), new Vector3(397.6f, 7f, 2.4f), new Vector3(405.6f, 7f, -8.6f) };
        private static readonly Vector3 Easel = new Vector3(399.4f, 7f, -6.6f);

        private readonly List<Lamp> lamps = new List<Lamp>();
        private VillageNightLights[] lights;
        private CaisPlayerController walker;
        private Transform torch, flame;
        private Light glow;
        private bool room, water, tape, listed, burning, dark;
        private float fuel, wind = 3f, nextCheck;
        private bool blowing, warned;

        private sealed class Lamp
        {
            internal Vector3 Place;
            internal Light Own;
            internal Transform Body;
            internal GameObject Flame;
            internal bool Lit;
        }

        internal IReadOnlyList<House> Houses => houses;
        internal bool Listed => listed;
        internal int Lit => lamps.Count(lamp => lamp.Lit);
        internal float Fuel => fuel;
        internal bool PathLit => lamps.Count > 0 && Lit == lamps.Count;
        internal bool Blowing => blowing;
        internal override bool Running => burning;

        internal const string Coast = "M08_Costa";
        // O caminho dos lampiões passa por todas as paradas de baixo. Com a chama na mão, a dupla fica na encosta.
        internal override QuietZone? Quiet => burning ? new QuietZone(new Vector3(388f, 4f, -25f), 45f, true) : (QuietZone?)null;

        private bool Knows => Campaign.Day >= 2 && Campaign.Day <= Prototype.Campaign.LastDay && Scenes.HasPlayed(Secret);
        private bool Inviting => Knows && Campaign.Day == Prototype.Campaign.LastDay;

        /// <summary>As casas que ainda não responderam, ou nulo com a mesa completa. Quem morreu não conta; Joaquim já sabe e vem.</summary>
        internal string Missing
        {
            get
            {
                List<string> left = houses.Where(house => !house.Coming && house.People.Any(name => !Campaign.IsDead(name))).Select(house => house.Name).ToList();
                return left.Count == 0 ? null : string.Join(", ", left);
            }
        }

        internal override MissionMeter? Meter => !burning ? (MissionMeter?)null
            : new MissionMeter("Item_Acendedor", blowing || warned ? "Vento: parar" : $"Lampiões {Lit}/{lamps.Count}", share: fuel);

        protected override void Prepare()
        {
            walker = Player.GetComponent<CaisPlayerController>();
            PrepareReturns();
            PrepareSeats();
            PrepareCallers();
            PrepareHouses();
            PrepareReport();
            GameObject list = Put("Quadro", Ground(Easel), 225f);
            list.AddComponent<BoxCollider>();
            Spot(Easel + Vector3.up, 2f, () => Knows ? "Ler a lista da mesa" : null, () => Dialogue.OpenScreen(new TableScreen(this)), reaching: true)
                .Thing = () => list.transform;
            PrepareLamps();
        }

        // Devoluções

        private void PrepareReturns()
        {
            Physics.Raycast(new Vector3(407.4f, 8.35f, -7.1f), Vector3.right, out RaycastHit wall, 4f, ~0, QueryTriggerInteraction.Ignore);
            Vector3 nail = wall.collider != null ? wall.point + Vector3.left * .04f : new Vector3(409.5f, 8.35f, -7.1f);
            GameObject key = Item(RoomKey, "Chave da sala", "Pegar a chave do prego", nail, 0f, "Uma chave com etiqueta: “sala dos fundos”.", "Metal", () => Knows, Follow, 2f, 1.6f);
            key.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.left);

            Talk("Amélia Faria", "A etiqueta diz “sala dos fundos”. É da escola?",
                "É. Tranquei a sala no dia em que ninguém quis sentar ao lado de ninguém. Deixei a chave à vista, para ver quem trazia de volta. Demoraram. Vou abrir.", null,
                () => Dialogue.Has(RoomKey), () => Return(RoomKey, ref room, "Sala reaberta", "Amélia tirou os bancos do escuro"));
            Talk("Cecília Moura", "Quem ficou com a chave da cisterna?",
                "Eu. Duas casas brigavam por ela na última reunião. Guardei a chave e a briga acabou. A conversa entre as duas também. Isso não foi para a ata. O visitante pode levar.", null,
                () => Knows && !water && !Dialogue.Has(CisternKey), () =>
                {
                    Dialogue.Give(CisternKey, "Chave da cisterna", "Pesada, com o ferro gasto na ponta.");
                    Follow();
                });
            Kept(CisternKey, "Chave da cisterna", "Pegar a chave da cisterna", new Vector3(384.08f, 7.24f, -8.02f), 60f, "Pesada, com o ferro gasto na ponta.",
                () => Knows && !water, () => water, Follow);
            Talk("Osvaldo Seixas", "A ponta dessa chave tá gasta. Ainda abre a cisterna?",
                "Abre. É só levantar um pouco na hora de girar. Shh. … Ouviu? Ela tá esperando. Deixa comigo. Hoje a água corre pros dois lados.", null,
                () => Dialogue.Has(CisternKey), () => Return(CisternKey, ref water, "Água de todos", "Osvaldo voltou a cuidar da cisterna"));
            Talk("Lara", "Lara, você ainda tem a gravação da Rosa?",
                "Tenho, e ninguém ouviu. Nem o Breno, que pediu de boca cheia. Depois que falou da Celina, ela ficou um tempão calada, olhando a rede. Leva, gênio. Só a Rosa decide quem ouve.", null,
                () => Knows && !tape && !Dialogue.Has(Tape), () =>
                {
                    Dialogue.Give(Tape, "Gravação de Rosa", "Rosa fala de Celina. A decisão é dela.");
                    Follow();
                });
            Talk("Rosa Marçal", "Trouxe a gravação. Quer ficar com ela?",
                "Quero. Achei que ia apagar, mas vou guardar. Na mesa ninguém toca essa fita, ouviu? Da minha irmã eu conto com a minha boca, quando eu quiser. Agora vai lavar essa mão, criatura.", "M08_Rosa",
                () => Dialogue.Has(Tape), () => Return(Tape, ref tape, "A voz é de Rosa", "Ela guarda a gravação e conta quando quiser"));
        }

        private void Return(string item, ref bool done, string title, string detail)
        {
            Dialogue.Take(item);
            done = true;
            Board.Win(title, detail, Player.position);
            Follow();
        }

        // O relato da véspera: ninguém mente, e ninguém é perguntado sobre a data.
        private void PrepareReport()
        {
            Func<bool> silent = () => Campaign.Day == Prototype.Campaign.LastDay && Campaign.Police.Present && !Campaign.Police.Tipped;
            const string asked = "Os policiais já perguntaram alguma coisa a você?";
            Talk("Vítor Gomes", asked,
                "Se eu tinha visto um bote. Vi, perto da cabeça de pedra, do lado de lá. Faz uns dez dias. Eles não perguntaram quando. Amanhã cedo vão até lá na lancha.",
                Coast, silent, Campaign.Police.Tip);
            Talk("André Gomes", asked,
                "Perguntaram de bote. Meu pai falou de um que a gente viu do outro lado da pedra. Era verdade, só que faz uns dez dias. Eles saem amanhã cedo.",
                Coast, silent, Campaign.Police.Tip);
        }

        // As casas

        private bool Willing(House house) => Campaign.Grudge(house.Name) == null && Seated(house) && Ready(house);

        // Os lugares de quem morreu (spec 259)

        // 1, o objeto está com Nilo; 2, no banco do largo.
        private readonly Dictionary<string, int> seats = new Dictionary<string, int>();
        private readonly Dictionary<string, GameObject> keepsakes = new Dictionary<string, GameObject>();
        // Junto da lista, que fica a um passo.
        private static readonly Vector3 Bench = new Vector3(400f, 7.04f, -5f);

        private int SeatOf(string dead) => seats.TryGetValue(dead, out int state) ? state : 0;

        /// <summary>Quem desta casa morreu e ainda não tem lugar guardado; nulo, ninguém.</summary>
        private string Unseated(House house) =>
            FeastTies.Seats.Keys.FirstOrDefault(dead => Campaign.IsDead(dead) && Prototype.Campaign.HouseOf(dead) == house.Name && SeatOf(dead) < 2);

        private bool Seated(House house) => Unseated(house) == null;

        private void PrepareSeats()
        {
            foreach (var (dead, seat) in FeastTies.Seats)
            {
                House house = houses.First(one => one.Name == Prototype.Campaign.HouseOf(dead));
                bool Waits() => Inviting && Campaign.IsDead(dead) && SeatOf(dead) == 0;
                Talk(seat.Mourner, seat.Question, seat.Answer, null, () => Waits() && !Campaign.IsDead(seat.Mourner), () =>
                {
                    seats[dead] = 1;
                    Dialogue.Give(FeastTies.Parcel, "Embrulho para a mesa", seat.Thing + ", para o banco do largo.");
                    Follow();
                });
                foreach (var (person, answer) in seat.Kin)
                    Talk(person, Invitation, answer, null, () => Inviting && !house.Coming && !Campaign.IsDead(person) && Campaign.IsDead(dead) &&
                        SeatOf(dead) < 2 && Campaign.Grudge(house.Name) == null && !Campaign.Owes(person), () =>
                    {
                        house.Asked = true;
                        Follow();
                    });
            }
            Spot(Bench + Vector3.up * .5f, 2.2f, () => Carried is { } dead ? "Guardar o lugar de " + dead.Split(' ')[0] : null, () =>
            {
                string dead = Carried;
                seats[dead] = 2;
                // Com dois lutos ao mesmo tempo, o outro embrulho continua na bolsa.
                if (Carried == null) Dialogue.Take(FeastTies.Parcel);
                MissionBoard.Sound("Item_Pano", .6f);
                ShowKeepsakes();
                string name = dead.Split(' ')[0];
                Board.Win("Lugar guardado", $"{FeastTies.Seats[dead].Thing} espera a mesa no largo", Bench);
                Dialogue.Note("lugar_" + dead, false, "Banco do largo", "Largo", $"Deixei no banco do largo o que a família escolheu para o lugar de {name}: {FeastTies.Seats[dead].Thing}.");
                Follow();
            }, reaching: true);
        }

        private string Carried => seats.FirstOrDefault(pair => pair.Value == 1).Key;

        private void ShowKeepsakes()
        {
            int nth = 0;
            foreach (string dead in FeastTies.Seats.Keys)
            {
                if (SeatOf(dead) != 2) continue;
                if (!keepsakes.ContainsKey(dead))
                    keepsakes[dead] = Put(FeastTies.Seats[dead].Model, Ground(Bench + Vector3.right * (.3f * nth - .15f)), 20f * nth);
                nth++;
            }
        }

        /// <summary>O que vai à mesa da festa no lugar de quem morreu.</summary>
        internal IEnumerable<string> Keepsakes => FeastTies.Seats.Where(pair => SeatOf(pair.Key) == 2).Select(pair => pair.Value.Model);

        // Quem voltou a si ajuda a chamar (spec 259)

        private readonly HashSet<string> callers = new HashSet<string>();
        private readonly Dictionary<string, List<string>> brought = new Dictionary<string, List<string>>();

        private int CuredOn(string person) => FeastTies.CuredOn(person, day => Scenes.HasPlayed(Prototype.Campaign.Cure(day)));

        /// <summary>Alguém que voltou a si e ainda não foi chamado a ajudar; nulo, ninguém.</summary>
        private string FreeCaller => FeastTies.Callers.Keys.FirstOrDefault(person => !callers.Contains(person) && CuredOn(person) > 0 && !Campaign.Owes(person));

        private void PrepareCallers()
        {
            foreach (var (person, caller) in FeastTies.Callers)
                Talk(person, FeastTies.Ask, caller.Answer, null, () => Inviting && !callers.Contains(person) && CuredOn(person) > 0 && !Campaign.Owes(person) &&
                    houses.Any(house => !house.Coming), () =>
                {
                    callers.Add(person);
                    Follow();
                });
        }

        // Cada casa vem assim que nada mais a segura: a visita abre a porta, mas não resolve o que Nilo deve.
        private void AnswerCallers()
        {
            if (!Inviting || Board.Paused) return;
            foreach (string person in callers)
            foreach (string name in FeastTies.HousesOf(person, Board.Get<MemoryWalk>()?.Walked(CuredOn(person)) == true))
            {
                House house = houses.First(one => one.Name == name);
                if (house.Coming || !Willing(house) || house.People.All(Campaign.IsDead)) continue;
                if (!brought.TryGetValue(person, out List<string> list)) brought[person] = list = new List<string>();
                if (!list.Contains(name)) list.Add(name);
                Accept(house, person);
                // Um aviso de cada vez.
                return;
            }
        }

        /// <summary>A parte da festa na última página.</summary>
        internal string Account()
        {
            List<string> lost = Prototype.Campaign.Victims.Where(Campaign.IsDead).ToList();
            return FeastTies.Account(brought.Select(pair => (pair.Key, (IReadOnlyList<string>)pair.Value.Where(name => houses.First(house => house.Name == name).Coming).ToList())),
                lost.Where(dead => SeatOf(dead) == 2).ToList(), lost.Where(dead => SeatOf(dead) != 2).ToList());
        }

        private bool Ready(House house) => house.Name switch
        {
            "Marçal" => tape, "Faria" => room, "Seixas" => water, "Batista" => listed, _ => true
        };

        private void PrepareHouses()
        {
            Func<string, bool> isDead = Campaign.IsDead;
            foreach (House house in houses)
            foreach (Reply reply in house.Replies)
            {
                bool Asks() => Inviting && !house.Coming && house.Applies(reply, isDead);
                string invitation = house.People.Length == (reply.Loss == null ? 1 : 2) ? "Vai ter mesa no largo hoje. Você vem?" : Invitation;
                Talk(reply.Person, invitation, reply.Answer, null, () => Asks() && Willing(house), () => Accept(house));
                if (reply.Refusal != null)
                    Talk(reply.Person, invitation, reply.Refusal, null, () => Asks() && Campaign.Grudge(house.Name) == null && Seated(house) && !Ready(house), () =>
                    {
                        house.Asked = true;
                        Follow();
                    });
            }
            PrepareGrudges(isDead);
            Talk("Joaquim Neves", "Você também vem?", "Levo as mudas de tempero, doutor. Faz tantas colheitas que nem lembro de que lado eu sentava. Vou sentar nos dois. O nosso assunto fica aqui.",
                null, () => Inviting && !isDead("Mauro Neves"));
            Talk("Joaquim Neves", "Você também vem?", "Vou me sentar com a Elisa. Levo as mudas de tempero que o meu filho plantou. Fundo demais. Vingaram todas.",
                null, () => Inviting && isDead("Mauro Neves"));
        }

        // O preço do chute (spec 254): a casa de quem voltou a si sem explicação não se senta à mesa até ouvir a verdade.
        private void PrepareGrudges(Func<string, bool> isDead)
        {
            foreach (House house in houses)
            foreach (string person in house.People)
            foreach (string cured in Grudges.Healed)
            {
                if (Grudges.Refusal(person, cured) is not { } refusal) continue;
                Talk(person, Invitation, refusal, null, () => Inviting && !house.Coming && !isDead(person) &&
                    (Campaign.Owes(person) ? cured == person : Campaign.Grudge(house.Name) == cured), () =>
                    {
                        house.Asked = true;
                        Follow();
                    });
            }
            foreach (string cured in Grudges.Healed)
                Talk(cured, Grudges.Confession, Grudges.Forgiveness(cured), null,
                    () => Campaign.Day <= Prototype.Campaign.LastDay && Campaign.Owes(cured), () =>
                    {
                        Campaign.Admit(cured);
                        Follow();
                    });
        }

        private void Accept(House house, string caller = null)
        {
            house.Coming = true;
            MissionBoard.Sound("Etapa", .7f);
            int left = houses.Count(other => !other.Coming);
            if (left == 0) Board.Win("Mesa completa", "Cada casa leva o que quis levar", Player.position);
            else Dialogue.Tell((caller == null ? $"A casa {house.Name} vem. " : $"{caller.Split(' ')[0]} chamou a casa {house.Name}. Ela vem. ") +
                (left == 1 ? "Falta uma casa." : $"Faltam {left} casas."));
            Follow();
        }

        internal void Settle()
        {
            listed = true;
            Dialogue.Note("M08_Lista", false, "Lista da mesa", "Largo", "A lista da mesa foi copiada da folha do embarque. Ivo estava riscado nela, mas nunca assinou o embarque.");
            Board.Win("O nome volta", "Ivo não embarcou. O risco saiu da lista", Easel + Vector3.up);
            Follow();
        }

        // Os lampiões

        private void PrepareLamps()
        {
            lights = FindObjectsByType<VillageNightLights>(FindObjectsSortMode.None);
            foreach (string post in Posts)
            {
                Transform found = Board.Locate(post);
                Light own = found != null ? found.GetComponentInChildren<Light>(true) : null;
                if (own == null)
                {
                    Debug.LogError("Falta o lampião " + post);
                    continue;
                }
                AddLamp(new Lamp { Place = found.position, Own = own, Body = found });
            }
            foreach (Vector3 place in Extra)
            {
                Vector3 foot = Ground(place, 2f);
                GameObject post = Put("Lampiao", foot);
                post.AddComponent<BoxCollider>();
                GameObject fire = Put("Chama", foot + Vector3.up * 1.72f, 0f, null, .8f);
                Glow(fire);
                Light shine = fire.AddComponent<Light>();
                shine.type = LightType.Point;
                shine.color = new Color(1f, .66f, .34f);
                shine.range = 8f;
                shine.intensity = 2f;
                fire.SetActive(false);
                AddLamp(new Lamp { Place = foot, Flame = fire, Body = post.transform });
            }

            GameObject spare = Item(Lighter, "Acendedor", "Pegar o acendedor", new Vector3(375.79f, 2.88f, -41.07f), 0f, "Uma vara com pavio. Dez lampiões, do cais ao largo.", "Bolsa",
                () => Inviting && !Dialogue.Has(Lighter) && Campaign.IsDead("Marina Costa"), Follow);
            // Deitado na beira da bancada, que acompanha a parede.
            spare.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            spare.AddComponent<MissionPresence>().Seen = () => Inviting && Campaign.IsDead("Marina Costa") && !Dialogue.Has(Lighter);
            Talk("Marina Costa", "Posso acender os lampiões do cais até o largo?",
                "São dez. Leva o acendedor. Se o vento assobiar, para. A chama não ganha corrida contra o vento, campeão. Apagou? Volta a um lampião aceso. E finge que foi de propósito.", null,
                () => Inviting && !Dialogue.Has(Lighter), () =>
                {
                    Dialogue.Give(Lighter, "Acendedor", "Uma vara com pavio. Dez lampiões, do cais ao largo.");
                    Follow();
                });
            Talk("Inês Costa", "Você sabe onde a Marina guardava o acendedor?",
                "Na bancada do Armazém do cais. Quando o vento assobiava, ela parava. Eu achava que era pra me esperar. Ela dizia que era pra proteger a chama. Nem piscava.", null,
                () => Inviting && !Dialogue.Has(Lighter) && Campaign.IsDead("Marina Costa"));

            torch = Put(Lighter, Vector3.zero).transform;
            flame = Put("Chama", Vector3.zero, 0f, torch, 1f).transform;
            flame.localPosition = new Vector3(0f, 1.02f, 0f);
            Glow(flame.gameObject);
            glow = flame.gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, .66f, .34f);
            glow.range = 5f;
            torch.gameObject.SetActive(false);
        }

        private void AddLamp(Lamp lamp)
        {
            lamps.Add(lamp);
            Spot(lamp.Place + Vector3.up, 2.2f, () => !Inviting || !Dialogue.Has(Lighter) ? null
                : !lamp.Lit ? burning || Lit == 0 ? "Acender o lampião" : null
                : !burning && Lit < lamps.Count ? "Avivar a chama" : null, () => Touch(lamp), reaching: true).Thing = () => lamp.Body;
        }

        private void Touch(Lamp lamp)
        {
            fuel = 1f;
            if (!burning)
            {
                burning = true;
                blowing = warned = false;
                wind = UnityEngine.Random.Range(3f, 4.5f);
                torch.gameObject.SetActive(true);
            }
            MissionBoard.Sound("Lampiao_Acender");
            if (lamp.Lit) return;
            lamp.Lit = true;
            Show(lamp);
            MissionBurst.Sparks(lamp.Place + Vector3.up * 2f, 10);
            if (Lit < lamps.Count) return;
            burning = false;
            torch.gameObject.SetActive(false);
            Board.Win("Caminho aceso", "Do cais ao largo, ninguém chega no escuro", lamp.Place + Vector3.up * 2f);
            Follow();
        }

        private void Show(Lamp lamp)
        {
            if (lamp.Own != null) Force(lamp, lamp.Lit);
            else lamp.Flame.SetActive(lamp.Lit);
        }

        private void Force(Lamp lamp, bool? lit)
        {
            foreach (VillageNightLights group in lights) group.Force(lamp.Own, lit);
        }

        private void Burn(float dt)
        {
            wind -= dt;
            if (wind <= 0f && !warned && !blowing)
            {
                warned = true;
                wind = Warning;
                MissionBoard.Sound("Vento_Rajada");
            }
            else if (wind <= 0f && warned)
            {
                warned = false;
                blowing = true;
                wind = Gust;
            }
            else if (wind <= 0f)
            {
                blowing = false;
                wind = UnityEngine.Random.Range(3.2f, 5.2f);
            }
            bool walking = walker.GroundSpeed > .4f;
            fuel -= dt * (1f / FlameSeconds + (blowing && walking ? GustDrain : 0f));
            if (blowing && UnityEngine.Random.value < dt * 14f)
                MissionBurst.Dust(Player.position + new Vector3(UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(.2f, 1.6f), UnityEngine.Random.Range(-3f, 3f)), 2);

            // A vara vai na mão direita; a chama deita com o vento.
            torch.SetPositionAndRotation(Player.position + Player.right * .34f + Player.forward * .22f + Vector3.up * .95f, Player.rotation * Quaternion.Euler(14f, 0f, -8f));
            float lean = blowing ? 55f + 10f * Mathf.Sin(Time.time * 30f) : warned ? 25f : 4f * Mathf.Sin(Time.time * 9f);
            flame.rotation = Quaternion.Euler(0f, 45f, 0f) * Quaternion.Euler(lean, 0f, 0f);
            flame.localScale = Vector3.one * Mathf.Lerp(.35f, 1.25f, fuel) * (1f + .08f * Mathf.Sin(Time.time * 17f));
            glow.intensity = 1.6f * fuel;
            if (fuel > 0f) return;
            burning = blowing = warned = false;
            torch.gameObject.SetActive(false);
            MissionBoard.Sound("Negar", .6f);
            MissionBurst.Dust(Player.position + Vector3.up * 1.6f, 6);
            Dialogue.Tell("A chama apagou. Os lampiões acesos continuam: avivar em qualquer um deles.");
        }

        private void Update()
        {
            if (burning && !Board.Paused) Burn(Time.deltaTime);
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + .5f;
            // No terceiro dia, o caminho só acende pela mão de Nilo.
            if (dark != Inviting)
            {
                dark = Inviting;
                foreach (Lamp lamp in lamps)
                    if (dark) Show(lamp);
                    else if (lamp.Own != null) Force(lamp, null);
            }
            // Quem já tinha aceitado volta atrás quando alguém da casa é curado no chute.
            foreach (House house in houses)
                if (house.Coming && Campaign.Grudge(house.Name) is { } hurt)
                {
                    house.Coming = false;
                    house.Asked = true;
                    Dialogue.Tell($"A casa {house.Name} voltou atrás. {hurt.Split(' ')[0]} quer saber como eu sabia.");
                }
            AnswerCallers();
            Follow();
        }

        // Próximo passo

        private void Follow()
        {
            string next = null;
            if (Campaign.Day >= 2 && Campaign.Day <= Prototype.Campaign.LastDay && !Scenes.HasPlayed(Secret))
                next = Scenes.HasPlayed("M04_Joaquim") ? "Voltar à ilhota. Joaquim sabe por que trinta não fecha a conta." : null;
            else if (Knows)
            {
                House stuck = Stuck;
                string[] left = houses.Where(house => !house.Coming).Select(house => house.Name).ToArray();
                next = Dialogue.Has(RoomKey) ? "Devolver a chave da sala a Amélia, no salão."
                    : Dialogue.Has(CisternKey) && !Campaign.IsDead("Osvaldo Seixas") ? "Levar a chave da cisterna a Osvaldo, na borda dela."
                    : Dialogue.Has(Tape) ? "Devolver a gravação a Rosa, no cais."
                    : !Inviting ? Everything ? "No terceiro dia, chamar cada casa para a mesa do largo." : "Antes da mesa, devolver o que não é seu: a chave da escola, a da cisterna, a gravação de Rosa. E ler a lista no largo."
                    : stuck != null && Campaign.Grudge(stuck.Name) is { } hurt ? $"Contar a {hurt.Split(' ')[0]} que foi palpite. Sem isso, a casa {stuck.Name} não vem."
                    : Carried is { } gone ? $"Guardar o lugar de {gone.Split(' ')[0]} no banco do largo, perto da lista."
                    : stuck != null && Unseated(stuck) is { } missed ? $"Falar com {FeastTies.Seats[missed].Mourner.Split(' ')[0]} sobre o lugar de {missed.Split(' ')[0]} na mesa."
                    : stuck != null ? stuck.Name switch
                    {
                        "Marçal" => "Pedir a Lara a gravação de Rosa.", "Faria" => "Procurar a chave da sala, num prego da parede da escola.",
                        "Seixas" => "Buscar a chave da cisterna com Cecília, no salão até as 11h e depois no largo, ou na mesa da casa dela.", _ => "Ler a lista da mesa, no largo, e conferir os nomes riscados."
                    }
                    : left.Length > 0 && FreeCaller is { } friend ? $"Pedir a {friend.Split(' ')[0]} que ajude a chamar as casas."
                    : left.Length > 0 ? "Chamar as casas para a mesa do largo: " + string.Join(", ", left.Take(3)) + (left.Length > 3 ? $" e mais {left.Length - 3}." : ".")
                    : Lit < lamps.Count ? Dialogue.Has(Lighter) ? "Acender os dez lampiões, do cais ao largo, antes de escurecer."
                        : Campaign.IsDead("Marina Costa") ? "Buscar o acendedor na bancada do Armazém do cais." : "Pedir o acendedor a Marina, perto da casa dela, acima da casa dos Batista."
                    : "A mesa está posta. Esperar o pôr do sol no largo.";
            }
            Dialogue.SetLead(Lead, next);
        }

        /// <summary>A casa que já foi chamada e espera alguma coisa de Nilo.</summary>
        private House Stuck => houses.FirstOrDefault(house => house.Asked && !house.Coming && !Willing(house));

        /// <summary>Falta entregar ou buscar algo certo, e o caderno já diz o quê.</summary>
        private bool OnErrand => Dialogue.Has(RoomKey) || Dialogue.Has(CisternKey) && !Campaign.IsDead("Osvaldo Seixas") || Dialogue.Has(Tape) || Carried != null || Stuck != null;

        private bool Everything => room && water && tape && listed;

        private Vector3? NextLamp => lamps.Where(lamp => !lamp.Lit).OrderBy(lamp => (lamp.Place - Player.position).sqrMagnitude)
            .Select(lamp => (Vector3?)(lamp.Place + Vector3.up)).FirstOrDefault();

        internal override CompanionHints.Hint HintFor(string lead) => lead != Lead ? null
            : !Knows ? CompanionHints.Make("M08-joaquim", CompanionHints.Says("Lara", "Ficou pergunta pro Joaquim? Ainda dá tempo de voltar à ilhota."))
            : !Inviting || OnErrand ? null
            : houses.All(house => house.Coming) ? Lit == lamps.Count || !Dialogue.Has(Lighter) ? null
                : CompanionHints.Make("M08-luz", CompanionHints.Says("Breno", "Vento assobiou? Para e protege a chama. Se apagar, volta a um lampião aceso.")).Toward(() => NextLamp)
            : CompanionHints.Make("M08-casas", CompanionHints.Says("Lara", "Chama uma pessoa de cada casa. Se hesitar, escuta o motivo. De boca fechada."),
                CompanionHints.Says("Breno", "Eu carrego os bancos e provo a comida. Você só chama o pessoal. Moleza.")).Toward(() => Dialogue.Nearest(name => houses.Any(house => !house.Coming && house.People.Contains(name))));

        internal override void Capture(SavedPage page)
        {
            page.Write("sala", room);
            page.Write("agua", water);
            page.Write("fita", tape);
            page.Write("lista", listed);
            foreach (House house in houses)
            {
                page.Write("vem " + house.Name, house.Coming);
                page.Write("pediu " + house.Name, house.Asked);
            }
            for (int i = 0; i < lamps.Count; i++) page.Write("lampiao" + i, lamps[i].Lit);
            foreach (var (dead, state) in seats) page.Write("lugar " + dead, state);
            foreach (string person in callers) page.Write("chama " + person, true);
            foreach (var (person, list) in brought)
                foreach (string house in list) page.Write("trouxe " + person + house, true);
        }

        /// <summary>Os lampiões acendem no primeiro <see cref="Update"/>, que confere o dia.</summary>
        internal override void Restore(SavedPage page)
        {
            room = page.Is("sala");
            water = page.Is("agua");
            tape = page.Is("fita");
            listed = page.Is("lista");
            foreach (House house in houses)
            {
                house.Coming = page.Is("vem " + house.Name);
                house.Asked = page.Is("pediu " + house.Name);
            }
            for (int i = 0; i < lamps.Count; i++) lamps[i].Lit = page.Is("lampiao" + i);
            seats.Clear();
            foreach (string dead in FeastTies.Seats.Keys)
                if (page.Count("lugar " + dead) is var state && state > 0) seats[dead] = state;
            ShowKeepsakes();
            callers.Clear();
            brought.Clear();
            foreach (string person in FeastTies.Callers.Keys)
            {
                if (!page.Is("chama " + person)) continue;
                callers.Add(person);
                brought[person] = houses.Where(house => page.Is("trouxe " + person + house.Name)).Select(house => house.Name).ToList();
            }
        }

        internal override IEnumerable<(string Name, Action Go)> Rehearsals
        {
            get
            {
                yield return ("M08: mesa completa", () =>
                {
                    room = water = tape = listed = true;
                    foreach (House house in houses) house.Coming = true;
                    Follow();
                });
                yield return ("M08: acendedor", () => Dialogue.Give(Lighter, "Acendedor", "Dez lampiões, do cais ao largo."));
            }
        }
    }

    /// <summary>Só mostra o objeto enquanto a condição vale.</summary>
    internal sealed class MissionPresence : MonoBehaviour
    {
        internal Func<bool> Seen;
        private Renderer[] parts;

        private void Awake() => parts = GetComponentsInChildren<Renderer>(true);

        private void LateUpdate()
        {
            bool seen = Seen == null || Seen();
            foreach (Renderer part in parts) part.enabled = seen;
        }
    }

    /// <summary>A lista da mesa ao lado da folha do embarque; depois de corrigida, mostra o que cada casa leva.</summary>
    internal sealed class TableScreen : MissionScreen
    {
        private static readonly (string Name, string Reply)[] Struck =
        {
            ("Tripulação do barco", "A tripulação assinou o embarque. Este risco está certo."),
            ("Ivo Batista", null),
            ("Visita de domingo", "A visita assinou e foi embora no domingo. Este risco está certo.")
        };
        private readonly FeastMission mission;
        private string reply = "Os nomes riscados foram copiados da folha do embarque. Qual deles não devia estar riscado?";

        internal TableScreen(FeastMission mission) => this.mission = mission;

        internal override void Draw(float width, float height)
        {
            var sheet = new Rect(width * .5f - 340f, 16f, 680f, height - 92f);
            Owner.ScreenSheet(width, height, sheet, mission.Listed ? "Quem vem para a mesa" : "Lista da mesa e folha do embarque");
            float y = sheet.y + 90f, x = sheet.x + 46f;
            if (mission.Listed)
            {
                foreach (FeastMission.House house in mission.Houses)
                {
                    Owner.ScreenText(new Rect(x, y, 170f, 0f), "Casa " + house.Name, small: true);
                    Owner.ScreenText(new Rect(x + 180f, y, 400f, 0f), house.Coming ? "vem, com " + house.Brings : "ainda não respondeu", small: true);
                    y += 27f;
                }
                Owner.ScreenText(new Rect(x, y, 170f, 0f), "Joaquim", small: true);
                Owner.ScreenText(new Rect(x + 180f, y, 400f, 0f), "vem, com mudas de tempero", small: true);
            }
            else
            {
                Owner.ScreenText(new Rect(x, y, 270f, 0f), "Riscados na lista da mesa", small: true);
                float right = sheet.x + 350f;
                Owner.ScreenText(new Rect(right, y, 280f, 0f), "Assinaturas do embarque", small: true);
                y += 34f;
                for (int i = 0; i < Struck.Length; i++)
                {
                    int index = i;
                    Owner.ScreenOption(new Rect(x, y, 260f, 36f), Struck[i].Name, () => Choose(index));
                    Owner.ScreenText(new Rect(right, y + 7f, 280f, 0f), Struck[i].Name + (Struck[i].Reply == null ? ": ______" : ": assinado"), small: true);
                    y += 48f;
                }
                Owner.ScreenText(new Rect(x, y + 14f, sheet.width - 92f, 0f), reply);
            }
            Owner.ScreenBack(width, sheet.yMax + 12f);
        }

        internal void Choose(int index)
        {
            if (Struck[index].Reply != null)
            {
                reply = Struck[index].Reply;
                MissionBoard.Sound("Negar", .5f);
                return;
            }
            MissionBoard.Sound("Etapa");
            mission.Settle();
            Owner.CloseScreen();
        }
    }
}
