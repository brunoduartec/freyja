using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace Freyja.Prototype
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class CatWander : MonoBehaviour
    {
        internal const string Salim = "Salim";
        internal const string Rute = "Rute";
        internal const string Tonho = "Tonho";
        internal const string Tina = "Tina";

        private static readonly (string Name, Vector3 Position)[] StartingAreas =
        {
            (Salim, new Vector3(400f, 7.2f, -6f)),
            (Rute, new Vector3(407f, 4.2f, -19f)),
            (Tonho, new Vector3(394f, 13.7f, 14f)),
            (Tina, new Vector3(374f, 2f, -37f))
        };

        [SerializeField] private Animator animator;
        [SerializeField] private SkinnedMeshRenderer coatRenderer;
        [SerializeField] private Material[] coats;
        [SerializeField] private AnimationClip idle;
        [SerializeField] private AnimationClip walk;

        private NavMeshAgent agent;
        private NavMeshPath path;
        private Vector3 home;
        private Vector3 previousPosition;
        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private AnimationClipPlayable walkPlayable;
        private float distanceInCycle;
        private float walkWeight;
        private float nextDecision;
        private float travelDeadline;
        private bool travelling;

        internal static GameObject SpawnOnIsland(Scene scene)
        {
            if (scene.name != "Ilha_Principal")
                return null;

            var template = Resources.Load<CatWander>("Animals/IslandCat");
            if (template == null)
                return null;

            var group = new GameObject("Gatos da ilha");
            SceneManager.MoveGameObjectToScene(group, scene);
            var filter = new NavMeshQueryFilter
            {
                agentTypeID = template.GetComponent<NavMeshAgent>().agentTypeID,
                areaMask = NavMesh.AllAreas
            };

            for (int i = 0; i < StartingAreas.Length; i++)
            {
                var area = StartingAreas[i];
                if (!NavMesh.SamplePosition(area.Position, out var spawn, 4f, filter))
                    continue;

                var cat = Instantiate(template, spawn.position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), group.transform);
                cat.name = area.Name;
                cat.coatRenderer.sharedMaterial = cat.coats[i];
            }

            return group;
        }

        /// <summary>Só o corpo e os clipes de um gato, para cenas fora do NavMesh da ilha (abertura, 248).</summary>
        internal static Animator Figure(Transform parent, int coat, out AnimationClip idle, out AnimationClip walk)
        {
            idle = walk = null;
            var template = Resources.Load<CatWander>("Animals/IslandCat");
            if (template == null)
                return null;

            idle = template.idle;
            walk = template.walk;
            var body = Instantiate(template.animator, parent);
            body.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            body.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial = template.coats[coat];
            return body;
        }

        private void OnEnable()
        {
            agent = GetComponent<NavMeshAgent>();
            path = new NavMeshPath();
            home = previousPosition = transform.position;
            nextDecision = Time.time + Random.Range(0.15f, 1.5f);

            graph = PlayableGraph.Create(nameof(CatWander));
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            graph.Connect(AnimationClipPlayable.Create(graph, idle), 0, mixer, 0);
            walkPlayable = AnimationClipPlayable.Create(graph, walk);
            graph.Connect(walkPlayable, 0, mixer, 1);
            mixer.SetInputWeight(0, 1f);
            AnimationPlayableOutput.Create(graph, "Cat locomotion", animator).SetSourcePlayable(mixer);
            graph.Play();
            graph.Evaluate();
        }

        private void OnDisable()
        {
            if (graph.IsValid())
                graph.Destroy();
            travelling = false;
            walkWeight = distanceInCycle = 0f;
        }

        private void Update()
        {
            if (!agent.isOnNavMesh)
                return;

            if (travelling && agent.pathPending)
                return;

            if (travelling && (agent.pathStatus != NavMeshPathStatus.PathComplete ||
                               agent.remainingDistance <= agent.stoppingDistance ||
                               Time.time >= travelDeadline))
            {
                agent.ResetPath();
                travelling = false;
                nextDecision = Time.time + Random.Range(0.7f, 3.4f);
            }

            if (!travelling && Time.time >= nextDecision)
            {
                travelling = PickDestination();
                nextDecision = Time.time + 0.75f;
            }

            Vector3 displacement = transform.position - previousPosition;
            previousPosition = transform.position;
            displacement.y = 0f;
            const float strideLength = 0.16f;
            distanceInCycle = Mathf.Repeat(distanceInCycle + displacement.magnitude, strideLength);
            float targetWeight = Mathf.Clamp01(agent.velocity.magnitude / 0.2f);
            walkWeight = Mathf.MoveTowards(walkWeight, targetWeight, Time.deltaTime * 6f);
            walkPlayable.SetTime(walk.length * distanceInCycle / strideLength);
            mixer.SetInputWeight(0, 1f - walkWeight);
            mixer.SetInputWeight(1, walkWeight);
            graph.Evaluate();
        }

        /// <summary>Para, vira para quem faz carinho e fica um pouco.</summary>
        internal void Pet(Vector3 hand, float seconds)
        {
            if (agent != null && agent.isOnNavMesh) agent.ResetPath();
            travelling = false;
            nextDecision = Time.time + seconds;
            Vector3 way = hand - transform.position;
            way.y = 0f;
            if (way.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(way);
        }

        private bool PickDestination()
        {
            const float radius = 7f;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            for (int i = 0; i < 10; i++)
            {
                Vector2 offset = Random.insideUnitCircle * radius;
                Vector3 candidate = home + new Vector3(offset.x, 0f, offset.y);
                if (!NavMesh.SamplePosition(candidate, out var hit, 1.25f, filter) ||
                    (hit.position - transform.position).sqrMagnitude < 1.7f ||
                    !agent.CalculatePath(hit.position, path) ||
                    path.status != NavMeshPathStatus.PathComplete)
                    continue;

                Vector3[] corners = path.corners;
                float distance = 0f;
                for (int j = 1; j < corners.Length; j++)
                    distance += Vector3.Distance(corners[j - 1], corners[j]);
                if (distance > 9f)
                    continue;

                travelDeadline = Time.time + distance / agent.speed + 5f;
                return agent.SetPath(path);
            }

            return false;
        }
    }
}
