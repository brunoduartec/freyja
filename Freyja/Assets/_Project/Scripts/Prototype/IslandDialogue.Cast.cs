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
            Resident Line(string sceneName, string portrait, string greeting, string question, string answer,
                string name = null, params Topic[] extra) =>
                new Resident(cast.Find(sceneName), name ?? sceneName, "Retrato" + portrait, greeting,
                    extra.Prepend(new Topic(question, answer)).ToArray());

            // A lembrança do bote continua fresca até a primeira conversa sobre a partida.
            bool JustLanded() => Knows(EntryId.RescueCount) && !Knows(EntryId.NextBoat) && Today(1);
            bool AwayFromPier() => !JustLanded();
            yield return new Resident(cast.Find("Amiga de coral"), "Lara", "RetratoLara",
                "Nilo! Já viu a cara que fazem quando a gente diz que vai ficar?",
                new Topic("Você também viu a mão dele?",
                    "Vi. Eu achei que ele ia ajudar. Mas ele queria impedir o Breno de subir.", when: JustLanded),
                new Topic("O que você está achando da ilha?",
                    "Linda. Mas três pessoas já me perguntaram que horas a gente vai embora. E uma me deu pão para a viagem.", when: AwayFromPier))
            {
                Mood = () => JustLanded() ? "Ele deixou a gente puxar o bote sozinho. E só esticou o braço quando o Breno ia subir." : null
            };
            yield return new Resident(cast.Find("Amigo de verde"), "Breno", "RetratoBreno",
                "Se alguém perguntar, o remo já estava assim.",
                new Topic("Machucou a mão?",
                    "Só queimou na corda. O cara de vermelho ali viu tudo. Quero ouvir o que ele tem a dizer.", when: JustLanded),
                new Topic("Quer ir embora?", "Depois do almoço. Ou depois de descobrir quem faz o almoço.", when: AwayFromPier))
            {
                Mood = () => JustLanded() ? "Ainda tô sentindo o bote balançar. Valeu por não soltar, Nilo." : null
            };

            // Casas baixas
            yield return Line("Artur Marçal", "Artur", "Esse bote não volta ao mar assim. Conserte logo, enquanto há luz.",
                "Que horas são?",
                "Hora de anotar no caderno. Vocês chegaram... e ainda não saíram.");
            yield return Line("Rosa Marçal", "Rosa", "Comeu? Não minta, eu vejo pela cara.",
                "Precisa de ajuda com as redes?",
                "Sabe dar nó? Não? Então ajuda não atrapalhando.",
                null, new Topic("Quem é Celina?",
                    "Minha irmã. Fazia rede melhor do que eu. Essa ficou com a última carreira por terminar, e eu não tive coragem de acabar.",
                    EntryId.Celina, scene: "M01_RedeDeCelina"),
                new Topic("Artur riscou nomes no caderno?",
                    "Ele sempre confere o caderno antes do café. Hoje não conferiu. Só riscou nomes. Gente que está aqui.",
                    EntryId.RosaCrossedNames, clue: "E11"),
                new Topic("Onde está Caio?", "Quando o pai fica assim, ele some pra horta do Mauro.",
                    EntryId.RosaGarden, when: () => Today(1) && !Cured(1) && cinematics.HasPlayed("M02_FolhaRasgada")),
                new Topic("Como está Artur?", "Ele pediu desculpas ao Caio. Agora quem puxa a rede é o menino, e o pai segura a ponta.",
                    EntryId.RosaAfterCure, when: () => Cured(1)));
            yield return Line("Caio Marçal", "Caio", "Precisa de alguma coisa no cais? Eu resolvo!",
                "Sabe amarrar um barco?",
                "De olhos fechados. Só não conte ao meu pai do barco que fugiu na terça.",
                null, new Topic("Seu nome está riscado nesta folha.",
                    "Foi meu pai. Me mandou voltar pro barco. Nem me chamou pelo nome.",
                    EntryId.CaioSentAway, clue: "E11"),
                new Topic("O que você está fazendo aqui?",
                    "Dando comida pro lagarto. O rosa. Meu pai diz que é bobagem. Antes ele vinha comigo.",
                    EntryId.CaioLizard, when: () => !CarryingLizard && cinematics != null && cinematics.Events != null &&
                        cinematics.Events.IsThere("Caio Marçal")),
                new Topic("Você não vai levar comida pra ele?", "Agora ele está com você. Cuida dele.",
                    when: () => CarryingLizard),
                // Para quem só achou o rastro, com Caio já longe da horta.
                new Topic("Que bicho deixou pegadas na horta?",
                    "O lagarto. O rosa. Eu levo comida pra ele. Meu pai diz que é bobagem. Antes ele vinha comigo.",
                    EntryId.CaioLizard, clue: "E15", when: () => !CarryingLizard && !Knows(EntryId.CaioLizard) && (cinematics == null ||
                        cinematics.Events == null || !cinematics.Events.IsThere("Caio Marçal"))));
            yield return Line("Lídia Pires", "Lidia", "Se veio fazer pedido, a fila começa atrás de quem chegou antes.",
                "Não tem fila nenhuma.",
                "Então você é o primeiro. Aproveite, isso não acontece desde março.");
            yield return Line("Bia Pires", "Bia", "Fica parado. Estou desenhando.",
                "Está me desenhando?",
                "Não, o barco de vocês. Você só ficou na frente.");
            yield return Line("Teresa Faria", "Teresa", "Visitante que lê é visita. Visitante que não lê é móvel.",
                "Tem algum livro para emprestar?",
                "Um sobre marés. Ninguém termina. Devolva antes de ir, o que espero que seja logo.");
            yield return Line("Clara Faria", "Clara", "Oi. Pode falar, só não mexa na panela.",
                "O que você está cozinhando?",
                "Caldo de peixe. Ontem foi ensopado de peixe. Amanhã eu faço surpresa. De peixe.");
            yield return Line("Raul Marçal", "Raul", "Se quebrou, me mostre. Se não quebrou, não mexa.",
                "Que barulho é esse no motor?",
                "Barulho de motor.");
            yield return Line("Nina Marçal", "Nina", "Viu uma chave de boca por aí? Meu pai jura que não pegou.",
                "Posso ajudar?",
                "Pode. Fique aí e concorde quando eu disser que a ideia foi minha.");

            // Casas altas
            yield return Line("Joaquim Neves", "Joaquim", "Senta. Conversa apressada dá que nem muda mal plantada.",
                "Há quanto tempo mora aí?",
                "Umas tantas colheitas. Parei de contar numa época de abóbora.");
            yield return Line("Elisa Neves", "Elisa", "Antes de perguntar, come um figo em conserva.",
                "Eu não estou com fome.",
                "Ninguém está, até provar. Leve o pote de volta, o vidro não nasce em pé.");
            yield return Line("Mauro Neves", "Mauro", "Se for sobre os legumes, ainda dá para todo mundo.",
                "Quer ajuda na horta?",
                "Obrigado, eu me viro. Bom... se pegar aquele cesto. E aquele. E o outro.",
                null, new Topic("Ivo disse que termina o seu muro antes de ir.",
                    "Antes de ir... Ele falou assim? Pergunte a Artur por que tanta pressa.",
                    EntryId.MauroMessage, clue: nameof(EntryId.IvoDeparture)));
            yield return Line("Duda Neves", "Duda", "Deixa eu adivinhar: avisaram para você ir embora.",
                "Como você sabe?",
                "É o bom-dia daqui. O boa-tarde é igual, só que mais nervoso.");
            yield return Line("Amélia Faria", "Amelia", "Cuidado com essa mão. Foto antiga não gosta de dedo.",
                "Posso ver o arquivo?",
                "Quem indicou você? \"Ninguém\" não é uma fonte.");
            yield return Line("Sara Faria", "Sara", "Comece do começo, por favor. Ajuda a entender.",
                "Só vim dizer oi.",
                "Ótimo. Início, meio e fim. Poucos alunos conseguem.",
                null, new Topic("Luana está diferente?",
                    "Ela errou uma conta no quadro e não apagou. Luana sempre apaga. E terminou a minha frase com a voz do pai.",
                    EntryId.SaraOnLuana, when: () => Today(2) && !Cured(2)),
                WhereIsTheBoy());
            yield return CrabBoy(Line("Tomás Faria", "Tomas", "Você é o goleiro!",
                "Desde quando?",
                "Desde agora. E já tomou dois gols."));
            yield return Line("Helena Batista", "Helena", "Entre na luz um pouco. Essa sua manga está pedindo ponto.",
                "Você conserta roupa de visitante?",
                "Conserto. Visitante rasgado embarca do mesmo jeito, mas fica feio para a vila.",
                null, new Topic("Ivo falou com você hoje?",
                    "Falou como quem já foi. Deixou um degrau pela metade e não disse o nome do bebê. Ontem ele dizia.",
                    EntryId.HelenaOnIvo, when: () => Today(3) && !Cured(3)));
            yield return Line("Dalva Seixas", "Dalva", "Ah, o da jaqueta azul! Já me falaram de você. Fui eu mesma que falei.",
                "Os ovos são frescos?",
                "Perguntei à galinha e ela confirmou.");
            yield return Line("Osvaldo Seixas", "Osvaldo", "Shh. Ouviu essa calha?",
                "Não ouvi nada.",
                "Pois é. Ontem ela pingava.");

            // Casas do leste
            yield return Line("Bento Nogueira", "Bento", "Bom dia, freguês! Freguês de passagem, mas freguês.",
                "O que você vende?",
                "Anzol, pão, linha e conversa. Só a conversa eu não anoto na conta.");
            yield return Line("Joana Nogueira", "Joana", "Chegou na hora da fornada. Segure aqui um instante.",
                "O pão é para quem?",
                "Para quem chega agitado. Você pode pegar dois.");
            yield return Line("Rita Nogueira", "Rita", "Posso anotar seu pedido, ou só a sua cara de perdido.",
                "Você ouve muita coisa no balcão?",
                "Ouço. E lembro. Cuidado com o que pede.");
            yield return Line("Inês Costa", "Ines", "Posso fazer uma pergunta pessoal? Você passou protetor?",
                "Não passei.",
                "Então sombra, água, e volte se arder. Prometo não dizer que avisei.");
            yield return Line("Marina Costa", "Marina", "Se a lâmpada do cais piscar, não fui eu.",
                "Quem foi, então?",
                "A maresia. Ela nunca assina o serviço.");
            yield return Line("Vítor Gomes", "Vitor", "Vento de sudeste.",
                "Isso é bom ou ruim?",
                "Para quem vai embora, bom.");
            yield return Line("André Gomes", "Andre", "Meu pai falou do vento? Ele quis dizer bom dia.",
                "Como vai a pesca?",
                "O peixe veio. Agora falta limpar. Sempre falta limpar.");
            yield return Line("Cecília Moura", "Cecilia", "Bem-vindo. Temos uma reunião sobre visitantes. É curta se vocês forem cedo.",
                "Posso participar da reunião?",
                "Pode ouvir. Falar, só na sua vez, e a sua vez é depois do embarque.");
        }
    }
}
