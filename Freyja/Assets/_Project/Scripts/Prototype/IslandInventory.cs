using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    public sealed class IslandInventory : MonoBehaviour
    {
        [SerializeField] private InventoryPickup[] pickups;
        [SerializeField, Min(0.1f)] private float pickupDistance = 1.8f;

        private readonly HashSet<string> collected = new();
        // Postos na ilha durante o jogo, fora da lista da cena.
        private readonly List<InventoryPickup> placed = new();
        private readonly SortedDictionary<string, (string Name, int Quantity, string Origin)> items = new();

        internal IEnumerable<KeyValuePair<string, (string Name, int Quantity, string Origin)>> Items => items;
        internal int ItemTypeCount => items.Count;
        // Lidos pelo diretor de áudio para escolher o som do material (spec 228).
        internal string LastCollected { get; private set; }
        internal int CollectedCount { get; private set; }

        public int GetQuantity(string itemId) =>
            itemId != null && items.TryGetValue(itemId, out var entry) ? entry.Quantity : 0;

        internal InventoryPickup FindNearby(Vector3 playerPosition, float closerThan)
        {
            InventoryPickup nearest = null;
            float rangeSquared = pickupDistance * pickupDistance;
            if (pickups != null) Search(pickups);
            Search(placed);
            return nearest;

            void Search(IReadOnlyList<InventoryPickup> group)
            {
                for (int i = 0; i < group.Count; i++)
                {
                    if (!CanCollect(group[i])) continue;
                    float distance = (group[i].transform.position - playerPosition).sqrMagnitude;
                    if (distance > rangeSquared || distance >= closerThan) continue;
                    nearest = group[i];
                    closerThan = distance;
                }
            }
        }

        internal void Register(InventoryPickup pickup) => placed.Add(pickup);

        private bool CanCollect(InventoryPickup pickup) =>
            pickup != null && pickup.isActiveAndEnabled && pickup.IsConfigured &&
            (pickup.Endless ? GetQuantity(pickup.ItemId) == 0 : !collected.Contains(pickup.PickupId));

        /// <param name="place">Lugar onde o item estava.</param>
        internal bool TryCollect(InventoryPickup pickup, string place)
        {
            if (!CanCollect(pickup)) return false;
            if (!pickup.Endless)
            {
                collected.Add(pickup.PickupId);
                pickup.gameObject.SetActive(false);
            }
            return Give(pickup.ItemId, pickup.DisplayName, place);
        }

        /// <param name="origin">Quem entregou ou onde estava. Fica a primeira origem.</param>
        internal bool Give(string itemId, string displayName, string origin)
        {
            if (string.IsNullOrWhiteSpace(itemId) || string.IsNullOrWhiteSpace(displayName)) return false;
            items.TryGetValue(itemId, out var entry);
            items[itemId] = (entry.Name ?? displayName, entry.Quantity + 1, entry.Origin ?? origin);
            LastCollected = itemId + " " + displayName;
            CollectedCount++;
            return true;
        }

        /// <summary>Tira uma unidade, entregue ou gasta.</summary>
        internal bool Remove(string itemId)
        {
            if (itemId == null || !items.TryGetValue(itemId, out var entry)) return false;
            if (entry.Quantity > 1) items[itemId] = (entry.Name, entry.Quantity - 1, entry.Origin);
            else items.Remove(itemId);
            return true;
        }
    }
}
