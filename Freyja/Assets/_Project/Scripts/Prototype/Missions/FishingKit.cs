using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>Gestos de pescar que a missão da garrafa toca (spec 245). Fica em Resources/Missions/Pesca.</summary>
    public sealed class FishingKit : ScriptableObject
    {
        public AnimationClip Throw, Hold;
    }
}
