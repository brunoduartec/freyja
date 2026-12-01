using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Freyja.StudioProof.Tests
{
    /// <summary>Sessão de teste do ui-save-apply (spec 123), com arquivos temporários no lugar da cena real.</summary>
    public sealed class StudioProofTestSessionTests
    {
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        private Type session;
        private string root, bridge, scene;

        [SetUp]
        public void SetUp()
        {
            session = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("Freyja.StudioProof.Editor.StudioProofTestSession")).First(t => t != null);
            root = Path.Combine(Path.GetTempPath(), "freyja-test-session-" + Guid.NewGuid().ToString("N"));
            bridge = Path.Combine(root, "bridge");
            scene = Path.Combine(root, "Ilha_Principal.unity");
            Directory.CreateDirectory(bridge);
            File.WriteAllText(scene, "original scene\n");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        private (string status, string hash, string diagnostic) Begin(bool dirty) => Unpack(
            session.GetMethod("Begin", Flags).Invoke(null, new object[] { bridge, scene, dirty, "r1", null }));

        private (string status, string hash, string diagnostic) Restore(bool dirty) => Unpack(
            session.GetMethod("Restore", Flags).Invoke(null, new object[] { bridge, scene, dirty, null }));

        private bool HasOpenSession() => (bool)session.GetMethod("HasOpenSession", Flags).Invoke(null, new object[] { bridge });

        private static (string, string, string) Unpack(object result)
        {
            var type = result.GetType();
            return ((string)type.GetField("status", Flags).GetValue(result), (string)type.GetField("sceneHash", Flags).GetValue(result),
                (string)type.GetField("diagnostic", Flags).GetValue(result));
        }

        [Test]
        public void BeginThenRestoreReturnsOriginalBytes()
        {
            var begin = Begin(false);
            Assert.AreEqual("ok", begin.status, begin.diagnostic);
            File.WriteAllText(scene, "scene with test attachment\n");
            var restore = Restore(false);
            Assert.AreEqual("ok", restore.status, restore.diagnostic);
            Assert.AreEqual("original scene\n", File.ReadAllText(scene));
            Assert.AreEqual(begin.hash, restore.hash);
            Assert.IsFalse(HasOpenSession());
        }

        [Test]
        public void BeginRefusesDirtyScene()
        {
            Assert.AreEqual("refused", Begin(true).status);
            Assert.IsFalse(HasOpenSession());
        }

        [Test]
        public void BeginRefusesWhenSessionAlreadyOpen()
        {
            Assert.AreEqual("ok", Begin(false).status);
            Assert.AreEqual("refused", Begin(false).status);
        }

        [Test]
        public void RestoreRefusesDirtySceneAndKeepsBackup()
        {
            Begin(false);
            File.WriteAllText(scene, "user edit after test\n");
            Assert.AreEqual("refused", Restore(true).status);
            Assert.AreEqual("user edit after test\n", File.ReadAllText(scene));
            Assert.IsTrue(HasOpenSession());
        }

        [Test]
        public void RestoreFailsAndKeepsBackupWhenHashDiverges()
        {
            Begin(false);
            File.WriteAllText(Path.Combine(bridge, "test-session", "scene.unity.bak"), "corrupted copy\n");
            Assert.AreEqual("failed", Restore(false).status);
            Assert.IsTrue(HasOpenSession());
        }

        [Test]
        public void RestoreRemovesOnlyDocumentsCreatedDuringSession()
        {
            var attachments = Path.Combine(root, "Attachments");
            Directory.CreateDirectory(attachments);
            File.WriteAllText(Path.Combine(attachments, "keep.json"), "{}");
            File.WriteAllText(Path.Combine(attachments, "keep.json.meta"), "meta");
            var begin = Unpack(session.GetMethod("Begin", Flags).Invoke(null, new object[] { bridge, scene, false, "r1", attachments }));
            Assert.AreEqual("ok", begin.Item1, begin.Item3);
            File.WriteAllText(Path.Combine(attachments, "test.json"), "{}");
            File.WriteAllText(Path.Combine(attachments, "test.json.meta"), "meta");
            var restore = Unpack(session.GetMethod("Restore", Flags).Invoke(null, new object[] { bridge, scene, false, attachments }));
            Assert.AreEqual("ok", restore.Item1, restore.Item3);
            Assert.IsTrue(File.Exists(Path.Combine(attachments, "keep.json")));
            Assert.IsTrue(File.Exists(Path.Combine(attachments, "keep.json.meta")));
            Assert.IsFalse(File.Exists(Path.Combine(attachments, "test.json")));
            Assert.IsFalse(File.Exists(Path.Combine(attachments, "test.json.meta")));
        }

        [Test]
        public void RestoreWithoutSessionIsRefused()
        {
            Assert.AreEqual("refused", Restore(false).status);
        }
    }
}
