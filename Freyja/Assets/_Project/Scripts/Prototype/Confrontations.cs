using System.Collections.Generic;

namespace Freyja.Prototype
{
    /// <summary>
    /// O que o confronto de dois registros do caderno conclui (spec 245): contradiz, apoia a mesma leitura ou nada.
    /// Nunca diz quem está possuído. Os pares são de autoria; o que não está aqui não conclui nada.
    /// </summary>
    public static class Confrontations
    {
        public const string Contradicts = "Contradiz", Supports = "Apoia a mesma leitura", Nothing = "Nada a concluir";

        private static readonly Dictionary<(string, string), string> Pairs = new()
        {
            // Dia 1 · Artur risca quem ainda está em terra.
            [Key("E11", "RosaCrossedNames")] = Supports,
            [Key("E11", "CaioSentAway")] = Supports,
            [Key("RosaCrossedNames", "CaioSentAway")] = Supports,
            [Key("SunsetWarning", "morte_1")] = Supports,
            [Key("CaioAdmits", "E11")] = Supports,
            [Key("CaioAdmits", "RosaCrossedNames")] = Supports,
            // Dia 2 · a voz é de Ivo, mas Ivo não saiu da escada; Sara só reagiu ao que viu; Helena cobre a filha.
            [Key("C11", "OsvaldoHeardIvo")] = Contradicts,
            [Key("C11", "IvoOnVoice")] = Contradicts,
            [Key("M05_Voz", "OsvaldoHeardIvo")] = Supports,
            [Key("M05_Voz", "IvoOnVoice")] = Supports,
            [Key("IvoOnVoice", "OsvaldoHeardIvo")] = Supports,
            [Key("DudaOnSara", "SaraOnLuana")] = Contradicts,
            [Key("HelenaCovers", "SaraOnLuana")] = Contradicts,
            [Key("HelenaCovers", "HelenaAdmits")] = Contradicts,
            [Key("HelenaAdmits", "SaraOnLuana")] = Supports,
            [Key("M05_Etiqueta", "M05_Sara")] = Supports,
            [Key("M05_Etiqueta", "SaraOnLuana")] = Supports,
            // Dia 3 · Mauro levou bronca; Luana cobre o pai.
            [Key("DudaOnMauro", "ElisaOnMauro")] = Contradicts,
            [Key("LuanaCovers", "HelenaOnIvo")] = Contradicts,
            [Key("LuanaCovers", "OsvaldoOnIvo")] = Contradicts,
            [Key("LuanaCovers", "LuanaAdmits")] = Contradicts,
            [Key("LuanaAdmits", "HelenaOnIvo")] = Supports,
            [Key("OsvaldoOnIvo", "HelenaOnIvo")] = Supports,
            [Key("OsvaldoOnIvo", "LuanaAdmits")] = Supports,
            [Key("OsvaldoHeardIvo", "OsvaldoOnIvo")] = Contradicts,
            [Key("C13", "HelenaOnIvo")] = Supports,
            // O que se acha nas casas e o que se diz (spec 256).
            [Key("ArturTiras", "RosaCrossedNames")] = Supports,
            [Key("RosaFio", "CaioOnRosa")] = Supports,
            [Key("NunoCartas", "BiaOnNuno")] = Supports,
            [Key("RitaCaderno", "JoanaOnRita")] = Supports,
            [Key("IvoMartelo", "OsvaldoHeardIvo")] = Supports,
            [Key("IvoMartelo", "C11")] = Contradicts,
            [Key("LuanaManha", "HelenaAdmits")] = Supports,
            [Key("LuanaQuadro", "SaraOnLuana")] = Supports,
            [Key("SaraGaveta", "DudaOnSara")] = Supports,
            [Key("MauroCaixas", "DudaOnMauro")] = Supports,
            [Key("IvoDegrau", "HelenaOnIvo")] = Supports,
            // A crença e o que o lagarto faz.
            [Key("VillageBelief", "SunsetWarning")] = Supports,
            [Key("LizardCalms", "CaioNotMine")] = Supports,
            // A morte da madrugada em que os três chegaram.
            [Key("MorteNaChegada", "VillageBelief")] = Supports,
            [Key("MorteNaChegada", "SailorDeath")] = Supports,
            [Key("MorteNaChegada", "FourOutside")] = Supports,
        };

        // Dia 1 com culpado sorteado (spec 252). O que cada par conclui depende de a pessoa estar possuída ou só guardar um segredo.
        // O testemunho muda junto, então o veredito nunca diz mais do que os dois registros já dizem.
        private static readonly Dictionary<(string, string), (string Resident, string Possessed, string Innocent)> Shifting = new()
        {
            [Key("NunoNumbers", "LidiaOnNuno")] = ("Nuno Pires", Supports, Contradicts),
            [Key("NunoNumbers", "BiaOnNuno")] = ("Nuno Pires", Supports, Nothing),
            [Key("LidiaOnNuno", "BiaOnNuno")] = ("Nuno Pires", Supports, Nothing),
            [Key("DalvaOnRosa", "CaioOnRosa")] = ("Rosa Marçal", Supports, Contradicts),
            [Key("DalvaOnRosa", "ArturOnRosa")] = ("Rosa Marçal", Supports, Contradicts),
            [Key("CaioOnRosa", "ArturOnRosa")] = ("Rosa Marçal", Supports, Nothing),
            [Key("LuanaOnRita", "JoanaOnRita")] = ("Rita Nogueira", Supports, Contradicts),
            [Key("LuanaOnRita", "MarinaOnRita")] = ("Rita Nogueira", Supports, Contradicts),
            [Key("JoanaOnRita", "MarinaOnRita")] = ("Rita Nogueira", Supports, Supports),
            // Com Artur em si, os riscos na folha são medo de perder a família, e Caio não mentiu sobre o cansaço.
            [Key("CaioTired", "E11")] = ("Artur Marçal", Contradicts, Nothing),
            [Key("CaioTired", "RosaCrossedNames")] = ("Artur Marçal", Contradicts, Supports),
            [Key("CaioTired", "CaioSentAway")] = ("Artur Marçal", Contradicts, Supports),
            [Key("CaioTired", "CaioAdmits")] = ("Artur Marçal", Contradicts, Supports),
            [Key("CaioOnRosa", "RosaCrossedNames")] = ("Artur Marçal", Supports, Nothing),
        };

        /// <summary>Todo registro citado num par; os testes conferem que existem no caderno.</summary>
        internal static IEnumerable<string> Records
        {
            get
            {
                foreach (var pair in Pairs.Keys)
                {
                    yield return pair.Item1;
                    yield return pair.Item2;
                }
                foreach (var pair in Shifting.Keys)
                {
                    yield return pair.Item1;
                    yield return pair.Item2;
                }
            }
        }

        private static (string, string) Key(string a, string b) => string.CompareOrdinal(a, b) <= 0 ? (a, b) : (b, a);

        /// <summary>
        /// Há o que comparar entre os dois, seja qual for a conclusão. Um par do sorteio vale sempre: se dependesse do
        /// resultado, a sugestão de Lara já denunciaria o possuído.
        /// </summary>
        internal static bool Linked(string a, string b) => a != null && b != null && a != b &&
            (Shifting.ContainsKey(Key(a, b)) || Pairs.ContainsKey(Key(a, b)));

        public static string Verdict(string a, string b)
        {
            if (a == null || b == null || a == b) return Nothing;
            if (Shifting.TryGetValue(Key(a, b), out var pair))
                return pair.Resident == Campaign.Possessed(1) ? pair.Possessed : pair.Innocent;
            return Pairs.TryGetValue(Key(a, b), out string verdict) ? verdict : Nothing;
        }
    }
}
