using Freyja.NpcScheduling.Unity;
using UnityEngine;
using UnityEngine.AI;

namespace Freyja.Prototype
{
    /// <summary>
    /// O menino atrás dos caranguejos (spec 243). A rotina o leva à praia; dali em diante ele corre de um para outro
    /// até ela o chamar de volta. Os bichos não reagem e ele nunca pega nenhum.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CrabChaser : MonoBehaviour
    {
        private const float TakeOverDistance = 5f;
        private const float ChaseSpeed = 2.7f;
        private const float SightRadius = 11f;
        private const float StopShort = .55f;

        private NpcActivityController routine;
        private IslandWaypointWalker walker;
        private NavMeshAgent agent;
        private CrabColony colony;
        private CaisSessionController session;
        private Transform target;
        private ShoreCrab prey;
        private string place;
        private float routineSpeed, wait;
        private bool chasing, moving;

        /// <summary>Está na praia, e não a caminho dela.</summary>
        internal bool OnShore => chasing;

        internal void Init(NpcActivityController owner, CrabColony crabs, CaisSessionController controller, string placeId)
        {
            routine = owner;
            colony = crabs;
            session = controller;
            place = placeId;
            walker = GetComponent<IslandWaypointWalker>();
            agent = GetComponent<NavMeshAgent>();
            target = new GameObject("Alvo de " + name).transform;
            target.SetParent(transform.parent, false);
        }

        private bool Sent => routine.CurrentIntent != null && routine.CurrentIntent.TargetId == place;

        private void Update()
        {
            if (routine == null || walker == null || agent == null || colony == null) return;
            if (!Sent)
            {
                // A rotina já o levou para outro lugar: a caminhada em curso é dela.
                if (chasing) Release();
                return;
            }
            if (session.IsModalOpen || colony.Paused)
            {
                if (moving) walker.Stop();
                moving = false;
                wait = Mathf.Max(wait, .4f);
                return;
            }
            if (!chasing)
            {
                if (!Arrived) return;
                routine.CancelExternal("crabs");
                routineSpeed = agent.speed;
                agent.speed = ChaseSpeed;
                chasing = true;
                moving = false;
                wait = .3f;
                return;
            }
            Chase();
        }

        private bool Arrived
        {
            get
            {
                foreach (ShoreCrab crab in colony.Crabs)
                    if (Flat(crab.transform.position - transform.position) <= TakeOverDistance) return true;
                return false;
            }
        }

        private void Chase()
        {
            if (moving)
            {
                if (walker.MoveStatus == WaypointMoveStatus.Running) return;
                moving = false;
                // Chegou tarde: fica olhando a areia antes de escolher outro.
                wait = Random.Range(.7f, 1.7f);
            }
            if (prey != null) Face(prey.transform.position);
            wait -= Time.deltaTime;
            if (wait > 0f) return;
            prey = Choose();
            if (prey == null)
            {
                wait = .5f;
                return;
            }
            Vector3 toward = prey.transform.position - transform.position;
            toward.y = 0f;
            Vector3 spot = prey.transform.position - toward.normalized * Mathf.Min(StopShort, toward.magnitude);
            if (!NavMesh.SamplePosition(spot, out NavMeshHit hit, 1f, NavMesh.AllAreas))
            {
                wait = .5f;
                return;
            }
            target.position = hit.position;
            moving = walker.TryMoveTo(target);
            if (!moving) wait = .5f;
        }

        // Um qualquer dos que estão à vista, menos o da vez anterior: ele muda de ideia o tempo todo.
        private ShoreCrab Choose()
        {
            ShoreCrab chosen = null;
            int seen = 0;
            foreach (ShoreCrab crab in colony.Crabs)
            {
                if (crab == prey || !crab.Catchable || Flat(crab.transform.position - transform.position) > SightRadius) continue;
                if (Random.Range(0, ++seen) == 0) chosen = crab;
            }
            return chosen;
        }

        private void Face(Vector3 point)
        {
            Vector3 toward = point - transform.position;
            toward.y = 0f;
            if (toward.sqrMagnitude < .01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toward), 320f * Time.deltaTime);
        }

        private void Release()
        {
            chasing = moving = false;
            prey = null;
            agent.speed = routineSpeed;
        }

        private static float Flat(Vector3 offset) => new Vector2(offset.x, offset.z).magnitude;

        private void OnDisable()
        {
            if (chasing && agent != null) Release();
        }

        private void OnDestroy()
        {
            if (target != null) Destroy(target.gameObject);
        }
    }
}
