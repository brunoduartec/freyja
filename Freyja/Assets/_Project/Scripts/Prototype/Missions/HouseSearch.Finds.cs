using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    // O que há para olhar em cada lugar e o que cada coisa conta. História nova da spec 256: a mão do possuído repete e
    // desfaz; o que Maura fez está sempre inteiro.
    internal sealed partial class HouseSearch
    {
        private const string Artur = "Artur Marçal", Rosa = "Rosa Marçal", Nuno = "Nuno Pires", Rita = "Rita Nogueira",
            Marcal = "Casa de Artur Marçal", Pires = "Casa dos Pires", Nogueira = "Casa dos Nogueira", Batista = "Casa dos Batista",
            Faria = "Casa de Amélia Faria", Neves = "Casa dos Neves", Seixas = "Casa dos Seixas";

        private static Look See(string first, string then = null, string note = null, params string[] pieces) =>
            new Look { First = first, Then = then, Note = note, Pieces = pieces };

        private static string[] Same(string line, int times) => Enumerable.Repeat(line, times).ToArray();

        /// <summary>Algo que já está na cena: uma frase, sem registro.</summary>
        private static Find Aside(string id, string house, string label, float x, float y, float z, string text, int from = 1, int to = 4) =>
            new Find { Id = id, House = house, Label = label, Place = new Vector3(x, y, z), From = from, To = to, Clear = See(text) };

        private static Find Gift(string id, string house, string model, string label, Vector3 place, float turn, string source, string first, string then, string note) =>
            new Find
            {
                Id = id, House = house, Model = model, Label = label, Place = place, Turn = turn, Held = true, Source = source, Where = house,
                Clear = See(first, then, note)
            };

        internal static readonly Find[] All =
        {
            // Dia 1 · Artur e Rosa
            new Find
            {
                Id = "ArturTiras", House = Marcal, Model = "Cesto_Papeis", Label = "Juntar as tiras do cesto", Place = new Vector3(378.25f, 1.77f, -36.9f), Turn = 20f,
                From = 1, To = 1, Craft = Craft.Order, Owner = Artur, Source = "Cesto de papéis", Where = Marcal,
                Clear = See("Uma folha rasgada em tiras. Escolha duas para trocar de lugar.",
                    "É a licença para o marinheiro dormir em terra, com a assinatura de Artur embaixo. O nome do homem foi riscado até furar o papel.",
                    "Artur autorizou o marinheiro a dormir em terra, assinou, riscou o nome do morto até furar o papel e rasgou a folha.",
                    "Dorme em terra,", "só esta noite:", "João, marinheiro.", "Eu autorizo.", "Artur Marçal"),
                Guilty = See("Uma folha rasgada em tiras. Escolha duas para trocar de lugar.",
                    "Não importa a ordem. É o mesmo nome em todas. Na última, ele para no meio e começa de novo por cima.",
                    "Na folha que Artur rasgou só há o nome dele, linha após linha. A última para no meio e começa de novo por cima.", Same("Artur Marçal", 5))
            },
            new Find
            {
                Id = "RosaFio", House = Marcal, Model = "Rede_Fio", Label = "Puxar o fio da rede", Place = new Vector3(381.3f, 1.78f, -37.2f), Turn = 160f,
                From = 1, To = 1, Craft = Craft.Thread, Owner = Rosa, Source = "Rede no chão", Where = Marcal,
                Clear = See("Uma ponta solta sai do pano da rede.", "O fio está manchado, mas a carreira foi até o fim, nó por nó.",
                    "O fio da rede de Rosa tem sangue seco no meio. Ela cortou a mão e acabou a carreira assim mesmo.",
                    "Um nó firme.", "Outro, igual ao primeiro.", "Aqui o fio está escuro. É sangue seco.", "Depois da mancha, mais nós. Todos firmes."),
                Guilty = See("Uma ponta solta sai do pano da rede.", "É sempre o mesmo nó, feito e desfeito no mesmo ponto. A rede não andou uma malha.",
                    "Na rede de Rosa, o mesmo nó foi feito e desfeito muitas vezes, no mesmo ponto. A carreira não andou.",
                    "Um nó firme.", "O seguinte já foi desmanchado.", "Outro, no mesmo lugar do anterior.", "Desmanchado também. O fio está gasto só aqui.")
            },
            Gift("MauraAgulha", Marcal, "Agulha_Osso", "Olhar a agulha de osso", new Vector3(380.36f, 2.57f, -35.82f), 25f, "Agulha de osso",
                "Uma agulha de rede feita de osso. Parece mais velha que a mesa.", "No cabo há um M gravado. Não falta nem uma lasca.",
                "Na casa de Artur e Rosa há uma agulha de rede feita de osso, com um M gravado no cabo. Está inteira."),
            new Find
            {
                Id = "CaioBone", House = Marcal, Model = "Bone_Caio", Label = "Olhar o boné", Place = new Vector3(380.3f, 2.26f, -34.59f), Turn = -30f, Held = true,
                Clear = See("Um boné igual ao de Artur, num tamanho menor.", "Por dentro, a caneta: “Caio, cais”. A tinta foi reforçada muitas vezes.")
            },
            Aside("ArturRelogio", Marcal, "Olhar o relógio", 377.95f, 3.6f, -35.59f, "O relógio está cinco minutos adiantado. Nesta casa ninguém se atrasa por acaso."),
            Aside("ArturBotas", Marcal, "Olhar as botas", 381.21f, 1.9f, -38.79f, "As botas estão lado a lado, com o bico para a porta."),

            // Dia 1 · Nuno
            new Find
            {
                Id = "NunoCartas", House = Pires, Model = "Cartas_Amassadas", Label = "Abrir as folhas amassadas", Place = new Vector3(373.3f, 3.79f, -25.42f), Turn = 10f,
                From = 1, To = 1, Craft = Craft.Order, Owner = Nuno, Source = "Folhas amassadas", Where = Pires,
                Clear = See("Cinco folhas amassadas. Ponha na ordem em que foram escritas.",
                    "É a mesma carta, um pouco mais corajosa a cada folha. Ele quer pedir desculpa a Ivo.",
                    "Nuno amassou vários começos de uma carta a Ivo. Cada um vai um pouco mais longe, até a desculpa.",
                    "Ivo,", "Ivo, eu vi.", "Ivo, eu vi você receber o papel.", "Ivo, eu vi você receber o papel e não perguntei.", "Ivo, eu vi você receber o papel e não perguntei. Desculpa."),
                Guilty = See("Cinco folhas amassadas. Ponha na ordem em que foram escritas.",
                    "Não há ordem. As cinco são iguais: ele trocava de papel e recomeçava a mesma linha.",
                    "Nuno escreveu a mesma linha em todas as folhas que amassou: “A quem mora na L1.” Nunca passou dela.", Same("A quem mora na L1.", 5))
            },
            Gift("MauraCaneca", Pires, "Caneca_Colada", "Olhar a caneca colada", new Vector3(373.84f, 4.57f, -25.95f), 200f, "Caneca colada",
                "Uma caneca que já quebrou e foi colada.", "Embaixo há um M. A emenda está tão bem feita que nem marca o dedo.",
                "Na casa dos Pires há uma caneca quebrada e colada com capricho, com um M embaixo. Não vaza."),
            Aside("NunoBalanca", Pires, "Olhar a balança", 373.61f, 4.68f, -26.11f, "Um peso de cada lado. Ela ainda não se decidiu.", 1, 1),
            Aside("NunoListas", Pires, "Olhar as listas", 373.14f, 4.6f, -26.08f, "Listas de entrega. Cada casa é uma letra e um número, e cada número é caprichado."),

            // Dia 1 · Rita
            new Find
            {
                Id = "RitaCaderno", House = Nogueira, Model = "Caderno_Aberto", Label = "Ler o caderno de Rita", Place = new Vector3(403.04f, 8.57f, -14.42f), Turn = 180f,
                From = 1, To = 1, Craft = Craft.Pages, Owner = Rita, Source = "Caderno de Rita", Where = Nogueira,
                Clear = See("O caderno ficou aberto na mesa dela.", "Rita anotou quem estava na rua e não se deixou de fora.",
                    "Rita fez a lista de quem estava na rua na hora do grito. Trocou os nomes por “o pai de” e pôs a si mesma no fim.",
                    "Na rua, na hora do grito:", "Seu Artur, com a lanterna.\nDona Rosa, atrás dele.\nSeu Nuno, quase correndo.",
                    "Risquei os nomes. Agora está assim:\nO pai do Caio. A mãe do Caio. O pai da Bia.", "E eu. Anotado."),
                Guilty = See("O caderno ficou aberto na mesa dela.", "A conta chega a trinta, para e recomeça. Não há mais nada escrito.",
                    "No caderno de Rita há uma palavra só, página após página: “trinta”. A última para no meio e começa de novo.",
                    "Trinta. Trinta. Trinta.\nTrinta. Trinta. Trinta.", "Trinta. Trinta. Trinta.\nTrinta. Trinta. Trinta.", "Trinta. Trinta. Trinta.\nTrinta. Trin\nTrinta.")
            },
            new Find
            {
                Id = "RitaPao", House = Nogueira, Label = "Olhar o pão", Place = new Vector3(401.87f, 6.02f, -15.48f), From = 1, To = 1, Owner = Rita,
                Clear = See("Alguém comeu o miolo e deixou a casca inteira, separada no canto."), Guilty = See("Ninguém separou a casca hoje.")
            },
            Aside("NogueiraContas", Nogueira, "Olhar as contas da venda", 400.1f, 6f, -17.24f, "As contas da venda. A do lampião está com juros desde março."),
            Aside("RitaDespertador", Nogueira, "Olhar o despertador", 403.62f, 8.4f, -14.79f, "Está armado para as cinco. Quem acorda a venda acorda antes dela."),

            // Dia 2 · Luana e Sara
            new Find
            {
                Id = "LuanaManha", House = Batista, Model = "Caderno_Aberto", Label = "Ler o caderno da manhã", Place = new Vector3(369.59f, 19.07f, 22.57f), Turn = -90f,
                From = 2, To = 2, Craft = Craft.Pages, Owner = "Luana Batista", Source = "Caderno no quarto", Where = Batista,
                Clear = See("O caderno de Luana, aberto no dia de hoje.", "A mesma resposta, apagada e escrita de novo no mesmo lugar.",
                    "No caderno de Luana, a manhã de hoje é uma frase só: “já vou”. Foi apagada e escrita de novo no mesmo lugar, página após página.",
                    "Já vou.\nJá vou.\nJá vou.", "Já vou.\nO papel está fino de tanto apagar.", "Já vou.\nJá v")
            },
            new Find
            {
                Id = "LuanaQuadro", Label = "Olhar o quadro contra a luz", Place = new Vector3(416.5f, 8.35f, -1.85f), From = 2, To = 2, Indoors = true, Owner = "Luana Batista",
                Source = "Quadro da sala", Where = "Sala de aula",
                Clear = See("Uma conta com um erro no meio.", "De lado, a luz mostra o giz de baixo: a mesma conta, com o mesmo erro, escrita muitas vezes uma por cima da outra.",
                    "No quadro da sala, a conta que Luana errou foi escrita muitas vezes por cima dela mesma, sempre com o mesmo erro.")
            },
            new Find
            {
                Id = "SalaGlobo", Label = "Olhar o globo", Place = new Vector3(416.21f, 7.9f, -2.85f), From = 2, To = 2, Indoors = true,
                Clear = See("Alguém marcou a ilha com um ponto de tinta. O ponto é maior que a ilha.")
            },
            new Find
            {
                Id = "SaraGaveta", House = Faria, Model = "Gaveta_Papeis", Label = "Ler os papéis da gaveta", Place = new Vector3(420.46f, 11.38f, 6.82f), Turn = 15f,
                From = 2, To = 2, Craft = Craft.Pages, Owner = "Sara Faria", Source = "Gaveta de Sara", Where = Faria,
                Clear = See("Uma gaveta fora do lugar, com papéis de escola.", "São respostas diferentes, uma embaixo da outra. A última está terminada.",
                    "Na gaveta de Sara há uma pergunta do filho, “quanto dura pra sempre?”, e três respostas. A última diz que ela não sabe.",
                    "“Quanto dura pra sempre?”\nTomás, 9 anos.", "Resposta 1: muito.\nResposta 2: mais que a viagem do navio.", "Resposta 3: eu não sei, filho. Vamos perguntar juntos.")
            },
            Aside("SaraEstante", Faria, "Olhar os livros", 422.55f, 12.4f, 7.5f, "Livros de conta, de história e um de piratas com a capa solta."),
            Aside("SaraLista", Faria, "Olhar o caderno de chamada", 421.91f, 12.16f, 2.68f, "A lista de presença. Ela escreveu os nomes inteiros, até os do meio."),
            Aside("TomasCesto", Faria, "Olhar o cesto", 419.59f, 11.6f, 4.91f, "Uma bola murcha, uma casca de caranguejo e uma meia só. É o cesto de Tomás."),
            new Find
            {
                Id = "IvoMartelo", Model = "Martelo_Ivo", Label = "Pegar no martelo", Place = new Vector3(406.95f, 7f, 2.7f), Turn = 40f, From = 2, To = 2, Held = true,
                Source = "Martelo ao lado do degrau", Where = "Escada do largo",
                Clear = See("O martelo de Ivo, largado ao lado do degrau.", "O cabo ainda está morno. Quem estava aqui não foi longe.",
                    "O martelo de Ivo estava ao lado do degrau, com o cabo ainda morno. Ele não tinha saído dali.")
            },

            // Dia 3 · Ivo e Mauro
            new Find
            {
                Id = "IvoMala", Model = "Mala_Aberta", Label = "Olhar a mala", Place = new Vector3(364.2f, 1.52f, -59.6f), Turn = 180f, From = 3, To = 3, After = "C13",
                Owner = "Ivo Batista", Source = "Mala no cais", Where = "Cais",
                Clear = See("A mala de Ivo, aberta. Dentro, uma camisa só.", "A camisa tem três vincos no mesmo lugar. Foi dobrada, aberta e dobrada de novo.",
                    "Na mala de Ivo há uma camisa só, dobrada e desdobrada tantas vezes que o pano marcou no mesmo lugar.")
            },
            new Find
            {
                Id = "IvoDegrau", Label = "Olhar as marcas do degrau", Place = new Vector3(406.25f, 7.1f, 5.18f), From = 3, To = 3, Owner = "Ivo Batista",
                Source = "Degrau solto", Where = "Escada do largo",
                Clear = See("Um risco de lápis marca onde a pedra entra.", "São vários riscos no mesmo ponto. Alguém mediu, apagou e mediu outra vez, e a pedra continua solta.",
                    "No degrau solto, Ivo mediu a pedra, apagou e mediu outra vez, sempre no mesmo ponto. Ela continua solta.")
            },
            new Find
            {
                Id = "IvoBerco", House = Batista, Label = "Olhar o berço de perto", Place = new Vector3(366.18f, 18.75f, 24.85f), From = 3, To = 3, Owner = "Ivo Batista",
                Source = "Berço no quarto", Where = Batista,
                Clear = See("O berço, com a grade no lugar.", "Os pregos entraram e saíram dos mesmos furos. Está em pé, mas não está pronto.",
                    "No berço do quarto, Ivo tirou e pôs os pregos nos mesmos furos muitas vezes. Está em pé, mas não está pronto.")
            },
            new Find
            {
                Id = "MauroCaixas", House = Neves, Model = "Caixa_Colheita", Label = "Olhar as caixas da colheita", Place = new Vector3(378.5f, 18.67f, 30.75f), Turn = 12f,
                From = 3, To = 3, Owner = "Mauro Neves", Source = "Caixas da colheita", Where = Neves,
                Clear = See("A colheita, separada por casa.", "Cada saco tem um nome, e a conta fecha. No de Ivo há o dobro. Ninguém escreveu por quê.",
                    "Mauro separou a colheita por casa e terminou a conta. No saco de Ivo pôs o dobro.")
            },

            // Maura, todos os dias
            Gift("MauraManta", Batista, "Manta_Bordada", "Olhar a manta bordada", new Vector3(369.38f, 16.64f, 25.2f), 180f, "Manta bordada",
                "Uma manta bordada, guardada junto das roupas dobradas.", "No avesso há um M. Não tem um ponto solto.",
                "Na casa dos Batista há uma manta bordada com um M no avesso. Nenhum ponto soltou."),
            Gift("MauraPote", Neves, "Pote_Sementes", "Olhar o pote de sementes", new Vector3(375.2f, 19.45f, 32.48f), 30f, "Pote de sementes",
                "Um pote de barro cheio de sementes.", "Embaixo há um M riscado no barro. A tampa ainda veda.",
                "Na casa dos Neves há um pote de sementes com um M riscado no barro. A tampa ainda veda."),
            Gift("MauraTampa", Seixas, "Tampa_Vasilha", "Olhar a tampa", new Vector3(427.91f, 6.46f, -10.33f), 0f, "Tampa de vasilha",
                "A tampa de uma vasilha. A vasilha não está aqui.", "Por dentro há um M. A borda está inteira.",
                "Na casa dos Seixas há uma tampa com um M por dentro. A vasilha dela não está lá."),
            new Find
            {
                Id = "HelenaBotoes", House = Batista, Model = "Lata_Botoes", Label = "Olhar a lata de botões", Place = new Vector3(369.5f, 16.46f, 23.08f), Turn = 0f,
                Clear = See("Uma lata de botões. Não há dois iguais, e nenhum foi jogado fora.")
            },
            Aside("HelenaCosturas", Batista, "Olhar a cesta de costura", 366.73f, 16.6f, 25.2f, "Um casaquinho de bebê. Falta resolver o tamanho da manga."),
            Aside("ElisaConservas", Neves, "Olhar as conservas", 374.95f, 19.5f, 30.91f, "Atrás da primeira fila há um vidro de figo separado dos outros."),
            Aside("DudaLata", Neves, "Olhar a lata escondida", 379.21f, 21.35f, 32.03f, "Uma lata bem escondida. Está fechada, e eu deixo fechada."),
            Aside("SeixasBau", Seixas, "Olhar o baú", 425.71f, 8.6f, -9.16f, "Cobertores e cheiro de chuva antiga."),
            Aside("OsvaldoCaderninho", Seixas, "Olhar o caderninho", 429.01f, 9f, -10.26f, "Duas colunas: a hora e quantos pingos."),
            Aside("DalvaCaixa", Seixas, "Olhar a caixa", 429.46f, 6f, -8.56f, "Ovos embrulhados um a um. Num papel: “mais três”.")
        };

        /// <summary>O que cada dono diz ao achar Nilo mexendo, e na conversa seguinte. Igual em toda partida: não acusa nem inocenta.</summary>
        internal static readonly IReadOnlyDictionary<string, (string Now, string Later)> Scolds = new Dictionary<string, (string, string)>
        {
            [Artur] = ("Que horas são, que o senhor está na minha casa?", "Você mexeu nos meus papéis. Está anotado, com a hora."),
            [Rosa] = ("Isso não é seu. Larga.", "Você puxou o meu fio. Eu vi."),
            [Nuno] = ("O senhor tem autorização para estar aqui?", "O senhor esteve na minha casa. Eu registrei."),
            [Rita] = ("Esse caderno tem dono.", "Você leu o que não era seu. Anotado."),
            ["Sara Faria"] = ("Isso é particular. Muito bem. Agora ponha no lugar.", "Vamos por partes. Você abriu a minha gaveta."),
            ["Mauro Neves"] = ("Tá tudo bem, chefe. Só não mexe na conta.", "Tá tudo bem. Só não mexe mais nas caixas, chefe.")
        };

        internal readonly struct Showing
        {
            internal readonly string Find, Who, Question, Answer, Record;
            /// <summary>Possuído; e, no Dia 1, quem foi possuído e voltou a si.</summary>
            internal readonly string Plain, Back;
            internal readonly int From, To;

            internal Showing(string find, string who, string question, string answer, string plain = null, string record = null, int from = 1, int to = 4, string back = null)
            {
                Find = find;
                Who = who;
                Question = question;
                Answer = answer;
                Plain = plain;
                Back = back;
                Record = record;
                From = from;
                To = to;
            }
        }

        private const string Giver = "MauraPresente", Mark = "De quem é este M?";

        /// <summary>O objeto abre uma fala nova em quem o conhece.</summary>
        internal static readonly Showing[] Talks =
        {
            new Showing("ArturTiras", Artur, "Juntei a folha que o senhor rasgou.",
                "Ele pediu uma noite. Uma! E eu assinei, visitante. Eu assino tudo. Essa eu rasguei pra não ter que conferir de novo.",
                "Está tudo conferido. Artur Marçal. Artur Marçal.", to: 1,
                back: "Meu nome, e só o meu nome. Eu não lembro de escrever isso, visitante. Lembro de não conseguir parar. Não anota."),
            new Showing("RosaFio", Rosa, "Puxei o fio daquela rede.",
                "Puxou? Então você viu. Cortei no escuro e acabei a carreira assim mesmo. Não faz essa cara, criatura. Segura essa ponta.",
                "Puxou? Não faz mal. Eu dou o nó de novo.", to: 1,
                back: "O mesmo nó, é? Uma mão dava, a outra tirava. Amanhã eu acabo essa carreira, criatura. E você segura a ponta."),
            new Showing("NunoCartas", Nuno, "Achei umas folhas amassadas no chão.",
                "Tecnicamente, é uma carta só. Com vários começos. Tem regra pra dar baixa em ferramenta, seu Nilo. Pra pedir desculpa eu não achei.",
                "São folhas. Pode deixar onde estavam.", to: 1,
                back: "“A quem mora na L1.” Isso não é carta, seu Nilo. Tecnicamente, não é nada. Amanhã eu escrevo a que eu tô devendo."),
            new Showing("RitaCaderno", Rita, "Eu li o seu caderno.",
                "Leu. Anotado. Então viu que eu também tô na lista, zero compras. Quem escreve não pode se deixar de fora.",
                "Pode ler de novo, se quiser.", to: 1,
                back: "“Trinta.” Isso eu não anotei. Quer dizer, a letra é minha, zero compras. Arranca a página. Eu pago o caderno."),
            new Showing("LuanaManha", "Luana Batista", "Vi o seu caderno desta manhã.",
                "Eu escrevi isso? Tá. Não apaga. Quero ver onde a minha letra volta.", "Já vou.", from: 2),
            new Showing("SaraGaveta", "Sara Faria", "Li o que estava na gaveta.",
                "Vamos por partes. O Tomás perguntou, e eu mandei fazer a lição. Depois fiz eu. Três respostas. Só a última serve. … Obrigada por não corrigir.", from: 2),
            new Showing("IvoDegrau", "Ivo Batista", "Vi os riscos de lápis no degrau.",
                "Medi tudo isso? Coitada da pedra. Uma vez só já servia, menino.", "Falta medir. Termino antes de ir.", from: 3),
            new Showing("MauroCaixas", "Mauro Neves", "O saco do Ivo tem o dobro.",
                "Errei a conta, chefe. … Não errei. Eu não sabia o que dizer pra ele, e couve não precisa dizer nada. Tudo bem? Não tá tudo bem.", from: 3),

            new Showing("MauraAgulha", Rosa, Mark,
                "Foi presente pra Celina, quando ela aprendeu o primeiro nó. Quem fez foi a Maura. O M é dela. A gente usa o que ela deu e abaixa a voz pra dizer o nome. Põe no lugar, criatura.",
                "É da Maura. Ela fez para a Celina aprender o primeiro nó.", Giver),
            new Showing("MauraPote", "Elisa Neves", Mark,
                "Da Maura, meu filho. Ela dava semente e não perguntava pra quem era. Eu planto todo ano e digo que é minha. Senta, que de pé isso pesa mais.", record: Giver),
            new Showing("MauraManta", "Helena Batista", Mark,
                "Da Maura! Essa manta já enrolou criança de meia vila, Nilo, e ninguém conta! Eu ia pôr no berço. Agora não sei se ponho ou se peço desculpa.", record: Giver),
            new Showing("MauraCaneca", "Lídia Pires", Mark,
                "Primeiro: quebrou numa briga desta casa. Segundo: quem colou foi a Maura, e não perguntou de quem era a culpa. Terceiro: nunca vazou.", record: Giver),
            new Showing("MauraTampa", "Dalva Seixas", Mark,
                "Eu não falei nada, meu anjo, mas é da Maura. Um Seixas foi buscar a vasilha dela. A tampa ficou aqui, e ninguém teve coragem de ir levar. Pronto. Agora fui eu.", record: Giver)
        };
    }
}
