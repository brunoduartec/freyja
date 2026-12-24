using UnityEngine;
using UnityEngine.AI;

namespace Freyja.Prototype
{
    public sealed class IslandWaypointNetwork : MonoBehaviour
    {
        [SerializeField] private NavMeshData navigation;

        // A trilha do farol nasceu separada da malha do mirante por menos de um metro de chão plano (spec 244).
        // A emenda fica numa área própria: só atravessa quem sabe usá-la, e a rota dos moradores não muda.
        internal const int SeamArea = 2;
        private static readonly Vector3 TrailFrom = new Vector3(414.6f, 24.05f, 46.1f), TrailTo = new Vector3(415.4f, 24.05f, 46.5f);

        private NavMeshDataInstance instance;
        private NavMeshLinkInstance lighthouseTrail;
        private GameObject islandCats;

        public bool IsReady => instance.valid;

        private void OnEnable()
        {
            if (navigation != null)
                instance = NavMesh.AddNavMeshData(navigation);
            if (!instance.valid) return;
            lighthouseTrail = NavMesh.AddLink(new NavMeshLinkData
            {
                startPosition = TrailFrom, endPosition = TrailTo, width = .4f, bidirectional = true, costModifier = -1f,
                area = SeamArea
            });
            islandCats = CatWander.SpawnOnIsland(gameObject.scene);
        }

        private void OnDisable()
        {
            if (islandCats != null)
            {
                islandCats.SetActive(false);
                Destroy(islandCats);
                islandCats = null;
            }
            if (NavMesh.IsLinkValid(lighthouseTrail))
                NavMesh.RemoveLink(lighthouseTrail);
            if (instance.valid)
                instance.Remove();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.15f, 0.85f, 1f, 0.8f);
            foreach (Transform group in transform)
            foreach (Transform point in group)
                Gizmos.DrawWireSphere(point.position + Vector3.up * 0.15f, 0.23f);
        }
    }
}
