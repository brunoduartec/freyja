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
    public sealed class StudioActionPlaybackTests
    {
        private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private static UnityEngine.Object Asset(string guid,long id) => AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)).First(a => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(a,out string _,out long local) && local == id);
        private GameObject actor;
        private ScriptableObject action;
        private Component bindings;
        private Animator animator;
        private Type type;
        private string State => (string)type.GetProperty("ActionState").GetValue(bindings);

        [SetUp] public void Setup()
        {
            var prefab=(GameObject)Asset("1c7454b1464f64940a8585f7c956067e",2265145618601765656L);
            var clip=(AnimationClip)Asset("5e220a3c389264677988ae10c5482184",2857599376137209812L);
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
        [TearDown] public void Cleanup() { UnityEngine.Object.DestroyImmediate(actor); UnityEngine.Object.DestroyImmediate(action); }
        private bool Begin(string id) { var args=new object[] {action,id,null}; var result=(bool)type.GetMethod("TryBeginAction").Invoke(bindings,args); if (!result) TestContext.WriteLine("Start rejected: "+args[2]); return result; }
        private bool Cancel(string id) => (bool)type.GetMethod("CancelAction").Invoke(bindings,new object[] { id });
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
    }
}
#endif
