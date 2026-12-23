#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Freyja.Studio.Actions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Freyja.NpcAnimation.Tests
{
    // T013 (spec 128): ação com deslocamento (schema v6) executada pelo NPC Ivo na Ilha_Principal, em Play Mode.
    // A fixture é montada dentro do teste (sem asset permanente): clip com prop, deslocamento por local, clip final.
    // O NpcActivityController do Ivo fica desligado durante o teste; a execução roda pelos portos do próprio NPC.
    public sealed class StudioActionGotoPlaybackTests
    {
        private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        private const string LibraryPath = "Assets/_Project/Studio/Actions/StudioActionLibrary.asset";
        private const string SourceActionId = "00d01a44-e3a4-4ae1-804e-c5349822e788";
        private const string FixtureActionId = "6a1f2c3d-4b5e-4f60-8a7b-9c0d1e2f3a4b";
        private const string IslandPath = "Assets/_Project/Scenes/Ilha_Principal.unity";
        private const string PierPoint = "pier_fishing_point";
        private const string WaterPoint = "well_water";

        private readonly List<GameObject> spawned = new List<GameObject>();
        private readonly List<StudioAction> fixtures = new List<StudioAction>();
        private Component controller, worldDriver;
        private bool controllerWasEnabled, worldDriverWasEnabled;

        // O runner de Play Mode começa numa cena de inicialização: carrega a Ilha_Principal antes de cada teste.
        [UnityTearDown] public IEnumerator UnloadIsland() => IslandTestScene.Unload();

        [UnitySetUp] public IEnumerator LoadIsland()
        {
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(IslandPath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return op;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Ilha_Principal"), "a cena de teste é a Ilha_Principal");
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

        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, Any).SetValue(target, value);

        private static object Get(object target, string name) =>
            target.GetType().GetField(name, Any).GetValue(target);

        private static ScriptableObject Library() => AssetDatabase.LoadAssetAtPath<ScriptableObject>(LibraryPath);

        // Ivo da cena com o controlador de rotina desligado; devolve os componentes usados pelo teste.
        private (GameObject go, Component ports, Component bindings, Transform actor) Ivo()
        {
            var go = GameObject.Find("/Ilha v3 — teste/Moradores/Ivo Batista");
            Assert.That(go, Is.Not.Null, "Ivo Batista na Ilha_Principal");
            var ctrl = go.GetComponent(Find("Freyja.NpcScheduling.Unity.NpcActivityController"));
            if (ctrl) { controller = ctrl; controllerWasEnabled = ((Behaviour)ctrl).enabled; ((Behaviour)ctrl).enabled = false; }
            // O driver do mundo tickaria o Ivo com a própria execução e disputaria a mesma reserva (teste instável após outros testes).
            var driver = UnityEngine.Object.FindFirstObjectByType(Find("Freyja.NpcScheduling.Unity.NpcWorldRuntimeDriver")) as Component;
            if (driver) { worldDriver = driver; worldDriverWasEnabled = ((Behaviour)driver).enabled; ((Behaviour)driver).enabled = false; }
            var ports = go.GetComponent(Find("Freyja.NpcScheduling.Unity.NpcUnityActivityPorts"));
            var bindings = go.GetComponentInChildren(Find("Freyja.NpcScheduling.Unity.NpcAnimatorBindings"), true);
            // Sem o controlador, os portos podem não ter sido inicializados: inicializa com o mesmo contrato do jogo.
            if (ports && Get(ports, "npcId") == null)
            {
                var registry = GameObject.Find("/Ilha v3 — teste/Waypoints da ilha/NPC World Integration v3").GetComponent(Find("Freyja.NpcScheduling.Unity.NpcLocationRegistry"));
                var owner = go.GetComponent<Freyja.SmartObjects.SmartObjectReservationOwner>();
                ports.GetType().GetMethod("Initialize").Invoke(ports, new object[] { "world_ivo", owner, registry, bindings, go.transform });
            }
            return (go, ports, bindings, go.transform);
        }

        // Fixture v6: clip (com prop anexado) -> deslocamento -> clip final (com soltar o prop).
        private StudioAction BuildFixture(string destinationLocation, string attachSegmentPhase = "execute")
        {
            var source = (StudioAction)Library().GetType().GetMethod("Find").Invoke(Library(), new object[] { SourceActionId });
            Assert.That(source, Is.Not.Null, "ação de referência publicada");
            var clipA = source.GetSegment(0).Clip;
            var clipB = source.GetSegment(source.SegmentCount - 1).Clip;
            Assert.That(clipA && clipB, Is.True, "clips de referência");

            var action = ScriptableObject.CreateInstance<StudioAction>();
            fixtures.Add(action);
            var first = new StudioActionSegment();
            Set(first, "segmentId", "a0000000-0000-4000-8000-000000000001");
            Set(first, "clipGuid", "x"); Set(first, "clipLocalFileId", "1");
            Set(first, "durationSeconds", clipA.length); Set(first, "clip", clipA);
            Set(first, "phase", attachSegmentPhase); Set(first, "speed", 1f); Set(first, "clipIn", 0f); Set(first, "clipOut", clipA.length);
            var goto_ = new StudioActionSegment();
            Set(goto_, "segmentId", "a0000000-0000-4000-8000-000000000002");
            Set(goto_, "kind", "goto"); Set(goto_, "phase", "execute"); Set(goto_, "destinationLocation", destinationLocation);
            Set(goto_, "previewSeconds", 3f); Set(goto_, "durationSeconds", 0f);
            var last = new StudioActionSegment();
            Set(last, "segmentId", "a0000000-0000-4000-8000-000000000003");
            Set(last, "clipGuid", "y"); Set(last, "clipLocalFileId", "1");
            Set(last, "durationSeconds", clipB.length); Set(last, "clip", clipB);
            Set(last, "phase", "execute"); Set(last, "speed", 1f); Set(last, "clipIn", 0f); Set(last, "clipOut", clipB.length);

            Set(action, "actionId", FixtureActionId); Set(action, "actionName", "Fixture goto");
            Set(action, "revision", new string('a', 64)); Set(action, "rigSignature", source.RigSignature);
            Set(action, "schemaVersion", 6); Set(action, "repeatMode", "once"); Set(action, "repeatCount", 0);
            Set(action, "segments", new[] { first, goto_, last });
            Set(action, "durationSeconds", clipA.length + clipB.length);
            Set(action, "propInstanceId", "prop-goto-test"); Set(action, "propAnchorSemanticId", "RightHand"); Set(action, "propAnchorNodePath", "mixamorig:RightHand");
            Set(action, "propPrefab", source.PropPrefab); Set(action, "propLocalScale", Vector3.one);
            var attach = new StudioActionEvent("e-attach", "prop-goto-test", "attach", first.Id, 0.05f);
            var detach = new StudioActionEvent("e-detach", "prop-goto-test", "detach", last.Id, 0.05f);
            Set(action, "events", new[] { attach, detach });
            return action;
        }

        // Porto com a ação da fixture na lista local e a receita: move ao local, toca o trecho 0, move ao local final,
        // toca o trecho 1 (com a fixture de deslocamento em um único passo de cada trecho).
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
            var intent = Activator.CreateInstance(intentType, new object[] { npcId, "fixture_goto", "", 1, 480, 600, 1, origin, "src", "entry", null });
            var recipeType = Find("Freyja.NpcScheduling.Execution.ActivityRecipe");
            var recipe = Activator.CreateInstance(recipeType);
            recipeType.GetProperty("ActivityId").SetValue(recipe, "fixture_goto");
            recipeType.GetProperty("Steps").SetValue(recipe, list);
            var execType = Find("Freyja.NpcScheduling.Execution.ActivityExecution");
            return Activator.CreateInstance(execType, new object[] { executionId, intent, recipe, false, ports, null, 12 });
        }

        private static string Tick(object execution, double elapsed)
        {
            var execType = execution.GetType();
            var gameTime = Activator.CreateInstance(Find("Freyja.NpcScheduling.GameTimeSnapshot"), new object[] { 1, 540, 0 });
            execType.GetMethod("Tick").Invoke(execution, new object[] { elapsed, gameTime });
            return execType.GetProperty("State").GetValue(execution).ToString();
        }

        private static string StateOf(object execution) => execution.GetType().GetProperty("State").GetValue(execution).ToString();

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

        // Roda a execução até término ou falha; devolve o estado final e se o prop apareceu durante o deslocamento.
        private static IEnumerator RunUntilFinished(object execution, GameObject go, Action<string, bool, bool> done, float seconds)
        {
            var start = Time.realtimeSinceStartup;
            string state = null; bool sawPropWhileMoving = false, sawPropAtStart = false;
            while (Time.realtimeSinceStartup - start < seconds)
            {
                state = Tick(execution, Time.realtimeSinceStartup - start);
                if (state == "Moving" && ActionProps(go) > 0) sawPropWhileMoving = true;
                if (ActionProps(go) > 0) sawPropAtStart = true;
                if (state == "Completed" || state == "Cancelled" || state == "Failed") break;
                yield return null;
            }
            done(state, sawPropWhileMoving, sawPropAtStart);
        }

        // Ir ao cais, pegar a vara (prop na mão), andar até o ponto final e soltar: prop atravessa o deslocamento e sai no fim.
        [UnityTest] public IEnumerator GotoBetweenPiecesKeepsPropInHandAndDetachesAtEnd()
        {
            var (go, ports, bindings, actor) = Ivo();
            var action = BuildFixture(PierPoint);
            Register(ports, action);
            var exec = BuildExecution("exec-goto-a", ports, (string)Get(ports, "npcId") ?? "world_ivo",
                new[] { "move_to", "play_animation", "move_to", "play_animation" },
                new[] { "square_largo", "studio:" + FixtureActionId + "#0", PierPoint, "studio:" + FixtureActionId + "#1" });
            bool propMoving = false, propStart = false; string state = null;
            yield return RunUntilFinished(exec, go, (s, m, p) => { state = s; propMoving = m; propStart = p; }, 120f);
            Assert.That(state, Is.EqualTo("Completed"), "a rotina com deslocamento conclui");
            Assert.That(propStart, Is.True, "o prop foi anexado no primeiro trecho");
            Assert.That(propMoving, Is.True, "o prop continuou na mão durante o deslocamento");
            Assert.That(ActionProps(go), Is.Zero, "o prop sai no fim da execução");
        }

        // Cancelamento no meio do caminho entre trechos: prop e reserva saem imediatamente.
        [UnityTest] public IEnumerator CancelMidWalkReleasesPropImmediately()
        {
            var (go, ports, bindings, actor) = Ivo();
            var action = BuildFixture(PierPoint);
            Register(ports, action);
            var exec = BuildExecution("exec-goto-cancel", ports, (string)Get(ports, "npcId") ?? "world_ivo",
                new[] { "move_to", "play_animation", "move_to", "play_animation" },
                new[] { "square_largo", "studio:" + FixtureActionId + "#0", PierPoint, "studio:" + FixtureActionId + "#1" });
            var start = Time.realtimeSinceStartup;
            string state = null;
            while (Time.realtimeSinceStartup - start < 60f)
            {
                state = Tick(exec, Time.realtimeSinceStartup - start);
                if (state == "Moving" && ActionProps(go) > 0) break;
                yield return null;
            }
            Assert.That(state, Is.EqualTo("Moving"), "o NPC está andando com o prop na mão");
            var gameTime = Activator.CreateInstance(Find("Freyja.NpcScheduling.GameTimeSnapshot"), new object[] { 1, 540, 0 });
            exec.GetType().GetMethod("Cancel").Invoke(exec, new object[] { "test_cancel", Time.realtimeSinceStartup - start, gameTime });
            Tick(exec, Time.realtimeSinceStartup - start);
            yield return null;
            Assert.That(StateOf(exec), Is.EqualTo("Cancelled"));
            Assert.That(ActionProps(go), Is.Zero, "o cancelamento no caminho solta o prop");
        }

        // Destino inexistente no registro de locais: a execução falha com motivo e não deixa prop nem reserva.
        [UnityTest] public IEnumerator UnreachableDestinationFailsWithCleanup()
        {
            var (go, ports, bindings, actor) = Ivo();
            var action = BuildFixture("ponto_que_nao_existe");
            Register(ports, action);
            var exec = BuildExecution("exec-goto-fail", ports, (string)Get(ports, "npcId") ?? "world_ivo",
                new[] { "move_to", "play_animation", "move_to", "play_animation" },
                new[] { "square_largo", "studio:" + FixtureActionId + "#0", "ponto_que_nao_existe", "studio:" + FixtureActionId + "#1" });
            bool propSeen = false; string state = null;
            yield return RunUntilFinished(exec, go, (s, m, p) => { state = s; propSeen = p; }, 120f);
            Assert.That(state, Is.EqualTo("Failed"), "destino inalcançável falha");
            Assert.That(ActionProps(go), Is.Zero, "a falha não deixa prop na mão");
            Assert.That(propSeen, Is.True, "o prop chegou a ser anexado no primeiro trecho antes da falha");
        }

        // Buscar água: pegar o balde (anexa), andar até o poço, soltar o balde no fim.
        [UnityTest] public IEnumerator FetchWaterStyleCarriesPropToWellAndReleasesIt()
        {
            var (go, ports, bindings, actor) = Ivo();
            var action = BuildFixture(WaterPoint);
            Register(ports, action);
            var exec = BuildExecution("exec-goto-water", ports, (string)Get(ports, "npcId") ?? "world_ivo",
                new[] { "move_to", "play_animation", "move_to", "play_animation" },
                new[] { "square_largo", "studio:" + FixtureActionId + "#0", WaterPoint, "studio:" + FixtureActionId + "#1" });
            bool propMoving = false; string state = null;
            yield return RunUntilFinished(exec, go, (s, m, p) => { state = s; propMoving = m; }, 120f);
            Assert.That(state, Is.EqualTo("Completed"));
            Assert.That(propMoving, Is.True, "o balde foi levado na mão até o poço");
            Assert.That(ActionProps(go), Is.Zero);
        }
    }
}
#endif
