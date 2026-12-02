using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Tests
{
    // Spec 131: compatibilidade de ação com o catálogo por ativos (geração diferente, mesmos clipes, props e rig).
    public sealed class StudioActionCatalogCompatibilityTests
    {
        private const string Destination = "Assets/_Project/Studio/Actions/__CompatibilityTest.asset";
        private const string Rig = "1c7454b1464f64940a8585f7c956067e";
        private const string RigLocal = "2265145618601765656";
        private const string RigSignature = "33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48";
        private const string ClipGuid = "5e220a3c389264677988ae10c5482184";
        private const string ClipLocal = "2857599376137209812";
        private const string ClipLongLocal = "-2328835098782832033";
        private const string PropGuid = "a9f6c24c6df9c4116935f548b73be357";
        private const string PropLocal = "2304344848807131956";
        private const string PropTwoGuid = "b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0";
        private const string PropTwoLocal = "3";
        private const string PropThreeGuid = "c0c0c0c0c0c0c0c0c0c0c0c0c0c0c0c0";
        private const string PropThreeLocal = "4";
        private const string Generation = "9fe0cafd523946db9cc2f87fc98916a5";
        private const string OtherGeneration = "940f2594c01d4e5984a5ea4070ad6a1d";
        private const double ClipDuration = 0.8333333730697632;
        private const double LongDuration = 2.0;

        private static readonly BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic;
        private static readonly BindingFlags PublicStatic = BindingFlags.Static | BindingFlags.Public;
        private static Type Importer => FindType("Freyja.StudioProof.Editor.StudioProofActionImporter");
        private static Type Compat => FindType("Freyja.StudioProof.Editor.StudioActionCatalogCompatibility");
        private static Type FindType(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private static string Fixture(string name) => Path.Combine(Application.dataPath, "_Project/Editor/FreyjaStudioProof/Tests/EditMode/Fixtures", name);

        [TearDown] public void Cleanup() => AssetDatabase.DeleteAsset(Destination);

        // ---- Construção de JSON (catálogo e ação) ----

        private static string Num(double value) => value.ToString("R", CultureInfo.InvariantCulture);
        private static string Id(string guid, string local) => "{\"guid\":\"" + guid + "\",\"localFileId\":\"" + local + "\"}";
        private static string Rigs(string signature = RigSignature) => "{\"guid\":\"" + Rig + "\",\"localFileId\":\"" + RigLocal + "\",\"signature\":\"" + signature + "\"}";

        private static string Anim(string guid, string local, double duration, string loop = "false", string status = "ready") =>
            "{\"type\":\"animation\",\"guid\":\"" + guid + "\",\"localFileId\":\"" + local + "\",\"status\":\"" + status + "\",\"durationSeconds\":" + Num(duration) +
            ",\"loop\":" + loop + ",\"rigSignature\":\"" + RigSignature + "\",\"character\":" + Id(Rig, RigLocal) + ",\"sourceAsset\":" + Id(guid, local) + "}";
        private static string Model(string signature = RigSignature) =>
            "{\"type\":\"model\",\"guid\":\"" + Rig + "\",\"localFileId\":\"" + RigLocal + "\",\"status\":\"ready\",\"rigSignature\":\"" + signature + "\"}";
        private static string Prop(string guid, string local, string status = "ready") =>
            "{\"type\":\"prop\",\"guid\":\"" + guid + "\",\"localFileId\":\"" + local + "\",\"status\":\"" + status + "\",\"sourceAsset\":" + Id(guid, local) + "}";
        private static string Catalog(string generation, params string[] items) =>
            "{\"schemaVersion\":1,\"generationId\":\"" + generation + "\",\"items\":[" + string.Join(",", items) + "]}";
        private static string FullCatalog(string generation) =>
            Catalog(generation, Model(), Anim(ClipGuid, ClipLocal, ClipDuration), Anim(ClipGuid, ClipLongLocal, LongDuration), Prop(PropGuid, PropLocal));

        private static string Seg(string id, string clipLocal, double duration, string extra = "") =>
            "{\"id\":\"" + id + "\",\"clip\":" + Id(ClipGuid, clipLocal) + ",\"durationSeconds\":" + Num(duration) + ",\"playback\":\"once\",\"speed\":1" + extra + "}";
        // Trecho (v5+): fase Execução, início 0 e fim informado. Versões 5 a 7 exigem estes campos.
        private static string Timing(double clipOut) => ",\"phase\":\"execute\",\"clipIn\":0,\"clipOut\":" + Num(clipOut);
        private static string Doc(int version, string generation, string segments, string tail = "") =>
            "{\"schemaVersion\":" + version + ",\"catalogGenerationId\":\"" + generation + "\",\"rig\":" + Rigs() + ",\"segments\":[" + segments + "]" + tail + "}";
        private static string PropV3(string guid, string local) =>
            ",\"prop\":{\"id\":\"c1111111-1111-4111-8111-111111111111\",\"asset\":" + Id(guid, local) + ",\"anchor\":{\"semanticId\":\"RightHand\",\"nodePath\":\"x\"}}";
        private static string PropInstance(string guid, string local) => "{\"id\":\"" + guid + "\",\"asset\":" + Id(guid, local) + "}";

        // ---- Chamada do predicado por reflexão (a classe fica no assembly do Editor) ----

        private static object Parse(string json) => Importer.GetMethod("ParseObject", Flags).Invoke(null, new object[] { json });
        private static object Check(string action, string catalog) =>
            Compat.GetMethod("Check", PublicStatic).Invoke(null, new[] { Parse(action), Parse(catalog) });
        private static object Field(object target, string name) => target.GetType().GetField(name).GetValue(target);
        private static bool Compatible(object result) => (bool)Field(result, "Compatible");
        private static string Reason(object result) => (string)Field(result, "Reason");
        private static string Where(object result) => (string)Field(result, "Field");

        // ---- Mesma geração ----

        [Test] public void SameGenerationIsCompatibleWithoutLookingAtAssets()
        {
            var result = Check(Doc(1, Generation, Seg("s1", ClipLocal, ClipDuration)), Catalog(Generation));
            Assert.That(Compatible(result), Is.True);
            Assert.That(Reason(result), Is.Null);
        }

        // ---- Geração diferente com ativos iguais ----

        [Test] public void DifferentGenerationWithSameAssetsIsCompatible()
        {
            var result = Check(Doc(1, Generation, Seg("s1", ClipLocal, ClipDuration)), FullCatalog(OtherGeneration));
            Assert.That(Compatible(result), Is.True, Reason(result));
        }

        [Test] public void DurationWithinToleranceIsCompatible()
        {
            var catalog = Catalog(OtherGeneration, Model(), Anim(ClipGuid, ClipLocal, ClipDuration + 5e-5), Prop(PropGuid, PropLocal));
            var result = Check(Doc(1, Generation, Seg("s1", ClipLocal, ClipDuration)), catalog);
            Assert.That(Compatible(result), Is.True, Reason(result));
        }

        [Test] public void DisplacementSegmentWithoutClipIsIgnored()
        {
            var goto_ = "{\"id\":\"g1\",\"kind\":\"goto\",\"phase\":\"entry\",\"destination\":{\"role\":\"target\",\"location\":\"x\"},\"previewSeconds\":1}";
            var result = Check(Doc(6, Generation, Seg("s1", ClipLocal, ClipDuration, Timing(ClipDuration)) + "," + goto_, ",\"repeat\":{\"mode\":\"once\"}"), FullCatalog(OtherGeneration));
            Assert.That(Compatible(result), Is.True, Reason(result));
        }

        // ---- Clipe ----

        [Test] public void MissingClipIsIncompatible()
        {
            var catalog = Catalog(OtherGeneration, Model(), Anim(ClipGuid, ClipLongLocal, LongDuration));
            var result = Check(Doc(1, Generation, Seg("s1", ClipLocal, ClipDuration)), catalog);
            Assert.That(Compatible(result), Is.False);
            Assert.That(Where(result), Is.EqualTo("segments[0].clip"));
            Assert.That(Reason(result), Does.Contain("ausente"));
        }

        [Test] public void NotReadyClipIsIncompatible()
        {
            var catalog = Catalog(OtherGeneration, Model(), Anim(ClipGuid, ClipLocal, ClipDuration, "false", "not-prepared"));
            var result = Check(Doc(1, Generation, Seg("s1", ClipLocal, ClipDuration)), catalog);
            Assert.That(Compatible(result), Is.False);
            Assert.That(Reason(result), Does.Contain("não está pronto"));
        }

        [Test] public void ChangedDurationIsIncompatibleWithReason()
        {
            var catalog = Catalog(OtherGeneration, Model(), Anim(ClipGuid, ClipLocal, 0.9), Prop(PropGuid, PropLocal));
            var result = Check(Doc(1, Generation, Seg("s1", ClipLocal, ClipDuration)), catalog);
            Assert.That(Compatible(result), Is.False);
            Assert.That(Where(result), Is.EqualTo("segments[0].durationSeconds"));
            Assert.That(Reason(result), Does.Contain("Duração"));
        }

        [Test] public void LoopInVersionOneIsIncompatible()
        {
            var catalog = Catalog(OtherGeneration, Model(), Anim(ClipGuid, ClipLocal, ClipDuration, "true"), Prop(PropGuid, PropLocal));
            var result = Check(Doc(1, Generation, Seg("s1", ClipLocal, ClipDuration)), catalog);
            Assert.That(Compatible(result), Is.False);
            Assert.That(Where(result), Is.EqualTo("segments[0].clip"));
            Assert.That(Reason(result), Does.Contain("Loop"));
        }

        [Test] public void V5ClipOutBeyondCatalogDurationIsIncompatible()
        {
            var extra = ",\"phase\":\"execute\",\"clipIn\":0,\"clipOut\":0.9";
            var result = Check(Doc(5, Generation, Seg("s1", ClipLocal, ClipDuration, extra)), FullCatalog(OtherGeneration));
            Assert.That(Compatible(result), Is.False);
            Assert.That(Where(result), Is.EqualTo("segments[0].clipOut"));
        }

        [Test] public void V5LoopIsCompatibleOnlyInExecutePhase()
        {
            var catalog = Catalog(OtherGeneration, Model(), Anim(ClipGuid, ClipLocal, ClipDuration, "true"), Prop(PropGuid, PropLocal));
            var execute = ",\"phase\":\"execute\",\"clipIn\":0,\"clipOut\":" + Num(ClipDuration);
            var entry = ",\"phase\":\"entry\",\"clipIn\":0,\"clipOut\":" + Num(ClipDuration);
            Assert.That(Compatible(Check(Doc(5, Generation, Seg("s1", ClipLocal, ClipDuration, execute)), catalog)), Is.True);
            var refused = Check(Doc(5, Generation, Seg("s1", ClipLocal, ClipDuration, entry)), catalog);
            Assert.That(Compatible(refused), Is.False);
            Assert.That(Reason(refused), Does.Contain("Loop"));
        }

        // ---- Prop ----

        [Test] public void MissingPropIsIncompatible()
        {
            var catalog = Catalog(OtherGeneration, Model(), Anim(ClipGuid, ClipLocal, ClipDuration));
            var result = Check(Doc(3, Generation, Seg("s1", ClipLocal, ClipDuration), PropV3(PropGuid, PropLocal)), catalog);
            Assert.That(Compatible(result), Is.False);
            Assert.That(Where(result), Is.EqualTo("prop.asset"));
            Assert.That(Reason(result), Does.Contain("indisponível"));
        }

        [Test] public void PropNotReadyIsIncompatible()
        {
            var catalog = Catalog(OtherGeneration, Model(), Anim(ClipGuid, ClipLocal, ClipDuration), Prop(PropGuid, PropLocal, "not-prepared"));
            var result = Check(Doc(3, Generation, Seg("s1", ClipLocal, ClipDuration), PropV3(PropGuid, PropLocal)), catalog);
            Assert.That(Compatible(result), Is.False);
            Assert.That(Where(result), Is.EqualTo("prop.asset"));
        }

        [Test] public void V7ChecksEveryPropInstance()
        {
            var props = ",\"props\":[" + PropInstance(PropGuid, PropLocal) + "," + PropInstance(PropTwoGuid, PropTwoLocal) + "," + PropInstance(PropThreeGuid, PropThreeLocal) + "]";
            var segment = Seg("s1", ClipLocal, ClipDuration, Timing(ClipDuration));
            var withoutThird = Catalog(OtherGeneration, Model(), Anim(ClipGuid, ClipLocal, ClipDuration),
                Prop(PropGuid, PropLocal), Prop(PropTwoGuid, PropTwoLocal));
            var missing = Check(Doc(7, Generation, segment, props), withoutThird);
            Assert.That(Compatible(missing), Is.False);
            Assert.That(Where(missing), Is.EqualTo("props[2].asset"));

            var complete = Catalog(OtherGeneration, Model(), Anim(ClipGuid, ClipLocal, ClipDuration),
                Prop(PropGuid, PropLocal), Prop(PropTwoGuid, PropTwoLocal), Prop(PropThreeGuid, PropThreeLocal));
            Assert.That(Compatible(Check(Doc(7, Generation, segment, props), complete)), Is.True);
        }

        // ---- Rig e catálogo ----

        [Test] public void ChangedRigSignatureIsIncompatible()
        {
            var catalog = Catalog(OtherGeneration, Model("outra-assinatura"), Anim(ClipGuid, ClipLocal, ClipDuration), Prop(PropGuid, PropLocal));
            var result = Check(Doc(1, Generation, Seg("s1", ClipLocal, ClipDuration)), catalog);
            Assert.That(Compatible(result), Is.False);
            Assert.That(Where(result), Is.EqualTo("rig"));
            Assert.That(Reason(result), Does.Contain("Rig mudou"));
        }

        [Test] public void MissingRigModelIsIncompatible()
        {
            var catalog = Catalog(OtherGeneration, Anim(ClipGuid, ClipLocal, ClipDuration), Prop(PropGuid, PropLocal));
            var result = Check(Doc(1, Generation, Seg("s1", ClipLocal, ClipDuration)), catalog);
            Assert.That(Compatible(result), Is.False);
            Assert.That(Where(result), Is.EqualTo("rig"));
        }

        [Test] public void CatalogWithoutItemsIsUnavailable()
        {
            var result = Check(Doc(1, Generation, Seg("s1", ClipLocal, ClipDuration)), "{\"schemaVersion\":1,\"generationId\":\"" + OtherGeneration + "\"}");
            Assert.That(Compatible(result), Is.False);
            Assert.That(Where(result), Is.EqualTo("catalogGenerationId"));
            Assert.That(Reason(result), Does.Contain("indisponível"));
        }

        // ---- Importação de ação gravada em geração anterior ----

        private static string WriteCatalog(string json)
        {
            var path = Path.Combine(Path.GetTempPath(), "freyja-compat-" + Guid.NewGuid().ToString("N") + ".json");
            File.WriteAllText(path, json);
            return path;
        }
        private static object PrepareWith(string json, string catalogPath) =>
            Importer.GetMethod("Prepare", Flags).Invoke(null, new object[] { json, catalogPath, Destination });
        private static void Apply(object prepared) => Importer.GetMethod("Apply", Flags).Invoke(null, new[] { prepared });

        [Test] public void ActionFromPreviousGenerationIsImportedWhenAssetsMatch()
        {
            var catalog = WriteCatalog(FullCatalog(OtherGeneration));
            try
            {
                var json = File.ReadAllText(Fixture("action-document.json"));
                Apply(PrepareWith(json, catalog));
                var asset = AssetDatabase.LoadMainAssetAtPath(Destination);
                Assert.That(asset, Is.Not.Null);
                // O documento não é reescrito: a geração gravada na ação continua a da criação.
                Assert.That(new SerializedObject(asset).FindProperty("catalogGenerationId").stringValue, Is.EqualTo(Generation));
            }
            finally { File.Delete(catalog); }
        }

        [Test] public void ActionFromPreviousGenerationIsRefusedWhenClipWasRemoved()
        {
            var catalog = WriteCatalog(Catalog(OtherGeneration, Model(), Prop(PropGuid, PropLocal)));
            try
            {
                var json = File.ReadAllText(Fixture("action-document.json"));
                var error = Assert.Throws<TargetInvocationException>(() => PrepareWith(json, catalog));
                Assert.That(error.InnerException.Message, Does.Contain("ausente"));
                Assert.That(AssetDatabase.LoadMainAssetAtPath(Destination), Is.Null, "nada é escrito quando a importação é recusada");
            }
            finally { File.Delete(catalog); }
        }
    }
}
