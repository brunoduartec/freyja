using System;
using UnityEngine;
using UnityEngine.AI;

namespace Freyja.Prototype
{
    internal sealed class PolicePatrol
    {
        internal enum Mode { Patrol, Question, Suspect, Chase, Search, Recovery }

        private const float Walk = 1.65f, Run = 4.45f, PairReach = 3.2f;
        private const float ReplanSeconds = .35f;
        private const int School = 3;
        private static readonly Vector3[] Stops =
        {
            new(369f, 1.6f, -41.5f), // Armazém do cais
            new(395f, 7f, -10.45f), // Subida para o largo
            new(401.75f, 7f, -9.55f), // Curva livre até a rua da escola
            new(407.5f, 7f, -4.5f), // Rua da escola
            new(401.75f, 7f, -9.55f),
            new(395f, 7f, -10.45f)
        };

        private readonly Officer first, second;
        private readonly Transform player;
        private readonly Action<Vector3> recover;
        private readonly PoliceSight sight;
        private readonly PoliceRefuge refuge = new();
        private readonly PoliceHud hud = new();
        private readonly Alert alert = new();
        private readonly GrutaDaMina mine;
        private Transform[] witnesses = Array.Empty<Transform>();
        private Transform witness;
        private Vector3 questionFacing;
        private int next, detour;
        private float wait, replan, blocked;
        private bool disposed, paused, planned, detectingSecond, takingDetour;

        internal bool Chasing => alert.Current is Mode.Chase or Mode.Search;
        internal Func<bool> Quiet { private get; set; }

        internal PolicePatrol(HotelActor first, HotelActor second, Transform player, Action<Vector3> recover)
        {
            this.first = new Officer(first);
            this.second = new Officer(second);
            this.player = player;
            this.recover = recover;
            sight = new PoliceSight(player, first.transform, second.transform);
            mine = UnityEngine.Object.FindFirstObjectByType<GrutaDaMina>();
            ResetDay();
        }

        internal void SetHouseAccess(Func<string, bool> isOpen) => refuge.IsOpen = isOpen;

        internal void SetWitnesses(params Transform[] possible) => witnesses = possible;

        internal void ResetDay()
        {
            if (disposed) return;
            ResetRoute();
            alert.Reset(3f);
            first.Place(PoliceDock.Lead, PoliceDock.Second, Stops[0]);
            second.Place(PoliceDock.Second, PoliceDock.Lead, Stops[0]);
        }

        internal void Tick(float dt)
        {
            if (disposed) return;
            if (dt <= 0f)
            {
                if (!paused) { first.Actor.Rate(0f); second.Actor.Rate(0f); }
                paused = true;
                return;
            }
            paused = false;
            Vector3 feet = player.position;
            BuildingReveal building = BuildingReveal.At(feet);
            refuge.Remember(feet, building);
            bool hidden = refuge.Shelters(building) || InMine(feet);
            Mode before = alert.Current;
            bool seenFirst = !hidden && sight.Sees(first.Actor.transform, feet);
            bool seenSecond = !hidden && sight.Sees(second.Actor.transform, feet);
            if (before != Mode.Suspect) detectingSecond = !seenFirst && seenSecond;
            bool reached = before == Mode.Chase && (seenFirst && sight.CanReach(first.Position, feet) ||
                seenSecond && sight.CanReach(second.Position, feet));
            if (alert.Step(dt, seenFirst || seenSecond, feet, reached))
            {
                Recover();
                return;
            }

            if (before != alert.Current)
            {
                detour = 0;
                replan = blocked = 0f;
                planned = takingDetour = false;
            }
            if (alert.Current == Mode.Suspect)
            {
                FacePair(alert.LastSeen, dt);
                return;
            }
            if (alert.Current == Mode.Question)
            {
                wait -= dt;
                FacePair(witness != null && witness.gameObject.activeInHierarchy ? witness.position : questionFacing, dt);
                if (wait <= 0f) Advance();
                return;
            }

            bool hunting = Chasing;
            Vector3 goal = hunting ? alert.LastSeen : Stops[next];
            replan -= dt;
            if (replan <= 0f && (!planned || hunting && !takingDetour))
            {
                planned = Plan(goal, hunting);
                replan = ReplanSeconds;
            }
            bool ran = alert.Current == Mode.Chase;
            if (planned)
            {
                float speed = ran ? Run : Walk;
                Vector3 a = first.Propose(speed * dt), b = second.Propose(speed * dt);
                if ((a - b).sqrMagnitude > PairReach * PairReach)
                {
                    float apart = (first.Position - second.Position).sqrMagnitude;
                    if ((a - second.Position).sqrMagnitude > apart) a = first.Position;
                    if ((first.Position - b).sqrMagnitude > apart) b = second.Position;
                }
                if (Allowed(first.Position, a) && Allowed(second.Position, b))
                {
                    float moved = (first.Position - a).sqrMagnitude + (second.Position - b).sqrMagnitude;
                    blocked = moved > .000001f ? 0f : blocked + dt;
                    bool audible = Quiet?.Invoke() != true;
                    first.Move(a, dt, feet, ran, audible);
                    second.Move(b, dt, feet, ran, audible);
                    if (first.Arrived && second.Arrived)
                    {
                        if (takingDetour)
                        {
                            takingDetour = false;
                            planned = false;
                            replan = 0f;
                            return;
                        }
                        if (alert.Current == Mode.Patrol)
                        {
                            if (next is 0 or School) BeginQuestion();
                            else Advance();
                        }
                        else if (hunting) FacePair(goal, dt);
                        return;
                    }
                }
                else
                {
                    planned = false;
                    blocked += dt;
                    FacePair(goal, dt);
                }
            }
            else
            {
                blocked += dt;
                FacePair(goal, dt);
            }

            // Recalcula para os dois antes de abandonar uma parada que ficou inacessível.
            if (blocked < 1.4f) return;
            planned = false;
            blocked = replan = 0;
            // O caminho calculado pode cortar uma quina ou separar os parceiros.
            takingDetour = ++detour <= 2;
            if (!takingDetour)
            {
                detour = 0;
                if (!hunting) Advance();
            }
        }

        private bool Plan(Vector3 requested, bool hunting)
        {
            if (takingDetour)
            {
                var middle = (first.Position + second.Position) * .5f;
                var side = Vector3.Cross(Vector3.up, CompanionTrail.Flat(requested - middle).normalized);
                if (PlanNear(middle + side * (detour == 1 ? 1.4f : -1.4f), .75f)) return true;
                takingDetour = false;
            }
            float radius = hunting ? 1.6f : 3f;
            if (PlanNear(requested, radius)) return true;
            // Desvio curto se a projeção cair do lado de dentro de uma porta ou de um muro.
            return PlanNear(requested + Vector3.right * radius, 1.2f) ||
                PlanNear(requested - Vector3.right * radius, 1.2f) ||
                PlanNear(requested + Vector3.forward * radius, 1.2f) ||
                PlanNear(requested - Vector3.forward * radius, 1.2f);
        }

        private bool PlanNear(Vector3 requested, float radius)
        {
            if (!PoliceRefuge.Ground(requested, radius, out var goal) || !Outside(goal)) return false;
            Vector3 offset = CompanionTrail.Flat(goal - first.Position);
            Vector3 along = offset.sqrMagnitude > .04f ? offset.normalized : first.Actor.transform.forward;
            if (!first.Plan(goal, 0f, Outside)) return false;
            Vector3 behind = goal - along * 1.35f;
            if (PoliceRefuge.Ground(behind, .8f, out var partnerGoal) && Outside(partnerGoal) &&
                second.Plan(partnerGoal, 0f, Outside)) return true;
            return second.Plan(goal, 1.25f, Outside);
        }

        private bool Allowed(Vector3 from, Vector3 to)
        {
            if ((from - to).sqrMagnitude < .000001f) return true;
            return Outside(to) && sight.Clear(from + Vector3.up * .65f, to + Vector3.up * .65f);
        }

        private bool InMine(Vector3 point) => mine != null && mine.limites.Contains(mine.transform.InverseTransformPoint(point));

        private bool Outside(Vector3 point) => BuildingReveal.At(point) == null && !InMine(point);

        private void BeginQuestion()
        {
            Vector3 middle = (first.Position + second.Position) * .5f;
            questionFacing = middle + first.Actor.transform.right * 2f;
            witness = null;
            float nearest = 5f * 5f;
            foreach (Transform candidate in witnesses)
            {
                if (candidate == null || !candidate.gameObject.activeInHierarchy || !Outside(candidate.position)) continue;
                float distance = (middle - candidate.position).sqrMagnitude;
                if (distance >= nearest ||
                    !sight.Clear(middle + Vector3.up * 1.5f, candidate.position + Vector3.up * 1.5f)) continue;
                nearest = distance;
                witness = candidate;
            }
            wait = 5f;
            alert.Question();
        }

        private void FacePair(Vector3 goal, float dt)
        {
            first.Face(goal, dt);
            second.Face(goal, dt);
        }

        private void Advance()
        {
            next = (next + 1) % Stops.Length;
            planned = takingDetour = false;
            detour = 0;
            replan = blocked = 0f;
            alert.ResumePatrol();
        }

        private void ResetRoute()
        {
            next = detour = 0;
            wait = replan = blocked = 0f;
            planned = detectingSecond = takingDetour = false;
            witness = null;
        }

        private void Recover()
        {
            Vector3 safe = refuge.Resolve();
            ResetRoute();
            // Durante a retomada, a dupla começa longe da saída do abrigo.
            if ((safe - PoliceDock.Lead).sqrMagnitude < (safe - Stops[School]).sqrMagnitude)
            {
                first.Place(Stops[School], Stops[School + 1], Stops[School + 1]);
                second.Place(Stops[School] - Vector3.right * 1.35f, Stops[School + 1], Stops[School + 1]);
                next = School + 1;
            }
            else
            {
                first.Place(PoliceDock.Lead, PoliceDock.Second, Stops[0]);
                second.Place(PoliceDock.Second, PoliceDock.Lead, Stops[0]);
            }
            recover(safe);
        }

        internal void LateTick(float dt)
        {
            if (disposed || paused || dt <= 0f) return;
            if (first.Actor.Body.isHuman) first.Actor.Watch(dt);
            if (second.Actor.Body.isHuman) second.Actor.Watch(dt);
            if (alert.Current != Mode.Suspect) return;
            HotelActor pointer = detectingSecond ? second.Actor : first.Actor;
            if (!pointer.Body.isHuman) return;
            var shoulder = pointer.Bone(HumanBodyBones.RightUpperArm);
            var wrist = pointer.Bone(HumanBodyBones.RightHand);
            if (shoulder == null || wrist == null) return;
            Vector3 towards = (alert.LastSeen + Vector3.up * 1.25f - shoulder.position).normalized;
            pointer.Reach(false, shoulder.position + towards * .64f, towards, pointer.transform.up,
                Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(alert.Elapsed / .22f)), 0f);
        }

        internal void Draw()
        {
            if (disposed || paused) return;
            Vector3 here = player.position;
            Vector3 nearby = (here - first.Position).sqrMagnitude <= (here - second.Position).sqrMagnitude
                ? first.Position : second.Position;
            hud.Draw(alert.Current, here, nearby);
        }

        internal void Dispose()
        {
            if (disposed) return;
            disposed = true;
            // A raiz da patrulha é dona das duas cópias e dos quepes.
        }

        internal sealed class Alert
        {
            internal const float WarningSeconds = 1.05f, SearchSeconds = 5f, RecoverySeconds = 4f;
            private Mode interrupted;
            internal Mode Current { get; private set; }
            internal Vector3 LastSeen { get; private set; }
            internal float Elapsed { get; private set; }
            private float grace;

            internal void Reset(float graceSeconds)
            {
                Current = Mode.Patrol;
                interrupted = Mode.Patrol;
                LastSeen = default;
                Elapsed = 0f;
                grace = graceSeconds;
            }

            internal void Question() => Current = Mode.Question;
            internal void ResumePatrol() => Current = Mode.Patrol;

            /// <returns>True só no quadro em que ocorre a captura.</returns>
            internal bool Step(float dt, bool visible, Vector3 feet, bool reached)
            {
                if (dt <= 0f) return false;
                grace = Mathf.Max(0f, grace - dt);
                if (grace > 0f) visible = false;
                Elapsed += dt;
                if (visible && Current != Mode.Recovery) LastSeen = feet;
                switch (Current)
                {
                    case Mode.Patrol:
                    case Mode.Question:
                        if (visible)
                        {
                            interrupted = Current;
                            MoveTo(Mode.Suspect);
                        }
                        break;
                    case Mode.Suspect:
                        if (!visible) MoveTo(interrupted);
                        else if (Elapsed >= WarningSeconds) MoveTo(Mode.Chase);
                        break;
                    case Mode.Chase:
                        if (!visible) MoveTo(Mode.Search);
                        else if (reached)
                        {
                            MoveTo(Mode.Recovery);
                            return true;
                        }
                        break;
                    case Mode.Search:
                        if (visible) MoveTo(Mode.Chase);
                        else if (Elapsed >= SearchSeconds) MoveTo(Mode.Patrol);
                        break;
                    case Mode.Recovery:
                        if (Elapsed >= RecoverySeconds) MoveTo(Mode.Patrol);
                        break;
                }
                return false;
            }

            private void MoveTo(Mode mode)
            {
                Current = mode;
                Elapsed = 0f;
            }
        }

        private sealed class Officer
        {
            public HotelActor Actor { get; }
            public Vector3 Position => Actor.transform.position;
            private readonly NavMeshPath path = new();
            private Vector3[] corners = Array.Empty<Vector3>();
            private int corner;
            private float heading, stride, stop;
            public bool Arrived => corner >= corners.Length ||
                corner == corners.Length - 1 && (Position - corners[corner]).sqrMagnitude <= (stop + .075f) * (stop + .075f);

            public Officer(HotelActor actor)
            {
                Actor = actor;
                Actor.Play("Locomotion");
            }

            public void Place(Vector3 point, Vector3 partner, Vector3 facing)
            {
                Vector3 grounded = point;
                if (PoliceRefuge.Ground(point, 3f, out var sample) && BuildingReveal.At(sample) == null)
                    grounded = sample;
                else if (PoliceRefuge.Ground(partner, 2f, out sample) && BuildingReveal.At(sample) == null)
                    grounded = sample;
                heading = Heading(facing - grounded);
                corners = Array.Empty<Vector3>();
                corner = 0;
                stride = .25f;
                Actor.Focus = null;
                Actor.Place(grounded, heading);
            }

            public bool Plan(Vector3 target, float stoppingDistance, Predicate<Vector3> walkable)
            {
                if (!PoliceRefuge.Ground(Position, 1.2f, out var from) ||
                    !NavMesh.CalculatePath(from, target, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete) return false;
                Vector3[] points = path.corners;
                // A malha também tem interiores. Uma rota ao ar livre pode passar diante da porta, mas não entrar.
                for (int i = 1; i < points.Length; i++)
                {
                    var start = points[i - 1];
                    float length = Vector3.Distance(start, points[i]);
                    for (float m = .45f; m < length; m += .45f)
                        if (!walkable(Vector3.Lerp(start, points[i], m / length))) return false;
                }
                corners = points;
                corner = points.Length > 1 ? 1 : 0;
                stop = stoppingDistance;
                return true;
            }

            public Vector3 Propose(float step)
            {
                while (corner < corners.Length - 1 && (corners[corner] - Position).sqrMagnitude < .07f * .07f) corner++;
                if (Arrived) return Position;
                Vector3 to = corners[corner];
                float length = Vector3.Distance(Position, to);
                if (corner == corners.Length - 1) step = Mathf.Min(step, Mathf.Max(0f, length - stop));
                return Vector3.MoveTowards(Position, to, step);
            }

            public void Move(Vector3 next, float dt, Vector3 player, bool running, bool audible)
            {
                Vector3 offset = next - Position;
                if (CompanionTrail.Flat(offset).sqrMagnitude > .000001f) heading = Heading(offset);
                Actor.Focus = null;
                Actor.Move(next, heading, dt);
                stride -= offset.magnitude;
                if (stride > 0f) return;
                stride = running ? 1.14f : .75f;
                if (audible) PoliceHud.Step(player, next, running);
            }

            public void Face(Vector3 target, float dt)
            {
                Vector3 offset = CompanionTrail.Flat(target - Position);
                if (offset.sqrMagnitude > .01f) heading = Heading(offset);
                Actor.Focus = target + Vector3.up * 1.35f;
                Actor.Move(Position, heading, dt);
            }

            private static float Heading(Vector3 offset) => Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
        }
    }
}
