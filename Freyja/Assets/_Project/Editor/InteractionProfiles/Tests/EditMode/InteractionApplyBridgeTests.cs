// Spec 132, T009: testes da ponte de aplicação (Studio → Unity).
using System;
using System.IO;
using System.Linq;
using Freyja.InteractionProfiles.Editor;
using Freyja.SmartObjects;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Freyja.InteractionProfiles.Tests
{
    // Spec 132, T009 (FR-003/FR-007). Consumidor do pedido de aplicação: prévia, aplicação com hash, recusas e registros.
    // Prefab e pasta de previews temporários; o BenchProvisional real nunca é alterado.
    public sealed class InteractionApplyBridgeTests
    {
        private const string TempFolder = "Assets/__InteractionApplyBridgeTests";
        private const string BenchPath = TempFolder + "/BenchApply.prefab";
        private const string UnusedHash = "0000000000000000000000000000000000000000000000000000000000000000";
        // Revisão da ação = token texto publicado (hash de 64 hex), como o catálogo expõe.
        private const string ActionToken = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

        private string previews;
        private string bridge;

        [SetUp]
        public void SetUp()
        {
            if (!AssetDatabase.IsValidFolder(TempFolder))
                AssetDatabase.CreateFolder("Assets", "__InteractionApplyBridgeTests");
            string root = Path.Combine(Path.GetTempPath(), "freyja-apply-bridge-" + Guid.NewGuid().ToString("N"));
            previews = Path.Combine(root, "previews");
            bridge = Path.Combine(root, "bridge");
            Directory.CreateDirectory(previews);
            Directory.CreateDirectory(bridge);
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(TempFolder);
            string root = Path.GetDirectoryName(previews);
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        [Test]
        public void DryRunReturnsDiffAndLeavesPrefabAndRegistryUntouched()
        {
            CreateBenchPrefab(BenchPath);
            string before = InteractionProfileImporter.DestinationHash(BenchPath);

            JObject response = HandleRequest(Request(dryRun: true), isPlaying: () => false);

            Assert.That((string)response["status"], Is.EqualTo("update"), (string)response["reason"]);
            Assert.That((string)response["destinationHash"], Is.EqualTo(before));
            Assert.That(((JArray)response["slots"]).Count, Is.EqualTo(1));
            Assert.That(InteractionProfileImporter.DestinationHash(BenchPath), Is.EqualTo(before));
            Assert.That(File.Exists(Path.Combine(previews, InteractionApplyBridge.ApplicationsFileName)), Is.False);
            Assert.That(File.Exists(Path.Combine(previews, InteractionApplyBridge.CatalogFileName)), Is.True, "catálogo atualizado");
        }

        [Test]
        public void ApplyWithDryRunHashWritesProjectionRegistryAndIsNoopWhenRepeated()
        {
            CreateBenchPrefab(BenchPath);
            string hash = (string)HandleRequest(Request(dryRun: true), () => false)["destinationHash"];

            JObject applied = HandleRequest(Request(dryRun: false, hash: hash), () => false);

            Assert.That((string)applied["status"], Is.EqualTo("applied"), (string)applied["reason"]);
            Assert.That(InteractionProfileImporter.DestinationHash(BenchPath), Is.Not.EqualTo(hash));
            JArray registry = ReadRegistry();
            Assert.That(registry.Count, Is.EqualTo(1));
            Assert.That((string)registry[0]["profileId"], Is.EqualTo("bench-east"));
            Assert.That((int)registry[0]["revision"], Is.EqualTo(1));
            Assert.That((string)registry[0]["prefab"], Is.EqualTo(BenchPath));
            Assert.That(registry[0]["appliedUtc"], Is.Not.Null);

            string applying = InteractionProfileImporter.DestinationHash(BenchPath);
            JObject again = HandleRequest(Request(dryRun: false, hash: applying), () => false);
            Assert.That((string)again["status"], Is.EqualTo("noop"));
            Assert.That(ReadRegistry().Count, Is.EqualTo(1), "reaplicação não duplica a dependência");
        }

        [Test]
        public void StaleDestinationHashIsRefusedWithoutWritingOrRegistering()
        {
            CreateBenchPrefab(BenchPath);
            string before = InteractionProfileImporter.DestinationHash(BenchPath);

            JObject response = HandleRequest(Request(dryRun: false, hash: UnusedHash), () => false);

            Assert.That((string)response["status"], Is.EqualTo("blocked_manual_edit"));
            Assert.That((string)response["reason"], Is.EqualTo("destination_changed"));
            Assert.That(InteractionProfileImporter.DestinationHash(BenchPath), Is.EqualTo(before));
            Assert.That(File.Exists(Path.Combine(previews, InteractionApplyBridge.ApplicationsFileName)), Is.False);
        }

        [Test]
        public void PlayModeRefusesBeforeAnyPrefabChange()
        {
            CreateBenchPrefab(BenchPath);
            string before = InteractionProfileImporter.DestinationHash(BenchPath);

            JObject response = HandleRequest(Request(dryRun: false, hash: before), () => true);

            Assert.That((string)response["status"], Is.EqualTo("refused"));
            Assert.That((string)response["reason"], Is.EqualTo("play_mode"));
            Assert.That(InteractionProfileImporter.DestinationHash(BenchPath), Is.EqualTo(before));
            Assert.That(File.Exists(Path.Combine(previews, InteractionApplyBridge.ApplicationsFileName)), Is.False);
        }

        [Test]
        public void InvalidRequestIsRefusedWithFieldErrors()
        {
            CreateBenchPrefab(BenchPath);
            JObject request = Request(dryRun: true);
            request["destinationPath"] = "../fora/Bench.prefab";
            request["revision"] = 0;

            JObject response = HandleJson(request.ToString(Formatting.None), () => false);

            Assert.That((string)response["status"], Is.EqualTo("refused"));
            Assert.That((string)response["reason"], Is.EqualTo("request_invalid"));
            var codes = ((JArray)response["errors"]).ToDictionary(e => (string)e["path"], e => (string)e["code"]);
            Assert.That(codes["destinationPath"], Is.EqualTo("invalid_destination"));
            Assert.That(codes["revision"], Is.EqualTo("invalid_revision"));
        }

        [Test]
        public void ApplyWithoutHashIsRefused()
        {
            CreateBenchPrefab(BenchPath);
            JObject request = Request(dryRun: false);

            JObject response = HandleJson(request.ToString(Formatting.None), () => false);

            Assert.That((string)response["status"], Is.EqualTo("refused"));
            Assert.That(((JArray)response["errors"]).Any(e => (string)e["code"] == "hash_required"), Is.True);
        }

        [Test]
        public void UnreadableRequestIsRefusedWithoutThrowing()
        {
            JObject response = InteractionApplyBridge.Handle("{ isto não é json", previews, () => false, Catalog);

            Assert.That((string)response["status"], Is.EqualTo("refused"));
            Assert.That((string)response["reason"], Is.EqualTo("request_unreadable"));
        }

        [Test]
        public void RecordApplicationReplacesTheEntryForSameProfileAndPrefabOnly()
        {
            var now = DateTime.UtcNow;
            InteractionApplyBridge.RecordApplication(previews, "bench-east", 1, BenchPath, now);
            InteractionApplyBridge.RecordApplication(previews, "bench-west", 1, BenchPath, now);
            InteractionApplyBridge.RecordApplication(previews, "bench-east", 2, BenchPath, now);

            JArray registry = ReadRegistry();
            Assert.That(registry.Count, Is.EqualTo(2));
            Assert.That(registry.Single(e => (string)e["profileId"] == "bench-east")["revision"].Value<int>(), Is.EqualTo(2));
            Assert.That(registry.Any(e => (string)e["profileId"] == "bench-west"), Is.True);
        }

        [Test]
        public void ProcessConsumesRequestOnlyAfterWritingTheResponse()
        {
            CreateBenchPrefab(BenchPath);
            JObject request = Request(dryRun: true);
            string requestPath = Path.Combine(bridge, InteractionApplyBridge.RequestFileName);
            string responsePath = Path.Combine(bridge, InteractionApplyBridge.ResponseFileName);
            File.WriteAllText(requestPath, request.ToString(Formatting.None));

            InteractionApplyBridge.Process(bridge, previews, () => false, Catalog);

            Assert.That(File.Exists(requestPath), Is.False, "pedido consumido");
            JObject response = JObject.Parse(File.ReadAllText(responsePath));
            Assert.That((string)response["requestId"], Is.EqualTo((string)request["requestId"]));
            Assert.That((string)response["status"], Is.EqualTo("update"));
        }

        [Test]
        public void ProcessWithoutRequestDoesNothing()
        {
            InteractionApplyBridge.Process(bridge, previews, () => false, Catalog);

            Assert.That(Directory.GetFiles(bridge).Length, Is.EqualTo(0));
            Assert.That(Directory.GetFiles(previews).Length, Is.EqualTo(0));
        }

        private JObject Request(bool dryRun, string hash = null)
        {
            var request = new JObject
            {
                ["requestId"] = Guid.NewGuid().ToString(),
                ["profileId"] = "bench-east",
                ["revision"] = 1,
                ["dryRun"] = dryRun,
                ["destinationPath"] = BenchPath,
                ["profile"] = JObject.Parse(ProfileJson(BenchPath)),
            };
            if (!dryRun) request["expectedDestinationHash"] = hash;
            return request;
        }

        private JObject HandleRequest(JObject request, Func<bool> isPlaying) =>
            HandleJson(request.ToString(Formatting.None), isPlaying);

        private JObject HandleJson(string json, Func<bool> isPlaying) =>
            InteractionApplyBridge.Handle(json, previews, isPlaying, Catalog);

        private static JObject Catalog() => new JObject
        {
            ["schemaVersion"] = 1,
            ["prefabGuids"] = new JArray(AssetDatabase.AssetPathToGUID(BenchPath)),
            ["actions"] = new JObject(),
            ["activityCapabilities"] = new JObject(),
        };

        private JArray ReadRegistry() =>
            JArray.Parse(File.ReadAllText(Path.Combine(previews, InteractionApplyBridge.ApplicationsFileName)));

        private static string ProfileJson(string path) =>
            "{ \"schemaVersion\": 1, \"id\": \"bench-east\", \"name\": \"Banco leste\", \"revision\": 1, " +
            "\"object\": { \"prefabGuid\": \"" + AssetDatabase.AssetPathToGUID(path) + "\", \"fileId\": \"100100000\", " +
            "\"displayPath\": \"" + path + "\" }, \"slots\": [ { \"slotId\": \"sit_new\", \"activityIds\": [\"studio_bench_use\"], " +
            "\"action\": { \"id\": \"studio_bench_use\", \"revision\": \"" + ActionToken + "\" }, " +
            "\"approach\": { \"position\": [1, 0, 2], \"rotation\": [0, 0, 0, 1] }, " +
            "\"use\": { \"position\": [1, 0, 2.5], \"rotation\": [0, 0, 0, 1] } } ] }";

        // Prefab mínimo com um SmartObject no root e sem slots: a aplicação cria o slot do perfil.
        private static void CreateBenchPrefab(string path)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            try
            {
                root.AddComponent<SmartObject>();
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                Assert.That(saved, Is.True, "fixture " + path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
