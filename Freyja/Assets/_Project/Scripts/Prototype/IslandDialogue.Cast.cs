using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Freyja.Prototype
{
    // Falas de ambiente do restante do elenco. Só as perguntas extras (Celina, nomes riscados, horta, recado de Ivo) registram pista no caderno.
    public sealed partial class IslandDialogue
    {
        private IEnumerable<Resident> AmbientCast()
        {
            Transform cast = nuno != null ? nuno.parent : null;
            if (cast == null) yield break;

            // sceneName é o nome do objeto na cena; name é o que aparece na conversa.
            Resident Line(string sceneName, string portrait, string greeting, string question, string answer, string followUp,
                string name = null, params Topic[] extra) =>
                new Resident(cast.Find(sceneName), name ?? sceneName, "Retrato" + portrait, greeting,
                    extra.Prepend(new Topic(question, answer) { Familiar = true, FollowUp = followUp }).ToArray());

            // A lembrança do bote continua fresca até a primeira conversa sobre a partida.
            bool JustLanded() => Knows(EntryId.RescueCount) && !Knows(EntryId.NextBoat) && Today(1);
            bool AwayFromPier() => Today(1) && !JustLanded();
            yield return new Resident(cast.Find("Amiga de coral"), "Lara", "RetratoLara",
                "Nilo, escuta um instante.",
                new Topic("Você viu quando ele esticou a mão?",
                    "Vi. Fiquei esperando ele puxar o Breno pelo braço. Só que a palma tava virada pro Breno. Ele queria barrar a subida.", when: JustLanded),
                new Topic("Acha que eles querem mesmo que a gente vá embora?",
                    "Repara nas perguntas. Ninguém quer saber de onde a gente veio. Todo mundo quer saber a que horas a gente sai.", when: AwayFromPier),
                new Topic("Aquela voz vinha da escola?",
                    "O eco me enganou na primeira vez. A voz chega antes, bem nítida. Depois é que o som se espalha.", when: () => Today(2) && HasEntry("M05_Voz") && !Cured(2)),
                new Topic("Você ouviu o que a Luana disse?",
                    "Ela reconheceu a voz do pai na própria boca. Eu queria ter perguntado há quanto tempo ela ouvia aquilo.", when: () => Cured(2) && StoryDay <= Campaign.LastDay),
                new Topic("O que eu digo quando for chamar o pessoal?",
                    "Pergunta se querem vir. Depois espera um pouco. Tem gente que precisa de tempo pra responder.", when: () => Today(3) && HasEntry("C16")))
            {
                Mood = () => JustLanded() ? "Quando o Breno tava no bote, o homem do cais ficou contando. Você ouviu?" : null
            };
            yield return new Resident(cast.Find("Amigo de verde"), "Breno", "RetratoBreno",
                "Nilo, tô aqui.",
                new Topic("Machucou a mão?",
                    "Só queimou um pouco. Na hora eu pensei em soltar. Aí vi você e a Lara fazendo força do outro lado.", when: JustLanded),
                new Topic("Você ainda quer voltar pro bote?", "Se você for junto, quero. Por um instante eu achei que ia ver vocês dois ficando cada vez menores.", when: AwayFromPier),
                new Topic("Você viu o barco do André fazer a curva?",
                    "Não. Fiquei de olho na proa. Ele remou reto e deu de cara com a gente de novo.", when: () => HasEntry("C08")),
                new Topic("Como foi dormir no barco?",
                    "Eu deitava, ouvia um estalo, ia conferir a amarra. Na terceira vez a Lara foi junto.", when: () => Today(2)),
                new Topic("Acha que o Vítor passa da pedra?",
                    "Se ele passar, eu vou querer ver esse tal de outro lado. Você rema a primeira metade?", when: () => Today(4)))
            {
                Mood = () => JustLanded() ? "Ainda tô sentindo o bote balançar. Valeu por não soltar, Nilo." : null
            };

            // Casas baixas
            yield return Line("Artur Marçal", "Artur", "Sou o Artur. Respondo pelo cais.",
                "Você sempre conta quem desembarca?",
                "Na volta eu confiro um por um. Se faltar alguém, ainda dá tempo de ir buscar.",
                "De noite eu ainda faço a conta. Às vezes tenho de levantar pra conferir.",
                null, new Topic("Por que tentou impedir meu amigo de subir?",
                    "Eu tinha acabado de contar. Trinta e dois. Ele pôs o pé na madeira e eu tive que abrir o caderno de novo.",
                    when: () => Today(1) && !Cured(1) && Knows(EntryId.RescueCount)));
            yield return Line("Rosa Marçal", "Rosa", "Sou a Rosa. Trabalho com as redes e com o peixe.",
                "Quem te ensinou a remendar rede?",
                "Aprendi com minha irmã. Ela fechava um olho pra achar o fio arrebentado. Hoje eu faço igual. Até quando o buraco é do tamanho da minha mão.",
                "Você me fez lembrar de uma coisa. Ela fechava o olho esquerdo. Eu fecho o direito.",
                null, new Topic("Quem era a Celina da rede?",
                    "Minha irmã. Fazia rede melhor do que eu. Essa ficou com a última carreira por terminar, e eu não tive coragem de acabar.",
                    EntryId.Celina, scene: "M01_RedeDeCelina"),
                new Topic("Artur riscou nomes no caderno?",
                    "Antes do café ele lê a lista inteira, até sei a ordem. Na manhã em que vocês chegaram, só ouvi o lápis riscando. Vi os nomes. Gente que ainda tava em terra.",
                    EntryId.RosaCrossedNames, clue: "E11"),
                new Topic("Onde está Caio?", "Quando o pai fica assim, ele some pra horta do Mauro.",
                    EntryId.RosaGarden, when: () => Today(1) && !Cured(1) && cinematics.HasPlayed("M02_FolhaRasgada")),
                new Topic("Como está Artur?", "Ele pediu desculpas ao Caio. Agora quem puxa a rede é o menino, e o pai segura a ponta.",
                    EntryId.RosaAfterCure, when: () => Cured(1)));
            yield return Line("Caio Marçal", "Caio", "Caio. Se precisar de uma mão no cais, pode me chamar.",
                "Seu pai já deixa você cuidar dos barcos sozinho?",
                "Deixa. Quer dizer, ele fica ali por perto. Depois que eu amarro, vai e puxa a corda. Nunca soltou.",
                "Na primeira vez que ele não conferir meu nó, acho que vou lá conferir o dele.",
                null, new Topic("Seu nome está riscado nesta folha.",
                    "Foi meu pai. Me mandou voltar pro barco. Nem me chamou pelo nome.",
                    EntryId.CaioSentAway, clue: "E11"),
                new Topic("O que você está fazendo aqui?",
                    "Dando comida pro lagarto. O rosa. Meu pai diz que é bobagem. Antes ele vinha comigo.",
                    EntryId.CaioLizard, when: () => !CarryingLizard && cinematics != null && cinematics.Events != null &&
                        cinematics.Events.IsThere("Caio Marçal")),
                new Topic("E a comida do lagarto?", "Agora ele está com você. Cuida dele.",
                    when: () => CarryingLizard && (Knows(EntryId.CaioLizard) || Knows(EntryId.CaioNotMine))),
                // Para quem só achou o rastro, com Caio já longe da horta.
                new Topic("Que bicho deixou pegadas na horta?",
                    "O lagarto. O rosa. Eu levo comida pra ele. Meu pai diz que é bobagem. Antes ele vinha comigo.",
                    EntryId.CaioLizard, clue: "E15", when: () => !CarryingLizard && !Knows(EntryId.LizardInHand) && !Knows(EntryId.CaioLizard) && (cinematics == null ||
                        cinematics.Events == null || !cinematics.Events.IsThere("Caio Marçal"))));
            yield return Line("Lídia Pires", "Lidia", "Sou a Lídia. Os pedidos do continente passam por mim.",
                "Como você decide quem recebe primeiro?",
                "Guardo a vez de quem teve que sair da fila. A pessoa vai acudir um filho, volta e acabou a farinha. Aconteceu comigo uma vez.",
                "Quando a Bia era pequena, era ela que guardava meu lugar. Sentava em cima do saco.");
            yield return Line("Bia Pires", "Bia", "Eu sou a Bia. Você veio naquele barco pequeno?",
                "Como é que você reconhece um barco de longe?",
                "Desenho a frente. De lado é fácil, tem o nome. Quero saber qual é quando ainda tá vindo. Assim dá tempo de chamar a mãe.",
                "No desenho de vocês eu fiz três cabeças. Se eu apagar uma, dá pra ver o remendo no barco.");
            yield return Line("Teresa Faria", "Teresa", "Teresa. Se quiser um livro emprestado, fale comigo.",
                "Dá tempo de ler antes de ir embora?",
                "Leia um capítulo. Eu marco onde você parou e empresto o livro aberto ali pra outra pessoa. Minha filha Clara detesta. Sempre volta ao começo.",
                "Já sei qual livro. Tem um sujeito que passa a história toda adiando uma viagem.");
            yield return Line("Clara Faria", "Clara", "Eu sou a Clara. Faço comida por encomenda.",
                "Você cozinha até pra quem tá de viagem?",
                "Faço duas porções. Uma vai pro barco. A outra fica com quem deu tchau. Geralmente é essa que volta inteira.",
                "Tem gente que só consegue comer depois que o barco some de vista. Guardo a panela no fogo baixo.");
            yield return Line("Raul Marçal", "Raul", "Raul. Conserto casco e motor.",
                "Tem conserto pro nosso bote?",
                "Preciso ver o rombo por dentro. Por fora, qualquer tábua bem pregada engana. Até a primeira onda.",
                "Se a minha filha, a Nina, pedir pra olhar também, deixa. Ela enxerga trinca onde eu vejo risco.");
            yield return Line("Nina Marçal", "Nina", "Sou a Nina, da oficina.",
                "Como você encontra uma rachadura pequena?",
                "Encho de água por dentro e espero a primeira gota aparecer por fora. Meu pai já vem com a tábua cortada. Às vezes a gota aparece do outro lado.",
                "Quer saber a parte boa? Ele fica quietinho, esperando a gota comigo.");

            // Casas altas
            yield return Line("Joaquim Neves", "Joaquim", "Joaquim Neves. Cuido das mudas aqui na ilhota.",
                "Como o senhor sabe quando uma muda pegou?",
                "Tem que esperar a folha nova. A que veio junto pode ficar verdinha um tempão, mesmo sem raiz. Aprendi isso perdendo um pé de limão.",
                "Na primavera seguinte, o Mauro apareceu com duas mudas de limão. Uma pra cada um tentar.");
            yield return Line("Elisa Neves", "Elisa", "Meu nome é Elisa. Faço as conservas que vão pra venda.",
                "Como sabe quantos vidros guardar pra casa?",
                "Se eu contar só quem dorme lá, falta. O Joaquim mora na ilhota. Ainda gosta do figo com a casca inteira.",
                "O vidro dele fica atrás dos outros. Se eu deixar na frente, acabo abrindo pra ver se tá bom.");
            yield return Line("Mauro Neves", "Mauro", "Sou o Mauro. Tomo conta da horta lá em cima.",
                "Você dá conta da horta toda sozinho?",
                "Eu ia dizer que sim. Minha filha Duda me ouve dizer isso e pergunta se os cestos descem a encosta sozinhos.",
                "Se encontrar a Duda, diga que eu contei dos cestos. Vai ser bom ela ouvir de outra pessoa.",
                null, new Topic("Ivo disse que termina o seu muro antes de ir.",
                    "Antes de ir... Ele falou assim? Pergunte a Artur por que tanta pressa.",
                    EntryId.MauroMessage, clue: nameof(EntryId.IvoDeparture), when: () => StoryDay <= Campaign.LastDay && !HasEntry("M07_Adiado")));
            yield return Line("Duda Neves", "Duda", "Pode me chamar de Duda.",
                "O que é que dizem quando chega visita?",
                "“Que horas você vai embora?” Eu achava engraçado até ver meu pai perguntar isso com a mão tremendo.",
                "Ele esconde a mão no bolso agora. Eu finjo que não vejo.");
            yield return Line("Amélia Faria", "Amelia", "Sou Amélia Faria. Guardo as fotografias e as chaves do salão.",
                "Quem põe os nomes no verso das fotos?",
                "Pergunto a duas pessoas, em separado. Às vezes elas discordam até sobre quem tirou a foto. Nesses casos, deixo a lápis.",
                "É difícil lembrar quem ficou atrás da câmera. A voz fica mais tempo que o rosto.");
            yield return Line("Sara Faria", "Sara", "Sou a Sara, professora do salão. Pode falar, eu escuto.",
                "Como você explica a uma criança que alguém vai partir?",
                "Primeiro eu pergunto o que ela ouviu. O Tomás achava que o navio trazia todo mundo de volta na viagem seguinte.",
                "Ainda tô procurando um jeito de explicar o que é pra sempre pra um menino de nove anos.",
                null, new Topic("Luana está diferente?",
                    "Ela errou uma conta no quadro e não apagou. Luana sempre apaga. E terminou a minha frase com a voz do pai.",
                    EntryId.SaraOnLuana, when: () => Today(2) && !Cured(2) && (Memory.Known("Luana Batista") || HasEntry("M05_Voz") || HasEntry("M05_Etiqueta"))),
                WhereIsTheBoy());
            yield return CrabBoy(Line("Tomás Faria", "Tomas", "Eu sou o Tomás.",
                "Onde é que você joga bola?",
                "No largo. Uma trave é a minha mochila, a outra é onde a bola passa. Senão eu erro muito.",
                "Pensei melhor. Se você ficar no gol, as duas traves têm que ficar paradas."));
            yield return Line("Helena Batista", "Helena", "Sou a Helena. O Ivo é meu marido.",
                "O que vocês já prepararam pro bebê?",
                "Tô fazendo um casaquinho. A Luana quer dobrar a manga pra durar mais. Eu queria que o pai dela visse como fica pequenininho agora.",
                "Eu sei soltar uma bainha, Nilo. O que eu não sei é como vou contar pro bebê quem fez os degraus lá de casa.",
                null, new Topic("Ivo falou com você hoje?",
                    "Falou como quem já foi. Deixou um degrau pela metade e não disse o nome do bebê. Ontem ele dizia.",
                    EntryId.HelenaOnIvo, when: () => Today(3) && !Cured(3)),
                new Topic("O que o Ivo disse do casaquinho?",
                    "Perguntou se cabia a mão dele na manga. A mão dele, Nilo! Deu pra enfiar dois dedos. A gente riu até o bebê chutar.",
                    when: () => Cured(3) && HasEntry("C14")));
            yield return Line("Dalva Seixas", "Dalva", "Sou a Dalva, dos ovos. E você é um dos três, acertei?",
                "Como soube da gente tão depressa?",
                "O pessoal queria saber se eu tinha mais três ovos. Perguntei se era visita. Quando cheguei no largo já tavam dizendo que fui eu que vi o barco.",
                "Se você ouvir que eu tava no cais, corrige pra mim. Eu também vou corrigir.");
            yield return Line("Osvaldo Seixas", "Osvaldo", "Osvaldo. Cuido das calhas e da cisterna.",
                "Como você descobre onde a água parou?",
                "Vou escutando. Uma calha seca ainda estala um pouco. A última que estalou me diz onde começar.",
                "De madrugada é mais fácil. Até um pingo no fundo do balde se ouve.");

            // Casas do leste
            yield return Line("Bento Nogueira", "Bento", "Bento Nogueira, da venda. Diga o que precisa.",
                "O que o pessoal leva quando embarca?",
                "Uns pedem pão, outros linha. Quase todos compram duas vezes. Voltam sozinhos pra deixar uma coisa paga pra quem fica.",
                "O nome de quem pagou eu guardo pra mim. Tem freguês que conta com isso.");
            yield return Line("Joana Nogueira", "Joana", "Eu sou a Joana. O pão da venda sai do meu forno.",
                "Dá pra saber quem chegou só pelo pedido?",
                "Pelo pedido, às vezes. Pelo jeito de partir o pão, quase sempre. Minha filha, a Rita, tira o miolo de uma vez e me dá a casca. Desde pequena.",
                "Ela já tem dezessete anos. Ainda guarda a casca pra mim quando a gente briga.");
            yield return Line("Rita Nogueira", "Rita", "Eu sou a Rita. Anoto os pedidos no balcão.",
                "Você anota tudo o que ouve na venda?",
                "Se eu anotasse, não sobrava espaço pro preço. Tem gente que baixa a voz e esquece que eu ainda tô ali com o lápis na mão.",
                "Quando eu paro de escrever é que começam a escolher as palavras.");
            yield return Line("Inês Costa", "Ines", "Sou a Inês, enfermeira. Posso te fazer uma pergunta? Vocês três estão bem?",
                "Eu tô. O que eu preciso observar nos outros dois?",
                "Pergunta a eles quando estiverem a sós. Na frente dos amigos, todo mundo responde igual a você.",
                "Se alguém quiser conversar em particular, eu vou até lá.");
            yield return Line("Marina Costa", "Marina", "Marina. Os lampiões do cais ficam por minha conta.",
                "Qual você acende primeiro?",
                "O da ponta. É o último que o pessoal vê quando vai embora. Se eu começar pelo largo, o barco sai antes de eu chegar lá.",
                "A Inês reconhece de longe quando sou eu. Diz que os outros fazem o caminho mais curto.");
            yield return Line("Vítor Gomes", "Vitor", "Vítor Gomes. Pesco aqui na costa.",
                "Como o senhor sabe que é hora de voltar?",
                "Olho pro meu filho, o André. Se ele muda a mão no remo duas vezes seguidas, já deu. Digo que o vento virou.",
                "Ele sabe que eu vi. Mesmo assim dá uma olhada pro vento.");
            yield return Line("André Gomes", "Andre", "André. Pesco com meu pai, o Vítor.",
                "Quem decide a hora de voltar?",
                "Meu pai diz que é o vento. Engraçado que o vento sempre vira quando começa a arder a palma da minha mão.",
                "Eu podia trocar de mão mais cedo. Mas gosto de ficar lá com ele, mesmo sem peixe.");
            yield return Line("Cecília Moura", "Cecilia", "Cecília Moura. Eu conduzo as reuniões da vila.",
                "E se alguém ficar calado na reunião?",
                "Eu tento perguntar em particular, depois. Já confundi silêncio com concordância. É bem mais fácil cometer esse erro quando a sala inteira quer ir pra casa.",
                "Às vezes a pessoa só encontra as palavras depois que a gente já escreveu a ata.");
        }
    }
}
