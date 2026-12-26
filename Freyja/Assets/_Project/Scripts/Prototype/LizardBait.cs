using Freyja.Prototype.Cinematics;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>A fruta que o lagarto aceita (spec 245, etapa 2) e os cestos de onde ela sai.</summary>
    public static class LizardBait
    {
        public const string Item = "lizard-fruit";
        internal const string Basket = "Cesto_Frutas";

        /// <summary>Encostados na casa dos Neves, a oeste da porta, e na venda, entre a porta e a banca.</summary>
        internal static readonly Vector3[] Spots = { new Vector3(375.7f, 18.52f, 29.2f), new Vector3(391.42f, 7f, -1.75f) };

        internal static void PlaceBaskets(IslandInventory inventory)
        {
            var basket = Resources.Load<InventoryPickup>(Basket);
            if (basket == null || inventory == null) return;
            for (int i = 0; i < Spots.Length; i++)
            {
                InventoryPickup placed = Object.Instantiate(basket, CinematicTake.Ground(Spots[i]), Quaternion.Euler(0f, 40f * i, 0f));
                placed.name = "Cesto de frutas";
                inventory.Register(placed);
            }
        }
    }
}
