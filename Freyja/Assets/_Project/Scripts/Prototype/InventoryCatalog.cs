using System.Collections.Generic;

namespace Freyja.Prototype
{
    /// <summary>Desenho e descrição dos itens (spec 245). O texto diz só o que se vê no objeto.</summary>
    public static class InventoryCatalog
    {
        public readonly struct Look
        {
            /// <summary>Imagem em Resources/IslandUI.</summary>
            public readonly string Image;
            public readonly string Description;

            public Look(string image, string description)
            {
                Image = image;
                Description = description;
            }
        }

        public static readonly IReadOnlyDictionary<string, Look> ById = new Dictionary<string, Look>
        {
            ["ivo-lunch"] = new Look("InventoryLunch", "Uma panela pequena, embrulhada num pano azul com nó."),
            ["Fruta"] = new Look("Item_Fruta", "Uma fruta madura, com folha e cabinho."),
            ["Pe_De_Cabra"] = new Look("Item_Pe_De_Cabra", "Uma barra de ferro vermelha. Uma ponta é curva, a outra é chata."),
            ["straw-hat"] = new Look("InventoryHat", "Um chapéu de palha, com um papel dobrado na fita."),
            ["Vara_De_Pesca"] = new Look("Item_Vara_De_Pesca", "Uma vara comprida, com carretel e três anéis vermelhos."),
            ["Garrafa"] = new Look("Item_Garrafa", "Uma garrafa verde, com rolha. Dentro, um papel enrolado."),
            ["Cunha"] = new Look("Item_Cunha", "Uma cunha de madeira dura, gasta de um lado só."),
            ["Etiqueta"] = new Look("Item_Etiqueta", "Uma etiqueta de mesa. O nome de Luana está riscado."),
            ["Manivela"] = new Look("Item_Manivela", "Uma manivela de ferro, com eixo quadrado."),
            ["Terra_Clara"] = new Look("Item_Terra_Clara", "Um punhado de terra clara."),
            ["Foto"] = new Look("Item_Foto", "Três fotografias antigas de uma obra."),
            ["Papel_Dobrado"] = new Look("Item_Papel_Dobrado", "Um papel dobrado, com dois furos na margem."),
            ["Ordem"] = new Look("Item_Ordem", "Uma ordem escrita, sem assinatura. Dois furos na margem."),
            ["Chave_Sala"] = new Look("Item_Chave_Sala", "Uma chave com etiqueta: “sala dos fundos”."),
            ["Chave_Cisterna"] = new Look("Item_Chave_Cisterna", "Uma chave pesada, com o ferro gasto na ponta."),
            ["Gravador"] = new Look("Item_Gravador", "Um gravador pequeno, com uma fita dentro."),
            ["Acendedor"] = new Look("Item_Acendedor", "Uma vara curta com pavio na ponta."),
            ["Embrulho_Mesa"] = new Look("InventoryLunch", "Um embrulho pequeno, com nó. Guarda o lugar de alguém na mesa."),
            // Só na cena de demonstração.
            ["fishing-float"] = new Look("InventoryFloat", "Uma boia de madeira, vermelha e branca, com a tinta gasta."),
            ["line-spool"] = new Look("InventorySpool", "Linha enrolada num carretel de madeira.")
        };
    }
}
