#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Freyja.SmartObjects;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Freyja.NpcAnimation.Tests
{
    // Testes do ciclo v4 (spec 114) no binding, no caminho da receita (ActivityExecution + NpcUnityActivityPorts)
    // e na posse de claim/prop por ExecutionId. Clips não-loop do UAL1_Standard.fbx: entrada 0,83 s,
    // execução 2,0 s, saída 0,87 s. A execução tem attach em 0,2 s e detach em 1,0 s de cada iteração.
    public sealed class LifecycleEventRecorder
    {
        public readonly List<string> Delivered = new List<string>();
        public string Handle(object ev)
        {
            Delivered.Add(ev.GetType().GetProperty("Type").GetValue(ev) as string);
            return null;
        }
    }

    public sealed class StudioActionLifecyclePlaybackTests
    {
        private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private const string UalGuid = "5e220a3c389264677988ae10c5482184";
        private const long EnterLocal = 2857599376137209812L, ExecuteLocal = -2328835098782832033L, ExitLocal = -7321412271681594418L;
        private const string ActionId = "0561ba65-657c-4835-a2b0-dd82efc7eb51";
        private const string RigGuid = "1c7454b1464f64940a8585f7c956067e";
        private const long RigLocal = 2265145618601765656L;

        private ScriptableObject action;
        private GameObject bank;
        private SmartObject smartObject;
        private readonly List<GameObject> npcs = new List<GameObject>();

        private sealed class Npc
        {
            public string Id;
            public GameObject Go;
            public Animator Animator;
            public Component Bindings;
            public Component Ports;
            public SmartObjectReservationOwner Owner;
        }

        [SetUp] public void Setup()
        {
            bank = new GameObject("lifecycle-test-bank");
            bank.SetActive(false);
            smartObject = bank.AddComponent<SmartObject>();
            SetPrivate(smartObject, "objectId", "lifecycle-test-bank");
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

        // NPC completo para o binding e as portas: animator do rig Ivo, bindings, owner e portas com o id do NPC.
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
            return new Npc { Id = id, Go = go, Animator = animator, Bindings = bindings, Ports = ports, Owner = owner };
        }

        // Ação v4: entrada, execução (attach em 0,2 s e detach em 1,0 s) e saída; repetição configurável.
        private void BuildLifecycleAction(string repeatMode, int repeatCount, bool withEvents = true)
        {
            var actionType = action.GetType();
            var segmentType = Find("Freyja.Studio.Actions.StudioActionSegment");
            var clips = new[] { (EnterLocal, "enter"), (ExecuteLocal, "execute"), (ExitLocal, "exit") };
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
            SetPrivate(action, "schemaVersion", 4);
            SetPrivate(action, "repeatMode", repeatMode);
            SetPrivate(action, "repeatCount", repeatCount);
            SetPrivate(action, "stopMaxWaitSeconds", 5f);
            // Prop com prefab próprio: sem ele, HasProp é falso e o attach é recusado.
            var prefab = new GameObject("TestActionProp");
            prefab.SetActive(false);
            SetPrivate(action, "propInstanceId", "c1111111-1111-4111-8111-111111111111");
            SetPrivate(action, "propAnchorSemanticId", "RightHand");
            SetPrivate(action, "propPrefab", prefab);
            if (!withEvents) return;
            var eventType = Find("Freyja.Studio.Actions.StudioActionEvent");
            var events = Array.CreateInstance(eventType, 2);
            var definitions = new[] { ("attach", 0.2f), ("detach", 1.0f) };
            for (var i = 0; i < 2; i++)
            {
                var ev = Activator.CreateInstance(eventType);
                SetPrivate(ev, "eventId", "event-" + i);
                SetPrivate(ev, "propInstanceId", "c1111111-1111-4111-8111-111111111111");
                SetPrivate(ev, "eventType", definitions[i].Item1);
                SetPrivate(ev, "segmentId", "segment-1");
                SetPrivate(ev, "localTimeSeconds", definitions[i].Item2);
                events.SetValue(ev, i);
            }
            SetPrivate(action, "events", events);
        }

        private static LifecycleEventRecorder UseRecorder(Npc npc)
        {
            var recorder = new LifecycleEventRecorder();
            var eventType = Find("Freyja.Studio.Actions.StudioActionEvent");
            var sinkType = typeof(Func<,>).MakeGenericType(eventType, typeof(string));
            var parameter = System.Linq.Expressions.Expression.Parameter(eventType, "ev");
            var call = System.Linq.Expressions.Expression.Call(System.Linq.Expressions.Expression.Constant(recorder), typeof(LifecycleEventRecorder).GetMethod("Handle"), parameter);
            var sink = System.Linq.Expressions.Expression.Lambda(sinkType, call, parameter).Compile();
            npc.Bindings.GetType().GetProperty("ActionEventSink").SetValue(npc.Bindings, sink);
            return recorder;
        }

        private bool TryBegin(Npc npc, string id)
        {
            var args = new object[] { action, id, null };
            var result = (bool)npc.Bindings.GetType().GetMethod("TryBeginAction").Invoke(npc.Bindings, args);
            if (!result) TestContext.WriteLine("Start rejected: " + args[2]);
            return result;
        }
        private static bool RequestStop(Npc npc, string id) => (bool)npc.Bindings.GetType().GetMethod("RequestActionStop").Invoke(npc.Bindings, new object[] { id });
        private static bool CancelBinding(Npc npc, string id) => (bool)npc.Bindings.GetType().GetMethod("CancelAction").Invoke(npc.Bindings, new object[] { id });
        private static string StateOf(Npc npc) => (string)npc.Bindings.GetType().GetProperty("ActionState").GetValue(npc.Bindings);
        private static IEnumerator WaitUntilFinished(Npc npc, float timeoutSeconds)
        {
            var until = Time.realtimeSinceStartup + timeoutSeconds;
            while (StateOf(npc) == "running" && Time.realtimeSinceStartup < until) yield return null;
        }

        // Claim registrado como o fluxo de Smart Object faria: reserva real do slot e entrada no dicionário de claims.
        private string OwnClaim(Npc npc, string slotId, string executionId)
        {
            Assert.That(SmartObjectRegistry.TryReserve(smartObject, slotId, "sit", npc.Owner, out ReservationHandle handle, out _), Is.True, "slot " + slotId + " reservado");
            var claimType = Find("Freyja.NpcScheduling.Unity.NpcUnityActivityPorts+Claim");
            var claim = Activator.CreateInstance(claimType);
            SetPrivate(claim, "Handle", handle);
            SetPrivate(claim, "Owner", npc.Owner);
            SetPrivate(claim, "NpcId", npc.Id);
            SetPrivate(claim, "ExecutionId", executionId);
            SetPrivate(claim, "ActivityId", "sit");
            var token = npc.Id + "/" + executionId + "/claim_test";
            ((IDictionary)GetPrivate(npc.Ports, "claims")).Add(token, claim);
            return token;
        }

        private static object BeginStudio(Npc npc, string executionId) =>
            npc.Ports.GetType().GetMethod("Begin").Invoke(npc.Ports, new object[] { "play_animation", npc.Id, executionId, null, null, "studio:" + ActionId, 0d });
        private static bool CancelOperation(Npc npc, object operation, string executionId) =>
            (bool)npc.Ports.GetType().GetMethod("Cancel").Invoke(npc.Ports, new object[] { operation, npc.Id, executionId, 0d });
        private static bool ReleaseClaim(Npc npc, string token, string executionId) =>
            (bool)npc.Ports.GetType().GetMethod("Release").Invoke(npc.Ports, new object[] { token, npc.Id, executionId });
        private static bool ClaimValid(Npc npc, string token, string executionId) =>
            (bool)npc.Ports.GetType().GetMethod("IsReservationValid").Invoke(npc.Ports, new object[] { token, npc.Id, executionId });
        private static int PropCount(Npc npc) => ((IDictionary)GetPrivate(npc.Ports, "actionProps")).Count;

        [UnityTest] public IEnumerator UntilStopScheduleEndCompletesExitAndDeliversEventsOnce()
        {
            BuildLifecycleAction("until_stop", 0);
            var npc = CreateNpc("npc-binding");
            var recorder = UseRecorder(npc);
            bool rootMotion = npc.Animator.applyRootMotion;
            Assert.That(TryBegin(npc, "lc-stop"), Is.True);
            Assert.That(npc.Animator.applyRootMotion, Is.False);
            yield return new WaitForSeconds(1.1f);
            Assert.That(RequestStop(npc, "lc-stop"), Is.True, "pedido de término aceito");
            Assert.That(RequestStop(npc, "lc-stop"), Is.True, "pedido repetido é no-op");
            yield return WaitUntilFinished(npc, 12f);
            Assert.That(StateOf(npc), Is.EqualTo("completed"), "saída concluída pelo término");
            Assert.That(npc.Animator.applyRootMotion, Is.EqualTo(rootMotion), "root motion restaurado");
            Assert.That(recorder.Delivered.Count(t => t == "attach"), Is.EqualTo(recorder.Delivered.Count(t => t == "detach")), "attach e detach em pares");
            Assert.That(recorder.Delivered.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(RequestStop(npc, "lc-stop"), Is.True, "pedido após término não altera nada");
        }

        [UnityTest] public IEnumerator CancellationAtEnterAndExecuteCleansUpWithoutExit()
        {
            BuildLifecycleAction("until_stop", 0);
            var npc = CreateNpc("npc-cancel");
            var recorder = UseRecorder(npc);
            bool rootMotion = npc.Animator.applyRootMotion;
            Assert.That(TryBegin(npc, "lc-enter"), Is.True);
            Assert.That(CancelBinding(npc, "lc-enter"), Is.True, "cancelamento na entrada é imediato");
            Assert.That(StateOf(npc), Is.EqualTo("cancelled"));
            Assert.That(npc.Animator.applyRootMotion, Is.EqualTo(rootMotion));
            Assert.That(CancelBinding(npc, "lc-enter"), Is.True, "cancelamento repetido é idempotente");

            Assert.That(TryBegin(npc, "lc-exec"), Is.True);
            yield return new WaitForSeconds(1.1f);
            Assert.That(CancelBinding(npc, "lc-exec"), Is.True, "cancelamento na execução é imediato");
            Assert.That(StateOf(npc), Is.EqualTo("cancelled"));
            Assert.That(npc.Animator.applyRootMotion, Is.EqualTo(rootMotion));
            Assert.That(recorder.Delivered.Count(t => t == "detach"), Is.LessThanOrEqualTo(1));
        }

        [UnityTest] public IEnumerator CountModeCompletesByItsOwnCountWithoutStop()
        {
            BuildLifecycleAction("count", 2);
            var npc = CreateNpc("npc-count");
            var recorder = UseRecorder(npc);
            Assert.That(TryBegin(npc, "lc-count"), Is.True);
            yield return WaitUntilFinished(npc, 14f);
            Assert.That(StateOf(npc), Is.EqualTo("completed"), "count 2 termina pela contagem");
            Assert.That(recorder.Delivered.Count(t => t == "attach"), Is.EqualTo(2), "um attach por iteração");
            Assert.That(recorder.Delivered.Count(t => t == "detach"), Is.EqualTo(2), "um detach por iteração");
        }

        // Caminho real: receita com play_animation studio até schedule_end, executada pelo ActivityExecution
        // com NpcUnityActivityPorts. A agenda chega ao fim durante a execução: deve concluir pela saída, sem cancelar,
        // e o prop anexado pela iteração sai antes do término.
        [UnityTest] public IEnumerator ScheduleEndRecipeRequestsStopCompletesExitAndNeverCancels()
        {
            BuildLifecycleAction("until_stop", 0);
            var npc = CreateNpc("npc-test");
            var executionId = "npc-test-exec-000001";
            var token = OwnClaim(npc, "seat-0", executionId);

            var intentType = Find("Freyja.NpcScheduling.ActivityIntent");
            var origin = Enum.GetValues(Find("Freyja.NpcScheduling.ScheduleOrigin")).GetValue(0);
            var intent = Activator.CreateInstance(intentType, new object[] { "npc-test", "lifecycle-fish", "", 1, 480, 600, 1, origin, "src", "entry", null });
            var stepType = Find("Freyja.NpcScheduling.Execution.ActivityStep");
            var step = Activator.CreateInstance(stepType);
            stepType.GetProperty("Action").SetValue(step, "play_animation");
            stepType.GetProperty("Animation").SetValue(step, "studio:" + ActionId);
            stepType.GetProperty("Until").SetValue(step, "schedule_end");
            var recipeType = Find("Freyja.NpcScheduling.Execution.ActivityRecipe");
            var recipe = Activator.CreateInstance(recipeType);
            recipeType.GetProperty("ActivityId").SetValue(recipe, "lifecycle-fish");
            var steps = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(stepType));
            steps.Add(step);
            recipeType.GetProperty("Steps").SetValue(recipe, steps);

            var execType = Find("Freyja.NpcScheduling.Execution.ActivityExecution");
            var execution = Activator.CreateInstance(execType, new object[] { executionId, intent, recipe, false, npc.Ports, null, 12 });
            var tick = execType.GetMethod("Tick");
            var gameTimeType = Find("Freyja.NpcScheduling.GameTimeSnapshot");
            var start = Time.realtimeSinceStartup;
            string finalState = null;
            var sawProp = false;
            var deadline = start + 20f;
            while (Time.realtimeSinceStartup < deadline)
            {
                var elapsed = (double)(Time.realtimeSinceStartup - start);
                // Antes de 1 s a intenção ainda vale; depois, a agenda chega ao fim (minuto 600 = ValidUntil).
                var minute = elapsed < 1d ? 540 : 600;
                var gameTime = Activator.CreateInstance(gameTimeType, new object[] { 1, minute, 0 });
                tick.Invoke(execution, new object[] { elapsed, gameTime });
                sawProp |= PropCount(npc) > 0;
                finalState = execType.GetProperty("State").GetValue(execution).ToString();
                if (finalState == "Completed" || finalState == "Cancelled" || finalState == "Failed") break;
                yield return null;
            }
            var finalSnapshot = execType.GetProperty("Snapshot").GetValue(execution);
            var reasonCode = finalSnapshot.GetType().GetProperty("ReasonCode").GetValue(finalSnapshot);
            TestContext.WriteLine("reason=" + reasonCode + " props_seen=" + sawProp);
            Assert.That(finalState, Is.EqualTo("Completed"), "término pela agenda conclui a receita; motivo=" + reasonCode);
            Assert.That(reasonCode, Is.Null, "sem motivo de cancelamento");
            Assert.That(sawProp, Is.True, "o prop foi anexado durante a execução");
            Assert.That(PropCount(npc), Is.Zero, "o prop sai antes do término da receita");
            ReleaseClaim(npc, token, executionId);
        }

        // Duas execuções simultâneas da mesma ação, em dois NPCs: prop e estado são de cada execução.
        [UnityTest] public IEnumerator SameActionRunsIndependentlyOnTwoNpcs()
        {
            BuildLifecycleAction("until_stop", 0);
            var a = CreateNpc("npc-a");
            var b = CreateNpc("npc-b");
            var tokenA = OwnClaim(a, "seat-0", "exec-a");
            var tokenB = OwnClaim(b, "seat-1", "exec-b");
            var opA = BeginStudio(a, "exec-a");
            var opB = BeginStudio(b, "exec-b");
            Assert.That(opA, Is.Not.Null, "operação de A iniciada");
            Assert.That(opB, Is.Not.Null, "operação de B iniciada");
            yield return new WaitForSeconds(1.3f);
            Assert.That(PropCount(a), Is.EqualTo(1), "A tem um prop");
            Assert.That(PropCount(b), Is.EqualTo(1), "B tem um prop");
            Assert.That(StateOf(a), Is.EqualTo("running"));
            Assert.That(StateOf(b), Is.EqualTo("running"));

            // Cancelar A não mexe em B.
            Assert.That(CancelOperation(a, opA, "exec-a"), Is.True, "A cancela pela sua execução");
            Assert.That(PropCount(a), Is.Zero, "prop de A removido no cancelamento");
            Assert.That(PropCount(b), Is.EqualTo(1), "prop de B intacto");
            Assert.That(StateOf(b), Is.EqualTo("running"), "B segue rodando");
            Assert.That(CancelOperation(b, opB, "exec-b"), Is.True);
            Assert.That(PropCount(b), Is.Zero);
            ReleaseClaim(a, tokenA, "exec-a");
            ReleaseClaim(b, tokenB, "exec-b");
        }

        // Claim e prop pertencem à ExecutionId: outra execução não cancela; o cancelamento retira o prop e
        // o claim só sai quando a execução o libera.
        [UnityTest] public IEnumerator ClaimAndPropBelongToExecutionAndReleaseOnCancel()
        {
            BuildLifecycleAction("until_stop", 0);
            var npc = CreateNpc("npc-claim");
            var token = OwnClaim(npc, "seat-0", "exec-c");
            var operation = BeginStudio(npc, "exec-c");
            Assert.That(operation, Is.Not.Null);
            yield return new WaitForSeconds(1.3f);
            Assert.That(PropCount(npc), Is.EqualTo(1), "prop anexado pela execução");
            Assert.That(ClaimValid(npc, token, "exec-c"), Is.True, "claim da execução válido");

            Assert.That(CancelOperation(npc, operation, "exec-other"), Is.False, "outra execução não cancela");
            Assert.That(PropCount(npc), Is.EqualTo(1), "prop intacto após recusa");

            Assert.That(CancelOperation(npc, operation, "exec-c"), Is.True, "cancelamento da dona retira o prop");
            Assert.That(PropCount(npc), Is.Zero, "prop removido com cancelamento");
            Assert.That(ClaimValid(npc, token, "exec-c"), Is.True, "claim fica até a liberação da execução");

            Assert.That(ReleaseClaim(npc, token, "exec-other"), Is.False, "liberação por outra execução é recusada");
            Assert.That(ReleaseClaim(npc, token, "exec-c"), Is.True, "liberação pela dona");
            Assert.That(ClaimValid(npc, token, "exec-c"), Is.False, "claim liberado não é mais válido");
        }
    }
}
#endif
