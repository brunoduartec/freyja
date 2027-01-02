using System;
using System.Collections.Generic;

namespace Freyja.Prototype
{
    /// <summary>
    /// O mistério da ilha na aba Ilha do caderno: grandes perguntas respondidas em lacunas, com palavras que só os
    /// registros ensinam. Não guarda nada e nunca é exigido para curar nem para o final.
    /// </summary>
    internal static class IslandQuestions
    {
        internal enum Kind { Who, Count, Thing }

        internal readonly struct Word
        {
            public readonly string Id, Text;
            public readonly Kind Kind;

            public Word(string id, Kind kind, string text)
            {
                Id = id;
                Kind = kind;
                Text = text;
            }
        }

        internal sealed class Part
        {
            public string Id;
            /// <summary>Frase com {0}, {1} no lugar das lacunas.</summary>
            public string Sentence;
            public string[] Answers;
            /// <summary>Palavra que precisa ter sido aprendida para a frase aparecer; nula, aparece com a pergunta.</summary>
            public string When;
        }

        internal sealed class Question
        {
            public string Id, Title, Truth;
            /// <summary>Registros ligados à pergunta. O primeiro que entra no caderno a levanta.</summary>
            public string[] Records;
            public Part[] Parts;
        }

        internal static readonly Word[] Words =
        {
            new("galo", Kind.Who, "o galo"), new("mulher", Kind.Who, "uma mulher do barco"),
            new("pe", Kind.Who, "quem pisa no cais"), new("bordo", Kind.Who, "quem fica a bordo"),
            new("maura", Kind.Who, "Maura"), new("seixas", Kind.Who, "um Seixas"),
            new("ninguem", Kind.Who, "ninguém"), new("vila", Kind.Who, "a vila inteira"),
            new("n30", Kind.Count, "trinta"), new("n31", Kind.Count, "trinta e um"),
            new("n32", Kind.Count, "trinta e dois"), new("n33", Kind.Count, "trinta e três"),
            new("agua", Kind.Thing, "a água"), new("levada", Kind.Thing, "a levada de baixo"),
            new("lagarto", Kind.Thing, "o lagarto rosa"), new("mesa", Kind.Thing, "à mesma mesa")
        };

        /// <summary>Que palavras cada registro ensina: só o que o texto dele já diz.</summary>
        internal static readonly IReadOnlyDictionary<string, string[]> Teaches = new Dictionary<string, string[]>
        {
            ["RescueCount"] = new[] { "pe", "n32", "n33" },
            ["Aboard"] = new[] { "bordo" },
            ["LandingRule"] = new[] { "pe", "bordo" },
            ["VillageBelief"] = new[] { "galo", "lagarto" },
            ["Regras"] = new[] { "galo", "lagarto" },
            ["C09"] = new[] { "galo" },
            ["M04_Data"] = new[] { "galo", "mulher" },
            ["M04_Registro"] = new[] { "mulher", "n30", "n31", "bordo" },
            ["M04_Maura"] = new[] { "maura", "mulher" },
            ["M04_Lagarto"] = new[] { "maura", "agua", "lagarto" },
            ["M03_Verso"] = new[] { "maura" },
            ["MauraPresente"] = new[] { "maura" },
            ["LizardCalms"] = new[] { "lagarto" },
            ["LizardInHand"] = new[] { "lagarto" },
            ["M03_Papel"] = new[] { "seixas" },
            ["M06_Ordem"] = new[] { "levada", "maura", "ninguem" },
            ["M06_Canal"] = new[] { "agua", "levada" },
            ["M06_Furos"] = new[] { "ninguem" },
            ["M06_Dalva"] = new[] { "seixas", "ninguem" },
            ["passeio_1"] = new[] { "mulher", "lagarto" },
            ["passeio_2"] = new[] { "agua" },
            ["passeio_3"] = new[] { "mesa" },
            ["C16"] = new[] { "vila", "mesa" },
            ["C17"] = new[] { "vila", "mesa" }
        };

        internal static readonly Question[] All =
        {
            new()
            {
                Id = "celina", Title = "O que houve com Celina?",
                Truth = "no dia de Celina havia gente demais em terra, e o galo só cantou",
                Records = new[] { "Celina", "M04_Data", "M04_Registro", "C09" },
                Parts = new[]
                {
                    new Part { Id = "celina-conta", Sentence = "Naquela manhã havia {0} em terra, porque {1} pisou no cais antes do sol.", Answers = new[] { "n31", "mulher" } },
                    new Part { Id = "celina-galo", Sentence = "Quem entra na conta é {0}. Já {1} não conta ninguém: ele só canta.", Answers = new[] { "pe", "galo" } }
                }
            },
            new()
            {
                Id = "maura", Title = "Quem foi Maura?",
                Truth = "Maura cuidava da água e da gente",
                Records = new[] { "passeio_1", "M03_Verso", "M04_Maura", "M04_Lagarto", "MauraPresente" },
                Parts = new[]
                {
                    new Part { Id = "maura-cuidado", Sentence = "Quem cuidava da água e da gente era {0}. No ombro dela dormia {1}.", Answers = new[] { "maura", "lagarto" } },
                    new Part { Id = "maura-socorro", Sentence = "Quando {0} pediu socorro, quem foi acudir foi Maura.", Answers = new[] { "mulher" }, When = "mulher" }
                }
            },
            new()
            {
                Id = "agua", Title = "O que fizeram com a água?",
                Truth = "fecharam a água, e quem mandou não assinou",
                Records = new[] { "passeio_2", "M03_Papel", "M06_Boca", "M06_Canal", "M06_Ordem", "M06_Furos", "M06_Joaquim", "M06_Dalva" },
                Parts = new[]
                {
                    new Part { Id = "agua-ordem", Sentence = "Uma ordem mandou fechar {0} e riscou o nome de {1}.", Answers = new[] { "levada", "maura" }, When = "levada" },
                    new Part { Id = "agua-assinatura", Sentence = "Quem assinou o recibo foi {0}. A ordem, quem assinou foi {1}.", Answers = new[] { "seixas", "ninguem" }, When = "seixas" }
                }
            },
            new()
            {
                Id = "fim", Title = "Como isso acaba?",
                Truth = "isso acaba com a vila inteira à mesma mesa",
                Records = new[] { "Regras", "VillageBelief", "LizardCalms", "passeio_3", "C16", "C17" },
                Parts = new[]
                {
                    new Part { Id = "fim-mesa", Sentence = "Acaba quando {0} se sentar {1}, cada um com o que quis trazer.", Answers = new[] { "vila", "mesa" }, When = "mesa" }
                }
            }
        };

        /// <summary>Palavras que os registros do caderno já ensinaram, na ordem de <see cref="Words"/>.</summary>
        internal static List<Word> Learned(IEnumerable<string> records)
        {
            var known = new HashSet<string>();
            foreach (string record in records)
                if (Teaches.TryGetValue(record, out string[] words)) known.UnionWith(words);
            var learned = new List<Word>();
            foreach (Word word in Words)
                if (known.Contains(word.Id)) learned.Add(word);
            return learned;
        }

        internal static Word Find(string id) => Array.Find(Words, word => word.Id == id);

        /// <summary>A próxima palavra para a lacuna: as aprendidas do mesmo tipo e, depois da última, vazia de novo.</summary>
        internal static string Next(string current, Kind kind, IReadOnlyList<Word> learned)
        {
            var options = new List<string>();
            foreach (Word word in learned)
                if (word.Kind == kind) options.Add(word.Id);
            int next = options.IndexOf(current) + 1;
            return next < options.Count ? options[next] : string.Empty;
        }

        /// <summary>Todas as lacunas preenchidas, certas ou não.</summary>
        internal static bool Full(Part part, string[] given) =>
            given != null && given.Length == part.Answers.Length && Array.TrueForAll(given, word => !string.IsNullOrEmpty(word));

        internal static bool Solved(Part part, string[] given)
        {
            if (!Full(part, given)) return false;
            for (int i = 0; i < given.Length; i++)
                if (given[i] != part.Answers[i]) return false;
            return true;
        }

        internal static bool Solved(Question question, IReadOnlyDictionary<string, string[]> filled) =>
            Array.TrueForAll(question.Parts, part => filled.TryGetValue(part.Id, out string[] given) && Solved(part, given));

        /// <summary>A linha da última página; nula sem pergunta resolvida.</summary>
        internal static string Understood(IReadOnlyDictionary<string, string[]> filled)
        {
            var truths = new List<string>();
            foreach (Question question in All)
                if (Solved(question, filled)) truths.Add(question.Truth);
            return truths.Count == 0 ? null : "Da ilha, entendi que " + string.Join("; que ", truths) + ".";
        }
    }
}
