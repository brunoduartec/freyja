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
            var folder = folders.GetType().GetField("animations", Flags).GetValue(folders);
            folder.GetType().GetField("guid", Flags).SetValue(folder, AssetDatabase.AssetPathToGUID(Root + "/Nested"));
            folder.GetType().GetField("path", Flags).SetValue(folder, Root + "/Nested");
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
    }
}
