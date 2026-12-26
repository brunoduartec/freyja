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
            string subject = loss ?? Memory.Unheard(name, Remembrance(name, LostYesterday)) ?? person.Mood?.Invoke() ?? CurrentSubject(name);
            if (pending && loss == null && CanChat(name) && !(name == "Tomás Faria" && CrabsCalled)) subject = reply.Text;
            string line = Memory.Once(name, subject);
            // "a Nina" é a de quem o caderno fala; o luto dos outros não conta como visita.
            if (loss != null && VisitAfter(LostYesterday)?.Mourner.Substring(2) == name.Split(' ')[0]) CloseLead(LossLead);
            if (!first) return line ?? string.Empty;
            return line == null ? person.Greeting : person.Greeting + " " + line;
        }

        private bool CanChat(string name)
        {
            if (Mourning(name) != null || name == Campaign.Possessed(StoryDay) && !Cured(StoryDay)) return false;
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
                    "Vítor Gomes" => "Se for remar comigo, fica de olho na proa do meu barco.",
                    "André Gomes" => "Meu pai quer ver o outro lado da pedra. Nunca me pediu pra esperar no cais.",
                    "Ivo Batista" => "A Helena perguntou o que eu quero pra janta. Fazia tempo que a gente não fazia plano pra de noite.",
                    "Luana Batista" => "Hoje eu ouvi o pai dizer “já volto”. Esperei ele terminar. Era só isso.",
                    "Lara" => "Escuta o cais. Dá pra ouvir os remos daqui.",
                    "Breno" => "Dessa vez vou deixar a corda bem presa.",
                    _ => null
                };

            switch (name)
            {
                case "Nuno Pires":
                    if (HasEntry("M07_Adiado")) return "Deixei a data em branco no livro. Nunca me deu tanto alívio deixar uma linha por preencher.";
                    if (HasEntry("M03_Visto") || HasEntry("E05")) return "Anoto a hora em que entrego o aviso. A hora em que a pessoa abre o papel, eu nunca sei.";
                    if (Knows(EntryId.NextBoat)) return "O lugar do Ivo tá reservado. Toda vez que eu abro o livro, confiro se ainda tá lá.";
                    if (Knows(EntryId.Aboard)) return "A tripulação fica a bordo. Agora, se a dúvida é sobre a volta do barco, pode perguntar.";
                    if (NoticeRead) return "Se for falar do aviso do Ivo, fala baixo, por favor.";
                    return Today(1) ? "Seu amigo tá bem? A corda pode ter queimado a mão dele." : null;
                case "Luana Batista":
                    if (Today(2) && !Cured(2)) return "Fica um pouco, menino. Eu… Por que é que eu te chamei assim?";
                    if (HasEntry("M07_Adiado")) return "Hoje ninguém vai me pedir pra levar a mala do meu pai pro cais.";
                    if (Cured(2)) return "Falei baixinho o meu nome, só pra ouvir. Era a minha voz.";
                    if (Knows(EntryId.ColdLunch)) return "Obrigada por me contar. Eu não queria que a mãe achasse que a culpa era da comida.";
                    if (Lunch != null && Lunch.Carrying) return "Pode deixar o pano com ele. Assim ele tem que voltar pra devolver.";
                    if (Knows(EntryId.BoatDelay)) return "Bastava um dia. O tempo de o pai conhecer o bebê.";
                    if (Knows(EntryId.Helena)) return "Se encontrar o pai, escuta o que ele quer. Ninguém deixa ele terminar a frase.";
                    return "Se veio perguntar do meu pai, eu também tenho uma pergunta. Quem foi que disse que ele quer ir?";
                case "Ivo Batista":
                    if (HasEntry("M07_Adiado")) return "Pedi pra ficar. Tive de ouvir o Nuno dizer duas vezes que o barco ia sem mim.";
                    if (Cured(3)) return "A Helena acabou a manga do casaquinho. Eu fiquei com ele nas mãos, tentando imaginar o tamanho do braço.";
                    if (Today(3)) return "Eu conheço cada pedra daqui. Agora, a porta de casa…";
                    if (HasEntry("M06_Ivo")) return "Eu ensaiei o pedido. A parte mais difícil é dizer “eu quero”.";
                    if (Knows(EntryId.MauroMessage) && !IsDeadResident("Mauro Neves")) return "Eu devia ter ido falar do muro com o Mauro pessoalmente.";
                    if (Knows(EntryId.IvoDeparture) && !IsDeadResident("Mauro Neves")) return "Se passar pela horta, não esquece o recado do muro.";
                    if (Has("Cunha")) return "Essa é a minha cunha? Reconheci pela ponta gasta.";
                    return null;
                case "Artur Marçal":
                    if (HasEntry("M07_Adiado")) return "Amanhã a gente confere a conta. Hoje o Ivo janta em casa.";
                    if (Cured(1)) return "Fui chamar o Caio e a voz falhou. Ele esperou eu dizer o nome dele inteiro.";
                    return Today(1) ? "Os três ainda em terra. Que horas vocês saem?" : "O Caio ficou com a chave do galpão. Eu precisei largar o caderno um pouco.";
                case "Caio Marçal":
                    if (Cured(1)) return "Meu pai segurou a rede pra mim. Nem corrigiu o meu nó.";
                    if (CarryingLizard) return "Não aperta a mão. Deixa ele escolher onde fica.";
                    if (Knows(EntryId.CaioSentAway)) return "Ele me ensinou a amarrar o barco. Como é que ia esquecer que eu moro aqui?";
                    if (HasEntry("E11") && Today(1)) return "Você pegou aquela folha? Posso ver?";
                    return null;
                case "Rosa Marçal":
                    if (HasEntry("M08_Rosa")) return "Guardei a gravação. Quando eu quiser ouvir, eu mesma ponho pra tocar.";
                    if (Cured(1)) return "Fazia tempo que eu não via aqueles dois dividindo um serviço.";
                    if (Knows(EntryId.RosaGarden) && Today(1)) return "Dá um tempo pro Caio. Se ele falar do pai, deixa ele acabar.";
                    if (Knows(EntryId.Celina)) return "Eu ainda separo a linha que minha irmã gostava de usar.";
                    return null;
                case "Helena Batista" when Cured(3): return "Ele pediu pra ver o casaquinho outra vez. Dessa vez eu deixei no colo dele.";
                case "Sara Faria" when Cured(2): return "Hoje eu queria que a Luana pudesse errar uma conta sem a sala inteira olhar pra ela.";
                case "Mauro Neves" when Knows(EntryId.MauroMessage): return "O muro pode esperar. Da próxima vez eu mesmo vou falar com o Ivo.";
                case "Joaquim Neves" when HasEntry("C16"): return "Guardou o nosso assunto? Então pode sentar mais um pouco.";
                case "Rita Nogueira" when HasEntry("M06_Correcao"): return "Se alguém vier repetir o que eu disse, mando falar comigo. Dessa vez eu conto até o fim.";
                case "Amélia Faria" when Has("Foto"): return "Conseguiu achar o lugar de alguma das fotos? Eu lembro das pessoas. A paisagem mudou tanto…";
                case "Breno" when CarryingLizard: return "Ele se agarrou em você. Se precisar das duas mãos, eu levo o resto.";
                case "Lara" when CarryingLizard: return "Antes de entregar, vamos lembrar o que a gente viu e o que só ouviu contar.";
                case "Breno": return StoryDay == 1 ? "Quando eu fechar o olho hoje, ainda vou sentir a corda correndo." : "Se a gente precisar voltar correndo pro bote, eu vou contigo.";
                case "Lara": return StoryDay == 1 ? "O Artur perguntou se o bote flutuava. Nem perguntou se o Breno tava bem." : "Eu queria ouvir o que eles dizem quando a gente sai de perto.";
                default: return null;
            }
        }

        private string Mourning(string name) => name switch
        {
            "Artur Marçal" when IsDeadResident("Raul Marçal") => "Meu irmão e eu passamos a vida nesse cais. Agora eu evito olhar pro lado da oficina.",
            "Nina Marçal" when IsDeadResident("Raul Marçal") => "Achei a chave de boca do pai no meu bolso. Eu ia lá devolver.",
            "Caio Marçal" when IsDeadResident("Raul Marçal") => "Minha prima tá na oficina sem o tio Raul. Eu queria ajudar. Nem sei por onde começo.",
            "Rosa Marçal" when IsDeadResident("Raul Marçal") => "Levei comida pra Nina. Ela tirou dois pratos e ficou com um na mão.",
            "Bia Pires" when IsDeadResident("Lídia Pires") => "A mãe guardava meus desenhos no meio dos pedidos. Não quero tirar de lá.",
            "Nuno Pires" when IsDeadResident("Lídia Pires") => "Passei a manhã conferindo a última lista da Lídia. Já tava certa da primeira vez.",
            "Inês Costa" when IsDeadResident("Marina Costa") => "Eu sei cuidar dos outros. Hoje eu queria chegar em casa e ouvir a Marina reclamar da luz.",
            "Teresa Faria" when IsDeadResident("Clara Faria") => "Ontem separei um livro pra minha filha. Li duas páginas. Ainda espero o comentário dela.",
            "Clara Faria" when IsDeadResident("Teresa Faria") => "Tenho um livro da mãe lá em casa. Ela deixou um papel marcando a página que queria me ler.",
            "Amélia Faria" when IsDeadResident("Teresa Faria") => "Tenho a data de todas as fotos da minha irmã. Queria lembrar quem fez ela rir naquela última.",
            "Bento Nogueira" when IsDeadResident("Joana Nogueira") => "Um freguês me perguntou a hora da fornada. Fiquei com a boca aberta, que nem um bobo.",
            "Rita Nogueira" when IsDeadResident("Joana Nogueira") => "Todo mundo me pergunta como o pai tá. Minha mãe perguntava como eu tava.",
            "Duda Neves" when IsDeadResident("Mauro Neves") => "Disseram que eu puxei o pai. Antes eu revirava os olhos. Hoje pedi pra repetirem.",
            "Elisa Neves" when IsDeadResident("Mauro Neves") => "O Mauro levava os vidros mais pesados. Hoje deixei todos no chão.",
            "Joaquim Neves" when IsDeadResident("Mauro Neves") => "Meu filho plantava fundo demais. Agora eu daria tudo pra ir atrás dele, levantando muda por muda.",
            "Dalva Seixas" when IsDeadResident("Osvaldo Seixas") => "Eu falava pelos dois. Agora, quando eu paro, ninguém me corrige.",
            "Osvaldo Seixas" when IsDeadResident("Dalva Seixas") => "O largo tá quieto. Dá pra ouvir a água daqui. Antes eu ouvia minha irmã.",
            _ => null
        };
    }
}
