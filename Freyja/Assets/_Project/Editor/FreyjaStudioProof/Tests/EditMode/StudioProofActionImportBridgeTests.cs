using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Tests
{
    // Processamento do pedido de importação pela ponte (spec 116): sem diálogos, com recusas que não alteram nada.
    public sealed class StudioProofActionImportBridgeTests
    {
        private const string Destination = "Assets/_Project/Studio/Actions/__BridgeImportTest.asset";
        private static readonly BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        private string bridge;

        private static Type Monitor => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Freyja.StudioProof.Editor.StudioProofApplicationMonitor")).First(t => t != null);
        private static string Fixture(string name) => Path.Combine(Application.dataPath, "_Project/Editor/FreyjaStudioProof/Tests/EditMode/Fixtures", name);
        private static string DocumentJson => File.ReadAllText(Fixture("action-document.json"));
        [Serializable] private sealed class RequestFile { public string requestId; public string actionId; public string revision; public string destinationPath; public string documentJson; public string createdAtUtc; public string status; }
        [Serializable] private sealed class ResponseFile { public string requestId; public string actionId; public string revision; public string status; public string diagnostic; public string destinationPath; public string observedAtUtc; }
        private static string Revision => JsonUtility.FromJson<DocumentHeader>(DocumentJson).revision;
        private static string ActionId => JsonUtility.FromJson<DocumentHeader>(DocumentJson).id;
        [Serializable] private sealed class DocumentHeader { public string id; public string revision; }

        [SetUp] public void SetUp()
        {
            bridge = Path.Combine(Path.GetTempPath(), "freyja-action-bridge-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(bridge);
        }

        [TearDown] public void TearDown()
        {
            AssetDatabase.DeleteAsset(Destination);
            if (Directory.Exists(bridge)) Directory.Delete(bridge, true);
        }

        private void WriteRequest(string requestId = null, string revision = null, string destination = Destination, string documentJson = null, string createdAt = null)
        {
            var request = new RequestFile
            {
                requestId = requestId ?? Guid.NewGuid().ToString(), actionId = ActionId, revision = revision ?? Revision,
                destinationPath = destination, documentJson = documentJson ?? DocumentJson,
                createdAtUtc = createdAt ?? DateTime.UtcNow.ToString("o"), status = "pending",
            };
            File.WriteAllText(Path.Combine(bridge, "action-import-request.json"), JsonUtility.ToJson(request));
        }

        private static void Handle(string bridgeRoot) =>
            Monitor.GetMethod("HandleActionImportRequest", Flags).Invoke(null, new object[] { bridgeRoot, Fixture("action-catalog.json") });

        private ResponseFile Response() => JsonUtility.FromJson<ResponseFile>(File.ReadAllText(Path.Combine(bridge, "action-import-response.json")));

        [Test] public void MissingRequestDoesNothing()
        {
            Handle(bridge);
            Assert.That(File.Exists(Path.Combine(bridge, "action-import-response.json")), Is.False);
        }

        [Test] public void InvalidRequestIsRefusedAndRemoved()
        {
            WriteRequest(requestId: "nao-e-guid");
            Handle(bridge);
            Assert.That(Response().status, Is.EqualTo("refused"));
            Assert.That(File.Exists(Path.Combine(bridge, "action-import-request.json")), Is.False);
            Assert.That(AssetDatabase.LoadMainAssetAtPath(Destination), Is.Null);
        }

        [Test] public void StaleRevisionIsRefusedWithoutCreatingAsset()
        {
            WriteRequest(revision: new string('0', 64));
            Handle(bridge);
            Assert.That(Response().status, Is.EqualTo("refused"));
            Assert.That(Response().diagnostic, Does.Contain("revisão"));
            Assert.That(AssetDatabase.LoadMainAssetAtPath(Destination), Is.Null);
        }

        [Test] public void DestinationOutsideProjectIsRefused()
        {
            WriteRequest(destination: "Assets/Outro/__BridgeImportTest.asset");
            Handle(bridge);
            Assert.That(Response().status, Is.EqualTo("refused"));
            Assert.That(AssetDatabase.LoadMainAssetAtPath("Assets/Outro/__BridgeImportTest.asset"), Is.Null);
        }

        [Test] public void ExpiredRequestIsRefused()
        {
            WriteRequest(createdAt: DateTime.UtcNow.AddMinutes(-10).ToString("o"));
            Handle(bridge);
            Assert.That(Response().status, Is.EqualTo("refused"));
            Assert.That(Response().diagnostic, Does.Contain("expirou"));
        }

        [Test] public void ValidRequestImportsOnceAndRepeatIsAlreadyApplied()
        {
            WriteRequest();
            Handle(bridge);
            Assert.That(Response().status, Is.EqualTo("applied"));
            Assert.That(Response().revision, Is.EqualTo(Revision));
            Assert.That(AssetDatabase.LoadMainAssetAtPath(Destination), Is.Not.Null);
            Assert.That(File.Exists(Path.Combine(bridge, "action-import-request.json")), Is.False);

            WriteRequest();
            Handle(bridge);
            Assert.That(Response().status, Is.EqualTo("already-applied"));
        }
    }
}
