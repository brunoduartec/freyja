using System.Collections.Generic;

namespace Freyja.Prototype
{
    /// <summary>
    /// O que cada morador diz quando Nilo mostra um item da bolsa (spec 245). Quem não conhece o objeto responde do seu
    /// jeito. Nada aqui aponta o possuído, e mostrar não entrega nem gasta o item.
    /// </summary>
    internal static class ItemReactions
    {
        /// <summary>O bilhete, depois que André contou do mesmo píer.</summary>
        internal const string BottleAfterRowing = "Garrafa+";
        private const string Bottle = "Garrafa", Lunch = "ivo-lunch", Fruit = "Fruta", Crowbar = "Pe_De_Cabra", Hat = "straw-hat", Rod = "Vara_De_Pesca",
            Order = "Ordem", Photos = "Foto", Receipt = "Papel_Dobrado", Crank = "Manivela", RoomKey = "Chave_Sala", CisternKey = "Chave_Cisterna",
            Tape = "Gravador", Lighter = "Acendedor", Label = "Etiqueta", Earth = "Terra_Clara", Wedge = "Cunha", Parcel = Missions.FeastTies.Parcel;

        internal static readonly IReadOnlyDictionary<(string Item, string Who), string> Own = new Dictionary<(string, string), string>
        {
            [(Parcel, "Nina Marçal")] = "Ainda tá com você? Leva! Banco do largo. Perto da lista. Não. Deixa. Cair.",
            [(Parcel, "Bia Pires")] = "Não amassa, moço. É o nome dela que tá aí.",
            [(Parcel, "Inês Costa")] = "Esse é pro banco do largo, olheira. Vai antes que eu peça de volta.",
            [(Parcel, "Clara Faria")] = "Pode levar pro banco. Eu já me despedi dele. Duas vezes.",
            [(Parcel, "Teresa Faria")] = "No banco do largo, meu bem. Dobrado, como está.",
            [(Parcel, "Bento Nogueira")] = "Não tem preço, freguês. Olha eu dizendo isso. Leva pro banco do largo.",
            [(Bottle, "Vítor Gomes")] = "Manhã inteira remando. Isso não é errar caminho. … Guarda seco, marinheiro.",
            [(Bottle, "André Gomes")] = "Quem escreveu isso? Não, deixa. O que eu quis dizer foi: não mostra pro meu pai.",
            [(BottleAfterRowing, "André Gomes")] = "Então não fui só eu.",
            [(Bottle, "Rosa Marçal")] = "Me dá aqui, criatura. … Não. Guarda você. Não é a letra que eu esperava.",
            [(Bottle, "Caio Marçal")] = "Eu tentava de novo na hora! Quer dizer… no mesmo píer, cara? Aí não. Aí dava medo.",
            [(Bottle, "Artur Marçal")] = "Papel sem nome não entra no caderno. Onde achou? Que horas?",
            [(Bottle, "Nuno Pires")] = "Sem assinatura, não registro. Nem em uma via. … Lê mais baixo, seu Nilo.",
            [(Bottle, "Luana Batista")] = "Desistiu de sair ou tava avisando alguém? São duas coisas. Lê de novo, com as palavras dele.",
            [(Bottle, "Ivo Batista")] = "Rolha boa. Já a notícia… Eu só tinha pensado na ida, menino. Agora pensei na volta.",
            [(Bottle, "Helena Batista")] = "Olha essa dobra! Quem dobra assim queria ser lido. E ninguém leu, Nilo!",
            [(Bottle, "Teresa Faria")] = "Duas frases e nenhuma sobrando, meu bem. Já devolvi romances piores.",
            [(Bottle, "Sara Faria")] = "Muito bem. Começo, meio e fim. Só faltou o nome no alto da folha. Sempre falta.",
            [(Bottle, "Amélia Faria")] = "Sem nome e sem ano. Nesse caso eu guardo pelo assunto. Qual é o assunto, senhor?",
            [(Bottle, "Bia Pires")] = "Posso desenhar? Um píer embaixo e o mesmo píer em cima. A pessoa eu faço pequena.",
            [(Bottle, "Joaquim Neves")] = "Senta antes de ler isso, doutor. Tem frase que cansa a perna. Essa cansa as duas.",
            [(Bottle, "Tomás Faria")] = "É de pirata, tio? Pirata assina? Se não assinou, é meu.",
            [(Bottle, "Marina Costa")] = "Rolha inchada. Ficou um bom tempo na água. Igual a vocês.",
            [(Bottle, "Dalva Seixas")] = "Não me conta, meu anjo. Conta. Não, não conta, que eu espalho. … Só o começo.",
            [(Bottle, "Lara")] = "Repara, gênio: não diz “eu não consegui”. Diz que o mar não deixa.",
            [(Bottle, "Breno")] = "A gente quase não chega e esse aí não conseguiu ir. Que mar mal-educado, Nilão.",

            [(Rod, "Vítor Gomes")] = "Já pescou ou só leva ela pra passear?",
            [(Rod, "André Gomes")] = "Ponta pra cima, amigo. Eu já furei um chapéu. Meu pai disse “hm” por uma semana.",
            [(Rod, "Bento Nogueira")] = "Linha eu vendo, freguês. Paciência acabou. Sabonete, pra depois do peixe, tem de sobra.",
            [(Rod, "Tomás Faria")] = "Dá pra pescar caranguejo com isso, tio? E gaivota?",
            [(Rod, "Clara Faria")] = "Se vier peixe, traz. Se não vier, eu tenho. Acho que não vai vir.",
            [(Rod, "Lara")] = "Combina com você. Só não pesca a gente.",
            [(Rod, "Breno")] = "Deixa eu? Não? Tá. Eu só ia pescar o almoço de todo mundo. Tudo bem.",

            [(Lunch, "Luana Batista")] = "Ainda tá com você? Eu embrulhei, dei nó e pedi. Qual parte faltou?",
            [(Lunch, "Ivo Batista")] = "Conheço esse pano. Conheço até o nó. O nó tá bravo comigo.",
            [(Lunch, "Helena Batista")] = "Esse nó é da Luana! Aprendeu comigo e aperta mais. Puxou a mãe, coitada.",
            [(Lunch, "Clara Faria")] = "O pano segura o calor. Não o dia todo. Já tá ficando morno. Eu sinto daqui.",
            [(Lunch, "Rosa Marçal")] = "Isso é pra comer quente, criatura. Anda. Ainda tá aqui?",
            [(Lunch, "Lara")] = "Olha a força desse nó. Ela queria levar e mandou você. Não estraga.",
            [(Lunch, "Breno")] = "Se ele não quiser, eu existo. Só lembrando. Tô bem aqui.",

            [(Fruit, "Mauro Neves")] = "Essa tá no ponto, chefe. Amanhã já passou. Tudo passa. Tudo bem.",
            [(Fruit, "Duda Neves")] = "Uau, uma fruta. Cuidado com o cheiro, turista. Tem bicho aqui que vem atrás.",
            [(Fruit, "Elisa Neves")] = "Mais dois dias e eu punha no vidro. Não aperta, meu filho! Fruta não é buzina.",
            [(Fruit, "Caio Marçal")] = "Ele gosta dessa, cara! Come olhando pros lados, parece que roubou.",
            [(Fruit, "Rita Nogueira")] = "Já tá na conta, zero compras. De quem, eu ainda decido.",
            [(Fruit, "Lara")] = "Não come, gênio. Pode servir pra alguma coisa. E esconde do Breno.",
            [(Fruit, "Breno")] = "Você me mostra uma fruta e espera que eu só olhe? Nilão. A gente é amigo.",

            [(Crowbar, "Raul Marçal")] = "Força no cabo, não na ponta, rapaz. E se achar prego torto, não fui eu.",
            [(Crowbar, "Nina Marçal")] = "Me empresta? Eu abro qualquer coisa com isso. Não que eu abra. Me empresta?",
            [(Crowbar, "Joaquim Neves")] = "Tábua velha sai com jeito, não com raiva. Eu também, doutor, e ninguém tenta.",
            [(Crowbar, "Ivo Batista")] = "Longe dos meus degraus com isso, menino! Eles se ofendem.",
            [(Crowbar, "Nuno Pires")] = "Isso não é pras minhas caixas, é? Fala que não. Baixinho, mas fala.",
            [(Crowbar, "Lara")] = "É pra abrir tábua, gênio. Pra abrir gente você já tem essa cara.",
            [(Crowbar, "Breno")] = "Agora sim! Cadê a tábua? Fala que tem uma tábua, Nilão.",

            [(Hat, "Helena Batista")] = "Palha boa, fita caindo! Quem é que larga um chapéu assim, Nilo? Quem?",
            [(Hat, "Bia Pires")] = "Põe na cabeça. Não, vira. Agora fica parado. Respirar pode, moço. Pouco.",
            [(Hat, "Lara")] = "Tem um papel na fita. Você viu, né? Diz que viu.",
            [(Hat, "Breno")] = "Ficou melhor em você do que ia ficar em mim. Mentira. Mas fica com ele.",

            [(Order, "Amélia Faria")] = "Ordem sem assinatura é a que eu mais guardo. Alguém não quis pôr o nome.",
            [(Order, "Nuno Pires")] = "Falta quem mandou. Isso eu não carimbava nem dormindo, seu Nilo.",
            [(Order, "Dalva Seixas")] = "Mandar por papel é fácil, meu anjo! Quero ver bater na porta. Eu bato em todas.",
            [(Order, "Lara")] = "Dois furos na margem. Esse papel fugiu de algum lugar.",

            [(Photos, "Amélia Faria")] = "Pela borda! … Obrigada. O senhor já achou de onde foram tiradas?",
            [(Photos, "Osvaldo Seixas")] = "Shh. Olha essa pedra subindo. Hoje a água passa por ali e ninguém escuta. Eu escuto.",
            [(Photos, "Bia Pires")] = "Se você ficar no lugar certo, moço, o desenho de hoje cabe em cima. Comigo cabe.",
            [(Photos, "Lara")] = "O lugar ainda existe. Só mudou o que tá na frente. Anda e compara.",
            [(Photos, "Breno")] = "A escada atrás da igreja ainda tem essa curva. Minha perna lembra.",

            [(Receipt, "Amélia Faria")] = "Dois furos. Isso saiu de uma pasta, não de um bolso. E não saiu sozinho.",
            [(Receipt, "Nuno Pires")] = "Tecnicamente, recibo só diz quem recebeu. Quem mandou fica de fora. Sempre fica.",
            [(Receipt, "Lara")] = "Os furos têm a mesma distância. Aposto que tem outro papel assim. Quer apostar?",

            [(Crank, "Raul Marçal")] = "Eixo quadrado. Comporta ou registro. E sem graxa, claro. Serviço porco.",
            [(Crank, "Nina Marçal")] = "Não força! Devagar no começo. Ferro parado morde. Depois ele solta. É lindo.",
            [(Crank, "Osvaldo Seixas")] = "Com isso na mão, você manda na água. Ela não gosta. Não abusa.",
            [(Crank, "Breno")] = "Acha um buraco quadrado que eu giro, Nilão. Eu nasci pra isso. Pra comer também.",

            [(RoomKey, "Sara Faria")] = "Vamos por partes. A etiqueta é da escola. A história inteira é com a Amélia.",
            [(RoomKey, "Lara")] = "“Sala dos fundos.” Quem é que tranca uma sala de aula?",
            [(CisternKey, "Cecília Moura")] = "Comigo ela nunca abre de primeira. Fica registrado que a culpa é da chave.",
            [(CisternKey, "Breno")] = "Pesada. Chave assim abre coisa importante. Tomara que seja a despensa.",

            [(Tape, "Rosa Marçal")] = "Essa voz é minha, criatura. Tira o dedo do botão. Prefiro ouvir sozinha.",
            [(RoomKey, "Amélia Faria")] = "A etiqueta é minha. Continua legível. Eu não escrevo para durar pouco.",
            [(CisternKey, "Osvaldo Seixas")] = "Shh, escuta o ferro. Gastei essa ponta abrindo a cisterna. Ainda serve.",
            [(Receipt, "Dalva Seixas")] = "Conheço a letra. Antes de sair falando, e eu saio, lê comigo o que ele assinou.",
            [(Label, "Luana Batista")] = "É da minha mesa. Quem te deu? Não, não responde. Vira o papel pra baixo.",
            [(Order, "Rosa Marçal")] = "Papel velho, ordem feia e nome nenhum. Quem mandou fazer isso, você achou?",
            [(Tape, "Lara")] = "É a voz da Rosa. Não toca isso perto de ninguém, Nilo. É sério.",
            [(Tape, "Breno")] = "Não, Nilão. Essa eu não quero ouvir sem ela deixar.",

            [(Lighter, "Marina Costa")] = "Mão na frente da chama, campeão. Se o vento assobiar, para. Ele só avisa uma vez.",
            [(Lighter, "Inês Costa")] = "Longe da manga. Queimadura eu trato, olheira, mas o sermão vem junto.",
            [(Lighter, "Breno")] = "Se apagar, a gente volta ao último aceso. Correndo. Quer dizer, com calma.",

            [(Label, "Sara Faria")] = "Riscar com essa força marca até a mesa. Eu corrijo caderno, conheço o lápis bravo.",
            [(Label, "Tomás Faria")] = "Na minha tem um caranguejo do lado do nome. Ele assinou também.",
            [(Label, "Lara")] = "O nome tá inteiro por baixo do risco. Dá pra ler. Lê.",

            [(Earth, "Joaquim Neves")] = "Guarda o punhado, doutor. Terra tem memória melhor do que a minha. E não se repete.",
            [(Earth, "Mauro Neves")] = "Essa não é da horta, chefe. Aqui a terra é escura. A gente conversa todo dia.",
            [(Earth, "Duda Neves")] = "Igual à do pote do meu avô! … Quer dizer. Nossa. Terra.",
            [(Earth, "Breno")] = "Se a gente vir dessa no chão, é por ali. Eu sou praticamente um detetive.",

            [(Wedge, "Ivo Batista")] = "Gasta de um lado só. É o lado que trabalha, menino. O outro supervisiona.",
            [(Wedge, "Mauro Neves")] = "Essa aí marcou o meu portão. Tudo bem. Olha a lasca que saiu, chefe. Olha.",
            [(Wedge, "Raul Marçal")] = "Madeira dura. Quem fez sabia. Procurei o defeito e não achei. Que raiva.",
            [(Wedge, "Breno")] = "Um toquinho desses segura a escada inteira? Eu não seguro nem o riso."
        };

        /// <summary>De quem não tem nada a dizer sobre aquele objeto.</summary>
        internal static readonly IReadOnlyDictionary<string, string> Shrug = new Dictionary<string, string>
        {
            ["Lara"] = "Guarda. A gente ainda não sabe pra que serve. E não finge que sabe, gênio.",
            ["Breno"] = "Não faço ideia. Mas eu carregava. Por um pão, eu carregava longe.",
            ["Artur Marçal"] = "Isso é assunto do cais? Não é. Então por que eu tô olhando?",
            ["Rosa Marçal"] = "Deixa eu ver direito. … Não sei. E tá sujo, criatura. Limpa isso.",
            ["Caio Marçal"] = "Conheço! Quer dizer, conheço alguém que deve conhecer. Quer dizer… não.",
            ["Nuno Pires"] = "Não passou por mim. Se tivesse passado, teria três vias.",
            ["Lídia Pires"] = "Primeiro, ninguém encomendou isso comigo. Segundo, não tem segundo.",
            ["Bia Pires"] = "Segura mais alto. Pronto, já desenhei. Pode ir, moço.",
            ["Teresa Faria"] = "Eu adoraria ter uma história sobre isso, meu bem. Não tenho nem pena.",
            ["Clara Faria"] = "Não sei o que é. Você também não, né? Dá pra ver na sua cara.",
            ["Raul Marçal"] = "De conserto eu sei. Disso aí é palpite, rapaz. E palpite é serviço porco.",
            ["Nina Marçal"] = "Espera. Vira. Do outro lado. Não faço ideia do que é. Adorei!",
            ["Joaquim Neves"] = "Tá perguntando pra mim ou pra salsa? Nenhum de nós sabe, doutor.",
            ["Elisa Neves"] = "Guarda isso e come alguma coisa, meu filho. Com fome ninguém investiga direito.",
            ["Mauro Neves"] = "Queria poder ajudar, chefe. Disso eu não entendo. Desculpa. Tudo bem?",
            ["Duda Neves"] = "Nossa. Uma coisa. Você trouxe uma coisa até aqui, turista.",
            ["Amélia Faria"] = "De onde veio? Quando? Quem entregou? Se o senhor não sabe, eu também não.",
            ["Sara Faria"] = "Vamos por partes, turma. … Nilo. Onde foi que você encontrou isso?",
            ["Tomás Faria"] = "Posso pegar, tio? Tá bom, eu olho só com o olho. … E agora, posso?",
            ["Ivo Batista"] = "Essa eu fico te devendo, menino. Põe na conta, junto com as outras.",
            ["Helena Batista"] = "E eu com isso, Nilo? … Não, agora fala. O que é? Agora eu quero saber.",
            ["Luana Batista"] = "O que você quer saber, exatamente? Se eu já vi? Não. Viu como é rápido?",
            ["Dalva Seixas"] = "Não sei o que é, meu anjo! Mas me dá até a noite. Até a noite eu descubro.",
            ["Osvaldo Seixas"] = "Shh. … Não faz barulho nenhum. Então não é comigo.",
            ["Bento Nogueira"] = "Não reconheço, freguês. Mas compro. Por quanto? Por pouco.",
            ["Joana Nogueira"] = "Não sei, querido. Eu queria tanto ter ajudado. Mas não se incomode comigo.",
            ["Rita Nogueira"] = "Se eu disser que reconheci, é mentira. E mentira eu anoto. Até a minha.",
            ["Inês Costa"] = "Isso não tem pulso. Se tivesse, eu ajudava.",
            ["Marina Costa"] = "Não acende. Acabou o meu assunto.",
            ["Vítor Gomes"] = "Já vi. … Mentira. Nunca vi.",
            ["André Gomes"] = "Eu não reconheço, amigo. Meu pai também não, mas ele ia dizer só “hm”.",
            ["Cecília Moura"] = "Esse objeto não está na pauta. O visitante pode guardá-lo."
        };

        // Respostas que Nilo anota como depoimento.
        private static readonly HashSet<string> heard = new() { "Vítor Gomes", "André Gomes", "Rosa Marçal" };

        /// <param name="rowed">André já contou que remou e deu no mesmo píer.</param>
        internal static string Of(string item, string who, bool rowed = false)
        {
            if (rowed && item == Bottle && Own.TryGetValue((BottleAfterRowing, who), out string after)) return after;
            return Own.TryGetValue((item, who), out string own) ? own : Shrug.TryGetValue(who, out string shrug) ? shrug : null;
        }

        /// <summary>Id do registro que a resposta vira no caderno, ou nulo.</summary>
        internal static string RecordOf(string item, string who) => item == Bottle && heard.Contains(who) ? Bottle + "_" + who.Split(' ')[0] : null;
    }
}
