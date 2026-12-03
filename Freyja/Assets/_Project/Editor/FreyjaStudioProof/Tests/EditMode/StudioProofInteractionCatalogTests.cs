using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Freyja.SmartObjects;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Tests
{
    // Spec 132 (T005): catálogo de objetos interativos (seleção estreita, referencial local e geometria de preview).
    public sealed class StudioProofInteractionCatalogTests
    {
        private const string Root = "Assets/__StudioInteractionCatalogTests";
        private const string BenchPath = "Assets/_Project/Prefabs/SmartObjects085/BenchProvisional.prefab";
        private const string WellPath = "Assets/_Project/Art/Environment/CollectWater/StoneWell_CollectWater.prefab";
        private const BindingFlags Flags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private Type catalog;
        private readonly List<GameObject> created = new List<GameObject>();

        [SetUp] public void SetUp()
        {
            catalog = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Freyja.StudioProof.Editor.StudioProofSourceCatalog")).First(t => t != null);
            if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets", "__StudioInteractionCatalogTests");
        }

        [TearDown] public void TearDown()
        {
            foreach (GameObject item in created) if (item) UnityEngine.Object.DestroyImmediate(item);
            created.Clear();
            AssetDatabase.DeleteAsset(Root);
        }

        [Test] public void SelectionHoldsOnlyWellAndBenchWithTheirSlots()
        {
            var items = Items(Read(null));
            Assert.That(items.Length, Is.EqualTo(2));
            Assert.That(items.Select(item => (string)Field(item, "displayPath")).ToArray(), Is.EqualTo(new[] { WellPath, BenchPath }));

            var bench = items[1];
            Assert.That(Field(bench, "status"), Is.EqualTo("ok"));
            Assert.That(Field(bench, "prefabGuid"), Is.EqualTo("3171e242cb0794fcba01f8d25888fa45"));
            Assert.That(Field(bench, "objectId"), Is.EqualTo("dee7c10537c94b579a6ca56c6884f1a5"));
            Assert.That(Field(bench, "regionId"), Is.EqualTo("Largo"));
            var slots = Items(Field(bench, "slots"));
            Assert.That(slots.Select(slot => (string)Field(slot, "slotId")).ToArray(), Is.EqualTo(new[] { "sit_left", "sit_right" }));
            AssertVector(Floats(Field(Field(slots[0], "pose"), "position")), -0.43f, 0.4f, 0f);
            AssertVector(Floats(Field(Field(slots[0], "approach"), "position")), -0.43f, 0f, 1.18f);

            var well = items[0];
            Assert.That(Field(well, "objectId"), Is.EqualTo("water_source_square"));
            Assert.That(Field(well, "status"), Is.EqualTo("ok"));
            var wellSlots = Items(Field(well, "slots"));
            Assert.That(wellSlots.Select(slot => (string)Field(slot, "slotId")).ToArray(), Is.EqualTo(new[] { "collect_water" }));
        }

        [Test] public void LocalPosesDoNotDependOnTheInstanceTransform()
        {
            var path = SaveFrameBench("FrameBench");
            var expectedApproach = new Vector3(3f, 0f, 0f);
            var expectedPose = new Vector3(0.4f, 0.4f, 0f);

            var asset = Items(Read(new[] { path }))[0];
            AssertSlotFrame(asset, expectedApproach, Quaternion.Euler(0f, 90f, 0f), expectedPose);

            // Instância transladada e rotacionada: o referencial local do SmartObject não muda.
            var instance = Spawn(path, new Vector3(5f, 0f, -3f), Quaternion.Euler(0f, 90f, 0f));
            AssertSlotFrame(Describe(instance, path), expectedApproach, Quaternion.Euler(0f, 90f, 0f), expectedPose);
        }

        [Test] public void NonUniformRootScaleIsRefusedWithReason()
        {
            var path = SaveFrameBench("ScaleBench");
            var instance = Spawn(path, Vector3.zero, Quaternion.identity);
            instance.transform.localScale = new Vector3(2f, 1f, 2f);

            var item = Describe(instance, path);
            Assert.That(Field(item, "status"), Is.EqualTo("unsupported"));
            Assert.That((string)Field(item, "reason"), Does.Contain("não uniforme"));
            Assert.That(Items(Field(item, "slots")), Is.Empty);
        }

        [Test] public void UniformPositiveRootScaleIsKept()
        {
            var path = SaveFrameBench("UniformBench");
            var instance = Spawn(path, Vector3.zero, Quaternion.identity);
            instance.transform.localScale = new Vector3(2f, 2f, 2f);

            var item = Describe(instance, path);
            Assert.That(Field(item, "status"), Is.EqualTo("ok"));
            AssertVector(Floats(Field(item, "scale")), 2f, 2f, 2f);
            Assert.That(Items(Field(item, "slots")).Length, Is.EqualTo(1));
        }

        [Test] public void OrderIsDeterministicWhateverTheInputOrder()
        {
            var forward = Items(Read(new[] { BenchPath, WellPath })).Select(Key).ToArray();
            var backward = Items(Read(new[] { WellPath, BenchPath })).Select(Key).ToArray();
            Assert.That(forward.Length, Is.EqualTo(2));
            Assert.That(backward, Is.EqualTo(forward));
        }

        [Test] public void MissingPrefabIsReportedInsteadOfThrowing()
        {
            var item = Items(Read(new[] { Root + "/Missing.prefab" }))[0];
            Assert.That(Field(item, "status"), Is.EqualTo("failed"));
            Assert.That((string)Field(item, "reason"), Does.Contain("não encontrado"));
        }

        // Spec 133 (T005b): o visual do banco vem do FBX de origem (não há GLB servível), com o transform local do root.
        [Test] public void BenchVisualKeepsSourceAssetWithoutGlbAndItsLocalTransform()
        {
            var bench = Items(Read(null))[1];
            var visual = Field(bench, "visual");
            Assert.That(visual, Is.Not.Null, "o banco tem malha de visual");
            Assert.That(Field(visual, "glb"), Is.Null, "FBX não é GLB servível: glb null");
            Assert.That((string)Field(visual, "assetPath"), Is.EqualTo("Assets/_Project/Art/Environment/InteractiveObjects/SmartObjects085/BenchProvisional.fbx"));
            Assert.That((string)Field(visual, "reason"), Does.Contain("FBX").And.Contain("GLB"));
            AssertVector(Floats(Field(visual, "localPosition")), 0f, 1.15f, 0f);
            AssertRotation(Floats(Field(visual, "localRotation")), Quaternion.identity);
        }

        // JsonUtility (writer do source-catalog.json) grava string nula como "": sem GLB, o campo sai vazio, não como null.
        [Test] public void VisualJsonCarriesEmptyGlbAndLocalTransform()
        {
            var visual = Field(Items(Read(null))[1], "visual");
            string json = JsonUtility.ToJson(visual);
            Assert.That(json, Does.Contain("\"glb\":\"\""));
            Assert.That(json, Does.Contain("\"localPosition\":[0.0,1.14999"));
        }

        [Test] public void ObjectWithoutMeshExportsNoVisual()
        {
            var asset = Items(Read(new[] { SaveFrameBench("NoMeshBench") }))[0];
            Assert.That(Field(asset, "status"), Is.EqualTo("ok"));
            Assert.That(Field(asset, "visual"), Is.Null);
        }

        // Prefab de teste: root identidade; Approach fica sob um intermediário (Mark) para exercitar a cadeia de pais.
        private string SaveFrameBench(string name)
        {
            // Inativo: o SmartObject não entra no SmartObjectRegistry durante a montagem.
            var root = new GameObject(name);
            root.SetActive(false);
            var mark = new GameObject("Mark").transform;
            mark.SetParent(root.transform, false);
            mark.localPosition = new Vector3(1f, 0f, 0f);
            mark.localRotation = Quaternion.Euler(0f, 90f, 0f);
            var approach = new GameObject("Approach").transform;
            approach.SetParent(mark, false);
            approach.localPosition = new Vector3(0f, 0f, 2f);
            var pose = new GameObject("Pose").transform;
            pose.SetParent(root.transform, false);
            pose.localPosition = new Vector3(0.4f, 0.4f, 0f);

            var smartObject = root.AddComponent<SmartObject>();
            var so = new SerializedObject(smartObject);
            so.FindProperty("objectId").stringValue = "frame_" + name.ToLowerInvariant();
            so.FindProperty("regionId").stringValue = "frame_region";
            var slots = so.FindProperty("slots");
            slots.arraySize = 1;
            var slot = slots.GetArrayElementAtIndex(0);
            slot.FindPropertyRelative("slotId").stringValue = "sit";
            var activities = slot.FindPropertyRelative("activityIds");
            activities.arraySize = 1;
            activities.GetArrayElementAtIndex(0).stringValue = "sit";
            slot.FindPropertyRelative("approach").objectReferenceValue = approach;
            slot.FindPropertyRelative("pose").objectReferenceValue = pose;
            slot.FindPropertyRelative("enabled").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            var path = Root + "/" + name + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return path;
        }

        private GameObject Spawn(string path, Vector3 position, Quaternion rotation)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            created.Add(go);
            go.transform.SetPositionAndRotation(position, rotation);
            go.SetActive(true);
            return go;
        }

        private void AssertSlotFrame(object item, Vector3 approachPosition, Quaternion approachRotation, Vector3 posePosition)
        {
            Assert.That(Field(item, "status"), Is.EqualTo("ok"));
            var slot = Items(Field(item, "slots"))[0];
            AssertVector(Floats(Field(Field(slot, "approach"), "position")), approachPosition.x, approachPosition.y, approachPosition.z);
            AssertRotation(Floats(Field(Field(slot, "approach"), "rotation")), approachRotation);
            AssertVector(Floats(Field(Field(slot, "pose"), "position")), posePosition.x, posePosition.y, posePosition.z);
            AssertRotation(Floats(Field(Field(slot, "pose"), "rotation")), Quaternion.identity);
        }

        private object Read(IEnumerable<string> paths) => Method("ReadInteractionObjects").Invoke(null, new object[] { paths });

        private object Describe(GameObject instance, string path) =>
            Method("DescribeSmartObject").Invoke(null, new object[] { instance.GetComponent<SmartObject>(), path, AssetDatabase.AssetPathToGUID(path), "1" });

        private MethodInfo Method(string name) => catalog.GetMethod(name, Flags);
        private static object Field(object target, string name) => target.GetType().GetField(name, Flags).GetValue(target);
        private static object[] Items(object value) => ((IEnumerable)value).Cast<object>().ToArray();
        private static float[] Floats(object value) => (float[])value;
        private static string Key(object item) => Field(item, "displayPath") + "#" + Field(item, "fileId");

        private static void AssertVector(float[] actual, params float[] expected)
        {
            Assert.That(actual, Is.Not.Null);
            Assert.That(actual.Length, Is.EqualTo(expected.Length));
            for (var i = 0; i < expected.Length; i++)
                Assert.That(actual[i], Is.EqualTo(expected[i]).Within(1e-4f), "componente " + i);
        }

        private static void AssertRotation(float[] actual, Quaternion expected)
        {
            Assert.That(actual.Length, Is.EqualTo(4));
            Assert.That(Quaternion.Angle(new Quaternion(actual[0], actual[1], actual[2], actual[3]), expected), Is.LessThan(0.01f));
        }
    }
}
