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
            var target = type.GetMethod(method, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.That(target, Is.Not.Null, type.FullName + "." + method + " should exist.");
            return target.Invoke(null, args);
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
