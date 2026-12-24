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

        /// <summary>Metros por ciclo do clipe, medidos no recuo das patas apoiadas.</summary>
        internal const float StrideLength = .131f;

        /// <summary>Sobe no ombro de alguém: para de andar e acompanha o corpo (spec 236).</summary>
        internal void Ride(Animator host)
        {
            goal = null;
            enabled = false;
            agent.enabled = false;
            home = transform.parent;
            ShoulderPerch.Attach(host, transform);
        }

        // Conduzido por uma missão (spec 243): corre em linha reta, fora da malha de navegação.
        private Vector3? goal;
        private float dash;
        private Quaternion gaze;

        internal bool Led => goal.HasValue;
        internal bool Arrived => goal is Vector3 place && Flat(place - transform.position).sqrMagnitude < .0025f;

        /// <summary>Corre até <paramref name="place"/> e fica lá até outra ordem.</summary>
        internal void Lead(Vector3 place, float speed)
        {
            if (agent.enabled) agent.enabled = false;
            goal = place;
            dash = speed;
            Vector3 way = Flat(place - transform.position);
            gaze = way.sqrMagnitude > .01f ? Quaternion.LookRotation(way) : transform.rotation;
        }

        /// <summary>Surge conduzido em <paramref name="place"/>, sem atravessar o caminho.</summary>
        internal void LeadFrom(Vector3 place)
        {
            Lead(place, 0f);
            transform.position = previousPosition = place;
        }

        internal void Gaze(Vector3 way)
        {
            way = Flat(way);
            if (way.sqrMagnitude > .001f) gaze = Quaternion.LookRotation(way);
        }

        /// <summary>Volta a andar sozinho.</summary>
        internal void Release()
        {
            if (!goal.HasValue) return;
            goal = null;
            agent.enabled = true;
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3f, new NavMeshQueryFilter
                { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask })) agent.Warp(hit.position);
            Restart();
        }

        private static Vector3 Flat(Vector3 way) => new Vector3(way.x, 0f, way.z);

        private void FollowLead(Vector3 place)
        {
            Vector3 next = Vector3.MoveTowards(transform.position, new Vector3(place.x, transform.position.y, place.z), dash * Time.deltaTime);
            next.y = Mathf.MoveTowards(next.y, Floor(next, out float height) ? height : place.y, Mathf.Max(1f, dash) * Time.deltaTime);
            transform.SetPositionAndRotation(next, Quaternion.RotateTowards(transform.rotation, gaze, 540f * Time.deltaTime));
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
            goal = null;
            agent.enabled = true;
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

            if (!fitted)
            {
                fitted = true;
                modelPlace = animator.transform.localPosition;
                modelTurn = animator.transform.localRotation;
            }
            previousYaw = transform.eulerAngles.y;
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
            // No ombro ou numa cena, o modelo volta ao encaixe original.
            pitch = lift = 0f;
            if (fitted) Settle();
        }

        private void Update()
        {
            if (goal is Vector3 led) FollowLead(led);
            else if (agent.isOnNavMesh) Wander();
            else return;

            Vector3 displacement = transform.position - previousPosition;
            previousPosition = transform.position;
            displacement.y = 0f;
            // Girar no lugar também gasta passos: as patas ficam a uns 12 cm do centro.
            float turned = Mathf.Abs(Mathf.DeltaAngle(previousYaw, transform.eulerAngles.y)) * Mathf.Deg2Rad * .12f;
            previousYaw = transform.eulerAngles.y;
            cycleDistance = Mathf.Repeat(cycleDistance + Mathf.Max(displacement.magnitude, turned), StrideLength);
            clip.SetTime(walk.length * cycleDistance / StrideLength);
            graph.Evaluate();
            FollowGround();
        }

        private void Wander()
        {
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
        }

        private const float HalfBody = .16f;
        private float previousYaw;
        private Vector3 modelPlace;
        private Quaternion modelTurn;
        private float pitch, lift;
        private bool fitted;

        // A malha de navegação passa por cima ou por baixo do chão visível: o corpo assenta nele e acompanha a ladeira.
        private void FollowGround()
        {
            Vector3 ahead = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized * HalfBody;
            bool front = Floor(transform.position + ahead, out float high), back = Floor(transform.position - ahead, out float low);
            float slope = 0f, height = 0f;
            if (front && back && Mathf.Abs(high - low) < .2f)
            {
                slope = -Mathf.Atan2(high - low, 2f * HalfBody) * Mathf.Rad2Deg;
                height = Mathf.Clamp((high + low) * .5f - transform.position.y, -.12f, .12f);
            }
            float ease = 1f - Mathf.Exp(-10f * Time.deltaTime);
            pitch = Mathf.Lerp(pitch, slope, ease);
            lift = Mathf.Lerp(lift, height, ease);
            Settle();
        }

        private void Settle()
        {
            if (animator == null || animator.transform == transform) return;
            animator.transform.SetLocalPositionAndRotation(modelPlace + Vector3.up * lift, Quaternion.Euler(pitch, 0f, 0f) * modelTurn);
        }

        private static readonly RaycastHit[] hits = new RaycastHit[8];

        private bool Floor(Vector3 point, out float height)
        {
            height = 0f;
            float best = .3f;
            int count = Physics.RaycastNonAlloc(point + Vector3.up * .4f, Vector3.down, hits, .8f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                float gap = Mathf.Abs(hits[i].point.y - transform.position.y);
                if (gap >= best || hits[i].collider.GetComponentInParent<Animator>() != null) continue;
                best = gap;
                height = hits[i].point.y;
            }
            return best < .3f;
        }
    }
}
