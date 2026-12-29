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

        // Sinais de autoria: o que cada registro mostra e sobre quem (spec 245). Citar o nome não basta para valer como sinal.
        // A origem vem escrita quando o caderno guarda outra: a voz ouvida duas vezes é uma só, e a mala não é fala de Ivo.
        private static readonly Dictionary<string, (string Resident, string Origin)> signs = new()
        {
            ["E11"] = ("Artur Marçal", null), ["RosaCrossedNames"] = ("Artur Marçal", null),
            ["CaioSentAway"] = ("Artur Marçal", null), ["CaioAdmits"] = ("Artur Marçal", null),
            ["C11"] = ("Luana Batista", "A voz na escola"), ["M05_Voz"] = ("Luana Batista", "A voz na escola"),
            ["M05_Etiqueta"] = ("Luana Batista", null), ["M05_Sara"] = ("Luana Batista", null),
            ["SaraOnLuana"] = ("Luana Batista", null), ["HelenaAdmits"] = ("Luana Batista", null),
            ["C13"] = ("Ivo Batista", "A mala no cais"), ["HelenaOnIvo"] = ("Ivo Batista", null),
            ["LuanaAdmits"] = ("Ivo Batista", null), ["OsvaldoOnIvo"] = ("Ivo Batista", null),
        };

        /// <summary>
        /// A entrega é sustentada quando o jogador aponta dois sinais da pessoa, de origens distintas e que não
        /// sejam fala dela mesma (spec 245, regra do protótipo web). Sem isso, a cura certa vale como palpite.
        /// </summary>
        /// <param name="pieces">Origem e registro de cada peça apontada.</param>
        public static bool Sustained(string resident, IEnumerable<(string Source, string Id)> pieces)
        {
            if (string.IsNullOrWhiteSpace(resident) || pieces == null) return false;
            var origins = new HashSet<string>();
            foreach (var (source, id) in pieces)
            {
                if (id == null || !signs.TryGetValue(id, out var sign) || sign.Resident != resident) continue;
                string origin = sign.Origin ?? source;
                if (!string.IsNullOrWhiteSpace(origin) && origin != resident) origins.Add(origin);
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
