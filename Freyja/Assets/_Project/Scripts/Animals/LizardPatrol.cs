using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Freyja.Prototype
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class LizardPatrol : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private AnimationClip walk;
        [SerializeField] private Vector3[] stops;
        [SerializeField, Min(0.01f)] private float strideLength = 0.18f;

        private NavMeshAgent agent;
        private PlayableGraph graph;
        private AnimationClipPlayable clip;
        private Vector3 previousPosition;
        private int nextStop;
        private float cycleDistance;
        private float retryAt;
        private bool travelling;

        private void OnEnable()
        {
            agent = GetComponent<NavMeshAgent>();
            if (animator == null || walk == null || stops == null || stops.Length < 2)
            {
                enabled = false;
                return;
            }

            graph = PlayableGraph.Create(nameof(LizardPatrol));
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            clip = AnimationClipPlayable.Create(graph, walk);
            AnimationPlayableOutput.Create(graph, "Walk", animator).SetSourcePlayable(clip);
            graph.Play();
            graph.Evaluate();
            previousPosition = transform.position;
        }

        private void OnDisable()
        {
            if (graph.IsValid())
                graph.Destroy();
            if (agent != null && agent.isOnNavMesh)
                agent.ResetPath();
            travelling = false;
        }

        private void Update()
        {
            if (!agent.isOnNavMesh)
                return;

            if (travelling && !agent.pathPending)
            {
                if (agent.pathStatus != NavMeshPathStatus.PathComplete)
                {
                    travelling = false;
                    retryAt = Time.time + 1f;
                }
                else if (agent.remainingDistance <= agent.stoppingDistance)
                {
                    nextStop = (nextStop + 1) % stops.Length;
                    travelling = false;
                }
            }

            if (!travelling && Time.time >= retryAt)
            {
                travelling = agent.SetDestination(stops[nextStop]);
                if (!travelling)
                    retryAt = Time.time + 1f;
            }

            Vector3 displacement = transform.position - previousPosition;
            previousPosition = transform.position;
            displacement.y = 0f;
            cycleDistance = Mathf.Repeat(cycleDistance + displacement.magnitude, strideLength);
            clip.SetTime(walk.length * cycleDistance / strideLength);
            graph.Evaluate();
        }
    }
}
