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
            [(Bottle, "Caio Marçal")] = "Quem sai de barco não olha para trás. Esse olhou.",
            [(Bottle, "Artur Marçal")] = "Papel sem nome não entra no caderno. Onde você achou isso?",
            [(Bottle, "Nuno Pires")] = "Sem assinatura, não registro. Mas leia mais baixo.",
            [(Bottle, "Luana Batista")] = "Repara: não pede ajuda. Só avisa. Quem escreveu já tinha desistido de sair.",
            [(Bottle, "Ivo Batista")] = "Eu tenho um barco marcado. Não me mostra isso hoje.",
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
            [(Lunch, "Lara")] = "O nó está bonito demais para ser só almoço.",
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
            [(Photos, "Breno")] = "Tenta a escada. Escada não anda.",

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
            [(Wedge, "Mauro Neves")] = "O portão ainda não me perdoou.",
            [(Wedge, "Raul Marçal")] = "Madeira dura. Quem fez sabia.",
            [(Wedge, "Breno")] = "Um pedacinho de pau segura uma escada. Bonito."
        };

        /// <summary>De quem não tem nada a dizer sobre aquele objeto.</summary>
        internal static readonly IReadOnlyDictionary<string, string> Shrug = new Dictionary<string, string>
        {
            ["Lara"] = "Guarda. A gente ainda não sabe para que serve.",
            ["Breno"] = "Não faço ideia. Mas eu carregava.",
            ["Artur Marçal"] = "Isso não é assunto do cais.",
            ["Rosa Marçal"] = "Não é meu. E não me diz nada.",
            ["Caio Marçal"] = "Nunca vi. Quer que eu pergunte por aí?",
            ["Nuno Pires"] = "Não passou por mim. Se passasse, eu lembrava.",
            ["Lídia Pires"] = "Ninguém encomendou isso comigo.",
            ["Bia Pires"] = "Segura mais alto. Pronto, já desenhei.",
            ["Teresa Faria"] = "Não tem página, não é comigo.",
            ["Clara Faria"] = "Não encosta isso na panela.",
            ["Raul Marçal"] = "Não está quebrado. Não mexo.",
            ["Nina Marçal"] = "Não é a minha chave de boca. Que pena.",
            ["Joaquim Neves"] = "Mostra outra hora, com calma.",
            ["Elisa Neves"] = "Não cabe no vidro, não é comigo.",
            ["Mauro Neves"] = "Não nasceu aqui na horta, isso eu garanto.",
            ["Duda Neves"] = "Deixa eu adivinhar... não, essa eu não sei.",
            ["Amélia Faria"] = "Não está no meu arquivo.",
            ["Sara Faria"] = "Bom objeto para uma redação. Comece descrevendo.",
            ["Tomás Faria"] = "Legal! Troca por um gol?",
            ["Ivo Batista"] = "Não é coisa de degrau. Não sei dizer.",
            ["Helena Batista"] = "Não é de costura. Nisso eu não ajudo.",
            ["Luana Batista"] = "Não é dos livros do salão.",
            ["Dalva Seixas"] = "Não sei o que é, mas até a noite eu descubro.",
            ["Osvaldo Seixas"] = "Bate nisso. Hum. Não, não conheço o som.",
            ["Bento Nogueira"] = "Não comprou aqui. Eu teria cobrado mais.",
            ["Joana Nogueira"] = "Não vai ao forno, não é comigo.",
            ["Rita Nogueira"] = "Não anotei nada disso para ninguém.",
            ["Inês Costa"] = "Não machuca nem cura. Então não sei.",
            ["Marina Costa"] = "Não acende, não é minha.",
            ["Vítor Gomes"] = "Não é do mar.",
            ["André Gomes"] = "Não conheço. Meu pai diria só “hum”.",
            ["Cecília Moura"] = "Pode entrar na pauta. No fim dela."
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
