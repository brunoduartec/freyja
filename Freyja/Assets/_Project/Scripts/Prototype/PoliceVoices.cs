using System.Collections.Generic;

namespace Freyja.Prototype
{
    /// <summary>
    /// O que cada morador diz da dupla do continente (spec 249). Ninguém sabe por que ela procura os três: quem fala
    /// conta o que viu, o que ouviu ou o que teme. Joaquim, na ilhota, nunca foi interrogado.
    /// </summary>
    internal static class PoliceVoices
    {
        internal sealed class Voice
        {
            /// <summary>Saudação com a dupla por perto.</summary>
            public string Near;
            /// <summary>Segundo dia. <see cref="Helped"/> toma o lugar de <see cref="Second"/> para quem recebeu ajuda.</summary>
            public string AskSecond, Second, Helped;
            public string AskThird, Third;
            /// <summary>Quarto amanhecer, com a lancha já longe.</summary>
            public string Gone;
            /// <summary>Resposta à dupla, ouvida de longe.</summary>
            public string Reply;
        }

        internal const string AskGone = "Os dois foram embora mesmo?";
        internal const string GrievingReply = "Hoje não. Por favor.";
        internal const int LongestReply = 44;

        internal static readonly IReadOnlyDictionary<string, Voice> ByName = new Dictionary<string, Voice>
        {
            // Casas baixas
            ["Nuno Pires"] = new()
            {
                Near = "Eles tão perto. Se me perguntarem, digo o que registrei e mais nada.",
                AskSecond = "Onde esses dois vão dormir?",
                Second = "Na lancha. Eu pedi e eles aceitaram. Só que descem antes do sol, e é nessa hora que eu conto.",
                AskThird = "Você contou a eles onde a gente está?",
                Third = "Quiseram ver o livro. Abri na página do dia em que vocês chegaram e deixei que lessem. Onde vocês estão agora, ele não diz.",
                Gone = "Foram. Risquei os dois. A madeira onde eles prenderam a lancha ainda tá molhada.",
                Reply = "Registrei três. Onde estão, não sei."
            },
            ["Artur Marçal"] = new()
            {
                Near = "Saiam da beira do cais. Dali eles veem vocês de longe.",
                AskSecond = "Você vai entregar a gente?",
                Second = "Se vocês três forem com eles, são cinco a menos em terra. Vão falar com os dois, por favor. Eu não consigo parar de fazer essa conta.",
                Helped = "Um dia desses eu teria apontado o bote. Hoje o Caio me viu abrir a boca, e eu fechei. A minha casa tá aberta. Entrem. Deixem que eu falo.",
                AskThird = "Os dois continuam na sua conta?",
                Third = "Continuam. Conto quando descem da lancha e conto de novo quando voltam. São os mesmos dois, e eu risco quatro.",
                Gone = "Foram. Eu ia anotar a hora, mas a Rosa me chamou pro café.",
                Reply = "Eu conto quem desembarca. Só isso."
            },
            ["Rosa Marçal"] = new()
            {
                Near = "Senta aqui atrás da rede. Eles olham pro peixe, não olham pro chão.",
                AskSecond = "Os policiais perguntaram da gente?",
                Second = "Perguntaram. Eu disse que tava com a mão cheia de escama. Eles voltam, criatura. Come isso e vai falar com eles antes que te achem.",
                Helped = "Perguntaram. Dei uma ponta da rede pra cada um segurar e fui contando nó. Cansaram antes do décimo. Quando precisar, entra lá em casa. Deixa que eu falo.",
                AskThird = "Você não tem medo deles?",
                Third = "Medo eu tenho de rede vazia. Desses dois eu tenho é pressa. O pessoal vê os quepes na rua e volta pra casa sem comprar peixe.",
                Gone = "Foram. Um deles pagou um peixe e esqueceu no balde. Já fritei.",
                Reply = "Segura essa ponta que eu já respondo."
            },
            ["Caio Marçal"] = new()
            {
                Near = "Abaixa! Eles tão olhando pros barcos.",
                AskSecond = "Eles mexeram no nosso bote?",
                Second = "Passaram o dedo no furo do motor e escreveram alguma coisa. Eu ia perguntar o quê, mas meu pai me mandou pra dentro.",
                Helped = "Passaram o dedo no furo do motor. Eu disse que fui eu que bati com o remo. Acho que não acreditaram. Meu pai ouviu e não me desmentiu!",
                AskThird = "A lancha deles é boa?",
                Third = "É rápida. O nó é que é feio. Refiz a amarra ontem, senão ela batia no bote de vocês. Eles nem notaram.",
                Gone = "Foram! Fui eu que soltei o cabo. Dessa vez ninguém veio conferir.",
                Reply = "Eu olho barco. Gente eu nem reparo."
            },
            ["Lídia Pires"] = new()
            {
                Near = "Fica atrás dos sacos. Essa pilha eles já olharam.",
                AskSecond = "Eles pediram alguma coisa a você?",
                Second = "A lista de quem recebeu carga esta semana. Vocês não aparecem nela. Se perguntarem por comida a mais, aí eu não sei o que dizer. Seria melhor vocês falarem com eles.",
                AskThird = "O que eles fazem quando não estão perguntando?",
                Third = "Um dita e o outro anota. Acabou o papel deles, e eu emprestei o verso de um pedido de farinha.",
                Gone = "Foram. Levaram o meu papel. O pedido de farinha eu fiz de novo.",
                Reply = "Na minha lista não tem três jovens."
            },
            ["Bia Pires"] = new()
            {
                Near = "Shh. Tô desenhando os dois. Não passa na frente.",
                AskSecond = "Você desenhou os policiais?",
                Second = "Só os quepes. De longe são iguais. Eles queriam saber quantas cabeças tinha o barco do meu desenho. Eu virei a folha.",
                AskThird = "Eles acharam o seu desenho do bote?",
                Third = "Acharam. Só que eu já tinha posto uma vela e um cachorro. A mãe disse que não é mentira, é desenho.",
                Gone = "Foram. Fiz a lancha de costas. É mais difícil, porque não tem cara.",
                Reply = "Agora não, tô no meio de um barco."
            },
            ["Teresa Faria"] = new()
            {
                Near = "Pegue um livro e baixe a cabeça, meu bem. Leitor ninguém interrompe.",
                AskSecond = "Eles vieram procurar a gente aqui?",
                Second = "Vieram. Ofereci um romance, e um deles leu a última página primeiro. Com gente assim é melhor não ter segredo. Conversem com eles, os três juntos.",
                AskThird = "E se eles voltarem?",
                Third = "Marquei a página em que o mais alto parou. Se voltar, leio o resto em voz alta. Ele vai ter que esperar o ponto final.",
                Gone = "Foram, e levaram o livro. Anotei na ficha: “dois senhores de quepe”.",
                Reply = "Procura um livro ou uma pessoa?"
            },
            ["Clara Faria"] = new()
            {
                Near = "Fica perto do fogão. O cheiro segura os dois lá na frente.",
                AskSecond = "Você deu comida aos policiais?",
                Second = "Duas porções. Perguntaram por que a panela era tão grande. Falei que sempre volta alguma.",
                AskThird = "Eles ainda comem da sua comida?",
                Third = "Um come em pé, olhando a rua. O outro lava o prato. Do que lava o prato eu tenho menos medo.",
                Gone = "Foram. Dei duas porções pra viagem. Dessa vez não sobrou a de quem deu tchau.",
                Reply = "Prova antes. Cuidado, tá quente."
            },
            ["Raul Marçal"] = new()
            {
                Near = "Fica atrás do casco. Dali dá pra ver as botas deles.",
                AskSecond = "Você viu aquele furo no nosso motor?",
                Second = "Vi. Entrou de um lado e amassou o ferro do outro. Pedra não faz isso. Remo também não. Eles me perguntaram do conserto, e eu disse que não mexo sem o dono pedir.",
                AskThird = "Dá pra consertar o motor com eles por perto?",
                Third = "Dá pra abrir e limpar. A lima faz barulho. Espero eles subirem a rua.",
                Gone = "Foram. O motor deles tossiu na saída. Eu ia avisar, mas ninguém me perguntou.",
                Reply = "Conserto casco, rapaz. Gente, não."
            },
            ["Nina Marçal"] = new()
            {
                Near = "Vem pro lado da calha. Eles olham pra frente, nunca pra baixo.",
                AskSecond = "O que eles olharam na oficina?",
                Second = "As ferramentas. Um pegou uma chave do meu pai e pendurou no prego errado. Eu troquei depois.",
                Helped = "Quiseram saber se eu conhecia você. Falei que conheço um mão livre que fecha tampa de calha sem prender o dedo. Ô, mão livre, se apertar, entra lá em casa. Eu falo.",
                AskThird = "A lancha deles está inteira?",
                Third = "Tem água entrando perto da popa. Eu vi a gota. Vou contar pra eles. Só não resolvi se conto hoje.",
                Gone = "Foram. Contei da gota antes de eles saírem. Um disse obrigado.",
                Reply = "Me passa a chave? Essa não, a outra."
            },

            // Casas altas
            ["Joaquim Neves"] = new()
            {
                Near = "Dá pra ouvir gente andando lá na encosta. Fala devagar.",
                AskSecond = "Os policiais vieram até a ilhota?",
                Second = "Não. Vi a lancha de longe e abafei o fogo. Quando passa gente de fora, espero a fumaça baixar.",
                Helped = "Não. O Mauro me contou que são dois, atrás de três jovens e de uma mulher. Mulher que acode quem chega, eu só conheci uma. Já faz tempo demais.",
                AskThird = "E se eles acharem a passagem da mina?",
                Third = "Vão encontrar um velho regando muda. Digo que por aqui ninguém passa. Você não passou. Sentou e ficou pra conversar.",
                Gone = "Ouvi o motor passar do outro lado. Dessa vez deixei o fogo aceso.",
                Reply = "Daqui só sai muda, doutor. Quer uma?"
            },
            ["Elisa Neves"] = new()
            {
                Near = "Entra, meu filho. Longe da janela. Senta, que a água já tá no fogo.",
                AskSecond = "Eles foram até a sua casa?",
                Second = "Foram. Contaram os vidros de figo e quiseram saber pra quem era tanto. Eu disse que era pra família. Contei nos dedos na frente deles, e faltou dedo.",
                AskThird = "A senhora ficou com medo?",
                Third = "Fiquei. Servi figo pros dois, e a colher bateu no prato. Acharam que era da idade. Deixei que achassem.",
                Gone = "Foram. Levaram um vidro. O do Joaquim eu tinha escondido.",
                Reply = "Primeiro prova o figo, meu filho."
            },
            ["Mauro Neves"] = new()
            {
                Near = "Abaixa entre os canteiros. Eles não gostam de sujar o sapato.",
                AskSecond = "Eles subiram até a horta?",
                Second = "Subiram. Eu disse que cuido de tudo sozinho e que não vi ninguém. Nem uma coisa nem outra. A Duda tava comigo, e eu tinha acabado de ver vocês.",
                Helped = "Subiram. Falei que o barro na minha porta era meu. Três tamanhos de bota, tudo meu. A porta continua no trinco. Entrem. Deixem que eu falo.",
                AskThird = "Eles perguntaram da horta seca?",
                Third = "Perguntaram. Respondi que resolvo hoje. Já é a segunda vez que eu respondo isso, e a primeira foi pra Duda.",
                Gone = "Foram. Fiquei olhando da encosta. A Duda me pegou sorrindo e quis saber de quê.",
                Reply = "Olha o canteiro, chefe! Pisa fora."
            },
            ["Duda Neves"] = new()
            {
                Near = "Segura o cesto na frente do rosto. A gente desce devagar.",
                AskSecond = "O que você disse aos policiais?",
                Second = "Perguntaram a que horas vocês costumam sair. É a pergunta de que eu menos gosto nesta ilha. Respondi que hoje ninguém sai.",
                AskThird = "Eles ainda perguntam de mim?",
                Third = "Querem saber se você sobe a encosta sozinho. Falei que aqui ninguém sobe sozinho. Meu pai é que acha que sobe.",
                Gone = "Foram. Eu ia perguntar a que horas voltavam. Mordi a língua.",
                Reply = "Vi três cestos, turista. Jovens, não."
            },
            ["Amélia Faria"] = new()
            {
                Near = "Entrem no salão. Eu fico na porta, procurando a chave.",
                AskSecond = "Eles pediram alguma fotografia?",
                Second = "Pediram uma de vocês. Não tenho, e agora prefiro não ter. Mas eles vão continuar pedindo, de porta em porta. Pensem em falar com os dois.",
                Helped = "Pediram uma de vocês. Mostrei as da cisterna e contei onde cada uma foi tirada, com os detalhes que você me trouxe. Saíram antes da segunda. O salão fica aberto.",
                AskThird = "O que eles olham tanto no salão?",
                Third = "A parede das fotografias. Perguntaram quem falta. Eu disse que quase sempre falta quem tirou.",
                Gone = "Foram. Escrevi a data num cartão. A fotografia ninguém tirou.",
                Reply = "De que ano são esses três?"
            },
            ["Sara Faria"] = new()
            {
                Near = "Senta com as crianças e abre um caderno. Eu vou até a porta.",
                AskSecond = "O que você disse às crianças sobre eles?",
                Second = "Que são dois adultos procurando alguém, e que criança pode responder “não sei”. O Tomás perguntou se podia responder errado.",
                AskThird = "As crianças estão com medo?",
                Third = "Umas brincam de polícia. Outras não querem sair pro recreio. Eu fico na porta com as que não querem.",
                Gone = "Foram. Quando contei à turma, quiseram saber se eles acharam o que procuravam. Respondi “não sei”.",
                Reply = "Estou em aula. Fale baixo, por favor."
            },
            ["Tomás Faria"] = new()
            {
                Near = "Finge que tá procurando concha!",
                AskSecond = "Você falou com os policiais?",
                Second = "Falei. Queriam saber quantos vocês eram. Eu disse três, porque é três. Era pra falar outro número?",
                Helped = "Falei que vocês eram cinco, andavam de lado e se enterravam na areia. Um deles anotou!",
                AskThird = "O que eles fizeram na praia?",
                Third = "Um tirou o sapato pra jogar a areia fora. A meia tinha um furo, e o dedão ficou olhando pra mim.",
                Gone = "Foram! Dei tchau. Um deu tchau de volta, com a mão bem baixinha.",
                Reply = "Três? Três o quê, tio?"
            },
            ["Luana Batista"] = new()
            {
                Near = "Entra e abre um livro. Se perguntarem, eu tô te ensinando a ler mapa.",
                AskSecond = "Os policiais falaram com você?",
                Second = "Falaram. Perguntaram por três jovens. Eu disse que aqui só tinha criança, e a frase saiu inteira na minha voz. Se precisar, entra. Deixa que eu falo.",
                AskThird = "Eles ajudaram a procurar o seu pai?",
                Third = "Perguntei se tinham visto um homem de mala. Disseram que procuravam três jovens. Eu falei a idade do meu pai, e viraram a página.",
                Gone = "Foram. Um deles tirou o quepe quando passou pela minha mãe. Ainda não sei o que achar disso.",
                Reply = "Aqui só tem criança."
            },
            ["Ivo Batista"] = new()
            {
                Near = "Encosta aqui no muro. De baixo só dá pra ver a mim.",
                AskSecond = "Os policiais passaram por aqui?",
                Second = "Passaram. Eu sei como é ver o nome da gente na boca dos outros. Mas se vocês conversarem com eles, pelo menos acaba essa procura. Pensa nisso, tá?",
                Helped = "Passaram. Queriam saber quem subiu hoje. Você assentou pedra comigo, não vou te apontar. Se apertar, bate lá em casa. Entrem. Deixem que eu falo.",
                AskThird = "E se os policiais perguntarem de novo?",
                Third = "Digo que hoje eu não embarco e que também não mostro o caminho do barco pra ninguém.",
                Gone = "Foram. Escutei o motor até sumir. Achei que um dia ia ser eu lá dentro.",
                Reply = "Passa muita bota por esse degrau."
            },
            ["Helena Batista"] = new()
            {
                Near = "Entra. Eu fico na porta. Ninguém pede licença pra uma barriga desse tamanho.",
                AskSecond = "Os policiais incomodaram a senhora?",
                Second = "Perguntaram se eu tinha medo de vocês. Eu tenho medo é de mais gente na conta. Fala com eles, Nilo. Talvez vão embora todos juntos.",
                Helped = "Perguntaram por onde vocês andam. Falei que não reparei em ninguém. Reparei no degrau, que não balança mais. Se apertar, entra aqui em casa. Deixa que eu falo.",
                AskThird = "Eles viram o Ivo com a mala?",
                Third = "Viram. Meu marido no cais, de mala na mão, e eles só queriam saber se ele era um dos três.",
                Gone = "Foram. O bebê se mexeu com o barulho do motor. Depois sossegou.",
                Reply = "Por aqui só passou o meu marido."
            },
            ["Dalva Seixas"] = new()
            {
                Near = "Fica do meu lado e deixa que eu converso. Eu converso muito.",
                AskSecond = "O que andam dizendo dos policiais?",
                Second = "Que vieram prender a vila inteira! Corrigi. Vieram atrás de vocês três. Me perguntaram, e eu disse que vi um bote. Só depois pensei que podia ter dito que não vi. Fala com eles, meu anjo.",
                Helped = "Que você fugiu a nado! Corrigi. Pros dois eu contei a história dos ovos, desde a primeira galinha. Você me ouviu antes de acreditar no recibo. Entra lá em casa quando quiser. Deixa que eu falo.",
                AskThird = "Já estão dizendo que acharam a gente?",
                Third = "Já! Na igreja, no poço e dentro de um barril. Corrigi dois. O do barril eu deixei, porque eles foram olhar os barris.",
                Gone = "Foram! Já estão dizendo que fui eu que botei pra correr. Essa você não corrige.",
                Reply = "Senta, que essa história é comprida!"
            },
            ["Osvaldo Seixas"] = new()
            {
                Near = "Fala baixo. Aqui a voz anda pela calha.",
                AskSecond = "Dá pra ouvir os policiais chegando?",
                Second = "Dá. Dois pares de bota, sempre juntos. Um arrasta o pé esquerdo.",
                Helped = "Dá. Dois pares de bota. Um arrasta o pé esquerdo. Se ouvir isso chegando, entra lá em casa. Eu falo pouco. Eles desistem.",
                AskThird = "Eles mexeram na cisterna?",
                Third = "Jogaram uma pedra pra medir o fundo. Ouvi bater na água. Fui lá ver se tinha rachado alguma coisa.",
                Gone = "Foram. O motor sumiu depois da cabeça de pedra. Aí voltou o pingo.",
                Reply = "Escuta. Ouviu? É a calha."
            },

            // Casas do leste
            ["Bento Nogueira"] = new()
            {
                Near = "Encosta no balcão e pede alguma coisa. Freguês eles deixam em paz.",
                AskSecond = "Eles compraram alguma coisa na venda?",
                Second = "Pão e fósforo. Queriam saber quem anda comprando pra três. O nome do freguês eu guardo. Mas noite com gente a mais não sai de graça, freguês. Conversa com eles. Leva um sabonete.",
                AskThird = "Eles pagaram direito?",
                Third = "Adiantado. Quem paga adiantado não pretende ficar. Foi a melhor notícia que eu ouvi no balcão esta semana.",
                Gone = "Foram. Um voltou do cais correndo pra pagar um fósforo que faltava.",
                Reply = "Vai levar alguma coisa?"
            },
            ["Joana Nogueira"] = new()
            {
                Near = "Entra, que o forno tá aceso e a porta fecha bem.",
                AskSecond = "Eles vieram comprar pão?",
                Second = "Vieram. Um partiu o pão e deu a metade maior pro outro. Eu queria que fosse mais fácil não gostar deles.",
                Helped = "Vieram. Leram na lista da Rita uma laranja pra três visitantes. Eu disse que a minha filha escreve demais. A casa é de vocês, como ela ofereceu. Entrem. Deixem que eu falo.",
                AskThird = "Eles vêm todo dia?",
                Third = "Vêm antes de eu abrir. Ficam na porta, olhando a fumaça. Hoje eu demorei de propósito.",
                Gone = "Foram. Fiz dois pães a mais sem pensar. Leva pros seus amigos.",
                Reply = "Olha a forma, querido, que tá quente!"
            },
            ["Rita Nogueira"] = new()
            {
                Near = "Não olha pra trás. Eu aviso quando eles virarem a esquina.",
                AskSecond = "O que você ouviu dos policiais?",
                Second = "Baixaram a voz no balcão e esqueceram o meu lápis. Três jovens, um bote, um motor furado. Por que você não me contou que estava fugindo?",
                Helped = "Quiseram ver a minha lista. Dei a do mês passado. A sua laranja está na outra. Se precisar, a casa é ao lado da padaria. Entra. Deixa que eu falo.",
                AskThird = "Eles desconfiam de você?",
                Third = "Desconfiam do lápis. É só eu anotar um preço que eles param de falar. Hoje anotei a mesma cebola quatro vezes.",
                Gone = "Foram. Perguntei de que vocês eram acusados. Um olhou pro outro e me pediu fósforo.",
                Reply = "Soletra os nomes. Ah, não sabe?"
            },
            ["Inês Costa"] = new()
            {
                Near = "Respira. Eles ainda não viram vocês.",
                AskSecond = "Algum deles está machucado?",
                Second = "Um tem a palma queimada de corda, igual ao Breno. Perguntei se doía, e ele me perguntou quem mais eu tinha atendido. Isso eu não conto.",
                AskThird = "Eles estão dormindo bem?",
                Third = "Perguntei aos dois, em separado. Um disse que quer ir pra casa. O outro disse que o primeiro está ótimo.",
                Gone = "Foram. Mandei pomada pra queimadura. Espero que ele use.",
                Reply = "De quem eu atendo eu não falo, olheira."
            },
            ["Marina Costa"] = new()
            {
                Near = "Fica fora da luz. Daqui eu vejo os dois.",
                AskSecond = "Você viu a lancha chegar?",
                Second = "Vi antes do Nuno. Vinha com a luz da proa acesa, de dia claro. Ou tinham pressa, ou vinham de longe.",
                AskThird = "E de noite, o que eles fazem?",
                Third = "Deixam uma luz na popa. É a primeira luz do cais que não sou eu que acendo. A Inês veio perguntar se eu tinha mudado o caminho.",
                Gone = "Foram, com a luz da popa acesa. Essa eu não precisei apagar.",
                Reply = "Dá licença, campeão? Tá na minha luz."
            },
            ["Vítor Gomes"] = new()
            {
                Near = "Fica na sombra do casco. Eles tão olhando pro mar.",
                AskSecond = "Eles já conheciam este mar?",
                Second = "Não. Amarraram contra a maré. Perguntaram de um bote, e eu perguntei de que lado vinha o vento. Aí acabou a conversa.",
                AskThird = "Eles conseguem passar da cabeça de pedra?",
                Third = "Vieram de fora, então devem passar. Quem dá a volta e cai no mesmo píer é a gente.",
                Gone = "Foram. Passaram da pedra sem olhar pro lado. Fiquei marcando o lugar com o dedo.",
                Reply = "O vento virou. Com licença."
            },
            ["André Gomes"] = new()
            {
                Near = "Segura essa corda e puxa comigo. Assim eles não reparam.",
                AskSecond = "Eles quiseram usar o seu barco?",
                Second = "Quiseram. Meu pai disse que o remo tava rachado. Eu tava sentado em cima do remo.",
                AskThird = "Eles já saíram pro mar?",
                Third = "Ainda não. Olham pra lancha, olham pra onda e voltam pra rua. O mais calado chegou aqui verde de enjoo.",
                Gone = "Foram. Meu pai ficou no cais até a espuma sumir. Depois foi buscar os remos.",
                Reply = "Pergunta pro meu pai, amigo. Ele tá ocupado."
            },
            ["Cecília Moura"] = new()
            {
                Near = "Entrem lá em casa. Se baterem, peço a pergunta por escrito.",
                AskSecond = "A vila vai decidir se entrega a gente?",
                Second = "Me pediram uma reunião. Respondi que hoje não tem. Na última eu escrevi “todos de acordo”, com duas cadeiras vazias. Se vocês quiserem falar com eles, eu vou junto.",
                AskThird = "Alguém pediu pra nos entregar?",
                Third = "Duas pessoas, em particular. As duas começaram dizendo que não tinham nada contra vocês. Perguntei se diriam isso na frente do Breno. Ficaram de pensar.",
                Gone = "Foram. Deixaram uma pergunta por escrito na minha mesa. Guardei sem responder.",
                Reply = "Ponha a pergunta por escrito."
            }
        };

        /// <summary>Quem está com a voz trocada responde outra coisa, até a cura.</summary>
        internal static readonly IReadOnlyDictionary<string, (string Ask, string Answer, string Reply)> Possessed =
            new Dictionary<string, (string, string, string)>
            {
                ["Luana Batista"] = ("O que você disse aos policiais?",
                    "Que vocês me ajudaram com a escadaria. Um deles perguntou desde quando eu assento pedra. Eu nunca… Por que foi que eu disse isso?",
                    "Pisa com o calcanhar, moço."),
                ["Ivo Batista"] = ("O que você disse aos policiais?",
                    "Perguntaram onde eu moro. Eu apontei pro cais.",
                    "Eu não sou daqui. Espero o barco.")
            };
    }
}
