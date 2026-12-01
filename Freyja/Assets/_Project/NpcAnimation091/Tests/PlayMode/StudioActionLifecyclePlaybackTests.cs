#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Freyja.NpcAnimation.Tests
{
    // Testes do ciclo v4 (spec 114) no binding e no caminho real da receita (ActivityExecution + NpcUnityActivityPorts).
    // Clips não-loop do UAL1_Standard.fbx (mesmos do fixture de sequência do Editor): entrada 0,83 s, execução 2,0 s, saída 0,87 s.
    public sealed class LifecycleEventRecorder
    {
        public readonly List<string> Delivered = new List<string>();
        public string Handle(object ev)
        {
            var type = ev.GetType().GetProperty("Type").GetValue(ev) as string;
            Delivered.Add(type);
            return null;
        }
    }

    public sealed class StudioActionLifecyclePlaybackTests
    {
        private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string UalGuid = "5e220a3c389264677988ae10c5482184";
        private const long EnterLocal = 2857599376137209812L, ExecuteLocal = -2328835098782832033L, ExitLocal = -7321412271681594418L;
        private const string ActionId = "0561ba65-657c-4835-a2b0-dd82efc7eb51";
        private GameObject actor;
        private ScriptableObject action;
        private Component bindings;
        private Animator animator;
        private Type type;
        private LifecycleEventRecorder recorder;
        private string State => (string)type.GetProperty("ActionState").GetValue(bindings);

        [SetUp] public void Setup()
        {
            var prefab = (GameObject)AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath("1c7454b1464f64940a8585f7c956067e"));
            actor = UnityEngine.Object.Instantiate(prefab); animator = actor.GetComponentInChildren<Animator>(true);
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Project/Art/Animations/NpcSystemDemo/SharedResident.controller");
            type = Find("Freyja.NpcScheduling.Unity.NpcAnimatorBindings"); bindings = actor.AddComponent(type);
            type.GetField("animator", Private).SetValue(bindings, animator);
            var actionType = Find("Freyja.Studio.Actions.StudioAction");
            action = ScriptableObject.CreateInstance(actionType);
            actionType.GetField("actionId", Private).SetValue(action, ActionId);
            actionType.GetField("rigSignature", Private).SetValue(action, "33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48");
        }

        [TearDown] public void Cleanup()
        {
            if (actor) UnityEngine.Object.DestroyImmediate(actor);
            if (action) UnityEngine.Object.DestroyImmediate(action);
        }

        // Ação v4: entrada, execução (attach em 0,2 s e detach em 1,0 s da iteração) e saída; repetição configurável.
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
                segmentType.GetField("segmentId", Private).SetValue(segment, "segment-" + i);
                segmentType.GetField("clipGuid", Private).SetValue(segment, UalGuid);
                segmentType.GetField("clipLocalFileId", Private).SetValue(segment, clips[i].Item1.ToString());
                segmentType.GetField("durationSeconds", Private).SetValue(segment, clip.length);
                segmentType.GetField("clip", Private).SetValue(segment, clip);
                segmentType.GetField("phase", Private).SetValue(segment, clips[i].Item2);
                segments.SetValue(segment, i);
            }
            actionType.GetField("segments", Private).SetValue(action, segments);
            actionType.GetField("schemaVersion", Private).SetValue(action, 4);
            actionType.GetField("repeatMode", Private).SetValue(action, repeatMode);
            actionType.GetField("repeatCount", Private).SetValue(action, repeatCount);
            actionType.GetField("stopMaxWaitSeconds", Private).SetValue(action, 5f);
            if (!withEvents) return;
            var eventType = Find("Freyja.Studio.Actions.StudioActionEvent");
            var events = Array.CreateInstance(eventType, 2);
            var definitions = new[] { ("attach", 0.2f), ("detach", 1.0f) };
            for (var i = 0; i < 2; i++)
            {
                var ev = Activator.CreateInstance(eventType);
                eventType.GetField("eventId", Private).SetValue(ev, "event-" + i);
                eventType.GetField("propInstanceId", Private).SetValue(ev, "c1111111-1111-4111-8111-111111111111");
                eventType.GetField("eventType", Private).SetValue(ev, definitions[i].Item1);
                eventType.GetField("segmentId", Private).SetValue(ev, "segment-1");
                eventType.GetField("localTimeSeconds", Private).SetValue(ev, definitions[i].Item2);
                events.SetValue(ev, i);
            }
            actionType.GetField("events", Private).SetValue(action, events);
        }

        private static AnimationClip ClipAt(string guid, long localId) =>
            AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)).OfType<AnimationClip>()
                .FirstOrDefault(c => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(c, out string _, out long local) && local == localId);

        private void UseRecorder()
        {
            recorder = new LifecycleEventRecorder();
            var eventType = Find("Freyja.Studio.Actions.StudioActionEvent");
            var sinkType = typeof(Func<,>).MakeGenericType(eventType, typeof(string));
            var parameter = System.Linq.Expressions.Expression.Parameter(eventType, "ev");
            var call = System.Linq.Expressions.Expression.Call(System.Linq.Expressions.Expression.Constant(recorder), typeof(LifecycleEventRecorder).GetMethod("Handle"), parameter);
            var sink = System.Linq.Expressions.Expression.Lambda(sinkType, call, parameter).Compile();
            type.GetProperty("ActionEventSink").SetValue(bindings, sink);
        }

        private bool Begin(string id)
        {
            var args = new object[] { action, id, null };
            var result = (bool)type.GetMethod("TryBeginAction").Invoke(bindings, args);
            if (!result) TestContext.WriteLine("Start rejected: " + args[2]);
            return result;
        }
        private bool RequestStop(string id) => (bool)type.GetMethod("RequestActionStop").Invoke(bindings, new object[] { id });
        private bool Cancel(string id) => (bool)type.GetMethod("CancelAction").Invoke(bindings, new object[] { id });
        private IEnumerator WaitUntilFinished(float timeoutSeconds)
        {
            var until = Time.realtimeSinceStartup + timeoutSeconds;
            while (State == "running" && Time.realtimeSinceStartup < until) yield return null;
        }

        [UnityTest] public IEnumerator UntilStopScheduleEndCompletesExitAndDeliversEventsOnce()
        {
            BuildLifecycleAction("until_stop", 0);
            UseRecorder();
            bool rootMotion = animator.applyRootMotion;
            Assert.That(Begin("lc-stop"), Is.True);
            Assert.That(animator.applyRootMotion, Is.False);
            yield return new WaitForSeconds(1.1f);
            Assert.That(RequestStop("lc-stop"), Is.True, "pedido de término aceito");
            Assert.That(RequestStop("lc-stop"), Is.True, "pedido repetido é no-op");
            yield return WaitUntilFinished(12f);
            Assert.That(State, Is.EqualTo("completed"), "saída concluída pelo término");
            Assert.That(animator.applyRootMotion, Is.EqualTo(rootMotion), "root motion restaurado");
            Assert.That(recorder.Delivered.Count % 2, Is.EqualTo(0), "attach e detach em pares");
            Assert.That(recorder.Delivered.Where(t => t == "attach").Count(), Is.EqualTo(recorder.Delivered.Where(t => t == "detach").Count()));
            Assert.That(recorder.Delivered.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(RequestStop("lc-stop"), Is.True, "pedido após término não altera nada");
        }

        [UnityTest] public IEnumerator CancellationAtEnterAndExecuteCleansUpWithoutExit()
        {
            BuildLifecycleAction("until_stop", 0);
            UseRecorder();
            bool rootMotion = animator.applyRootMotion;
            Assert.That(Begin("lc-enter"), Is.True);
            Assert.That(Cancel("lc-enter"), Is.True, "cancelamento na entrada é imediato");
            Assert.That(State, Is.EqualTo("cancelled"));
            Assert.That(animator.applyRootMotion, Is.EqualTo(rootMotion));
            Assert.That(Cancel("lc-enter"), Is.True, "cancelamento repetido é idempotente");

            Assert.That(Begin("lc-exec"), Is.True);
            yield return new WaitForSeconds(1.1f);
            Assert.That(Cancel("lc-exec"), Is.True, "cancelamento na execução é imediato");
            Assert.That(State, Is.EqualTo("cancelled"));
            Assert.That(animator.applyRootMotion, Is.EqualTo(rootMotion));
            Assert.That(recorder.Delivered.Count(t => t == "detach"), Is.LessThanOrEqualTo(1));
        }

        [UnityTest] public IEnumerator CountModeCompletesByItsOwnCountWithoutStop()
        {
            BuildLifecycleAction("count", 2);
            UseRecorder();
            Assert.That(Begin("lc-count"), Is.True);
            yield return WaitUntilFinished(14f);
            Assert.That(State, Is.EqualTo("completed"), "count 2 termina pela contagem");
            Assert.That(recorder.Delivered.Count(t => t == "attach"), Is.EqualTo(2), "um attach por iteração");
            Assert.That(recorder.Delivered.Count(t => t == "detach"), Is.EqualTo(2), "um detach por iteração");
        }

        // Caminho real: receita com play_animation studio até schedule_end, executada pelo ActivityExecution
        // com NpcUnityActivityPorts. O relógio da agenda passa do fim da janela; a execução deve concluir sem cancelar.
        [UnityTest] public IEnumerator ScheduleEndRecipeRequestsStopCompletesExitAndNeverCancels()
        {
            BuildLifecycleAction("until_stop", 0);
            var portsType = Find("Freyja.NpcScheduling.Unity.NpcUnityActivityPorts");
            var ports = actor.AddComponent(portsType);
            portsType.GetField("npcId", Private).SetValue(ports, "npc-test");
            portsType.GetField("animations", Private).SetValue(ports, bindings);
            var actions = Array.CreateInstance(action.GetType(), 1); actions.SetValue(action, 0);
            portsType.GetField("studioActions", Private).SetValue(ports, actions);

            var intentType = Find("Freyja.NpcScheduling.ActivityIntent");
            var originType = Find("Freyja.NpcScheduling.ScheduleOrigin");
            var origin = Enum.GetValues(originType).GetValue(0);
            var intent = Activator.CreateInstance(intentType, new object[] { "npc-test", "lifecycle-fish", "", 1, 480, 600, 1, origin, "src", "entry", null });
            var stepType = Find("Freyja.NpcScheduling.Execution.ActivityStep");
            var step = Activator.CreateInstance(stepType);
            stepType.GetProperty("Action").SetValue(step, "play_animation");
            stepType.GetProperty("Animation").SetValue(step, "studio:" + ActionId);
            stepType.GetProperty("Until").SetValue(step, "schedule_end");
            var recipeType = Find("Freyja.NpcScheduling.Execution.ActivityRecipe");
            var recipe = Activator.CreateInstance(recipeType);
            recipeType.GetProperty("ActivityId").SetValue(recipe, "lifecycle-fish");
            var steps = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(stepType));
            steps.Add(step);
            recipeType.GetProperty("Steps").SetValue(recipe, steps);

            var execType = Find("Freyja.NpcScheduling.Execution.ActivityExecution");
            var execution = Activator.CreateInstance(execType, new object[] { "npc-test-exec-000001", intent, recipe, false, ports, null, 12 });
            var tick = execType.GetMethod("Tick");
            var gameTimeType = Find("Freyja.NpcScheduling.GameTimeSnapshot");
            var start = Time.realtimeSinceStartup;
            string finalState = null;
            var deadline = start + 20f;
            while (Time.realtimeSinceStartup < deadline)
            {
                var elapsed = (double)(Time.realtimeSinceStartup - start);
                // Antes de 1 s a intenção ainda vale; depois, a agenda chega ao fim (minuto 600 = ValidUntil).
                var minute = elapsed < 1f ? 540 : 600;
                var gameTime = Activator.CreateInstance(gameTimeType, new object[] { 1, minute, 0 });
                var snapshot = tick.Invoke(execution, new object[] { elapsed, gameTime });
                var state = execType.GetProperty("State").GetValue(execution).ToString();
                finalState = state;
                if (state == "Completed" || state == "Cancelled" || state == "Failed") break;
                yield return null;
            }
            var finalSnapshot = execType.GetProperty("Snapshot").GetValue(execution);
            var reasonCode = finalSnapshot.GetType().GetProperty("ReasonCode").GetValue(finalSnapshot);
            TestContext.WriteLine("reason=" + reasonCode + " op=" + finalSnapshot.GetType().GetProperty("CurrentOperation").GetValue(finalSnapshot));
            Assert.That(finalState, Is.EqualTo("Completed"), "término pela agenda conclui a receita; motivo=" + reasonCode);
            Assert.That(reasonCode, Is.Null, "sem motivo de cancelamento");
        }
    }
}
#endif
