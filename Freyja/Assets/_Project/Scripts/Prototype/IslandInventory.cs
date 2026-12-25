using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    public sealed class IslandInventory : MonoBehaviour
    {
        [SerializeField] private InventoryPickup[] pickups;
        [SerializeField, Min(0.1f)] private float pickupDistance = 1.8f;

        private readonly HashSet<string> collected = new();
        private readonly SortedDictionary<string, (string Name, int Quantity)> items = new();

        internal IEnumerable<KeyValuePair<string, (string Name, int Quantity)>> Items => items;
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
            if (pickups == null) return null;

            foreach (var pickup in pickups)
            {
                if (pickup == null || !pickup.isActiveAndEnabled || !pickup.IsConfigured ||
                    collected.Contains(pickup.PickupId)) continue;

                float distance = (pickup.transform.position - playerPosition).sqrMagnitude;
                if (distance > rangeSquared || distance >= closerThan) continue;
                nearest = pickup;
                closerThan = distance;
            }
            return nearest;
        }

        internal bool TryCollect(InventoryPickup pickup)
        {
            if (pickup == null || !pickup.isActiveAndEnabled || !pickup.IsConfigured ||
                !collected.Add(pickup.PickupId)) return false;

            items.TryGetValue(pickup.ItemId, out var entry);
            items[pickup.ItemId] = (entry.Name ?? pickup.DisplayName, entry.Quantity + 1);
            LastCollected = pickup.ItemId + " " + pickup.DisplayName;
            CollectedCount++;
            pickup.gameObject.SetActive(false);
            return true;
        }

        internal void Capture(SavedGame game)
        {
            foreach (var item in items)
                game.Items.Add(new SavedGame.Item { Id = item.Key, Name = item.Value.Name, Quantity = item.Value.Quantity });
            game.Collected.AddRange(collected);
        }

        /// <summary>CollectedCount fica em zero: ele só marca o que foi pego agora, para o som.</summary>
        internal void Restore(SavedGame game)
        {
            foreach (SavedGame.Item item in game.Items) items[item.Id] = (item.Name, item.Quantity);
            collected.UnionWith(game.Collected);
            if (pickups == null) return;
            foreach (InventoryPickup pickup in pickups)
                if (pickup != null && collected.Contains(pickup.PickupId)) pickup.gameObject.SetActive(false);
        }
    }
}
