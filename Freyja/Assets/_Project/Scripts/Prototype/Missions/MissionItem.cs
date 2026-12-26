using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// Objeto que se pega numa missão. Quando já pode ser pego e está no mesmo ambiente de Nilo, solta uma faísca de vez em quando para chamar o olho.
    /// </summary>
    internal sealed class MissionItem : MonoBehaviour
    {
        private const float Reach = 9f, Rest = 2.4f;
        internal Transform Player;
        /// <summary>A missão já deixa pegar. Vazio vale sempre.</summary>
        internal System.Func<bool> Ready;
        /// <summary>Sai do lugar quando chega à bolsa por outro caminho: a conversa também entrega.</summary>
        internal System.Func<bool> Gone;
        private Renderer[] parts;
        private bool away;
        private float next;

        private void Update()
        {
            if (Gone != null && Gone())
            {
                gameObject.SetActive(false);
                return;
            }
            if (Player == null) return;
            BuildingReveal.Roofs(Player.position, transform.position, out bool inside, out bool kept, out bool shared);
            // De dentro de uma construção, a vizinha some da frente da câmera: o que ela guarda some junto, em vez de ficar solto no ar.
            Hide(inside && kept && !shared);
            if (Time.time < next) return;
            next = Time.time + Rest;
            if (Calls(Ready == null || Ready(), inside, kept, shared) && (Player.position - transform.position).sqrMagnitude < Reach * Reach)
                MissionBurst.Sparks(transform.position + Vector3.up * .15f, 3);
        }

        /// <summary>A faísca não promete o que ainda não se pega nem atravessa parede.</summary>
        internal static bool Calls(bool ready, bool inside, bool kept, bool shared) => ready && (shared || !inside && !kept);

        private void Hide(bool hide)
        {
            if (hide == away) return;
            away = hide;
            parts ??= GetComponentsInChildren<Renderer>(true);
            foreach (Renderer part in parts) if (part != null) part.forceRenderingOff = hide;
        }
    }
}
