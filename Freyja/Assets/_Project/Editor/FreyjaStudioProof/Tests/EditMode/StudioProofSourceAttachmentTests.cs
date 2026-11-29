using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.StudioProof.Tests
{
    public sealed class StudioProofSourceAttachmentTests
    {
        private string root;
        private Type helper, documentType;
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        private const string ClipGuid = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", PropGuid = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        private const string Generation = "cccccccccccccccccccccccccccccccc";
        [SetUp] public void SetUp()
        {
            root = Path.Combine(Application.temporaryCachePath, "source-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "generations/sources/g"));
            File.WriteAllText(Path.Combine(root, "generations/sources/g/clip.glb"), "clip");
            File.WriteAllText(Path.Combine(root, "generations/sources/g/prop.glb"), "prop");
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            helper = assemblies.Select(a => a.GetType("Freyja.StudioProof.Editor.StudioProofSourceAttachmentManifest")).First(t => t != null);
            documentType = assemblies.Select(a => a.GetType("Freyja.StudioProof.Editor.StudioProofAttachmentApplier+AttachmentDocument")).First(t => t != null);
            WriteCatalog();
        }
        [TearDown] public void TearDown() { Directory.Delete(root, true); }
        [Test] public void VerifiesGenerationIdentityAndBothPreviewHashes()
        {
            var json = "{\"generationId\":\"" + Generation + "\",\"clip\":{\"guid\":\"" + ClipGuid + "\",\"localFileId\":\"1\",\"id\":\"" + ClipGuid + ":1\"},\"prop\":{\"guid\":\"" + PropGuid + "\",\"localFileId\":\"2\",\"id\":\"" + PropGuid + ":2\"}}";
            var doc = JsonUtility.FromJson(json, documentType);
            var load = helper.GetMethod("Load", Flags);
            var args = new object[] { root, doc, null };
            Assert.That(load.Invoke(null, args), Is.Not.Null);
            Assert.That((string)args[2], Does.Contain(Generation));
            File.WriteAllText(Path.Combine(root, "generations/sources/g/prop.glb"), "tampered");
            var error = Assert.Throws<TargetInvocationException>(() => load.Invoke(null, new object[] { root, doc, null }));
            Assert.That(error.InnerException.Message, Does.Contain("hash"));
            WriteCatalog("dddddddddddddddddddddddddddddddd");
            error = Assert.Throws<TargetInvocationException>(() => load.Invoke(null, new object[] { root, doc, null }));
            Assert.That(error.InnerException.Message, Does.Contain("geração"));
        }
        [Test] public void ChangedCatalogAfterPreviewIsRejected()
        {
            var importer = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Freyja.StudioProof.Editor.StudioProofAttachmentImporter")).First(t => t != null);
            var preparedType = importer.GetNestedType("PreparedImport", BindingFlags.NonPublic);
            var before = Activator.CreateInstance(preparedType, true);
            var after = Activator.CreateInstance(preparedType, true);
            var field = preparedType.GetField("manifestJson");
            field.SetValue(before, "before");
            field.SetValue(after, "after");
            var error = Assert.Throws<TargetInvocationException>(() => importer.GetMethod("EnsureUnchanged", Flags).Invoke(null, new[] { before, after }));
            Assert.That(error.InnerException.Message, Does.Contain("mudou após a prévia"));
        }
        private void WriteCatalog(string generation = Generation)
        {
            var clipHash = Hash("clip"); var propHash = Hash("prop");
            var catalog = "{\"schemaVersion\":1,\"generationId\":\"" + generation + "\",\"items\":[" +
                "{\"type\":\"animation\",\"id\":\"" + ClipGuid + ":1\",\"guid\":\"" + ClipGuid + "\",\"localFileId\":\"1\",\"sourceAsset\":{\"guid\":\"" + ClipGuid + "\",\"localFileId\":\"1\"},\"status\":\"ready\",\"previewPath\":\"generations/sources/g/clip.glb\",\"hash\":\"" + clipHash + "\",\"character\":{\"guid\":\"" + ClipGuid + "\",\"localFileId\":\"1\"},\"rigSignature\":\"" + new string('a', 64) + "\",\"bones\":[{\"semanticId\":\"RightHand\",\"nodePath\":\"hand\"}]}," +
                "{\"type\":\"prop\",\"id\":\"" + PropGuid + ":2\",\"guid\":\"" + PropGuid + "\",\"localFileId\":\"2\",\"sourceAsset\":{\"guid\":\"" + PropGuid + "\",\"localFileId\":\"2\"},\"status\":\"ready\",\"previewPath\":\"generations/sources/g/prop.glb\",\"hash\":\"" + propHash + "\"}]}";
            File.WriteAllText(Path.Combine(root, "source-catalog.json"), catalog);
        }
        private static string Hash(string value)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant();
        }
    }
}
