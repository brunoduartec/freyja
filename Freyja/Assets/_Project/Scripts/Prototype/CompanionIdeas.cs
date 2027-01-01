using System;
using System.Collections.Generic;
using Line = Freyja.Prototype.CompanionHints.Line;

namespace Freyja.Prototype
{
    /// <summary>
    /// O que Lara e Breno deduzem do caderno, além do próximo passo (spec 244): dois registros que vale comparar, quem
    /// ainda tem o que contar e quanto sol resta. Valem igual para culpados e inocentes: nenhuma ideia diz quem está
    /// possuído nem o que a comparação conclui.
    /// </summary>
    internal static class CompanionIdeas
    {
        /// <summary>Hora em que Breno começa a contar o sol.</summary>
        internal const float SunFrom = 15f;
        private const float Sunset = 18f;

        internal static Line Compare(string first, string second) =>
            CompanionHints.Says(CompanionHints.Lara, $"Marquei “{first}” e “{second}” pra você, gênio.");

        internal static Line Unheard(string name, string place) =>
            CompanionHints.Says(CompanionHints.Breno, $"Falta ouvir {name.Split(' ')[0]}, Nilão. Deve estar {Where(place)}.");

        /// <summary>Breno levou Nilo até a pessoa.</summary>
        internal static Line Led(string name) => CompanionHints.Says(CompanionHints.Breno, $"Pronto, Nilão. {name.Split(' ')[0]} é contigo. Eu fico quietinho.");

        internal static Line? Sun(float hour)
        {
            if (hour < SunFrom || hour >= Sunset) return null;
            int left = (int)Math.Ceiling(Sunset - hour);
            return CompanionHints.Says(CompanionHints.Breno, left == 1 ? "Menos de uma hora de sol, Nilão. Escolhe uma porta só."
                : $"Menos de {(left == 2 ? "duas" : "três")} horas de sol. O que não der hoje, não dá mais.");
        }

        /// <summary>“na venda”, “no Armazém do cais”.</summary>
        internal static string Where(string place)
        {
            if (string.IsNullOrEmpty(place)) return "por aí";
            string first = place.Split(' ')[0];
            bool named = first is "Armazém" or "Galpão";
            string said = named ? place : char.ToLowerInvariant(place[0]) + place.Substring(1);
            return (first switch
            {
                "Degraus" => "nos ",
                "Casa" or "Venda" or "Horta" or "Igreja" or "Padaria" or "Praia" or "Entrada" or "Ilhota" or "Cisterna" or "Ruína" or "Oficina" => "na ",
                _ => "no "
            }) + said;
        }

        /// <summary>Pares do caderno que têm o que comparar e que o jogador ainda não pôs lado a lado, do mais novo ao mais antigo.</summary>
        /// <param name="records">Registros na ordem em que entraram no caderno.</param>
        /// <param name="from">Primeiro registro de hoje: um par só de ontem já não ajuda.</param>
        internal static List<(string Old, string New)> Links(IReadOnlyList<string> records, int from, ICollection<string> compared)
        {
            var found = new List<(string, string)>();
            for (int late = records.Count - 1; late >= Math.Max(from, 1); late--)
                for (int early = late - 1; early >= 0; early--)
                    if (Confrontations.Linked(records[early], records[late]) && !compared.Contains(PairKey(records[early], records[late])))
                        found.Add((records[early], records[late]));
            return found;
        }

        internal static string PairKey(string a, string b) => string.CompareOrdinal(a, b) <= 0 ? a + "|" + b : b + "|" + a;
    }
}
