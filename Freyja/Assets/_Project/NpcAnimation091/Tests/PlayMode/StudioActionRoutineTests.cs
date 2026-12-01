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
using UnityEngine.TestTools;

namespace Freyja.NpcAnimation.Tests
{
    // Ação Studio na rotina do NPC (spec 115).
    // T006: Avatar humanoide exigido; rig diferente executa com aviso.
    // T011 (parcial): rotina pela ActivityExecution com ação resolvida só pela biblioteca, dois NPCs e falha por ação ausente.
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
        private ScriptableObject action, library;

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

            // Biblioteca única com a ação registrada: os NPCs de rotina não recebem a ação na lista local.
            library = ScriptableObject.CreateInstance(Find("Freyja.Studio.Actions.StudioActionLibrary"));
            var register = library.GetType().GetMethod("TryRegister");
            var args = new object[] { action, null };
            Assert.That((bool)register.Invoke(library, args), Is.True, (string)args[1]);
        }

        [TearDown] public void Cleanup()
        {
            foreach (var go in npcs) if (go) UnityEngine.Object.DestroyImmediate(go);
            npcs.Clear();
            if (action) UnityEngine.Object.DestroyImmediate(action);
            if (library) UnityEngine.Object.DestroyImmediate(library);
        }

        private static void SetPrivate(object target, string name, object value) =>
            target.GetType().GetField(name, Private).SetValue(target, value);

        private static AnimationClip ClipAt(string guid, long localId) =>
            AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)).OfType<AnimationClip>()
                .FirstOrDefault(c => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(c, out string _, out long local) && local == localId);

        // NPC com bindings e portas. Ação na lista local só quando `localList` for true; a biblioteca é sempre ligada.
        private Npc CreateNpc(string id, GameObject body, bool localList)
        {
            var go = body;
            npcs.Add(go);
            var animator = go.GetComponentInChildren<Animator>(true) ?? go.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            var bindings = go.AddComponent(Find("Freyja.NpcScheduling.Unity.NpcAnimatorBindings"));
            SetPrivate(bindings, "animator", animator);
            var owner = go.AddComponent<SmartObjectReservationOwner>();
            var ports = go.AddComponent(Find("Freyja.NpcScheduling.Unity.NpcUnityActivityPorts"));
            SetPrivate(ports, "npcId", id);
            SetPrivate(ports, "animations", bindings);
            SetPrivate(ports, "owner", owner);
            SetPrivate(ports, "studioActionLibrary", library);
            if (localList)
            {
                var actions = Array.CreateInstance(action.GetType(), 1);
                actions.SetValue(action, 0);
                SetPrivate(ports, "studioActions", actions);
            }
            return new Npc { Id = id, Go = go, Bindings = bindings, Ports = ports };
        }

        // Bento humanoide, rig diferente do de autoria.
        private static GameObject BentoBody(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BentoPath);
            Assert.That(prefab, Is.Not.Null, "modelo do Bento ausente");
            var body = UnityEngine.Object.Instantiate(prefab);
            body.name = name;
            var avatar = AssetDatabase.LoadAllAssetsAtPath(BentoPath).OfType<Avatar>().FirstOrDefault();
            Assert.That(avatar, Is.Not.Null, "Avatar do Bento ausente");
            var animator = body.GetComponentInChildren<Animator>(true) ?? body.AddComponent<Animator>();
            animator.avatar = avatar;
            return body;
        }

        private static object BeginStudio(Npc npc, string executionId, string actionId = ActionId) =>
            npc.Ports.GetType().GetMethod("Begin").Invoke(npc.Ports, new object[] { "play_animation", npc.Id, executionId, null, null, "studio:" + actionId, 0d });

        private static string PollReason(Npc npc, object operation, string executionId)
        {
            var result = npc.Ports.GetType().GetMethod("Poll").Invoke(npc.Ports, new object[] { operation, npc.Id, executionId, 0d });
            return result.GetType().GetField("ReasonCode").GetValue(result) as string;
        }

        private static string ActionState(Npc npc) =>
            npc.Bindings.GetType().GetProperty("ActionState").GetValue(npc.Bindings) as string;

        // Rotina mínima: um passo play_animation com a ação, na ActivityExecution real.
        private static object BuildExecution(Npc npc, string executionId, string activityId, string actionId = ActionId)
        {
            var intentType = Find("Freyja.NpcScheduling.ActivityIntent");
            var origin = Enum.GetValues(Find("Freyja.NpcScheduling.ScheduleOrigin")).GetValue(0);
            var intent = Activator.CreateInstance(intentType, new object[] { npc.Id, activityId, "", 1, 480, 600, 1, origin, "src", "entry", null });
            var stepType = Find("Freyja.NpcScheduling.Execution.ActivityStep");
            var step = Activator.CreateInstance(stepType);
            stepType.GetProperty("Action").SetValue(step, "play_animation");
            stepType.GetProperty("Animation").SetValue(step, "studio:" + actionId);
            var recipeType = Find("Freyja.NpcScheduling.Execution.ActivityRecipe");
            var recipe = Activator.CreateInstance(recipeType);
            recipeType.GetProperty("ActivityId").SetValue(recipe, activityId);
            var steps = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(stepType));
            steps.Add(step);
            recipeType.GetProperty("Steps").SetValue(recipe, steps);
            var execType = Find("Freyja.NpcScheduling.Execution.ActivityExecution");
            return Activator.CreateInstance(execType, new object[] { executionId, intent, recipe, false, npc.Ports, null, 12 });
        }

        private static string Tick(object execution, double elapsed)
        {
            var execType = execution.GetType();
            var gameTime = Activator.CreateInstance(Find("Freyja.NpcScheduling.GameTimeSnapshot"), new object[] { 1, 540, 0 });
            execType.GetMethod("Tick").Invoke(execution, new object[] { elapsed, gameTime });
            return execType.GetProperty("State").GetValue(execution).ToString();
        }

        private static bool Finished(string state) => state == "Completed" || state == "Cancelled" || state == "Failed";

        [Test] public void NonHumanoidNpcIsRefusedWithStableReasonWithoutTouchingAnimator()
        {
            var body = new GameObject("npc-nao-humanoide");
            body.AddComponent<Animator>(); // sem Avatar: isHuman é falso
            var npc = CreateNpc("npc-nao-humanoide", body, localList: true);
            var operation = BeginStudio(npc, "exec-nh");
            Assert.That(operation, Is.Not.Null);
            Assert.That(PollReason(npc, operation, "exec-nh"), Is.EqualTo("studio_action_not_humanoid"));
            Assert.That(ActionState(npc), Is.EqualTo("idle"), "o Animator não pode ser tocado por ação recusada");
        }

        [Test] public void HumanoidNpcOfAnotherRigRunsActionWithWarning()
        {
            var npc = CreateNpc("npc-bento", BentoBody("npc-bento"), localList: true);
            Assert.That(npc.Go.GetComponentInChildren<Animator>(true).isHuman, Is.True, "Bento deve ser humanoide");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("outro rig"));
            var operation = BeginStudio(npc, "exec-bento");
            Assert.That(operation, Is.Not.Null);
            // Running: sem motivo de falha (ReasonCode nulo); rig diferente não recusa a ação.
            Assert.That(PollReason(npc, operation, "exec-bento"), Is.Null);
            Assert.That(ActionState(npc), Is.EqualTo("running"));
        }

        // T011: a ação é resolvida só pela biblioteca (FR-003); dois NPCs de rigs compatíveis concluem a rotina sem resíduos.
        [UnityTest] public IEnumerator RoutineResolvesActionFromLibraryOnTwoNpcsAndCompletes()
        {
            var a = CreateNpc("npc-rotina-a", BentoBody("npc-rotina-a"), localList: false);
            var b = CreateNpc("npc-rotina-b", BentoBody("npc-rotina-b"), localList: false);
            var execA = BuildExecution(a, "exec-a", "routine-a");
            var execB = BuildExecution(b, "exec-b", "routine-b");
            string stateA = null, stateB = null;
            var start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < 20f)
            {
                double elapsed = Time.realtimeSinceStartup - start;
                stateA = Tick(execA, elapsed);
                stateB = Tick(execB, elapsed);
                if (Finished(stateA) && Finished(stateB)) break;
                yield return null;
            }
            Assert.That(stateA, Is.EqualTo("Completed"), "rotina A conclui pela ação da biblioteca");
            Assert.That(stateB, Is.EqualTo("Completed"), "rotina B conclui pela mesma ação, em paralelo");
            Assert.That(ActionState(a), Is.Not.EqualTo("running"), "sem ação em andamento no NPC A");
            Assert.That(ActionState(b), Is.Not.EqualTo("running"), "sem ação em andamento no NPC B");
        }

        // T011: ação ausente na biblioteca falha a rotina com motivo estável, sem tocar o Animator.
        [UnityTest] public IEnumerator MissingLibraryActionFailsRoutineWithStableReason()
        {
            var npc = CreateNpc("npc-ausente", BentoBody("npc-ausente"), localList: false);
            var execution = BuildExecution(npc, "exec-ausente", "routine-missing", "00000000-0000-4000-8000-000000000000");
            string state = null;
            var start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < 10f)
            {
                state = Tick(execution, Time.realtimeSinceStartup - start);
                if (Finished(state)) break;
                yield return null;
            }
            Assert.That(state, Is.EqualTo("Failed"));
            var snapshot = execution.GetType().GetProperty("Snapshot").GetValue(execution);
            Assert.That(snapshot.GetType().GetProperty("ReasonCode").GetValue(snapshot) as string, Is.EqualTo("studio_action_missing"));
            Assert.That(ActionState(npc), Is.EqualTo("idle"));
        }
    }
}
#endif
