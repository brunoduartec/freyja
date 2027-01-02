using System;
using System.Collections.Generic;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// O que salvar ou perder alguém muda na festa (spec 259). Quem voltou a si chama a própria casa e mais uma; quem
    /// perdeu alguém só se senta depois de o lugar do morto estar guardado.
    /// </summary>
    internal static class FeastTies
    {
        /// <summary>O que a família guardou de quem morreu, para pôr no lugar dele.</summary>
        internal const string Parcel = "Embrulho_Mesa";
        internal const string Ask = "Vai ter mesa no largo hoje. Me ajuda a chamar?";

        internal readonly struct Caller
        {
            /// <summary>A casa vizinha que atende a esta pessoa, e a que só atende a quem foi com ela atrás da lembrança.</summary>
            internal readonly string Ally, Further, Answer;

            internal Caller(string ally, string further, string answer)
            {
                Ally = ally;
                Further = further;
                Answer = answer;
            }
        }

        internal static readonly IReadOnlyDictionary<string, Caller> Callers = new Dictionary<string, Caller>
        {
            ["Artur Marçal"] = new("Gomes", "Pires", "Ajudo. Os meus eu chamo. E o Vítor me deve uma conversa, lá no barco. … Que horas? Não. Deixa. Eu vou agora."),
            ["Rosa Marçal"] = new("Costa", "Pires", "Ajudo, criatura. Os meus eu arrasto pela orelha. E a Inês vem atrás, que eu sei o que ela gosta de comer. Agora vai lavar essa mão."),
            ["Nuno Pires"] = new("Gomes", "Marçal", "Tecnicamente, convite é aviso, seu Nilo. E aviso é comigo. Falo com os meus e com o Vítor. Dessa vez eu espero a resposta."),
            ["Rita Nogueira"] = new("Costa", "Pires", "Anotado. Da minha casa cuido eu. Da Inês também, que ela me deve duas canecas. O convite é de graça. Não acostuma, zero compras."),
            ["Luana Batista"] = new("Faria", "Moura", "Eu chamo. Em casa eu pergunto e espero a pessoa acabar de responder. E a Sara eu convido com as minhas palavras. Essas eu tenho de volta."),
            ["Ivo Batista"] = new("Neves", "Seixas", "Chamar gente pra comer? Menino, eu nasci pra isso! Lá em casa é fácil. E a Elisa vem, que eu prometi olhar o muro dela.")
        };

        internal static IEnumerable<string> HousesOf(string caller, bool walked)
        {
            yield return Campaign.HouseOf(caller);
            yield return Callers[caller].Ally;
            if (walked) yield return Callers[caller].Further;
        }

        internal sealed class Seat
        {
            internal string Mourner, Question, Answer, Thing, Model;
            /// <summary>O que responde o resto da casa enquanto o lugar não está guardado.</summary>
            internal Dictionary<string, string> Kin;
        }

        /// <summary>Um por quem pode morrer nos dois primeiros dias. Quem morre no terceiro não dá tempo de guardar lugar.</summary>
        internal static readonly IReadOnlyDictionary<string, Seat> Seats = new Dictionary<string, Seat>
        {
            ["Raul Marçal"] = new()
            {
                Mourner = "Nina Marçal", Question = "Vamos guardar o lugar do seu pai na mesa?", Thing = "Caneca de Raul", Model = "Caneca_Colada",
                Answer = "Vamos. Leva a caneca dele. Banco do largo, perto da lista. Asa pra dentro, que ele era canhoto. Canhoto! Ninguém nunca lembrava.",
                Kin = new()
                {
                    ["Rosa Marçal"] = "Sem o lugar do Raul guardado, ninguém dessa casa senta. Fala com a Nina, criatura. Ela sabe o que ele ia querer ali.",
                    ["Caio Marçal"] = "Ir, eu vou. Mas e o lugar do tio? A Nina tá com uma coisa dele na mão desde cedo, cara. Fala com ela primeiro.",
                    ["Artur Marçal"] = "Primeiro o lugar do meu irmão. A Nina decide o que fica nele. Eu não mando nisso. … Não mando mais."
                }
            },
            ["Lídia Pires"] = new()
            {
                Mourner = "Bia Pires", Question = "Vamos guardar o lugar da sua mãe na mesa?", Thing = "Papel de Lídia", Model = "Papel_Dobrado",
                Answer = "Vamos, moço. Leva esse papel. Tem o nome dela. Fiz a tinta, que lápis apaga. É pra pôr no banco do largo, perto da lista.",
                Kin = new() { ["Nuno Pires"] = "Falta um lugar, seu Nilo. O da Lídia. Fala com a Bia antes, por favor. Ela já escolheu o papel." }
            },
            ["Marina Costa"] = new()
            {
                Mourner = "Inês Costa", Question = "Vamos guardar o lugar da Marina na mesa?", Thing = "Vela de Marina", Model = "Vela_Mesa",
                Answer = "Vamos. Leva essa vela, olheira. A Marina não sentava em mesa escura. Põe no banco do largo, perto da lista. Não acende. Ainda não.",
                Kin = new()
            },
            ["Teresa Faria"] = new()
            {
                Mourner = "Clara Faria", Question = "Vamos guardar o lugar da sua mãe na mesa?", Thing = "Livro de Teresa", Model = "Caderno_Aberto",
                Answer = "Vamos. Minha mãe não sentava sem um livro. Leva esse e deixa no banco do largo, perto da lista. Não precisa escolher a página.",
                Kin = new()
                {
                    ["Amélia Faria"] = "Há um lugar a guardar antes de qualquer convite. O de minha irmã. Fale com a Clara, por gentileza.",
                    ["Sara Faria"] = "Vamos por partes. Primeiro, o lugar da tia Teresa. A Clara sabe o que pôr nele. Eu tentei perguntar. Tenta você.",
                    ["Tomás Faria"] = "E a tia Teresa vai sentar onde, tio? Eu sei que ela não vem. Mas onde? Pergunta pra tia Clara."
                }
            },
            ["Clara Faria"] = new()
            {
                Mourner = "Teresa Faria", Question = "Vamos guardar o lugar da sua filha na mesa?", Thing = "Pano de Clara", Model = "Toalha_Remendada",
                Answer = "Vamos, meu bem. Este pano era o dela, de servir os outros. Deixe no banco do largo, perto da lista. Hoje ninguém serve com ele.",
                Kin = new()
                {
                    ["Amélia Faria"] = "Minha irmã não sai de casa sem saber onde fica o lugar da Clara. Pergunte a ela primeiro. Com calma.",
                    ["Sara Faria"] = "Antes da mesa, o lugar da Clara. A tia Teresa guardou uma coisa dela e não mostra a ninguém. Talvez mostre a você.",
                    ["Tomás Faria"] = "A tia Teresa tá com um pano da tia Clara e não larga, tio. Fala com ela. Eu não consegui."
                }
            },
            ["Joana Nogueira"] = new()
            {
                Mourner = "Bento Nogueira", Question = "Vamos guardar o lugar da Joana na mesa?", Thing = "Receita de Joana", Model = "Papel_Dobrado",
                Answer = "Vamos, freguês. Leva a receita do pão, com a letra dela. Deixa no banco do largo, perto da lista. Essa eu não vendo.",
                Kin = new() { ["Rita Nogueira"] = "Mesa com um a menos e ninguém anotou? Fala com o Bento. Ele tá com um papel da mãe no bolso e acha que eu não vi." }
            }
        };

        /// <summary>A parte da festa na última página; nulo, nada a contar.</summary>
        /// <param name="calls">Quem chamou e as casas que vieram por essa pessoa.</param>
        /// <param name="kept">Mortos com lugar guardado.</param>
        /// <param name="empty">Mortos sem lugar.</param>
        internal static string Account(IEnumerable<(string Caller, IReadOnlyList<string> Houses)> calls, IReadOnlyList<string> kept, IReadOnlyList<string> empty)
        {
            var lines = new List<string>();
            foreach (var (caller, houses) in calls)
                if (houses.Count > 0)
                    lines.Add(First(caller) + (houses.Count == 1 ? " chamou a casa " : " chamou as casas ") + Join(houses) + ".");
            if (kept.Count > 0) lines.Add((kept.Count == 1 ? "O lugar de " : "Os lugares de ") + Join(Names(kept)) + (kept.Count == 1 ? " ficou guardado." : " ficaram guardados."));
            if (empty.Count > 0) lines.Add((empty.Count == 1 ? "O lugar de " : "Os lugares de ") + Join(Names(empty)) + (empty.Count == 1 ? " ficou vazio." : " ficaram vazios."));
            return lines.Count == 0 ? null : string.Join("\n", lines);
        }

        private static string First(string name) => name.Split(' ')[0];

        private static List<string> Names(IReadOnlyList<string> people)
        {
            var names = new List<string>();
            foreach (string one in people) names.Add(First(one));
            return names;
        }

        internal static string Join(IReadOnlyList<string> names)
        {
            string text = names[0];
            for (int i = 1; i < names.Count; i++) text += (i == names.Count - 1 ? " e " : ", ") + names[i];
            return text;
        }

        /// <summary>O dia em que esta pessoa voltou a si; 0, nunca.</summary>
        internal static int CuredOn(string person, Func<int, bool> cured)
        {
            for (int day = 1; day <= Campaign.LastDay; day++)
                if (Campaign.Possessed(day) == person && cured(day)) return day;
            return 0;
        }
    }
}
