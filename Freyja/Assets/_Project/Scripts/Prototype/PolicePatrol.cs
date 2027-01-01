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
        private readonly Officer first, second;
        private readonly Transform player;
        private readonly Action<Vector3> recover;
        private readonly PoliceSight sight;
        private readonly PoliceRefuge refuge = new();
        private readonly PoliceHud hud = new();
        private readonly Alert alert = new();
        private readonly GrutaDaMina mine;
        private (string Name, Transform Body)[] witnesses = Array.Empty<(string, Transform)>();
        private Transform witness;
        private PoliceRounds.Round round = PoliceRounds.Round.Village;
        private float nextChoice;
        private Vector3 questionFacing;
        private int next, detour;
        private float wait, replan, blocked;
        private bool disposed, paused, caught, planned, detectingSecond, takingDetour;

        internal bool Chasing => caught || alert.Current is Mode.Chase or Mode.Search;
        internal Func<bool> Quiet { private get; set; }
        /// <summary>O percurso que vale agora, pela hora e pelos desafios em andamento.</summary>
        internal Func<PoliceRounds.Round> Choose { private get; set; }
        /// <summary>Nilo está num desafio que a ronda respeita.</summary>
        internal Func<Vector3, bool> Guarded { private get; set; }
        /// <summary>O que cada morador responde quando a dupla pergunta pelos três.</summary>
        internal Func<string, string> Reply { private get; set; }
        internal PoliceRounds.Round Round => round;
        internal Mode State => alert.Current;
        /// <summary>Quem responde ao interrogatório de agora, ou nulo.</summary>
        internal string Questioned { get; private set; }
        private PoliceRounds.Stop[] Stops => PoliceRounds.Of(round);

        internal float Distance(Vector3 place) => Mathf.Min(Vector3.Distance(first.Position, place), Vector3.Distance(second.Position, place));

        internal PolicePatrol(HotelActor first, HotelActor second, Transform player, Action<Vector3> recover)
        {
            this.first = new Officer(first, false);
            this.second = new Officer(second, true);
            this.player = player;
            this.recover = recover;
            sight = new PoliceSight(player, first.transform, second.transform);
            mine = UnityEngine.Object.FindFirstObjectByType<GrutaDaMina>();
            ResetDay();
        }

        internal void SetHouseAccess(Func<string, bool> isOpen) => refuge.IsOpen = isOpen;

        internal void SetWitnesses((string, Transform)[] possible) => witnesses = possible;

        internal void ResetDay()
        {
            if (disposed) return;
            ResetRoute();
            alert.Reset(3f);
            first.Place(PoliceDock.Lead, PoliceDock.Second, Stops[0].Place);
            second.Place(PoliceDock.Second, PoliceDock.Lead, Stops[0].Place);
        }

        // Só muda de percurso andando ou interrogando: uma busca em curso termina antes.
        private void Reroute(float dt)
        {
            if (Choose == null || (nextChoice -= dt) > 0f || alert.Current is not (Mode.Patrol or Mode.Question)) return;
            nextChoice = .5f;
            PoliceRounds.Round wanted = Choose();
            if (wanted == round) return;
            round = wanted;
            ResetRoute();
            next = PoliceRounds.Nearest(round, first.Position);
            alert.ResumePatrol();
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
            if (caught)
            {
                if (HitStop.Active) return;
                caught = false;
                Recover();
                return;
            }
            Vector3 feet = player.position;
            BuildingReveal building = BuildingReveal.At(feet);
            refuge.Remember(feet, building);
            Reroute(dt);
            bool hidden = refuge.Shelters(building) || InMine(feet) || !Chasing && (Guarded?.Invoke(feet) == true || BehindCrates(feet));
            Mode before = alert.Current;
            bool seenFirst = !hidden && sight.Sees(first.Actor.transform, feet);
            bool seenSecond = !hidden && sight.Sees(second.Actor.transform, feet);
            if (before != Mode.Suspect) detectingSecond = !seenFirst && seenSecond;
            bool reached = before == Mode.Chase && (seenFirst && sight.CanReach(first.Position, feet) ||
                seenSecond && sight.CanReach(second.Position, feet));
            if (alert.Step(dt, seenFirst || seenSecond, feet, reached))
            {
                // O tranco vem com a mão no ombro; só depois Nilo reaparece longe.
                HitStop.Hold(.16f);
                caught = true;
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
            Vector3 goal = hunting ? alert.LastSeen : Stops[next].Place;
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
                    second.Alternate(first);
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
                            if (Stops[next].Asks) BeginQuestion();
                            else Advance();
                        }
                        else if (hunting)
                        {
                            FacePair(goal, dt);
                            // Onde Nilo sumiu não há o que fitar. O corpo mantém o rumo e a cabeça procura.
                            if (alert.Current == Mode.Search) first.Actor.Focus = second.Actor.Focus = null;
                        }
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
            if (!first.Plan(goal, 0f, Outside, Open)) return false;
            Vector3 behind = goal - along * 1.35f;
            if (PoliceRefuge.Ground(behind, .8f, out var partnerGoal) && Outside(partnerGoal) &&
                second.Plan(partnerGoal, 0f, Outside, Open)) return true;
            return second.Plan(goal, 1.25f, Outside, Open);
        }

        private bool Allowed(Vector3 from, Vector3 to)
        {
            if ((from - to).sqrMagnitude < .000001f) return true;
            return Outside(to) && Open(from, to);
        }

        private bool Open(Vector3 from, Vector3 to) => sight.Clear(from + Vector3.up * .65f, to + Vector3.up * .65f);

        // Quem espera atrás dos caixotes da varanda só é visto se a dupla encostar neles.
        private bool BehindCrates(Vector3 feet) => (feet - PoliceDock.Cover).sqrMagnitude < 1.4f * 1.4f && Distance(feet) > 3f;

        private bool InMine(Vector3 point) => mine != null && mine.limites.Contains(mine.transform.InverseTransformPoint(point));

        private bool Outside(Vector3 point) => BuildingReveal.At(point) == null && !InMine(point);

        private void BeginQuestion()
        {
            Vector3 middle = (first.Position + second.Position) * .5f;
            questionFacing = middle + first.Actor.transform.right * 2f;
            witness = null;
            float nearest = 5f * 5f;
            Questioned = null;
            foreach ((string name, Transform candidate) in witnesses)
            {
                // Quem está dentro de casa também responde, se a porta não estiver no meio.
                if (candidate == null || !candidate.gameObject.activeInHierarchy) continue;
                float distance = (middle - candidate.position).sqrMagnitude;
                if (distance >= nearest ||
                    !sight.Clear(middle + Vector3.up * 1.5f, candidate.position + Vector3.up * 1.5f)) continue;
                nearest = distance;
                witness = candidate;
                Questioned = name;
            }
            // No píer, à espera do barco, eles demoram mais.
            wait = round == PoliceRounds.Round.Supply ? 14f : 5f;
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
            caught = planned = detectingSecond = takingDetour = false;
            witness = null;
            Questioned = null;
        }

        private void Recover()
        {
            Vector3 safe = refuge.Resolve();
            StartAwayFrom(safe);
            recover(safe);
        }

        /// <summary>Depois de uma captura ou de Continuar, a dupla começa longe de Nilo.</summary>
        internal void StartAwayFrom(Vector3 safe)
        {
            ResetRoute();
            Vector3 school = PoliceRounds.SchoolDoor, bend = PoliceRounds.SchoolBend;
            if ((safe - PoliceDock.Lead).sqrMagnitude < (safe - school).sqrMagnitude)
            {
                first.Place(school, bend, bend);
                second.Place(school - Vector3.right * 1.35f, bend, bend);
            }
            else
            {
                first.Place(PoliceDock.Lead, PoliceDock.Second, PoliceRounds.StoreDoor);
                second.Place(PoliceDock.Second, PoliceDock.Lead, PoliceRounds.StoreDoor);
            }
            // Segue para a parada seguinte à mais próxima, para não interrogar na porta do abrigo.
            // Na espera do barco, passa antes no Armazém: dá tempo de sair do cais.
            next = PoliceRounds.Nearest(round, first.Position);
            if (round != PoliceRounds.Round.Supply) next = (next + 1) % Stops.Length;
        }

        internal void LateTick(float dt)
        {
            if (disposed || paused || dt <= 0f) return;
            // O olhar não altera o rumo usado pela visão e pelo caminho.
            float glance = Mathf.Sin(Time.time * 2.2f);
            bool searching = alert.Current == Mode.Search;
            float degrees = searching ? 46f : alert.Current == Mode.Chase ? 18f : 32f;
            // Na ronda, um olha de cada vez. Na busca, cada um varre os dois lados, em sentidos opostos.
            if (first.Actor.Body.isHuman) first.Actor.Watch(dt, -degrees * (searching ? glance : Mathf.Max(0f, glance)));
            if (second.Actor.Body.isHuman) second.Actor.Watch(dt, degrees * (searching ? glance : Mathf.Max(0f, -glance)));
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
            hud.Draw(alert.Current, here, nearby, Questioned != null ? Reply?.Invoke(Questioned) : null);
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
            private const float Stride = .45f;
            // Um quarto do ciclo de dois passos.
            private const float HalfStep = .25f;
            private static readonly float[] Sidesteps = { 1.2f, -1.2f, 1.9f, -1.9f, 2.7f, -2.7f };
            private readonly NavMeshPath path = new();
            private Vector3[] corners = Array.Empty<Vector3>();
            private int corner;
            private float heading, stride, stop;
            public bool Arrived => corner >= corners.Length ||
                corner == corners.Length - 1 && (Position - corners[corner]).sqrMagnitude <= (stop + .075f) * (stop + .075f);

            private readonly bool trailing;

            public Officer(HotelActor actor, bool trailing)
            {
                Actor = actor;
                this.trailing = trailing;
                Actor.Play("Locomotion");
                // Em segundos, o atraso contava sobre a pose parada e sumia na caminhada.
                if (trailing) Actor.Body.Play("Base Layer.Locomotion", 0, HalfStep);
            }

            private float Cycle => Actor.Body.GetCurrentAnimatorStateInfo(0).normalizedTime;

            /// <summary>Quem chega antes a uma parada perde o compasso. Ele volta aos poucos, só pelo ritmo da animação.</summary>
            public void Alternate(Officer lead)
            {
                float gap = Mathf.Repeat(Cycle - lead.Cycle - HalfStep + .5f, 1f) - .5f;
                Actor.Rate(Actor.Body.speed * (1f - Mathf.Clamp(gap, -.25f, .25f) * .4f));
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
                stride = trailing ? .625f : .25f;
                Actor.Focus = null;
                Actor.Place(grounded, heading);
            }

            public bool Plan(Vector3 target, float stoppingDistance, Predicate<Vector3> walkable, Func<Vector3, Vector3, bool> open)
            {
                if (!PoliceRefuge.Ground(Position, 1.2f, out var from) || !Route(from, target, walkable, out Vector3[] points)) return false;
                if (Obstacle(points, open, out Vector3 at, out Vector3 along))
                    points = Around(from, target, at, Vector3.Cross(Vector3.up, along), walkable, open) ?? points;
                corners = points;
                corner = points.Length > 1 ? 1 : 0;
                stop = stoppingDistance;
                return true;
            }

            // A malha também tem interiores. Uma rota ao ar livre pode passar diante da porta, mas não entrar.
            private bool Route(Vector3 from, Vector3 to, Predicate<Vector3> walkable, out Vector3[] points)
            {
                points = null;
                if (!NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return false;
                points = path.corners;
                for (int i = 1; i < points.Length; i++)
                {
                    float length = Vector3.Distance(points[i - 1], points[i]);
                    for (float m = Stride; m < length; m += Stride)
                        if (!walkable(Vector3.Lerp(points[i - 1], points[i], m / length))) return false;
                }
                return true;
            }

            // Os bancos do largo não estão na malha: sem isto, a dupla encosta em um e não sai mais.
            private static bool Obstacle(Vector3[] points, Func<Vector3, Vector3, bool> open, out Vector3 at, out Vector3 along)
            {
                for (int i = 1; i < points.Length; i++)
                {
                    float length = Vector3.Distance(points[i - 1], points[i]);
                    at = points[i - 1];
                    along = CompanionTrail.Flat(points[i] - at).normalized;
                    for (float m = Stride; at != points[i]; m += Stride)
                    {
                        Vector3 next = m < length ? Vector3.Lerp(points[i - 1], points[i], m / length) : points[i];
                        if (!open(at, next)) return true;
                        at = next;
                    }
                }
                at = along = default;
                return false;
            }

            private Vector3[] Around(Vector3 from, Vector3 to, Vector3 at, Vector3 side, Predicate<Vector3> walkable, Func<Vector3, Vector3, bool> open)
            {
                foreach (float reach in Sidesteps)
                {
                    if (!PoliceRefuge.Ground(at + side * reach, .4f, out Vector3 beside) || !walkable(beside) ||
                        !Route(from, beside, walkable, out Vector3[] before) || Obstacle(before, open, out _, out _) ||
                        !Route(beside, to, walkable, out Vector3[] after)) continue;
                    // Um obstáculo mais adiante é contornado quando chegar a vez dele.
                    if (Obstacle(after, open, out Vector3 other, out _) && (other - at).sqrMagnitude < 9f) continue;
                    var whole = new Vector3[before.Length + after.Length - 1];
                    before.CopyTo(whole, 0);
                    Array.Copy(after, 1, whole, before.Length, after.Length - 1);
                    return whole;
                }
                return null;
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
