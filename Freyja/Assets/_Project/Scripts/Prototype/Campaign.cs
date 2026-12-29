using System;
using System.Collections.Generic;

namespace Freyja.Prototype
{
    /// <summary>
    /// Regras dos três dias escritos (spec 237): quem está possuído, quem pode morrer e os marcos que as cenas consultam.
    /// </summary>
    public static class Campaign
    {
        public const int LastDay = 3;

        private static readonly string[] possessed = { "Artur Marçal", "Luana Batista", "Ivo Batista" };
        private static readonly string[][] victims =
        {
            new[] { "Raul Marçal", "Lídia Pires", "Marina Costa" },
            new[] { "Teresa Faria", "Clara Faria", "Joana Nogueira" },
            new[] { "Dalva Seixas", "Mauro Neves", "Osvaldo Seixas" }
        };

        /// <summary>De vinte e oito a trinta e três, como a vila conta em voz alta.</summary>
        public static string InWords(int people) =>
            people >= 30 ? "trinta" + (people == 30 ? "" : " e " + Units[people - 30]) : "vinte e " + Units[people - 20];

        private static readonly string[] Units = { "", "um", "dois", "três", "quatro", "cinco", "seis", "sete", "oito", "nove" };

        /// <summary>Marco do dia em curso; some quando o dia acaba.</summary>
        public static string Today(int day) => "hoje_" + day;

        /// <summary>Marco da cura do possuído daquele dia; fica até o fim da partida.</summary>
        public static string Cure(int day) => "cura_" + day;

        public static string Possessed(int day) => day >= 1 && day <= LastDay ? possessed[day - 1] : null;

        /// <summary>A entrega certa só vale para o possuído do dia, enquanto há sol e antes da cura.</summary>
        public static bool Cures(int day, string resident, bool alreadyCured) => !alreadyCured && resident == Possessed(day);

        /// <summary>Quanto a entrega errada adianta o relógio (spec 245): 1h15.</summary>
        public const float WrongDeliveryHours = 1.25f;

        /// <summary>Hora depois de uma entrega errada; nunca passa do pôr do sol.</summary>
        public static float AfterWrongDelivery(float hour, float sunset) => Math.Min(hour + WrongDeliveryHours, sunset);

        // De quem fala cada registro, quando o texto não diz o nome (spec 245). O resto vale pelo primeiro nome no texto.
        private static readonly Dictionary<string, string> about = new()
        {
            ["E11"] = "Artur Marçal", ["RosaCrossedNames"] = "Artur Marçal", ["CaioSentAway"] = "Artur Marçal",
            ["CaioAdmits"] = "Artur Marçal", ["SunsetWarning"] = "Artur Marçal", ["RescueCount"] = "Artur Marçal",
            ["NunoNumbers"] = "Nuno Pires", ["DalvaOnRosa"] = "Rosa Marçal",
            ["M05_Voz"] = "Luana Batista", ["C13"] = "Ivo Batista",
        };

        /// <summary>
        /// A entrega é sustentada quando o jogador aponta duas peças sobre a pessoa, de origens distintas e que não
        /// sejam dela mesma (spec 245, regra do protótipo web). Sem isso, a cura certa vale como palpite.
        /// </summary>
        /// <param name="pieces">Origem, registro e texto de cada peça apontada.</param>
        public static bool Sustained(string resident, IEnumerable<(string Source, string Id, string Text)> pieces)
        {
            if (string.IsNullOrWhiteSpace(resident) || pieces == null) return false;
            string first = resident.Split(' ')[0];
            var origins = new HashSet<string>();
            foreach (var (source, id, text) in pieces)
            {
                if (string.IsNullOrWhiteSpace(source) || source == resident) continue;
                bool onThem = id != null && about.TryGetValue(id, out string subject)
                    ? subject == resident
                    : (text ?? "").IndexOf(first, StringComparison.OrdinalIgnoreCase) >= 0;
                if (onThem) origins.Add(source);
            }
            return origins.Count >= 2;
        }

        /// <returns>Uma das três vítimas do possuído que ainda vive, ou nulo se nenhuma resta.</returns>
        /// <param name="met">Quem Nilo já conheceu. Havendo algum entre os três, o sorteio fica entre eles.</param>
        public static string DrawVictim(int day, ICollection<string> dead, Random random, Predicate<string> met = null)
        {
            if (day < 1 || day > LastDay) return null;
            string[] alive = Array.FindAll(victims[day - 1], name => !dead.Contains(name));
            string[] familiar = met == null ? alive : Array.FindAll(alive, met);
            if (familiar.Length > 0) alive = familiar;
            return alive.Length == 0 ? null : alive[random.Next(alive.Length)];
        }
    }
}
