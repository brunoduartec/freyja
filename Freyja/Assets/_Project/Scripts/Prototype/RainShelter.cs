using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Freyja.Environment;
using Freyja.NpcScheduling;
using Freyja.NpcScheduling.Unity;
using Freyja.Prototype.Cinematics;
using Freyja.SmartObjects;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace Freyja.Prototype
{
    /// <summary>
    /// Moradores fogem da chuva (spec 245). Quem tem, na hora, um trabalho coberto corre para ele e segue a rotina. Os
    /// outros correm para um ponto coberto próprio, em casa, e ficam lá com a rotina suspensa até a chuva passar.
    /// Lara e Breno são do <see cref="CompanionParty"/> enquanto andam com Nilo. Criado pelo <see cref="CinematicDirector"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RainShelter : MonoBehaviour
    {
        private const float StepSeconds = .2f;
        private const float RunSpeed = 5.2f, WalkSpeed = 1.6f;
        private const float ArrivalDistance = .35f, WorkDistance = 1.2f;
        private const float RefugeDistance = 45f;
        private const float StuckSeconds = 4f, RetrySeconds = 5f;
        // Ninguém sai de casa no mesmo instante quando a chuva passa.
        private const float LeaveSpread = 6f;
        private const float RoofHeight = 25f, HeadHeight = 1.9f, BodyRadius = .3f;
        private const float SpotStep = .9f, SpotSpacing = .9f, WallClearance = .3f;
        private const int RoutineAreas = NavMesh.AllAreas & ~(1 << IslandWaypointNetwork.SeamArea);

        private static readonly Vector3[] BodyPoints =
        {
            Vector3.zero, Vector3.right * BodyRadius, Vector3.left * BodyRadius, Vector3.forward * BodyRadius, Vector3.back * BodyRadius
        };

        private sealed class Resident
        {
            public NpcActivityController Routine;
            public IslandWaypointWalker Walker;
            public NpcAnimationDriver Motion;
            public NpcUnityActivityPorts Ports;
            public RainGuard Guard;
            public Transform Home;
            // Ponto coberto próprio. Fica o mesmo a partida inteira.
            public Transform Shelter;
            public string ShelterName = "";
            public bool Searched, AtHome;
            // Lugar no refúgio desta chuva. Vale antes do abrigo próprio.
            public Vector3 Guest;
            public bool HasGuest, SoughtGuest;
            // Trabalho da agenda atual.
            public string Intent;
            public bool Works;
            public Vector3 WorkPlace;
            // A suspensão da rotina é nossa.
            public bool Held, Crossing, Dry, Fleeing;
            public float NextStep, LeaveAt, Stuck, RetryAt;
            // Medidas do aceite, zeradas a cada chuva.
            public float StoodInRain, WorstStood, ShelteredAfter;
            public Transform Body => Routine.transform;
        }

        private readonly List<Resident> residents = new List<Resident>();
        private CinematicDirector scenes;
        private IslandInterfacePanels panels;
        private CaisSessionController session;
        private NavMeshPath path;
        private BuildingReveal[] buildings;
        private int solid;
        private bool raining;
        private float rainStarted;
        private int searchedFrame = -1;

        /// <summary>Quem está ao ar livre por perto corre para cá em vez de ir para casa. Nulo desfaz.</summary>
        internal BuildingReveal Refuge { get; set; }

        internal void Init(CinematicDirector director, IslandInterfacePanels owner, CaisSessionController current)
        {
            scenes = director;
            panels = owner;
            session = current;
            path = new NavMeshPath();
            // O mesmo que para as gotas em HeavyRain.
            solid = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Mina", "CaisPlayer", "Water");
        }

        private void Update()
        {
            RainGuard.Paused = scenes != null && scenes.Staged;
            if (panels == null || panels.Dialogue == null) return;
            if (IslandWeather.Raining != raining)
            {
                raining = IslandWeather.Raining;
                if (raining) StartRain();
                else foreach (Resident resident in residents) resident.LeaveAt = Time.time + Random.Range(0f, LeaveSpread);
            }
            if (residents.Count == 0 || scenes.Staged) return;
            foreach (Resident resident in residents)
            {
                if (resident.Routine == null || Time.time < resident.NextStep) continue;
                resident.NextStep = Time.time + StepSeconds;
                Step(resident);
            }
        }

        private void StartRain()
        {
            rainStarted = Time.time;
            foreach (NpcActivityController routine in FindObjectsByType<NpcActivityController>(FindObjectsSortMode.None))
            {
                if (residents.Exists(known => known.Routine == routine)) continue;
                if (!routine.TryGetComponent(out IslandWaypointWalker walker)) continue;
                residents.Add(new Resident
                {
                    Routine = routine,
                    Walker = walker,
                    Motion = routine.GetComponent<NpcAnimationDriver>(),
                    Ports = routine.GetComponent<NpcUnityActivityPorts>(),
                    Guard = RainGuard.For(routine),
                    // Cada um decide num quadro diferente.
                    NextStep = Time.time + residents.Count % 12 * StepSeconds / 12f
                });
            }
            foreach (Resident resident in residents)
            {
                resident.StoodInRain = resident.WorstStood = 0f;
                resident.ShelteredAfter = -1f;
                resident.Intent = null;
                resident.HasGuest = resident.SoughtGuest = false;
            }
        }

        private void Step(Resident resident)
        {
            NpcActivityController routine = resident.Routine;
            bool ours = routine.isActiveAndEnabled && routine.IsReady && routine.HasWorldSnapshot && routine.CurrentIntent != null &&
                (scenes.Party == null || !scenes.Party.Escorts(routine)) && !scenes.AtNight;
            if (!ours)
            {
                Release(resident);
                return;
            }
            if (!resident.Held && (routine.Suspended || !raining)) return;

            Vector3 here = resident.Body.position;
            resident.Dry = Covered(here);
            // Quem fala com Nilo termina a conversa antes de correr.
            if (panels.Dialogue.Partner == resident.Body)
            {
                if (resident.Held) resident.Walker.Halt();
                Protect(resident, false);
                return;
            }
            if (!raining)
            {
                Protect(resident, false);
                if (Time.time >= resident.LeaveAt) Release(resident);
                return;
            }
            Measure(resident);

            ActivityIntent intent = routine.CurrentIntent;
            if (resident.Intent != intent.Identity)
            {
                resident.Intent = intent.Identity;
                resident.Works = FindWork(intent, here, out resident.WorkPlace);
            }
            // Quem já tem o lugar de trabalho reservado fica com a rotina, mesmo longe do primeiro ponto que achamos.
            bool busy = !resident.Held && resident.Ports != null && resident.Ports.HoldsSmartObject;
            if (resident.Works && resident.Dry && (busy || AtWork(here, resident.WorkPlace)))
            {
                Release(resident);
                return;
            }
            if (!resident.Held)
            {
                resident.Held = true;
                resident.Stuck = resident.RetryAt = 0f;
                routine.Suspend("rain");
            }
            if (!resident.Works && !resident.SoughtGuest && Refuge != null)
            {
                resident.SoughtGuest = true;
                resident.HasGuest = Away(Refuge, here) <= RefugeDistance * RefugeDistance && FindSpot(Refuge, here, out resident.Guest);
            }
            if (!resident.Works && !resident.HasGuest && !resident.Searched && !FindShelter(resident)) return;
            if (!resident.Works && !resident.HasGuest && resident.Shelter == null) return;
            // Levantar e soltar o que segura vem antes de correr.
            if (resident.Motion != null && resident.Motion.IsPerformingAction ||
                routine.CurrentActivitySnapshot?.HasResidualOwnership == true) return;
            Run(resident, here, resident.Works ? resident.WorkPlace : resident.HasGuest ? resident.Guest : resident.Shelter.position);
            // Na travessia da ilhota ele anda no passo da rotina, dentro da mina: mãos livres.
            Protect(resident, resident.Walker.Following && !resident.Dry);
        }

        private void Run(Resident resident, Vector3 here, Vector3 goal)
        {
            IslandWaypointWalker walker = resident.Walker;
            if (resident.Crossing)
            {
                if (walker.IsWalking) return;
                resident.Crossing = false;
            }
            float left = Flat(goal - here);
            if (left < ArrivalDistance && Mathf.Abs(goal.y - here.y) < 1f)
            {
                walker.Halt();
                resident.Stuck = 0f;
                return;
            }
            if (!walker.Following)
            {
                if (Time.time < resident.RetryAt) return;
                resident.RetryAt = Time.time + RetrySeconds;
                // A ilhota só se liga à ilha pela mina, e essa passagem é da caminhada de rotina.
                if (!resident.Works && !resident.HasGuest && !Connected(here, goal))
                {
                    resident.Crossing = walker.TryMoveTo(resident.Shelter);
                    if (!resident.Crossing)
                        Debug.LogWarning("RainShelter: " + resident.Routine.NpcId + " sem caminho até o abrigo (" + walker.LastReason + ").", resident.Routine);
                    return;
                }
                walker.BeginFollowing(40 + residents.IndexOf(resident) % 40);
                if (!walker.Following) return;
            }
            bool moving = walker.Steer(goal, resident.Dry && left < 6f ? WalkSpeed : RunSpeed, true);
            resident.Stuck = moving && walker.Velocity.sqrMagnitude < .09f ? resident.Stuck + StepSeconds : 0f;
            if (resident.Stuck < StuckSeconds || Seen(here) || Seen(goal)) return;
            resident.Stuck = 0f;
            walker.PlaceAt(goal, resident.Body.rotation);
        }

        // Mãos no rosto só ao ar livre. Quem corre não para para conversar.
        private static void Protect(Resident resident, bool wet)
        {
            resident.Fleeing = wet && resident.Walker.Velocity.sqrMagnitude > .09f;
            if (resident.Guard != null) resident.Guard.Raised = wet;
        }

        /// <summary>Corre para o abrigo: a conversa fica para quando ele chegar.</summary>
        internal bool Flees(Transform body)
        {
            if (body == null) return false;
            foreach (Resident resident in residents)
                if (resident.Fleeing && resident.Routine != null && resident.Body == body) return true;
            return false;
        }

        private static void Release(Resident resident)
        {
            if (!resident.Held) return;
            Protect(resident, false);
            resident.Held = resident.Crossing = false;
            if (resident.Routine == null) return;
            if (resident.Walker != null)
            {
                resident.Walker.EndFollowing();
                if (resident.Walker.IsWalking) resident.Walker.Stop();
            }
            resident.Routine.EndSuspension();
        }

        private void Measure(Resident resident)
        {
            if (resident.Dry)
            {
                resident.StoodInRain = 0f;
                if (resident.ShelteredAfter < 0f) resident.ShelteredAfter = Time.time - rainStarted;
                return;
            }
            resident.ShelteredAfter = -1f;
            bool standing = resident.Walker.Velocity.sqrMagnitude < .09f;
            resident.StoodInRain = standing ? resident.StoodInRain + StepSeconds : 0f;
            resident.WorstStood = Mathf.Max(resident.WorstStood, resident.StoodInRain);
        }

        // Onde

        /// <summary>Dentro de uma construção, ou com telhado sobre o corpo inteiro. Um poste ou um tronco cobre só um dos pontos.</summary>
        internal bool Covered(Vector3 feet)
        {
            // Nem toda casa tem colisor no telhado.
            if (BuildingReveal.At(feet) != null) return true;
            // De cima para baixo: as malhas das casas só têm colisão do lado de fora.
            foreach (Vector3 offset in BodyPoints)
                if (!Physics.Raycast(feet + offset + Vector3.up * RoofHeight, Vector3.down, RoofHeight - HeadHeight, solid,
                        QueryTriggerInteraction.Ignore)) return false;
            return true;
        }

        private static bool AtWork(Vector3 here, Vector3 work)
        {
            BuildingReveal building = BuildingReveal.At(work);
            return building != null ? BuildingReveal.At(here) == building : Flat(work - here) < WorkDistance;
        }

        // Só vale como abrigo o trabalho com todos os lugares cobertos: a rotina escolhe o lugar sozinha.
        private bool FindWork(ActivityIntent intent, Vector3 from, out Vector3 place)
        {
            place = from;
            if (string.IsNullOrWhiteSpace(intent.TargetId)) return false;
            IReadOnlyList<SmartObject> objects = SmartObjectRegistry.HasObjectId(intent.TargetId)
                ? SmartObjectRegistry.GetRegisteredObjects(objectId: intent.TargetId)
                : SmartObjectRegistry.GetRegisteredObjects(regionId: intent.TargetId);
            float nearest = float.PositiveInfinity;
            foreach (SmartObject item in objects)
            {
                if (item == null) continue;
                foreach (InteractionSlot slot in item.Slots)
                {
                    if (slot == null || slot.Approach == null || slot.Pose == null || !slot.SupportsActivity(intent.ActivityId)) continue;
                    if (!Covered(slot.Approach.position) || !Covered(slot.Pose.position)) return false;
                    float distance = (slot.Approach.position - from).sqrMagnitude;
                    if (distance >= nearest) continue;
                    nearest = distance;
                    place = slot.Approach.position;
                }
            }
            return nearest < float.PositiveInfinity;
        }

        // Um morador por quadro. Primeiro o ponto de casa, depois a construção mais próxima dele e, por fim, qualquer uma.
        private bool FindShelter(Resident resident)
        {
            if (searchedFrame == Time.frameCount) return false;
            searchedFrame = Time.frameCount;
            resident.Searched = true;
            if (resident.Ports == null || !resident.Ports.TryGetHome(out resident.Home))
            {
                Debug.LogWarning("RainShelter: " + resident.Routine.NpcId + " sem ponto de casa.", resident.Routine);
                return true;
            }
            Vector3 home = resident.Home.position;
            if (Covered(home) && Vacant(home) && NavMesh.SamplePosition(home, out NavMeshHit door, .65f, RoutineAreas) && Covered(door.position))
            {
                Settle(resident, door.position, null);
                return true;
            }
            var nearest = new List<BuildingReveal>(Buildings);
            nearest.RemoveAll(building => building == null || !building.isActiveAndEnabled);
            nearest.Sort((first, second) => Away(first, home).CompareTo(Away(second, home)));
            for (int i = 0; i < nearest.Count; i++)
            {
                if (!FindSpot(nearest[i], home, out Vector3 spot)) continue;
                Settle(resident, spot, nearest[i]);
                resident.AtHome = i == 0;
                return true;
            }
            Debug.LogWarning("RainShelter: nenhum lugar coberto para " + resident.Routine.NpcId + ".", resident.Routine);
            return true;
        }

        private void Settle(Resident resident, Vector3 spot, BuildingReveal building)
        {
            resident.Shelter = new GameObject("Abrigo " + resident.Routine.NpcId).transform;
            resident.Shelter.SetParent(transform, false);
            resident.Shelter.position = spot;
            if (building == null) building = BuildingReveal.At(spot);
            resident.ShelterName = building != null ? building.DisplayName : "ponto de casa";
            resident.AtHome = true;
        }

        private BuildingReveal[] Buildings => buildings ??= FindObjectsByType<BuildingReveal>(FindObjectsSortMode.None);

        /// <summary>A construção mais próxima do ponto.</summary>
        internal BuildingReveal Nearest(Vector3 point)
        {
            BuildingReveal best = null;
            foreach (BuildingReveal building in Buildings)
                if (building != null && building.isActiveAndEnabled && (best == null || Away(building, point) < Away(best, point)))
                    best = building;
            return best;
        }

        private static float Away(BuildingReveal building, Vector3 point)
        {
            Vector3 local = building.transform.InverseTransformPoint(point);
            return (building.transform.TransformPoint(building.EntryBounds.ClosestPoint(local)) - point).sqrMagnitude;
        }

        // O ponto com mais folga de paredes e de vizinhos, alcançável a pé a partir da porta de casa.
        internal bool FindSpot(BuildingReveal building, Vector3 from, out Vector3 spot, float step = SpotStep, Predicate<Vector3> free = null)
        {
            spot = from;
            Bounds room = building.EntryBounds;
            Vector3 scale = building.transform.lossyScale;
            float stepX = step / Mathf.Max(.01f, Mathf.Abs(scale.x)), stepZ = step / Mathf.Max(.01f, Mathf.Abs(scale.z));
            var found = new List<(float Score, Vector3 Point)>();
            for (float x = room.min.x + stepX * .5f; x < room.max.x; x += stepX)
                for (float z = room.min.z + stepZ * .5f; z < room.max.z; z += stepZ)
                {
                    // Rente ao piso, como em CompanionParty.FreeArea: do meio de um cômodo alto não se acha o chão.
                    Vector3 sample = building.transform.TransformPoint(new Vector3(x, room.min.y + .3f, z));
                    if (!NavMesh.SamplePosition(sample, out NavMeshHit hit, .6f, RoutineAreas) || Flat(hit.position - sample) > .3f ||
                        !building.ContainsPoint(hit.position) || !Vacant(hit.position) || !Covered(hit.position) ||
                        free != null && !free(hit.position)) continue;
                    float wall = NavMesh.FindClosestEdge(hit.position, out NavMeshHit edge, RoutineAreas) ? edge.distance : 0f;
                    if (wall < WallClearance) continue;
                    // Longe da porta de casa: quem chega depois ainda precisa entrar.
                    found.Add((Mathf.Min(wall, .8f) + Mathf.Min(Flat(hit.position - from), 6f) * .1f, hit.position));
                }
            found.Sort((first, second) => second.Score.CompareTo(first.Score));
            foreach ((float _, Vector3 point) in found)
            {
                if (!Connected(from, point)) continue;
                spot = point;
                return true;
            }
            return false;
        }

        private bool Vacant(Vector3 point)
        {
            foreach (Resident other in residents)
                if (other.HasGuest && Near(other.Guest, point) || other.Shelter != null && Near(other.Shelter.position, point)) return false;
            return true;
        }

        private static bool Near(Vector3 taken, Vector3 point) =>
            Mathf.Abs(taken.y - point.y) < 1f && Flat(taken - point) < SpotSpacing;

        private bool Connected(Vector3 from, Vector3 to) =>
            NavMesh.SamplePosition(from, out NavMeshHit start, 1.5f, RoutineAreas) &&
            NavMesh.SamplePosition(to, out NavMeshHit end, .65f, RoutineAreas) &&
            NavMesh.CalculatePath(start.position, end.position, RoutineAreas, path) && path.status == NavMeshPathStatus.PathComplete;

        private bool Seen(Vector3 feet)
        {
            Camera view = session.CameraRig != null ? session.CameraRig.ViewCamera : null;
            if (view == null) return true;
            const float margin = .05f;
            for (int i = 0; i < 2; i++)
            {
                Vector3 point = view.WorldToViewportPoint(feet + Vector3.up * (1.7f * i));
                if (point.z > 0f && point.x > -margin && point.x < 1f + margin && point.y > -margin && point.y < 1f + margin) return true;
            }
            return false;
        }

        private static float Flat(Vector3 offset) => new Vector2(offset.x, offset.z).magnitude;

        // Conferência

        /// <summary>Resumo para o painel F6.</summary>
        internal string Status()
        {
            int dry = 0, wet = 0, lost = 0;
            float worst = 0f, last = 0f;
            foreach (Resident resident in residents)
            {
                if (resident.Routine == null || !resident.Routine.isActiveAndEnabled ||
                    scenes.Party != null && scenes.Party.Escorts(resident.Routine)) continue;
                if (resident.Dry) dry++;
                else wet++;
                if (resident.Searched && resident.Shelter == null) lost++;
                worst = Mathf.Max(worst, resident.WorstStood);
                last = Mathf.Max(last, resident.ShelteredAfter);
            }
            return $"{dry} abrigados, {wet} na chuva, {lost} sem abrigo. Último em {last:0} s; parado na chuva por até {worst:0.0} s.";
        }

        /// <summary>Levantamento da etapa 1: telhado de cada casa e de cada trabalho. Pede que já tenha chovido uma vez.</summary>
        internal string Survey()
        {
            var text = new StringBuilder("tipo;id;coberto;abrigo;em casa;x;y;z;pior parado (s);abrigado em (s)\n");
            foreach (Resident resident in residents)
            {
                if (resident.Routine == null) continue;
                bool known = resident.Home != null;
                Vector3 at = resident.Shelter != null ? resident.Shelter.position : known ? resident.Home.position : resident.Body.position;
                Line(text, "casa", resident.Routine.NpcId, known && Covered(resident.Home.position),
                    resident.Shelter != null ? resident.ShelterName : resident.Searched ? "NENHUM" : "ainda não procurou",
                    resident.AtHome ? "sim" : "não", at, resident.WorstStood, resident.ShelteredAfter);
            }
            foreach (SmartObject item in SmartObjectRegistry.GetRegisteredObjects())
            {
                if (item == null || item.ObjectId == null || !item.ObjectId.StartsWith("vida_", StringComparison.Ordinal)) continue;
                bool covered = true;
                foreach (InteractionSlot slot in item.Slots)
                    if (slot != null && slot.Approach != null && slot.Pose != null)
                        covered &= Covered(slot.Approach.position) && Covered(slot.Pose.position);
                BuildingReveal building = BuildingReveal.At(item.transform.position);
                Line(text, "trabalho", item.ObjectId, covered, building != null ? building.DisplayName : "", "", item.transform.position, 0f, 0f);
            }
            return text.ToString();
        }

        private static void Line(StringBuilder text, string kind, string id, bool covered, string place, string home, Vector3 at, float stood, float after) =>
            text.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0};{1};{2};{3};{4};{5:0.0};{6:0.0};{7:0.0};{8:0.0};{9:0.0}",
                kind, id, covered ? "sim" : "não", place, home, at.x, at.y, at.z, stood, after));

        private void OnDisable()
        {
            RainGuard.Paused = false;
            foreach (Resident resident in residents) Release(resident);
        }
    }
}
