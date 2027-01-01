namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// Falas do preço do chute (spec 254, etapa 2): a recusa de quem voltou a si, a do resto da casa e a conversa que
    /// conserta. As de quem voltou a si foram lidas e aprovadas pelo Bruno em 01/01/2027.
    /// </summary>
    internal static class Grudges
    {
        internal const string Confession = "Eu não sabia. Foi palpite.";
        private const string Artur = "Artur Marçal", Rosa = "Rosa Marçal", Nuno = "Nuno Pires", Rita = "Rita Nogueira", Luana = "Luana Batista", Ivo = "Ivo Batista";

        /// <summary>Quem pode voltar a si na campanha. Nenhum deles morre nela.</summary>
        internal static readonly string[] Healed = { Artur, Rosa, Nuno, Rita, Luana, Ivo };

        /// <summary>O que a pessoa responde ao convite quando <paramref name="cured"/>, da mesma casa, voltou a si no chute; nulo, outra casa.</summary>
        internal static string Refusal(string person, string cured) => (person, cured) switch
        {
            (Artur, Artur) => "Você pôs o bicho na minha mão sem saber por quê. E se fosse a mão errada, visitante? Mesa, não.",
            (Rosa, Rosa) => "Todo mundo me pergunta como você soube, criatura. Eu também queria saber. Enquanto não souber, não sento.",
            (Nuno, Nuno) => "Procurei no caderno o motivo, seu Nilo. A linha tá em branco. Tecnicamente, eu fui sorteado.",
            (Rita, Rita) => "Anotado: “não sabia, tentou em mim”. Na minha lista isso não é ajuda. É chute. Zero canecas.",
            (Luana, Luana) => "Você sabia que era eu? Sabia mesmo? Ou só deu certo? … Então não me chama pra mesa.",
            (Ivo, Ivo) => "Eu disse que ia, né? Aí a Helena me perguntou como você sabia. Fui inventar uma piada e não achei nenhuma.",
            // O resto da casa manda falar com a pessoa.
            (Rosa, Artur) => "Fala com o Artur primeiro, criatura. Ele passa a noite pensando em como você soube. E eu passo junto.",
            (Artur, Rosa) => "A Rosa quer saber como você soube. Eu também quero. Fala com ela antes, visitante. Que horas? Agora.",
            ("Caio Marçal", Rosa) => "Ih, cara. Fala com a minha mãe antes. Ela tá remoendo como é que você sabia.",
            ("Caio Marçal", Artur) => "Ih, cara. Fala com o meu pai antes. Ele tá remoendo como é que você sabia.",
            ("Raul Marçal", Artur) => "Primeiro se acerta com o Artur, rapaz. Conserto sem explicação é serviço porco.",
            ("Raul Marçal", Rosa) => "Primeiro se acerta com a Rosa, rapaz. Conserto sem explicação é serviço porco.",
            ("Nina Marçal", Artur) => "Para, para. Falta uma peça: como você sabia? Conta pro tio Artur. Aí a gente monta o resto.",
            ("Nina Marçal", Rosa) => "Para, para. Falta uma peça: como você sabia? Conta pra tia Rosa. Aí a gente monta o resto.",
            ("Lídia Pires", Nuno) => "Primeiro, fala com o Nuno. Segundo, fala a verdade. A conta dele não fecha, e a minha também não.",
            ("Bia Pires", Nuno) => "Eu ia desenhar o seu lugar, moço, mas o pai pediu pra esperar. Fala com ele? Eu deixei a lápis.",
            ("Bento Nogueira", Rita) => "Freguês, a Rita fechou a sua conta. Vai lá falar com ela. Dói em mim também, que eu ia te vender um sabonete.",
            ("Joana Nogueira", Rita) => "Imagina, querido, comigo tá tudo bem. Mas vai falar com a Rita. Ela quer saber como você sabia. O pão espera.",
            ("Helena Batista", Luana) => "Você pôs aquele bicho na mão da minha filha sem saber? Vai falar com a Luana! Depois a gente fala de caldo!",
            ("Helena Batista", Ivo) => "O meu marido ri de tudo, e disso ele não riu! Vai falar com o Ivo, Nilo. Depois a gente fala de caldo!",
            (Luana, Ivo) => "Como você sabia do meu pai? Não sabia? Então por que tá falando comigo? Fala com ele.",
            (Ivo, Luana) => "A Luana quer saber como você sabia, menino. Ela perguntou três vezes. Fala com ela antes. Eu seguro a panela.",
            _ => null
        };

        internal static string Forgiveness(string cured) => cured switch
        {
            Artur => "… Obrigado por falar. Eu lembro do lápis na mão. Lembro de não conseguir parar. Senta. Agora escuta o resto.",
            Rosa => "Eu desconfiava. Lembro da agulha entrando no dedo e de não doer. Isso me assusta até hoje. Fica aí, que eu conto do começo.",
            Nuno => "Agradeço a correção, seu Nilo. Lembro dos números. Eram todos gente e eu não sabia. Puxa uma cadeira. É comprido.",
            Rita => "Pelo menos você diz. Lembro de escrever trinta, trinta, trinta. E de achar que tava certo. Anota aí. Tudo.",
            Luana => "Eu sabia que você não sabia! … Eu lembro da minha voz saindo e de não ser eu falando. Quer ouvir? Então senta.",
            Ivo => "Palpite? Então me deve uma. Lembro da mala. Eu fechei e não sabia pra onde ia. Essa parte não tem graça. Escuta.",
            _ => null
        };
    }
}
