using System.Collections.Generic;

namespace Freyja.Prototype
{
    /// <summary>Rostos de quem já falou com Nilo, na ordem em que ele os conheceu, com a última conversa de cada um.</summary>
    internal sealed class KnownFaces
    {
        internal sealed class Face
        {
            public readonly string Name;
            /// <summary>Onde e quando foi a última conversa. Landmark é o ponto do mapa mais próximo; nulo, nenhum.</summary>
            public string Place, Landmark, Time;

            public Face(string name) => Name = name;

            public string FirstName => Name.Split(' ')[0];
        }

        private readonly List<Face> all = new();

        internal IReadOnlyList<Face> All => all;

        internal int IndexOf(Face face) => all.IndexOf(face);

        /// <summary>Registra uma conversa. Verdadeiro na primeira com esta pessoa.</summary>
        internal bool Meet(string name, string place, string landmark, string time, out Face face)
        {
            face = all.Find(known => known.Name == name);
            bool first = face == null;
            if (first) all.Add(face = new Face(name));
            face.Place = place;
            face.Landmark = landmark;
            face.Time = time;
            return first;
        }

        // O que Nilo escreve ao conhecer cada um: só o ofício, que ele vê, e o cumprimento, que ele ouve.
        // Parentesco, segredos e respostas ficam para os depoimentos.
        internal static readonly IReadOnlyDictionary<string, string> Notes = new Dictionary<string, string>
        {
            ["Lara"] = "Veio comigo no barco. Quer ficar, e já reparou na cara que fazem quando a gente diz isso.",
            ["Breno"] = "Veio comigo no barco. Se perguntarem do remo, já estava assim.",

            ["Artur Marçal"] = "Toma conta do cais. Tem pressa de ver nosso bote consertado.",
            ["Rosa Marçal"] = "Remenda redes. Sabe pela cara se a gente comeu.",
            ["Caio Marçal"] = "Ajuda no cais. Resolve qualquer coisa, ou diz que resolve.",
            ["Nuno Pires"] = "Cuida dos embarques. Pede para falar baixo quando o assunto é barco.",
            ["Lídia Pires"] = "Anota as encomendas das famílias. Ninguém fura fila com ela.",
            ["Bia Pires"] = "Está sempre desenhando. Me mandou ficar parado.",
            ["Teresa Faria"] = "Empresta livros. Para ela, visitante que não lê é móvel.",
            ["Clara Faria"] = "Cozinha por encomenda. Pode conversar, só não pode mexer na panela.",
            ["Raul Marçal"] = "Conserta barcos e motores. Fala pouco.",
            ["Nina Marçal"] = "Trabalha na oficina. Procura uma chave de boca e desconfia do pai.",

            ["Joaquim Neves"] = "Cuida de mudas. Não gosta de conversa apressada.",
            ["Elisa Neves"] = "Faz conservas. Antes de qualquer pergunta, um figo.",
            ["Mauro Neves"] = "Cuida da horta. Diz que tem legume para todo mundo.",
            ["Duda Neves"] = "Ajuda na horta. Adivinhou que já tinham me mandado embora.",
            ["Amélia Faria"] = "Guarda as fotos antigas da vila. Dedo na foto, nem pensar.",
            ["Sara Faria"] = "Dá aulas. Quer tudo contado do começo.",
            ["Tomás Faria"] = "Joga bola no largo. Decidiu que eu sou o goleiro.",
            ["Ivo Batista"] = "Conserta os degraus. Me avisou das pedras soltas.",
            ["Helena Batista"] = "Costura. Achou um ponto por fazer na minha manga.",
            ["Luana Batista"] = "Arruma os livros do salão. Achou que eu procurava o pai dela.",
            ["Dalva Seixas"] = "Cria galinhas e vende ovos. Já andava falando de mim.",
            ["Osvaldo Seixas"] = "Cuida das calhas. Ouve barulhos que eu não ouço.",

            ["Bento Nogueira"] = "Atende na venda. Me chama de freguês de passagem.",
            ["Joana Nogueira"] = "Faz o pão. Mal cheguei e já me pôs para ajudar.",
            ["Rita Nogueira"] = "Anota os pedidos da venda. Diz que eu tenho cara de perdido.",
            ["Inês Costa"] = "Enfermeira. Pede licença antes de perguntar.",
            ["Marina Costa"] = "Cuida das lâmpadas do cais. Jura que não é ela quando piscam.",
            ["Vítor Gomes"] = "Pescador. Em vez de bom dia, me disse de onde vinha o vento.",
            ["André Gomes"] = "Pescador. Explica o que o pai quis dizer.",
            ["Cecília Moura"] = "Organiza as reuniões da vila. A próxima é sobre nós."
        };
    }
}
