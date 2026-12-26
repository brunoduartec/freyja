using System.Collections.Generic;

namespace Freyja.Prototype
{
    /// <summary>
    /// Título curto de cada registro do caderno (spec 241). Diz o assunto, como Nilo anotaria, e não conclui nada:
    /// quem falou e onde foi continuam escritos à parte.
    /// </summary>
    public static class NotebookTitles
    {
        public const int Longest = 28;
        private const string Death = "morte_";

        public static readonly IReadOnlyDictionary<string, string> ById = new Dictionary<string, string>
        {
            ["NextBoat"] = "O próximo barco",
            ["Helena"] = "A gravidez de Helena",
            ["BlueRibbon"] = "Tira azul na manga",
            ["IvoDeparture"] = "A partida de Ivo",
            ["IvoLunch"] = "O almoço de Ivo",
            ["Celina"] = "A rede de Celina",
            ["CaioSentAway"] = "O nome de Caio riscado",
            ["RosaCrossedNames"] = "Os nomes riscados",
            ["CaioLizard"] = "Comida para o lagarto",
            ["RosaGarden"] = "Onde Caio se esconde",
            ["MauroMessage"] = "A pressa de Artur",
            ["LizardInHand"] = "O lagarto na mão",
            ["CaioNotMine"] = "A mão certa",
            ["RosaAfterCure"] = "Artur e Caio na rede",
            ["SaraOnLuana"] = "A conta no quadro",
            ["HelenaOnIvo"] = "O degrau pela metade",
            ["E05"] = "O visto no aviso",
            ["TiraAzul"] = "Ivo parou a obra",
            ["C06"] = "O lagarto e Artur",
            ["C06b2"] = "O lagarto e Luana",
            ["C08"] = "O mesmo píer",
            ["C09"] = "O galo e a contagem",
            ["C12"] = "Dalva no lugar de Ivo",
            ["C13"] = "A mala no cais",
            ["C14"] = "O casaco do bebê",
            ["C16"] = "A mesma mesa",
            ["C17"] = "A mesa no largo"
        };

        /// <summary>Um objeto examinado já tem nome próprio e fica com ele.</summary>
        public static string Of(string id, string source) =>
            ById.TryGetValue(id, out string title) ? title : id.StartsWith(Death) ? "A morte de " + source : source;
    }
}
