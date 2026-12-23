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
    // T011 (spec 115): caso real publicado (studio_pescar_lancar, ação 00d01a44…) na rotina do NPC Ivo, em Play Mode.
    // Loop com prop até schedule_end, troca de rotina, desativação, destruição e legado na mesma cena.
    public sealed class StudioActionPublishedRoutineTests
    {
        private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private const string LibraryPath = "Assets/_Project/Studio/Actions/StudioActionLibrary.asset";
        private const string ActionId = "00d01a44-e3a4-4ae1-804e-c5349822e788";
        // Rig do Ivo (mesmo fixture da 114).
        private const string RigGuid = "1c7454b1464f64940a8585f7c956067e";
        private const long RigLocal = 2265145618601765656L;
        private const string ControllerPath = "Assets/_Project/Art/Animations/NpcSystemDemo/SharedResident.controller";

        private readonly List<GameObject> npcs = new List<GameObject>();
        private ScriptableObject library;

        private sealed class Npc
        {
            public string Id;
            public GameObject Go;
            public Component Bindings;
            public Component Ports;
        }

        [SetUp] public void Setup()
        {
            library = AssetDatabase.LoadAssetAtPath<ScriptableObject>(LibraryPath);
            Assert.That(library, Is.Not.Null, "biblioteca ausente");
            Assert.That(library.GetType().GetMethod("Find").Invoke(library, new object[] { ActionId }), Is.Not.Null,
                "a ação publicada precisa estar na biblioteca");
        }

        [TearDown] public void Cleanup()
        {
            foreach (var go in npcs) if (go) UnityEngine.Object.DestroyImmediate(go);
            npcs.Clear();
        }

        private static void SetPrivate(object target, string name, object value) =>
            target.GetType().GetField(name, Private).SetValue(target, value);

        // Ivo com bindings, portas e a biblioteca real; sem ação na lista local.
        private Npc CreateIvo(string id)
        {
            var rig = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(RigGuid))
                .First(a => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(a, out string _, out long local) && local == RigLocal);
            var go = UnityEngine.Object.Instantiate((GameObject)rig);
            go.name = id;
            npcs.Add(go);
            var animator = go.GetComponentInChildren<Animator>(true);
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            var bindings = go.AddComponent(Find("Freyja.NpcScheduling.Unity.NpcAnimatorBindings"));
            SetPrivate(bindings, "animator", animator);
            var owner = go.AddComponent<SmartObjectReservationOwner>();
            var ports = go.AddComponent(Find("Freyja.NpcScheduling.Unity.NpcUnityActivityPorts"));
            SetPrivate(ports, "npcId", id);
            SetPrivate(ports, "animations", bindings);
            SetPrivate(ports, "owner", owner);
            SetPrivate(ports, "studioActionLibrary", library);
            return new Npc { Id = id, Go = go, Bindings = bindings, Ports = ports };
        }

        // Rotina com um passo play_animation da ação; `untilScheduleEnd` pede término pela agenda.
        private static object BuildExecution(Npc npc, string executionId, string activityId, bool untilScheduleEnd)
        {
            var intentType = Find("Freyja.NpcScheduling.ActivityIntent");
            var origin = Enum.GetValues(Find("Freyja.NpcScheduling.ScheduleOrigin")).GetValue(0);
            var intent = Activator.CreateInstance(intentType, new object[] { npc.Id, activityId, "", 1, 480, 600, 1, origin, "src", "entry", null });
            var stepType = Find("Freyja.NpcScheduling.Execution.ActivityStep");
            var step = Activator.CreateInstance(stepType);
            stepType.GetProperty("Action").SetValue(step, "play_animation");
            stepType.GetProperty("Animation").SetValue(step, "studio:" + ActionId);
            if (untilScheduleEnd) stepType.GetProperty("Until").SetValue(step, "schedule_end");
            var recipeType = Find("Freyja.NpcScheduling.Execution.ActivityRecipe");
            var recipe = Activator.CreateInstance(recipeType);
            recipeType.GetProperty("ActivityId").SetValue(recipe, activityId);
            var steps = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(stepType));
            steps.Add(step);
            recipeType.GetProperty("Steps").SetValue(recipe, steps);
            var execType = Find("Freyja.NpcScheduling.Execution.ActivityExecution");
            return Activator.CreateInstance(execType, new object[] { executionId, intent, recipe, false, npc.Ports, null, 12 });
        }

        // Minuto 540 dentro da janela; 600 é o fim da agenda (pedido de término quando a receita pede schedule_end).
        private static string Tick(object execution, double elapsed, int minute)
        {
            var execType = execution.GetType();
            var gameTime = Activator.CreateInstance(Find("Freyja.NpcScheduling.GameTimeSnapshot"), new object[] { 1, minute, 0 });
            execType.GetMethod("Tick").Invoke(execution, new object[] { elapsed, gameTime });
            return execType.GetProperty("State").GetValue(execution).ToString();
        }

        private static string StateOf(object execution) => execution.GetType().GetProperty("State").GetValue(execution).ToString();
        private static bool Finished(string state) => state == "Completed" || state == "Cancelled" || state == "Failed";

        private static string ActionState(Npc npc) =>
            npc.Bindings.GetType().GetProperty("ActionState").GetValue(npc.Bindings) as string;

        // Props da ação ativos. Destroy em Play Mode só remove no fim do frame, então o prop liberado já está inativo.
        private static int ActionProps(GameObject root) =>
            root ? root.GetComponentsInChildren<Transform>(false).Count(t => t.name == "FreyjaActionProp") : 0;

        private static IEnumerable<Transform> SceneActionProps() =>
            Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.name == "FreyjaActionProp" && t.gameObject.scene.IsValid());

        // Roda a rotina até o término ou o tempo limite; devolve o estado final e se o prop apareceu.
        private static IEnumerator RunUntilFinished(object execution, int minute, Action<bool> done, Func<bool> sawPropNow)
        {
            bool saw = false;
            string state = null;
            var start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < 20f)
            {
                double elapsed = Time.realtimeSinceStartup - start;
                int currentMinute = elapsed < 1d ? 540 : minute;
                state = Tick(execution, elapsed, currentMinute);
                saw |= sawPropNow();
                if (Finished(state)) break;
                yield return null;
            }
            done(saw);
        }

        // Loop com prop até schedule_end: prop anexado durante a execução, término pela agenda, nada residual.
        [UnityTest] public IEnumerator PublishedActionWithPropRunsUntilScheduleEndAndReleasesProp()
        {
            var npc = CreateIvo("npc-pub-a");
            var exec = BuildExecution(npc, "exec-pub-a", "studio_pescar_lancar", untilScheduleEnd: true);
            bool sawProp = false;
            yield return RunUntilFinished(exec, 600, saw => sawProp = saw, () => ActionProps(npc.Go) > 0);
            Assert.That(StateOf(exec), Is.EqualTo("Completed"), "término pela agenda conclui a rotina");
            Assert.That(sawProp, Is.True, "o prop foi anexado durante o loop");
            Assert.That(ActionProps(npc.Go), Is.Zero, "o prop sai com a saída, sem resíduo");
            Assert.That(ActionState(npc), Is.Not.EqualTo("running"));
        }

        // Troca de rotina no meio do loop: a rotina anterior é cancelada, o prop sai e a nova rotina conclui.
        [UnityTest] public IEnumerator RoutineSwitchCancelsLoopReleasesPropAndNextRoutineCompletes()
        {
            var npc = CreateIvo("npc-troca");
            var first = BuildExecution(npc, "exec-troca-a", "routine-a", untilScheduleEnd: true);
            var start = Time.realtimeSinceStartup;
            while (ActionProps(npc.Go) == 0 && Time.realtimeSinceStartup - start < 10f)
            {
                Tick(first, Time.realtimeSinceStartup - start, 540);
                yield return null;
            }
            Assert.That(ActionProps(npc.Go), Is.GreaterThan(0), "o loop com prop está ativo antes da troca");
            var gameTime = Activator.CreateInstance(Find("Freyja.NpcScheduling.GameTimeSnapshot"), new object[] { 1, 540, 0 });
            first.GetType().GetMethod("Cancel").Invoke(first, new object[] { "routine_switch", Time.realtimeSinceStartup - start, gameTime });
            Tick(first, Time.realtimeSinceStartup - start, 540);
            Tick(first, Time.realtimeSinceStartup - start, 540);
            Assert.That(ActionProps(npc.Go), Is.Zero, "a troca remove o prop da rotina anterior");
            Assert.That(ActionState(npc), Is.Not.EqualTo("running"));

            var next = BuildExecution(npc, "exec-troca-b", "routine-b", untilScheduleEnd: true);
            bool sawProp = false;
            yield return RunUntilFinished(next, 600, saw => sawProp = saw, () => ActionProps(npc.Go) > 0);
            Assert.That(StateOf(next), Is.EqualTo("Completed"), "a rotina seguinte conclui");
            Assert.That(ActionProps(npc.Go), Is.Zero);
        }

        // Desativação com prop anexado: nada fica ativo nem volta com a reativação.
        [UnityTest] public IEnumerator DeactivationRemovesActionPropAndDoesNotReturnOnReactivation()
        {
            var npc = CreateIvo("npc-desativa");
            var exec = BuildExecution(npc, "exec-desativa", "routine-off", untilScheduleEnd: true);
            var start = Time.realtimeSinceStartup;
            while (ActionProps(npc.Go) == 0 && Time.realtimeSinceStartup - start < 10f)
            {
                Tick(exec, Time.realtimeSinceStartup - start, 540);
                yield return null;
            }
            Assert.That(ActionProps(npc.Go), Is.GreaterThan(0), "prop anexado antes da desativação");
            npc.Go.SetActive(false);
            yield return null;
            npc.Go.SetActive(true);
            yield return null;
            Assert.That(ActionProps(npc.Go), Is.Zero, "a desativação libera o prop: ele não volta com a reativação");
            Assert.That(ActionState(npc), Is.Not.EqualTo("running"));
        }

        // Destruição com prop anexado: nenhum prop da ação sobra na cena.
        [UnityTest] public IEnumerator DestructionWithAttachedPropLeavesNoActionPropInScene()
        {
            var npc = CreateIvo("npc-destroi");
            var exec = BuildExecution(npc, "exec-destroi", "routine-destroy", untilScheduleEnd: true);
            var start = Time.realtimeSinceStartup;
            while (ActionProps(npc.Go) == 0 && Time.realtimeSinceStartup - start < 10f)
            {
                Tick(exec, Time.realtimeSinceStartup - start, 540);
                yield return null;
            }
            Assert.That(ActionProps(npc.Go), Is.GreaterThan(0), "prop anexado antes da destruição");
            // Só os props deste ator: os moradores da ilha, se outro teste a deixou carregada, têm os deles.
            var others = SceneActionProps().Where(prop => !prop.IsChildOf(npc.Go.transform)).ToArray();
            var own = SceneActionProps().Except(others).ToArray();
            Assert.That(own, Is.Not.Empty);
            UnityEngine.Object.DestroyImmediate(npc.Go);
            npcs.Remove(npc.Go);
            Assert.That(SceneActionProps().Except(others), Is.Empty, "a destruição não deixa prop da ação na cena");
            yield return null;
            Assert.That(own.Any(prop => prop), Is.False, "os props do ator somem com ele");
        }

        // Legado na mesma cena: o NPC com a ação publicada e o NPC com a animação legada 'water_collect' coexistem.
        [UnityTest] public IEnumerator LegacyAnimationRunsBesideActionOnAnotherNpc()
        {
            var published = CreateIvo("npc-misto-a");
            var legacyNpc = CreateIvo("npc-misto-b");
            var exec = BuildExecution(published, "exec-misto-a", "studio_pescar_lancar", untilScheduleEnd: true);
            var legacyOp = legacyNpc.Ports.GetType().GetMethod("Begin").Invoke(legacyNpc.Ports,
                new object[] { "play_animation", legacyNpc.Id, "exec-misto-b", null, null, "water_collect", 0d });
            Assert.That(legacyOp, Is.Not.Null, "a animação legada inicia no segundo NPC");
            var result = legacyNpc.Ports.GetType().GetMethod("Poll").Invoke(legacyNpc.Ports,
                new object[] { legacyOp, legacyNpc.Id, "exec-misto-b", 0d });
            Assert.That(result.GetType().GetField("Status").GetValue(result).ToString(), Is.EqualTo("Running"));

            bool sawProp = false;
            yield return RunUntilFinished(exec, 600, saw => sawProp = saw, () => ActionProps(published.Go) > 0);
            Assert.That(StateOf(exec), Is.EqualTo("Completed"), "a ação publicada conclui com o legado ativo");
            Assert.That(sawProp, Is.True);
            var cancelled = (bool)legacyNpc.Ports.GetType().GetMethod("Cancel").Invoke(legacyNpc.Ports,
                new object[] { legacyOp, legacyNpc.Id, "exec-misto-b", 0d });
            Assert.That(cancelled, Is.True, "o legado ainda é cancelável depois da ação");
        }
    }
}
#endif
