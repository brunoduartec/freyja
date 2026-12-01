#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Freyja.NpcAnimation.Tests
{
    // Coleta os eventos entregues pelo binding; falha no tipo indicado para testar a propagação do motivo.
    public sealed class ActionEventRecorder
    {
        public readonly System.Collections.Generic.List<string> Delivered = new System.Collections.Generic.List<string>();
        public string FailOnType;
        public string Handle(object ev)
        {
            var type = ev.GetType().GetProperty("Type").GetValue(ev) as string;
            var time = (float)ev.GetType().GetProperty("GlobalTimeSeconds").GetValue(ev);
            Delivered.Add(type + "@" + time.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
            return type == FailOnType ? "prop_fail" : null;
        }
    }

    public sealed class StudioActionPlaybackTests
    {
        private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private static UnityEngine.Object Asset(string guid,long id) => AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)).First(a => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(a,out string _,out long local) && local == id);
        private static readonly BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject actor;
        private AnimationClip clip;
        private ScriptableObject action;
        private Component bindings;
        private Animator animator;
        private Type type;
        private string State => (string)type.GetProperty("ActionState").GetValue(bindings);

        [SetUp] public void Setup()
        {
            var prefab=(GameObject)Asset("1c7454b1464f64940a8585f7c956067e",2265145618601765656L);
            clip=(AnimationClip)Asset("5e220a3c389264677988ae10c5482184",2857599376137209812L);
            actor=UnityEngine.Object.Instantiate(prefab); animator=actor.GetComponentInChildren<Animator>(true);
            animator.runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Project/Art/Animations/NpcSystemDemo/SharedResident.controller");
            type=Find("Freyja.NpcScheduling.Unity.NpcAnimatorBindings"); bindings=actor.AddComponent(type);
            type.GetField("animator",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(bindings,animator);
            var actionType=Find("Freyja.Studio.Actions.StudioAction"); action=ScriptableObject.CreateInstance(actionType);
            actionType.GetField("actionId",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(action,"0561ba65-657c-4835-a2b0-dd82efc7eb51");
            actionType.GetField("clip",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(action,clip);
            actionType.GetField("durationSeconds",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(action,clip.length);
            actionType.GetField("rigSignature",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(action,"33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48");
        }
        [TearDown] public void Cleanup() { UnityEngine.Object.DestroyImmediate(actor); UnityEngine.Object.DestroyImmediate(action); if(testProp) UnityEngine.Object.DestroyImmediate(testProp); }
        private bool Begin(string id) { var args=new object[] {action,id,null}; var result=(bool)type.GetMethod("TryBeginAction").Invoke(bindings,args); if (!result) TestContext.WriteLine("Start rejected: "+args[2]); return result; }
        private bool Cancel(string id) => (bool)type.GetMethod("CancelAction").Invoke(bindings,new object[] { id });
        private void SetSequence(params AnimationClip[] clips)
        {
            var segmentType=Find("Freyja.Studio.Actions.StudioActionSegment");
            var segments=Array.CreateInstance(segmentType,clips.Length);
            for(var i=0;i<clips.Length;i++)
            {
                var segment=Activator.CreateInstance(segmentType);
                var identity=AssetDatabase.TryGetGUIDAndLocalFileIdentifier(clips[i],out string guid,out long localId);
                Assert.That(identity,Is.True);
                segmentType.GetField("segmentId",PrivateInstance).SetValue(segment,$"segment-{i}");
                segmentType.GetField("clipGuid",PrivateInstance).SetValue(segment,guid);
                segmentType.GetField("clipLocalFileId",PrivateInstance).SetValue(segment,localId.ToString());
                segmentType.GetField("durationSeconds",PrivateInstance).SetValue(segment,clips[i].length);
                segmentType.GetField("clip",PrivateInstance).SetValue(segment,clips[i]);
                segments.SetValue(segment,i);
            }
            action.GetType().GetField("segments",PrivateInstance).SetValue(action,segments);
        }
        private void Advance(float deltaSeconds) => type.GetMethod("AdvanceAction",PrivateInstance).Invoke(bindings,new object[]{deltaSeconds});
        private int SegmentIndex => (int)type.GetProperty("ActionSegmentIndex").GetValue(bindings);
        [UnityTest] public IEnumerator CompletionAndCancellationRestoreOwnership()
        {
            bool rootMotion=animator.applyRootMotion; var controller=animator.runtimeAnimatorController;
            Assert.That(Begin("first"),Is.True); Assert.That(Begin("other"),Is.False);
            Assert.That(animator.applyRootMotion,Is.False);
            yield return new WaitForSeconds(action == null ? 1f : 1.1f);
            Assert.That(State,Is.EqualTo("completed")); Assert.That(animator.applyRootMotion,Is.EqualTo(rootMotion)); Assert.That(animator.runtimeAnimatorController,Is.SameAs(controller));
            Assert.That(Begin("second"),Is.True); Assert.That(Cancel("other"),Is.False); Assert.That(Cancel("second"),Is.True);
            Assert.That(Cancel("second"),Is.True); Assert.That(State,Is.EqualTo("cancelled")); Assert.That(animator.applyRootMotion,Is.EqualTo(rootMotion));
        }
        [UnityTest] public IEnumerator ScheduledOperationCanBeCancelledAndLegacyAnimationStarts()
        {
            var portsType=Find("Freyja.NpcScheduling.Unity.NpcUnityActivityPorts");
            var ports=actor.AddComponent(portsType);
            var privateFields=BindingFlags.Instance|BindingFlags.NonPublic;
            portsType.GetField("npcId",privateFields).SetValue(ports,"npc-test");
            portsType.GetField("animations",privateFields).SetValue(ports,bindings);
            var actions=Array.CreateInstance(action.GetType(),1); actions.SetValue(action,0);
            portsType.GetField("studioActions",privateFields).SetValue(ports,actions);
            var begin=portsType.GetMethod("Begin"); var cancel=portsType.GetMethod("Cancel"); var poll=portsType.GetMethod("Poll");
            var operation=begin.Invoke(ports,new object[]{"play_animation","npc-test","schedule-a",null,null,"studio:0561ba65-657c-4835-a2b0-dd82efc7eb51",0d});
            Assert.That(operation,Is.Not.Null); Assert.That(State,Is.EqualTo("running"));
            Assert.That(cancel.Invoke(ports,new object[]{operation,"npc-test","schedule-b",0d}),Is.False);
            Assert.That(cancel.Invoke(ports,new object[]{operation,"npc-test","schedule-a",0d}),Is.True);
            Assert.That(cancel.Invoke(ports,new object[]{operation,"npc-test","schedule-a",0d}),Is.True);
            Assert.That(State,Is.EqualTo("cancelled"));
            var legacy=begin.Invoke(ports,new object[]{"play_animation","npc-test","schedule-b",null,null,"water_collect",0d});
            Assert.That(legacy,Is.Not.Null);
            var result=poll.Invoke(ports,new object[]{legacy,"npc-test","schedule-b",0d});
            Assert.That(result.GetType().GetField("Status").GetValue(result).ToString(),Is.EqualTo("Running"));
            Assert.That(cancel.Invoke(ports,new object[]{legacy,"npc-test","schedule-b",0d}),Is.True);
            yield return null;
        }
        [UnityTest] public IEnumerator FailedCleanupCanRetryAfterGraphWasDestroyed()
        {
            animator.applyRootMotion=true;
            Assert.That(Begin("retry-cleanup"),Is.True);
            var fields=BindingFlags.Instance|BindingFlags.NonPublic;
            var graph=(UnityEngine.Playables.PlayableGraph)type.GetField("actionGraph",fields).GetValue(bindings);
            graph.Destroy();
            type.GetField("<ActionState>k__BackingField",fields).SetValue(bindings,"failed");
            type.GetField("<ActionFailure>k__BackingField",fields).SetValue(bindings,"action_cleanup_failed: injected");
            Assert.That(animator.applyRootMotion,Is.False);
            Assert.That(Cancel("retry-cleanup"),Is.True);
            Assert.That(animator.applyRootMotion,Is.True);
            Assert.That(State,Is.EqualTo("failed"));
            yield return null;
        }
        [UnityTest] public IEnumerator DeactivationCancelsAndRestoresRootMotion()
        {
            bool rootMotion=animator.applyRootMotion;
            Assert.That(Begin("disable"),Is.True); actor.SetActive(false); yield return null;
            Assert.That(State,Is.EqualTo("cancelled")); Assert.That(animator.applyRootMotion,Is.EqualTo(rootMotion));
        }
        [UnityTest] public IEnumerator FailureWithCompletedCleanupReleasesOperation()
        {
            Assert.That(Begin("failed"),Is.True);
            animator.enabled=false;
            yield return null;
            Assert.That(State,Is.EqualTo("failed"));
            Assert.That(Cancel("failed"),Is.True);
            Assert.That(State,Is.EqualTo("failed"));
        }

        [UnityTest] public IEnumerator SequenceCrossesExactBoundariesAndLargeFrameDeltaInOneOperation()
        {
            var interact=(AnimationClip)Asset("5e220a3c389264677988ae10c5482184",-2328835098782832033L);
            var jab=(AnimationClip)Asset("5e220a3c389264677988ae10c5482184",-7321412271681594418L);
            SetSequence(clip,interact,jab);
            var rootMotion=animator.applyRootMotion;
            Assert.That(Begin("sequence"),Is.True);
            Assert.That(SegmentIndex,Is.EqualTo(0));
            Advance(clip.length);
            Assert.That(SegmentIndex,Is.EqualTo(1),"an exact boundary selects the following clip");
            Assert.That(Begin("overlap"),Is.False,"the sequence keeps one execution owner");
            Advance(interact.length+0.1f);
            Assert.That(SegmentIndex,Is.EqualTo(2),"a frame delta spanning a whole clip lands on the mapped segment");
            Assert.That(State,Is.EqualTo("running"));
            Advance(jab.length);
            Assert.That(State,Is.EqualTo("completed"));
            Assert.That(animator.applyRootMotion,Is.EqualTo(rootMotion));
            Assert.That((bool)type.GetField("actionGraph",PrivateInstance).GetValue(bindings).GetType().GetMethod("IsValid").Invoke(type.GetField("actionGraph",PrivateInstance).GetValue(bindings),null),Is.False);
            yield return null;
        }

        [UnityTest] public IEnumerator SequenceCancellationAtEachSegmentRestoresRuntimeAndCanRestart()
        {
            var interact=(AnimationClip)Asset("5e220a3c389264677988ae10c5482184",-2328835098782832033L);
            var jab=(AnimationClip)Asset("5e220a3c389264677988ae10c5482184",-7321412271681594418L);
            SetSequence(clip,interact,jab);
            var rootMotion=animator.applyRootMotion;
            for(var index=0;index<3;index++)
            {
                var execution="cancel-"+index;
                Assert.That(Begin(execution),Is.True);
                if(index>0) Advance(clip.length+(index==2?interact.length:0.01f));
                Assert.That(SegmentIndex,Is.EqualTo(index));
                Assert.That(Cancel(execution),Is.True);
                Assert.That(Cancel(execution),Is.True,"repeated cancellation is idempotent");
                Assert.That(State,Is.EqualTo("cancelled"));
                Assert.That(animator.applyRootMotion,Is.EqualTo(rootMotion));
            }
            yield return null;
        }

        [UnityTest] public IEnumerator FailedSegmentSwitchReleasesGraphAndRestoresRootMotion()
        {
            var interact=(AnimationClip)Asset("5e220a3c389264677988ae10c5482184",-2328835098782832033L);
            var jab=(AnimationClip)Asset("5e220a3c389264677988ae10c5482184",-7321412271681594418L);
            SetSequence(clip,interact,jab);
            var rootMotion=animator.applyRootMotion;
            Assert.That(Begin("broken-switch"),Is.True);
            var segments=(Array)action.GetType().GetField("segments",PrivateInstance).GetValue(action);
            var second=segments.GetValue(1);
            second.GetType().GetField("clip",PrivateInstance).SetValue(second,null);
            Assert.DoesNotThrow(()=>Advance(clip.length+0.01f));
            Assert.That(State,Is.EqualTo("failed"));
            Assert.That(type.GetProperty("ActionFailure").GetValue(bindings).ToString(),Does.StartWith("action_segment_failed:"));
            Assert.That(animator.applyRootMotion,Is.EqualTo(rootMotion));
            var graph=type.GetField("actionGraph",PrivateInstance).GetValue(bindings);
            Assert.That((bool)graph.GetType().GetMethod("IsValid").Invoke(graph,null),Is.False);
            yield return null;
        }

        // Schema v3 (spec 109): eventos attach/detach entregues pelo relógio da ação, uma única vez por execução.
        private GameObject testProp;
        private ActionEventRecorder recorder;

        private void SetProp(params (string type, float globalTime)[] events)
        {
            testProp = new GameObject("TestActionProp");
            var actionType = action.GetType();
            actionType.GetField("propInstanceId",PrivateInstance).SetValue(action,"c1111111-1111-4111-8111-111111111111");
            actionType.GetField("propAnchorSemanticId",PrivateInstance).SetValue(action,"RightHand");
            actionType.GetField("propPrefab",PrivateInstance).SetValue(action,testProp);
            var eventType = Find("Freyja.Studio.Actions.StudioActionEvent");
            var array = Array.CreateInstance(eventType, events.Length);
            for (var i = 0; i < events.Length; i++)
            {
                var ev = Activator.CreateInstance(eventType);
                eventType.GetField("eventId",PrivateInstance).SetValue(ev,"event-" + i);
                eventType.GetField("propInstanceId",PrivateInstance).SetValue(ev,"c1111111-1111-4111-8111-111111111111");
                eventType.GetField("eventType",PrivateInstance).SetValue(ev,events[i].type);
                eventType.GetField("segmentId",PrivateInstance).SetValue(ev,"segment-0");
                eventType.GetField("globalTimeSeconds",PrivateInstance).SetValue(ev,events[i].globalTime);
                array.SetValue(ev,i);
            }
            actionType.GetField("events",PrivateInstance).SetValue(action,array);
        }

        private void UseRecorder(string failOnType = null)
        {
            recorder = new ActionEventRecorder { FailOnType = failOnType };
            var eventType = Find("Freyja.Studio.Actions.StudioActionEvent");
            var sinkType = typeof(Func<,>).MakeGenericType(eventType, typeof(string));
            var parameter = System.Linq.Expressions.Expression.Parameter(eventType, "ev");
            var call = System.Linq.Expressions.Expression.Call(System.Linq.Expressions.Expression.Constant(recorder), typeof(ActionEventRecorder).GetMethod("Handle"), parameter);
            var sink = System.Linq.Expressions.Expression.Lambda(sinkType, call, parameter).Compile();
            type.GetProperty("ActionEventSink").SetValue(bindings, sink);
        }

        [Test] public void EventsDeliverOnceInOrderAcrossAdvancesAndCompletion()
        {
            SetSequence(clip);
            var length = clip.length;
            Assert.That(length, Is.GreaterThan(0.6f), "o detach de 0,5 s precisa ocorrer antes do fim do clip");
            SetProp(("attach", 0f), ("detach", 0.5f));
            UseRecorder();
            Assert.That(Begin("events-once"), Is.True);
            Assert.That(recorder.Delivered, Is.EqualTo(new[] { "attach@0.000" }), "attach em zero entregue no início");
            Advance(0.2f);
            Assert.That(recorder.Delivered.Count, Is.EqualTo(1), "nenhum evento antes do instante do detach");
            Advance(0.4f);
            Assert.That(recorder.Delivered, Is.EqualTo(new[] { "attach@0.000", "detach@0.500" }));
            Advance(length);
            Assert.That(State, Is.EqualTo("completed"));
            Assert.That(recorder.Delivered.Count, Is.EqualTo(2), "conclusão não duplica eventos");
            Assert.That(type.GetProperty("ActionEventSink").GetValue(bindings), Is.Null, "sink liberado no término");
        }

        [Test] public void OneFrameCrossingSeveralEventsDeliversAllInOrder()
        {
            SetSequence(clip);
            SetProp(("attach", 0.1f), ("detach", 0.3f));
            UseRecorder();
            Assert.That(Begin("events-frame"), Is.True);
            Assert.That(recorder.Delivered.Count, Is.EqualTo(0));
            Advance(0.5f);
            Assert.That(recorder.Delivered.Count, Is.EqualTo(2), "um quadro que cruza os dois eventos entrega ambos");
            Assert.That(recorder.Delivered[0].StartsWith("attach@"), Is.True);
            Assert.That(recorder.Delivered[1].StartsWith("detach@"), Is.True);
            Cancel("events-frame");
        }

        [Test] public void FailureFromPropEventStopsActionAndReportsReason()
        {
            SetSequence(clip);
            SetProp(("attach", 0f), ("detach", 0.4f));
            UseRecorder("attach");
            Assert.That(Begin("events-fail"), Is.False, "falha no attach de zero impede o início");
            Assert.That(State, Is.EqualTo("failed"));
            Assert.That(type.GetProperty("ActionFailure").GetValue(bindings).ToString(), Is.EqualTo("prop_fail"));
            Assert.That(type.GetProperty("ActionEventSink").GetValue(bindings), Is.Null);
            var graph = type.GetField("actionGraph",PrivateInstance).GetValue(bindings);
            Assert.That((bool)graph.GetType().GetMethod("IsValid").Invoke(graph,null),Is.False, "grafo liberado após falha");
        }

        [Test] public void ActionWithoutPropDeliversNoEvents()
        {
            SetSequence(clip);
            UseRecorder();
            Assert.That(Begin("no-prop"), Is.True);
            Advance(clip.length + 0.1f);
            Assert.That(recorder.Delivered.Count, Is.EqualTo(0));
            Assert.That(State, Is.EqualTo("completed"));
        }
    }
}
#endif
