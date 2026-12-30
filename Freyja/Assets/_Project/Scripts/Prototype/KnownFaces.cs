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
            ["Lara"] = "Veio comigo. Ouve até o que as pessoas deixam pela metade. E comenta.",
            ["Breno"] = "Veio comigo. Foi buscar a amarra quando o barco escapou. Diz que está com fome.",

            ["Artur Marçal"] = "Responde pelo cais e confere os desembarques.",
            ["Rosa Marçal"] = "Remenda as redes e separa o pescado.",
            ["Caio Marçal"] = "Ajuda a amarrar os barcos no cais.",
            ["Nuno Pires"] = "Cuida dos embarques no cais.",
            ["Lídia Pires"] = "Confere os pedidos e as entregas do continente.",
            ["Bia Pires"] = "Desenha os barcos que chegam à ilha.",
            ["Teresa Faria"] = "Cuida dos livros que circulam entre as famílias.",
            ["Clara Faria"] = "Prepara refeições para os moradores.",
            ["Raul Marçal"] = "Faz os reparos nos barcos do cais.",
            ["Nina Marçal"] = "Trabalha na oficina e faz reparos em madeira.",

            ["Joaquim Neves"] = "Cuida das mudas na ilhota.",
            ["Elisa Neves"] = "Faz as conservas que abastecem a venda.",
            ["Mauro Neves"] = "Cuida das hortas da encosta.",
            ["Duda Neves"] = "Ajuda a separar os legumes da horta.",
            ["Amélia Faria"] = "Cuida do arquivo e das chaves do salão.",
            ["Sara Faria"] = "Dá aulas no salão comunitário.",
            ["Tomás Faria"] = "Estuda no salão e joga bola no largo.",
            ["Ivo Batista"] = "Cuida dos caminhos da encosta.",
            ["Helena Batista"] = "Costura para a vila. É casada com Ivo.",
            ["Luana Batista"] = "É filha de Ivo Batista.",
            ["Dalva Seixas"] = "Cria galinhas e vende ovos no largo.",
            ["Osvaldo Seixas"] = "Faz a manutenção das calhas e da cisterna.",

            ["Bento Nogueira"] = "Atende no balcão da venda.",
            ["Joana Nogueira"] = "Assa o pão da venda.",
            ["Rita Nogueira"] = "Anota os pedidos na venda.",
            ["Inês Costa"] = "É enfermeira e atende as famílias em casa.",
            ["Marina Costa"] = "Cuida dos lampiões do cais e do largo.",
            ["Vítor Gomes"] = "Pesca perto da costa.",
            ["André Gomes"] = "Sai para pescar com o pai e prepara o pescado.",
            ["Cecília Moura"] = "Conduz as reuniões e organiza os avisos do largo."
        };
    }
}
