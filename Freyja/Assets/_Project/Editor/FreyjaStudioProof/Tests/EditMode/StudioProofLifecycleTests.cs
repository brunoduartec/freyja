#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Freyja.StudioProof.Tests
{
    // Modelo de ciclo v4 (spec 114) pelos vetores de data-model.md: entrada 0,83 s, iteração 2 s, saída 0,87 s.
    public sealed class StudioActionLifecycleModelTests
    {
        private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private static readonly BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const double E = 0.83, I = 2, X = 0.87;

        private static object Model(int[] phases, (int seg, bool attach, double local)[] events, bool untilStop, int natural, double maxWait)
        {
            var type = Find("Freyja.Studio.Actions.StudioActionLifecycle");
            var specType = type.GetNestedType("EventSpec");
            var specs = Array.CreateInstance(specType, events.Length);
            for (var i = 0; i < events.Length; i++)
            {
                var spec = Activator.CreateInstance(specType);
                specType.GetField("SegmentIndex").SetValue(spec, events[i].seg);
                specType.GetField("Attach").SetValue(spec, events[i].attach);
                specType.GetField("LocalSeconds").SetValue(spec, events[i].local);
                specs.SetValue(spec, i);
            }
            var durations = new[] { E, I, X };
            return Activator.CreateInstance(type, new object[] { durations, phases, specs, untilStop, natural, maxWait });
        }
        private static object Standard(bool untilStop = true, int natural = -1, double maxWait = 5, params (int seg, bool attach, double local)[] events) =>
            Model(new[] { 0, 1, 2 }, events, untilStop, natural, maxWait);
        private static object Resolve(object model, double time) => model.GetType().GetMethod("Resolve").Invoke(model, new object[] { time });
        private static T Field<T>(object obj, string name) => (T)obj.GetType().GetField(name).GetValue(obj);
        private static T Prop<T>(object obj, string name) => (T)obj.GetType().GetProperty(name).GetValue(obj);
        private static bool Stop(object model, double now) => (bool)model.GetType().GetMethod("RequestStop").Invoke(model, new object[] { now });
        private static object Deliveries(object model, double now, out int count)
        {
            count = 0;
            var deliveries = new System.Collections.Generic.List<object>();
            var method = model.GetType().GetMethod("NextDelivery");
            while (true)
            {
                var args = new object[] { now, null };
                if (!(bool)method.Invoke(model, args)) break;
                deliveries.Add(args[1]);
            }
            count = deliveries.Count;
            return deliveries;
        }
        private static void Near(double expected, double actual, string message) => Assert.That(actual, Is.EqualTo(expected).Within(1e-4), message);

        [Test] public void VectorsResolveAsDataModel()
        {
            var model = Standard();
            var start = Resolve(model, 0);
            Assert.That(Field<int>(start, "Phase"), Is.EqualTo(0)); Assert.That(Field<int>(start, "SegmentIndex"), Is.EqualTo(0));
            var boundary = Resolve(model, E);
            Assert.That(Field<int>(boundary, "Phase"), Is.EqualTo(1)); Assert.That(Field<int>(boundary, "Iteration"), Is.EqualTo(0));
            Near(0, Field<float>(boundary, "LocalTime"), "fronteira entrada → execução");
            var third = Resolve(model, E + 2 * I + 1);
            Assert.That(Field<int>(third, "Iteration"), Is.EqualTo(2)); Near(1, Field<float>(third, "LocalTime"), "meio da iteração 3");
        }

        [Test] public void StopWithSlackFinishesIterationThenExits()
        {
            var model = Standard(maxWait: 5);
            Assert.That(Stop(model, 1.5), Is.True);
            var exit = Resolve(model, E + I);
            Assert.That(Field<int>(exit, "Phase"), Is.EqualTo(2));
            Assert.That(Prop<bool>(model, "CutByDeadline"), Is.False);
            Near(E + I, Prop<double>(model, "ExitStartSeconds"), "saída no fim da iteração");
        }

        [Test] public void StopWithoutSlackCutsToExitImmediately()
        {
            var model = Standard(maxWait: 0.5);
            Assert.That(Stop(model, 1.0), Is.True);
            Assert.That(Prop<bool>(model, "CutByDeadline"), Is.True);
            Near(1.0, Prop<double>(model, "ExitStartSeconds"), "corte no instante do pedido");
        }

        [Test] public void StopInEnterGoesToExitAtEnterWithoutIterations()
        {
            var model = Standard();
            Stop(model, 0.4);
            Near(E, Prop<double>(model, "ExitStartSeconds"), "saída em 0,83");
        }

        [Test] public void RepeatedStopIsNoOpAndCountIgnoresStop()
        {
            var model = Standard();
            Assert.That(Stop(model, 1.5), Is.True);
            Assert.That(Stop(model, 2.0), Is.False, "segundo pedido é no-op");
            var counted = Standard(untilStop: false, natural: 3);
            Assert.That(Stop(counted, 1.5), Is.False, "count não aceita pedido de término");
            Near(E + 3 * I, Prop<double>(counted, "ExitStartSeconds"), "count 3 termina pela contagem");
        }

        [Test] public void EventsDeliverOncePerIterationInOrder()
        {
            var model = Standard(events: new[] { (1, true, 0.2), (1, false, 1.0) });
            Stop(model, E + 2 * I + 0.5); // conclui a iteração 2 (fim em E + 3I)
            var list = (System.Collections.Generic.List<object>)Deliveries(model, E + 3 * I + 0.5, out int count);
            Assert.That(count, Is.EqualTo(6));
            var times = list.Select(d => Field<double>(d, "At")).ToArray();
            Assert.That(times, Is.Ordered);
            Assert.That(list.Select(d => Field<bool>(d, "Attach")).ToArray(), Is.EqualTo(new[] { true, false, true, false, true, false }));
        }

        [Test] public void DetachAtIterationEndComesBeforeAttachAtNextIterationStart()
        {
            // Mesmo instante (fim da iteração 0 = início da 1) para a mesma instância: o detach vem antes do attach (spec 119),
            // senão o attach falhava com prop_already_attached.
            var model = Standard(events: new[] { (1, true, 0.0), (1, false, I) });
            Stop(model, E + I + 0.5);
            var list = (System.Collections.Generic.List<object>)Deliveries(model, E + 2 * I + 5, out int count);
            Assert.That(list.Select(d => Field<bool>(d, "Attach")).Take(4).ToArray(), Is.EqualTo(new[] { true, false, true, false }));
        }

        [Test] public void BoundaryStopDoesNotStartTheNextIteration()
        {
            var model = Standard(events: new[] { (1, true, 0.0), (1, false, I) });
            Stop(model, E + 0.5); // folga de 5 s: conclui a iteração 0 em E + I
            var list = (System.Collections.Generic.List<object>)Deliveries(model, E + 5, out int count);
            Assert.That(count, Is.EqualTo(2), "a iteração 1 não começa: nenhum attach extra");
            Near(E + I, Field<double>(list[1], "At"), "detach no fim da iteração 0");
        }

        [Test] public void CutDeliversSyntheticDetachAtExitStart()
        {
            var model = Standard(maxWait: 0.5, events: new[] { (1, true, 0.1), (1, false, 1.2) });
            Stop(model, 1.5);
            var list = (System.Collections.Generic.List<object>)Deliveries(model, 1.6, out int count);
            Assert.That(count, Is.EqualTo(2));
            Assert.That(Field<int>(list[1], "EventIndex"), Is.EqualTo(-1), "desanexo sintético do corte");
            Near(1.5, Field<double>(list[1], "At"), "no instante do corte");
        }
    }

    // Importador v4 (spec 114) pelas mesmas regras da API, sem escrever assets: só Prepare e validadores.
    public sealed class StudioProofLifecycleImporterTests
    {
        private static readonly BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic;
        private static Type Importer => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Freyja.StudioProof.Editor.StudioProofActionImporter")).First(t => t != null);
        private static string Fixture(string name) => Path.Combine(UnityEngine.Application.dataPath, "_Project/Editor/FreyjaStudioProof/Tests/EditMode/Fixtures", name);
        private const string Destination = "Assets/_Project/Studio/Actions/__LifecycleImporterTest.asset";

        private static string Seg(string id, string clip, string duration, string phase) =>
            "{ \"id\": \"" + id + "\", " + clip + ", \"durationSeconds\": " + duration + ", \"playback\": \"once\", \"speed\": 1, \"phase\": \"" + phase + "\" }";
        private const string Clip1 = "\"clip\": { \"guid\": \"5e220a3c389264677988ae10c5482184\", \"localFileId\": \"2857599376137209812\" }";
        private const string Clip2 = "\"clip\": { \"guid\": \"5e220a3c389264677988ae10c5482184\", \"localFileId\": \"-2328835098782832033\" }";
        private const string Clip3 = "\"clip\": { \"guid\": \"5e220a3c389264677988ae10c5482184\", \"localFileId\": \"-7321412271681594418\" }";

        // Documento v4 válido: entrada, duas execuções e saída; sem prop; repetição até o término.
        private static string Document(string segments = null, string repeat = null) =>
            "{ \"schemaVersion\": 4, \"id\": \"b1111111-1111-4111-8111-111111111111\", \"name\": \"Ciclo\", " +
            "\"catalogGenerationId\": \"940f2594c01d4e5984a5ea4070ad6a1d\", " +
            "\"rig\": { \"guid\": \"1c7454b1464f64940a8585f7c956067e\", \"localFileId\": \"2265145618601765656\", \"signature\": \"33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48\" }, " +
            "\"segments\": " + (segments ?? DefaultSegments) + ", \"prop\": null, \"events\": [], " +
            "\"repeat\": " + (repeat ?? "{ \"mode\": \"until_stop\", \"count\": null, \"stop\": { \"maxWaitSeconds\": 5, \"onDeadline\": \"cut_to_exit\" } }") + ", " +
            "\"revision\": \"0000000000000000000000000000000000000000000000000000000000000000\" }";
        private const string DefaultSegments =
            "[ { \"id\": \"c1111111-1111-4111-8111-111111111111\", " + "\"clip\": { \"guid\": \"5e220a3c389264677988ae10c5482184\", \"localFileId\": \"2857599376137209812\" }, \"durationSeconds\": 0.8333333730697632, \"playback\": \"once\", \"speed\": 1, \"phase\": \"enter\" }," +
            "  { \"id\": \"c2222222-2222-4222-8222-222222222222\", \"clip\": { \"guid\": \"5e220a3c389264677988ae10c5482184\", \"localFileId\": \"-2328835098782832033\" }, \"durationSeconds\": 2.0, \"playback\": \"once\", \"speed\": 1, \"phase\": \"execute\" }," +
            "  { \"id\": \"c3333333-3333-4333-8333-333333333333\", \"clip\": { \"guid\": \"5e220a3c389264677988ae10c5482184\", \"localFileId\": \"-7321412271681594418\" }, \"durationSeconds\": 0.8666667342185974, \"playback\": \"once\", \"speed\": 1, \"phase\": \"exit\" } ]";

        private static string WithRevision(string json)
        {
            var parsed = Importer.GetMethod("ParseObject", Flags).Invoke(null, new object[] { json });
            parsed.GetType().GetMethod("Remove", new[] { typeof(string) }).Invoke(parsed, new object[] { "revision" });
            var canonical = (string)Importer.GetMethod("Canonical", Flags).Invoke(null, new[] { parsed });
            var revision = (string)Importer.GetMethod("Hash", Flags).Invoke(null, new object[] { canonical });
            return json.Replace("0000000000000000000000000000000000000000000000000000000000000000", revision);
        }
        private static object Prepare(string json) => Importer.GetMethod("Prepare", Flags).Invoke(null, new object[] { json, Fixture("action-sequence-catalog.json"), Destination });
        private static void AssertRejected(string json, string fragment)
        {
            var error = Assert.Throws<TargetInvocationException>(() => Prepare(WithRevision(json)));
            Assert.That(error.InnerException.Message, Does.Contain(fragment));
        }
        private static void AssertEventsRejected(string events, string fragment)
        {
            var wrapper = Importer.GetMethod("ParseObject", Flags).Invoke(null, new object[] { "{\"events\": " + events + ", \"segments\": " + DefaultSegments + "}" });
            var type = wrapper.GetType();
            var eventArray = type.GetMethod("get_Item", new[] { typeof(string) }).Invoke(wrapper, new object[] { "events" });
            var segmentArray = type.GetMethod("get_Item", new[] { typeof(string) }).Invoke(wrapper, new object[] { "segments" });
            var error = Assert.Throws<TargetInvocationException>(() => Importer.GetMethod("ValidateLifecycleEvents", Flags)
                .Invoke(null, new[] { (object)"c4444444-4444-4444-8444-444444444444", eventArray, segmentArray, new double[] { 0.8333333730697632, 2.0, 0.8666667342185974 } }));
            Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
        }

        [Test] public void ValidV4DocumentPreparesWithPhasesAndRepeat()
        {
            Assert.DoesNotThrow(() => Prepare(WithRevision(Document())));
        }

        [Test] public void V4RejectsOutOfOrderPhasesEmptyExecutionAndInvalidRepeat()
        {
            AssertRejected(Document(segments: "[ " + Seg("c1111111-1111-4111-8111-111111111111", Clip1, "0.8333333730697632", "enter") + ", " +
                Seg("c3333333-3333-4333-8333-333333333333", Clip3, "0.8666667342185974", "exit") + ", " +
                Seg("c2222222-2222-4222-8222-222222222222", Clip2, "2.0", "execute") + " ]"), "contíguas");
            AssertRejected(Document(segments: "[ " + Seg("c1111111-1111-4111-8111-111111111111", Clip1, "0.8333333730697632", "enter") + " ]"), "ao menos um segmento");
            AssertRejected(Document(repeat: "{ \"mode\": \"count\", \"count\": 0, \"stop\": null }"), "1 a 100");
            AssertRejected(Document(repeat: "{ \"mode\": \"until_stop\", \"count\": null, \"stop\": { \"maxWaitSeconds\": 0, \"onDeadline\": \"cut_to_exit\" } }"), "(0, 30]");
            AssertRejected(Document(repeat: "{ \"mode\": \"forever\", \"count\": null, \"stop\": null }"), "Modo de repetição");
        }

        [Test] public void V4EventsFollowIterationStateRules()
        {
            const string seg = "\"segmentId\": \"c2222222-2222-4222-8222-222222222222\"";
            const string id = "\"propInstanceId\": \"c4444444-4444-4444-8444-444444444444\"";
            AssertEventsRejected("[ { \"id\": \"e1111111-1111-4111-8111-111111111111\", " + id + ", \"type\": \"attach\", " + seg + ", \"localTimeSeconds\": 0.2 } ]",
                "anexo sem detach na mesma iteração");
            AssertEventsRejected("[ { \"id\": \"e1111111-1111-4111-8111-111111111111\", " + id + ", \"type\": \"detach\", " + seg + ", \"localTimeSeconds\": 0.5 } ]",
                "Detach sem prop anexado");
            AssertEventsRejected("[ { \"id\": \"e1111111-1111-4111-8111-111111111111\", " + id + ", \"type\": \"attach\", \"segmentId\": \"c3333333-3333-4333-8333-333333333333\", \"localTimeSeconds\": 0.1 } ]",
                "Ao fim da saída o prop deve estar desanexado");
            AssertEventsRejected("[ { \"id\": \"e1111111-1111-4111-8111-111111111111\", " + id + ", \"type\": \"attach\", " + seg + ", \"localTimeSeconds\": 0.2 }, " +
                "{ \"id\": \"e2222222-2222-4222-8222-222222222222\", " + id + ", \"type\": \"detach\", " + seg + ", \"localTimeSeconds\": 0.2 } ]",
                "mesmo tempo no mesmo segmento");
        }
    }

    // Loader de receitas (spec 114): until só em play_animation de ação Studio com schedule_end.
    public sealed class ActivityRecipeLifecycleLoaderTests
    {
        private static readonly BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic;
        private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private static void ValidateStep(string action, string animation, string until)
        {
            var stepType = Find("Freyja.NpcScheduling.Execution.ActivityStep");
            var step = Activator.CreateInstance(stepType);
            stepType.GetProperty("Action").SetValue(step, action);
            stepType.GetProperty("Animation").SetValue(step, animation);
            stepType.GetProperty("Until").SetValue(step, until);
            Find("Freyja.NpcScheduling.Execution.ActivityRecipeLoader").GetMethod("ValidateStep", Flags).Invoke(null, new object[] { "sit", step, 0 });
        }

        [Test] public void StudioPlayAnimationAcceptsScheduleEnd() => Assert.DoesNotThrow(() => ValidateStep("play_animation", "studio:0561ba65-657c-4835-a2b0-dd82efc7eb51", "schedule_end"));
        [Test] public void UntilOnNonStudioAnimationIsRejected() =>
            Assert.That(Assert.Throws<TargetInvocationException>(() => ValidateStep("play_animation", "sit_down", "schedule_end")).InnerException.Message, Does.Contain("studio:"));
        [Test] public void UntilOnOtherStepsIsRejected() =>
            Assert.That(Assert.Throws<TargetInvocationException>(() => ValidateStep("move_to", "", "schedule_end")).InnerException, Is.Not.Null);
        [Test] public void StudioPlayAnimationWithDurationUntilIsRejected() =>
            Assert.That(Assert.Throws<TargetInvocationException>(() => ValidateStep("play_animation", "studio:0561ba65-657c-4835-a2b0-dd82efc7eb51", "duration")).InnerException.Message, Does.Contain("schedule_end"));
    }
}
#endif
