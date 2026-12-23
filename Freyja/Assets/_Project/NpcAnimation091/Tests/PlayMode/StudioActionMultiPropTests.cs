#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Freyja.SmartObjects;
using Freyja.Studio.Actions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Freyja.NpcAnimation.Tests
{
    // Spec 119 (T007/T013): vários props por ação (schema v7) no runtime. Dois props com eventos coincidentes, cancelamento em
    // cada intervalo, falha, desativação, dois NPCs independentes, repetição sem acúmulo, transfer (mecanismo do runtime) e
    // atravessar um deslocamento "Ir até" (128) na Ilha_Principal. A ação é montada em código (sem asset permanente).
    public sealed class StudioActionMultiPropTests
    {
        private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private const string UalGuid = "5e220a3c389264677988ae10c5482184";
        private const long EnterLocal = 2857599376137209812L, ExecuteLocal = -2328835098782832033L, ExitLocal = -7321412271681594418L;
        private const string ActionId = "119a0000-0000-4000-8000-000000000119";
        private const string RigGuid = "1c7454b1464f64940a8585f7c956067e";
        private const long RigLocal = 2265145618601765656L;
        private const string BaldeId = "c1190000-0000-4000-8000-00000000000a", VaraId = "c1190000-0000-4000-8000-00000000000b";
        private const string RightPath = "IvoBatista/IvoBatistaRig/mixamorig:Hips/mixamorig:Spine/mixamorig:Spine1/mixamorig:Spine2/mixamorig:RightShoulder/mixamorig:RightArm/mixamorig:RightForeArm/mixamorig:RightHand";
        private const string LeftPath = "IvoBatista/IvoBatistaRig/mixamorig:Hips/mixamorig:Spine/mixamorig:Spine1/mixamorig:Spine2/mixamorig:LeftShoulder/mixamorig:LeftArm/mixamorig:LeftForeArm/mixamorig:LeftHand";
        // Enter 0,83 s, execução 2,0 s, saída 0,87 s. Eventos em tempo local de cada segmento.
        private const float EnterSeconds = 0.8333333730697632f, ExecuteSeconds = 2.0f;

        private ScriptableObject action;
        private GameObject bank, prefabBalde, prefabVara;
        private readonly List<GameObject> npcs = new List<GameObject>();

        private sealed class Npc
        {
            public string Id;
            public GameObject Go;
            public Animator Animator;
            public Component Bindings;
            public Component Ports;
        }

        [SetUp] public void Setup()
        {
            bank = new GameObject("multiprop-test-bank");
            bank.SetActive(false);
            var smartObject = bank.AddComponent<SmartObject>();
            SetPrivate(smartObject, "objectId", "multiprop-test-bank");
            SetPrivate(smartObject, "regionId", "test-region");
            var slots = new List<InteractionSlot>();
            for (var i = 0; i < 2; i++)
            {
                var slot = new InteractionSlot();
                SetPrivate(slot, "slotId", "seat-" + i);
                SetPrivate(slot, "activityIds", new List<string> { "sit" });
                SetPrivate(slot, "approach", CreatePoint("approach-" + i, i * 2f, 0f));
                SetPrivate(slot, "pose", CreatePoint("pose-" + i, i * 2f, 1f));
                slots.Add(slot);
            }
            SetPrivate(smartObject, "slots", slots);
            bank.SetActive(true);
            prefabBalde = new GameObject("TestBalde"); prefabBalde.SetActive(false);
            prefabVara = new GameObject("TestVara"); prefabVara.SetActive(false);

            var actionType = Find("Freyja.Studio.Actions.StudioAction");
            action = ScriptableObject.CreateInstance(actionType);
            actionType.GetField("actionId", Private).SetValue(action, ActionId);
            actionType.GetField("rigSignature", Private).SetValue(action, "33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48");
        }

        [TearDown] public void Cleanup()
        {
            foreach (var go in npcs) if (go) UnityEngine.Object.DestroyImmediate(go);
            npcs.Clear();
            if (bank) UnityEngine.Object.DestroyImmediate(bank);
            if (prefabBalde) UnityEngine.Object.DestroyImmediate(prefabBalde);
            if (prefabVara) UnityEngine.Object.DestroyImmediate(prefabVara);
            if (action) UnityEngine.Object.DestroyImmediate(action);
        }

        private Transform CreatePoint(string name, float x, float z)
        {
            var point = new GameObject(name);
            point.transform.SetParent(bank.transform, false);
            point.transform.localPosition = new Vector3(x, 0f, z);
            return point.transform;
        }

        private static void SetPrivate(object target, string name, object value) =>
            target.GetType().GetField(name, Private).SetValue(target, value);
        private static object GetPrivate(object target, string name) =>
            target.GetType().GetField(name, Private).GetValue(target);

        private static AnimationClip ClipAt(string guid, long localId) =>
            AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)).OfType<AnimationClip>()
                .FirstOrDefault(c => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(c, out string _, out long local) && local == localId);

        private Npc CreateNpc(string id)
        {
            var rig = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(RigGuid))
                .First(a => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(a, out string _, out long local) && local == RigLocal);
            var go = UnityEngine.Object.Instantiate((GameObject)rig);
            go.name = id;
            npcs.Add(go);
            var animator = go.GetComponentInChildren<Animator>(true);
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Project/Art/Animations/NpcSystemDemo/SharedResident.controller");
            var bindings = go.AddComponent(Find("Freyja.NpcScheduling.Unity.NpcAnimatorBindings"));
            SetPrivate(bindings, "animator", animator);
            var owner = go.AddComponent<SmartObjectReservationOwner>();
            var ports = go.AddComponent(Find("Freyja.NpcScheduling.Unity.NpcUnityActivityPorts"));
            SetPrivate(ports, "npcId", id);
            SetPrivate(ports, "animations", bindings);
            SetPrivate(ports, "owner", owner);
            var actions = Array.CreateInstance(action.GetType(), 1);
            actions.SetValue(action, 0);
            SetPrivate(ports, "studioActions", actions);
            return new Npc { Id = id, Go = go, Animator = animator, Bindings = bindings, Ports = ports };
        }

        // Prop de uma instância: encaixe snapshot (mesma conta de 109/129), mão e prefab.
        private object MakeProp(string id, string semantic, string path, GameObject prefab)
        {
            var propType = Find("Freyja.Studio.Actions.StudioActionProp");
            var prop = Activator.CreateInstance(propType);
            SetPrivate(prop, "instanceId", id);
            SetPrivate(prop, "anchorSemanticId", semantic);
            SetPrivate(prop, "anchorNodePath", path);
            SetPrivate(prop, "prefab", prefab);
            SetPrivate(prop, "localPosition", new Vector3(-0.0086f, 0.0033f, 0.0051f));
            SetPrivate(prop, "localRotation", new Quaternion(-0.6528224f, 0.4995052f, -0.5657409f, 0.0652280f));
            SetPrivate(prop, "localScale", new Vector3(0.015f, 0.015f, 0.015f));
            SetPrivate(prop, "localPivot", Vector3.zero);
            return prop;
        }

        // Evento de instância: attach/detach em tempo local de um segmento (0 = entrada, 1 = execução, 2 = saída).
        private object Ev(string id, string instance, string type, int segment, float time)
        {
            var eventType = Find("Freyja.Studio.Actions.StudioActionEvent");
            var ev = Activator.CreateInstance(eventType);
            SetPrivate(ev, "eventId", id);
            SetPrivate(ev, "propInstanceId", instance);
            SetPrivate(ev, "eventType", type);
            SetPrivate(ev, "segmentId", "segment-" + segment);
            SetPrivate(ev, "localTimeSeconds", time);
            return ev;
        }

        // Transfer: destino (mão e ajuste) além do evento comum.
        private object Transfer(string id, string instance, int segment, float time, string semantic, string path, Vector3 position, Quaternion rotation)
        {
            var ev = Ev(id, instance, "transfer", segment, time);
            SetPrivate(ev, "toAnchorSemanticId", semantic);
            SetPrivate(ev, "toAnchorNodePath", path);
            SetPrivate(ev, "toLocalPosition", position);
            SetPrivate(ev, "toLocalRotation", rotation);
            SetPrivate(ev, "toLocalScale", new Vector3(0.015f, 0.015f, 0.015f));
            SetPrivate(ev, "toLocalPivot", Vector3.zero);
            return ev;
        }

        // Ação v7 em três segmentos de clip (entrada, execução, saída), com as instâncias e eventos dados.
        private void BuildAction(string repeatMode, int repeatCount, IList<object> props, IList<object> events)
        {
            var actionType = action.GetType();
            var segmentType = Find("Freyja.Studio.Actions.StudioActionSegment");
            var clips = new[] { (EnterLocal, "enter", EnterSeconds), (ExecuteLocal, "execute", ExecuteSeconds), (ExitLocal, "exit", 0.8666667f) };
            var segments = Array.CreateInstance(segmentType, clips.Length);
            for (var i = 0; i < clips.Length; i++)
            {
                var clip = ClipAt(UalGuid, clips[i].Item1);
                Assert.That(clip, Is.Not.Null, "clip UAL ausente: " + clips[i].Item1);
                var segment = Activator.CreateInstance(segmentType);
                SetPrivate(segment, "segmentId", "segment-" + i);
                SetPrivate(segment, "clipGuid", UalGuid);
                SetPrivate(segment, "clipLocalFileId", clips[i].Item1.ToString());
                SetPrivate(segment, "durationSeconds", clip.length);
                SetPrivate(segment, "clip", clip);
                SetPrivate(segment, "phase", clips[i].Item2);
                segments.SetValue(segment, i);
            }
            SetPrivate(action, "segments", segments);
            SetPrivate(action, "schemaVersion", 7);
            SetPrivate(action, "repeatMode", repeatMode);
            SetPrivate(action, "repeatCount", repeatCount);
            SetPrivate(action, "stopMaxWaitSeconds", 5f);
            var propArray = Array.CreateInstance(Find("Freyja.Studio.Actions.StudioActionProp"), props.Count);
            for (var i = 0; i < props.Count; i++) propArray.SetValue(props[i], i);
            SetPrivate(action, "props", propArray);
            var eventArray = Array.CreateInstance(Find("Freyja.Studio.Actions.StudioActionEvent"), events.Count);
            for (var i = 0; i < events.Count; i++) eventArray.SetValue(events[i], i);
            SetPrivate(action, "events", eventArray);
        }

        // Dois props: balde na mão esquerda e vara na direita, com eventos coincidentes (attach na entrada, detach na saída).
        private void BuildTwoPropAction(string repeatMode = "once", int repeatCount = 0)
        {
            var props = new List<object> { MakeProp(BaldeId, "LeftHand", LeftPath, prefabBalde), MakeProp(VaraId, "RightHand", RightPath, prefabVara) };
            var events = new List<object>
            {
                Ev("e-attach-balde", BaldeId, "attach", 0, 0.2f),
                Ev("e-attach-vara", VaraId, "attach", 0, 0.2f),
                Ev("e-detach-vara", VaraId, "detach", 2, 0.3f),
                Ev("e-detach-balde", BaldeId, "detach", 2, 0.5f),
            };
            BuildAction(repeatMode, repeatCount, props, events);
        }

        private static object BeginStudio(Npc npc, string executionId) =>
            npc.Ports.GetType().GetMethod("Begin").Invoke(npc.Ports, new object[] { "play_animation", npc.Id, executionId, null, null, "studio:" + ActionId, 0d });
        private static string Poll(Npc npc, object operation, string executionId)
        {
            var result = npc.Ports.GetType().GetMethod("Poll").Invoke(npc.Ports, new object[] { operation, npc.Id, executionId, 0d });
            return result.GetType().GetField("Status").GetValue(result).ToString();
        }
        private static bool CancelOperation(Npc npc, object operation, string executionId) =>
            (bool)npc.Ports.GetType().GetMethod("Cancel").Invoke(npc.Ports, new object[] { operation, npc.Id, executionId, 0d });
        private static int PropCount(Npc npc) => ((IDictionary)GetPrivate(npc.Ports, "actionProps")).Count;
        private static string Diag(Npc npc, string where) =>
            "[DIAG119 " + where + "] props=" + PropCount(npc) + " transforms=" + PropTransforms(npc) +
            " state=" + npc.Bindings.GetType().GetProperty("ActionState").GetValue(npc.Bindings) +
            " failure=" + npc.Bindings.GetType().GetProperty("ActionFailure").GetValue(npc.Bindings);
        private static int PropTransforms(Npc npc) => npc.Go.GetComponentsInChildren<Transform>(true).Count(t => t.name == "FreyjaActionProp");

        // Espera o término (Succeeded/Failed/Cancelled) do play_animation; devolve o status final.
        private static IEnumerator RunToEnd(Npc npc, object operation, string executionId, float timeout, Action<string> done)
        {
            var until = Time.realtimeSinceStartup + timeout;
            string status = "Running";
            while (status == "Running" && Time.realtimeSinceStartup < until)
            {
                status = Poll(npc, operation, executionId);
                if (status == "Running") yield return null;
            }
            // Destroy do Unity só efetiva ao fim do quadro: a hierarquia é conferida depois dele.
            yield return null;
            done(status);
        }

        [UnityTest] public IEnumerator TwoPropsAttachTogetherAndAreAllRemovedOnCompletion()
        {
            BuildTwoPropAction();
            var npc = CreateNpc("npc-two");
            var op = BeginStudio(npc, "exec-two");
            Assert.That(op, Is.Not.Null, "a ação com dois props começa");
            yield return new WaitForSeconds(1.0f);
            Assert.That(PropCount(npc), Is.EqualTo(2), "balde e vara anexados ao mesmo tempo");
            Assert.That(PropTransforms(npc), Is.EqualTo(2), "um objeto de prop por instância na cena");
            string status = null;
            yield return RunToEnd(npc, op, "exec-two", 12f, s => status = s);
            Assert.That(status, Is.EqualTo("Succeeded"));
            Assert.That(PropCount(npc), Is.Zero, "conclusão remove todas as instâncias");
            Assert.That(PropTransforms(npc), Is.Zero, "sem resíduo de objetos na cena");
        }

        [UnityTest] public IEnumerator CancelDuringEntryLeavesNoProps()
        {
            BuildTwoPropAction();
            var npc = CreateNpc("npc-cancel-enter");
            var op = BeginStudio(npc, "exec-enter");
            yield return new WaitForSeconds(0.1f);
            Assert.That(CancelOperation(npc, op, "exec-enter"), Is.True, "cancelamento antes do primeiro attach");
            Assert.That(PropCount(npc), Is.Zero);
            Assert.That(PropTransforms(npc), Is.Zero);
        }

        [UnityTest] public IEnumerator CancelDuringExecutionRemovesBothProps()
        {
            BuildTwoPropAction();
            var npc = CreateNpc("npc-cancel-exec");
            var op = BeginStudio(npc, "exec-exec");
            yield return new WaitForSeconds(1.2f);
            Assert.That(PropCount(npc), Is.EqualTo(2), "os dois anexados antes do cancelamento");
            Assert.That(CancelOperation(npc, op, "exec-exec"), Is.True);
            yield return null;
            Assert.That(PropCount(npc), Is.Zero);
            Assert.That(PropTransforms(npc), Is.Zero);
        }

        [UnityTest] public IEnumerator CancelDuringExitRemovesBothPropsAndStaysIdempotent()
        {
            BuildTwoPropAction();
            var npc = CreateNpc("npc-cancel-exit");
            var op = BeginStudio(npc, "exec-exit");
            // Entrada + execução = 2,83 s; 3,0 s cai na saída, antes do primeiro detach (0,3 s da saída).
            yield return new WaitForSeconds(3.0f);
            Assert.That(PropCount(npc), Is.EqualTo(2), "ainda anexados na saída");
            Assert.That(CancelOperation(npc, op, "exec-exit"), Is.True);
            yield return null;
            Assert.That(PropCount(npc), Is.Zero);
            Assert.That(PropTransforms(npc), Is.Zero);
            Assert.That(CancelOperation(npc, op, "exec-exit"), Is.True, "cancelamento repetido é idempotente");
        }

        [UnityTest] public IEnumerator FailureOfOneInstanceReleasesTheOtherToo()
        {
            // Instância "fantasma" (sem prop na ação) no meio da execução: a falha encerra a execução e solta o outro.
            var props = new List<object> { MakeProp(BaldeId, "LeftHand", LeftPath, prefabBalde) };
            var events = new List<object>
            {
                Ev("e-attach-balde", BaldeId, "attach", 0, 0.1f),
                Ev("e-attach-fantasma", "c1190000-0000-4000-8000-0000000000ff", "attach", 0, 0.3f),
                Ev("e-detach-balde", BaldeId, "detach", 2, 0.5f),
            };
            BuildAction("once", 0, props, events);
            var npc = CreateNpc("npc-fail");
            var op = BeginStudio(npc, "exec-fail");
            string status = null;
            yield return RunToEnd(npc, op, "exec-fail", 12f, s => status = s);
            Assert.That(status, Is.EqualTo("Failed"), "instância sem prop na ação falha a execução");
            Assert.That(PropCount(npc), Is.Zero, "falha solta o prop já anexado");
            Assert.That(PropTransforms(npc), Is.Zero);
        }

        [UnityTest] public IEnumerator DeactivatingTheNpcReleasesAllProps()
        {
            BuildTwoPropAction();
            var npc = CreateNpc("npc-deactivate");
            BeginStudio(npc, "exec-deact");
            yield return new WaitForSeconds(1.0f);
            Assert.That(PropCount(npc), Is.EqualTo(2));
            npc.Go.SetActive(false);
            yield return null;
            Assert.That(PropCount(npc), Is.Zero, "desativar o NPC solta todas as instâncias");
            Assert.That(PropTransforms(npc), Is.Zero);
        }

        [UnityTest] public IEnumerator TwoNpcsKeepIndependentProps()
        {
            BuildTwoPropAction();
            var first = CreateNpc("npc-indep-a");
            var second = CreateNpc("npc-indep-b");
            var opA = BeginStudio(first, "exec-a");
            var opB = BeginStudio(second, "exec-b");
            yield return new WaitForSeconds(1.0f);
            Assert.That(PropCount(first), Is.EqualTo(2));
            Assert.That(PropCount(second), Is.EqualTo(2));
            Assert.That(CancelOperation(first, opA, "exec-a"), Is.True);
            Assert.That(PropCount(first), Is.Zero, "cancelar um NPC não mexe no outro");
            Assert.That(PropCount(second), Is.EqualTo(2));
            string status = null;
            yield return RunToEnd(second, opB, "exec-b", 12f, s => status = s);
            Assert.That(status, Is.EqualTo("Succeeded"));
            Assert.That(PropCount(second), Is.Zero);
        }

        [UnityTest] public IEnumerator RepeatedIterationsNeverAccumulateProps()
        {
            // Execução com repetição 2: attach e detach de cada instância dentro de cada iteração.
            var props = new List<object> { MakeProp(BaldeId, "LeftHand", LeftPath, prefabBalde), MakeProp(VaraId, "RightHand", RightPath, prefabVara) };
            var events = new List<object>
            {
                Ev("e-attach-balde", BaldeId, "attach", 1, 0.2f),
                Ev("e-attach-vara", VaraId, "attach", 1, 0.2f),
                Ev("e-detach-vara", VaraId, "detach", 1, 1.0f),
                Ev("e-detach-balde", BaldeId, "detach", 1, 1.1f),
            };
            BuildAction("count", 2, props, events);
            var npc = CreateNpc("npc-repeat");
            var op = BeginStudio(npc, "exec-repeat");
            int peak = 0;
            var until = Time.realtimeSinceStartup + 14f;
            string status = "Running";
            while (status == "Running" && Time.realtimeSinceStartup < until)
            {
                peak = Math.Max(peak, PropCount(npc));
                status = Poll(npc, op, "exec-repeat");
                if (status == "Running") yield return null;
            }
            Assert.That(status, Is.EqualTo("Succeeded"), "count 2 conclui pela contagem");
            Assert.That(peak, Is.LessThanOrEqualTo(2), "nunca mais que uma instância por tipo a cada iteração");
            Assert.That(PropCount(npc), Is.Zero);
            Assert.That(PropTransforms(npc), Is.Zero);
        }

        [UnityTest] public IEnumerator TransferMovesLeftPropToRightHandWithDestinationFit()
        {
            // Mecanismo do runtime (T010): balde na direita e, na saída, transfer para a esquerda com o ajuste de destino.
            // A conferência é local ao osso (mesma conta do attach): posição ≤ 5 mm e rotação ≤ 1°. A capacidade
            // `transfer` continua desabilitada: a equivalência com o preview (gate da 115) não foi registrada.
            var toPosition = new Vector3(0.012f, 0.004f, -0.003f);
            var toRotation = Quaternion.Euler(0f, 30f, 0f);
            var props = new List<object> { MakeProp(BaldeId, "RightHand", RightPath, prefabBalde) };
            var events = new List<object>
            {
                Ev("e-attach-balde", BaldeId, "attach", 0, 0.2f),
                Transfer("e-transfer-balde", BaldeId, 2, 0.1f, "LeftHand", LeftPath, toPosition, toRotation),
                Ev("e-detach-balde", BaldeId, "detach", 2, 0.5f),
            };
            BuildAction("once", 0, props, events);
            var npc = CreateNpc("npc-transfer");
            var op = BeginStudio(npc, "exec-transfer");
            yield return new WaitForSeconds(0.6f);
            var animator = npc.Animator;
            var right = animator.GetBoneTransform(HumanBodyBones.RightHand);
            var left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var root = npc.Go.GetComponentsInChildren<Transform>(true).First(t => t.name == "FreyjaActionProp");
            Assert.That(root.parent, Is.EqualTo(right), "antes da transferência: mão direita");
            Assert.That(Vector3.Distance(root.localPosition, new Vector3(-0.0086f, 0.0033f, 0.0051f)), Is.LessThan(0.005f), "encaixe de origem");
            yield return new WaitForSeconds(2.5f);
            Assert.That(PropCount(npc), Is.EqualTo(1), "a instância continua anexada depois da transferência");
            root = npc.Go.GetComponentsInChildren<Transform>(true).First(t => t.name == "FreyjaActionProp");
            Assert.That(root.parent, Is.EqualTo(left), "depois da transferência: mão esquerda");
            Assert.That(Vector3.Distance(root.localPosition, toPosition), Is.LessThan(0.005f), "posição do destino ≤ 5 mm");
            Assert.That(Quaternion.Angle(root.localRotation, toRotation), Is.LessThan(1f), "rotação do destino ≤ 1°");
            Assert.That(root.localScale.x, Is.EqualTo(0.015f).Within(1e-5f));
            string status = null;
            yield return RunToEnd(npc, op, "exec-transfer", 12f, s => status = s);
            Assert.That(status, Is.EqualTo("Succeeded"));
            Assert.That(PropCount(npc), Is.Zero);
        }
    }

    // T013 (spec 128 + 119): dois props atravessam um deslocamento "Ir até" na Ilha_Principal (Ivo, rota com trechos #0 e #1).
    public sealed class StudioActionMultiPropGotoTests
    {
        private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        private const string LibraryPath = "Assets/_Project/Studio/Actions/StudioActionLibrary.asset";
        private const string SourceActionId = "00d01a44-e3a4-4ae1-804e-c5349822e788";
        private const string FixtureActionId = "119b0000-0000-4000-8000-000000000119";
        private const string IslandPath = "Assets/_Project/Scenes/Ilha_Principal.unity";
        private const string PierPoint = "pier_fishing_point";
        private const string LeftPath = "IvoBatista/IvoBatistaRig/mixamorig:Hips/mixamorig:Spine/mixamorig:Spine1/mixamorig:Spine2/mixamorig:LeftShoulder/mixamorig:LeftArm/mixamorig:LeftForeArm/mixamorig:LeftHand";

        private readonly List<GameObject> spawned = new List<GameObject>();
        private readonly List<StudioAction> fixtures = new List<StudioAction>();
        private Component controller, worldDriver;
        private bool controllerWasEnabled, worldDriverWasEnabled;

        [UnityTearDown] public IEnumerator UnloadIsland() => IslandTestScene.Unload();

        [UnitySetUp] public IEnumerator LoadIsland()
        {
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(IslandPath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return op;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Ilha_Principal"));
            // Erros de CoastalGrass.LateUpdate (NullReference) já existem na cena e não são deste teste.
            LogAssert.ignoreFailingMessages = true;
        }

        [TearDown] public void Cleanup()
        {
            if (controller) ((Behaviour)controller).enabled = controllerWasEnabled;
            controller = null;
            if (worldDriver) ((Behaviour)worldDriver).enabled = worldDriverWasEnabled;
            worldDriver = null;
            foreach (var go in spawned) if (go) UnityEngine.Object.DestroyImmediate(go);
            spawned.Clear();
            foreach (var asset in fixtures) if (asset) UnityEngine.Object.DestroyImmediate(asset);
            fixtures.Clear();
        }

        private static void Set(object target, string name, object value) => target.GetType().GetField(name, Any).SetValue(target, value);
        private static object Get(object target, string name) => target.GetType().GetField(name, Any).GetValue(target);
        private static ScriptableObject Library() => AssetDatabase.LoadAssetAtPath<ScriptableObject>(LibraryPath);

        private (GameObject go, Component ports, Component bindings) Ivo()
        {
            var go = GameObject.Find("/Ilha v3 — teste/Moradores/Ivo Batista");
            Assert.That(go, Is.Not.Null, "Ivo Batista na Ilha_Principal");
            var ctrl = go.GetComponent(Find("Freyja.NpcScheduling.Unity.NpcActivityController"));
            if (ctrl) { controller = ctrl; controllerWasEnabled = ((Behaviour)ctrl).enabled; ((Behaviour)ctrl).enabled = false; }
            // O driver do mundo tickaria o Ivo com a própria execução e disputaria a mesma reserva (residual_cleanup_failed).
            var driver = UnityEngine.Object.FindFirstObjectByType(Find("Freyja.NpcScheduling.Unity.NpcWorldRuntimeDriver")) as Component;
            if (driver) { worldDriver = driver; worldDriverWasEnabled = ((Behaviour)driver).enabled; ((Behaviour)driver).enabled = false; }
            var ports = go.GetComponent(Find("Freyja.NpcScheduling.Unity.NpcUnityActivityPorts"));
            var bindings = go.GetComponentInChildren(Find("Freyja.NpcScheduling.Unity.NpcAnimatorBindings"), true);
            if (ports && Get(ports, "npcId") == null)
            {
                var registry = GameObject.Find("/Ilha v3 — teste/Waypoints da ilha/NPC World Integration v3").GetComponent(Find("Freyja.NpcScheduling.Unity.NpcLocationRegistry"));
                var owner = go.GetComponent<SmartObjectReservationOwner>();
                ports.GetType().GetMethod("Initialize").Invoke(ports, new object[] { "world_ivo", owner, registry, bindings, go.transform });
            }
            return (go, ports, bindings);
        }

        // Ação v7: clip com dois props (balde e vara, mesmo prefab da ação de referência) -> deslocamento -> clip com soltar.
        private StudioAction BuildFixture(string destinationLocation)
        {
            var source = (StudioAction)Library().GetType().GetMethod("Find").Invoke(Library(), new object[] { SourceActionId });
            Assert.That(source, Is.Not.Null, "ação de referência publicada");
            var clipA = source.GetSegment(0).Clip;
            var clipB = source.GetSegment(source.SegmentCount - 1).Clip;
            Assert.That(clipA && clipB, Is.True, "clips de referência");

            var action = ScriptableObject.CreateInstance<StudioAction>();
            fixtures.Add(action);
            var first = new StudioActionSegment();
            Set(first, "segmentId", "b0000000-0000-4000-8000-000000000001");
            Set(first, "clipGuid", "x"); Set(first, "clipLocalFileId", "1");
            Set(first, "durationSeconds", clipA.length); Set(first, "clip", clipA);
            Set(first, "phase", "execute"); Set(first, "speed", 1f); Set(first, "clipIn", 0f); Set(first, "clipOut", clipA.length);
            var goto_ = new StudioActionSegment();
            Set(goto_, "segmentId", "b0000000-0000-4000-8000-000000000002");
            Set(goto_, "kind", "goto"); Set(goto_, "phase", "execute"); Set(goto_, "destinationLocation", destinationLocation);
            Set(goto_, "previewSeconds", 3f); Set(goto_, "durationSeconds", 0f);
            var last = new StudioActionSegment();
            Set(last, "segmentId", "b0000000-0000-4000-8000-000000000003");
            Set(last, "clipGuid", "y"); Set(last, "clipLocalFileId", "1");
            Set(last, "durationSeconds", clipB.length); Set(last, "clip", clipB);
            Set(last, "phase", "execute"); Set(last, "speed", 1f); Set(last, "clipIn", 0f); Set(last, "clipOut", clipB.length);

            Set(action, "actionId", FixtureActionId); Set(action, "actionName", "Fixture multi-prop goto");
            Set(action, "revision", new string('b', 64)); Set(action, "rigSignature", source.RigSignature);
            Set(action, "schemaVersion", 7); Set(action, "repeatMode", "once"); Set(action, "repeatCount", 0);
            Set(action, "segments", new[] { first, goto_, last });
            Set(action, "durationSeconds", clipA.length + clipB.length);

            var propType = Find("Freyja.Studio.Actions.StudioActionProp");
            var props = Array.CreateInstance(propType, 2);
            var balde = Activator.CreateInstance(propType); var vara = Activator.CreateInstance(propType);
            SetField(balde, "instanceId", "c1190000-0000-4000-8000-00000000000a"); SetField(balde, "anchorSemanticId", "LeftHand"); SetField(balde, "anchorNodePath", LeftPath);
            SetField(vara, "instanceId", "c1190000-0000-4000-8000-00000000000b"); SetField(vara, "anchorSemanticId", "RightHand"); SetField(vara, "anchorNodePath", "mixamorig:RightHand");
            foreach (var prop in new[] { balde, vara })
            {
                SetField(prop, "prefab", source.PropPrefab); SetField(prop, "localScale", Vector3.one * 0.015f);
                SetField(prop, "localRotation", Quaternion.identity); SetField(prop, "localPosition", Vector3.zero); SetField(prop, "localPivot", Vector3.zero);
            }
            props.SetValue(balde, 0); props.SetValue(vara, 1);
            Set(action, "props", props);

            var eventType = Find("Freyja.Studio.Actions.StudioActionEvent");
            var events = Array.CreateInstance(eventType, 4);
            events.SetValue(new StudioActionEvent("e-attach-balde", "c1190000-0000-4000-8000-00000000000a", "attach", first.Id, 0.05f), 0);
            events.SetValue(new StudioActionEvent("e-attach-vara", "c1190000-0000-4000-8000-00000000000b", "attach", first.Id, 0.05f), 1);
            events.SetValue(new StudioActionEvent("e-detach-vara", "c1190000-0000-4000-8000-00000000000b", "detach", last.Id, 0.05f), 2);
            events.SetValue(new StudioActionEvent("e-detach-balde", "c1190000-0000-4000-8000-00000000000a", "detach", last.Id, 0.05f), 3);
            Set(action, "events", events);
            return action;
        }

        private static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, Any).SetValue(target, value);

        private static object BuildExecution(string executionId, Component ports, string npcId, string[] steps, string[] points)
        {
            var stepType = Find("Freyja.NpcScheduling.Execution.ActivityStep");
            var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(stepType));
            for (int i = 0; i < steps.Length; i++)
            {
                var step = Activator.CreateInstance(stepType);
                stepType.GetProperty("Action").SetValue(step, steps[i]);
                if (steps[i] == "move_to") stepType.GetProperty("Point").SetValue(step, points[i]);
                if (steps[i] == "play_animation") stepType.GetProperty("Animation").SetValue(step, points[i]);
                list.Add(step);
            }
            var intentType = Find("Freyja.NpcScheduling.ActivityIntent");
            var origin = Enum.GetValues(Find("Freyja.NpcScheduling.ScheduleOrigin")).GetValue(0);
            var intent = Activator.CreateInstance(intentType, new object[] { npcId, "fixture_goto_multi", "", 1, 480, 600, 1, origin, "src", "entry", null });
            var recipeType = Find("Freyja.NpcScheduling.Execution.ActivityRecipe");
            var recipe = Activator.CreateInstance(recipeType);
            recipeType.GetProperty("ActivityId").SetValue(recipe, "fixture_goto_multi");
            recipeType.GetProperty("Steps").SetValue(recipe, list);
            var execType = Find("Freyja.NpcScheduling.Execution.ActivityExecution");
            return Activator.CreateInstance(execType, new object[] { executionId, intent, recipe, false, ports, null, 12 });
        }

        private static string Tick(object execution, double elapsed)
        {
            var gameTime = Activator.CreateInstance(Find("Freyja.NpcScheduling.GameTimeSnapshot"), new object[] { 1, 540, 0 });
            execution.GetType().GetMethod("Tick").Invoke(execution, new object[] { elapsed, gameTime });
            return execution.GetType().GetProperty("State").GetValue(execution).ToString();
        }

        private static int ActionProps(GameObject root) =>
            root ? root.GetComponentsInChildren<Transform>(false).Count(t => t.name == "FreyjaActionProp") : 0;

        private static void Register(Component ports, StudioAction action)
        {
            var list = (Array)Get(ports, "studioActions");
            var next = Array.CreateInstance(typeof(StudioAction), (list?.Length ?? 0) + 1);
            if (list != null) Array.Copy(list, next, list.Length);
            next.SetValue(action, next.Length - 1);
            Set(ports, "studioActions", next);
        }

        [UnityTest] public IEnumerator TwoPropsCrossTheGotoAndAreReleasedAtTheEnd()
        {
            var (go, ports, _) = Ivo();
            var action = BuildFixture(PierPoint);
            Register(ports, action);
            var exec = BuildExecution("exec-goto-multi", ports, (string)Get(ports, "npcId") ?? "world_ivo",
                new[] { "move_to", "play_animation", "move_to", "play_animation" },
                new[] { "square_largo", "studio:" + FixtureActionId + "#0", PierPoint, "studio:" + FixtureActionId + "#1" });
            var start = Time.realtimeSinceStartup;
            string state = null; int maxWhileMoving = 0, minWhileMoving = int.MaxValue;
            var carrying = false;
            while (Time.realtimeSinceStartup - start < 120f)
            {
                state = Tick(exec, Time.realtimeSinceStartup - start);
                // Antes do primeiro trecho o NPC anda sem prop; a conferência começa depois que os dois estão na mão.
                if (ActionProps(go) == 2) carrying = true;
                if (state == "Moving" && carrying)
                {
                    var count = ActionProps(go);
                    maxWhileMoving = Math.Max(maxWhileMoving, count);
                    minWhileMoving = Math.Min(minWhileMoving, count);
                }
                if (state == "Completed" || state == "Cancelled" || state == "Failed") break;
                yield return null;
            }
            Assert.That(state, Is.EqualTo("Completed"), "a rotina com deslocamento conclui");
            Assert.That(maxWhileMoving, Is.EqualTo(2), "os dois props estão na mão durante o deslocamento");
            Assert.That(minWhileMoving, Is.EqualTo(2), "nenhum prop cai no meio do caminho");
            yield return null;
            Assert.That(ActionProps(go), Is.Zero, "os dois saem no fim da execução");
        }
    }
}
#endif
