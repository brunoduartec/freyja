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

        /// <summary>Quem pode amanhecer possuído no primeiro dia (spec 252). Cada partida sorteia um.</summary>
        internal static readonly string[] Suspects = { "Artur Marçal", "Rosa Marçal", "Nuno Pires", "Rita Nogueira" };

        // O primeiro muda a cada partida; os outros dois são escritos, porque as missões deles dependem de quem são.
        private static readonly string[] possessed = { "Artur Marçal", "Luana Batista", "Ivo Batista" };
        private static bool drawn;
        private static readonly string[][] victims =
        {
            new[] { "Raul Marçal", "Lídia Pires", "Marina Costa" },
            new[] { "Teresa Faria", "Clara Faria", "Joana Nogueira" },
            new[] { "Dalva Seixas", "Mauro Neves", "Osvaldo Seixas" }
        };

        /// <summary>Todos que podem correr perigo e todos que podem não estar em si.</summary>
        internal static IEnumerable<string> Victims
        {
            get { foreach (string[] group in victims) foreach (string name in group) yield return name; }
        }
        internal static IEnumerable<string> Killers
        {
            get
            {
                foreach (string name in Suspects) yield return name;
                for (int day = 2; day <= LastDay; day++) yield return possessed[day - 1];
            }
        }

        /// <summary>De vinte e oito a trinta e três, como a vila conta em voz alta.</summary>
        public static string InWords(int people) =>
            people >= 30 ? "trinta" + (people == 30 ? "" : " e " + Units[people - 30]) : "vinte e " + Units[people - 20];

        private static readonly string[] Units = { "", "um", "dois", "três", "quatro", "cinco", "seis", "sete", "oito", "nove" };

        /// <summary>Marco do dia em curso; some quando o dia acaba.</summary>
        public static string Today(int day) => "hoje_" + day;

        /// <summary>Marco do dia que acabou com um grito atrás de uma casa. A vila ouviu, ninguém viu.</summary>
        internal static string Scream(int day) => "grito_" + day;

        /// <summary>Marco de que Nilo viu quem foi.</summary>
        internal static string Saw(int day) => "sabe_" + day;

        /// <summary>A faca caída no lugar da morte; lida, diz de que cozinha saiu.</summary>
        internal static string Knife(int day) => "faca_" + day;

        /// <summary>Marco da cura do possuído daquele dia; fica até o fim da partida.</summary>
        public static string Cure(int day) => "cura_" + day;

        public static string Possessed(int day) => day >= 1 && day <= LastDay ? possessed[day - 1] : null;

        /// <summary>Sorteia o possuído do primeiro dia. Recomeçar nunca repete o da partida anterior.</summary>
        internal static string Draw(Random random)
        {
            string[] others = drawn ? Array.FindAll(Suspects, name => name != possessed[0]) : Suspects;
            Cast(others[random.Next(others.Length)]);
            return possessed[0];
        }

        /// <summary>Escolhe o possuído do primeiro dia. Serve ao sorteio, ao F3 e aos testes.</summary>
        internal static void Cast(string suspect)
        {
            if (Array.IndexOf(Suspects, suspect) < 0) throw new ArgumentException("Não é suspeito do primeiro dia: " + suspect);
            possessed[0] = suspect;
            drawn = true;
        }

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
            // Só contam quando a pessoa é a possuída: para os outros, o mesmo registro guarda a explicação do segredo.
            ["DalvaOnRosa"] = ("Rosa Marçal", null), ["CaioOnRosa"] = ("Rosa Marçal", null), ["ArturOnRosa"] = ("Rosa Marçal", null),
            ["NunoNumbers"] = ("Nuno Pires", null), ["LidiaOnNuno"] = ("Nuno Pires", null), ["BiaOnNuno"] = ("Nuno Pires", null),
            ["LuanaOnRita"] = ("Rita Nogueira", null), ["JoanaOnRita"] = ("Rita Nogueira", null), ["MarinaOnRita"] = ("Rita Nogueira", null),
            ["C11"] = ("Luana Batista", "A voz na escola"), ["M05_Voz"] = ("Luana Batista", "A voz na escola"),
            ["M05_Etiqueta"] = ("Luana Batista", null), ["M05_Sara"] = ("Luana Batista", null),
            ["SaraOnLuana"] = ("Luana Batista", null), ["HelenaAdmits"] = ("Luana Batista", null),
            ["C13"] = ("Ivo Batista", "A mala no cais"), ["HelenaOnIvo"] = ("Ivo Batista", null),
            ["LuanaAdmits"] = ("Ivo Batista", null), ["OsvaldoOnIvo"] = ("Ivo Batista", null),
            // O que se acha nas casas (spec 256).
            ["ArturTiras"] = ("Artur Marçal", null), ["RosaFio"] = ("Rosa Marçal", null),
            ["NunoCartas"] = ("Nuno Pires", null), ["RitaCaderno"] = ("Rita Nogueira", null),
            ["LuanaManha"] = ("Luana Batista", null), ["LuanaQuadro"] = ("Luana Batista", null),
            ["IvoMala"] = ("Ivo Batista", "A mala no cais"), ["IvoDegrau"] = ("Ivo Batista", null), ["IvoBerco"] = ("Ivo Batista", null),
        };

        /// <summary>
        /// A entrega é sustentada quando o jogador aponta uma coisa achada e uma fala sobre a pessoa, de origens distintas
        /// e que não sejam fala dela mesma (specs 245 e 256). Só com conversa, a cura certa vale como palpite.
        /// </summary>
        /// <param name="pieces">Origem e registro de cada peça apontada.</param>
        public static bool Sustained(string resident, IEnumerable<(string Source, string Id)> pieces)
        {
            if (string.IsNullOrWhiteSpace(resident) || pieces == null) return false;
            // No primeiro dia, o que se diz de um suspeito inocente é a explicação dele, não um sinal.
            if (Array.IndexOf(Suspects, resident) >= 0 && resident != possessed[0]) return false;
            return Pair(Witnesses(resident, pieces)) != null;
        }

        // Uma coisa e uma fala, na ordem em que foram apontadas.
        private static ((string Origin, string Id) First, (string Origin, string Id) Second)? Pair(List<(string Origin, string Id)> found)
        {
            int thing = found.FindIndex(one => IsThing(one.Id)), told = found.FindIndex(one => !IsThing(one.Id));
            if (thing < 0 || told < 0) return null;
            return (found[Math.Min(thing, told)], found[Math.Max(thing, told)]);
        }

        /// <summary>A voz na escola e o jeito de falar: Nilo anotou como fato, mas são falas.</summary>
        internal static bool IsVoice(string id) => id is "C11" or "M05_Voz" || Manners.Is(id);

        /// <summary>Um sinal que se acha ou se faz, e não uma fala.</summary>
        internal static bool IsThing(string id) => id != null && signs.ContainsKey(id) && things.ContainsKey(id) && !IsVoice(id);

        // As origens distintas que sustentam a entrega, na ordem apontada, com um registro de cada.
        private static List<(string Origin, string Id)> Witnesses(string resident, IEnumerable<(string Source, string Id)> pieces)
        {
            var found = new List<(string Origin, string Id)>();
            foreach (var (source, id) in pieces)
            {
                if (!Signals(id, resident)) continue;
                string origin = OriginOf(id, source);
                if (!string.IsNullOrWhiteSpace(origin) && origin != resident && !found.Exists(one => one.Origin == origin)) found.Add((origin, id));
            }
            return found;
        }

        /// <summary>De quem ou de onde veio o registro: a voz ouvida duas vezes é uma só.</summary>
        internal static string OriginOf(string id, string source) =>
            Manners.Is(id) ? Manners.Origin(Manners.Resident(id)) :
            id != null && signs.TryGetValue(id, out var sign) && sign.Origin != null ? sign.Origin : source;

        /// <summary>O registro foi escrito como sinal desta pessoa, possuída ou não.</summary>
        internal static bool Signals(string id, string resident) => Manners.Is(id) ? Manners.HasChanged(id) && Manners.Resident(id) == resident :
            id != null && signs.TryGetValue(id, out var sign) && sign.Resident == resident;

        // Como a última página chama o que não é fala de ninguém.
        private static readonly Dictionary<string, string> things = new()
        {
            ["E11"] = "uma folha rasgada", ["M05_Etiqueta"] = "uma etiqueta", ["C11"] = "uma voz na escola", ["M05_Voz"] = "uma voz na escola",
            ["C13"] = "a mala no cais", ["IvoMala"] = "a mala no cais", ["ArturTiras"] = "uma folha em tiras", ["RosaFio"] = "um fio de rede",
            ["NunoCartas"] = "umas folhas amassadas", ["RitaCaderno"] = "um caderno aberto", ["LuanaManha"] = "um caderno aberto",
            ["LuanaQuadro"] = "o quadro da sala", ["IvoDegrau"] = "um degrau solto", ["IvoBerco"] = "um berço"
        };

        /// <summary>“Dalva e Caio”, “Sara e uma etiqueta”: o que sustentou a entrega; nulo se foi palpite.</summary>
        internal static string Reason(string resident, IEnumerable<(string Source, string Id)> pieces)
        {
            if (!Sustained(resident, pieces)) return null;
            string Name((string Origin, string Id) one) => Manners.Is(one.Id) ? "o jeito de falar" : things.TryGetValue(one.Id, out string thing) ? thing : one.Origin.Split(' ')[0];
            var (first, second) = Pair(Witnesses(resident, pieces)).Value;
            return Name(first) + " e " + Name(second);
        }

        /// <summary>Casa de quem voltou a si, como a mesa do terceiro dia a chama.</summary>
        internal static string HouseOf(string resident) => resident.Substring(resident.LastIndexOf(' ') + 1);

        internal static bool IsWoman(string suspect) => suspect is "Rosa Marçal" or "Rita Nogueira" or "Luana Batista";

        /// <summary>Registros que contam como sinal; os testes conferem que existem no caderno.</summary>
        internal static IEnumerable<string> Signs => signs.Keys;

        /// <summary>
        /// O que a última página diz da partida: quem voltou a si, se foi prova ou palpite, e quem morreu.
        /// O possuído que não foi curado só tem nome se Nilo descobriu depois.
        /// </summary>
        /// <param name="proofs">Dias com cura e se ela foi provada.</param>
        /// <param name="lost">Mortos, na ordem em que morreram.</param>
        /// <param name="reasons">O que sustentou cada cura provada.</param>
        /// <param name="admitted">Dias em que Nilo contou que foi palpite.</param>
        /// <param name="known">Dias em que Nilo soube, tarde demais, quem foi.</param>
        public static string Reckoning(IReadOnlyDictionary<int, bool> proofs, IReadOnlyList<string> lost,
            IReadOnlyDictionary<int, string> reasons = null, ICollection<int> admitted = null,
            Predicate<int> known = null)
        {
            var lines = new List<string>();
            for (int day = 1; day <= LastDay; day++)
                lines.Add(!proofs.TryGetValue(day, out bool proved) ? known != null && known(day)
                        ? $"Dia {day}: não deu tempo. Foi {possessed[day - 1].Split(' ')[0]}, e só eu sei."
                        : $"Dia {day}: não descobri a tempo quem não estava em si."
                    : $"Dia {day}: {possessed[day - 1].Split(' ')[0]} voltou a si. " + (
                        proved ? reasons != null && reasons.TryGetValue(day, out string why) ? char.ToUpperInvariant(why[0]) + why.Substring(1) + " me fizeram ver." : "Eu sabia por quê."
                        : admitted != null && admitted.Contains(day) ? "Foi palpite, e eu contei isso a " + (IsWoman(possessed[day - 1]) ? "ela." : "ele.") : "Foi palpite."));
            var names = new List<string>();
            foreach (string name in lost) names.Add(name.Split(' ')[0]);
            lines.Add(names.Count == 0 ? "Ninguém morreu." : names.Count == 1 ? names[0] + " morreu."
                : string.Join(", ", names.GetRange(0, names.Count - 1)) + " e " + names[names.Count - 1] + " morreram.");
            return string.Join("\n", lines);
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
