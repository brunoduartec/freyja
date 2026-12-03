using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Freyja.SmartObjects;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;

namespace Freyja.NpcScheduling.Tests
{
    // Spec 132 / T002: reproduz o defeito de contrato de FindTargets (targetId tratado como região).
    // Com IDs distintos (ObjectId de instância × região), o teste de instância deve FALHAR até a correção (T007).
    // O teste regional é o regressivo e deve continuar passando.
    // Tipos de Assembly-CSharp (NpcScheduling/Prototype) não são referenciáveis por asmdef: acesso por reflexão.
    public sealed class NpcUnityActivityPortsFindTargetsTests
    {
        private const string PortsType = "Freyja.NpcScheduling.Unity.NpcUnityActivityPorts";
        private const string WalkerType = "Freyja.Prototype.IslandWaypointWalker";
        private const string NetworkType = "Freyja.Prototype.IslandWaypointNetwork";
        private const string BindingsType = "Freyja.NpcScheduling.Unity.NpcAnimatorBindings";
        private const string LocationsType = "Freyja.NpcScheduling.Unity.NpcLocationRegistry";
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private const string NpcId = "npc_world_test";
        private const string Region = "village_square";
        private const string EastId = "npc_world_bench_east";
        private const string WestId = "npc_world_bench_west";

        private readonly List<GameObject> created = new List<GameObject>();
        private readonly List<SmartObject> benches = new List<SmartObject>();
        private NavMeshDataInstance navMesh;
        private Component ports;

        [SetUp]
        public void SetUp()
        {
            // Chão baked em Edit Mode: HasCompletePath exige NavMesh para aceitar candidatos.
            navMesh = NavMesh.AddNavMeshData(BakeGround());
            ports = BuildActor();
            benches.Add(CreateBench(EastId, new Vector3(10f, 0f, 0f)));
            benches.Add(CreateBench(WestId, new Vector3(-10f, 0f, 0f)));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (SmartObject bench in benches)
                if (bench != null) SmartObjectRegistry.Unregister(bench);
            benches.Clear();
            if (navMesh.valid) navMesh.Remove();
            foreach (GameObject item in created)
                if (item != null) UnityEngine.Object.DestroyImmediate(item);
            created.Clear();
        }

        [Test]
        public void FindTargetsUsesTheIndicatedInstanceWhenTargetIdIsAnObjectId()
        {
            List<string> targetIds = FindTargetIds(EastId, "sit");

            Assert.That(targetIds.Count, Is.GreaterThan(0),
                "targetId é ObjectId de instância (npc_world_bench_east): deve achar o banco leste; hoje é tratado como região.");
            Assert.That(targetIds, Is.All.EqualTo(EastId),
                "Só os slots da instância indicada podem ser candidatos.");
        }

        [Test]
        public void FindTargetsKeepsRegionalFilterForLegacyRegionIds()
        {
            List<string> targetIds = FindTargetIds(Region, "sit");

            Assert.That(targetIds, Is.EquivalentTo(new[] { EastId, WestId }),
                "Receita regional legada (region village_square) deve listar os dois bancos da região.");
        }

        // spec 132 (FR-005) / T006 (a): mesma região, dois bancos. A instância indicada não pode puxar o vizinho.
        [Test]
        public void FindTargetsInstanceExcludesTheOtherBenchInTheSameRegion()
        {
            Assert.That(FindTargetIds(WestId, "sit"), Is.Not.Empty.And.All.EqualTo(WestId),
                "ObjectId do banco oeste deve escolher só o oeste, mesmo com o leste na mesma região.");
            Assert.That(FindTargetIds(EastId, "sit"), Is.Not.Empty.And.All.EqualTo(EastId),
                "ObjectId do banco leste deve escolher só o leste.");
        }

        // spec 132 (FR-005) / T006 (c): alvo desconhecido devolve vazio e o diagnóstico diz qual interpretação foi usada.
        [Test]
        public void FindTargetsUnknownTargetReturnsEmptyAndDiagnosesRegionInterpretation()
        {
            Assert.That(FindTargetIds("npc_world_unknown", "sit"), Is.Empty);
            StringAssert.Contains("região 'npc_world_unknown'", Describe("npc_world_unknown", "sit"));
        }

        [Test]
        public void DescribeTargetNamesInstanceInterpretationForAnObjectId()
        {
            StringAssert.Contains("instância 'npc_world_bench_east'", Describe(EastId, "sit"));
        }

        // spec 132 (FR-006) / T006 (d): capability fora de ActivityIds não cai para região nem para outro objeto; diagnostica.
        [Test]
        public void FindTargetsRejectsCapabilityMissingFromActivityIdsWithClearDiagnostic()
        {
            Assert.That(FindTargetIds(EastId, "fish"), Is.Empty);
            Assert.That(FindTargetIds(Region, "fish"), Is.Empty,
                "Sem fallback silencioso: capability sem slot compatível não acha nada, nem por região.");
            string instance = Describe(EastId, "fish");
            StringAssert.Contains("instância 'npc_world_bench_east'", instance);
            StringAssert.Contains("capability 'fish' ausente de ActivityIds", instance);
            StringAssert.Contains("capability 'fish' ausente de ActivityIds", Describe(Region, "fish"));
        }

        // spec 132 (FR-006) / T006 (e): a atividade da agenda (ex.: studio_*) não entra em FindTargets; quem casa é a capability com ActivityIds do slot.
        [Test]
        public void FindTargetsMatchesSlotCapabilityNotTheScheduledActivityId()
        {
            const string scheduledActivity = "studio_test_sit";
            Assert.That(FindTargetIds(EastId, "sit"), Is.Not.Empty,
                "Atividade publicada " + scheduledActivity + " com capability sit (slot com sit) deve ser suportada.");
            Assert.That(FindTargetIds(EastId, scheduledActivity), Is.Empty,
                "O id da atividade publicada não é capability: sem ActivityIds próprio no slot, não casa.");
            StringAssert.Contains("ausente de ActivityIds", Describe(EastId, scheduledActivity));
        }

        private string Describe(string targetId, string capability)
        {
            return (string)Call(ports, "DescribeTarget", targetId, capability);
        }

        // FindTargets devolve IList<ActivityCandidate> (Assembly-CSharp): lê TargetId (campo público) por reflexão.
        private List<string> FindTargetIds(string targetId, string capability)
        {
            object candidates = Call(ports, "FindTargets", targetId, capability, NpcId);
            var ids = new List<string>();
            foreach (object item in (IEnumerable)candidates)
                ids.Add((string)item.GetType().GetField("TargetId").GetValue(item));
            return ids;
        }

        private Component BuildActor()
        {
            GameObject networkGo = NewRoot("waypoint-network");
            Component network = networkGo.AddComponent(Find(NetworkType));

            GameObject actorGo = NewRoot("npc-actor");
            actorGo.transform.position = Vector3.zero;
            // IslandWaypointWalker exige NavMeshAgent (RequireComponent adiciona).
            Component walker = actorGo.AddComponent(Find(WalkerType));
            Set(walker, "network", network);
            Component bindings = actorGo.AddComponent(Find(BindingsType));
            var owner = actorGo.AddComponent<SmartObjectReservationOwner>();
            Component actorPorts = actorGo.AddComponent(Find(PortsType));
            Set(actorPorts, "idleDestinationPointId", "idle_test");

            GameObject locationsGo = NewRoot("npc-locations");
            Component locations = locationsGo.AddComponent(Find(LocationsType));
            Set(locations, "waypointNetwork", network);

            networkGo.SetActive(true);
            locationsGo.SetActive(true);
            actorGo.SetActive(true);
            Call(actorPorts, "Initialize", NpcId, owner, locations, bindings, actorGo.transform);
            return actorPorts;
        }

        private SmartObject CreateBench(string objectId, Vector3 position)
        {
            GameObject go = NewRoot(objectId);
            go.transform.position = position;
            Transform approach = NewChild(go.transform, "approach", position + new Vector3(0f, 0f, 2f));
            Transform pose = NewChild(go.transform, "pose", position + new Vector3(0f, 0f, 1f));

            SmartObject obj = go.AddComponent<SmartObject>();
            var slot = new InteractionSlot();
            Set(slot, "slotId", "sit-seat");
            Set(slot, "activityIds", new List<string> { "sit" });
            Set(slot, "approach", approach);
            Set(slot, "pose", pose);
            Set(obj, "objectId", objectId);
            Set(obj, "regionId", Region);
            Set(obj, "slots", new List<InteractionSlot> { slot });
            go.SetActive(true);
            // Edit Mode não despacha OnEnable de scripts runtime; o registro é explícito (mesmo padrão de SmartObjectRegistryTests).
            SmartObjectRegistry.Register(obj);
            return obj;
        }

        private GameObject NewRoot(string name)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            created.Add(go);
            return go;
        }

        private static Transform NewChild(Transform parent, string name, Vector3 worldPosition)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.position = worldPosition;
            return child.transform;
        }

        // Chão de 120 × 120 m com topo em y = 0, Walkable (área 0).
        private static NavMeshData BakeGround()
        {
            var sources = new List<NavMeshBuildSource>
            {
                new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box,
                    transform = Matrix4x4.TRS(new Vector3(0f, -0.5f, 0f), Quaternion.identity, Vector3.one),
                    size = new Vector3(120f, 1f, 120f),
                    area = 0
                }
            };
            return NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0), sources,
                new Bounds(Vector3.zero, new Vector3(160f, 10f, 160f)), Vector3.zero, Quaternion.identity);
        }

        // Tipo de Assembly-CSharp, localizado em tempo de execução (o asmdef de teste não o referencia).
        private static Type Find(string name)
        {
            Type type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);
            Assert.That(type, Is.Not.Null, "tipo ausente: " + name);
            return type;
        }

        private static object Call(object target, string method, params object[] args)
        {
            MethodInfo info = target.GetType().GetMethod(method, Members);
            Assert.That(info, Is.Not.Null, "método ausente: " + method);
            try
            {
                return info.Invoke(target, args);
            }
            catch (TargetInvocationException e)
            {
                throw e.InnerException ?? e;
            }
        }

        private static void Set(object target, string field, object value)
        {
            FieldInfo info = target.GetType().GetField(field, Members);
            Assert.That(info, Is.Not.Null, "campo ausente: " + target.GetType().Name + "." + field);
            info.SetValue(target, value);
        }
    }
}
