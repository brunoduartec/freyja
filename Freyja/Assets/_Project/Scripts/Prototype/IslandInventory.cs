using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    public sealed class IslandInventory : MonoBehaviour
    {
        [SerializeField] private InventoryPickup[] pickups;
        [SerializeField, Min(0.1f)] private float pickupDistance = 1.8f;

        private readonly HashSet<string> collected = new();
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
            if (pickups == null) return null;

            foreach (var pickup in pickups)
            {
                if (!CanCollect(pickup)) continue;
                float distance = (pickup.transform.position - playerPosition).sqrMagnitude;
                if (distance > rangeSquared || distance >= closerThan) continue;
                nearest = pickup;
                closerThan = distance;
            }
            return nearest;
        }

        internal void GatherHighlights(List<HighlightCandidate> into)
        {
            if (pickups == null) return;
            foreach (var pickup in pickups)
                if (CanCollect(pickup)) into.Add(new HighlightCandidate(pickup.transform, pickup.transform.position, true));
        }

        private bool CanCollect(InventoryPickup pickup) =>
            pickup != null && pickup.isActiveAndEnabled && pickup.IsConfigured && !collected.Contains(pickup.PickupId);

        /// <param name="place">Lugar onde o item estava.</param>
        internal bool TryCollect(InventoryPickup pickup, string place)
        {
            if (!CanCollect(pickup)) return false;
            collected.Add(pickup.PickupId);
            pickup.gameObject.SetActive(false);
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

        internal void Capture(SavedGame game)
        {
            foreach (var item in items)
                game.Items.Add(new SavedGame.Item { Id = item.Key, Name = item.Value.Name, Quantity = item.Value.Quantity, Origin = item.Value.Origin });
            game.Collected.AddRange(collected);
        }

        /// <summary>CollectedCount fica em zero: ele só marca o que foi pego agora, para o som.</summary>
        internal void Restore(SavedGame game)
        {
            foreach (SavedGame.Item item in game.Items) items[item.Id] = (item.Name, item.Quantity, item.Origin);
            collected.UnionWith(game.Collected);
            if (pickups == null) return;
            foreach (InventoryPickup pickup in pickups)
                if (pickup != null && collected.Contains(pickup.PickupId)) pickup.gameObject.SetActive(false);
        }
    }
}
