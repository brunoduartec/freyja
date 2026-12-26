using UnityEngine;

namespace Freyja.Prototype
{
    public sealed class InventoryPickup : MonoBehaviour
    {
        [SerializeField] private string pickupId;
        [SerializeField] private string itemId;
        [SerializeField] private string displayName;
        [SerializeField, Tooltip("Não acaba: dá um por vez, a quem ainda não leva nenhum.")] private bool endless;

        internal string PickupId => pickupId;
        internal string ItemId => itemId;
        internal string DisplayName => displayName;
        internal bool Endless => endless;
        internal bool IsConfigured => !string.IsNullOrWhiteSpace(pickupId) &&
            !string.IsNullOrWhiteSpace(itemId) && !string.IsNullOrWhiteSpace(displayName);
    }
}
