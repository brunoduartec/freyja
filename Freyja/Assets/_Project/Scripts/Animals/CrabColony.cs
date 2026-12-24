using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Freyja.Prototype
{
    /// <summary>
    /// Caranguejos da praia (spec 243). Fazem parte da ilha: estão lá antes, durante e depois da missão.
    /// </summary>
    public sealed class CrabColony : MonoBehaviour
    {
        [SerializeField] private ShoreCrab crab;
        [SerializeField, Min(1)] private int count = 9;
        [Tooltip("Trecho da praia, em X e Z do mundo.")]
        [SerializeField] private Rect shore = Rect.MinMaxRect(399f, -43f, 437f, -29f);
        [Tooltip("Abaixo desta altura a areia está molhada.")]
        [SerializeField] private float dryHeight = 1.4f;
        [SerializeField, Min(0f)] private float spacing = 3.5f;
        [Tooltip("Menor e maior tempo à mostra, em segundos.")]
        [SerializeField] private Vector2 exposedSeconds = new Vector2(5f, 9f);
        [Tooltip("Menor e maior tempo enterrado, em segundos.")]
        [SerializeField] private Vector2 buriedSeconds = new Vector2(2.5f, 5f);

        private readonly List<ShoreCrab> crabs = new List<ShoreCrab>();
        private readonly List<Vector3> spots = new List<Vector3>();
        private Terrain terrain;

        internal IReadOnlyList<ShoreCrab> Crabs => crabs;
        internal Vector3 Center => new Vector3(shore.center.x, 0f, shore.center.y);
        /// <summary>O ciclo espera junto com o cronômetro quando um menu abre no meio da tentativa.</summary>
        internal bool Paused { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= AddToIsland;
            SceneManager.sceneLoaded += AddToIsland;
        }

        private static void AddToIsland(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Ilha_Principal") return;
            var prefab = Resources.Load<CrabColony>("Animals/IslandCrabs");
            if (prefab == null) return;
            CrabColony colony = Instantiate(prefab);
            colony.name = "Caranguejos da costa";
            SceneManager.MoveGameObjectToScene(colony.gameObject, scene);
        }

        private void Start()
        {
            terrain = Terrain.activeTerrain;
            if (terrain == null) return;
            for (float x = shore.xMin; x <= shore.xMax; x++)
            for (float z = shore.yMin; z <= shore.yMax; z++)
            {
                var spot = new Vector3(x, 0f, z);
                if (IsShore(spot)) spots.Add(spot);
            }
            if (spots.Count == 0)
            {
                Debug.LogError("Nenhum ponto de areia livre para os caranguejos.", this);
                return;
            }
            for (int i = 0; i < count; i++)
            {
                ShoreCrab one = Instantiate(crab, transform);
                one.name = $"Caranguejo {i + 1}";
                // Ângulo de ouro: fases bem espalhadas com qualquer quantidade.
                one.Settle(this, new CrabCycle(243 + i, exposedSeconds, buriedSeconds, i * .381966f), FreeSpot());
                crabs.Add(one);
            }
        }

        /// <summary>Areia seca e livre, aonde o jogador também chega.</summary>
        internal bool IsShore(Vector3 point)
        {
            if (!shore.Contains(new Vector2(point.x, point.z))) return false;
            Ground(ref point);
            return point.y >= dryHeight && PlayerFootsteps.FindGround(terrain, point) == PlayerFootsteps.Ground.Areia &&
                NavMesh.SamplePosition(point, out NavMeshHit hit, .5f, NavMesh.AllAreas) &&
                new Vector2(hit.position.x - point.x, hit.position.z - point.z).sqrMagnitude < .04f;
        }

        /// <summary>Apoia o ponto na areia e devolve a direção para cima dela.</summary>
        internal Vector3 Ground(ref Vector3 point)
        {
            Vector3 origin = terrain.transform.position, size = terrain.terrainData.size;
            point.y = terrain.SampleHeight(point) + origin.y;
            return terrain.terrainData.GetInterpolatedNormal((point.x - origin.x) / size.x, (point.z - origin.z) / size.z);
        }

        /// <summary>O mais próximo que dá para pegar, ou nulo.</summary>
        internal ShoreCrab Nearest(Vector3 point, float reach)
        {
            ShoreCrab nearest = null;
            float lowest = reach * reach;
            foreach (ShoreCrab one in crabs)
            {
                if (!one.Catchable) continue;
                float distance = (one.transform.position - point).sqrMagnitude;
                if (distance > lowest) continue;
                lowest = distance;
                nearest = one;
            }
            return nearest;
        }

        /// <summary>Os que foram pegos voltam a aparecer em outros pontos da areia.</summary>
        internal void Regroup()
        {
            foreach (ShoreCrab one in crabs)
                if (one.Caught) one.Return(FreeSpot());
        }

        private Vector3 FreeSpot()
        {
            Vector3 best = spots[Random.Range(0, spots.Count)];
            float widest = -1f;
            for (int i = 0; i < 24 && widest < spacing; i++)
            {
                Vector3 spot = spots[Random.Range(0, spots.Count)];
                float gap = float.PositiveInfinity;
                foreach (ShoreCrab one in crabs)
                    if (!one.Caught)
                        gap = Mathf.Min(gap, Vector2.Distance(new Vector2(spot.x, spot.z),
                            new Vector2(one.transform.position.x, one.transform.position.z)));
                if (gap <= widest) continue;
                widest = gap;
                best = spot;
            }
            return best;
        }
    }
}
