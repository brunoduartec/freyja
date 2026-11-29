using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.StudioProof.Tests
{
    public sealed class StudioProofApplicationMonitorTests
    {
        private const string Fixture = "Assets/__StudioMonitorFixture.unity";
        private Scene scene;
        private Type state, monitor;
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        [SetUp] public void SetUp()
        {
            Assert.That(AssetDatabase.CopyAsset("Assets/_Project/Scenes/Ilha_Principal.unity", Fixture), Is.True);
            scene = EditorSceneManager.OpenScene(Fixture, OpenSceneMode.Additive);
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            state = assemblies.Select(a => a.GetType("Freyja.StudioProof.Editor.StudioProofAttachmentState")).First(t => t != null);
            monitor = assemblies.Select(a => a.GetType("Freyja.StudioProof.Editor.StudioProofApplicationMonitor")).First(t => t != null);
        }
        [TearDown] public void TearDown()
        {
            if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.DeleteAsset(Fixture);
        }
        [Test] public void ReportsAppliedRevisionAndDetectsLocalEditWithoutLegacyDocument()
        {
            var controller = (UnityEngine.Object)state.GetMethod("ResolveUniqueWorldIvoController", Flags).Invoke(null, new object[] { scene });
            var controllerSerialized = new SerializedObject(controller);
            var ports = controllerSerialized.FindProperty("activityPorts").objectReferenceValue;
            var serialized = new SerializedObject(ports);
            serialized.FindProperty("fishActivityPropOverrideEnabled").boolValue = true;
            serialized.FindProperty("fishRodAppliedRevision").stringValue = "fixture-revision";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var read = state.GetMethod("Read", Flags, null, new[] { ports.GetType(), typeof(string) }, null);
            var snapshot = read.Invoke(null, new object[] { ports, "fish" });
            var hash = (string)snapshot.GetType().GetField("currentStateHash", Flags).GetValue(snapshot);
            serialized.Update();
            serialized.FindProperty("fishRodAppliedStateHash").stringValue = hash;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var build = monitor.GetMethod("BuildDestinationState", Flags);
            var status = build.Invoke(null, new object[] { scene, "fish" });
            Assert.That(status.GetType().GetField("status", Flags).GetValue(status), Is.EqualTo("applied"));
            Assert.That(status.GetType().GetField("appliedRevision", Flags).GetValue(status), Is.EqualTo("fixture-revision"));
            Assert.That(status.GetType().GetField("currentStateHash", Flags).GetValue(status), Is.EqualTo(hash));
            serialized.Update();
            var position = serialized.FindProperty("fishRodLocalPosition");
            position.vector3Value += Vector3.right;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            status = build.Invoke(null, new object[] { scene, "fish" });
            Assert.That(status.GetType().GetField("status", Flags).GetValue(status), Is.EqualTo("not_applied"));
            Assert.That(status.GetType().GetField("reasonCode", Flags).GetValue(status), Is.EqualTo("destination_state_mismatch"));
            Assert.That(status.GetType().GetField("appliedStateHash", Flags).GetValue(status), Is.EqualTo(hash));
        }
    }
}
