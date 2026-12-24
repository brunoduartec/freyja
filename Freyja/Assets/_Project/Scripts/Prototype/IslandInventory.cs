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

        /// <summary>Guarda um item recebido de alguém.</summary>
        internal void Receive(string itemId, string displayName)
        {
            items.TryGetValue(itemId, out var entry);
            items[itemId] = (entry.Name ?? displayName, entry.Quantity + 1);
            LastCollected = itemId + " " + displayName;
            CollectedCount++;
        }

        /// <summary>Entrega ou gasta uma unidade.</summary>
        internal void Remove(string itemId)
        {
            if (!items.TryGetValue(itemId, out var entry)) return;
            if (entry.Quantity > 1) items[itemId] = (entry.Name, entry.Quantity - 1);
            else items.Remove(itemId);
        }

        internal bool TryCollect(InventoryPickup pickup)
        {
            if (pickup == null || !pickup.isActiveAndEnabled || !pickup.IsConfigured ||
                !collected.Add(pickup.PickupId)) return false;

            Receive(pickup.ItemId, pickup.DisplayName);
            pickup.gameObject.SetActive(false);
            return true;
        }
    }
}
