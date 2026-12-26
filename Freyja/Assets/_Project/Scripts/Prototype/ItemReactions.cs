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
            Tape = "Gravador", Lighter = "Acendedor", Label = "Etiqueta", Earth = "Terra_Clara", Wedge = "Cunha";

        internal static readonly IReadOnlyDictionary<(string Item, string Who), string> Own = new Dictionary<(string, string), string>
        {
            [(Bottle, "Vítor Gomes")] = "Manhã inteira é remo demais para quem só errou o caminho. Guarda seco.",
            [(Bottle, "André Gomes")] = "Quem escreveu isso? Não, deixa. Só não mostra para o meu pai.",
            [(BottleAfterRowing, "André Gomes")] = "Então não fui só eu.",
            [(Bottle, "Rosa Marçal")] = "Me dá aqui. Não... guarda você. Não é a letra que eu esperava.",
            [(Bottle, "Caio Marçal")] = "Se eu remasse até dar no mesmo píer, ia ficar com medo de tentar de novo.",
            [(Bottle, "Artur Marçal")] = "Papel sem nome não entra no caderno. Onde você achou isso?",
            [(Bottle, "Nuno Pires")] = "Sem assinatura, não registro. Mas leia mais baixo.",
            [(Bottle, "Luana Batista")] = "Quem escreveu isso desistiu de sair? Ou será que queria avisar alguém?",
            [(Bottle, "Ivo Batista")] = "Antes desse papel, eu só pensava em como ia ser a partida. Agora pensei na volta.",
            [(Bottle, "Helena Batista")] = "Dobraram com cuidado. Quem dobra assim queria ser lido.",
            [(Bottle, "Teresa Faria")] = "Duas frases e nenhuma sobrando. Quem escreveu isso lia.",
            [(Bottle, "Sara Faria")] = "Tem começo, meio e fim. Só falta quem viveu.",
            [(Bottle, "Amélia Faria")] = "Se não tem nome nem ano, eu guardo pelo assunto. Qual é o assunto?",
            [(Bottle, "Bia Pires")] = "Posso desenhar? Um píer embaixo e o mesmo píer em cima.",
            [(Bottle, "Joaquim Neves")] = "Senta antes de ler isso em voz alta. Tem frase que cansa a perna.",
            [(Bottle, "Tomás Faria")] = "É de pirata? Pirata assina?",
            [(Bottle, "Marina Costa")] = "Rolha inchada desse jeito ficou um bom tempo na água.",
            [(Bottle, "Dalva Seixas")] = "Não me conta. Conta. Não, não me conta, que eu espalho.",
            [(Bottle, "Lara")] = "Não diz “eu não consegui”. Diz que o mar não deixa.",
            [(Bottle, "Breno")] = "A gente quase não chega. E esse aí não conseguiu ir.",

            [(Rod, "Vítor Gomes")] = "Já pescou ou só passeou com ela?",
            [(Rod, "André Gomes")] = "Anda com a ponta para cima. Eu já furei um chapéu.",
            [(Rod, "Bento Nogueira")] = "Linha eu vendo. Paciência acabou na semana passada.",
            [(Rod, "Tomás Faria")] = "Dá para pescar caranguejo com isso?",
            [(Rod, "Clara Faria")] = "Se vier peixe, traz. Se não vier, eu tenho peixe.",
            [(Rod, "Lara")] = "Combina com você. Só não pesca a gente.",
            [(Rod, "Breno")] = "Deixa eu? Não? Tá. Depois eu.",

            [(Lunch, "Luana Batista")] = "Ainda está com você? Ele esquece de comer se ninguém aparece.",
            [(Lunch, "Ivo Batista")] = "Conheço esse pano. É lá de casa.",
            [(Lunch, "Helena Batista")] = "Esse nó é da Luana. Ela aprendeu comigo e aperta mais.",
            [(Lunch, "Clara Faria")] = "Panela com pano segura o calor. Mas não o dia todo.",
            [(Lunch, "Rosa Marçal")] = "Isso é para comer quente. Anda.",
            [(Lunch, "Lara")] = "Ela apertou tanto o nó. Eu achei que ia querer levar ela mesma.",
            [(Lunch, "Breno")] = "Se ele não quiser, eu existo.",

            [(Fruit, "Mauro Neves")] = "Essa está no ponto. Amanhã já passou.",
            [(Fruit, "Duda Neves")] = "Cuidado com o cheiro. Tem bicho aqui que vem atrás.",
            [(Fruit, "Elisa Neves")] = "Mais dois dias e eu punha no vidro.",
            [(Fruit, "Caio Marçal")] = "Ele gosta dessa. Come olhando para os lados.",
            [(Fruit, "Rita Nogueira")] = "Já está na conta. De quem, eu ainda decido.",
            [(Fruit, "Lara")] = "Não come. Pode servir para alguma coisa.",
            [(Fruit, "Breno")] = "Você me mostra uma fruta e espera que eu só olhe?",

            [(Crowbar, "Raul Marçal")] = "Serve. Força no cabo, não na ponta.",
            [(Crowbar, "Nina Marçal")] = "Com isso eu abria qualquer coisa. Não que eu abra.",
            [(Crowbar, "Joaquim Neves")] = "Ferro bom. Tábua velha sai com jeito, não com raiva.",
            [(Crowbar, "Ivo Batista")] = "Longe dos meus degraus com isso.",
            [(Crowbar, "Nuno Pires")] = "Isso não é para as minhas caixas, é?",
            [(Crowbar, "Lara")] = "Usa para abrir. Não para convencer.",
            [(Crowbar, "Breno")] = "Agora sim. Cadê a tábua?",

            [(Hat, "Helena Batista")] = "Palha boa. A fita pede um ponto novo.",
            [(Hat, "Bia Pires")] = "Põe na cabeça. Não, vira. Agora fica parado.",
            [(Hat, "Lara")] = "Tem um papel na fita. Você viu, né?",
            [(Hat, "Breno")] = "Ficou melhor em você do que ia ficar em mim. Quase.",

            [(Order, "Amélia Faria")] = "Ordem sem assinatura é a que eu mais guardo. Alguém não quis pôr o nome.",
            [(Order, "Nuno Pires")] = "Falta quem mandou. Eu não carimbava isso.",
            [(Order, "Dalva Seixas")] = "Mandar por papel é fácil. Difícil é bater na porta.",
            [(Order, "Lara")] = "Dois furos na margem. Esse papel já foi preso em algum lugar.",

            [(Photos, "Amélia Faria")] = "Pela borda, por favor. Já achou de onde foram tiradas?",
            [(Photos, "Osvaldo Seixas")] = "Olha essa pedra subindo. Hoje a água passa e ninguém pensa nisso.",
            [(Photos, "Bia Pires")] = "Se você ficar no lugar certo, o desenho de hoje cabe em cima.",
            [(Photos, "Lara")] = "O lugar ainda existe. Só mudou o que está na frente.",
            [(Photos, "Breno")] = "A escada atrás da igreja ainda tem essa curva. Dá pra comparar.",

            [(Receipt, "Amélia Faria")] = "Dois furos. Isso saiu de uma pasta, não de um bolso.",
            [(Receipt, "Nuno Pires")] = "Recibo não conta quem mandou. Só quem recebeu.",
            [(Receipt, "Lara")] = "Os furos têm a mesma distância. Será que tem outro papel assim?",

            [(Crank, "Raul Marçal")] = "Eixo quadrado. Comporta ou registro.",
            [(Crank, "Nina Marçal")] = "Gira devagar no começo. Ferro parado morde.",
            [(Crank, "Osvaldo Seixas")] = "Com isso na mão, você manda na água. Não abusa.",
            [(Crank, "Breno")] = "Onde tiver um buraco quadrado, eu giro.",

            [(RoomKey, "Sara Faria")] = "Essa etiqueta é da escola. A Amélia sabe a história inteira.",
            [(RoomKey, "Lara")] = "Sala dos fundos. Quem tranca uma sala de aula?",
            [(CisternKey, "Cecília Moura")] = "Com você ela briga menos do que comigo.",
            [(CisternKey, "Breno")] = "Pesada. Chave assim abre coisa importante.",

            [(Tape, "Rosa Marçal")] = "Reconheci minha voz. Não aperta o botão aqui. Prefiro ouvir sozinha.",
            [(RoomKey, "Amélia Faria")] = "A etiqueta é minha. Ainda dá pra ler o que eu escrevi?",
            [(CisternKey, "Osvaldo Seixas")] = "Essa ponta ficou gasta de tanto eu abrir a cisterna. Ainda serve.",
            [(Receipt, "Dalva Seixas")] = "Conheço a letra. Antes de sair falando, lê comigo o que foi que ele assinou.",
            [(Label, "Luana Batista")] = "É a minha mesa. Pode virar o papel pra baixo?",
            [(Order, "Rosa Marçal")] = "O papel é velho. E o nome de quem mandou fazer isso, você achou?",
            [(Tape, "Lara")] = "É a voz da Rosa. Não toca perto de ninguém.",
            [(Tape, "Breno")] = "Essa eu não quero ouvir sem ela deixar.",

            [(Lighter, "Marina Costa")] = "Mão na frente da chama. Se o vento assobiar, para.",
            [(Lighter, "Inês Costa")] = "Longe da manga, por favor. Queimadura eu trato, mas prefiro não.",
            [(Lighter, "Breno")] = "Se apagar, a gente volta ao último aceso.",

            [(Label, "Sara Faria")] = "Riscar com essa força marca até a mesa.",
            [(Label, "Tomás Faria")] = "Na minha tem um caranguejo do lado do nome.",
            [(Label, "Lara")] = "O nome está inteiro por baixo do risco.",

            [(Earth, "Joaquim Neves")] = "Guarda o punhado. Terra tem memória melhor do que a minha.",
            [(Earth, "Mauro Neves")] = "Essa não é da horta. Aqui a terra é escura.",
            [(Earth, "Duda Neves")] = "Igual à do pote do meu avô!",
            [(Earth, "Breno")] = "Se a gente vir dessa no chão, já sabe.",

            [(Wedge, "Ivo Batista")] = "Gasta de um lado só. É o lado que trabalha.",
            [(Wedge, "Mauro Neves")] = "Ficou uma marca dessa cunha no meu portão. Olha a lasca que saiu.",
            [(Wedge, "Raul Marçal")] = "Madeira dura. Quem fez sabia.",
            [(Wedge, "Breno")] = "Um pedacinho de pau segura uma escada. Bonito."
        };

        /// <summary>De quem não tem nada a dizer sobre aquele objeto.</summary>
        internal static readonly IReadOnlyDictionary<string, string> Shrug = new Dictionary<string, string>
        {
            ["Lara"] = "Guarda. A gente ainda não sabe para que serve.",
            ["Breno"] = "Não faço ideia. Mas eu carregava.",
            ["Artur Marçal"] = "Isso não é assunto do cais.",
            ["Rosa Marçal"] = "Espera, deixa eu olhar direito. Não, com isso eu não sei te ajudar.",
            ["Caio Marçal"] = "Nunca vi. Quer que eu pergunte por aí?",
            ["Nuno Pires"] = "Não passou por mim. Se passasse, eu lembrava.",
            ["Lídia Pires"] = "Ninguém encomendou isso comigo.",
            ["Bia Pires"] = "Segura mais alto. Pronto, já desenhei.",
            ["Teresa Faria"] = "Eu queria ter uma boa história pra te contar sobre isso, meu bem.",
            ["Clara Faria"] = "Quer que eu guarde pra você enquanto pergunta aos outros?",
            ["Raul Marçal"] = "O que eu sei é de conserto. O resto, se eu falar, é palpite.",
            ["Nina Marçal"] = "Espera. Vira do outro lado… Não, eu ia te dar uma pista errada.",
            ["Joaquim Neves"] = "Mostra outra hora, com calma.",
            ["Elisa Neves"] = "Você já perguntou pra quem te deu isso, meu bem?",
            ["Mauro Neves"] = "Queria poder ajudar, mas disso eu entendo pouco.",
            ["Duda Neves"] = "Deixa eu adivinhar... não, essa eu não sei.",
            ["Amélia Faria"] = "Antes de opinar, eu precisaria saber de onde isso veio.",
            ["Sara Faria"] = "Vamos por partes. Onde foi que você encontrou isso?",
            ["Tomás Faria"] = "Posso pegar? Tá bom, eu olho só com o olho.",
            ["Ivo Batista"] = "Dessa vez vou ficar te devendo uma resposta.",
            ["Helena Batista"] = "Não sei, Nilo. Você quer que eu pergunte em casa?",
            ["Luana Batista"] = "O que você quer saber, exatamente? Se eu já vi? Assim, não lembro.",
            ["Dalva Seixas"] = "Não sei o que é, mas até a noite eu descubro.",
            ["Osvaldo Seixas"] = "Deixa eu ver de perto. Não reconheço.",
            ["Bento Nogueira"] = "Se alguém vier perguntar por isso, mando procurar você.",
            ["Joana Nogueira"] = "Me dá um instante pra pensar… Não, não lembro de ter visto.",
            ["Rita Nogueira"] = "Se eu disser que reconheci, vou estar inventando.",
            ["Inês Costa"] = "Posso olhar, se você quiser. Não sei se vou ser de muita ajuda.",
            ["Marina Costa"] = "Palpite serve? Melhor não. Você tá com pressa.",
            ["Vítor Gomes"] = "Nunca reparei.",
            ["André Gomes"] = "Posso dizer que eu não reconheço. Pelo meu pai eu não respondo.",
            ["Cecília Moura"] = "Você tem certeza de que sou eu quem deve ver isso?"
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
