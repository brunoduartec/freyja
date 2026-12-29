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
            // Caio protege o pai: a folha e Rosa desmentem o cansaço.
            [Key("CaioTired", "E11")] = Contradicts,
            [Key("CaioTired", "RosaCrossedNames")] = Contradicts,
            [Key("CaioTired", "CaioSentAway")] = Contradicts,
            [Key("CaioTired", "CaioAdmits")] = Contradicts,
            [Key("CaioAdmits", "E11")] = Supports,
            [Key("CaioAdmits", "RosaCrossedNames")] = Supports,
            // Suspeitos que não são: Nuno sempre falou assim; Rosa se cala porque vigia Artur.
            [Key("NunoNumbers", "LidiaOnNuno")] = Contradicts,
            [Key("DalvaOnRosa", "CaioOnRosa")] = Contradicts,
            [Key("CaioOnRosa", "RosaCrossedNames")] = Supports,
            // A crença e o que o lagarto faz.
            [Key("VillageBelief", "SunsetWarning")] = Supports,
            [Key("LizardCalms", "CaioNotMine")] = Supports,
        };

        private static (string, string) Key(string a, string b) => string.CompareOrdinal(a, b) <= 0 ? (a, b) : (b, a);

        public static string Verdict(string a, string b) =>
            a == null || b == null || a == b ? Nothing : Pairs.TryGetValue(Key(a, b), out string verdict) ? verdict : Nothing;
    }
}
