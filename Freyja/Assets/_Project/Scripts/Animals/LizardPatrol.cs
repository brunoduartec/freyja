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

        // Longe o bastante para o jogador não ver o lagarto sumir ou surgir.
        private const float UnseenDistance = 22f;
        private const float RestSeconds = 4f;
        private Transform watcher;
        private Vector3 refuge;
        private Vector3[] refugeStops;
        private bool arrived;

        private Transform home;

        private Vector3[] Stops => refugeStops ?? stops;

        internal Animator Model => animator;

        /// <summary>Sobe no ombro de alguém: para de andar e acompanha o corpo (spec 236).</summary>
        internal void Ride(Animator host)
        {
            enabled = false;
            agent.enabled = false;
            home = transform.parent;
            ShoulderPerch.Attach(host, transform);
        }

        /// <summary>Volta ao chão, no lugar dado.</summary>
        internal void Dismount(Vector3 place)
        {
            transform.SetParent(home, true);
            transform.localScale = Vector3.one;
            transform.SetPositionAndRotation(place, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            agent.enabled = true;
            agent.Warp(place);
            enabled = true;
        }

        /// <summary>Surge num lugar, já no chão.</summary>
        internal void Appear(Vector3 place)
        {
            if (NavMesh.SamplePosition(place, out NavMeshHit hit, 3f, new NavMeshQueryFilter
                { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask })) place = hit.position;
            agent.Warp(place);
            previousPosition = transform.position;
        }

        /// <summary>Troca a volta pela ilha por um passeio curto em torno de <paramref name="place"/> (spec 232).</summary>
        public void StayNear(Vector3 place, float radius, Transform player)
        {
            var found = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i < 6; i++)
            {
                Vector3 point = place + Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward * radius;
                if (NavMesh.SamplePosition(point, out NavMeshHit hit, .4f, new NavMeshQueryFilter
                    { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask })) found.Add(hit.position);
            }
            if (found.Count < 2) return;
            refuge = place;
            refugeStops = found.ToArray();
            watcher = player;
            arrived = false;
            Restart();
        }

        /// <summary>Volta ao passeio pela ilha.</summary>
        public void Roam()
        {
            if (refugeStops == null) return;
            refugeStops = null;
            Restart();
        }

        private void Restart()
        {
            nextStop = 0;
            travelling = false;
            retryAt = 0f;
            if (agent != null && agent.isOnNavMesh) agent.ResetPath();
        }

        // Ele anda a 0,36 m/s e levaria minutos: atravessa a ilha quando ninguém está olhando.
        private void ReachRefuge()
        {
            if (arrived) return;
            if ((transform.position - refuge).sqrMagnitude < 9f) arrived = true;
            else if (watcher == null || (Far(transform.position) && Far(refuge)))
            {
                agent.Warp(refugeStops[0]);
                previousPosition = transform.position;
                travelling = false;
                arrived = true;
            }
        }

        private bool Far(Vector3 point) => (watcher.position - point).sqrMagnitude > UnseenDistance * UnseenDistance;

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

            if (refugeStops != null) ReachRefuge();
            if (travelling && !agent.pathPending)
            {
                if (agent.pathStatus != NavMeshPathStatus.PathComplete)
                {
                    travelling = false;
                    retryAt = Time.time + 1f;
                }
                else if (agent.remainingDistance <= agent.stoppingDistance)
                {
                    nextStop = (nextStop + 1) % Stops.Length;
                    travelling = false;
                    if (refugeStops != null) retryAt = Time.time + RestSeconds;
                }
            }

            if (!travelling && Time.time >= retryAt)
            {
                travelling = agent.SetDestination(Stops[nextStop]);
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
