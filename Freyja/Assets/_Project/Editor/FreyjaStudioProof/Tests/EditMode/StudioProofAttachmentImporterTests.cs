using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.StudioProof.Tests
{
    public sealed class StudioProofAttachmentImporterTests
    {
        private const string ApplierName = "Freyja.StudioProof.Editor.StudioProofAttachmentApplier";
        private const string ImporterName = "Freyja.StudioProof.Editor.StudioProofAttachmentImporter";
        private const string AttachmentStateName = "Freyja.StudioProof.Editor.StudioProofAttachmentState";
        private const string ControllerName = "Freyja.NpcScheduling.Unity.NpcActivityController";
        private const string PortsName = "Freyja.NpcScheduling.Unity.NpcUnityActivityPorts";
        private const string BucketGuid = "826ebb9a2405a464499eea74d99b54b9";

        private static Type Applier => FindType(ApplierName);
        private static Type Importer => FindType(ImporterName);

        [Test]
        public void HandMissingFromManifestIsRejected()
        {
            var manifest = ReadFixture("attachment-manifest.json", Applier.GetNestedType("PreviewManifest", NestedFlags));
            var document = ReadFixture("attachment-document.json", Applier.GetNestedType("AttachmentDocument", NestedFlags));
            var manifestHands = (Array)GetField(manifest, "bones");
            var rightHand = manifestHands.Cast<object>().Single(item => (string)GetField(item, "semanticId") == "RightHand");
            var leftHand = manifestHands.Cast<object>().Single(item => (string)GetField(item, "semanticId") == "LeftHand");
            var leftPath = (string)GetField(leftHand, "nodePath");
            SetField(document, "bone", CreateBone("LeftHand", leftPath));
            SetField(manifest, "bones", Array.CreateInstance(rightHand.GetType(), 1));
            ((Array)GetField(manifest, "bones")).SetValue(rightHand, 0);

            var error = Assert.Throws<TargetInvocationException>(() => Invoke(Applier, "ValidateDocumentAndResolve", manifest, document));
            Assert.That(error.InnerException.Message, Does.Contain("Saved hand semantic ID and node path"));
        }

        [Test]
        public void SingleClipManifestAcceptsExplicitlyCompatibleGeneration()
        {
            var manifest = ReadFixture("attachment-manifest.json", Applier.GetNestedType("PreviewManifest", NestedFlags));
            SetField(manifest, "generationId", "new-generation");
            SetField(manifest, "compatibleGenerations", new[] { "old-generation" });
            var clips = (Array)GetField(manifest, "clips");
            var singleClip = Array.CreateInstance(clips.GetType().GetElementType(), 1);
            singleClip.SetValue(clips.GetValue(1), 0);
            SetField(manifest, "clips", singleClip);
            var document = ReadFixture("attachment-document.json", Applier.GetNestedType("AttachmentDocument", NestedFlags));
            SetField(document, "generationId", "old-generation");
            var selectedClip = clips.GetValue(1);
            var selectedIdentity = GetField(selectedClip, "sourceAsset");
            SetField(selectedIdentity, "id", GetField(selectedClip, "id"));
            SetField(document, "clip", selectedIdentity);

            var references = Invoke(Applier, "ValidateDocumentAndResolve", manifest, document);
            Assert.That(((Array)GetField(references, "clips")).Length, Is.EqualTo(1));
        }

        [Test]
        public void InvalidTransformIsRejected()
        {
            var error = Assert.Throws<TargetInvocationException>(() => Invoke(Applier, "ValidateTransform",
                new[] { float.NaN, 0f, 0f }, new[] { 0f, 0f, 0f, 1f }, new[] { 1f, 1f, 1f }, "edited"));
            Assert.That(error.InnerException.Message, Does.Contain("finite XYZ/XYZW/XYZ arrays"));
        }

        [Test]
        public void IncompatibleAvatarRigIsRejected()
        {
            var manifest = ReadFixture("attachment-manifest.json", Applier.GetNestedType("PreviewManifest", NestedFlags));
            var document = ReadFixture("attachment-document.json", Applier.GetNestedType("AttachmentDocument", NestedFlags));
            SetField(GetField(manifest, "character"), "rigSignature", "intentionally-incompatible-rig");

            var error = Assert.Throws<TargetInvocationException>(() => Invoke(Applier, "ValidateDocumentAndResolve", manifest, document));
            Assert.That(error.InnerException.Message, Does.Contain("rig signature differs"));
        }

        [Test]
        public void AppliedRevisionIsIdempotentOnlyWhenStateStillMatches()
        {
            var prepared = Activator.CreateInstance(Importer.GetNestedType("PreparedImport", NestedFlags), true);
            SetField(prepared, "previousRevision", "revision-a");
            SetField(prepared, "document", ReadFixture("attachment-document.json",
                Applier.GetNestedType("AttachmentDocument", NestedFlags)));
            SetField(GetField(prepared, "document"), "revision", "revision-a");
            SetField(prepared, "currentStateHash", "state-a");
            SetField(prepared, "previousStateHash", "state-a");
            SetField(prepared, "nextStateHash", "state-a");

            Assert.That((bool)Invoke(Importer, "IsAlreadyApplied", prepared), Is.True);
            SetField(prepared, "currentStateHash", "locally-edited-state");
            Assert.That((bool)Invoke(Importer, "IsAlreadyApplied", prepared), Is.False);
        }

        [Test]
        public void ApplicationHashTracksManualChangesAndUndoRedo()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject actor = null;
            Component ports = null;
            try
            {
                actor = new GameObject("StudioProofApplicationHashTest");
                SceneManager.MoveGameObjectToScene(actor, scene);
                ports = actor.AddComponent(FindType(PortsName));
                string original = (string)Invoke(FindType(AttachmentStateName), "ReadStateHash", ports);

                Undo.RecordObject(ports, "Change bucket attachment");
                var serialized = new SerializedObject(ports);
                serialized.Update();
                serialized.FindProperty("collectWaterBucketLocalPosition").vector3Value = new Vector3(0.1f, 0.2f, 0.3f);
                serialized.ApplyModifiedProperties();
                string edited = (string)Invoke(FindType(AttachmentStateName), "ReadStateHash", ports);
                Assert.That(edited, Is.Not.EqualTo(original));

                Undo.PerformUndo();
                string undone = (string)Invoke(FindType(AttachmentStateName), "ReadStateHash", ports);
                Assert.That(undone, Is.EqualTo(original));

                Undo.PerformRedo();
                string redone = (string)Invoke(FindType(AttachmentStateName), "ReadStateHash", ports);
                Assert.That(redone, Is.EqualTo(edited));
            }
            finally
            {
                if (ports) Undo.ClearUndo(ports);
                if (scene.IsValid() && scene.isLoaded) EditorSceneManager.ClosePreviewScene(scene);
                if (actor) UnityEngine.Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void FishAttachmentStateIsIndependentFromWaterBucket()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject actor = null;
            Component ports = null;
            try
            {
                actor = new GameObject("StudioProofFishStateTest");
                SceneManager.MoveGameObjectToScene(actor, scene);
                ports = actor.AddComponent(FindType(PortsName));
                var serialized = new SerializedObject(ports);
                serialized.Update();
                serialized.FindProperty("fishActivityPropOverrideEnabled").boolValue = true;
                serialized.FindProperty("fishRodHand").intValue = (int)HumanBodyBones.LeftHand;
                serialized.FindProperty("fishRodLocalPosition").vector3Value = new Vector3(0.1f, 0.2f, 0.3f);
                serialized.FindProperty("fishRodAppliedRevision").stringValue = "fish-revision-a";
                serialized.FindProperty("fishRodAppliedStateHash").stringValue = "fish-hash-a";
                serialized.ApplyModifiedPropertiesWithoutUndo();

                var water = Invoke(FindType(AttachmentStateName), "Read", ports, "collect_water");
                var fish = Invoke(FindType(AttachmentStateName), "Read", ports, "fish");
                Assert.That(GetField(water, "sampleId"), Is.EqualTo("collect_water"));
                Assert.That(GetField(water, "hand"), Is.EqualTo(HumanBodyBones.RightHand));
                Assert.That(GetField(water, "appliedRevision"), Is.Empty);
                Assert.That(GetField(fish, "sampleId"), Is.EqualTo("fish"));
                Assert.That(GetField(fish, "hand"), Is.EqualTo(HumanBodyBones.LeftHand));
                Assert.That(GetField(fish, "appliedRevision"), Is.EqualTo("fish-revision-a"));
            }
            finally
            {
                if (scene.IsValid() && scene.isLoaded) EditorSceneManager.ClosePreviewScene(scene);
                if (actor) UnityEngine.Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void FishSampleMappingUsesIndependentActivityFields()
        {
            var stateType = FindType(AttachmentStateName);
            var water = Invoke(stateType, "GetAttachmentFields", "collect_water");
            var fish = Invoke(stateType, "GetAttachmentFields", "fish");
            Assert.That(GetField(water, "activityId"), Is.EqualTo("collect_water"));
            Assert.That(GetField(fish, "activityId"), Is.EqualTo("fish"));
            Assert.That(GetField(water, "documentId"), Is.EqualTo("ivo-water-bucket-proof"));
            Assert.That(GetField(fish, "documentId"), Is.EqualTo("ivo-fishing-rod"));
            Assert.That(GetField(water, "prefab"), Is.EqualTo("collectWaterBucketPrefab"));
            Assert.That(GetField(fish, "prefab"), Is.EqualTo("fishRodPrefab"));
            Assert.That(GetField(fish, "overrideEnabled"), Is.EqualTo("fishActivityPropOverrideEnabled"));
        }

        [TestCase("{\"id\":\"4f7fa6c8-ab3a-4047-bf48-650b77542f77\"}", "sampleId")]
        [TestCase("{\"sampleId\":\"fish\",\"id\":\"ivo-fishing-rod\"}", "UUID")]
        [TestCase("{\"sampleId\":\"../fish\",\"id\":\"4f7fa6c8-ab3a-4047-bf48-650b77542f77\"}", "Amostra de encaixe desconhecida")]
        public void ExportedSnapshotRejectsInvalidSampleOrDocumentId(string json, string diagnostic)
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, json);
                var error = Assert.Throws<TargetInvocationException>(() => Invoke(Importer, "PrepareSnapshot", null, path));
                Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
                Assert.That(error.InnerException.Message, Does.Contain(diagnostic));
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Test]
        public void FishOverrideFallsBackOnlyWhenItIsDisabled()
        {
            var water = new GameObject("WaterPrefab");
            var fish = new GameObject("FishPrefab");
            var generic = new GameObject("GenericPrefab");
            try
            {
                Assert.That(SelectActivityProp("fish", true, water, fish, generic, out GameObject selected, out string reason), Is.True);
                Assert.That(selected, Is.SameAs(fish));
                Assert.That(reason, Is.Null);

                Assert.That(SelectActivityProp("fish", false, water, fish, generic, out selected, out reason), Is.True);
                Assert.That(selected, Is.SameAs(generic));

                Assert.That(SelectActivityProp("fish", true, water, null, generic, out selected, out reason), Is.False);
                Assert.That(selected, Is.Null);
                Assert.That(reason, Is.EqualTo("fish_rod_prefab_missing"));

                Assert.That(SelectActivityProp("collect_water", true, water, fish, generic, out selected, out reason), Is.True);
                Assert.That(selected, Is.SameAs(water));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(water);
                UnityEngine.Object.DestroyImmediate(fish);
                UnityEngine.Object.DestroyImmediate(generic);
            }
        }

        [Test]
        public void DisabledFishOverrideCannotBeReportedAsAlreadyApplied()
        {
            var prepared = Activator.CreateInstance(Importer.GetNestedType("PreparedImport", NestedFlags), true);
            var document = ReadFixture("attachment-document.json", Applier.GetNestedType("AttachmentDocument", NestedFlags));
            SetField(document, "revision", "fish-revision-a");
            SetField(prepared, "sampleId", "fish");
            SetField(prepared, "document", document);
            SetField(prepared, "previousRevision", "fish-revision-a");
            SetField(prepared, "currentStateHash", "fish-state-a");
            SetField(prepared, "previousStateHash", "fish-state-a");
            SetField(prepared, "nextStateHash", "fish-state-a");
            SetField(prepared, "currentOverrideEnabled", false);
            Assert.That((bool)Invoke(Importer, "IsAlreadyApplied", prepared), Is.False);
            SetField(prepared, "currentOverrideEnabled", true);
            Assert.That((bool)Invoke(Importer, "IsAlreadyApplied", prepared), Is.True);
        }

        [Test]
        public void MissingWorldIvoBindingIsRejected()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var error = Assert.Throws<TargetInvocationException>(() =>
                    Invoke(FindType(AttachmentStateName), "ResolveUniqueWorldIvoController", scene));
                Assert.That(error.InnerException.Message, Does.Contain("não existe"));
            }
            finally
            {
                if (scene.IsValid() && scene.isLoaded) EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void DuplicateWorldIvoBindingsAreRejected()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                for (int index = 0; index < 2; index++)
                {
                    var actor = new GameObject("StudioProofDuplicateIvo" + index);
                    SceneManager.MoveGameObjectToScene(actor, scene);
                    var controller = actor.AddComponent(FindType(ControllerName));
                    var serialized = new SerializedObject(controller);
                    serialized.Update();
                    serialized.FindProperty("npcId").stringValue = "world_ivo";
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                var error = Assert.Throws<TargetInvocationException>(() =>
                    Invoke(FindType(AttachmentStateName), "ResolveUniqueWorldIvoController", scene));
                Assert.That(error.InnerException.Message, Does.Contain("mais de um"));
            }
            finally
            {
                if (scene.IsValid() && scene.isLoaded) EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void ClosedSceneCannotResolveWorldIvoBinding()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            EditorSceneManager.ClosePreviewScene(scene);
            var error = Assert.Throws<TargetInvocationException>(() =>
                Invoke(FindType(AttachmentStateName), "ResolveUniqueWorldIvoController", scene));
            Assert.That(error.InnerException.Message, Does.Contain("fechada"));
        }

        [Test]
        public void PlayModeInvalidatesApplicationConfirmation()
        {
            var reason = (string)Invoke(FindType(AttachmentStateName), "GetUnavailableReason", true, default(Scene));
            Assert.That(reason, Is.EqualTo("play_mode"));
        }

        [Test]
        public void FailedImportRestoresSerializedState()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject actor = null;
            Component ports = null;
            try
            {
                var portsType = FindType(PortsName);
                actor = new GameObject("StudioProofImporterRollbackTest");
                SceneManager.MoveGameObjectToScene(actor, scene);
                ports = actor.AddComponent(portsType);
                var before = CaptureState(ports);
                var prefabPath = AssetDatabase.GUIDToAssetPath(BucketGuid);
                var bucket = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                Assert.That(bucket, Is.Not.Null, "The WaterBucket test asset must resolve by its project GUID.");

                var prepared = Activator.CreateInstance(Importer.GetNestedType("PreparedImport", NestedFlags), true);
                SetField(prepared, "ports", ports);
                SetField(prepared, "scene", scene);
                var document = ReadFixture("attachment-document.json", Applier.GetNestedType("AttachmentDocument", NestedFlags));
                SetField(document, "revision", "rollback-test-revision");
                SetField(prepared, "document", document);
                SetField(prepared, "nextPrefab", bucket);
                SetField(prepared, "nextHand", HumanBodyBones.LeftHand);
                SetField(prepared, "nextPosition", new Vector3(0.01f, 0.02f, 0.03f));
                SetField(prepared, "nextEuler", new Vector3(10f, 20f, 30f));
                SetField(prepared, "nextScale", new Vector3(0.02f, 0.02f, 0.02f));
                SetField(prepared, "nextStateHash", "deliberately-invalid-state-hash");

                var error = Assert.Throws<TargetInvocationException>(() => Invoke(Importer, "ApplyPrepared", prepared));
                Assert.That(error.InnerException.Message, Does.Contain("não corresponde à revisão validada"));
                Assert.That(CaptureState(ports), Is.EqualTo(before));
            }
            finally
            {
                if (ports) Undo.ClearUndo(ports);
                if (scene.IsValid() && scene.isLoaded) EditorSceneManager.ClosePreviewScene(scene);
                if (actor) UnityEngine.Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void SuccessfulApplyLeavesSavedSceneClean()
        {
            const string folder = "Assets/_Project/__StudioProofApplyTest";
            const string scenePath = folder + "/ApplyCleanScene.unity";
            Scene scene = default;
            try
            {
                if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/_Project", "__StudioProofApplyTest");
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var actor = new GameObject("StudioProofImporterCleanSaveTest");
                SceneManager.MoveGameObjectToScene(actor, scene);
                var ports = actor.AddComponent(FindType(PortsName));
                Assert.That(EditorSceneManager.SaveScene(scene, scenePath), Is.True);
                var bucket = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(BucketGuid));
                Assert.That(bucket, Is.Not.Null, "The WaterBucket test asset must resolve by its project GUID.");

                var hand = HumanBodyBones.RightHand;
                var position = new Vector3(0.01f, 0.02f, 0.03f);
                var euler = new Vector3(10f, 20f, 30f);
                var scale = new Vector3(0.02f, 0.02f, 0.02f);
                var hash = (string)Invoke(FindType(AttachmentStateName), "ComputeStateHash", hand, position, euler, scale,
                    (string)Invoke(FindType(AttachmentStateName), "GetAssetIdentity", bucket));
                var prepared = Activator.CreateInstance(Importer.GetNestedType("PreparedImport", NestedFlags), true);
                SetField(prepared, "ports", ports);
                SetField(prepared, "scene", scene);
                SetField(prepared, "sampleId", "collect_water");
                var document = ReadFixture("attachment-document.json", Applier.GetNestedType("AttachmentDocument", NestedFlags));
                SetField(document, "revision", "clean-save-test-revision");
                SetField(prepared, "document", document);
                SetField(prepared, "nextPrefab", bucket);
                SetField(prepared, "nextHand", hand);
                SetField(prepared, "nextPosition", position);
                SetField(prepared, "nextEuler", euler);
                SetField(prepared, "nextScale", scale);
                SetField(prepared, "nextStateHash", hash);

                Invoke(Importer, "ApplyPrepared", prepared);

                Assert.That(scene.isDirty, Is.False, "A cena aplicada deve terminar salva, para que a próxima aplicação idempotente não seja recusada.");
                Assert.That(new SerializedObject(ports).FindProperty("collectWaterBucketAppliedRevision").stringValue,
                    Is.EqualTo("clean-save-test-revision"));
            }
            finally
            {
                Undo.ClearAll();
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.DeleteAsset(folder);
            }
        }

        private static object[] CaptureState(UnityEngine.Object target)
        {
            var serialized = new SerializedObject(target);
            serialized.Update();
            return new[]
            {
                serialized.FindProperty("collectWaterBucketPrefab").objectReferenceValue,
                (object)serialized.FindProperty("collectWaterBucketHand").intValue,
                serialized.FindProperty("collectWaterBucketLocalPosition").vector3Value,
                serialized.FindProperty("collectWaterBucketLocalEulerAngles").vector3Value,
                serialized.FindProperty("collectWaterBucketLocalScale").vector3Value,
                serialized.FindProperty("collectWaterBucketAppliedRevision").stringValue,
                serialized.FindProperty("collectWaterBucketAppliedStateHash").stringValue
            };
        }

        private static object CreateBone(string semanticId, string nodePath)
        {
            var bone = Activator.CreateInstance(Applier.GetNestedType("BoneIdentity", NestedFlags));
            SetField(bone, "semanticId", semanticId);
            SetField(bone, "nodePath", nodePath);
            return bone;
        }

        private static object ReadFixture(string fileName, Type type)
        {
            var path = Path.Combine(Application.dataPath, "_Project/Editor/FreyjaStudioProof/Tests/EditMode/Fixtures", fileName);
            return JsonUtility.FromJson(File.ReadAllText(path), type);
        }

        private static object Invoke(Type type, string method, params object[] args)
        {
            var target = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .SingleOrDefault(candidate => candidate.Name == method && candidate.GetParameters().Length == args.Length);
            Assert.That(target, Is.Not.Null, type.FullName + "." + method + " should exist.");
            return target.Invoke(null, args);
        }

        private static bool SelectActivityProp(string activityId, bool fishOverrideEnabled,
            GameObject water, GameObject fish, GameObject generic, out GameObject selected, out string reason)
        {
            var method = FindType(PortsName).GetMethod("TrySelectActivityProp", BindingFlags.Static | BindingFlags.NonPublic);
            var args = new object[] { activityId, fishOverrideEnabled, water, fish, generic, null, null };
            var result = (bool)method.Invoke(null, args);
            selected = args[5] as GameObject;
            reason = args[6] as string;
            return result;
        }

        private static Type FindType(string name)
        {
            return AppDomain.CurrentDomain.GetAssemblies().Select(assembly => assembly.GetType(name, false))
                .FirstOrDefault(type => type != null);
        }

        private static object GetField(object target, string name) =>
            target.GetType().GetField(name, InstanceFlags).GetValue(target);

        private static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, InstanceFlags).SetValue(target, value);

        private const BindingFlags NestedFlags = BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    }
}
