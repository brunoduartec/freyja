using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>Objeto que se pega numa missão. De perto, solta uma faísca de vez em quando para chamar o olho.</summary>
    internal sealed class MissionItem : MonoBehaviour
    {
        private const float Reach = 9f, Rest = 2.4f;
        internal Transform Player;
        /// <summary>Sai do lugar quando chega à bolsa por outro caminho: a conversa também entrega.</summary>
        internal System.Func<bool> Gone;
        private float next;

        private void Update()
        {
            if (Gone != null && Gone())
            {
                gameObject.SetActive(false);
                return;
            }
            if (Player == null || Time.time < next) return;
            next = Time.time + Rest;
            if ((Player.position - transform.position).sqrMagnitude < Reach * Reach) MissionBurst.Sparks(transform.position + Vector3.up * .15f, 3);
        }
    }
}
