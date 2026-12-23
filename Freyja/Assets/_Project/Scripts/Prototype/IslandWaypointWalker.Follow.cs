using UnityEngine;
using UnityEngine.AI;

namespace Freyja.Prototype
{
    // Modo de seguir (spec 244): outro componente manda o destino a cada passo, sem rota de rotina.
    public sealed partial class IslandWaypointWalker
    {
        private const float FollowAcceleration = 24f, FollowTurn = 620f;
        private float routineSpeed, routineAcceleration, routineTurn;
        private int routinePriority, routineAreas;
        private bool routineBraking, routineSeams;

        internal bool Following { get; private set; }

        /// <param name="priority">Quem tem número maior desvia mais dos outros.</param>
        internal void BeginFollowing(int priority)
        {
            EnsureNavigationComponentsInitialized();
            if (Following || agent == null) return;
            Stop();
            routineSpeed = agent.speed;
            routineAcceleration = agent.acceleration;
            routineTurn = agent.angularSpeed;
            routinePriority = agent.avoidancePriority;
            routineBraking = agent.autoBraking;
            routineAreas = agent.areaMask;
            routineSeams = agent.autoTraverseOffMeshLink;
            agent.areaMask |= 1 << IslandWaypointNetwork.SeamArea;
            agent.autoTraverseOffMeshLink = true;
            agent.acceleration = FollowAcceleration;
            agent.angularSpeed = FollowTurn;
            agent.avoidancePriority = priority;
            Following = true;
        }

        internal void EndFollowing()
        {
            if (!Following) return;
            Following = false;
            EndPassage(this);
            if (agent != null)
            {
                agent.speed = routineSpeed;
                agent.acceleration = routineAcceleration;
                agent.angularSpeed = routineTurn;
                agent.avoidancePriority = routinePriority;
                agent.autoBraking = routineBraking;
                agent.areaMask = routineAreas;
                agent.autoTraverseOffMeshLink = routineSeams;
            }
            StopAgent();
        }

        /// <param name="brake">Freia ao chegar. Atrás de quem anda, frear deixaria o passo aos trancos.</param>
        internal bool Steer(Vector3 point, float speed, bool brake)
        {
            // Dar passagem a outro morador vem primeiro.
            if (!Following || passage != null || !TakeAgent()) return false;
            agent.speed = speed;
            agent.autoBraking = brake;
            agent.isStopped = false;
            if (agent.pathPending || agent.hasPath && (agent.destination - point).sqrMagnitude < .01f) return true;
            return agent.SetDestination(point);
        }

        internal void Halt()
        {
            if (!Following || passage != null || agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            if (agent.hasPath || agent.pathPending) agent.ResetPath();
        }

        internal bool PlaceAt(Vector3 point, Quaternion rotation)
        {
            if (!Following) return false;
            EndPassage(this);
            if (!TakeAgent() || !agent.Warp(point)) return false;
            transform.rotation = rotation;
            return true;
        }

        private bool TakeAgent()
        {
            if (agent == null || !agent.gameObject.activeInHierarchy) return false;
            if (!agent.enabled)
            {
                stationaryObstacle.enabled = false;
                agent.enabled = true;
            }
            if (agent.isOnNavMesh) return true;
            return NavMesh.SamplePosition(transform.position, out NavMeshHit ground, 1.5f, agent.areaMask) &&
                agent.Warp(ground.position);
        }
    }
}
