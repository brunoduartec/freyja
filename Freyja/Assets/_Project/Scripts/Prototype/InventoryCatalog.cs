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
            ["lizard-fruit"] = new Look("InventoryFruit", "Uma fruta vermelha, com cabinho e folha."),
            // Só na cena de demonstração.
            ["fishing-float"] = new Look("InventoryFloat", "Uma boia de madeira, vermelha e branca, com a tinta gasta."),
            ["line-spool"] = new Look("InventorySpool", "Linha enrolada num carretel de madeira.")
        };
    }
}
