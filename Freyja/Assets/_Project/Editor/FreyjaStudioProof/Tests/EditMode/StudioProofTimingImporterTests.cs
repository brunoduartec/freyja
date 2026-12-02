#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;

namespace Freyja.StudioProof.Tests
{
    // Importador v5 (spec 118): velocidade e trecho exigem capacidade aprovada para a geração e o rig;
    // crossfade é recusado pelo importador enquanto o runtime de mistura não existe; nada é gravado em recusa.
    public sealed class StudioProofTimingImporterTests
    {
        private static Type Importer => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Freyja.StudioProof.Editor.StudioProofActionImporter")).First(t => t != null);
        private static readonly BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        private static string Fixture(string name) => Path.Combine(UnityEngine.Application.dataPath, "_Project/Editor/FreyjaStudioProof/Tests/EditMode/Fixtures", name);
        private const string Destination = "Assets/_Project/Studio/Actions/__TimingImporterTest.asset";
        private const string Generation = "940f2594c01d4e5984a5ea4070ad6a1d";
        private const string RigSignature = "33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48";
        private const string Clip1 = "\"clip\": { \"guid\": \"5e220a3c389264677988ae10c5482184\", \"localFileId\": \"2857599376137209812\" }";
        private const string Clip2 = "\"clip\": { \"guid\": \"5e220a3c389264677988ae10c5482184\", \"localFileId\": \"-2328835098782832033\" }";
        private const string Clip3 = "\"clip\": { \"guid\": \"5e220a3c389264677988ae10c5482184\", \"localFileId\": \"-7321412271681594418\" }";
        private string capabilitiesPath;
        private string previousOverride;

        [SetUp] public void Setup()
        {
            capabilitiesPath = Path.Combine(Path.GetTempPath(), "freyja-118-capabilities-" + Guid.NewGuid().ToString("N") + ".json");
            previousOverride = (string)Importer.GetField("TimingCapabilitiesOverride", Flags).GetValue(null);
            Importer.GetField("TimingCapabilitiesOverride", Flags).SetValue(null, capabilitiesPath);
        }

        [TearDown] public void Cleanup()
        {
            Importer.GetField("TimingCapabilitiesOverride", Flags).SetValue(null, previousOverride);
            if (File.Exists(capabilitiesPath)) File.Delete(capabilitiesPath);
            if (AssetDatabase.LoadMainAssetAtPath(Destination)) AssetDatabase.DeleteAsset(Destination);
        }

        private void WriteCapabilities(bool speed, bool trim, bool crossfade = false, string generation = Generation, string rig = RigSignature)
        {
            var json = "{ \"schemaVersion\": 1, \"generationId\": \"" + generation + "\", \"rigSignature\": \"" + rig + "\", \"capabilities\": { " +
                "\"speed\": { \"enabled\": " + speed.ToString().ToLowerInvariant() + " }, " +
                "\"trim\": { \"enabled\": " + trim.ToString().ToLowerInvariant() + " }, " +
                "\"crossfade\": { \"enabled\": " + crossfade.ToString().ToLowerInvariant() + " } } }";
            File.WriteAllText(capabilitiesPath, json);
        }

        // Documento v5: enter normal; execução com velocidade 2 (2,0 s de clip → 1,0 s); saída recortada de 0,2 s.
        private static string Document(string executeOverrides = "", string exitOverrides = "", string generation = Generation) =>
            "{ \"schemaVersion\": 5, \"id\": \"b1180000-0000-4000-8000-000000000118\", \"name\": \"Timing\", " +
            "\"catalogGenerationId\": \"" + generation + "\", " +
            "\"rig\": { \"guid\": \"1c7454b1464f64940a8585f7c956067e\", \"localFileId\": \"2265145618601765656\", \"signature\": \"" + RigSignature + "\" }, " +
            "\"segments\": [ " +
            "{ \"id\": \"c1180000-0000-4000-8000-000000000001\", " + Clip1 + ", \"durationSeconds\": 0.8333333730697632, \"playback\": \"once\", \"speed\": 1, \"phase\": \"enter\", \"clipIn\": 0, \"clipOut\": 0.8333333730697632, \"transitionIn\": { \"kind\": \"cut\" } }, " +
            "{ \"id\": \"c1180000-0000-4000-8000-000000000002\", " + Clip2 + ", \"durationSeconds\": 1.0, \"playback\": \"once\", \"speed\": 2, \"phase\": \"execute\", \"clipIn\": 0, \"clipOut\": 2.0, \"transitionIn\": { \"kind\": \"cut\" }" + executeOverrides + " }, " +
            "{ \"id\": \"c1180000-0000-4000-8000-000000000003\", " + Clip3 + ", \"durationSeconds\": 0.6666667342185974, \"playback\": \"once\", \"speed\": 1, \"phase\": \"exit\", \"clipIn\": 0.2, \"clipOut\": 0.8666667342185974, \"transitionIn\": { \"kind\": \"cut\" }" + exitOverrides + " } ], " +
            "\"prop\": null, \"events\": [], " +
            "\"repeat\": { \"mode\": \"until_stop\", \"count\": null, \"stop\": { \"maxWaitSeconds\": 5, \"onDeadline\": \"cut_to_exit\" } }, " +
            "\"revision\": \"0000000000000000000000000000000000000000000000000000000000000000\" }";

        private static string WithRevision(string json)
        {
            var parsed = Importer.GetMethod("ParseObject", Flags).Invoke(null, new object[] { json });
            parsed.GetType().GetMethod("Remove", new[] { typeof(string) }).Invoke(parsed, new object[] { "revision" });
            var canonical = (string)Importer.GetMethod("Canonical", Flags).Invoke(null, new[] { parsed });
            var revision = (string)Importer.GetMethod("Hash", Flags).Invoke(null, new object[] { canonical });
            return json.Replace("0000000000000000000000000000000000000000000000000000000000000000", revision);
        }

        private object Prepare(string json) => Importer.GetMethod("Prepare", Flags).Invoke(null, new object[] { json, Fixture("action-sequence-catalog.json"), Destination });

        private void AssertRefused(string json, string fragment)
        {
            var error = Assert.Throws<TargetInvocationException>(() => Prepare(WithRevision(json)));
            Assert.That(error.InnerException.Message, Does.Contain(fragment));
        }

        [Test] public void SpeedWithoutApprovedCapabilityIsRefused()
        {
            WriteCapabilities(speed: false, trim: false);
            AssertRefused(Document(), "não aprovada");
        }

        [Test] public void TrimWithoutApprovedCapabilityIsRefused()
        {
            WriteCapabilities(speed: true, trim: false);
            AssertRefused(Document(), "Capacidade de tempo \"trim\"");
        }

        [Test] public void CapabilityApprovedForAnotherGenerationOrRigIsRefused()
        {
            WriteCapabilities(speed: true, trim: true, generation: "0000000000000000000000000000000f");
            AssertRefused(Document(), "não aprovada para esta geração e rig");
            WriteCapabilities(speed: true, trim: true, rig: "00000000000000000000000000000000000000000000000000000000000000ff");
            AssertRefused(Document(), "não aprovada para esta geração e rig");
        }

        [Test] public void SpeedAndTrimPrepareWhenApproved()
        {
            WriteCapabilities(speed: true, trim: true);
            Assert.DoesNotThrow(() => Prepare(WithRevision(Document())));
        }

        [Test] public void CrossfadeIsRefusedEvenWhenApprovedBecauseRuntimeMixerIsMissing()
        {
            WriteCapabilities(speed: true, trim: true, crossfade: true);
            var fade = "";
            var json = Document().Replace("\"speed\": 2, \"phase\": \"execute\", \"clipIn\": 0, \"clipOut\": 2.0, \"transitionIn\": { \"kind\": \"cut\" }",
                "\"speed\": 2, \"phase\": \"execute\", \"clipIn\": 0, \"clipOut\": 2.0, \"transitionIn\": { \"kind\": \"crossfade\", \"durationSeconds\": 0.2 }");
            AssertRefused(json, "runtime de mistura");
        }

        [Test] public void SpeedOutsideRangeIsRefused()
        {
            WriteCapabilities(speed: true, trim: true);
            var json = Document().Replace("\"durationSeconds\": 1.0, \"playback\": \"once\", \"speed\": 2,", "\"durationSeconds\": 0.4444444, \"playback\": \"once\", \"speed\": 4.5,");
            AssertRefused(json, "Velocidade fora de 0,25–4");
        }

        [Test] public void DurationMustMatchTrimAndSpeed()
        {
            WriteCapabilities(speed: true, trim: true);
            var json = Document().Replace("\"durationSeconds\": 0.6666667342185974, \"playback\": \"once\", \"speed\": 1,", "\"durationSeconds\": 0.8666667342185974, \"playback\": \"once\", \"speed\": 1,");
            AssertRefused(json, "Duração efetiva difere do trecho");
        }

        [Test] public void RefusalLeavesNothingWrittenAtDestination()
        {
            WriteCapabilities(speed: false, trim: false);
            AssertRefused(Document(), "não aprovada");
            Assert.That(AssetDatabase.LoadMainAssetAtPath(Destination), Is.Null, "recusa não cria o asset de destino");
        }
    }
}
#endif
