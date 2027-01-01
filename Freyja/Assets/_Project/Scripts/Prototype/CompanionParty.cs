using System;
using System.Collections.Generic;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using Freyja.Prototype.Cinematics;
using UnityEngine;
using UnityEngine.AI;

namespace Freyja.Prototype
{
    /// <summary>
    /// Lara e Breno andam com Nilo durante o dia (spec 244). A rotina dos dois fica suspensa e eles seguem o caminho que
    /// Nilo andou. Esperam do lado de fora onde os três não cabem. Criado pelo <see cref="CinematicDirector"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CompanionParty : MonoBehaviour
    {
        private const float StepSeconds = .1f;
        private const float TopSpeed = 6.8f, StrollSpeed = 3f;
        // Folga antes de voltar a andar: meio passo de Nilo não põe ninguém em marcha.
        private const float Slack = .9f;
        // Um deslocamento destes num quadro só é passagem da mina ou fim de cena, sempre com a tela escura.
        private const float Leap = 3f, StillNear = 6f;
        // Prazo para quem ainda solta uma tarefa da rotina chegar junto com o corte.
        private const float RegroupSeconds = .6f;
        private const float LostDistance = 15f, StuckSeconds = 3f, RejoinRest = .5f;
        private const float StandingPace = .3f;
        // Na chuva, com Nilo parado, os dois esperam sob o telhado mais próximo (spec 245).
        private const float RoomStep = .45f, NiloSpace = 1.1f;
        private const float RoofDistance = 12f, RoofDelay = 1.2f, RoofPace = 5.2f, RallyPace = 6f, RoofMoved = 1.5f;
        /// <summary>Área livre, em m², para três pessoas entrarem sem travar a passagem.</summary>
        internal const float RoomForThree = 11f;

        private sealed class Companion
        {
            public string Name;
            // Lado a lado em lugar aberto; em fila na escada e no caminho estreito.
            public float Abreast, File, Side;
            public NpcActivityController Routine;
            public IslandWaypointWalker Walker;
            public NpcAnimationDriver Motion;
            public Collider Body;
            // A suspensão da rotina é do grupo, e não da chuva (spec 245).
            public bool Held;
            public bool Lent, Moving, HasPost, Turning, Away;
            public Vector3 Post, Refuge, Room;
            public Transform RoomFor;
            public RainGuard Guard;
            public PointingArm Arm;
            public GroundMarks.Gait Gait;
            // Mostra alguém por um instante, já fora da saída.
            public Func<Vector3?> Shown;
            // O alvo ficou para trás dele: para, vira e só depois alcança Nilo.
            public bool Planted;
            public float ShowUntil;
            // Fora, numa tarefa (spec 257): onde trabalha, se já chegou e se está voltando.
            public Func<Vector3?> Job;
            public Vector3 JobPoint, JobGoal;
            public bool JobThere, Coming;
            public bool Gone => Job != null || Coming;
            // Telhado procurado em anéis em volta de RoofFrom, um por passo.
            public bool RoofSought, HasRoof;
            public Vector3 RoofFrom, Roof;
            public float RoofRadius, RefugeUntil, Stuck, NextRejoin;
            public Transform Root => Routine != null ? Routine.transform : null;
            public bool Following => Walker != null && Walker.Following;
        }

        private readonly Companion[] companions =
        {
            new Companion { Name = "Lara", Abreast = 1.6f, File = 1.5f, Side = -.65f },
            new Companion { Name = "Breno", Abreast = 1.9f, File = 2.7f, Side = .65f }
        };

        private readonly CompanionTrail trail = new CompanionTrail();
        private readonly Dictionary<BuildingReveal, float> rooms = new Dictionary<BuildingReveal, float>();
        private CinematicDirector scenes;
        private IslandInterfacePanels panels;
        private CoastalDayNight clock;
        private CaisSessionController session;
        private CaisPlayerController player;
        private NavMeshPath path;
        private BuildingReveal place, rally;
        private Vector3 lastNilo;
        private bool started, cut, hasLast;
        private float nextStep, nextIgnore, regroupUntil, stillSince;
        // Partida retomada (spec 245): os dois chegam no escuro, e quem espera na porta já aparece lá.
        private bool gathering;

        // Uma saída de cada vez: o outro continua ao lado de Nilo.
        private sealed class Errand
        {
            public Companion Friend;
            public Func<Vector3?> Target;
            public Action Arrived;
            public bool Guiding, There, Waiting;
            public float Reach, Stood, Left = float.PositiveInfinity, NextPath;
            public Vector3 Point, Goal;
        }

        private const float GuidePace = 3.6f, FetchPace = 4.4f, LongestGuide = 120f, LongestFetch = 22f, ShowSeconds = 2.6f, PlantedGap = 7f;
        private Errand errand;

        /// <summary>Nilo está num lugar em que os três não cabem.</summary>
        internal bool Waiting { get; private set; }

        internal void Init(CinematicDirector director, IslandInterfacePanels owner, CoastalDayNight time, CaisSessionController current)
        {
            scenes = director;
            panels = owner;
            clock = time;
            session = current;
            path = new NavMeshPath();
        }

        /// <summary>Quem acompanha Nilo agora.</summary>
        internal bool Has(Transform resident) => resident != null &&
            Array.Exists(companions, friend => friend.Following && friend.Job == null && friend.Root == resident);

        /// <summary>Anda com Nilo, ou na frente dele até o largo, e está perto o bastante para falar.</summary>
        internal bool CanTalk(string name, Vector3 nilo, float distance)
        {
            Companion friend = Array.Find(companions, other => other.Name == name);
            return friend != null && friend.Root != null && friend.Root.gameObject.activeInHierarchy &&
                (friend.Following || friend.Lent) && friend.Job == null && !scenes.Busy(friend.Name) &&
                (friend.Root.position - nilo).sqrMagnitude <= distance * distance;
        }

        /// <summary>Alguém está indo a algum lugar por conta própria.</summary>
        internal bool OnErrand => errand != null;

        /// <summary>Vai até uma pista perto de Nilo e fica ao lado dela até <paramref name="target"/> devolver nulo.</summary>
        internal bool Fetch(string name, Func<Vector3?> target) => Send(name, target, false, null);

        /// <summary>Anda na frente até alguém, no passo de Nilo. Desiste se ele for para outro lado.</summary>
        internal bool Guide(string name, Func<Vector3?> target, Action arrived) => Send(name, target, true, arrived);

        private bool Send(string name, Func<Vector3?> target, bool guiding, Action arrived)
        {
            Companion friend = Array.Find(companions, other => other.Name == name);
            if (errand != null || friend == null || !friend.Following || friend.Lent || friend.Away || friend.Gone || Waiting || takingCover ||
                rally != null || IslandWeather.Raining || scenes.Staged || scenes.Busy(name)) return false;
            var next = new Errand { Friend = friend, Target = target, Guiding = guiding, Arrived = arrived, Reach = guiding ? 3.2f : .4f };
            if (!Plot(next) || next.Left > (guiding ? LongestGuide : LongestFetch)) return false;
            errand = next;
            return true;
        }

        // Tarefas (spec 257)

        private const float JobPace = 3.2f, ReturnPace = 5f, JobReach = .45f, JobMoved = 2.5f, Reunited = 9f, GiveUpSeconds = 5f;

        /// <summary>Sai do lado de Nilo para trabalhar num lugar, até <see cref="ComeBack"/>.</summary>
        internal void Work(string name, Func<Vector3?> place)
        {
            Companion friend = Array.Find(companions, other => other.Name == name);
            if (friend == null) return;
            if (errand?.Friend == friend) errand = null;
            friend.Job = place;
            friend.JobThere = friend.Coming = friend.Away = friend.Planted = false;
            friend.JobGoal = Vector3.positiveInfinity;
            friend.Stuck = 0f;
            friend.ShowUntil = 0f;
        }

        /// <summary>Já chegou, ou não há caminho e trabalha de onde parou.</summary>
        internal bool Working(string name) => Array.Exists(companions, friend => friend.Name == name && friend.Job != null && friend.JobThere);

        internal void ComeBack(string name)
        {
            Companion friend = Array.Find(companions, other => other.Name == name);
            if (friend == null) return;
            friend.Job = null;
            friend.JobThere = false;
            friend.Coming = true;
            friend.Stuck = 0f;
        }

        private void Labour(Companion friend, Vector3 nilo)
        {
            Vector3 here = friend.Root.position;
            bool still = friend.Walker.Velocity.sqrMagnitude < .09f;
            if (friend.Coming)
            {
                friend.Stuck = still ? friend.Stuck + StepSeconds : 0f;
                // De perto, ou sem caminho, vale o passo de sempre, que também traz de volta quem ficou para trás.
                if (CompanionTrail.Flat(here - nilo).magnitude < Reunited || friend.Stuck > StuckSeconds || !Ground(nilo, 1.5f, out Vector3 home))
                {
                    friend.Coming = false;
                    friend.Stuck = 0f;
                }
                else friend.Walker.Steer(home, ReturnPace, true);
                return;
            }
            if (!(friend.Job() is Vector3 point))
            {
                // A pessoa entrou em cena ou saiu de vista: ele espera onde está.
                friend.JobThere = true;
                friend.Walker.Halt();
                return;
            }
            if (float.IsInfinity(friend.JobGoal.x) || CompanionTrail.Flat(point - friend.JobPoint).magnitude > JobMoved)
            {
                friend.JobPoint = point;
                friend.JobThere = false;
                friend.Stuck = 0f;
                Vector3 aside = CompanionTrail.Flat(here - point);
                aside = aside.sqrMagnitude > .01f ? aside.normalized : Vector3.forward;
                friend.JobGoal = point;
                for (int turn = 0; turn < 8; turn++)
                {
                    Vector3 way = Quaternion.Euler(0f, 45f * ((turn + 1) / 2) * (turn % 2 == 0 ? 1f : -1f), 0f) * aside;
                    if (!Ground(point + way * 1.4f, .5f, out Vector3 goal) || Mathf.Abs(goal.y - point.y) > 1.2f || !Connected(here, goal, out _)) continue;
                    friend.JobGoal = goal;
                    break;
                }
            }
            if (friend.JobThere) return;
            friend.Stuck = still ? friend.Stuck + StepSeconds : 0f;
            if (CompanionTrail.Flat(friend.JobGoal - here).magnitude <= JobReach || friend.Stuck > GiveUpSeconds)
            {
                friend.JobThere = true;
                friend.Stuck = 0f;
                friend.Walker.Halt();
                return;
            }
            friend.Walker.Steer(friend.JobGoal, JobPace, true);
        }

        // Quem falta ouvir também anda: o caminho é refeito a cada meio segundo.
        private bool Plot(Errand going)
        {
            going.NextPath = Time.time + .5f;
            if (!(going.Target() is Vector3 point)) return false;
            going.Point = point;
            if (going.Guiding) return Ground(point, 1.5f, out going.Goal) && Connected(going.Friend.Root.position, going.Goal, out going.Left);
            // Para do lado da pista, e não em cima dela, para Nilo caber.
            Vector3 aside = CompanionTrail.Flat(going.Friend.Root.position - point);
            if (going.There) return true;
            Vector3 beside = point + (aside.sqrMagnitude > .01f ? aside.normalized : Vector3.forward) * 1.2f;
            if (going.Left == float.PositiveInfinity &&
                (!Ground(beside, .6f, out going.Goal) && !Ground(point, 1.4f, out going.Goal) || Mathf.Abs(going.Goal.y - point.y) > 1.8f)) return false;
            return Connected(going.Friend.Root.position, going.Goal, out going.Left);
        }

        /// <summary>Aponta para um lugar enquanto fala dele, andando ou parado.</summary>
        internal void PointOut(string name, Func<Vector3?> spot, float seconds)
        {
            Companion friend = Array.Find(companions, other => other.Name == name);
            if (friend == null || friend.Root == null || !(spot() is Vector3 point)) return;
            if (friend.Arm == null) friend.Arm = PointingArm.For(friend.Routine);
            friend.Shown = spot;
            friend.ShowUntil = Time.time + seconds;
            friend.Planted = !friend.Lent && Vector3.Angle(friend.Root.forward, CompanionTrail.Flat(point - friend.Root.position)) > PointingArm.Widest - 10f;
        }

        // O que o amigo aponta agora. Aponta, descansa o braço olhando para Nilo e aponta de novo.
        private Vector3? Showing(Companion friend)
        {
            if (scenes.Busy(friend.Name) || panels.Dialogue.Partner != null) return null;
            if (Time.time < friend.ShowUntil) return friend.Shown?.Invoke();
            // À espera de Nilo, mostra para onde vão.
            if (errand != null && errand.Friend == friend && errand.Waiting && CompanionErrand.Points(errand.Stood)) return errand.Point + Vector3.up * 1.1f;
            return errand != null && errand.Friend == friend && errand.There && CompanionErrand.Points(errand.Stood) ? errand.Point : (Vector3?)null;
        }

        private bool Run(Companion friend, Vector3 nilo)
        {
            if (errand == null || errand.Friend != friend) return false;
            if (Waiting || IslandWeather.Raining || rally != null || panels.Dialogue.Partner != null ||
                errand.Target() == null || Time.time >= errand.NextPath && !Plot(errand))
            {
                errand = null;
                return false;
            }
            Vector3 here = friend.Root.position;
            float gap = CompanionTrail.Flat(here - nilo).magnitude;
            // Até alguém vale o caminho: em linha reta, a parede da casa pareceria a chegada.
            float left = errand.Guiding ? errand.Left : CompanionTrail.Flat(errand.Goal - here).magnitude;
            errand.Stood = errand.There || errand.Waiting ? errand.Stood + StepSeconds : 0f;
            CompanionErrand.Move move = CompanionErrand.Decide(errand.Guiding, errand.There, left, errand.Reach, gap, errand.Waiting, errand.Stood);
            bool blocked = move == CompanionErrand.Move.Go && friend.Walker.Velocity.sqrMagnitude < .09f;
            friend.Stuck = blocked ? friend.Stuck + StepSeconds : 0f;
            if (move == CompanionErrand.Move.Quit || friend.Stuck > StuckSeconds)
            {
                friend.Stuck = 0f;
                errand = null;
                return false;
            }
            errand.Waiting = move == CompanionErrand.Move.Wait;
            if (move == CompanionErrand.Move.Go)
            {
                friend.Walker.Steer(errand.Goal, errand.Guiding ? Mathf.Max(GuidePace, Mathf.Min(player.PlanarVelocity.magnitude + .4f, TopSpeed)) : FetchPace, true);
                return true;
            }
            friend.Walker.Halt();
            if (move == CompanionErrand.Move.There && !errand.There)
            {
                errand.There = true;
                errand.Stood = 0f;
                Action arrived = errand.Arrived;
                // Quem guiou já cumpriu o papel e volta para o lado de Nilo.
                if (errand.Guiding)
                {
                    Vector3 person = errand.Point + Vector3.up * 1.1f;
                    PointOut(friend.Name, () => person, ShowSeconds);
                    errand = null;
                }
                arrived?.Invoke();
            }
            return true;
        }

        /// <summary>Some com os dois nas cenas: quem tem papel aparece pela cópia.</summary>
        internal IEnumerable<Transform> Bodies()
        {
            foreach (Companion friend in companions)
                if (friend.Following) yield return friend.Root;
        }

        /// <summary>De dia os dois são de Nilo, mesmo enquanto Lara guia. A chuva só manda neles à noite (spec 245).</summary>
        internal bool Escorts(NpcActivityController routine) => clock != null &&
            clock.Hour >= CoastalDayNight.DayStart && clock.Hour < CoastalDayNight.DayEnd &&
            Array.Exists(companions, friend => friend.Routine == routine);

        /// <summary>Enquanto chove, os dois correm na frente até esta construção e esperam Nilo lá. Nulo desfaz.</summary>
        internal void Rally(BuildingReveal building) => rally = building;

        /// <summary>Devolve alguém à própria rotina por um tempo.</summary>
        internal void Lend(string name)
        {
            Companion friend = Array.Find(companions, other => other.Name == name);
            if (friend == null || friend.Lent) return;
            friend.Lent = true;
            if (errand?.Friend == friend) errand = null;
            Leave(friend);
        }

        internal void Recall(string name)
        {
            Companion friend = Array.Find(companions, other => other.Name == name);
            if (friend != null) friend.Lent = false;
        }

        internal void Capture(SavedGame game) => game.Trail.AddRange(trail.Points);

        /// <summary>Junta os dois a Nilo com a tela escura, até <see cref="EndGathering"/>.</summary>
        internal void Restore(SavedGame game)
        {
            trail.Restore(game.Trail);
            started = cut = gathering = true;
            foreach (Companion friend in companions) friend.Away = true;
        }

        /// <summary>De noite ninguém acompanha Nilo.</summary>
        internal bool Gathered => clock.Hour < CoastalDayNight.DayStart || clock.Hour >= CoastalDayNight.DayEnd ||
            Array.TrueForAll(companions, friend => !friend.Away);

        internal void EndGathering()
        {
            gathering = false;
            regroupUntil = 0f;
        }

        private void Update()
        {
            if (panels == null || panels.Dialogue == null || panels.Player == null || clock == null) return;
            if (scenes.Staged || scenes.Campaign.Police.Sleeping)
            {
                errand = null;
                foreach (Companion friend in companions)
                {
                    Stop(friend);
                    if (friend.Arm != null) friend.Arm.Point(null);
                }
                cut = started;
                return;
            }
            if (!started)
            {
                if (!scenes.Free) return;
                started = cut = true;
            }
            if (clock.Hour < CoastalDayNight.DayStart || clock.Hour >= CoastalDayNight.DayEnd)
            {
                Disband();
                return;
            }
            if (player == null && !panels.Player.TryGetComponent(out player)) return;

            Vector3 nilo = player.transform.position;
            if (takingCover && (nilo - PoliceDock.Cover).sqrMagnitude > .36f) takingCover = false;
            bool moved = cut || hasLast && (nilo - lastNilo).sqrMagnitude > Leap * Leap;
            lastNilo = nilo;
            hasLast = true;
            cut = false;
            BuildingReveal here = BuildingReveal.At(nilo);
            if (here != place) Enter(here, nilo);
            regroupingAtShelter = false;
            if (!Waiting) trail.Record(nilo);
            if (moved)
            {
                regroupUntil = Time.time + RegroupSeconds;
                nextStep = 0f;
                errand = null;
                foreach (Companion friend in companions) friend.Away = true;
            }
            foreach (Companion friend in companions)
            {
                // Lara aponta também enquanto guia até o largo.
                if (friend.Lent && friend.Arm != null) friend.Arm.Point(Showing(friend));
                if (!friend.Following || friend.Lent) continue;
                if (friend.Away) Regroup(friend, nilo);
                GroundMarks.Walk(ref friend.Gait, friend.Root);
                // Chama olhando para Nilo e depois olha para o que achou.
                Vector3? shown = friend.Job != null ? null : Showing(friend);
                // No trabalho, olha para o que faz.
                if (friend.Job != null) Face(friend, friend.JobThere ? friend.JobPoint : friend.Root.position, 15f);
                else Face(friend, shown ?? nilo, shown.HasValue ? 15f : 65f);
                friend.Arm.Point(shown);
            }

            if (Time.time < nextStep) return;
            nextStep = Time.time + StepSeconds;
            if (player.PlanarVelocity.magnitude >= StandingPace) stillSince = Time.time;
            bool ignore = Time.time >= nextIgnore;
            if (ignore) nextIgnore = Time.time + 1f;
            foreach (Companion friend in companions)
            {
                if (friend.Lent) continue;
                if (!Join(friend))
                {
                    if (friend.Guard != null) friend.Guard.Raised = false;
                    continue;
                }
                if (friend.Away) Regroup(friend, nilo);
                // O corpo deles não barra Nilo. O motor esquece isto quando um dos dois é desligado, ao sentar ou na mina.
                if (ignore) Pass(friend, true);
                Step(friend, nilo);
                Protect(friend);
            }
        }

        private void Step(Companion friend, Vector3 nilo)
        {
            Transform partner = panels.Dialogue.Partner;
            if (partner == null) friend.RoomFor = null;
            if (scenes.Busy(friend.Name) || partner != null && partner == friend.Root)
            {
                Stop(friend);
                return;
            }
            if (friend.Gone && rally == null)
            {
                Labour(friend, nilo);
                return;
            }
            if (takingCover) { Stop(friend); return; }
            if (Time.time >= friend.ShowUntil) friend.Planted = false;
            if (friend.Planted && partner == null && !Waiting && !IslandWeather.Raining &&
                CompanionTrail.Flat(friend.Root.position - nilo).magnitude < PlantedGap) { Stop(friend); return; }
            if (Run(friend, nilo)) return;
            if (WaitUnderRoof(friend, nilo)) return;
            if (partner != null)
            {
                MakeRoom(friend, nilo, partner);
                return;
            }
            Vector3 here = friend.Root.position;
            if (Waiting)
            {
                if (friend.HasPost) WalkTo(friend, friend.Post, StrollSpeed);
                else Stop(friend);
                return;
            }

            float pace = player.PlanarVelocity.magnitude;
            float gap = CompanionTrail.Flat(here - nilo).magnitude;
            if (MakeWay(friend, nilo, here, gap, pace)) return;

            bool level = Mathf.Abs(here.y - nilo.y) < 1.2f;
            if (gap > friend.Abreast + Slack || !level) friend.Moving = true;
            if (!friend.Moving || !Slot(friend, nilo, out Vector3 goal))
            {
                Stop(friend);
                return;
            }
            float left = CompanionTrail.Flat(goal - here).magnitude;
            if (pace < StandingPace && (left < .3f || level && gap <= friend.Abreast + .3f))
            {
                Stop(friend);
                return;
            }
            friend.Walker.Steer(goal, Mathf.Clamp(pace + 2f * (left - .3f), 1.5f, TopSpeed), pace < StandingPace);

            bool still = left > 1f && friend.Walker.Velocity.sqrMagnitude < .09f;
            friend.Stuck = still ? friend.Stuck + StepSeconds : 0f;
            if ((gap > LostDistance || friend.Stuck > StuckSeconds) && Time.time >= friend.NextRejoin && !Seen(here))
            {
                friend.NextRejoin = Time.time + RejoinRest;
                Rejoin(friend, nilo);
            }
        }

        // Entrar

        private bool Join(Companion friend)
        {
            if (friend.Routine == null)
            {
                Animator model = panels.Dialogue.ResidentModel(friend.Name);
                friend.Routine = model != null ? model.GetComponentInParent<NpcActivityController>() : null;
                if (friend.Routine == null) return false;
                friend.Walker = friend.Routine.GetComponent<IslandWaypointWalker>();
                friend.Motion = friend.Routine.GetComponent<NpcAnimationDriver>();
                friend.Body = friend.Routine.GetComponent<Collider>();
                friend.Guard = RainGuard.For(friend.Routine);
                friend.Arm = PointingArm.For(friend.Routine);
            }
            if (!friend.Held && friend.Routine.Suspended) return false;
            if (friend.Walker == null || !friend.Routine.isActiveAndEnabled || !friend.Routine.IsReady ||
                !friend.Routine.HasWorldSnapshot) return false;
            if (friend.Walker.Following) return true;
            friend.Routine.Suspend("companion");
            friend.Held = true;
            // Quem estava numa tarefa termina de soltar o que segura antes de andar.
            if (friend.Motion != null && friend.Motion.IsPerformingAction ||
                friend.Routine.CurrentActivitySnapshot?.HasResidualOwnership == true) return false;
            friend.Walker.BeginFollowing(60 + Array.IndexOf(companions, friend));
            friend.Moving = false;
            friend.Stuck = 0f;
            Pass(friend, true);
            return friend.Walker.Following;
        }

        private void Leave(Companion friend)
        {
            if (friend.Routine == null) return;
            if (!friend.Held && friend.Routine.Suspended) return;
            friend.Held = friend.RoofSought = friend.HasRoof = false;
            if (friend.Guard != null) friend.Guard.Raised = false;
            if (friend.Arm != null) friend.Arm.Point(null);
            friend.ShowUntil = 0f;
            Pass(friend, false);
            if (friend.Walker != null) friend.Walker.EndFollowing();
            friend.Routine.EndSuspension();
        }

        private void Disband()
        {
            errand = null;
            foreach (Companion friend in companions)
            {
                friend.Job = null;
                friend.Coming = friend.JobThere = false;
                if (friend.Held) Leave(friend);
            }
            trail.Clear();
            place = null;
            Waiting = hasLast = false;
        }

        private void Pass(Companion friend, bool free)
        {
            if (player == null || player.Body == null || friend.Body == null || !friend.Body.enabled || !player.Body.enabled ||
                !friend.Body.gameObject.activeInHierarchy) return;
            Physics.IgnoreCollision(player.Body, friend.Body, free);
        }

        private void Stop(Companion friend)
        {
            friend.Moving = false;
            friend.Stuck = 0f;
            if (friend.Following) friend.Walker.Halt();
        }

        // Quem está parado se vira para Nilo quando ele sai da vista.
        private static void Face(Companion friend, Vector3 nilo, float slack)
        {
            Vector3 toward = CompanionTrail.Flat(nilo - friend.Root.position);
            if (friend.Walker.Velocity.sqrMagnitude > .01f || toward.sqrMagnitude < .25f)
            {
                friend.Turning = false;
                return;
            }
            float off = Vector3.Angle(friend.Root.forward, toward);
            friend.Turning = off > (friend.Turning ? 12f : slack);
            if (friend.Turning)
                friend.Root.rotation = Quaternion.RotateTowards(friend.Root.rotation, Quaternion.LookRotation(toward), 200f * Time.deltaTime);
        }

        private void WalkTo(Companion friend, Vector3 goal, float speed)
        {
            if (CompanionTrail.Flat(goal - friend.Root.position).magnitude < .25f) Stop(friend);
            else friend.Walker.Steer(goal, speed, true);
        }

        // Seguir

        private bool Slot(Companion friend, Vector3 nilo, out Vector3 goal)
        {
            bool abreast = trail.Behind(nilo, friend.Abreast, out goal, out Vector3 heading) &&
                Mathf.Abs(goal.y - nilo.y) < friend.Abreast * .2f && Ground(goal, .5f, out Vector3 center) &&
                Beside(center, heading, friend.Side, out goal);
            if (abreast) return true;
            // Quando Nilo está onde não se chega, valem os passos anteriores do caminho.
            for (float back = friend.File; back < friend.File + 8f; back += .8f)
            {
                bool more = trail.Behind(nilo, back, out Vector3 point, out _);
                if (Ground(point, .6f, out goal)) return true;
                if (!more) break;
            }
            return false;
        }

        // Só abre para o lado se sobra passagem além do ombro.
        private bool Beside(Vector3 center, Vector3 heading, float side, out Vector3 goal)
        {
            Vector3 right = Vector3.Cross(Vector3.up, heading) * side;
            goal = center;
            return !NavMesh.Raycast(center, center + right * 1.7f, out _, NavMesh.AllAreas) &&
                !NavMesh.Raycast(center, center - right * 1.7f, out _, NavMesh.AllAreas) &&
                Ground(center + right, .4f, out goal);
        }

        // Nilo vem na direção de alguém parado, ou parou em cima dele.
        private bool MakeWay(Companion friend, Vector3 nilo, Vector3 here, float gap, float pace)
        {
            if (Time.time < friend.RefugeUntil)
            {
                WalkTo(friend, friend.Refuge, 3.4f);
                return true;
            }
            Vector3 offset = CompanionTrail.Flat(here - nilo);
            Vector3 way = CompanionTrail.Flat(player.PlanarVelocity).normalized;
            bool blocking = pace > .4f && gap < 1f + pace * .35f && Vector3.Dot(way, offset.normalized) > .65f;
            bool crowding = pace < StandingPace && gap < .6f;
            if (!blocking && !crowding || Mathf.Abs(here.y - nilo.y) > 1f || !Ground(here, .5f, out Vector3 from)) return false;
            Vector3 right = Vector3.Cross(Vector3.up, blocking ? way : player.transform.forward);
            float side = Vector3.Dot(offset, right) >= 0f ? 1f : -1f;
            for (int attempt = 0; attempt < 2; attempt++, side = -side)
            {
                Vector3 aside = from + right * (side * 1.1f);
                if (NavMesh.Raycast(from, aside, out _, NavMesh.AllAreas) || !Ground(aside, .3f, out friend.Refuge)) continue;
                friend.RefugeUntil = Time.time + .6f;
                friend.Moving = false;
                WalkTo(friend, friend.Refuge, 3.4f);
                return true;
            }
            return false;
        }

        // Conversar

        private void MakeRoom(Companion friend, Vector3 nilo, Transform partner)
        {
            if (friend.RoomFor != partner)
            {
                friend.RoomFor = partner;
                friend.Room = friend.Root.position;
                if (Covers(friend.Room, nilo, partner.position)) FindRoom(friend, nilo, partner.position);
            }
            WalkTo(friend, friend.Room, StrollSpeed);
        }

        // Na tela, o corpo taparia um dos dois que conversam.
        private bool Covers(Vector3 point, Vector3 nilo, Vector3 partner)
        {
            Transform view = session.CameraRig.ViewCamera.transform;
            foreach (Vector3 speaker in new[] { nilo, partner })
            {
                Vector3 offset = point - speaker;
                if (CompanionTrail.Flat(offset).magnitude < 1.1f) return true;
                if (Mathf.Abs(Vector3.Dot(offset, view.right)) < .8f && Mathf.Abs(Vector3.Dot(offset, view.up)) < 1.7f) return true;
            }
            return false;
        }

        private void FindRoom(Companion friend, Vector3 nilo, Vector3 partner)
        {
            Vector3 here = friend.Root.position;
            if (!Ground(nilo, 1f, out Vector3 center)) return;
            float best = float.PositiveInfinity;
            for (float radius = 1.6f; radius <= 4f; radius += .6f)
                for (int turn = 0; turn < 16; turn++)
                {
                    Vector3 sample = center + Quaternion.Euler(0f, turn * 22.5f, 0f) * Vector3.forward * radius;
                    if (!Ground(sample, .3f, out Vector3 spot) || Covers(spot, nilo, partner) ||
                        NavMesh.Raycast(center, spot, out _, NavMesh.AllAreas) || Taken(friend, spot)) continue;
                    float cost = CompanionTrail.Flat(spot - here).magnitude;
                    if (cost >= best) continue;
                    best = cost;
                    friend.Room = spot;
                }
        }

        private bool Taken(Companion friend, Vector3 spot) => Array.Exists(companions, other => other != friend && other.Following &&
            CompanionTrail.Flat((other.RoomFor != null ? other.Room : other.Root.position) - spot).magnitude < .9f);

        // Esperar

        // Mãos no rosto ao ar livre, menos na conversa com Nilo.
        private void Protect(Companion friend)
        {
            if (friend.Guard == null) return;
            friend.Guard.Raised = IslandWeather.Raining && friend.Following && !scenes.Busy(friend.Name) &&
                panels.Dialogue.Partner != friend.Root && !scenes.Shelter.Covered(friend.Root.position);
        }

        // Nilo parou, ou entrou onde os três não cabem: quem está na chuva procura um telhado. Sem nenhum, fica com ele.
        // Na chuva vale entrar também na casa apertada: o corpo deles não barra Nilo.
        private bool WaitUnderRoof(Companion friend, Vector3 nilo)
        {
            BuildingReveal room = rally != null ? rally : Waiting ? place : null;
            if (!IslandWeather.Raining || room == null && !Waiting && Time.time < stillSince + RoofDelay)
            {
                friend.RoofSought = friend.HasRoof = false;
                return false;
            }
            Vector3 from = rally != null ? rally.transform.TransformPoint(rally.EntryBounds.center) : !Waiting ? nilo : friend.HasPost ? friend.Post : friend.RoofSought ? friend.RoofFrom : friend.Root.position;
            // Nilo parou em cima do lugar de um deles.
            bool pressed = room != null && friend.HasRoof && player.PlanarVelocity.magnitude < StandingPace && Crowds(friend.Roof, nilo, NiloSpace * .6f);
            if (pressed || !friend.RoofSought || CompanionTrail.Flat(from - friend.RoofFrom).magnitude > RoofMoved)
            {
                friend.RoofSought = true;
                friend.HasRoof = false;
                friend.RoofFrom = from;
                friend.RoofRadius = 1.2f;
                if (room != null)
                    friend.HasRoof = scenes.Shelter.FindSpot(room, friend.Root.position, out friend.Roof, RoomStep,
                        spot => !Crowds(spot, nilo, NiloSpace) && !TakenRoof(friend, spot));
                // Já está abrigado: não troca de lugar.
                if (!friend.HasRoof && (rally == null || pressed) && scenes.Shelter.Covered(friend.Root.position) &&
                    CompanionTrail.Flat(friend.Root.position - from).magnitude <= RoofDistance)
                {
                    friend.HasRoof = true;
                    friend.Roof = friend.Root.position;
                }
            }
            if (!friend.HasRoof && friend.RoofRadius <= RoofDistance)
            {
                friend.HasRoof = FindRoof(friend);
                friend.RoofRadius += .9f;
            }
            if (!friend.HasRoof) return false;
            WalkTo(friend, friend.Roof, rally != null ? RallyPace : RoofPace);
            return true;
        }

        private static bool Crowds(Vector3 spot, Vector3 nilo, float space) =>
            Mathf.Abs(spot.y - nilo.y) < 1f && CompanionTrail.Flat(spot - nilo).magnitude < space;

        private bool FindRoof(Companion friend)
        {
            int turns = Mathf.CeilToInt(friend.RoofRadius * 2f * Mathf.PI / .9f);
            float nearest = float.PositiveInfinity;
            for (int turn = 0; turn < turns; turn++)
            {
                Vector3 sample = friend.RoofFrom + Quaternion.Euler(0f, turn * 360f / turns, 0f) * Vector3.forward * friend.RoofRadius;
                if (!Ground(sample, 1.2f, out Vector3 spot) || CompanionTrail.Flat(spot - sample).magnitude > .4f) continue;
                float away = (spot - friend.Root.position).sqrMagnitude;
                if (away >= nearest || !scenes.Shelter.Covered(spot) || Waiting && BuildingReveal.At(spot) == place ||
                    TakenRoof(friend, spot) || !Connected(friend.Root.position, spot, out float length) || length > RoofDistance * 2f) continue;
                nearest = away;
                friend.Roof = spot;
            }
            return nearest < float.PositiveInfinity;
        }

        private bool TakenRoof(Companion friend, Vector3 spot) => Taken(friend, spot) || Array.Exists(companions,
            other => other != friend && other.HasRoof && CompanionTrail.Flat(other.Roof - spot).magnitude < .9f);

        private void Enter(BuildingReveal next, Vector3 nilo)
        {
            place = next;
            Waiting = false;
            foreach (Companion friend in companions) friend.HasPost = false;
            if (next == null) return;
            bool outside = trail.Latest(point => !next.ContainsPoint(point), out Vector3 door);
            Waiting = outside ? !Welcomes(next, door, nilo) :
                !regroupingAtShelter || FreeArea(next) < RoomForThree;
            if (!Waiting || !outside) return;
            foreach (Companion friend in companions)
            {
                trail.Behind(door, friend.File, out Vector3 point, out Vector3 heading);
                Vector3 right = Vector3.Cross(Vector3.up, heading.sqrMagnitude > 0f ? heading
                    : CompanionTrail.Flat(nilo - door).normalized) * (friend.Side * 1.7f);
                friend.HasPost = Ground(point + right, .4f, out friend.Post) || Ground(point, .8f, out friend.Post);
            }
        }

        private bool Welcomes(BuildingReveal building, Vector3 door, Vector3 nilo)
        {
            if (!Ground(nilo, 1f, out Vector3 inside) || !Ground(door, 1f, out Vector3 outside)) return false;
            if (!rooms.TryGetValue(building, out float area)) rooms[building] = area = FreeArea(building);
            return area >= RoomForThree && Connected(outside, inside, out _);
        }

        /// <summary>Área do piso de entrada em que alguém consegue andar, em m².</summary>
        internal static float FreeArea(BuildingReveal building)
        {
            const float cell = .5f;
            Bounds room = building.EntryBounds;
            int free = 0;
            for (float x = room.min.x + cell * .5f; x < room.max.x; x += cell)
                for (float z = room.min.z + cell * .5f; z < room.max.z; z += cell)
                {
                    Vector3 point = building.transform.TransformPoint(new Vector3(x, room.min.y + .3f, z));
                    if (NavMesh.SamplePosition(point, out NavMeshHit hit, .6f, NavMesh.AllAreas) &&
                        CompanionTrail.Flat(hit.position - point).sqrMagnitude < .0025f) free++;
                }
            return free * cell * cell;
        }

        // Reaparecer

        // No corte ou com a tela escura, quem ficou para trás já aparece ao lado.
        private bool regroupingAtShelter, takingCover;

        internal void RegroupAfterCapture()
        {
            cut = true;
            trail.Clear();
            regroupingAtShelter = true;
            takingCover = (panels.Player.position - PoliceDock.Cover).sqrMagnitude < .25f;
            place = null;
            Waiting = false;
            foreach (var friend in companions)
            {
                friend.HasPost = false;
                friend.Away = true;
            }
        }

        private void Regroup(Companion friend, Vector3 nilo)
        {
            friend.Away = false;
            if (friend.Gone) return;
            if (takingCover)
            {
                var spot = PoliceDock.Cover + (friend.Name == "Lara" ? PoliceDock.Lara : PoliceDock.Breno);
                if (Ground(spot, .45f, out var feet) && friend.Walker.PlaceAt(feet, Quaternion.Euler(0, 163, 0)))
                {
                    Stop(friend);
                    return;
                }
            }
            if (gathering && Waiting && friend.HasPost)
            {
                Vector3 toward = CompanionTrail.Flat(nilo - friend.Post);
                friend.Walker.PlaceAt(friend.Post, toward.sqrMagnitude > .01f ? Quaternion.LookRotation(toward) : friend.Root.rotation);
                return;
            }
            Vector3 offset = friend.Root.position - nilo;
            if (Waiting || !gathering && Time.time > regroupUntil ||
                CompanionTrail.Flat(offset).magnitude <= StillNear && Mathf.Abs(offset.y) < 2f) return;
            PlaceNear(friend, nilo);
        }

        private void PlaceNear(Companion friend, Vector3 nilo)
        {
            if (!Ground(nilo, 1.5f, out Vector3 center)) return;
            Vector3 back = -player.transform.forward;
            for (float radius = friend.Abreast; radius <= 4f; radius += .6f)
                for (int turn = 0; turn < 12; turn++)
                {
                    // Primeiro atrás dele, do lado de cada um; depois abre o leque.
                    float angle = 28f * -Mathf.Sign(friend.Side) + 30f * ((turn + 1) / 2) * (turn % 2 == 0 ? 1f : -1f);
                    Vector3 sample = center + Quaternion.Euler(0f, angle, 0f) * back * radius;
                    if (!Ground(sample, .3f, out Vector3 spot) || Taken(friend, spot) ||
                        (place != null && BuildingReveal.At(spot) != place) ||
                        NavMesh.Raycast(center, spot, out _, NavMesh.AllAreas)) continue;
                    if (friend.Walker.PlaceAt(spot, player.transform.rotation)) Stop(friend);
                    return;
                }
        }

        private void Rejoin(Companion friend, Vector3 nilo)
        {
            if (!Ground(nilo, 1.5f, out Vector3 center)) return;
            for (float back = 6f; back <= 26f; back += 1f)
            {
                if (!trail.Behind(nilo, back, out Vector3 point, out _)) break;
                if (TryRejoin(friend, point, center)) return;
            }
            for (float radius = 9f; radius <= 21f; radius += 3f)
                for (int turn = 0; turn < 12; turn++)
                    if (TryRejoin(friend, center + Quaternion.Euler(0f, turn * 30f, 0f) * Vector3.forward * radius, center)) return;
        }

        private bool TryRejoin(Companion friend, Vector3 point, Vector3 nilo)
        {
            if (!Ground(point, 1.5f, out Vector3 spot) || Seen(spot) || Taken(friend, spot) ||
                !Connected(spot, nilo, out float length) || length > 32f) return false;
            Vector3 toward = CompanionTrail.Flat(nilo - spot);
            if (!friend.Walker.PlaceAt(spot, Quaternion.LookRotation(toward))) return false;
            friend.Stuck = 0f;
            return true;
        }

        private bool Seen(Vector3 feet)
        {
            Camera view = session.CameraRig != null ? session.CameraRig.ViewCamera : null;
            if (view == null) return true;
            const float margin = .05f;
            foreach (float height in new[] { 0f, 1.7f })
            {
                Vector3 point = view.WorldToViewportPoint(feet + Vector3.up * height);
                if (point.z > 0f && point.x > -margin && point.x < 1f + margin && point.y > -margin && point.y < 1f + margin)
                    return true;
            }
            return false;
        }

        private bool Ground(Vector3 point, float reach, out Vector3 ground)
        {
            bool found = NavMesh.SamplePosition(point, out NavMeshHit hit, reach, NavMesh.AllAreas);
            // Sozinhos, os dois não vão para dentro de casa em que Nilo não entra.
            BuildingReveal house = found ? BuildingReveal.At(hit.position) : null;
            if (house != null && house != place && panels.Dialogue.HouseClosed(house.DisplayName)) found = false;
            ground = found ? hit.position : point;
            return found;
        }

        private bool Connected(Vector3 from, Vector3 to, out float length)
        {
            length = 0f;
            if (!NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            Vector3[] corners = path.corners;
            for (int i = 1; i < corners.Length; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
            return true;
        }

        private void OnDisable()
        {
            errand = null;
            foreach (Companion friend in companions)
                if (friend.Held) Leave(friend);
        }
    }
}
