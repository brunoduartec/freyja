using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Freyja.InteractionProfiles.Editor;
using Freyja.SmartObjects;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.InteractionProfiles.Tests
{
    // Spec 132, T008 (FR-007, US2). Prefab temporário em pasta de teste; o BenchProvisional real nunca é alterado.
    public sealed class InteractionProfileImporterTests
    {
        private const string TempFolder = "Assets/__InteractionProfileImporterTests";
        private const string BenchPath = TempFolder + "/BenchFixture.prefab";
        private const string NestedPath = TempFolder + "/NestedFixture.prefab";
        private const string ScaledPath = TempFolder + "/ScaledFixture.prefab";
        // Revisão da ação = token texto publicado (hash de 64 hex), como o catálogo expõe.
        private const string ActionToken = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
        private const string NewSlotJson = "{ \"slotId\": \"sit_new\", \"activityIds\": [\"studio_bench_use\"], " +
            "\"action\": { \"id\": \"studio_bench_use\", \"revision\": \"" + ActionToken + "\" }, " +
            "\"approach\": { \"position\": [1, 0, 2], \"rotation\": [0, 0, 0, 1] }, " +
            "\"use\": { \"position\": [1, 0, 2.5], \"rotation\": [0, 0.70710678, 0, 0.70710678] } }";

        private readonly List<GameObject> created = new List<GameObject>();
        private Scene instanceScene;
        private bool hasInstanceScene;

        [SetUp]
        public void SetUp()
        {
            if (!AssetDatabase.IsValidFolder(TempFolder))
                AssetDatabase.CreateFolder("Assets", "__InteractionProfileImporterTests");
        }

        [TearDown]
        public void TearDown()
        {
            InteractionProfileImporter.StepHookForTests = null;
            if (hasInstanceScene)
            {
                EditorSceneManager.CloseScene(instanceScene, true);
                hasInstanceScene = false;
            }
            foreach (GameObject item in created)
                if (item != null) UnityEngine.Object.DestroyImmediate(item);
            created.Clear();
            AssetDatabase.DeleteAsset(TempFolder);
        }

        [Test]
        public void DryRunReportsCreateForNewSlotKeepsLegacyAndDoesNotWrite()
        {
            CreateBenchPrefab(BenchPath);
            string before = InteractionProfileImporter.DestinationHash(BenchPath);

            InteractionProfilePlan plan = Plan(BenchPath);

            Assert.That(plan.Status, Is.EqualTo("update"), plan.Reason);
            InteractionSlotDiff slot = plan.Slots.Find(s => s.SlotId == "sit_new");
            Assert.That(slot, Is.Not.Null);
            Assert.That(slot.Status, Is.EqualTo("create"));
            Assert.That(slot.Fields.Select(f => f.Field), Is.EquivalentTo(new[] { "activityIds", "approach", "pose", "source" }));
            Assert.That(slot.Fields.All(f => f.Status == "create"), Is.True);
            Assert.That(plan.LegacySlotIds, Is.EqualTo(new[] { "legacy_sit" }));
            Assert.That(plan.DestinationHash, Is.EqualTo(before));
            Assert.That(InteractionProfileImporter.DestinationHash(BenchPath), Is.EqualTo(before));
        }

        [Test]
        public void ApplyCreatesApproachAndPoseWithProfileLocalValuesAndKeepsLegacySlot()
        {
            CreateBenchPrefab(BenchPath);
            InteractionProfilePlan plan = Plan(BenchPath);

            InteractionProfilePlan applied = InteractionProfileImporter.Apply(plan, plan.DestinationHash);

            Assert.That(applied.Status, Is.EqualTo("applied"), applied.Reason);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BenchPath);
            SmartObject so = prefab.GetComponent<SmartObject>();
            Assert.That(so.TryGetSlot("sit_new", out InteractionSlot slot), Is.True);
            Assert.That(slot.ActivityIds, Is.EqualTo(new[] { "studio_bench_use" }));
            Assert.That(slot.Approach, Is.Not.Null);
            Assert.That(slot.Approach.parent, Is.EqualTo(prefab.transform));
            AssertNear(slot.Approach.localPosition, new Vector3(1f, 0f, 2f), 1e-5f);
            AssertNear(slot.Pose.localPosition, new Vector3(1f, 0f, 2.5f), 1e-5f);
            Assert.That(Quaternion.Angle(slot.Pose.localRotation, new Quaternion(0f, 0.70710678f, 0f, 0.70710678f)), Is.LessThan(0.001f));
            Assert.That(slot.SourceProfileId, Is.EqualTo("bench-east"));
            Assert.That(slot.SourceRevision, Is.EqualTo(1));
            Assert.That(slot.SourceHash, Is.Not.Empty);

            Assert.That(so.TryGetSlot("legacy_sit", out InteractionSlot legacy), Is.True);
            Assert.That(legacy.ActivityIds, Is.EqualTo(new[] { "sit" }));
            AssertNear(legacy.Approach.localPosition, new Vector3(-2f, 0f, 0f), 1e-5f);
        }

        [Test]
        public void SecondApplyOfSameRevisionIsNoopAndDoesNotDuplicatePoints()
        {
            CreateBenchPrefab(BenchPath);
            InteractionProfilePlan first = Plan(BenchPath);
            InteractionProfileImporter.Apply(first, first.DestinationHash);
            string afterFirst = InteractionProfileImporter.DestinationHash(BenchPath);

            InteractionProfilePlan second = Plan(BenchPath);
            Assert.That(second.Status, Is.EqualTo("noop"), second.Reason);
            InteractionProfilePlan result = InteractionProfileImporter.Apply(second, second.DestinationHash);

            Assert.That(result.Status, Is.EqualTo("noop"));
            Assert.That(InteractionProfileImporter.DestinationHash(BenchPath), Is.EqualTo(afterFirst));
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BenchPath);
            Assert.That(prefab.transform.Cast<Transform>().Count(t => t.name == "Approach_sit_new"), Is.EqualTo(1));
            Assert.That(prefab.transform.Cast<Transform>().Count(t => t.name == "Pose_sit_new"), Is.EqualTo(1));
        }

        // label é aditivo ao v1: aceito pelo parser, não projetado no prefab, e a repetição continua noop.
        [Test]
        public void ProfileWithSlotLabelIsAcceptedAndRepeatedApplyStaysNoop()
        {
            CreateBenchPrefab(BenchPath);
            string labelled = NewSlotJson.Replace("\"slotId\": \"sit_new\"", "\"slotId\": \"sit_new\", \"label\": \"Sentar no banco leste\"");
            InteractionProfilePlan first = InteractionProfileImporter.Plan(ProfileJson(BenchPath, labelled), BenchPath);
            Assert.That(first.Status, Is.EqualTo("update"), first.Reason);
            Assert.That(first.Errors, Is.Empty);

            InteractionProfileImporter.Apply(first, first.DestinationHash);
            string afterFirst = InteractionProfileImporter.DestinationHash(BenchPath);

            InteractionProfilePlan second = InteractionProfileImporter.Plan(ProfileJson(BenchPath, labelled), BenchPath);
            Assert.That(second.Status, Is.EqualTo("noop"), second.Reason);
            InteractionProfilePlan result = InteractionProfileImporter.Apply(second, second.DestinationHash);

            Assert.That(result.Status, Is.EqualTo("noop"));
            Assert.That(InteractionProfileImporter.DestinationHash(BenchPath), Is.EqualTo(afterFirst));
        }

        [Test]
        public void ManualEditBetweenDryRunAndApplyIsRefusedWithUpdatedDiff()
        {
            CreateBenchPrefab(BenchPath);
            InteractionProfilePlan plan = Plan(BenchPath);
            EditPrefab(BenchPath, root =>
            {
                var manual = new GameObject("ManualEdit");
                manual.transform.SetParent(root.transform, false);
            });
            string edited = InteractionProfileImporter.DestinationHash(BenchPath);

            InteractionProfilePlan result = InteractionProfileImporter.Apply(plan, plan.DestinationHash);

            Assert.That(result.Status, Is.EqualTo("blocked_manual_edit"));
            Assert.That(result.Reason, Is.EqualTo("destination_changed"));
            Assert.That(result.DestinationHash, Is.EqualTo(edited));
            Assert.That(result.Slots.Find(s => s.SlotId == "sit_new").Status, Is.EqualTo("create"));
            Assert.That(InteractionProfileImporter.DestinationHash(BenchPath), Is.EqualTo(edited));
            Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(BenchPath).transform.Find("Approach_sit_new"), Is.Null);
        }

        [TestCase("before_save")]
        [TestCase("after_save")]
        public void InjectedFailureRollsBackToPreviousPrefabWithoutPartialState(string failingStep)
        {
            CreateBenchPrefab(BenchPath);
            InteractionProfilePlan plan = Plan(BenchPath);
            string before = InteractionProfileImporter.DestinationHash(BenchPath);
            InteractionProfileImporter.StepHookForTests = step =>
            {
                if (step == failingStep) throw new InvalidOperationException("falha injetada em " + step);
            };

            InteractionProfilePlan result = InteractionProfileImporter.Apply(plan, plan.DestinationHash);

            Assert.That(result.Status, Is.EqualTo("rolled_back"), result.Reason);
            Assert.That(InteractionProfileImporter.DestinationHash(BenchPath), Is.EqualTo(before));
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BenchPath);
            Assert.That(prefab.GetComponent<SmartObject>().TryGetSlot("sit_new", out _), Is.False);
            Assert.That(prefab.transform.Find("Approach_sit_new"), Is.Null);
            Assert.That(Plan(BenchPath).Status, Is.EqualTo("update"));
        }

        [Test]
        public void RevertLastApplyRestoresPreApplyPrefab()
        {
            CreateBenchPrefab(BenchPath);
            string before = InteractionProfileImporter.DestinationHash(BenchPath);
            InteractionProfilePlan plan = Plan(BenchPath);
            InteractionProfileImporter.Apply(plan, plan.DestinationHash);

            bool reverted = InteractionProfileImporter.RevertLastApply(out string reason);

            Assert.That(reverted, Is.True, reason);
            Assert.That(InteractionProfileImporter.DestinationHash(BenchPath), Is.EqualTo(before));
        }

        [Test]
        public void NestedSmartObjectIsRefusedWithDiagnosticAndNothingIsWritten()
        {
            CreateBenchPrefab(NestedPath, nested: true);
            string before = InteractionProfileImporter.DestinationHash(NestedPath);

            InteractionProfilePlan plan = Plan(NestedPath);

            Assert.That(plan.Status, Is.EqualTo("rejected"));
            Assert.That(plan.Reason, Is.EqualTo("hierarchy_unsupported"));
            Assert.That(plan.Errors.Any(e => e.Code == "hierarchy_unsupported"), Is.True);
            Assert.That(InteractionProfileImporter.DestinationHash(NestedPath), Is.EqualTo(before));
        }

        [Test]
        public void NonUniformRootScaleIsRefusedWithDiagnostic()
        {
            CreateBenchPrefab(ScaledPath, scale: new Vector3(2f, 1f, 2f));

            InteractionProfilePlan plan = Plan(ScaledPath);

            Assert.That(plan.Status, Is.EqualTo("rejected"));
            Assert.That(plan.Reason, Is.EqualTo("scale_unsupported"));
        }

        [Test]
        public void InvalidProfileIsRefusedBeforeTouchingTheDestination()
        {
            CreateBenchPrefab(BenchPath);
            string before = InteractionProfileImporter.DestinationHash(BenchPath);

            InteractionProfilePlan plan = InteractionProfileImporter.Plan(ProfileJson(BenchPath, string.Empty), BenchPath);

            Assert.That(plan.Status, Is.EqualTo("rejected"));
            Assert.That(plan.Reason, Is.EqualTo("profile_invalid"));
            Assert.That(plan.Errors.Any(e => e.Code == "slots_required"), Is.True);
            Assert.That(InteractionProfileImporter.DestinationHash(BenchPath), Is.EqualTo(before));
        }

        [Test]
        public void TwoTranslatedAndRotatedInstancesKeepUsePointsWithinTolerance()
        {
            CreateBenchPrefab(BenchPath);
            InteractionProfilePlan plan = Plan(BenchPath);
            InteractionProfileImporter.Apply(plan, plan.DestinationHash);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BenchPath);

            // Cena ativa do Editor (sem criar nem fechar cenas); as instâncias saem no TearDown via `created`.
            var first = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            created.Add(first);
            first.transform.SetPositionAndRotation(new Vector3(10f, 0f, -4f), Quaternion.identity);
            var second = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            created.Add(second);
            second.transform.SetPositionAndRotation(new Vector3(-3f, 0f, 7f), Quaternion.Euler(0f, 90f, 0f));

            foreach (GameObject instance in new[] { first, second })
            {
                AssertWorldPose(instance, "Approach_sit_new", new Vector3(1f, 0f, 2f), Quaternion.identity);
                AssertWorldPose(instance, "Pose_sit_new", new Vector3(1f, 0f, 2.5f),
                    new Quaternion(0f, 0.70710678f, 0f, 0.70710678f));
            }
        }

        // ---- helpers ----

        private static void AssertWorldPose(GameObject instance, string childName, Vector3 localPosition, Quaternion localRotation)
        {
            Transform child = instance.transform.Find(childName);
            Assert.That(child, Is.Not.Null, childName);
            Vector3 expectedPosition = instance.transform.TransformPoint(localPosition);
            Quaternion expectedRotation = instance.transform.rotation * localRotation;
            Assert.That(Vector3.Distance(child.position, expectedPosition), Is.LessThanOrEqualTo(0.005f), "posição de " + childName);
            Assert.That(Quaternion.Angle(child.rotation, expectedRotation), Is.LessThanOrEqualTo(1f), "rotação de " + childName);
        }

        private static void AssertNear(Vector3 actual, Vector3 expected, float tolerance)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThanOrEqualTo(tolerance), actual + " != " + expected);
        }

        private static InteractionProfilePlan Plan(string path) =>
            InteractionProfileImporter.Plan(ProfileJson(path, NewSlotJson), path);

        private static string ProfileJson(string path, string slots) =>
            "{ \"schemaVersion\": 1, \"id\": \"bench-east\", \"name\": \"Banco leste\", \"revision\": 1, " +
            "\"object\": { \"prefabGuid\": \"" + AssetDatabase.AssetPathToGUID(path) + "\", \"fileId\": \"100100000\", " +
            "\"displayPath\": \"" + path + "\" }, \"slots\": [" + slots + "] }";

        private void CreateBenchPrefab(string path, bool nested = false, Vector3? scale = null)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));
            created.Add(root);
            Transform legacyApproach = Child(root.transform, "Approach_legacy");
            legacyApproach.localPosition = new Vector3(-2f, 0f, 0f);
            Transform legacyPose = Child(root.transform, "Pose_legacy");
            GameObject host = root;
            if (nested) host = Child(root.transform, "Nested").gameObject;

            SmartObject smartObject = host.AddComponent<SmartObject>();
            var so = new SerializedObject(smartObject);
            so.FindProperty("objectId").stringValue = "bench_fixture_a";
            so.FindProperty("regionId").stringValue = "village_square";
            SerializedProperty slots = so.FindProperty("slots");
            slots.arraySize = 1;
            SerializedProperty legacy = slots.GetArrayElementAtIndex(0);
            legacy.FindPropertyRelative("slotId").stringValue = "legacy_sit";
            legacy.FindPropertyRelative("enabled").boolValue = true;
            SerializedProperty activities = legacy.FindPropertyRelative("activityIds");
            activities.arraySize = 1;
            activities.GetArrayElementAtIndex(0).stringValue = "sit";
            legacy.FindPropertyRelative("approach").objectReferenceValue = legacyApproach;
            legacy.FindPropertyRelative("pose").objectReferenceValue = legacyPose;
            so.ApplyModifiedPropertiesWithoutUndo();

            root.transform.localScale = scale ?? Vector3.one;
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            Assert.That(saved, Is.True, "fixture " + path);
        }

        private static void EditPrefab(string path, Action<GameObject> edit)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                edit(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child.transform;
        }
    }
}
