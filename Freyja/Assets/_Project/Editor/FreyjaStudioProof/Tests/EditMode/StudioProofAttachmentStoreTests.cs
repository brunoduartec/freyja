using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Tests
{
    public sealed class StudioProofAttachmentStoreTests
    {
        private string id, assetPath, path;
        private Type store;
        private const BindingFlags Flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        [SetUp] public void SetUp()
        {
            id = Guid.NewGuid().ToString("D");
            assetPath = "Assets/_Project/Studio/Attachments/" + id + ".json";
            path = Path.Combine(Application.dataPath, "_Project/Studio/Attachments/" + id + ".json");
            store = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Freyja.StudioProof.Editor.StudioProofAttachmentStore")).First(t => t != null);
        }
        [TearDown] public void TearDown()
        {
            if (!AssetDatabase.DeleteAsset(assetPath)) { if (File.Exists(path)) File.Delete(path); if (File.Exists(path + ".meta")) File.Delete(path + ".meta"); }
        }
        [Test] public void ImportsAndPreservesMetaAcrossRevisionsAndRejectsIdentityMismatch()
        {
            File.WriteAllText(path, "{\"id\":\"" + id + "\",\"sampleId\":\"fish\",\"revision\":\"first\"}");
            var read = store.GetMethod("ReadAndImport", Flags);
            read.Invoke(null, new object[] { id });
            var guid = AssetDatabase.AssetPathToGUID(assetPath);
            Assert.That(guid, Is.Not.Empty);
            Assert.That(File.Exists(path + ".meta"), Is.True);
            File.WriteAllText(path, "{\"id\":\"" + id + "\",\"sampleId\":\"fish\",\"revision\":\"second\"}");
            read.Invoke(null, new object[] { id });
            Assert.That(AssetDatabase.AssetPathToGUID(assetPath), Is.EqualTo(guid));
            File.WriteAllText(path, "{\"id\":\"other\",\"sampleId\":\"fish\",\"revision\":\"second\"}");
            Assert.That(Assert.Throws<TargetInvocationException>(() => read.Invoke(null, new object[] { id })).InnerException, Is.TypeOf<InvalidOperationException>());
            Assert.That(Assert.Throws<TargetInvocationException>(() => read.Invoke(null, new object[] { "../bad" })).InnerException, Is.TypeOf<InvalidOperationException>());
        }
    }
}
