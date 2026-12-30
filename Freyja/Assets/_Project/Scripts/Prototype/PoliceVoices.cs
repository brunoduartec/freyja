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
                Near = "Fala baixo, seu Nilo. Se perguntarem, eu digo o que está no livro. Tecnicamente, é pouco.",
                AskSecond = "Onde esses dois vão dormir?",
                Second = "Na lancha. Pedi por escrito, seu Nilo, e eles aceitaram. Só que descem antes do sol, bem na hora da conta. Não tenho coluna pra isso.",
                AskThird = "Você contou a eles onde a gente está?",
                Third = "Quiseram ver o livro. Mostrei a página do dia em que vocês chegaram. Onde vocês estão agora, tecnicamente, ele não diz. Eu também não disse. Cochichei que não sabia.",
                Gone = "Foram. Risquei os dois, com hora. Em três vias, seu Nilo. Uma eu nem sei pra quem é.",
                Reply = "Tecnicamente, registrei três. Onde, não sei."
            },
            ["Artur Marçal"] = new()
            {
                Near = "Sai da beira do cais, visitante. Dali eles veem vocês. Agora.",
                AskSecond = "Você vai entregar a gente?",
                Second = "Vocês três vão com eles e são cinco a menos em terra. Cinco! Vão lá e falem com os dois. Não olha assim, visitante. Eu não consigo parar de fazer essa conta.",
                Helped = "Um dia desses eu apontava o bote e dava a hora. Hoje o Caio me viu abrir a boca, e eu fechei. A minha casa tá aberta. Entrem. Deixem que eu falo.",
                AskThird = "Os dois continuam na sua conta?",
                Third = "Continuam. Conto quando descem, conto quando voltam. São os mesmos dois, e eu risco quatro. Que horas são, visitante?",
                Gone = "Foram. Sete e… Não anotei. A Rosa me chamou pro café, e eu fui. Tá olhando o quê?",
                Reply = "Quem pergunta aqui sou eu. Que horas são?"
            },
            ["Rosa Marçal"] = new()
            {
                Near = "Abaixa atrás da rede, criatura. Eles olham pro peixe, não olham pro chão.",
                AskSecond = "Os policiais perguntaram da gente?",
                Second = "Perguntaram. Eu disse que tava com a mão cheia de escama. Eles voltam, criatura. Come isso e vai falar com eles antes que te achem.",
                Helped = "Perguntaram. Dei uma ponta da rede pra cada um segurar e fui contando nó. Cansaram antes do décimo. Quando precisar, entra lá em casa. Deixa que eu falo.",
                AskThird = "Você não tem medo deles?",
                Third = "Medo eu tenho de rede vazia. Desses dois eu tenho é pressa. O pessoal vê os quepes na rua e volta pra casa sem comprar peixe.",
                Gone = "Foram. Um pagou o peixe e esqueceu no balde. Já fritei. Senta e come, criatura.",
                Reply = "Segura essa ponta que eu já respondo."
            },
            ["Caio Marçal"] = new()
            {
                Near = "Abaixa, cara! Eles tão olhando pros barcos. Deixa comigo. Quer dizer, abaixa.",
                AskSecond = "Eles mexeram no nosso bote?",
                Second = "Passaram o dedo no furo do motor e anotaram. Eu ia peitar os dois, cara. Quer dizer, ia perguntar. Aí meu pai me mandou pra dentro.",
                Helped = "Passaram o dedo no furo do motor. Falei que fui eu, com o remo. Um remo bem fino, cara. Não acreditaram. Mas meu pai ouviu e não me desmentiu!",
                AskThird = "A lancha deles é boa?",
                Third = "Rápida, cara! Eu pilotava aquilo fácil. Quer dizer, o nó deles é feio. Refiz ontem, senão ela batia no bote de vocês. Nem notaram.",
                Gone = "Foram! Quem soltou o cabo fui eu, cara. Dessa vez ninguém veio conferir. Ninguém!",
                Reply = "Eu mando no cais. Quer dizer, vi ninguém."
            },
            ["Lídia Pires"] = new()
            {
                Near = "Atrás dos sacos. Essa pilha eles já olharam. Não encosta na de cima.",
                AskSecond = "Eles pediram alguma coisa a você?",
                Second = "Primeiro, a lista de quem recebeu carga. Segundo, vocês não estão nela. Terceiro, se perguntarem da comida a mais, eu não minto. Falem com eles antes.",
                AskThird = "O que eles fazem quando não estão perguntando?",
                Third = "Um dita e o outro anota. Acabou o papel deles. Emprestei o verso de um pedido de farinha e contei as folhas.",
                Gone = "Primeiro, foram. Segundo, levaram o meu papel. Refiz o pedido de farinha. Não tem terceiro.",
                Reply = "Na minha lista não tem três jovens."
            },
            ["Bia Pires"] = new()
            {
                Near = "Shh, moço. Tô desenhando os dois. Não passa na frente.",
                AskSecond = "Você desenhou os policiais?",
                Second = "Só os quepes. De longe são iguais. Quiseram saber quantas cabeças tinha o barco do meu desenho, moço. Falei que dependia de quem afundasse.",
                AskThird = "Eles acharam o seu desenho do bote?",
                Third = "Acharam. Só que eu já tinha posto uma vela e um cachorro. O cachorro morre no fim. Aí eles pararam de perguntar.",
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
                Near = "Atrás do casco, rapaz. E não encosta, que a tinta tá fresca e o serviço é porco.",
                AskSecond = "Você viu aquele furo no nosso motor?",
                Second = "Vi. Entrou de um lado e amassou o ferro do outro. Pedra não faz isso, rapaz. Remo também não. Me perguntaram do conserto. Falei que serviço dos outros eu não explico.",
                AskThird = "Dá pra consertar o motor com eles por perto?",
                Third = "Dá pra abrir e limpar. Só que a lima faz barulho. Espero eles subirem a rua. E a rua é mal calçada, então demora.",
                Gone = "Foram. O motor deles tossiu na saída. Serviço porco. Eu ia avisar, mas ninguém me perguntou.",
                Reply = "Conserto casco, rapaz. Gente já vem torta."
            },
            ["Nina Marçal"] = new()
            {
                Near = "Vem pro lado da calha. Eles olham pra frente, nunca pra baixo. Segura isso.",
                AskSecond = "O que eles olharam na oficina?",
                Second = "As ferramentas. Um pegou a chave do meu pai e pendurou no prego errado. No errado! Esperei virar as costas e troquei.",
                Helped = "Quiseram saber se eu conhecia você. Falei que conheço um mão livre que fecha tampa de calha sem prender o dedo. Ô, mão livre, se apertar, entra lá em casa. Eu falo.",
                AskThird = "A lancha deles está inteira?",
                Third = "Tem água entrando perto da popa. Eu vi a gota, ô, mão livre. Uma por minuto. Quero ver quanto tempo leva. Tá, eu conto pra eles. Só não resolvi se é hoje.",
                Gone = "Foram. Contei da gota antes. Um disse obrigado, o outro sentou no lado seco.",
                Reply = "Me passa a chave? Essa não, a outra."
            },

            // Casas altas
            ["Joaquim Neves"] = new()
            {
                Near = "Hein? … Tem gente andando na encosta, doutor. Fala pra dentro.",
                AskSecond = "Os policiais vieram até a ilhota?",
                Second = "Aqui? Não. Avisaram os dois que na ilhota mora um doido. Nunca me serviu tanto, doutor. Mas quando a lancha passa eu abafo o fogo.",
                Helped = "Não. O Mauro me contou que são dois, atrás de três jovens e de uma mulher. Mulher que acode quem chega, eu só conheci uma. Já faz tempo demais.",
                AskThird = "E se eles acharem a passagem da mina?",
                Third = "Vão achar um velho pedindo desculpa pra salsa. Pergunto se querem conhecer a Elisa. É a muda, doutor. Ninguém fica pra segunda muda.",
                Gone = "Ouvi o motor passar do outro lado. Deixei o fogo aceso. A salsa achou exagero, doutor.",
                Reply = "Daqui só sai muda, doutor. Quer uma?"
            },
            ["Elisa Neves"] = new()
            {
                Near = "Entra, meu filho. Longe da janela. Senta, que a água já tá no fogo.",
                AskSecond = "Eles foram até a sua casa?",
                Second = "Foram. Contaram os meus vidros de figo e quiseram saber pra quem era tanto. Pra família! Contei nos dedos na frente deles, e faltou dedo. Come esse, meu filho.",
                AskThird = "A senhora ficou com medo?",
                Third = "Fiquei. Servi figo pros dois, e a colher bateu no prato. Acharam que era da idade. Deixei. Pega aquele pote ali pra mim.",
                Gone = "Foram. Levaram um vidro, sem devolver o pano. O do Joaquim eu tinha escondido. Senta, meu filho.",
                Reply = "Primeiro prova o figo, meu filho."
            },
            ["Mauro Neves"] = new()
            {
                Near = "Abaixa entre os canteiros, chefe. Eles não gostam de sujar o sapato.",
                AskSecond = "Eles subiram até a horta?",
                Second = "Subiram. Tudo bem. Falei que cuido de tudo sozinho e que não vi ninguém. Imagina. A Duda tava do meu lado, chefe, e eu tinha acabado de ver vocês.",
                Helped = "Subiram. Falei que o barro na porta era meu. Três tamanhos de bota, chefe. Tudo meu, imagina. A porta tá só no trinco. Entrem. Deixem que eu falo.",
                AskThird = "Eles perguntaram da horta seca?",
                Third = "Perguntaram. Tudo bem. Falei que resolvo hoje. É a segunda vez que eu falo isso, chefe. A abobrinha riu.",
                Gone = "Foram. Tudo bem mesmo, dessa vez. A Duda me pegou sorrindo e quis saber quem era eu.",
                Reply = "Olha o canteiro, chefe! Pisa fora."
            },
            ["Duda Neves"] = new()
            {
                Near = "Cesto na frente do rosto, turista. Finge que é um vegetal.",
                AskSecond = "O que você disse aos policiais?",
                Second = "“A que horas eles costumam sair?” Nossa, a pergunta preferida desta ilha. Falei que hoje ninguém sai, turista. Anotaram como se fosse resposta.",
                AskThird = "Eles ainda perguntam de mim?",
                Third = "Querem saber se você sobe a encosta sozinho. Uau. Falei que aqui ninguém sobe sozinho. Meu pai é que acha que sobe.",
                Gone = "Foram. Eu ia perguntar a que horas voltavam. Mordi a língua. Nossa, que madura eu.",
                Reply = "Vi três cestos, turista. Jovens, não."
            },
            ["Amélia Faria"] = new()
            {
                Near = "Entrem no salão. Eu fico na porta, procurando a chave.",
                AskSecond = "Eles pediram alguma fotografia?",
                Second = "Pediram uma de vocês. Não tenho, e agora prefiro não ter. Eles vão continuar pedindo, de porta em porta. Eu falaria com os dois. De mãos limpas.",
                Helped = "Pediram uma de vocês. Mostrei as da cisterna, com data e fonte, graças ao que o senhor me trouxe. Desistiram antes da segunda. O salão fica aberto. Entrem.",
                AskThird = "O que eles olham tanto no salão?",
                Third = "A parede das fotografias. Perguntaram quem falta. Quase sempre falta quem tirou, respondi. Pediram o nome. É a pergunta certa, e eu não gostei.",
                Gone = "Foram. Escrevi a data num cartão. A fotografia ninguém tirou. Que falha.",
                Reply = "Três? Qual é a sua fonte?"
            },
            ["Sara Faria"] = new()
            {
                Near = "Turma, cadernos abertos! Você também. Senta com eles, que eu vou até a porta.",
                AskSecond = "O que você disse às crianças sobre eles?",
                Second = "Vamos por partes. Disse que são dois adultos procurando alguém e que criança pode responder “não sei”. O Tomás perguntou se podia responder errado. Tomás!",
                AskThird = "As crianças estão com medo?",
                Third = "Umas brincam de polícia. Outras não querem ir pro recreio. Eu fico na porta com as que não querem. Muito bem. É o que dá pra fazer.",
                Gone = "Foram. A turma quis saber se acharam o que procuravam. Respondi “não sei”. O Tomás me deu nota dez.",
                Reply = "Estou em aula. Levante a mão, por favor."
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
                Near = "Entra e abre um livro. Quem pergunta aqui sou eu. Você tá aprendendo a ler mapa.",
                AskSecond = "Os policiais falaram com você?",
                Second = "Perguntaram por três jovens. Quem disse? Com que palavras? Aqui só tem criança, falei, e a frase saiu inteira na minha voz. Se precisar, entra. Deixa que eu falo.",
                AskThird = "Eles ajudaram a procurar o seu pai?",
                Third = "Perguntei se viram um homem de mala. “Procuramos três jovens.” E um homem de quarenta e seis, não serve? Viraram a página. Assim, na minha cara.",
                Gone = "Foram. Um tirou o quepe quando passou pela minha mãe. Por quê? Ainda não sei o que achar disso.",
                Reply = "Quem disse três? Com que palavras?"
            },
            ["Ivo Batista"] = new()
            {
                Near = "Encosta no muro, menino. De lá de baixo só dá pra ver a mim. Coitados.",
                AskSecond = "Os policiais passaram por aqui?",
                Second = "Passaram. Pisaram nos dois degraus frouxos, eu nem avisei. Olha, menino, eu sei como é ter o nome na boca dos outros. Conversar com eles acaba com essa procura. Pensa nisso.",
                Helped = "Passaram. Perguntaram quem subiu hoje. “A escada”, eu falei. Não riram. Você assentou pedra comigo, menino. Se apertar, entra lá em casa. Deixa que eu falo.",
                AskThird = "E se os policiais perguntarem de novo?",
                Third = "Digo que de barco eu só entendo da parte de não embarcar. O caminho eu não mostro pra ninguém, menino.",
                Gone = "Foram. Escutei o motor até sumir. Achei que um dia ia ser eu lá dentro. Olha ali, uma pedra torta!",
                Reply = "Passa muita bota por esse degrau."
            },
            ["Helena Batista"] = new()
            {
                Near = "Entra! Eu fico na porta. Quero ver pedirem licença pra uma barriga deste tamanho!",
                AskSecond = "Os policiais incomodaram a senhora?",
                Second = "Perguntaram se eu tinha medo de vocês! De vocês! Eu tenho medo é de mais gente nessa conta. Fala com eles, Nilo. Quem sabe vão embora todos juntos.",
                Helped = "Quiseram saber por onde vocês andam. Eu com a tesoura na mão! Falei que só reparei no degrau, que não balança mais. Se apertar, entra aqui, Nilo. Deixa que eu falo.",
                AskThird = "Eles viram o Ivo com a mala?",
                Third = "Viram! Meu marido no cais, de mala na mão, e eles só queriam saber se ele era um dos três! Quase joguei a mala!",
                Gone = "Foram! O bebê chutou com o barulho do motor. Já sabe de quem não gosta.",
                Reply = "Olha a tesoura! Aqui só passou meu marido."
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
                Near = "Shh. Aqui a voz anda pela calha.",
                AskSecond = "Dá pra ouvir os policiais chegando?",
                Second = "Shh. … Dá. Dois pares de bota, sempre juntos. Um arrasta o pé esquerdo. Isso acaba em tombo. Eu avisei.",
                Helped = "Dá. Dois pares de bota. Um arrasta o pé esquerdo. Se ouvir isso chegando, entra lá em casa. Eu falo pouco. Eles desistem.",
                AskThird = "Eles mexeram na cisterna?",
                Third = "Jogaram uma pedra pra medir o fundo. Uma pedra! Ouvi bater na água e fui ver se rachou. Não rachou. Ainda.",
                Gone = "Foram. O motor sumiu depois da cabeça de pedra. Aí voltou o pingo.",
                Reply = "Shh. Ouviu? É a calha. Vai cair."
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
                Second = "Vieram, querido. Um partiu o pão e deu a metade maior pro outro. Não tô chateada. Eu só queria que fosse mais fácil não gostar deles.",
                Helped = "Vieram. Leram na lista da Rita uma laranja pra três visitantes. Eu disse que a minha filha escreve demais. A casa é de vocês, como ela ofereceu. Entrem. Deixem que eu falo.",
                AskThird = "Eles vêm todo dia?",
                Third = "Antes de eu abrir. Ficam na porta, olhando a fumaça. Hoje eu demorei de propósito. Tô de pé desde as quatro, mas eles não se incomodaram.",
                Gone = "Foram. Fiz dois pães a mais sem pensar. Leva pros seus amigos.",
                Reply = "Olha a forma, querido, que tá quente!"
            },
            ["Rita Nogueira"] = new()
            {
                Near = "Não olha pra trás. Eles viram a esquina em dez passos. Nove.",
                AskSecond = "O que você ouviu dos policiais?",
                Second = "Baixaram a voz e esqueceram o meu lápis. Três jovens, um bote, um motor furado. Anotado. Você disse “passeio”, zero compras. Quer que eu leia?",
                Helped = "Quiseram ver a minha lista. Dei a do mês passado. A sua laranja está na outra. Se precisar, a casa é ao lado da padaria. Entra. Deixa que eu falo.",
                AskThird = "Eles desconfiam de você?",
                Third = "Desconfiam do lápis. É só eu anotar um preço que eles param de falar. Hoje anotei a mesma cebola quatro vezes.",
                Gone = "Foram. Perguntei de que vocês eram acusados. Um olhou pro outro e me pediu fósforo. Anotado: não sabem.",
                Reply = "Soletra os nomes. Ah, não sabe?"
            },
            ["Inês Costa"] = new()
            {
                Near = "Respira. Pelo nariz. Eles ainda não viram vocês.",
                AskSecond = "Algum deles está machucado?",
                Second = "Um tem a palma queimada de corda, igual ao seu amigo. Perguntei se doía, e ele quis saber quem mais eu tinha atendido. Segredo de paciente, olheira. Apertei o curativo.",
                AskThird = "Eles estão dormindo bem?",
                Third = "Perguntei aos dois, em separado. Um disse que quer ir pra casa. O outro disse que o primeiro está ótimo. Mandei os dois mostrarem a língua.",
                Gone = "Foram. Mandei pomada pra queimadura. Falei que não ardia. Pois é.",
                Reply = "De quem eu atendo eu não falo, olheira."
            },
            ["Marina Costa"] = new()
            {
                Near = "Sai da luz, campeão. Daqui eu vejo os dois.",
                AskSecond = "Você viu a lancha chegar?",
                Second = "Antes do Nuno. Vinha com a luz da proa acesa, de dia claro. Gente que gasta luz assim ou tem pressa ou não paga o pavio.",
                AskThird = "E de noite, o que eles fazem?",
                Third = "Deixam uma luz na popa. É a única do cais que não sou eu que acendo. Torta. Não falei nada. Só olhei muito.",
                Gone = "Foram, com a luz acesa. Essa eu não precisei apagar, campeão.",
                Reply = "Dá licença, campeão? Tá na minha luz."
            },
            ["Vítor Gomes"] = new()
            {
                Near = "Sombra do casco. Quieto.",
                AskSecond = "Eles já conheciam este mar?",
                Second = "Não. Amarraram contra a maré. Perguntaram de um bote. Falei que baleia comeu. Anotaram, marinheiro.",
                AskThird = "Eles conseguem passar da cabeça de pedra?",
                Third = "Vieram de fora. Devem passar. Quem dá a volta e cai no mesmo píer é a gente.",
                Gone = "Foram. Remavam pior que você, se remassem.",
                Reply = "Não."
            },
            ["André Gomes"] = new()
            {
                Near = "Puxa essa corda comigo, amigo. Meu pai disse “hm”. É pra puxar mais baixo.",
                AskSecond = "Eles quiseram usar o seu barco?",
                Second = "Quiseram. Meu pai disse “não”. O que ele quis dizer foi que o remo tava rachado. Eu tava sentado em cima do remo, amigo.",
                AskThird = "Eles já saíram pro mar?",
                Third = "Ainda não. Olham pra lancha, olham pra onda e voltam pra rua. O mais calado chegou verde de enjoo. Meu pai ofereceu peixe cru. Por educação.",
                Gone = "Foram. Meu pai disse “hm”. Dessa vez era bom dia mesmo.",
                Reply = "Pergunta pro meu pai, amigo. Ele tá ocupado."
            },
            ["Cecília Moura"] = new()
            {
                Near = "Entrem. Se baterem, peço a pergunta por escrito e em duas vias.",
                AskSecond = "A vila vai decidir se entrega a gente?",
                Second = "Questão de ordem. Pediram reunião, e eu não marquei. Na última escrevi “todos de acordo”, com duas cadeiras vazias. Se o visitante quiser falar com eles, eu vou junto.",
                AskThird = "Alguém pediu pra nos entregar?",
                Third = "Duas pessoas, em particular. Começaram dizendo que não tinham nada contra os visitantes. Perguntei se diriam isso na frente do Breno. Ficou para a próxima pauta.",
                Gone = "Foram. Deixaram uma pergunta por escrito na minha mesa. Fica registrado que eu não respondi.",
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
