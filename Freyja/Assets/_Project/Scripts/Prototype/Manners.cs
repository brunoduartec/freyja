namespace Freyja.Prototype
{
    /// <summary>
    /// O jeito de falar que Nilo anotou numa conversa (spec 259). Vale como fala na entrega. O registro diz o que se
    /// ouviu, sem avisar se aquilo era mudança: quem repara é o jogador.
    /// </summary>
    internal static class Manners
    {
        internal const string Prefix = "jeito_";
        private const char Changed = '!';

        /// <param name="changed">A fala saiu da boca de quem não estava em si naquele dia.</param>
        internal static string Id(int day, string resident, int nth, bool changed) =>
            Prefix + day + "_" + resident + "_" + nth + (changed ? Changed.ToString() : string.Empty);

        internal static bool Is(string id) => id != null && id.StartsWith(Prefix, System.StringComparison.Ordinal);

        internal static string Resident(string id) => id.Split('_')[2];

        internal static bool HasChanged(string id) => Is(id) && id[id.Length - 1] == Changed;

        internal static string Origin(string resident) => "O jeito de " + resident.Split(' ')[0];

        internal static string Written(string said) => "Disse assim: “" + said + "”";
    }
}
