using Freyja.NpcScheduling.Unity;
using UnityEngine;
using UnityEngine.AI;

namespace Freyja.Prototype
{
    public sealed partial class IslandWaypointWalker
    {
        private const float PassageDelay = 0.65f;
        private const float RefugeArrival = 0.06f;
        private const float RefugeMargin = 0.16f;
        private float nextPassageAttempt;
        private Passage passage;

        private sealed class Passage
        {
            public IslandWaypointWalker Winner;
            public IslandWaypointWalker Yielder;
            public Vector3 Refuge;
            public Vector3[] WinnerRoute;
            public float PassedDistance;
            public float PreviousStoppingDistance;
            public Vector3 LastRetreatPosition;
            public float RetreatStillSeconds;
            public bool ReachedRefuge;
        }

        private bool CanStepAside()
        {
            return !stepping && (!TryGetComponent<NpcUnityActivityPorts>(out var ports) || !ports.HoldsSmartObject) &&
                (!TryGetComponent<NpcAnimationDriver>(out var animation) || !animation.IsPerformingAction);
        }

        private bool TryGiveWay()
        {
            Vector3[] route = agent.path.corners;
            IslandWaypointWalker blocker = null;
            float nearest = float.PositiveInfinity;
            foreach (IslandWaypointWalker other in activeWalkers)
            {
                if (other == this || other.agent == null || other.passage != null ||
                    other.mineApproaching || other.mineWait > 0f) continue;

                float spacing = PassageSpacing(other);
                float separation = Flat(transform.position - other.transform.position).sqrMagnitude;
                if (Mathf.Abs(transform.position.y - other.transform.position.y) > 0.5f ||
                    separation > (spacing + 0.25f) * (spacing + 0.25f) ||
                    RouteClearance(other.transform.position, route, out _) >= spacing)
                    continue;

                if (separation < nearest || (separation == nearest && ComesBefore(other, blocker)))
                {
                    blocker = other;
                    nearest = separation;
                }
            }

            if (blocker == null) return false;
            if (!blocker.IsWalking)
                return TryStartPassage(blocker, route);

            Vector3[] otherRoute = blocker.PathCorners;
            if (RouteClearance(transform.position, otherRoute, out _) >= PassageSpacing(blocker))
                return false;
            return ComesBefore(this, blocker)
                ? TryStartPassage(blocker, route) || blocker.TryStartPassage(this, otherRoute)
                : blocker.TryStartPassage(this, otherRoute) || TryStartPassage(blocker, route);
        }

        private static bool ComesBefore(IslandWaypointWalker first, IslandWaypointWalker second)
        {
            int byName = string.CompareOrdinal(first.name, second.name);
            return byName < 0 || (byName == 0 && first.GetInstanceID() < second.GetInstanceID());
        }

        private float PassageSpacing(IslandWaypointWalker other)
        {
            return Mathf.Max(agent.radius, stationaryObstacle.radius) +
                Mathf.Max(other.agent.radius, other.stationaryObstacle.radius);
        }

        private bool TryStartPassage(IslandWaypointWalker yielder, Vector3[] route)
        {
            if (!yielder.CanStepAside() || !agent.enabled || !agent.isOnNavMesh || route.Length < 2 ||
                !NavMesh.SamplePosition(yielder.transform.position, out var start, 0.15f, yielder.agent.areaMask))
                return false;

            var retreatPath = new NavMeshPath();
            float spacing = PassageSpacing(yielder);
            Vector3 origin = start.position;
            Vector3 stoppedAt = transform.position;
            float retreatClearance = Mathf.Min(Flat(stoppedAt - origin).magnitude, spacing) - 0.005f;
            RouteClearance(origin, route, out float blockerDistance);

            // Seek the nearest pocket reachable by the yielder, with room along the winner's
            // route and a retreat path that does not cut through the waiting character.
            for (float radius = 0.75f; radius <= 7f; radius += 0.5f)
            {
                for (int direction = 0; direction < 16; direction++)
                {
                    float angle = direction * Mathf.PI / 8f;
                    Vector3 sample = origin + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                    if (!NavMesh.SamplePosition(sample, out var hit, 0.25f, yielder.agent.areaMask) ||
                        RouteClearance(hit.position, route, out float refugeDistance) < spacing + RefugeMargin ||
                        yielder.IsArrivalOccupied(hit.position, planning: false) ||
                        !NavMesh.CalculatePath(origin, hit.position, yielder.agent.areaMask, retreatPath) ||
                        retreatPath.status != NavMeshPathStatus.PathComplete)
                        continue;

                    Vector3[] retreat = retreatPath.corners;
                    if (RouteClearance(stoppedAt, retreat, out _) < retreatClearance ||
                        RouteDistance(retreat) > radius + 1.5f)
                        continue;

                    return BeginPassage(yielder, hit.position, retreatPath, route,
                        Mathf.Max(blockerDistance, refugeDistance) + spacing);
                }
            }
            return false;
        }

        private bool BeginPassage(IslandWaypointWalker yielder, Vector3 refuge, NavMeshPath retreat, Vector3[] route, float passedDistance)
        {
            bool wasEnabled = yielder.agent.enabled;
            yielder.stationaryObstacle.enabled = false;
            yielder.agent.enabled = true;
            if (!yielder.agent.isOnNavMesh || !yielder.agent.SetPath(retreat))
            {
                if (!wasEnabled) yielder.StopAgent();
                return false;
            }

            passage = new Passage
            {
                Winner = this,
                Yielder = yielder,
                Refuge = refuge,
                WinnerRoute = route,
                PassedDistance = passedDistance,
                PreviousStoppingDistance = yielder.agent.stoppingDistance,
                LastRetreatPosition = yielder.transform.position,
            };
            yielder.passage = passage;
            yielder.agent.stoppingDistance = 0f;
            yielder.agent.isStopped = false;
            agent.isStopped = true;
            return true;
        }

        private bool UpdatePassage()
        {
            if (passage == null) return false;
            Passage current = passage;
            float deltaTime = Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f;
            IslandWaypointWalker yielder = current.Yielder;
            if (!yielder.CanStepAside() || !agent.enabled || !agent.isOnNavMesh ||
                (destination == null && IsWalking))
            {
                EndPassage(null);
                return false;
            }

            if (current.Winner == this && current.ReachedRefuge)
            {
                RouteClearance(transform.position, current.WinnerRoute, out float progress);
                if (progress >= current.PassedDistance) EndPassage(null);
                return false;
            }

            if (IsWalking) elapsedSeconds += deltaTime;
            if (yielder != this) return true;

            Vector3 velocity = agent.velocity;
            movementDirection = velocity.sqrMagnitude > 0.0025f ? velocity.normalized : Vector3.zero;
            SetWalkingAnimation(velocity.sqrMagnitude > 0.01f);
            if (current.ReachedRefuge) return true;

            if ((transform.position - current.Refuge).sqrMagnitude <= RefugeArrival * RefugeArrival)
            {
                agent.isStopped = true;
                current.ReachedRefuge = true;
                current.Winner.agent.isStopped = false;
                current.Winner.ResetPassageProgress();
            }
            else if ((transform.position - current.LastRetreatPosition).sqrMagnitude >=
                progressDistanceEpsilon * progressDistanceEpsilon)
            {
                current.LastRetreatPosition = transform.position;
                current.RetreatStillSeconds = 0f;
            }
            else if ((current.RetreatStillSeconds += deltaTime) >= noProgressTimeout)
            {
                // Let the ordinary progress watchdog handle this failed retreat.
                EndPassage(null);
                current.Winner.noProgressSeconds = current.Winner.noProgressTimeout;
                current.Winner.nextPassageAttempt = float.PositiveInfinity;
            }

            return true;
        }

        private void EndPassage(IslandWaypointWalker interrupted)
        {
            Passage current = passage;
            if (current == null) return;
            IslandWaypointWalker winner = current.Winner;
            IslandWaypointWalker yielder = current.Yielder;
            winner.passage = null;
            yielder.passage = null;
            yielder.agent.stoppingDistance = current.PreviousStoppingDistance;

            if (winner != interrupted && winner.agent.enabled && winner.agent.isOnNavMesh)
            {
                winner.agent.isStopped = false;
                winner.ResetPassageProgress();
            }
            if (yielder == interrupted) return;
            if (!yielder.IsWalking)
                yielder.StopAgent();
            else if (yielder.agent.enabled && yielder.agent.isOnNavMesh &&
                yielder.agent.CalculatePath(yielder.effectivePosition, yielder.path) &&
                yielder.path.status == NavMeshPathStatus.PathComplete && yielder.agent.SetPath(yielder.path))
            {
                yielder.agent.isStopped = false;
                yielder.ResetPassageProgress();
            }
            else
                yielder.FinishMove(WaypointMoveStatus.Failed, "path_invalid_after_yield");
        }

        private void ResetPassageProgress()
        {
            noProgressSeconds = 0f;
            nextPassageAttempt = PassageDelay;
            lastRemainingDistance = agent.remainingDistance;
            lastPosition = transform.position;
        }

        private static float RouteClearance(Vector3 point, Vector3[] route, out float progress)
        {
            float nearestSquared = float.PositiveInfinity;
            float traveled = 0f;
            progress = 0f;
            for (int i = 1; i < route.Length; i++)
            {
                Vector3 segment = Flat(route[i] - route[i - 1]);
                Vector3 offset = Flat(point - route[i - 1]);
                float fraction = segment.sqrMagnitude > 0f
                    ? Mathf.Clamp01(Vector3.Dot(offset, segment) / segment.sqrMagnitude) : 0f;
                float height = Mathf.Lerp(route[i - 1].y, route[i].y, fraction);
                float distanceSquared = (offset - segment * fraction).sqrMagnitude;
                float length = segment.magnitude;
                if (Mathf.Abs(point.y - height) < 0.75f && distanceSquared < nearestSquared)
                {
                    nearestSquared = distanceSquared;
                    progress = traveled + fraction * length;
                }
                traveled += length;
            }
            return Mathf.Sqrt(nearestSquared);
        }

        private static float RouteDistance(Vector3[] route)
        {
            float distance = 0f;
            for (int i = 1; i < route.Length; i++)
                distance += Vector3.Distance(route[i - 1], route[i]);
            return distance;
        }

        private static Vector3 Flat(Vector3 point) => new Vector3(point.x, 0f, point.z);
    }
}
