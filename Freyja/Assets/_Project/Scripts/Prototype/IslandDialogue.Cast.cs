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
                    extra.Prepend(new Topic(question, answer) {
                        Familiar = true,
                        FollowUp = followUp,
                        Plain = sceneName switch
                        {
                            "Rosa Marçal" => "Minha irmã. Pode deixar a rede aí. Eu termino sozinha.",
                            "Rita Nogueira" => "Não precisa anotar. Pode levar o que quiser.",
                            _ => null
                        }
                    }).ToArray());

            // A lembrança do bote continua fresca até a primeira conversa sobre a partida.
            bool JustLanded() => Knows(EntryId.RescueCount) && !Knows(EntryId.NextBoat) && Today(1);
            bool AwayFromPier() => Today(1) && !JustLanded();
            // Dia 1 com culpado sorteado (spec 252): as perguntas são as mesmas em toda partida; só a resposta muda.
            bool Took(string who) => Campaign.Possessed(1) == who + " Marçal";
            bool Lost(string name) => Campaign.Possessed(1) == name;
            bool Hunt(EntryId after) => Today(1) && !Cured(1) && Knows(after);
            yield return new Resident(cast.Find("Amiga de coral"), "Lara", "RetratoLara",
                "Fala, gênio.",
                new Topic("Você viu quando ele esticou a mão?",
                    "Vi. Achei que ele ia puxar o Breno. Que nada! A palma tava virada pra fora, tipo “pare”. O Breno pendurado no barco e o homem organizando fila.", when: JustLanded),
                new Topic("Acha que eles querem mesmo que a gente vá embora?",
                    "Gênio, ninguém perguntou de onde a gente veio. Só a que horas a gente sai. Já me perguntaram isso mais do que o meu nome.", when: AwayFromPier),
                new Topic("Aquela voz vinha da escola?",
                    "O eco me enganou na primeira, e eu odeio ser enganada por parede. A voz chega antes, bem limpinha. O resto vem depois, todo espalhado.", when: () => Today(2) && HasEntry("M05_Voz") && !Cured(2)),
                new Topic("Você ouviu o que a Luana disse?",
                    "Ouvi. Ela percebeu a voz do pai saindo da própria boca. Eu tinha uma piada pronta, sabia? Engoli. Devia ter perguntado há quanto tempo ela ouvia aquilo.", when: () => Cured(2) && StoryDay <= Campaign.LastDay),
                new Topic("O que eu digo quando for chamar o pessoal?",
                    "Pergunta se querem vir e fecha a boca. Essa é a parte difícil pra você, gênio: esperar a resposta.", when: () => Today(3) && HasEntry("C16")))
            {
                Mood = () => JustLanded() ? "Ouviu o homem do cais? O Breno pendurado no barco e ele contando. Contando, Nilo! Em voz alta!" : null
            };
            yield return new Resident(cast.Find("Amigo de verde"), "Breno", "RetratoBreno",
                "Nilão! Tem comida?",
                new Topic("Machucou a mão?",
                    "Vou perder os dez dedos. … Tá, queimou um pouco. Na hora eu pensei em soltar. Aí vi você e a Lara puxando do outro lado e fiquei com vergonha.", when: JustLanded),
                new Topic("Você ainda quer voltar pro barco?", "Querer, querer, eu quero um bife. Mas se você for, eu vou. É que uma hora ali eu vi vocês dois ficando pequenininhos, e não gostei do tamanho.", when: AwayFromPier),
                new Topic("Você viu o barco do André fazer a curva?",
                    "Que curva, Nilão? Não teve curva! Eu não tirei o olho da proa. Ele remou reto, reto, e deu de cara com a gente de novo.", when: () => HasEntry("C08")),
                new Topic("Como foi dormir no barco?",
                    "Dormir? Estalava, eu levantava e ia conferir a amarra. Umas quarenta vezes. Três. Na terceira a Lara foi junto e nem tirou sarro.", when: () => Today(2)),
                new Topic("Acha que o Vítor passa da pedra?",
                    "Se passar, eu quero ver esse tal de outro lado. Deve ter padaria. Você rema a primeira metade, Nilão, que eu tô fraco.", when: () => Today(4)))
            {
                Mood = () => JustLanded() ? "Tô bem! Tô ótimo. É o chão que tá balançando ou sou eu? … Valeu por não soltar, Nilão." : null
            };

            // Casas baixas
            yield return Line("Artur Marçal", "Artur", "Nome. Hora que chegou. Hora que vai embora. Nessa ordem. O meu é Artur.",
                "Você sempre conta quem desembarca?",
                "E você não conta? Conto na ida, conto na volta, um por um. Se faltar alguém, ainda dá tempo de ir buscar. Que horas são?",
                "De noite eu conto de novo. Levanto, confiro, deito. Não anota isso, visitante. Quem anota aqui sou eu.",
                null, new Topic("Por que tentou impedir meu amigo de subir?",
                    "Eu tinha acabado de fechar a conta. Trinta e dois! Aí ele me põe o pé na madeira, sem avisar, e eu tenho que abrir o caderno de novo. Você acha certo?",
                    when: () => Today(1) && !Cured(1) && Knows(EntryId.RescueCount)),
                new Topic("Quem gritou essa madrugada?",
                    "Um homem do barco de mantimentos. Pediu pra dormir em terra e eu deixei. O único que eu deixei. Aqui a gente tranca a porta quando o sol baixa. Ele não sabia. Ninguém avisou. … Eu não avisei.",
                    EntryId.SailorDeath, when: () => Hunt(EntryId.RescueCount)),
                new Topic("A Rosa está bem?",
                    "Sete e dez, o Raul levou a agulha dela. A agulha da Rosa! Sabe o que ela disse? “Fique à vontade.” Uma vida com ela, visitante. Nem eu ponho a mão naquela agulha.",
                    EntryId.ArturOnRosa, when: () => Took("Rosa") && Hunt(EntryId.DalvaOnRosa)),
                new Topic("A Rosa está bem?",
                    "Às seis e vinte já tinha xingado o Raul, o peixe e eu. Nessa ordem. Por que a pergunta?",
                    EntryId.ArturOnRosa, when: () => !Took("Rosa") && Hunt(EntryId.DalvaOnRosa)));
            yield return Line("Rosa Marçal", "Rosa", "Que cara é essa, criatura? Comeu? Não comeu. Segura essa ponta. Rosa.",
                "Quem te ensinou a remendar rede?",
                "Minha irmã. Ela fechava um olho pra achar o fio arrebentado. Eu faço igual, até quando o buraco é do tamanho da minha mão. Para de rir e segura direito.",
                "Por sua culpa passei o dia pensando nisso. Ela fechava o olho esquerdo. Eu fecho o direito. A vida inteira fechando o olho errado.",
                null, new Topic("Quem era a Celina da rede?",
                    "Minha irmã. Fazia rede melhor que eu e não me deixava esquecer. Nessa falta a última carreira, e eu não tive coragem de acabar. Pronto, falei. Agora larga essa ponta.",
                    EntryId.Celina, scene: "M01_RedeDeCelina"),
                new Topic("Artur riscou nomes no caderno?",
                    "Antes do café ele lê a lista inteira. Até eu sei a ordem, e eu tenho peixe pra limpar. Na manhã em que vocês chegaram, só ouvi o lápis riscando. Fui olhar os nomes, criatura. Era gente que ainda tava em terra.",
                    EntryId.RosaCrossedNames, clue: "E11", when: () => Took("Artur")),
                new Topic("Artur riscou nomes no caderno?",
                    "Riscou. O filho, o irmão, até a Clara. Ele deixou aquele homem dormir em terra, e agora quer pôr a ilha inteira num barco antes do sol baixar. Não dormiu, não comeu e já gritou com o peixe. É ele, sim, criatura.",
                    EntryId.RosaCrossedNames, clue: "E11", when: () => !Took("Artur"))
                    { Plain = "Riscou, sim. Ele deixou aquele homem dormir em terra e quer mandar a família embora antes do pôr do sol. É só isso. Obrigada por perguntar." },
                new Topic("Onde está Caio?", "Na horta do Mauro. Quando o pai fica assim, ele some pra lá. E sem almoço, que eu reparei.",
                    EntryId.RosaGarden, when: () => Today(1) && !Cured(1) && cinematics.HasPlayed("M02_FolhaRasgada"))
                    { Plain = "O moço? Na horta do Mauro. Ele costuma ir para lá." },
                new Topic("Como está Artur?", "Pediu desculpa ao Caio. O Artur! Desculpa! Achei que era febre. Agora quem puxa a rede é o Caio, e o pai segura a ponta, quietinho.",
                    EntryId.RosaAfterCure, when: () => Cured(1) && Took("Artur")),
                new Topic("Você está bem?", "Uma mão dava o nó, a outra desfazia. O dia inteiro. Aí você me enfiou aquele bicho no colo e as duas voltaram a ser minhas. Come alguma coisa. E não conta pro Caio que eu chorei.",
                    EntryId.RosaAfterCure, when: () => Cured(1) && Took("Rosa")),
                new Topic("Como está o Nuno?", "Falou alto o dia inteiro, o Nuno! Aí pegou o bicho e voltou a cochichar. Nunca gostei tanto de não ouvir ninguém, criatura.",
                    EntryId.RosaAfterCure, when: () => Cured(1) && Lost("Nuno Pires")),
                new Topic("Como está a Rita?", "Me deu farinha de graça, criatura. A Rita! Achei que era sono. Aí ela segurou o bicho e me cobrou a farinha. Paguei quase chorando.",
                    EntryId.RosaAfterCure, when: () => Cured(1) && Lost("Rita Nogueira")));
            yield return Line("Caio Marçal", "Caio", "Caio! Quem manda no cais sou eu. Quer dizer, é meu pai. Mas quando ele almoça, sou eu.",
                "Seu pai já deixa você cuidar dos barcos sozinho?",
                "Sozinho, sozinho! Quer dizer, ele fica ali perto. Aí eu amarro, ele vem e puxa a corda pra ver. Mas nunca soltou, cara. Nunca!",
                "No dia que ele não conferir o meu nó, eu vou lá e confiro o dele. Fazendo a mesma cara.",
                null, new Topic("Seu pai anda diferente hoje?",
                    "Cansado, cara. Só isso. Desde a chuva ele não dorme direito. Quer dizer, ninguém dorme. Mas ele é o pai.",
                    EntryId.CaioTired, when: () => Today(1) && !Cured(1) && !Knows(EntryId.CaioSentAway)),
                new Topic("Sua mãe viu seu pai riscar gente que ainda está aqui.",
                    "Tá. Não é cansaço. No barco ele olhou pra mim e não me reconheceu, cara. Eu disse cansaço porque, se não for cansaço, é o quê? Quer dizer, você sabe o quê. Eu não quero saber.",
                    EntryId.CaioAdmits, clue: nameof(EntryId.RosaCrossedNames), when: () => Took("Artur") && Hunt(EntryId.CaioTired)),
                new Topic("Sua mãe viu seu pai riscar gente que ainda está aqui.",
                    "Tá. Não é só cansaço. Foi ele que deixou aquele homem dormir em terra, cara. De madrugada abriu a minha porta e perguntou a hora. Quer dizer, ele tem relógio. Só queria ver se eu tava lá.",
                    EntryId.CaioAdmits, clue: nameof(EntryId.RosaCrossedNames), when: () => !Took("Artur") && Hunt(EntryId.CaioTired)),
                new Topic("Sua mãe anda calada hoje?",
                    "A mãe? Tá de olho no pai. Quando ele não dorme ela para de falar e fica vigiando. Comigo ela fala. Fala até demais. É dele que ela tá com medo, cara, não de mim.",
                    EntryId.CaioOnRosa, when: () => Took("Artur") && Hunt(EntryId.DalvaOnRosa)),
                new Topic("Sua mãe anda calada hoje?",
                    "Ela me serviu café e falou “de nada, moço”. Moço, cara! Eu ri. Quer dizer, achei que era brincadeira. Ela não riu. Ficou esperando eu ir embora.",
                    EntryId.CaioOnRosa, when: () => Took("Rosa") && Hunt(EntryId.DalvaOnRosa)),
                new Topic("Sua mãe anda calada hoje?",
                    "Ela cortou a mão remendando rede no escuro, cara. Depois do grito não deixou ninguém acender a luz. Mandou eu não contar e eu falei “deixa comigo”. Quer dizer… você não ouviu isso de mim.",
                    EntryId.CaioOnRosa, when: () => !Took("Artur") && !Took("Rosa") && Hunt(EntryId.DalvaOnRosa)),
                new Topic("Seu nome está riscado nesta folha.",
                    "Foi meu pai. Ele me mandou voltar pro barco. Que barco, cara? Eu moro aqui! E nem me chamou pelo nome.",
                    EntryId.CaioSentAway, clue: "E11", when: () => Took("Artur")),
                new Topic("Seu nome está riscado nesta folha.",
                    "Foi meu pai. Ele quer me pôr num barco antes do sol baixar. Que barco, cara? Eu moro aqui! Aí ele voltou, me chamou pelo nome e mandou eu almoçar. Quer dizer, gritou.",
                    EntryId.CaioSentAway, clue: "E11", when: () => !Took("Artur")),
                new Topic("Desculpa, mas o que você está fazendo aqui?",
                    "Nada! Quer dizer, dando comida pro lagarto. O rosa. Meu pai diz que é bobagem. Antes ele vinha comigo.",
                    EntryId.CaioLizard, when: () => !CarryingLizard && cinematics != null && cinematics.Events != null &&
                        cinematics.Events.IsThere("Caio Marçal")),
                new Topic("E a comida do lagarto?", "Ele tá com você agora, né? Deixa comigo. Quer dizer, deixa com você. Cuida dele, cara.",
                    when: () => CarryingLizard && (Knows(EntryId.CaioLizard) || Knows(EntryId.CaioNotMine))),
                // Para quem só achou o rastro, com Caio já longe da horta.
                new Topic("Que bicho deixou pegadas na horta?",
                    "O lagarto. O rosa. Não ri, cara, é rosa mesmo! Eu levo comida pra ele. Meu pai diz que é bobagem. Antes ele vinha comigo.",
                    EntryId.CaioLizard, clue: "E15", when: () => !CarryingLizard && !Knows(EntryId.LizardInHand) && !Knows(EntryId.CaioLizard) && (cinematics == null ||
                        cinematics.Events == null || !cinematics.Events.IsThere("Caio Marçal"))));
            yield return Line("Lídia Pires", "Lidia", "Lídia. Se é pedido, tem fila. Se é urgente, tem fila também.",
                "Como você decide quem recebe primeiro?",
                "Primeiro, a ordem da lista. Segundo, quem saiu da fila pra acudir um filho não perde a vez. Terceiro, não adianta inventar filho. Eu conheço todos.",
                "Uma vez fui acudir a Bia, voltei e tinha acabado a farinha. Não levantei a voz. No dia seguinte a fila tinha regra.",
                null, new Topic("O Nuno chamou a Rita pelo número da casa.",
                    "Primeiro: ele chama assim desde que pegou as listas. Segundo: em casa me chama de B2 quando quer ganhar discussão. Não ganha. Se ele mudasse, eu saberia antes da fila.",
                    EntryId.LidiaOnNuno, when: () => !Lost("Nuno Pires") && Hunt(EntryId.NunoNumbers)),
                new Topic("O Nuno chamou a Rita pelo número da casa.",
                    "Primeiro: isso é antigo. Segundo: hoje ele me chamou de “a senhora”. Terceiro: passou a noite em pé do lado da cama, me olhando. Não me pergunte o quarto.",
                    EntryId.LidiaOnNuno, when: () => Lost("Nuno Pires") && Hunt(EntryId.NunoNumbers)));
            yield return Line("Bia Pires", "Bia", "Eu sou a Bia. Você é o que fala ou o que quase morreu? É pra eu pôr a boca certa no desenho.",
                "Desculpa, mas como você reconhece um barco de longe?",
                "Pela frente. De lado é fácil, tem o nome escrito. Eu gosto de saber antes, aí dá tempo de chamar a mãe. O de vocês eu não chamei, moço. Achei que era um pedaço de barco.",
                "No desenho de vocês eu fiz três cabeças. A lápis. É mais fácil de apagar, se precisar.",
                null, new Topic("Seu pai esperou a gota com você hoje?",
                    "Esperou. Só que a gota caiu e ele continuou olhando pra tábua. Falei “pai” três vezes, eu contei. Na quarta ele respondeu “bom dia”. Alto.",
                    EntryId.BiaOnNuno, when: () => Lost("Nuno Pires") && Hunt(EntryId.NunoNumbers)),
                new Topic("Seu pai esperou a gota com você hoje?",
                    "Não. Tá escrevendo carta de desculpa pro seu Ivo. Já amassou nove! Esconde a décima no sapato e acha que eu não vi. Eu desenhei o sapato.",
                    EntryId.BiaOnNuno, when: () => !Lost("Nuno Pires") && Hunt(EntryId.NunoNumbers)));
            yield return Line("Teresa Faria", "Teresa", "Teresa. Eu empresto livros. Você lê, meu bem? Não precisa responder, a sua cara já teve essa gentileza.",
                "Dá tempo de ler antes de ir embora?",
                "Um capítulo, meu bem, se você não mover os lábios. Eu marco a página e empresto o livro aberto ali à próxima pessoa. Minha filha Clara detesta. Ela é da opinião excêntrica de que história tem começo.",
                "Já escolhi o seu. É sobre um homem que passa trezentas páginas adiando uma viagem. Achei que você se sentiria em casa.");
            yield return Line("Clara Faria", "Clara", "Oi. Eu sou a Clara. Você tá com cheiro de peixe molhado. Fiz sopa. Uma coisa não tem a ver com a outra.",
                "Você cozinha até pra quem tá indo embora?",
                "Faço duas porções. Uma vai pro barco. A outra fica com quem deu tchau, e é essa que volta inteira. Não é o tempero. Eu provei.",
                "Tem gente que só come depois que o barco some de vista. Aí come bem. Repete, até. Eu deixo a panela no fogo baixo.");
            yield return Line("Raul Marçal", "Raul", "Esse barco é seu, rapaz? Meus pêsames. Raul.",
                "Tem conserto pro nosso barco? Pode falar a verdade.",
                "Conserto tem. O que não tem é vergonha na cara de quem pregou isso. Por fora qualquer tábua engana, rapaz. Até a primeira onda. Quero ver o rombo por dentro.",
                "Minha filha, a Nina, vai querer olhar também. Deixa. Ela acha trinca onde eu só vejo risco. É um defeito que ela tem.");
            yield return Line("Nina Marçal", "Nina", "Tá com as duas mãos livres? Ótimo. Aperta aqui. Com força. Nina, prazer.",
                "Como você encontra uma rachadura pequena?",
                "Encho de água por dentro e espero a gota. Segura aqui. Meu pai já vem com a tábua cortada, aí a gota sai do outro lado. Não, não esse lado. O outro! É a melhor parte.",
                "Ô, mão livre! Sabe quem fica quieto do meu lado, esperando a gota? Meu pai. Ele. Quieto. Eu cronometrei. Quase um minuto!");

            // Casas altas
            yield return Line("Joaquim Neves", "Joaquim", "Veio ver o doido, doutor? Pode olhar. Só não pisa na salsa, que a salsa não tem culpa. Joaquim.",
                "Como o senhor sabe quando uma muda pegou?",
                "Eu pergunto pra ela. … Olha aí, o doutor acreditou. Tem que esperar a folha nova. A que veio junto fica verdinha um tempão, mesmo sem raiz. Foi assim que eu perdi um pé de limão.",
                "Aí o Mauro me apareceu com duas mudas de limão. Uma pra cada um tentar. A dele morreu primeiro. Não conta que eu contei, doutor.",
                null, new Topic("O que se faz com quem acorda sem ser quem é?",
                    "Tem um bicho rosa que acalma quem não é mais quem era, doutor. Na mão certa ele sossega. Na errada ele foge, e aí é correr atrás. De quem ele é? Bicho não é de ninguém. Nem doido.",
                    EntryId.LizardCalms, when: () => Today(1) && !Cured(1) && (Knows(EntryId.VillageBelief) || CaughtLizard)),
                new Topic("Se é gente da vila, por que ninguém faz nada?",
                    "Já contei, doutor. Riram. O dia em que acreditarem vai ser pior: vão amarrar o vizinho errado. Ontem o sol baixou e todo mundo se trancou com medo. Quem ficou de fora foi o homem do barco.",
                    when: () => Hunt(EntryId.VillageBelief)),
                new Topic("Quem pode ter acordado diferente hoje?",
                    "A praga pega quem tá na rua quando o galo canta. Da ilhota eu conto lanterna, que cada um balança a sua de um jeito. Eram quatro: Artur, Rosa, Nuno e a Rita. Um entrou em casa sem ser quem era. Os outros três só têm segredo.",
                    EntryId.FourOutside, when: () => Hunt(EntryId.VillageBelief)));
            yield return Line("Elisa Neves", "Elisa", "Senta. Come. Meu nome é Elisa. O seu você me diz depois, meu filho, que de barriga vazia todo mundo mente.",
                "Como sabe quantos vidros guardar pra casa?",
                "Conto quem dorme lá e ponho mais um, que o Joaquim mora na ilhota e gosta do figo com a casca inteira. Prova esse. Eu não perguntei se você quer, meu filho.",
                "O vidro dele fica atrás dos outros. Na frente, eu acabo abrindo pra ver se tá bom. Já abri três. Tavam bons.",
                null, new Topic("O Mauro está calado hoje?",
                    "Fui eu, meu filho. Ele veio com aquele “tudo bem, mãe” e eu mandei engolir o “tudo bem” com pão e me responder direito. Tá mastigando até agora. Senta.",
                    EntryId.ElisaOnMauro, when: () => Today(3) && !Cured(3) && Knows(EntryId.DudaOnMauro)));
            yield return Line("Mauro Neves", "Mauro", "Opa. Mauro. Tá tudo bem, chefe. Por quê? Alguém disse que não tava?",
                "Você dá conta da horta toda sozinho?",
                "Dou, imagina. Minha filha, a Duda, é que pergunta se os cestos descem a encosta sozinhos. Acho uma pergunta ótima. Eu não tô bravo, chefe. É mato, tem que arrancar com força.",
                "Se encontrar a Duda, fala que eu contei dos cestos. Com calma. Eu ensaiei com a abobrinha e não ficou bom.",
                null, new Topic("Ivo disse que termina o seu muro antes de ir.",
                    "Antes de ir… Ele falou assim? Tudo bem. Não. Não tá tudo bem. Pergunta pro Artur por que tanta pressa, chefe. Com educação. Ou sem.",
                    EntryId.MauroMessage, clue: nameof(EntryId.IvoDeparture), when: () => StoryDay <= Campaign.LastDay && !HasEntry("M07_Adiado")));
            yield return Line("Duda Neves", "Duda", "Ah, os famosos trinta e três. Nossa. Achei que vocês eram mais altos. Duda.",
                "O que é que dizem quando chega visita?",
                "“Que horas você vai embora?” É tipo bom-dia, turista. Eu imitava, com voz e tudo. Aí vi meu pai perguntar isso com a mão tremendo e perdeu a graça.",
                "Agora ele esconde a mão no bolso. Uau, que disfarce. Eu finjo que não vejo. Finge também.",
                null, new Topic("Alguém está estranho hoje?",
                    "Nossa, a professora Sara. Recreio antes da hora. Ela mandou a turma pro largo e ficou na porta, branca. “Muito bem, turma.” Muito bem o quê?",
                    EntryId.DudaOnSara, when: () => Today(2) && !Cured(2)),
                new Topic("Notou alguém diferente hoje?",
                    "Meu pai. Uau, que novidade. Só que hoje ele tava na horta sem falar nada. Nem com a abobrinha. Ela deve estar arrasada, turista.",
                    EntryId.DudaOnMauro, when: () => Today(3) && !Cured(3)));
            yield return Line("Amélia Faria", "Amelia", "Mãos limpas? Mostre. Dos dois lados. Amélia Faria. As fotografias e as chaves do salão ficam comigo.",
                "Quem põe os nomes no verso das fotos?",
                "Eu. Pergunto a duas pessoas, em separado. Quando concordam, escrevo a tinta. Quando discordam, a lápis. Quando alguém diz “eu acho”, acompanho até a porta.",
                "O senhor não perguntou, mas deveria: quem tira a foto não aparece nela. É o primeiro nome que eu anoto. É o que some mais depressa.");
            yield return Line("Sara Faria", "Sara", "Muito bem! Nome e idade. … Desculpa. Você é adulto. Só o nome. Eu sou a Sara, a professora.",
                "Como você explica pra uma criança que alguém vai embora?",
                "Vamos por partes. Primeiro eu pergunto o que ela ouviu. O Tomás, meu filho, achava que o navio trazia todo mundo de volta na viagem seguinte. Eu falei “muito bem” e fui contar giz.",
                "Turma, atenção. … Nilo. Desculpa. Meu filho tem nove anos e me perguntou quanto dura “pra sempre”. Eu ensino conta. Essa eu não sei montar.",
                null, new Topic("Luana está diferente?",
                    "Vamos por partes. Ela errou uma conta no quadro e não apagou. A Luana sempre apaga. Aí terminou a minha frase, com a voz do pai. Mandei a turma pro recreio. Não era hora do recreio.",
                    EntryId.SaraOnLuana, when: () => Today(2) && !Cured(2) && (Memory.Known("Luana Batista") || HasEntry("M05_Voz") || HasEntry("M05_Etiqueta"))),
                WhereIsTheBoy());
            yield return CrabBoy(Line("Tomás Faria", "Tomas", "Tio, segura isso! É um caranguejo. Era pra avisar antes? Eu sou o Tomás.",
                "Onde é que você joga bola?",
                "No largo, tio. Uma trave é a minha mochila, a outra é onde a bola passar. Aí é sempre gol. Eu que inventei a regra.",
                "Pensei melhor. Se você ficar no gol, as traves ficam paradas. Mas aí você joga sentado, tio."));
            yield return Line("Helena Batista", "Helena", "Se veio com cara de pena, dá meia-volta. Se veio com pão, fica. Helena.",
                "O que vocês já prepararam pro bebê?",
                "Um casaquinho e meia dúzia de brigas! A Luana quer dobrar a manga pra durar mais. Eu quero que o pai dela veja enquanto ainda tá pequenininho. É pedir muito, Nilo?",
                "Sei soltar bainha, sei pregar manga, sei brigar com três pessoas ao mesmo tempo. Agora me diz, Nilo: como é que eu conto pro bebê quem fez os degraus lá de casa?",
                null, new Topic("Ivo falou com você hoje?",
                    "Falou como quem já foi! Eu xinguei e ele nem fez piada. Deixou um degrau pela metade e não disse o nome do bebê. Ontem ele dizia.",
                    EntryId.HelenaOnIvo, when: () => Today(3) && !Cured(3)),
                // Dia 2: ela cobre a filha, até Nilo contar o que Sara viu.
                new Topic("A Luana está bem hoje?",
                    "Tá ótima! Já brigou comigo por causa da janela! Se a minha filha não brigar comigo até as nove, aí você me pergunta se ela tá bem!",
                    EntryId.HelenaCovers, when: () => Today(2) && !Cured(2) && !Knows(EntryId.HelenaAdmits)),
                new Topic("A Sara ouviu a Luana falar com a voz do pai.",
                    "Tá! Quem brigou pela janela fui eu! Sozinha! Ela disse “já vou”. Virei pra xingar o Ivo, Nilo, e quem tava na porta era ela. Vai, conta pra vila inteira!",
                    EntryId.HelenaAdmits, clue: nameof(EntryId.SaraOnLuana), when: () => Today(2) && !Cured(2) && Knows(EntryId.HelenaCovers)),
                new Topic("O que o Ivo disse do casaquinho?",
                    "Perguntou se cabia a mão dele na manga. A mão dele, Nilo! Aquela pá! Entraram dois dedos. A gente riu tanto que o bebê chutou os dois.",
                    when: () => Cured(3) && HasEntry("C14")));
            yield return Line("Dalva Seixas", "Dalva", "É você! Eu já sabia. Quer dizer, me contaram. Quer dizer, fui eu que espalhei. Dalva!",
                "Como soube da gente tão depressa?",
                "Eu não falei nada, mas vieram me pedir mais três ovos. Três! Perguntei se era visita. Só perguntei, meu anjo! Quando cheguei no largo já era eu que tinha visto o barco.",
                "Se disserem que eu tava no cais, desmente, meu anjo. Eu também tô desmentindo. Já fui em quatro portas. Numa delas eu acabei contando mais um pouco.",
                null, new Topic("Por que todo mundo quer a gente longe antes da noite?",
                    "Não fui eu que te contei, meu anjo. Tem dia que o galo canta e alguém acorda sem ser quem é. Mesma cara, mesmo nome, mas não é. E quando o sol baixa, falta um. São três dias assim, e no terceiro a ilha fecha a conta. Só um bicho rosa traz a pessoa de volta. O Joaquim é que entende disso, lá na ilhota. A Elisa, mulher dele, sabe o caminho. Pronto. Agora fui eu.",
                    EntryId.VillageBelief, when: () => Today(1) && !Cured(1) && Knows(EntryId.RescueCount)),
                new Topic("Alguém amanheceu diferente hoje?",
                    "Eu não falei nada, mas a Rosa passou por mim na fonte e nem bom-dia, meu anjo. A Rosa! Que conversa até com peixe. Não tô dizendo nada. Tô só dizendo.",
                    EntryId.DalvaOnRosa, when: () => Today(1) && !Cured(1) && Knows(EntryId.VillageBelief)));
            yield return Line("Osvaldo Seixas", "Osvaldo", "Shh. … Ouviu? … Nem eu. É isso que me preocupa. Osvaldo.",
                "Como você descobre onde a água parou?",
                "Escutando. Calha seca ainda estala um pouco. A última que estalou é por onde eu… Shh. … Não era nada. É por ela que eu começo.",
                "De madrugada é melhor. Dá pra ouvir um pingo no fundo do balde. Ontem foram dois. Ninguém se preocupou. Só eu.",
                null, new Topic("O Ivo saiu da escadaria hoje?",
                    "Shh. … Esse é o martelo dele. Três batidas e para. Tá assim desde cedo. Se ele tivesse saído, a escada calava. Escada calada eu escuto daqui.",
                    EntryId.OsvaldoHeardIvo, when: () => Today(2) && !Cured(2) && (HasEntry("C11") || HasEntry("M05_Voz"))),
                new Topic("O que você ouviu hoje de manhã?",
                    "Nada. Esse é o problema. Eram três batidas e uma pausa. Hoje foi uma. E ninguém foi ver. … Eu também não fui.",
                    EntryId.OsvaldoOnIvo, when: () => Today(3) && !Cured(3)));

            // Casas do leste
            yield return Line("Bento Nogueira", "Bento", "Freguês novo! Que alegria. Bento Nogueira, da venda. E que horas o senhor vai embora? É só pra eu fechar a conta.",
                "O que o pessoal leva quando embarca?",
                "Pão, linha e, se eu insistir, sabonete. Quase todos compram duas vezes, freguês. Voltam sozinhos e deixam uma coisa paga pra quem fica. Bonito, né? Eu cobro na hora.",
                "Quem deixou pago? Ah, freguês, isso eu não conto nem com desconto. Agora, se o senhor levar um sabonete… também não conto.");
            yield return Line("Joana Nogueira", "Joana", "Entra, querido. Eu sou a Joana. Não repara na bagunça. Reparou, né? Tudo bem.",
                "Dá pra saber quem chegou só pelo pedido?",
                "Pelo jeito de partir o pão, querido. Minha filha, a Rita, tira o miolo e me dá a casca. Desde pequena. Não tô chateada, imagina. Eu gosto de casca. Aprendi a gostar.",
                "Ela já tem dezessete anos e ainda guarda a casca pra mim. Quando a gente briga, larga em cima da mesa e bate a porta. Mas guarda.",
                null, new Topic("A Rita está bem hoje?",
                    "Hoje ela comeu o pão inteiro, querido. Com casca. Eu fiquei com a mão estendida. Ela olhou pra minha mão e disse “obrigada, senhora”. Não tô chateada, imagina. Eu tô com medo.",
                    EntryId.JoanaOnRita, when: () => Lost("Rita Nogueira") && Hunt(EntryId.LuanaOnRita)),
                new Topic("A Rita está bem hoje?",
                    "Bateu a porta e largou a casca na mesa. Tá ótima, querido. Tá é fazendo lista de quem tava na rua na hora do grito, e senta em cima pra ninguém ler. Tem medo de achar o pai de alguém ali.",
                    EntryId.JoanaOnRita, when: () => !Lost("Rita Nogueira") && Hunt(EntryId.LuanaOnRita)));
            yield return Line("Rita Nogueira", "Rita", "Três pessoas, um barco, zero compras. Rita. Eu reparo em tudo.",
                "Você anota tudo? Tudo mesmo?",
                "Só o preço. O resto fica na cabeça, que é de graça. Tem gente que baixa a voz e esquece que eu tô ali, a dois palmos, com o lápis na mão.",
                "Quer um truque, zero compras? Para de escrever no meio da frase deles. Na mesma hora começam a escolher as palavras.",
                null, new Topic("Notou alguém estranho hoje?",
                    "O seu Nuno passou e me chamou de L1. L1, zero compras. Como se eu fosse a casa. Anotado. Não o preço, a frase.",
                    EntryId.NunoNumbers, when: () => Today(1) && !Cured(1) && Knows(EntryId.VillageBelief))
                    { Plain = "O Nuno me chamou de L1. É o número da casa. Pode levar o que quiser." });
            yield return Line("Inês Costa", "Ines", "Com licença. Põe a língua pra fora. Ótimo. Inês, enfermeira. Agora responde, olheira: vocês três tão bem?",
                "Eu tô. O que eu preciso observar nos outros dois?",
                "Pergunta a um de cada vez, a sós. Na frente dos amigos todo mundo responde “eu tô”, igualzinho a você agora. E olha a mão antes de olhar a cara.",
                "Se alguém quiser conversar em particular, eu vou até lá. Se não quiser, eu vou também.");
            yield return Line("Marina Costa", "Marina", "Marina. Luz. Se tá claro, fui eu. Se tá escuro, foi o vento.",
                "Qual você acende primeiro?",
                "O da ponta. É o último que o pessoal vê quando vai embora. Se eu começar pelo largo, o barco sai no escuro. E ninguém volta pra reclamar.",
                "A Inês me reconhece de longe. Diz que os outros pegam o caminho mais curto. Eu também pego. Não conta pra ela, campeão.",
                null, new Topic("Você viu a Rita hoje?",
                    "Fui apagar o lampião da venda às cinco. Ela já tava no balcão, no escuro, atendendo ninguém. Eu não pisquei, campeão. Ela também não.",
                    EntryId.MarinaOnRita, when: () => Lost("Rita Nogueira") && Hunt(EntryId.LuanaOnRita)),
                new Topic("Você viu a Rita hoje?",
                    "Vi. Me cobrou o pavio de março. Com juros. Tá ótima, campeão.",
                    EntryId.MarinaOnRita, when: () => !Lost("Rita Nogueira") && Hunt(EntryId.LuanaOnRita)));
            yield return Line("Vítor Gomes", "Vitor", "Vítor. Vi você remar. Achei que era pedido de socorro.",
                "Como o senhor sabe que é hora de voltar?",
                "Meu filho, o André. Mudou a mão no remo duas vezes, o vento virou. … Que vento, marinheiro? Não tem vento.",
                "Ele sabe. Olha pro céu assim mesmo. Bom filho. Mau ator.");
            yield return Line("André Gomes", "Andre", "André. Meu pai, o Vítor, viu vocês chegando e disse “hm”. Quer dizer bem-vindos e não encostem no barco.",
                "Quem decide a hora de voltar?",
                "Meu pai diz que é o vento. É um vento muito atencioso, amigo. Só vira quando começa a arder a palma da minha mão.",
                "Eu podia trocar de mão mais cedo. Mas aí a gente voltava mais cedo. Não comenta com ele, amigo. Ele ia dizer “hm”.");
            yield return Line("Cecília Moura", "Cecilia", "Cecília Moura. Eu conduzo as reuniões da vila. O visitante tem dois minutos. Já usou um olhando para mim.",
                "Desculpa, mas e se alguém ficar calado na reunião?",
                "Questão de ordem: silêncio não é voto. Eu já confundi os dois, numa noite em que a sala inteira queria ir para casa. Hoje pergunto em particular, depois. Fica registrado.",
                "Há quem só encontre as palavras depois da ata pronta. É uma falta de consideração com a ata. E comigo, que não perguntei antes.");
        }
    }
}
