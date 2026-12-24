using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>Objeto que se pega numa missão. De perto, solta uma faísca de vez em quando para chamar o olho.</summary>
    internal sealed class MissionItem : MonoBehaviour
    {
        private const float Reach = 9f, Rest = 2.4f;
        internal Transform Player;
        private float next;

        private void Update()
        {
            if (Player == null || Time.time < next) return;
            next = Time.time + Rest;
            if ((Player.position - transform.position).sqrMagnitude < Reach * Reach) MissionBurst.Sparks(transform.position + Vector3.up * .15f, 3);
        }
    }
}
