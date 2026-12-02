using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Tests
{
    public sealed class StudioProofSourceCatalogTests
    {
        private const string Root = "Assets/__StudioSourceCatalogTests";
        private Type catalog;
        private const BindingFlags Flags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        [SetUp] public void SetUp()
        {
            catalog = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Freyja.StudioProof.Editor.StudioProofSourceCatalog")).First(t => t != null);
            AssetDatabase.CreateFolder("Assets", "__StudioSourceCatalogTests");
            AssetDatabase.CreateFolder(Root, "Nested");
        }
        [TearDown] public void TearDown() { AssetDatabase.DeleteAsset(Root); }
        [Test] public void DiscoversSubassetsAndPreservesFolderIdentityAfterMove()
        {
            var first = new AnimationClip { name = "Same" };
            var second = new AnimationClip { name = "Same" };
            AssetDatabase.CreateAsset(first, Root + "/Nested/clips.asset");
            AssetDatabase.AddObjectToAsset(second, first);
            AssetDatabase.SaveAssets();
            var folders = Activator.CreateInstance(catalog.GetNestedType("Folders", Flags), true);
            var folder = Activator.CreateInstance(catalog.GetNestedType("AnimationFolder", Flags), true);
            folder.GetType().GetField("guid", Flags).SetValue(folder, AssetDatabase.AssetPathToGUID(Root + "/Nested"));
            folder.GetType().GetField("path", Flags).SetValue(folder, Root + "/Nested");
            folder.GetType().GetField("enabled", Flags).SetValue(folder, true);
            var list = Array.CreateInstance(catalog.GetNestedType("AnimationFolder", Flags), 1);
            list.SetValue(folder, 0);
            folders.GetType().GetField("animationFolders", Flags).SetValue(folders, list);
            var discover = catalog.GetMethod("Discover", Flags);
            var entries = ((IEnumerable)discover.Invoke(null, new[] { folders })).Cast<object>().ToArray();
            Assert.That(entries.Length, Is.EqualTo(2));
            var ids = entries.Select(e => (string)e.GetType().GetField("id", Flags).GetValue(e)).ToArray();
            Assert.That(ids.Distinct().Count(), Is.EqualTo(2));
            Assert.That(AssetDatabase.MoveAsset(Root + "/Nested", Root + "/Moved"), Is.Empty);
            var moved = ((IEnumerable)discover.Invoke(null, new[] { folders })).Cast<object>().ToArray();
            Assert.That(moved.Select(e => (string)e.GetType().GetField("id", Flags).GetValue(e)), Is.EquivalentTo(ids));
            Assert.That((string)folder.GetType().GetField("path", Flags).GetValue(folder), Is.EqualTo(Root + "/Moved"));
            AssetDatabase.DeleteAsset(Root + "/Moved");
            discover.Invoke(null, new[] { folders });
            Assert.That((string)folder.GetType().GetField("diagnostic", Flags).GetValue(folder), Does.Contain("indisponível"));
        }

        [Test] public void DiscoversOnlyHumanoidCharacterModelsInModelsFolder()
        {
            const string ivo = "Assets/_Project/Art/Characters/Residents/Moradores060/IvoBatista/IvoBatista.prefab";
            Assert.That(AssetDatabase.CopyAsset(ivo, Root + "/Nested/Character.prefab"), Is.True);
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try { PrefabUtility.SaveAsPrefabAsset(cube, Root + "/Nested/Crate.prefab"); }
            finally { UnityEngine.Object.DestroyImmediate(cube); }
            var rigless = new GameObject("RiglessAnimator", typeof(Animator));
            try { PrefabUtility.SaveAsPrefabAsset(rigless, Root + "/Nested/RiglessAnimator.prefab"); }
            finally { UnityEngine.Object.DestroyImmediate(rigless); }

            var folders = CreateFolders("models", Root + "/Nested");
            var entries = Discover(folders);
            Assert.That(entries.Select(e => Field<string>(e, "type")), Is.All.EqualTo("model"));
            Assert.That(entries.Select(e => Field<string>(e, "path")), Is.EqualTo(new[] { Root + "/Nested/Character.prefab" }));
            Assert.That(entries.Single().GetType().GetField("status", Flags).GetValue(entries.Single()), Is.EqualTo("not-prepared"));
        }

        [Test] public void ListsPrefabInsteadOfItsSourceModel()
        {
            const string folder = "Assets/_Project/Art/Characters/Residents/Moradores060/IvoBatista";
            var entries = Discover(CreateFolders("models", folder));
            Assert.That(entries.Select(e => Field<string>(e, "path")), Is.EqualTo(new[] { folder + "/IvoBatista.prefab" }));
        }

        [Test] public void IgnoresImporterPreviewClips()
        {
            var real = new AnimationClip { name = "Wave" };
            var preview = new AnimationClip { name = "__preview__Wave" };
            AssetDatabase.CreateAsset(real, Root + "/Nested/Wave.asset");
            AssetDatabase.AddObjectToAsset(preview, real);
            AssetDatabase.SaveAssets();
            var entries = Discover(CreateFolders("animations", Root + "/Nested"));
            Assert.That(entries.Select(e => Field<string>(e, "name")), Is.EqualTo(new[] { "Wave" }));
        }

        [Test] public void RefusesAssetsRootForModels()
        {
            var folders = CreateFolders("models", "Assets");
            var entries = Discover(folders);
            Assert.That(entries.Any(e => Field<string>(e, "type") == "model"), Is.False);
            var folder = folders.GetType().GetField("models", Flags).GetValue(folders);
            Assert.That(Field<string>(folder, "diagnostic"), Does.Contain("ampla demais"));
        }

        [Test] public void LoadsLegacySettingsWithoutModelsFolder()
        {
            var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "freyja-folders-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                System.IO.File.WriteAllText(path, "{\"animations\":{\"guid\":\"a0545995f6bdc40828a17c2fc90c27df\",\"path\":\"Assets/ThirdParty/Quaternius/Universal Animation Library\",\"diagnostic\":\"\"}}");
                var folders = catalog.GetMethod("LoadFolders", Flags).Invoke(null, new object[] { path });
                var models = folders.GetType().GetField("models", Flags).GetValue(folders);
                Assert.That(models, Is.Not.Null);
                var defaultModels = (string)catalog.GetField("DefaultModelsFolder", Flags).GetValue(null);
                Assert.That(Field<string>(models, "path"), Is.EqualTo(defaultModels), "origem nunca escolhida recebe o padrão do projeto");
                Assert.That(Field<string>(models, "guid"), Is.EqualTo(AssetDatabase.AssetPathToGUID(defaultModels)));
                var props = folders.GetType().GetField("props", Flags).GetValue(folders);
                Assert.That(Field<string>(props, "path"), Is.EqualTo((string)catalog.GetField("DefaultPropsFolder", Flags).GetValue(null)));
            }
            finally { if (System.IO.File.Exists(path)) System.IO.File.Delete(path); }
        }

        private object CreateFolders(string category, string path)
        {
            var folders = Activator.CreateInstance(catalog.GetNestedType("Folders", Flags), true);
            if (category == "animations")
            {
                // Spec 130: animações são uma lista de pastas (animationFolders).
                var entry = Activator.CreateInstance(catalog.GetNestedType("AnimationFolder", Flags), true);
                entry.GetType().GetField("guid", Flags).SetValue(entry, AssetDatabase.AssetPathToGUID(path));
                entry.GetType().GetField("path", Flags).SetValue(entry, path);
                entry.GetType().GetField("enabled", Flags).SetValue(entry, true);
                var list = Array.CreateInstance(catalog.GetNestedType("AnimationFolder", Flags), 1);
                list.SetValue(entry, 0);
                folders.GetType().GetField("animationFolders", Flags).SetValue(folders, list);
                return folders;
            }
            var folder = folders.GetType().GetField(category, Flags).GetValue(folders);
            folder.GetType().GetField("guid", Flags).SetValue(folder, AssetDatabase.AssetPathToGUID(path));
            folder.GetType().GetField("path", Flags).SetValue(folder, path);
            return folders;
        }

        private object[] Discover(object folders) =>
            ((IEnumerable)catalog.GetMethod("Discover", Flags).Invoke(null, new[] { folders })).Cast<object>().ToArray();

        private static T Field<T>(object target, string name) => (T)target.GetType().GetField(name, Flags).GetValue(target);
    }
}
