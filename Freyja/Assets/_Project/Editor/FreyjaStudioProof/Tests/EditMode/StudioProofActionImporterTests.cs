using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Tests
{
    public sealed class StudioProofActionImporterTests
    {
        private const string Destination = "Assets/_Project/Studio/Actions/__ImporterTest.asset";
        private static readonly BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic;
        private static Type Importer => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Freyja.StudioProof.Editor.StudioProofActionImporter")).First(t => t != null);
        private static string Fixture(string name) => Path.Combine(Application.dataPath,"_Project/Editor/FreyjaStudioProof/Tests/EditMode/Fixtures",name);
        private string Json => File.ReadAllText(Fixture("action-document.json"));
        private string SequenceJson => WithRevision(File.ReadAllText(Fixture("action-sequence-document.json")));
        private object Prepare(string json = null) => Importer.GetMethod("Prepare",Flags).Invoke(null,new object[] { json ?? Json, Fixture("action-catalog.json"), Destination });
        private object PrepareSequence(string json = null) => Importer.GetMethod("Prepare",Flags).Invoke(null,new object[] { json ?? SequenceJson, Fixture("action-sequence-catalog.json"), Destination });
        private static void Apply(object prepared) => Importer.GetMethod("Apply",Flags).Invoke(null,new[] {prepared});
        private static bool Flag(object prepared,string name) => (bool)prepared.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(prepared);
        private static string WithRevision(string json)
        {
            var parsed=Importer.GetMethod("ParseObject",Flags).Invoke(null,new object[]{json});
            var type=parsed.GetType();
            type.GetMethod("Remove",new[]{typeof(string)}).Invoke(parsed,new object[]{"revision"});
            var canonical=(string)Importer.GetMethod("Canonical",Flags).Invoke(null,new[]{parsed});
            var revision=(string)Importer.GetMethod("Hash",Flags).Invoke(null,new object[]{canonical});
            var tokenType=FindType("Newtonsoft.Json.Linq.JToken");
            var revisionToken=tokenType.GetMethod("FromObject",new[]{typeof(object)}).Invoke(null,new object[]{revision});
            type.GetMethod("Add",new[]{typeof(string),tokenType}).Invoke(parsed,new[]{(object)"revision",revisionToken});
            return type.GetMethod("ToString",Type.EmptyTypes).Invoke(parsed,null).ToString();
        }
        [TearDown] public void Cleanup()
        {
            Importer.GetField("BeforeSaveForTests",Flags).SetValue(null,null);
            AssetDatabase.DeleteAsset(Destination);
        }
        [TestCase("0", "N0000000000000000")]
        [TestCase("-0.0", "N0000000000000000")]
        [TestCase("1", "N3ff0000000000000")]
        [TestCase("0.000001", "N3eb0c6f7a0b5ed8d")]
        [TestCase("1e-7", "N3e7ad7f29abcaf48")]
        [TestCase("1e20", "N4415af1d78b58c40")]
        [TestCase("0.8333333730697632", "N3feaaaaac0000000")]
        [TestCase("\"ação 🐟\"", "\"ação 🐟\"")]
        public void CanonicalMatchesSharedVectors(string json,string expected)
        {
            var tokenType=FindType("Newtonsoft.Json.Linq.JToken");
            var token=tokenType.GetMethod("Parse",new[]{typeof(string)}).Invoke(null,new object[]{json});
            Assert.That(Importer.GetMethod("Canonical",Flags).Invoke(null,new[]{token}),Is.EqualTo(expected));
        }
        [Test] public void CanonicalStringsMatchJavaScriptVectors()
        {
            var stringify=Importer.GetMethod("CanonicalString",Flags);
            var cases=new[]
            {
                new[] { "2026-11-29T12:34:56Z", "\"2026-11-29T12:34:56Z\"" },
                new[] { "linha\u2028parágrafo\u2029", "\"linha\u2028parágrafo\u2029\"" },
                new[] { "a/b\\c\"d\b\f\n\r\t\u0001", "\"a/b\\\\c\\\"d\\b\\f\\n\\r\\t\\u0001\"" },
                new[] { "🐟", "\"🐟\"" },
                new[] { new string((char)0xd800,1), "\"\\ud800\"" },
                new[] { new string((char)0xdc00,1), "\"\\udc00\"" }
            };
            foreach(var vector in cases)
                Assert.That(stringify.Invoke(null,new object[]{vector[0]}),Is.EqualTo(vector[1]));
        }
        [Test] public void DateLikeJsonRemainsAStringInDocumentAndCatalogParser()
        {
            var obj=Importer.GetMethod("ParseObject",Flags).Invoke(null,new object[]{"{\"name\":\"2026-11-29T12:34:56Z\"}"});
            Assert.That(Importer.GetMethod("Canonical",Flags).Invoke(null,new[]{obj}),Is.EqualTo("{\"name\":\"2026-11-29T12:34:56Z\"}"));
        }
        private static Type FindType(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name)).First(t=>t!=null);

        [Test] public void ImportDoesNotSaveOtherDirtyAssets()
        {
            const string otherPath="Assets/_Project/Studio/Actions/__OtherDirtyTest.asset";
            try
            {
                var other=ScriptableObject.CreateInstance(FindType("Freyja.Studio.Actions.StudioAction"));
                AssetDatabase.CreateAsset(other,otherPath);
                var diskBefore=File.ReadAllText(otherPath);
                var so=new SerializedObject(other); so.FindProperty("actionName").stringValue="unsaved"; so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(other);
                Apply(Prepare());
                Assert.That(EditorUtility.IsDirty(other),Is.True);
                Assert.That(File.ReadAllText(otherPath),Is.EqualTo(diskBefore));
            }
            finally { AssetDatabase.DeleteAsset(otherPath); }
        }
        [Test] public void FailedSaveRestoresExistingDestination()
        {
            Apply(Prepare());
            var asset=AssetDatabase.LoadMainAssetAtPath(Destination);
            var serialized=new SerializedObject(asset); serialized.FindProperty("actionName").stringValue="local edit"; serialized.ApplyModifiedPropertiesWithoutUndo();
            var before=EditorJsonUtility.ToJson(asset); var prepared=Prepare();
            Importer.GetField("BeforeSaveForTests",Flags).SetValue(null,(Action)(()=>throw new InvalidOperationException("injected failure")));
            var error=Assert.Throws<TargetInvocationException>(()=>Apply(prepared));
            Assert.That(error.InnerException.Message,Does.Contain("injected failure"));
            Assert.That(EditorJsonUtility.ToJson(asset),Is.EqualTo(before));
        }
        [Test] public void ReplacementAfterPreviewIsRejected()
        {
            Apply(Prepare()); var prepared=Prepare();
            var original=AssetDatabase.LoadMainAssetAtPath(Destination); var copy=UnityEngine.Object.Instantiate(original);
            AssetDatabase.DeleteAsset(Destination); AssetDatabase.CreateAsset(copy,Destination);
            var error=Assert.Throws<TargetInvocationException>(()=>Apply(prepared));
            Assert.That(error.InnerException.Message,Does.Contain("mudou"));
        }

        [Test] public void ImportsOriginalAndReimportIsIdempotent()
        {
            Apply(Prepare());
            var asset=AssetDatabase.LoadMainAssetAtPath(Destination);
            Assert.That(asset,Is.Not.Null);
            var serialized=new SerializedObject(asset);
            Assert.That(serialized.FindProperty("clip").objectReferenceValue,Is.Not.Null);
            Assert.That(Flag(Prepare(),"alreadyApplied"),Is.True);
        }
        [Test] public void ImportsAllV2SegmentsInOrderWithDirectReferencesAndReimportIsIdempotent()
        {
            var prepared=PrepareSequence();
            Assert.That(((Array)prepared.GetType().GetField("clips",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(prepared)).Length,Is.EqualTo(3));
            Apply(prepared);
            var asset=AssetDatabase.LoadMainAssetAtPath(Destination);
            Assert.That(asset,Is.Not.Null);
            var serialized=new SerializedObject(asset);
            var segments=serialized.FindProperty("segments");
            Assert.That(segments.arraySize,Is.EqualTo(3));
            var expected=new[]{
                ("5e220a3c389264677988ae10c5482184","2857599376137209812"),
                ("5e220a3c389264677988ae10c5482184","-2328835098782832033"),
                ("5e220a3c389264677988ae10c5482184","-7321412271681594418")
            };
            for(var i=0;i<segments.arraySize;i++)
            {
                var entry=segments.GetArrayElementAtIndex(i);
                Assert.That(entry.FindPropertyRelative("clipGuid").stringValue,Is.EqualTo(expected[i].Item1));
                Assert.That(entry.FindPropertyRelative("clipLocalFileId").stringValue,Is.EqualTo(expected[i].Item2));
                Assert.That(entry.FindPropertyRelative("clip").objectReferenceValue,Is.Not.Null);
            }
            Assert.That(Flag(PrepareSequence(),"alreadyApplied"),Is.True);
        }
        [Test] public void V2RejectsDuplicateSegmentIdsAndInvalidThirdClipWithoutChangingDestination()
        {
            var bad=SequenceJson.Replace("71b0a195-c2f4-4b2b-9a5d-f750696915da","dc4d748b-2c2e-4db3-a6c8-a15993c52567");
            bad=WithRevision(bad);
            var duplicate=Assert.Throws<TargetInvocationException>(()=>PrepareSequence(bad));
            Assert.That(duplicate.InnerException.Message,Does.Contain("segment"));
            bad=SequenceJson.Replace("5e220a3c389264677988ae10c5482184",new string('0',32));
            bad=WithRevision(bad);
            Assert.Throws<TargetInvocationException>(()=>PrepareSequence(bad));
            Assert.That(AssetDatabase.LoadMainAssetAtPath(Destination),Is.Null);
        }
        [Test] public void ChangedDestinationRequiresReconciliationAndStalePreviewCannotApply()
        {
            Apply(Prepare()); var prepared=Prepare();
            var asset=AssetDatabase.LoadMainAssetAtPath(Destination);
            var serialized=new SerializedObject(asset); serialized.FindProperty("actionName").stringValue="local edit"; serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(Flag(Prepare(),"divergent"),Is.True);
            var error=Assert.Throws<TargetInvocationException>(()=>Apply(prepared));
            Assert.That(error.InnerException.Message,Does.Contain("mudou"));
            Assert.That(new SerializedObject(asset).FindProperty("actionName").stringValue,Is.EqualTo("local edit"));
        }
        [Test] public void InvalidDocumentCannotModifyDestination()
        {
            Apply(Prepare()); var asset=AssetDatabase.LoadMainAssetAtPath(Destination); var before=EditorJsonUtility.ToJson(asset);
            var bad=Json.Replace("\"schemaVersion\": 1","\"schemaVersion\": 2");
            Assert.Throws<TargetInvocationException>(()=>Prepare(bad));
            Assert.That(EditorJsonUtility.ToJson(asset),Is.EqualTo(before));
            bad=Json.Replace("2857599376137209812","2857599376137209813");
            Assert.Throws<TargetInvocationException>(()=>Prepare(bad));
            Assert.That(EditorJsonUtility.ToJson(asset),Is.EqualTo(before));
        }

        // Schema v3 (spec 109): prop único, âncora Humanoid e eventos attach/detach.
        private string PropJson => WithRevision(File.ReadAllText(Fixture("action-prop-document.json")));
        private object PreparePropJson(string json) => Importer.GetMethod("Prepare",Flags).Invoke(null,new object[] { json, Fixture("action-prop-catalog.json"), Destination });
        private static object FieldOf(object target,string name) => target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(target);
        private static object PropertyOf(object target,string name) => target.GetType().GetProperty(name).GetValue(target);

        [Test] public void V3PropPreparesPrefabAndGlobalEventTimes()
        {
            var prepared = PreparePropJson(PropJson);
            var prefab = (GameObject)FieldOf(prepared,"propPrefab");
            Assert.That(prefab,Is.Not.Null);
            Assert.That(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(prefab)),Is.EqualTo("a9f6c24c6df9c4116935f548b73be357"), "prefab resolvido pela identidade, não pelo nome");
            var times = (double[])FieldOf(prepared,"eventTimes");
            Assert.That(times[0],Is.EqualTo(0.2).Within(1e-9), "attach no 1º segmento");
            Assert.That(times[1],Is.EqualTo(0.8333333730697632 + 0.5).Within(1e-9), "detach no 2º segmento");
        }

        [Test] public void V3ApplyWritesDirectPrefabAnchorAndEvents()
        {
            Apply(PreparePropJson(PropJson));
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Destination);
            Assert.That(asset,Is.Not.Null);
            Assert.That((bool)PropertyOf(asset,"HasProp"),Is.True);
            Assert.That(PropertyOf(asset,"PropAnchorSemanticId"),Is.EqualTo("RightHand"));
            Assert.That(PropertyOf(asset,"PropPrefab"),Is.Not.Null);
            var events = ((System.Collections.IEnumerable)PropertyOf(asset,"Events")).Cast<object>().ToList();
            Assert.That(events.Count,Is.EqualTo(2));
            Assert.That(PropertyOf(events[0],"Type"),Is.EqualTo("attach"));
            Assert.That((float)PropertyOf(events[0],"GlobalTimeSeconds"),Is.EqualTo(0.2f).Within(1e-5f));
            Assert.That(PropertyOf(events[1],"Type"),Is.EqualTo("detach"));
            Assert.That((float)PropertyOf(events[1],"GlobalTimeSeconds"),Is.EqualTo(1.3333334f).Within(1e-5f));
        }

        [TestCase("\"semanticId\": \"RightHand\"", "\"semanticId\": \"Head\"", "âncora não é mão")]
        [TestCase("\"localTimeSeconds\": 0.2", "\"localTimeSeconds\": 5", "tempo fora da duração")]
        [TestCase("\"schemaVersion\": 3", "\"schemaVersion\": 2", "v2 com campos v3")]
        [TestCase("\"schemaVersion\": 3", "\"schemaVersion\": 7", "versão desconhecida")]
        public void InvalidV3DocumentIsRejectedAndNothingIsWritten(string from, string to, string label)
        {
            var json = File.ReadAllText(Fixture("action-prop-document.json")).Replace(from, to);
            Assert.That(json,Does.Contain(to), label + ": substituição aplicada");
            Assert.Throws<TargetInvocationException>(() => PreparePropJson(WithRevision(json)), label);
            Assert.That(AssetDatabase.LoadMainAssetAtPath(Destination),Is.Null, label);
        }

        [Test] public void AttachAtSegmentEndAndDetachAtNextStartIsRejected()
        {
            var json = File.ReadAllText(Fixture("action-prop-document.json"))
                .Replace("\"localTimeSeconds\": 0.2", "\"localTimeSeconds\": 0.8333333730697632")
                .Replace("\"localTimeSeconds\": 0.5", "\"localTimeSeconds\": 0");
            Assert.Throws<TargetInvocationException>(() => PreparePropJson(WithRevision(json)), "colisão global na fronteira");
            Assert.That(AssetDatabase.LoadMainAssetAtPath(Destination),Is.Null);
        }

        [Test] public void AttachAfterDetachIsRejected()
        {
            var json = File.ReadAllText(Fixture("action-prop-document.json"))
                .Replace("\"segmentId\": \"dc4d748b-2c2e-4db3-a6c8-a15993c52567\"", "\"segmentId\": \"71b0a195-c2f4-4b2b-9a5d-f750696915da\"")
                .Replace("\"localTimeSeconds\": 0.2", "\"localTimeSeconds\": 0.9");
            Assert.Throws<TargetInvocationException>(() => PreparePropJson(WithRevision(json)), "attach depois do detach");
            Assert.That(AssetDatabase.LoadMainAssetAtPath(Destination),Is.Null);
        }
    }
}
