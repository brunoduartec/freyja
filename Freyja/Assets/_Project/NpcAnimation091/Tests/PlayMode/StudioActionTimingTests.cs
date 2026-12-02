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
    // Testes Play Mode da spec 118 (schema v5): velocidade, trecho e eventos em tempo de clip.
    // Tolerância de fronteira fixada antes da medição: 1 quadro a 30 fps (1/30 s).
    // O relógio usado é o tempo lógico do próprio binding (`lifecycleElapsed`), não o do loop de teste.
    public sealed class StudioActionTimingTests
    {
        private static readonly double FrameTolerance = 1.0 / 30.0;
        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private const string UalGuid = "5e220a3c389264677988ae10c5482184";
        private const long EnterLocal = 2857599376137209812L, ExecuteLocal = -2328835098782832033L, ExitLocal = -7321412271681594418L;
        private const string RigGuid = "1c7454b1464f64940a8585f7c956067e";
        private const long RigLocal = 2265145618601765656L;

        private ScriptableObject action;
        private readonly List<GameObject> npcs = new List<GameObject>();

        private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private static void SetPrivate(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
        private static object GetPrivate(object target, string name) => target.GetType().GetField(name, Private).GetValue(target);

        private static AnimationClip ClipAt(string guid, long localId) =>
            AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)).OfType<AnimationClip>()
                .FirstOrDefault(c => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(c, out string _, out long local) && local == localId);

        [SetUp] public void Setup()
        {
            var actionType = Find("Freyja.Studio.Actions.StudioAction");
            action = ScriptableObject.CreateInstance(actionType);
            SetPrivate(action, "actionId", "t1180000-0000-4000-8000-000000000118");
            SetPrivate(action, "rigSignature", "33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48");
        }

        [TearDown] public void Cleanup()
        {
            foreach (var go in npcs) if (go) UnityEngine.Object.DestroyImmediate(go);
            npcs.Clear();
            if (action) UnityEngine.Object.DestroyImmediate(action);
        }

        private sealed class Npc { public GameObject Go; public Component Bindings; public Animator Animator; }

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
            return new Npc { Go = go, Bindings = bindings, Animator = animator };
        }

        // Ação v5: entrada e saída inteiras; execução com velocidade e trecho dados. Eventos em tempo de clip,
        // convertidos para tempo efetivo como o importador faz (localTimeSeconds = (clip − in) / speed).
        private (float enter, float exec, float exit) BuildV5(float speed, float clipIn, float clipOut, (string type, float clipTime)[] events = null)
        {
            var enter = ClipAt(UalGuid, EnterLocal);
            var execute = ClipAt(UalGuid, ExecuteLocal);
            var exit = ClipAt(UalGuid, ExitLocal);
            Assert.That(enter && execute && exit, Is.True, "clips UAL ausentes");
            Assert.That(clipOut <= execute.length + 1e-4f, Is.True, "trecho passa do clip de execução");
            var segmentType = Find("Freyja.Studio.Actions.StudioActionSegment");
            var specs = new[] { (EnterLocal, enter, "enter", 1f, 0f, enter.length), (ExecuteLocal, execute, "execute", speed, clipIn, clipOut),
                (ExitLocal, exit, "exit", 1f, 0f, exit.length) };
            var segments = Array.CreateInstance(segmentType, specs.Length);
            for (var i = 0; i < specs.Length; i++)
            {
                var (local, clip, phase, s, cin, cout) = specs[i];
                var segment = Activator.CreateInstance(segmentType);
                SetPrivate(segment, "segmentId", "seg-" + i);
                SetPrivate(segment, "clipGuid", UalGuid);
                SetPrivate(segment, "clipLocalFileId", local.ToString());
                SetPrivate(segment, "clip", clip);
                SetPrivate(segment, "phase", phase);
                SetPrivate(segment, "speed", s);
                SetPrivate(segment, "clipIn", cin);
                SetPrivate(segment, "clipOut", cout);
                SetPrivate(segment, "durationSeconds", (cout - cin) / s);
                segments.SetValue(segment, i);
            }
            SetPrivate(action, "segments", segments);
            SetPrivate(action, "schemaVersion", 5);
            SetPrivate(action, "repeatMode", "once");
            SetPrivate(action, "repeatCount", 0);
            var prefab = new GameObject("TimingTestProp");
            prefab.SetActive(false);
            SetPrivate(action, "propInstanceId", "c1180000-0000-4000-8000-000000000118");
            SetPrivate(action, "propAnchorSemanticId", "RightHand");
            SetPrivate(action, "propPrefab", prefab);
            var eventType = Find("Freyja.Studio.Actions.StudioActionEvent");
            events ??= new[] { ("attach", clipIn), ("detach", clipOut) };
            var list = Array.CreateInstance(eventType, events.Length);
            for (var i = 0; i < events.Length; i++)
            {
                var ev = Activator.CreateInstance(eventType);
                var effective = (events[i].clipTime - clipIn) / speed;
                SetPrivate(ev, "eventId", "ev-" + i);
                SetPrivate(ev, "propInstanceId", "c1180000-0000-4000-8000-000000000118");
                SetPrivate(ev, "eventType", events[i].type);
                SetPrivate(ev, "segmentId", "seg-1");
                SetPrivate(ev, "localTimeSeconds", effective);
                list.SetValue(ev, i);
            }
            SetPrivate(action, "events", list);
            return (enter.length, (clipOut - clipIn) / speed, exit.length);
        }

        private static double Elapsed(Npc npc) => (double)GetPrivate(npc.Bindings, "lifecycleElapsed");
        private static string StateOf(Npc npc) => (string)npc.Bindings.GetType().GetProperty("ActionState").GetValue(npc.Bindings);

        private bool TryBegin(Npc npc, string id)
        {
            var args = new object[] { action, id, null };
            var result = (bool)npc.Bindings.GetType().GetMethod("TryBeginAction").Invoke(npc.Bindings, args);
            if (!result) TestContext.WriteLine("Início recusado: " + args[2]);
            return result;
        }

        // Registra cada evento entregue com o tempo lógico do binding no instante da entrega.
        private sealed class Delivered { public readonly List<(string type, double at)> Items = new List<(string, double)>(); }
        private static Delivered UseClock(Npc npc)
        {
            var delivered = new Delivered();
            var eventType = Find("Freyja.Studio.Actions.StudioActionEvent");
            var sinkType = typeof(Func<,>).MakeGenericType(eventType, typeof(string));
            var parameter = System.Linq.Expressions.Expression.Parameter(eventType, "ev");
            var record = new Func<object, string>(ev =>
            {
                delivered.Items.Add(((string)ev.GetType().GetProperty("Type").GetValue(ev), Elapsed(npc)));
                return null;
            });
            var call = System.Linq.Expressions.Expression.Invoke(System.Linq.Expressions.Expression.Constant(record),
                System.Linq.Expressions.Expression.Convert(parameter, typeof(object)));
            var sink = System.Linq.Expressions.Expression.Lambda(sinkType, call, parameter).Compile();
            npc.Bindings.GetType().GetProperty("ActionEventSink").SetValue(npc.Bindings, sink);
            return delivered;
        }

        private static IEnumerator RunToEnd(Npc npc, float timeoutSeconds)
        {
            var until = Time.realtimeSinceStartup + timeoutSeconds;
            while (StateOf(npc) == "running" && Time.realtimeSinceStartup < until) yield return null;
        }

        private Npc StartV5(string id) => CreateNpc(id);

        [UnityTest] public IEnumerator SpeedShortensExecutionWithinOneFrame()
        {
            var (enter, exec, exit) = BuildV5(speed: 2f, clipIn: 0f, clipOut: ClipAt(UalGuid, ExecuteLocal).length);
            var npc = StartV5("timing-speed");
            Assert.That(TryBegin(npc, "speed-run"), Is.True, "início aceito");
            yield return RunToEnd(npc, 15f);
            Assert.That(StateOf(npc), Is.EqualTo("completed"));
            var expected = enter + exec + exit;
            var error = Elapsed(npc) - expected;
            TestContext.WriteLine($"velocidade 2: total esperado {expected:F4} s, concluído em {Elapsed(npc):F4} s, erro {error * 1000:F1} ms");
            Assert.That(error, Is.InRange(-1e-4, FrameTolerance), "fronteira de término dentro de 1 quadro");
        }

        [UnityTest] public IEnumerator TrimShortensExecutionWithinOneFrame()
        {
            var executeLength = ClipAt(UalGuid, ExecuteLocal).length;
            var (enter, exec, exit) = BuildV5(speed: 1f, clipIn: 0.3f, clipOut: executeLength);
            var npc = StartV5("timing-trim");
            Assert.That(TryBegin(npc, "trim-run"), Is.True, "início aceito");
            yield return RunToEnd(npc, 15f);
            Assert.That(StateOf(npc), Is.EqualTo("completed"));
            var expected = enter + exec + exit;
            var error = Elapsed(npc) - expected;
            TestContext.WriteLine($"trecho 0,3 s: total esperado {expected:F4} s, concluído em {Elapsed(npc):F4} s, erro {error * 1000:F1} ms");
            Assert.That(error, Is.InRange(-1e-4, FrameTolerance), "fronteira de término dentro de 1 quadro");
        }

        [UnityTest] public IEnumerator EventsAnchoredInClipTimeAreDeliveredAtEffectiveTimes()
        {
            var executeLength = ClipAt(UalGuid, ExecuteLocal).length;
            // Trecho 0,2–executeLength a velocidade 2: attach no clip 0,6 s (efetivo 0,2 s) e detach no clip 1,4 s (efetivo 0,6 s).
            var (enter, _, _) = BuildV5(speed: 2f, clipIn: 0.2f, clipOut: executeLength,
                events: new[] { ("attach", 0.6f), ("detach", 1.4f) });
            var npc = StartV5("timing-events");
            var delivered = UseClock(npc);
            Assert.That(TryBegin(npc, "events-run"), Is.True, "início aceito");
            yield return RunToEnd(npc, 15f);
            Assert.That(delivered.Items.Count, Is.EqualTo(2), "os dois eventos são entregues");
            var attach = delivered.Items[0];
            var detach = delivered.Items[1];
            Assert.That(attach.type, Is.EqualTo("attach"));
            Assert.That(detach.type, Is.EqualTo("detach"));
            TestContext.WriteLine($"attach em {attach.at:F4} s (esperado {enter + 0.2:F4}); detach em {detach.at:F4} s (esperado {enter + 0.6:F4})");
            Assert.That(attach.at - (enter + 0.2), Is.InRange(-1e-4, FrameTolerance), "attach no quadro do clip");
            Assert.That(detach.at - (enter + 0.6), Is.InRange(-1e-4, FrameTolerance), "detach no quadro do clip");
        }
    }
}
#endif
