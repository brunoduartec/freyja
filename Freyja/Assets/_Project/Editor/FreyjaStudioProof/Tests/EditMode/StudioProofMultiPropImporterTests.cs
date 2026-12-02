#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Tests
{
    // Importador v7 (spec 119): de duas a três instâncias de prop, eventos por propInstanceId, regras por instância,
    // mão ocupada recusada, ordem estável no mesmo instante e transfer só com a capacidade `transfer` aprovada.
    public sealed class StudioProofMultiPropImporterTests
    {
        private const string Destination = "Assets/_Project/Studio/Actions/__MultiPropImporterTest.asset";
        private const string Generation = "940f2594c01d4e5984a5ea4070ad6a1d";
        private const string RigSignature = "33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48";
        private const string PropGuid = "a9f6c24c6df9c4116935f548b73be357";
        private const string PropLocal = "2304344848807131956";
        private const string RightPath = "IvoBatista/IvoBatistaRig/mixamorig:Hips/mixamorig:Spine/mixamorig:Spine1/mixamorig:Spine2/mixamorig:RightShoulder/mixamorig:RightArm/mixamorig:RightForeArm/mixamorig:RightHand";
        private const string LeftPath = "IvoBatista/IvoBatistaRig/mixamorig:Hips/mixamorig:Spine/mixamorig:Spine1/mixamorig:Spine2/mixamorig:LeftShoulder/mixamorig:LeftArm/mixamorig:LeftForeArm/mixamorig:LeftHand";
        private const string FitJson = "{ \"localPosition\": [-0.008573725644355039, 0.0032758753144814176, 0.005139662147735586], \"localRotation\": [-0.6528224140890101, 0.49950522826170035, -0.5657408705574186, 0.06522798466270506], \"localScale\": [0.015, 0.015, 0.015], \"localPivot\": [0, 0, 0] }";
        private const string S1 = "c1190000-0000-4000-8000-000000000001", S2 = "c1190000-0000-4000-8000-000000000002", S3 = "c1190000-0000-4000-8000-000000000003";
        private const string A = "c1190000-0000-4000-8000-00000000000a", B = "c1190000-0000-4000-8000-00000000000b", C = "c1190000-0000-4000-8000-00000000000c";
        private static readonly BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        private static Type Importer => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Freyja.StudioProof.Editor.StudioProofActionImporter")).First(t => t != null);
        private static string Fixture(string name) => Path.Combine(UnityEngine.Application.dataPath, "_Project/Editor/FreyjaStudioProof/Tests/EditMode/Fixtures", name);
        private string capabilitiesPath, previousOverride;

        [SetUp] public void Setup()
        {
            capabilitiesPath = Path.Combine(Path.GetTempPath(), "freyja-119-capabilities-" + Guid.NewGuid().ToString("N") + ".json");
            previousOverride = (string)Importer.GetField("TimingCapabilitiesOverride", Flags).GetValue(null);
            Importer.GetField("TimingCapabilitiesOverride", Flags).SetValue(null, capabilitiesPath);
            WriteCapabilities(transfer: false);
        }

        [TearDown] public void Cleanup()
        {
            Importer.GetField("TimingCapabilitiesOverride", Flags).SetValue(null, previousOverride);
            if (File.Exists(capabilitiesPath)) File.Delete(capabilitiesPath);
            if (AssetDatabase.LoadMainAssetAtPath(Destination)) AssetDatabase.DeleteAsset(Destination);
        }

        private void WriteCapabilities(bool transfer)
        {
            var json = "{ \"schemaVersion\": 1, \"generationId\": \"" + Generation + "\", \"rigSignature\": \"" + RigSignature + "\", \"capabilities\": { " +
                "\"speed\": { \"enabled\": false }, \"trim\": { \"enabled\": false }, \"crossfade\": { \"enabled\": false }, " +
                "\"transfer\": { \"enabled\": " + transfer.ToString().ToLowerInvariant() + " } } }";
            File.WriteAllText(capabilitiesPath, json);
        }

        private static string Prop(string id, string semantic, string path) =>
            "{ \"id\": \"" + id + "\", \"asset\": { \"guid\": \"" + PropGuid + "\", \"localFileId\": \"" + PropLocal + "\" }, " +
            "\"anchor\": { \"semanticId\": \"" + semantic + "\", \"nodePath\": \"" + path + "\" }, \"fit\": " + FitJson + " }";
        private static string Ev(string id, string instance, string type, string segment, string time, string extra = "") =>
            "{ \"id\": \"" + id + "\", \"propInstanceId\": \"" + instance + "\", \"type\": \"" + type + "\", \"segmentId\": \"" + segment + "\", \"clipTimeSeconds\": " + time + extra + " }";
        private static string Transfer(string id, string instance, string segment, string time, string semantic, string path) =>
            Ev(id, instance, "transfer", segment, time, ", \"toAnchor\": { \"semanticId\": \"" + semantic + "\", \"nodePath\": \"" + path + "\" }, \"toFit\": " + FitJson);

        // Três segmentos de clip com fases enter, execute e exit (sem trecho nem velocidade: sem capacidade de tempo).
        private static string Document(string props, string events) =>
            "{ \"schemaVersion\": 7, \"id\": \"b1190000-0000-4000-8000-000000000119\", \"name\": \"Vários props\", " +
            "\"catalogGenerationId\": \"" + Generation + "\", " +
            "\"rig\": { \"guid\": \"1c7454b1464f64940a8585f7c956067e\", \"localFileId\": \"2265145618601765656\", \"signature\": \"" + RigSignature + "\" }, " +
            "\"segments\": [ " +
            "{ \"id\": \"" + S1 + "\", \"clip\": { \"guid\": \"5e220a3c389264677988ae10c5482184\", \"localFileId\": \"2857599376137209812\" }, \"durationSeconds\": 0.8333333730697632, \"playback\": \"once\", \"speed\": 1, \"phase\": \"enter\", \"clipIn\": 0, \"clipOut\": 0.8333333730697632, \"transitionIn\": { \"kind\": \"cut\" } }, " +
            "{ \"id\": \"" + S2 + "\", \"clip\": { \"guid\": \"5e220a3c389264677988ae10c5482184\", \"localFileId\": \"-2328835098782832033\" }, \"durationSeconds\": 2.0, \"playback\": \"once\", \"speed\": 1, \"phase\": \"execute\", \"clipIn\": 0, \"clipOut\": 2.0, \"transitionIn\": { \"kind\": \"cut\" } }, " +
            "{ \"id\": \"" + S3 + "\", \"clip\": { \"guid\": \"5e220a3c389264677988ae10c5482184\", \"localFileId\": \"-7321412271681594418\" }, \"durationSeconds\": 0.8666667342185974, \"playback\": \"once\", \"speed\": 1, \"phase\": \"exit\", \"clipIn\": 0, \"clipOut\": 0.8666667342185974, \"transitionIn\": { \"kind\": \"cut\" } } ], " +
            "\"props\": [ " + props + " ], \"events\": [ " + events + " ], " +
            "\"repeat\": { \"mode\": \"once\", \"count\": null, \"stop\": null }, " +
            "\"revision\": \"0000000000000000000000000000000000000000000000000000000000000000\" }";

        private static string WithRevision(string json)
        {
            var parsed = Importer.GetMethod("ParseObject", Flags).Invoke(null, new object[] { json });
            parsed.GetType().GetMethod("Remove", new[] { typeof(string) }).Invoke(parsed, new object[] { "revision" });
            var canonical = (string)Importer.GetMethod("Canonical", Flags).Invoke(null, new[] { parsed });
            var revision = (string)Importer.GetMethod("Hash", Flags).Invoke(null, new object[] { canonical });
            return json.Replace("0000000000000000000000000000000000000000000000000000000000000000", revision);
        }

        private static object Prepare(string json) => Importer.GetMethod("Prepare", Flags).Invoke(null, new object[] { WithRevision(json), Fixture("action-multiprop-catalog.json"), Destination });
        private static void Apply(object prepared) => Importer.GetMethod("Apply", Flags).Invoke(null, new[] { prepared });
        private static object FieldOf(object target, string name) => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        private static object PropertyOf(object target, string name) => target.GetType().GetProperty(name).GetValue(target);

        private static void AssertRefused(string json, string fragment)
        {
            var error = Assert.Throws<TargetInvocationException>(() => Prepare(json), fragment);
            Assert.That(error.InnerException.Message, Does.Contain(fragment));
            Assert.That(AssetDatabase.LoadMainAssetAtPath(Destination), Is.Null, "nada gravado em recusa");
        }

        // Um prop por mão, anexados no enter e desanexados no exit: caso base válido.
        private static string TwoProps() => Prop(A, "RightHand", RightPath) + ", " + Prop(B, "LeftHand", LeftPath);
        private static string BaseEvents() =>
            Ev("d1190000-0000-4000-8000-00000000000a", A, "attach", S1, "0.2") + ", " +
            Ev("d1190000-0000-4000-8000-00000000000b", B, "attach", S1, "0.2") + ", " +
            Ev("d1190000-0000-4000-8000-00000000001a", A, "detach", S3, "0.5") + ", " +
            Ev("d1190000-0000-4000-8000-00000000001b", B, "detach", S3, "0.6");

        [Test] public void TwoInstancesPrepareWithOrderedEvents()
        {
            var prepared = Prepare(Document(TwoProps(), BaseEvents()));
            var prefabs = (GameObject[])FieldOf(prepared, "propPrefabs");
            Assert.That(prefabs.Length, Is.EqualTo(2));
            Assert.That(prefabs.All(p => p != null), Is.True, "prefab de cada instância resolvido pela identidade");
            var times = (double[])FieldOf(prepared, "eventTimes");
            Assert.That(times.Length, Is.EqualTo(4));
            Assert.That(times[0], Is.EqualTo(0.2).Within(1e-9), "attach de A (ordem ordinal no empate)");
            Assert.That(times[1], Is.EqualTo(0.2).Within(1e-9), "attach de B no mesmo instante");
        }

        [Test] public void TwoInstancesApplyToAssetWithPerInstanceEvents()
        {
            Apply(Prepare(Document(TwoProps(), BaseEvents())));
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Destination);
            Assert.That(asset, Is.Not.Null);
            Assert.That((bool)PropertyOf(asset, "HasProp"), Is.True);
            var props = ((System.Collections.IEnumerable)PropertyOf(asset, "Props")).Cast<object>().ToList();
            Assert.That(props.Count, Is.EqualTo(2));
            Assert.That(PropertyOf(props[0], "InstanceId"), Is.EqualTo(A));
            Assert.That(PropertyOf(props[1], "AnchorSemanticId"), Is.EqualTo("LeftHand"));
            var events = ((System.Collections.IEnumerable)PropertyOf(asset, "Events")).Cast<object>().ToList();
            Assert.That(events.Count, Is.EqualTo(4));
            Assert.That(PropertyOf(events[0], "PropInstanceId"), Is.EqualTo(A));
            Assert.That(PropertyOf(events[1], "PropInstanceId"), Is.EqualTo(B));
            Assert.That(Flag(Prepare(Document(TwoProps(), BaseEvents())), "alreadyApplied"), Is.True, "reimportação idempotente");
        }

        [Test] public void ThreeInstancesOneHandEachAreAccepted()
        {
            // Terceira instância na direita só depois que a primeira sai (exit), como o balde e a vara na mesma mão.
            var props = TwoProps() + ", " + Prop(C, "RightHand", RightPath);
            var events = BaseEvents() + ", " +
                Ev("d1190000-0000-4000-8000-00000000002a", C, "attach", S3, "0.7") + ", " +
                Ev("d1190000-0000-4000-8000-00000000002b", C, "detach", S3, "0.8");
            Assert.DoesNotThrow(() => Prepare(Document(props, events)));
        }

        [Test] public void SingleInstanceInV7IsRefused()
        {
            AssertRefused(Document(Prop(A, "RightHand", RightPath), "" + Ev("d1190000-0000-4000-8000-00000000000a", A, "attach", S1, "0.2") + ", " + Ev("d1190000-0000-4000-8000-00000000001a", A, "detach", S3, "0.5")), "de duas a três");
        }

        [Test] public void FourInstancesAreRefused()
        {
            var props = TwoProps() + ", " + Prop(C, "RightHand", RightPath) + ", " + Prop("c1190000-0000-4000-8000-00000000000d", "LeftHand", LeftPath);
            AssertRefused(Document(props, BaseEvents()), "de duas a três");
        }

        [Test] public void DuplicateInstanceIdsAreRefused()
        {
            AssertRefused(Document(Prop(A, "RightHand", RightPath) + ", " + Prop(A, "LeftHand", LeftPath), BaseEvents()), "únicos");
        }

        [Test] public void EventForUnknownInstanceIsRefused()
        {
            var events = BaseEvents().Replace("\"propInstanceId\": \"" + B + "\", \"type\": \"detach\"", "\"propInstanceId\": \"" + C + "\", \"type\": \"detach\"");
            AssertRefused(Document(TwoProps(), events), "inexistente");
        }

        [Test] public void TwoInstancesOnSameHandAtTheSameTimeAreRefused()
        {
            var props = Prop(A, "RightHand", RightPath) + ", " + Prop(B, "RightHand", RightPath);
            AssertRefused(Document(props, BaseEvents()), "mesma âncora");
        }

        [Test] public void DetachAndAttachOnSameHandAtSameInstantIsAccepted()
        {
            // Mesmo instante: detach (A) antes de attach (B) na mesma mão; a ordem estável torna isso válido.
            var props = Prop(A, "RightHand", RightPath) + ", " + Prop(B, "RightHand", RightPath);
            var events =
                Ev("d1190000-0000-4000-8000-00000000000a", A, "attach", S1, "0.2") + ", " +
                Ev("d1190000-0000-4000-8000-00000000000c", B, "attach", S3, "0.4") + ", " +
                Ev("d1190000-0000-4000-8000-00000000001a", A, "detach", S3, "0.4") + ", " +
                Ev("d1190000-0000-4000-8000-00000000001b", B, "detach", S3, "0.7");
            Assert.DoesNotThrow(() => Prepare(Document(props, events)));
        }

        [Test] public void AttachWithoutDetachInExecuteIsRefused()
        {
            var events = Ev("d1190000-0000-4000-8000-00000000000a", A, "attach", S2, "0.5") + ", " +
                Ev("d1190000-0000-4000-8000-00000000001a", A, "detach", S3, "0.5");
            AssertRefused(Document(TwoProps(), events), "estado inicial");
        }

        [Test] public void PropLeftAttachedAtExitIsRefused()
        {
            var events = Ev("d1190000-0000-4000-8000-00000000000a", A, "attach", S1, "0.2") + ", " + Ev("d1190000-0000-4000-8000-00000000000b", B, "attach", S1, "0.2") + ", " +
                Ev("d1190000-0000-4000-8000-00000000001b", B, "detach", S3, "0.6");
            AssertRefused(Document(TwoProps(), events), "desanexado");
        }

        [Test] public void TransferWithoutApprovedCapabilityIsRefused()
        {
            var events = Ev("d1190000-0000-4000-8000-00000000000a", A, "attach", S1, "0.2") + ", " +
                Transfer("d1190000-0000-4000-8000-00000000001a", A, S3, "0.1", "LeftHand", LeftPath) + ", " +
                Ev("d1190000-0000-4000-8000-00000000001b", A, "detach", S3, "0.5");
            AssertRefused(Document(TwoProps(), events), "não aprovada");
        }

        // Com a capacidade aprovada (fixture), o transfer é aceito e grava o destino.
        private string TransferEvents(string transferSemantic = "LeftHand", string transferPath = null, string transferTime = "0.1", string detachTime = "0.5")
        {
            return Ev("d1190000-0000-4000-8000-00000000000a", A, "attach", S1, "0.2") + ", " +
                Transfer("d1190000-0000-4000-8000-00000000001a", A, S3, transferTime, transferSemantic, transferPath ?? LeftPath) + ", " +
                Ev("d1190000-0000-4000-8000-00000000001b", A, "detach", S3, detachTime);
        }

        [Test] public void TransferWhenApprovedAppliesDestinationAndFit()
        {
            WriteCapabilities(transfer: true);
            Apply(Prepare(Document(Prop(A, "RightHand", RightPath) + ", " + Prop(B, "LeftHand", LeftPath),
                TransferEvents() + ", " + Ev("d1190000-0000-4000-8000-00000000002a", B, "attach", S3, "0.6") + ", " + Ev("d1190000-0000-4000-8000-00000000002b", B, "detach", S3, "0.8"))));
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Destination);
            var events = ((System.Collections.IEnumerable)PropertyOf(asset, "Events")).Cast<object>().ToList();
            var transfer = events.First(e => (string)PropertyOf(e, "Type") == "transfer");
            Assert.That(PropertyOf(transfer, "ToAnchorSemanticId"), Is.EqualTo("LeftHand"));
            Assert.That(PropertyOf(transfer, "ToAnchorNodePath"), Is.EqualTo(LeftPath));
        }

        [Test] public void TransferToSameHandIsRefused()
        {
            WriteCapabilities(transfer: true);
            AssertRefused(Document(TwoProps(), TransferEvents(transferSemantic: "RightHand", transferPath: RightPath)), "mão diferente");
        }

        [Test] public void TransferWithoutAttachedInstanceIsRefused()
        {
            WriteCapabilities(transfer: true);
            var events = Transfer("d1190000-0000-4000-8000-00000000001a", A, S3, "0.1", "LeftHand", LeftPath) + ", " + Ev("d1190000-0000-4000-8000-00000000002a", A, "attach", S3, "0.2") + ", " + Ev("d1190000-0000-4000-8000-00000000002b", A, "detach", S3, "0.5");
            AssertRefused(Document(TwoProps(), events), "exige instância anexada");
        }

        [Test] public void TransferTargetMissingInRigIsRefused()
        {
            WriteCapabilities(transfer: true);
            AssertRefused(Document(TwoProps(), TransferEvents(transferPath: "IvoBatista/Inexistente/LeftHand")), "não existe no rig");
        }

        [Test] public void TransferSimultaneousWithDetachOfSameInstanceIsRefused()
        {
            WriteCapabilities(transfer: true);
            AssertRefused(Document(TwoProps(), TransferEvents(transferTime: "0.5", detachTime: "0.5")), "mesmo tempo");
        }

        [Test] public void TransferToHandOccupiedByOtherInstanceIsRefused()
        {
            WriteCapabilities(transfer: true);
            var events = Ev("d1190000-0000-4000-8000-00000000000a", A, "attach", S1, "0.2") + ", " + Ev("d1190000-0000-4000-8000-00000000000b", B, "attach", S1, "0.2") + ", " +
                Transfer("d1190000-0000-4000-8000-00000000001a", A, S3, "0.1", "LeftHand", LeftPath) + ", " +
                Ev("d1190000-0000-4000-8000-00000000001b", A, "detach", S3, "0.5") + ", " + Ev("d1190000-0000-4000-8000-00000000001c", B, "detach", S3, "0.6");
            AssertRefused(Document(TwoProps(), events), "mesma âncora");
        }

        [Test] public void TransferInsideExecuteMustReturnToStartingHand()
        {
            WriteCapabilities(transfer: true);
            var events = Ev("d1190000-0000-4000-8000-00000000000a", A, "attach", S1, "0.2") + ", " +
                Transfer("d1190000-0000-4000-8000-00000000002a", A, S2, "0.5", "LeftHand", LeftPath) + ", " +
                Ev("d1190000-0000-4000-8000-00000000001a", A, "detach", S3, "0.5");
            AssertRefused(Document(TwoProps(), events), "voltar ao encaixe inicial");
        }

        [Test] public void TransferBeforeAttachInSameInstantFreesHandForOtherInstance()
        {
            // No mesmo instante, transfer (A sai da direita) vem antes de attach (B entra na direita).
            WriteCapabilities(transfer: true);
            var props = Prop(A, "RightHand", RightPath) + ", " + Prop(B, "RightHand", RightPath);
            var events = Ev("d1190000-0000-4000-8000-00000000000a", A, "attach", S1, "0.2") + ", " +
                Transfer("d1190000-0000-4000-8000-00000000001a", A, S3, "0.4", "LeftHand", LeftPath) + ", " +
                Ev("d1190000-0000-4000-8000-00000000002a", B, "attach", S3, "0.4") + ", " +
                Ev("d1190000-0000-4000-8000-00000000001b", A, "detach", S3, "0.6") + ", " +
                Ev("d1190000-0000-4000-8000-00000000002b", B, "detach", S3, "0.7");
            Assert.DoesNotThrow(() => Prepare(Document(props, events)));
        }

        private static bool Flag(object prepared, string name) => (bool)FieldOf(prepared, name);
    }
}
#endif
