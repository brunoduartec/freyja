using System.Collections.Generic;

namespace Freyja.Prototype
{
    public sealed partial class IslandDialogue
    {
        private int StoryDay => cinematics != null && cinematics.Campaign != null ? cinematics.Campaign.Day : 1;

        // Só a última troca pode ficar pendente. Uma nova pergunta ou um novo dia encerra a anterior.
        private readonly Dictionary<string, (int Day, string Text)> unfinished = new();

        private void RememberReply(string name, string text)
        {
            if (text == null) unfinished.Remove(name);
            else unfinished[name] = (StoryDay, text);
        }

        private string OpenExchange(Resident person)
        {
            string name = person.Name;
            bool first = Memory.Introduce(name);
            bool pending = unfinished.Remove(name, out var reply) && reply.Day == StoryDay;
            string loss = Mourning(name);
            string missed = loss ?? Memory.Unheard(name, Remembrance(name, LostYesterday));
            string subject = missed ?? person.Mood?.Invoke() ?? CurrentSubject(name);
            if (pending && !StillPossessed(name) && CanChat(name) && !(name == "Tomás Faria" && CrabsCalled)) subject = reply.Text;
            string line = Memory.Once(name, subject);
            Hear(name, line, missed == null && Altered(name) && subject == CurrentSubject(name));
            // "a Nina" é a de quem o caderno fala; o luto dos outros não conta como visita.
            if (loss != null && VisitAfter(LostYesterday)?.Mourner.Substring(2) == name.Split(' ')[0]) CloseLead(LossLead);
            if (!first) return line ?? string.Empty;
            string greeting = missed != null || Subdued(name) ? name.Split(' ')[0] + "." : person.Greeting;
            return line == null ? greeting : greeting + " " + line;
        }

        // No luto a graça para, e quem está possuído perde o jeito (spec 250). No primeiro dia Artur já chega contando; os outros suspeitos perdem o jeito como todo mundo (spec 252).
        private bool Subdued(string name) => (StoryDay > 1 || name != "Artur Marçal") && name == Campaign.Possessed(StoryDay) && !Cured(StoryDay);

        /// <summary>Quem o lagarto trouxe de volta no primeiro dia.</summary>
        private bool Freed(string name) => Cured(1) && Campaign.Possessed(1) == name;

        private bool CanChat(string name)
        {
            if (Mourning(name) != null || (StoryDay > 1 && StillPossessed(name))) return false;
            if (name == "Helena Batista" && (Cured(3) || StoryDay > Campaign.LastDay)) return false;
            if (name == "Ivo Batista" && (Cured(3) || StoryDay > Campaign.LastDay)) return false;
            // Na manhã do epílogo ele esqueceu a contagem: não cabe explicar como conta.
            if (name == "Artur Marçal" && StoryDay > Campaign.LastDay) return false;
            return true;
        }

        private string CurrentSubject(string name)
        {
            if (StoryDay > Campaign.LastDay)
                return name switch
                {
                    "Vítor Gomes" => "Vai remar comigo? Olho na proa do meu barco. E boca fechada, marinheiro, que entra mosca.",
                    "André Gomes" => "Meu pai quer ver o outro lado da pedra. Olhou pra mim, disse “hm” e apontou pro cais. É pra eu esperar aqui. Nunca tinha me pedido isso, amigo.",
                    "Ivo Batista" => "A Helena perguntou o que eu quero pra janta. Falei “degrau”. Ela riu, menino! Fazia tempo que a gente não fazia plano pra de noite.",
                    "Luana Batista" => "Hoje o pai falou “já volto”. Com essas palavras. Esperei ele terminar a frase. Era só isso mesmo.",
                    "Lara" => "Escuta o cais. Dá pra ouvir os remos daqui. Fiquei calada um minuto inteiro, gênio. Pode aplaudir.",
                    "Breno" => "Dessa vez a corda fica bem presa. Dei sete nós. Três. Mas três dos bons.",
                    _ => null
                };

            // Possuídos do primeiro dia: educados demais, altos demais ou generosos demais (spec 252).
            if (StoryDay == 1 && Subdued(name))
                switch (name)
                {
                    case "Rosa Marçal": return "Pode se sentar onde preferir. Obrigada pela visita.";
                    case "Nuno Pires": return "Bom dia! Embarque é comigo! Quem quiser ir, vai!";
                    case "Rita Nogueira": return "Pode levar. Paga quando quiser.";
                }

            switch (name)
            {
                case "Rita Nogueira" when Freed(name) && StoryDay <= 2: return "Se eu te dei troco a mais, devolve, zero compras. Eu escrevia o mesmo número e não conseguia parar. … Devolve assim mesmo.";
                case "Lídia Pires" when Freed("Nuno Pires") && StoryDay == 1: return "Primeiro, ele leu o meu nome na lista e era eu. Segundo, eu já tinha escondido a chave da cozinha. Terceiro… obrigada. Não tem terceiro.";
                case "Joana Nogueira" when Freed("Rita Nogueira") && StoryDay == 1: return "Ela me deu a casca, querido. Bateu a porta e me deu a casca. Eu guardei. Não vou comer nunca.";
                case "Nuno Pires" when Freed(name) && StoryDay == 1: return "Tecnicamente, seu Nilo, eu não estava. Alguém assinava por mim. Aí o senhor me pôs aquele lagarto na mão, e eu li o nome da Lídia. E era ela.";
                case "Nuno Pires":
                    if (HasEntry("M07_Adiado")) return "Deixei a data em branco no livro, seu Nilo. Em branco! Eu! E ainda dormi oito horas.";
                    if (HasEntry("M03_Visto") || HasEntry("E05")) return "A hora em que eu entrego o aviso, eu anoto. A hora em que a pessoa abre o papel… não tem coluna, seu Nilo. Eu procurei.";
                    if (Knows(EntryId.NextBoat)) return "O lugar do Ivo tá reservado. Toda vez que eu abro o livro, confiro se ainda tá lá. Tecnicamente, eu torço pra não estar.";
                    if (Knows(EntryId.Aboard)) return "A tripulação fica a bordo. Disso eu falo até em voz alta. Agora, se é sobre a volta do barco, chega mais perto, seu Nilo.";
                    if (NoticeRead) return "Se é sobre o aviso do Ivo, fala baixo, seu Nilo. Mais baixo. … Agora quem não ouviu fui eu.";
                    return Today(1) ? "Seu amigo tá bem? A corda pode ter queimado a mão dele. Eu anotei. Com interrogação." : null;
                case "Luana Batista":
                    if (Today(2) && !Cured(2)) return "Fica um pouco, menino. Eu… Por que é que eu te chamei assim?";
                    if (HasEntry("M07_Adiado")) return "Hoje ninguém me pede pra levar a mala do meu pai pro cais. Se pedirem, eu pergunto: que mala?";
                    if (Cured(2)) return "Falei meu nome baixinho, só pra ver quem respondia. Fui eu.";
                    if (Knows(EntryId.ColdLunch)) return "Obrigada por me contar. A mãe ia achar que a culpa era do arroz. Eu também culpei o arroz. Gritei com ele por causa de arroz.";
                    if (Lunch != null && Lunch.Carrying) return "O pano fica com ele. Assim ele tem que voltar pra devolver. Viu? Eu também sei dar prazo.";
                    if (Knows(EntryId.BoatDelay)) return "Bastava um dia. O tempo de o pai conhecer o bebê. Quem é que precisa de ata pra isso?";
                    if (Knows(EntryId.Helena)) return "Se encontrar o pai, escuta o que ele quer. Ninguém nessa ilha deixa ele terminar uma frase. Nem eu.";
                    return "Veio perguntar do meu pai? Então eu pergunto primeiro. Quem disse que ele quer ir? Com que palavras?";
                case "Ivo Batista":
                    if (HasEntry("M07_Adiado")) return "Pedi pra ficar, menino. O Nuno teve que me dizer duas vezes que o barco ia sem mim. Na primeira eu fiz uma piada.";
                    if (Cured(3)) return "A Helena acabou a manga do casaquinho. Mostrei pra pedra maior da escadaria. Ela não disse nada, mas dava pra ver que gostou.";
                    if (Today(3)) return "Eu conheço cada pedra daqui. Agora, a porta de casa…";
                    if (HasEntry("M06_Ivo")) return "Ensaiei o pedido com a escada. Foi bem. O difícil é falar “eu quero” pra alguém que responde.";
                    if (Knows(EntryId.MauroMessage) && !IsDeadResident("Mauro Neves")) return "Eu devia ter ido falar do muro com o Mauro em pessoa. Mandei você, menino, que tem perna mais nova.";
                    if (Knows(EntryId.IvoDeparture) && !IsDeadResident("Mauro Neves")) return "Se passar pela horta, não esquece o recado do muro. O Mauro vai falar que tá tudo bem. Não acredita muito.";
                    if (Has("Cunha")) return "Essa é a minha cunha? Reconheci pela ponta gasta. A gente envelheceu junto, menino.";
                    return null;
                case "Artur Marçal":
                    if (HasEntry("M07_Adiado")) return "A conta, amanhã. Hoje o Ivo janta em casa. Que horas? A hora que ele quiser. … Não me olha assim, visitante.";
                    if (Freed(name)) return "Fui chamar o Caio e a voz falhou. Ele esperou eu dizer o nome inteiro. Eu disse. Demorou. Mas disse.";
                    return Today(1) ? "Os três ainda em terra. Que horas vocês saem? “Mais tarde” não é hora." : "O Caio ficou com a chave do galpão. Larguei o caderno um pouco. Um pouco, visitante. Não espalha.";
                case "Caio Marçal":
                    if (Freed("Rosa Marçal") && StoryDay <= 2) return "A mãe me chamou de inútil e encheu o meu prato, cara. Quer dizer, é ela. Voltou.";
                    if (Freed("Artur Marçal")) return "Meu pai segurou a rede pra mim. E olhou o meu nó, cara. Olhou bem! E não corrigiu nada!";
                    if (CarryingLizard) return "Não aperta a mão, cara. Deixa ele escolher onde fica. Uma vez ele escolheu a minha cabeça.";
                    if (Knows(EntryId.CaioSentAway) && Campaign.Possessed(1) != "Artur Marçal") return "Ele me ensinou a amarrar o barco e agora quer me ver longe do cais. É medo, cara. Quer dizer, ele nunca ia falar essa palavra.";
                    if (Knows(EntryId.CaioSentAway)) return "Ele que me ensinou a amarrar o barco. Como é que ia esquecer que eu moro aqui? Eu esqueço chave, cara. Filho é maior.";
                    if (HasEntry("E11") && Today(1)) return "Você pegou aquela folha? Nem ligo. Quer dizer… posso ver?";
                    return null;
                case "Rosa Marçal":
                    if (HasEntry("M08_Rosa")) return "Guardei a gravação. Quando eu quiser ouvir, eu mesma ponho pra tocar. Se alguém vier me mostrar o botão, leva peixe na cara.";
                    if (Freed(name) && StoryDay <= 2) return "Que cara é essa? Eu tô bem. Tô com as duas mãos no mesmo serviço. Segura essa ponta, criatura.";
                    if (Freed("Artur Marçal")) return "Olha aqueles dois dividindo um serviço. Fazia tempo. Não fica olhando muito, criatura, que eles param.";
                    if (Knows(EntryId.RosaGarden) && Today(1)) return "Dá um tempo pro Caio. E se ele falar do pai, fecha a boca e deixa ele acabar. Você tem cara de quem interrompe.";
                    if (Knows(EntryId.Celina)) return "Eu ainda separo a linha que minha irmã gostava de usar. É uma porcaria de linha. Arrebenta à toa. Eu separo.";
                    return null;
                case "Helena Batista" when Cured(3): return "Ele pediu pra ver o casaquinho outra vez. Outra! Larguei no colo dele e fui brigar com a panela.";
                case "Sara Faria" when Cured(2): return "Hoje a Luana errou uma conta e apagou. A sala inteira olhou. Eu ia falar “muito bem”. Contei até três e fiquei quieta.";
                case "Mauro Neves" when Knows(EntryId.MauroMessage): return "O muro pode esperar, tudo bem. Da próxima vez eu mesmo falo com o Ivo. Já treinei. A abobrinha achou que eu fui firme.";
                case "Joaquim Neves" when HasEntry("C16"): return "Guardou o nosso assunto? Hein? Não ouvi. … Muito bem. É assim que se guarda. Senta mais um pouco, doutor.";
                case "Rita Nogueira" when HasEntry("M06_Correcao"): return "Se alguém vier repetir o que eu disse, manda falar comigo. Dessa vez eu conto até o fim. E no mesmo volume.";
                case "Amélia Faria" when Has("Foto"): return "O senhor achou o lugar de alguma das fotos? As pessoas eu reconheço. Já a paisagem não teve a cortesia de ficar parada.";
                case "Breno" when CarryingLizard: return "Ele grudou em você, Nilão. Se precisar das duas mãos, eu levo o resto. O resto. Ele não. Ele tá me olhando.";
                case "Lara" when CarryingLizard: return "Antes de entregar, gênio: o que a gente viu e o que só contaram pra gente. São duas listas. Não mistura.";
                case "Breno": return StoryDay == 1 ? "Quando eu fechar o olho hoje, ainda vou sentir a corda correndo. E fome. Também vou sentir fome." : "Se a gente precisar voltar correndo pro barco, eu vou contigo, Nilão. Na frente, inclusive.";
                case "Lara": return StoryDay == 1 ? "O Artur perguntou se o barco flutuava. O barco! Do Breno, nada. Parabéns pra ele." : "Eu queria ouvir o que eles dizem quando a gente sai de perto. Vai andando, gênio. Eu finjo que amarro o sapato.";
                default: return null;
            }
        }

        private string Mourning(string name) => name switch
        {
            "Artur Marçal" when IsDeadResident("Raul Marçal") => "Meu irmão e eu passamos a vida nesse cais. Agora eu passo pela oficina olhando pro outro lado. … Hoje não me pergunta hora nenhuma.",
            "Nina Marçal" when IsDeadResident("Raul Marçal") => "Achei a chave de boca do pai no meu bolso. Eu ia lá devolver. Segura aqui. … Não. Deixa. Eu seguro.",
            "Caio Marçal" when IsDeadResident("Raul Marçal") => "Minha prima tá na oficina sem o tio Raul. Eu ia falar “deixa comigo”. Deixa comigo o quê? Nem sei por onde começo.",
            "Rosa Marçal" when IsDeadResident("Raul Marçal") => "Levei comida pra Nina. Ela tirou dois pratos e ficou com um na mão. Eu não falei nada. Lavei o prato limpo.",
            "Bia Pires" when IsDeadResident("Lídia Pires") => "A mãe guardava meus desenhos no meio dos pedidos. Não tira de lá, moço. Tão na ordem dela.",
            "Nuno Pires" when IsDeadResident("Lídia Pires") => "Passei a manhã conferindo a última lista da Lídia. Já tava certa da primeira vez. Sempre tava. Conferi de novo.",
            "Inês Costa" when IsDeadResident("Marina Costa") => "A Marina sempre esquecia a janela acesa. Ontem cheguei em casa e tava apagada. … Com licença. Tenho gente pra atender.",
            "Teresa Faria" when IsDeadResident("Clara Faria") => "Ontem separei um livro para a minha filha. Li duas páginas em voz alta. Ela sempre reclamava do começo. … Não diga nada, por favor.",
            "Clara Faria" when IsDeadResident("Teresa Faria") => "Tenho um livro da mãe lá em casa. Ela deixou um papel marcando a página que queria me ler. Eu falei que tava ocupada. Não tava.",
            "Amélia Faria" when IsDeadResident("Teresa Faria") => "Tenho a data de todas as fotos da minha irmã. Na última ela está rindo. Não sei de quê. Eu não anotei.",
            "Bento Nogueira" when IsDeadResident("Joana Nogueira") => "Um freguês me perguntou a hora da fornada. Fiquei de boca aberta, com o troco na mão. … Hoje não tem nada à venda.",
            "Rita Nogueira" when IsDeadResident("Joana Nogueira") => "Nove pessoas me perguntaram como o pai tá. Nove. Minha mãe perguntava como eu tava.",
            "Duda Neves" when IsDeadResident("Mauro Neves") => "Disseram que eu puxei o pai. Eu sempre revirava os olhos. Hoje pedi pra repetirem. É isso. Não tô imitando ninguém.",
            "Elisa Neves" when IsDeadResident("Mauro Neves") => "O Mauro levava os vidros mais pesados. Hoje deixei todos no chão. Não pega, meu… Não pega. Deixa aí.",
            "Joaquim Neves" when IsDeadResident("Mauro Neves") => "Meu filho plantava fundo demais. Eu ia atrás, levantando muda por muda e resmungando. … Hoje eu não tenho brincadeira nenhuma.",
            "Dalva Seixas" when IsDeadResident("Osvaldo Seixas") => "Eu falava pelos dois. Agora eu paro e ninguém me corrige.",
            "Osvaldo Seixas" when IsDeadResident("Dalva Seixas") => "O largo tá quieto. Dá pra ouvir a água daqui. Eu pedia silêncio pra ela. A vida toda, pedindo silêncio.",
            _ => null
        };
    }
}
