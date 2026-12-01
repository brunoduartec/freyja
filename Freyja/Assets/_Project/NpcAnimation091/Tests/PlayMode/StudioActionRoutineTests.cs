#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Freyja.SmartObjects;
using Freyja.Studio.Actions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Freyja.NpcAnimation.Tests
{
    // Ação Studio na rotina do NPC (spec 115). T006: Avatar humanoide exigido; rig diferente executa com aviso.
    public sealed class StudioActionRoutineTests
    {
        private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        // Clip não-loop do UAL1_Standard.fbx (mesmo fixture da 114).
        private const string UalGuid = "5e220a3c389264677988ae10c5482184";
        private const long ExecuteLocal = -2328835098782832033L;
        private const string ControllerPath = "Assets/_Project/Art/Animations/NpcSystemDemo/SharedResident.controller";
        private const string BentoPath = "Assets/_Project/Art/Characters/Residents/Bento044/Bento.fbx";
        private const string ActionId = "55555555-5555-4555-8555-555555555555";

        private readonly List<GameObject> npcs = new List<GameObject>();
        private ScriptableObject action;

        private sealed class Npc
        {
            public string Id;
            public GameObject Go;
            public Component Bindings;
            public Component Ports;
        }

        [SetUp] public void Setup()
        {
            var actionType = Find("Freyja.Studio.Actions.StudioAction");
            action = ScriptableObject.CreateInstance(actionType);
            SetPrivate(action, "actionId", ActionId);
            // Assinatura de rig de outra autoria: o NPC de Bento deve executar com aviso, não recusa.
            SetPrivate(action, "rigSignature", "0000000000000000000000000000000000000000000000000000000000000000");
            var segmentType = Find("Freyja.Studio.Actions.StudioActionSegment");
            var clip = ClipAt(UalGuid, ExecuteLocal);
            Assert.That(clip, Is.Not.Null, "clip UAL ausente");
            var segment = Activator.CreateInstance(segmentType);
            SetPrivate(segment, "segmentId", "segment-0");
            SetPrivate(segment, "clipGuid", UalGuid);
            SetPrivate(segment, "clipLocalFileId", ExecuteLocal.ToString());
            SetPrivate(segment, "durationSeconds", clip.length);
            SetPrivate(segment, "clip", clip);
            var segments = Array.CreateInstance(segmentType, 1);
            segments.SetValue(segment, 0);
            SetPrivate(action, "segments", segments);
            SetPrivate(action, "clip", clip);
            SetPrivate(action, "durationSeconds", clip.length);
        }

        [TearDown] public void Cleanup()
        {
            foreach (var go in npcs) if (go) UnityEngine.Object.DestroyImmediate(go);
            npcs.Clear();
            if (action) UnityEngine.Object.DestroyImmediate(action);
        }

        private static void SetPrivate(object target, string name, object value) =>
            target.GetType().GetField(name, Private).SetValue(target, value);

        private static AnimationClip ClipAt(string guid, long localId) =>
            AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)).OfType<AnimationClip>()
                .FirstOrDefault(c => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(c, out string _, out long local) && local == localId);

        // NPC com bindings e portas; o Animator é o que o teste fornece (humanoide ou não).
        private Npc CreateNpc(string id, GameObject body, bool addAnimatorIfMissing)
        {
            var go = body;
            npcs.Add(go);
            var animator = go.GetComponentInChildren<Animator>(true);
            if (animator == null && addAnimatorIfMissing) animator = go.AddComponent<Animator>();
            Assert.That(animator, Is.Not.Null, "NPC sem Animator");
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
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
            return new Npc { Id = id, Go = go, Bindings = bindings, Ports = ports };
        }

        private static object BeginStudio(Npc npc, string executionId) =>
            npc.Ports.GetType().GetMethod("Begin").Invoke(npc.Ports, new object[] { "play_animation", npc.Id, executionId, null, null, "studio:" + ActionId, 0d });

        private static string PollReason(Npc npc, object operation, string executionId)
        {
            var result = npc.Ports.GetType().GetMethod("Poll").Invoke(npc.Ports, new object[] { operation, npc.Id, executionId, 0d });
            return result.GetType().GetField("ReasonCode").GetValue(result) as string;
        }

        private static string ActionState(Npc npc) =>
            npc.Bindings.GetType().GetProperty("ActionState").GetValue(npc.Bindings) as string;

        [Test] public void NonHumanoidNpcIsRefusedWithStableReasonWithoutTouchingAnimator()
        {
            var body = new GameObject("npc-nao-humanoide");
            body.AddComponent<Animator>(); // sem Avatar: isHuman é falso
            var npc = CreateNpc("npc-nao-humanoide", body, false);
            var operation = BeginStudio(npc, "exec-nh");
            Assert.That(operation, Is.Not.Null);
            Assert.That(PollReason(npc, operation, "exec-nh"), Is.EqualTo("studio_action_not_humanoid"));
            Assert.That(ActionState(npc), Is.EqualTo("idle"), "o Animator não pode ser tocado por ação recusada");
        }

        [Test] public void HumanoidNpcOfAnotherRigRunsActionWithWarning()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BentoPath);
            Assert.That(prefab, Is.Not.Null, "modelo do Bento ausente");
            var body = UnityEngine.Object.Instantiate(prefab);
            body.name = "npc-bento";
            var avatar = AssetDatabase.LoadAllAssetsAtPath(BentoPath).OfType<Avatar>().FirstOrDefault();
            Assert.That(avatar, Is.Not.Null, "Avatar do Bento ausente");
            var animator = body.GetComponentInChildren<Animator>(true) ?? body.AddComponent<Animator>();
            animator.avatar = avatar;
            var npc = CreateNpc("npc-bento", body, false);
            Assert.That(animator.isHuman, Is.True, "Bento deve ser humanoide");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("outro rig"));
            var operation = BeginStudio(npc, "exec-bento");
            Assert.That(operation, Is.Not.Null);
            // Running: sem motivo de falha (ReasonCode nulo); rig diferente não recusa a ação.
            Assert.That(PollReason(npc, operation, "exec-bento"), Is.Null);
            Assert.That(ActionState(npc), Is.EqualTo("running"));
        }
    }
}
#endif
