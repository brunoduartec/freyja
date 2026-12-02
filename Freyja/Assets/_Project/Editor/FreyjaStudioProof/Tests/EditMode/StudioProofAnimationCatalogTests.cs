using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Tests
{
    // Spec 130 (T002): catálogo de animações de várias pastas, expansão de clipes, estados, migração, pedidos da ponte.
    public sealed class StudioProofAnimationCatalogTests
    {
        private const string Root = "Assets/__StudioAnimationCatalogTests";
        private const string KevinBasic = "Assets/ThirdParty/Kevin Iglesias/Human Basic Motions FREE";
        private const string KevinHuman = "Assets/Kevin Iglesias/Human Animations";
        private const string Tools = "Assets/_Project/Art/Animations/Tools";
        private const BindingFlags Flags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private string bridge;

        [SetUp] public void SetUp()
        {
            AssetDatabase.CreateFolder("Assets", "__StudioAnimationCatalogTests");
            AssetDatabase.CreateFolder(Root, "Nested");
            bridge = Path.Combine(Path.GetTempPath(), "freyja-anim-bridge-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(bridge);
        }

        [TearDown] public void TearDown()
        {
            AssetDatabase.DeleteAsset(Root);
            if (Directory.Exists(bridge)) Directory.Delete(bridge, true);
        }

        [Test] public void MultiFolderScanDedupesOverlappingFolders()
        {
            var clip = new AnimationClip { name = "Wave" };
            AssetDatabase.CreateAsset(clip, Root + "/Nested/Wave.asset");
            AssetDatabase.SaveAssets();
            var folders = Folders(("Assets/__StudioAnimationCatalogTests", "Outer"), (Root + "/Nested", "Inner"));
            var entries = Discover(folders);
            Assert.That(entries.Count(e => Field<string>(e, "type") == "animation"), Is.EqualTo(1), "o mesmo clipe em pastas sobrepostas aparece uma vez");
            Assert.That(Field<string>(entries.Single(), "package"), Is.EqualTo("Outer"), "o primeiro pacote da lista vence");
        }

        [Test] public void ExpandsEveryClipOfOneAssetAndIgnoresPreviewClips()
        {
            var first = new AnimationClip { name = "HumanF@Fishing01 - Begin" };
            var second = new AnimationClip { name = "HumanF@Fishing01 - Loop" };
            var preview = new AnimationClip { name = "__preview__HumanF@Fishing01 - Loop" };
            // CreateAsset renomeia o clipe principal para o nome do arquivo; por isso o arquivo tem o nome do clipe.
            AssetDatabase.CreateAsset(first, Root + "/Nested/HumanF@Fishing01 - Begin.asset");
            AssetDatabase.AddObjectToAsset(second, first);
            AssetDatabase.AddObjectToAsset(preview, first);
            AssetDatabase.SaveAssets();
            var folders = Folders((Root + "/Nested", "Teste"));
            var entries = Discover(folders).Where(e => Field<string>(e, "type") == "animation").ToList();
            Assert.That(entries.Select(e => Field<string>(e, "name")), Is.EquivalentTo(new[] { "HumanF@Fishing01 - Begin", "HumanF@Fishing01 - Loop" }));
            var diagnostic = Field<string>(FolderEntry(folders), "diagnostic");
            Assert.That(diagnostic, Does.Contain("1 de prévia do importador ignorados"));
            Assert.That(diagnostic, Does.Contain("2 clipes"));
        }

        [Test] public void FbxFromPackageBecomesCleanNamedClipsWithPackageAndGroup()
        {
            var source = KevinBasic + "/HumanF@Fall01.fbx";
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(source)) Assert.Ignore("Pacote Kevin Iglesias Basic Motions ausente.");
            Assert.That(AssetDatabase.CopyAsset(source, Root + "/Nested/HumanF@Fall01.fbx"), Is.True);
            AssetDatabase.ImportAsset(Root + "/Nested/HumanF@Fall01.fbx", ImportAssetOptions.ForceSynchronousImport);
            var entries = Discover(Folders((Root + "/Nested", "Kevin Iglesias · Basic Motions"))).Where(e => Field<string>(e, "type") == "animation").ToList();
            Assert.That(entries.Count, Is.GreaterThanOrEqualTo(1));
            var clip = entries.First();
            Assert.That(Field<string>(clip, "package"), Is.EqualTo("Kevin Iglesias · Basic Motions"));
            Assert.That(Field<string>(clip, "displayName"), Is.EqualTo("Fall 01"));
            Assert.That(Field<string>(clip, "state"), Is.EqualTo("not-prepared"));
            Assert.That(Field<string>(clip, "id"), Does.Contain(":"), "identidade GUID+fileID preservada");
        }

        [Test] public void NonHumanoidClipIsIncompatibleWithReason()
        {
            var clip = new AnimationClip { name = "Generic" };
            AssetDatabase.CreateAsset(clip, Root + "/Nested/Generic.asset");
            AssetDatabase.SaveAssets();
            var entry = Discover(Folders((Root + "/Nested", "T"))).Single(e => Field<string>(e, "type") == "animation");
            Assert.That(Field<string>(entry, "state"), Is.EqualTo("incompatible"));
            Assert.That(Field<string>(entry, "diagnostic"), Does.Contain("não humanoide"));
            Assert.That(Field<string>(entry, "status"), Is.EqualTo("not-prepared"), "incompatível continua visível sem virar pronto");
        }

        [Test] public void DisplayNameIsCleanedWithoutChangingSourceName()
        {
            var clean = ClassMethod("DisplayNameOf");
            Assert.That(clean.Invoke(null, new object[] { "HumanF@Fishing01 - Begin" }), Is.EqualTo("Fishing 01 · Begin"));
            Assert.That(clean.Invoke(null, new object[] { "Human@Idle01-Idle02" }), Is.EqualTo("Idle 01 · Idle 02"));
            Assert.That(clean.Invoke(null, new object[] { "HumanM@ObjectGripHands01" }), Is.EqualTo("Object Grip Hands 01"));
            Assert.That(clean.Invoke(null, new object[] { "PickUp_Table" }), Is.EqualTo("Pick Up Table"));
        }

        [Test] public void GroupIsRelativeFolderOfClip()
        {
            var group = ClassMethod("GroupOf");
            Assert.That(group.Invoke(null, new object[] { "Assets/Kevin Iglesias/Human Animations", "Assets/Kevin Iglesias/Human Animations/Animations/Female/Work/Fishing/HumanF@Fishing01.fbx" }),
                Is.EqualTo("Animations/Female/Work/Fishing"));
            Assert.That(group.Invoke(null, new object[] { Root, Root + "/Wave.asset" }), Is.EqualTo(""));
        }

        [Test] public void LegacySingleFolderMigratesToListWithToolsFirst()
        {
            var path = WriteSettings("{\"animations\":{\"guid\":\"\",\"path\":\"" + KevinBasic + "\",\"diagnostic\":\"\"}}");
            var folders = LoadFolders(path);
            var list = (IEnumerable)Field<object>(folders, "animationFolders");
            var paths = list.Cast<object>().Select(e => Field<string>(e, "path")).ToArray();
            Assert.That(paths, Is.EqualTo(new[] { Tools, KevinBasic }), "padrão Tools preservado e a pasta antiga entra depois");
            Assert.That(paths.Length, Is.EqualTo(2));
            Assert.That(Field<string>(Field<object>(folders, "models"), "path"), Is.EqualTo((string)Const("DefaultModelsFolder")), "modelos continuam fixos");
        }

        [Test] public void MissingSettingsDefaultToToolsOnly()
        {
            var path = Path.Combine(bridge, "missing.json");
            var list = ((IEnumerable)Field<object>(LoadFolders(path), "animationFolders")).Cast<object>().ToArray();
            Assert.That(list.Length, Is.EqualTo(1));
            Assert.That(Field<string>(list[0], "path"), Is.EqualTo(Tools));
            Assert.That(Field<string>(list[0], "label"), Is.EqualTo("Projeto · Tools"));
        }

        [Test] public void ListKeepsDisabledEntriesAndLabels()
        {
            var path = WriteSettings("{\"animationFolders\":[{\"path\":\"" + Tools + "\",\"enabled\":true,\"label\":\"Tools\"},{\"path\":\"" + KevinBasic + "\",\"enabled\":false,\"label\":\"Basic\"}]}");
            var list = ((IEnumerable)Field<object>(LoadFolders(path), "animationFolders")).Cast<object>().ToArray();
            Assert.That(list.Length, Is.EqualTo(2));
            Assert.That(Field<bool>(list[1], "enabled"), Is.False);
            Assert.That(Field<string>(list[1], "label"), Is.EqualTo("Basic"));
        }

        [Test] public void DisabledFolderContributesNothing()
        {
            var folders = Folders((Root + "/Nested", "Off"));
            SetEnabled(folders, false);
            var entries = Discover(folders).Where(e => Field<string>(e, "type") == "animation").ToList();
            Assert.That(entries.Count, Is.EqualTo(0));
            Assert.That(Field<string>(FolderEntry(folders), "diagnostic"), Does.Contain("desativada"));
        }

        [Test] public void MissingFolderBecomesDiagnosticAndOthersStillLoad()
        {
            var clip = new AnimationClip { name = "Wave" };
            AssetDatabase.CreateAsset(clip, Root + "/Nested/Wave.asset");
            AssetDatabase.SaveAssets();
            var folders = Folders(("Assets/__NaoExiste/Pasta", "Ausente"), (Root + "/Nested", "Existe"));
            var entries = Discover(folders).Where(e => Field<string>(e, "type") == "animation").ToList();
            Assert.That(entries.Count, Is.EqualTo(1));
            var list = ((IEnumerable)Field<object>(folders, "animationFolders")).Cast<object>().ToArray();
            Assert.That(Field<string>(list[0], "diagnostic"), Does.Contain("indisponível"), "falha da pasta aparece como diagnóstico próprio");
        }

        [Test] public void RequestRefusesAssetsRootAndPathsOutsideAssets()
        {
            var validate = ClassMethod("ValidateAnimationFolderRequest");
            var entryType = AppCatalog().GetNestedType("AnimationFolderRequestEntry", Flags);
            object Entry(string path) { var e = Activator.CreateInstance(entryType, true); entryType.GetField("path", Flags).SetValue(e, path); return e; }
            Array Typed(params string[] paths)
            {
                var array = Array.CreateInstance(entryType, paths.Length);
                for (var i = 0; i < paths.Length; i++) array.SetValue(Entry(paths[i]), i);
                return array;
            }
            Assert.Throws<TargetInvocationException>(() => validate.Invoke(null, new object[] { Typed("Assets") }));
            Assert.Throws<TargetInvocationException>(() => validate.Invoke(null, new object[] { Typed("../fora") }));
            Assert.Throws<TargetInvocationException>(() => validate.Invoke(null, new object[] { Typed("Packages/x") }));
            var kept = ((IEnumerable)validate.Invoke(null, new object[] { Typed(Tools + "/", Tools) })).Cast<object>().ToArray();
            Assert.That(kept.Length, Is.EqualTo(1), "duplicatas por caminho saem uma vez");
            Assert.That(Field<string>(kept[0], "path"), Is.EqualTo(Tools));
        }

        [Test] public void SuggestionsOfferKevinPackagesUntilActive()
        {
            var suggest = ClassMethod("SuggestAnimationFolders");
            var none = (IEnumerable)suggest.Invoke(null, new object[] { Array.CreateInstance(AppCatalog().GetNestedType("AnimationFolder", Flags), 0) });
            var paths = none.Cast<object>().Select(s => Field<string>(s, "path")).ToArray();
            Assert.That(paths, Does.Contain(KevinBasic));
            Assert.That(paths, Does.Contain(KevinHuman));
            var basic = none.Cast<object>().First(s => Field<string>(s, "path") == KevinBasic);
            Assert.That(Field<int>(basic, "fbxCount"), Is.EqualTo(119));
            var active = Folders((KevinBasic, "Basic"));
            var afterActive = ((IEnumerable)suggest.Invoke(null, new object[] { Field<object>(active, "animationFolders") })).Cast<object>()
                .Select(s => Field<string>(s, "path")).ToArray();
            Assert.That(afterActive, Does.Not.Contain(KevinBasic), "pasta já ativa não é sugerida");
        }

        [Test] public void BatchReportsProgressAndFailuresPerClip()
        {
            var id = "11111111-1111-1111-1111-111111111111";
            WriteBatchRequest(Guid.NewGuid().ToString(), id + ":1", id + ":2", id + ":3");
            var calls = 0;
            Action<System.Collections.Generic.IList<string>, string, Func<bool>, Action<string, bool, string>> fake = (ids, character, cancel, onClip) =>
            {
                foreach (var item in ids)
                {
                    if (cancel()) break;
                    calls++;
                    onClip(item, !item.EndsWith(":2", StringComparison.Ordinal), item.EndsWith(":2", StringComparison.Ordinal) ? "rig incompatível" : null);
                }
            };
            Monitor("HandleAnimationPrepareBatchRequest", fake);
            var response = File.ReadAllText(Path.Combine(bridge, "animation-prepare-batch-response.json"));
            Assert.That(calls, Is.EqualTo(3));
            Assert.That(response, Does.Contain("\"status\": \"done\""));
            Assert.That(response, Does.Contain("\"total\": 3"));
            Assert.That(response, Does.Contain("\"done\": 3"));
            Assert.That(response, Does.Contain("rig incompatível"));
            Assert.That(File.Exists(Path.Combine(bridge, "animation-prepare-batch-request.json")), Is.False, "pedido consumido");
        }

        [Test] public void BatchCancellationStopsBeforeNextClip()
        {
            var requestId = Guid.NewGuid().ToString();
            var id = "22222222-2222-2222-2222-222222222222";
            WriteBatchRequest(requestId, id + ":1", id + ":2", id + ":3");
            Action<System.Collections.Generic.IList<string>, string, Func<bool>, Action<string, bool, string>> fake = (ids, character, cancel, onClip) =>
            {
                foreach (var item in ids)
                {
                    if (cancel()) break;
                    onClip(item, true, null);
                    File.WriteAllText(Path.Combine(bridge, "animation-prepare-batch-cancel.json"), "{\"requestId\":\"" + requestId + "\"}");
                }
            };
            Monitor("HandleAnimationPrepareBatchRequest", fake);
            var response = File.ReadAllText(Path.Combine(bridge, "animation-prepare-batch-response.json"));
            Assert.That(response, Does.Contain("\"status\": \"cancelled\""));
            Assert.That(response, Does.Contain("\"done\": 1"));
            Assert.That(File.Exists(Path.Combine(bridge, "animation-prepare-batch-cancel.json")), Is.False);
        }

        [Test] public void FolderRequestWithAssetsRootIsRefusedWithoutTouchingSettings()
        {
            var requestId = Guid.NewGuid().ToString();
            File.WriteAllText(Path.Combine(bridge, "animation-folders-request.json"),
                "{\"requestId\":\"" + requestId + "\",\"createdAtUtc\":\"" + DateTime.UtcNow.ToString("o") + "\",\"animationFolders\":[{\"path\":\"Assets\",\"enabled\":true,\"label\":\"\"}]}");
            var before = File.Exists(StudioSettingsPath()) ? File.ReadAllText(StudioSettingsPath()) : null;
            Monitor("HandleAnimationFoldersRequest");
            var response = File.ReadAllText(Path.Combine(bridge, "animation-folders-response.json"));
            Assert.That(response, Does.Contain("\"status\": \"refused\""));
            Assert.That(response, Does.Contain(requestId));
            var after = File.Exists(StudioSettingsPath()) ? File.ReadAllText(StudioSettingsPath()) : null;
            Assert.That(after, Is.EqualTo(before), "configuração real intocada por pedido recusado");
        }

        [Test] public void QueryRequestReturnsCurrentFoldersWithoutChangingSettings()
        {
            var requestId = Guid.NewGuid().ToString();
            File.WriteAllText(Path.Combine(bridge, "animation-folders-request.json"),
                "{\"requestId\":\"" + requestId + "\",\"createdAtUtc\":\"" + DateTime.UtcNow.ToString("o") + "\",\"query\":true}");
            var before = File.Exists(StudioSettingsPath()) ? File.ReadAllText(StudioSettingsPath()) : null;
            Monitor("HandleAnimationFoldersRequest");
            var response = File.ReadAllText(Path.Combine(bridge, "animation-folders-response.json"));
            Assert.That(response, Does.Contain("\"status\": \"ok\""));
            Assert.That(response, Does.Contain(requestId));
            var after = File.Exists(StudioSettingsPath()) ? File.ReadAllText(StudioSettingsPath()) : null;
            Assert.That(after, Is.EqualTo(before), "a leitura não altera a configuração");
            Assert.That(File.Exists(Path.Combine(bridge, "animation-folders-request.json")), Is.False);
        }

        /// <summary>Execução real contra as pastas do projeto (lista em memória, sem gravar configuração). Registra contagens e tempos.</summary>
        [Test] public void RealProjectScanCountsAllAnimationFolders()
        {
            if (!AssetDatabase.IsValidFolder(KevinBasic) || !AssetDatabase.IsValidFolder(KevinHuman)) Assert.Ignore("Pacotes ausentes.");
            var folders = Folders((Tools, "Projeto · Tools"), (KevinBasic, "Kevin Iglesias · Basic Motions"), (KevinHuman, "Kevin Iglesias · Human Animations"));
            var first = Stopwatch.StartNew();
            var entries = Discover(folders).Where(e => Field<string>(e, "type") == "animation").ToList();
            first.Stop();
            var second = Stopwatch.StartNew();
            var again = Discover(folders).Count(e => Field<string>(e, "type") == "animation");
            second.Stop();
            var byState = entries.GroupBy(e => Field<string>(e, "state")).Select(g => g.Key + "=" + g.Count()).ToArray();
            var byPackage = entries.GroupBy(e => Field<string>(e, "package")).Select(g => g.Key + "=" + g.Count()).ToArray();
            var report = $"clipes={entries.Count} (segunda varredura={again}) primeira={first.ElapsedMilliseconds} ms segunda={second.ElapsedMilliseconds} ms\n" +
                "estados: " + string.Join(", ", byState) + "\npacotes: " + string.Join(", ", byPackage) + "\n" +
                "pastas: " + string.Join(" | ", ((IEnumerable)Field<object>(folders, "animationFolders")).Cast<object>().Select(e => Field<string>(e, "diagnostic"))) + "\n";
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "freyja-130-real-scan.txt"), report);
            UnityEngine.Debug.Log("Spec 130 varredura real:\n" + report);
            Assert.That(entries.Count, Is.EqualTo(again), "varreduras repetidas dão o mesmo resultado");
            Assert.That(entries.Select(e => Field<string>(e, "id")).Distinct().Count(), Is.EqualTo(entries.Count), "sem duplicatas");
            Assert.That(entries.Count, Is.GreaterThanOrEqualTo(131), "Tools (4) + Basic Motions (118 clipes de 119 FBX) + Fishing (9)");
            Assert.That(second.ElapsedMilliseconds, Is.LessThan(10000), "varredura repetida abaixo de 10 s");
        }

        // ---- helpers ----

        private static Type AppCatalog() => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Freyja.StudioProof.Editor.StudioProofSourceCatalog")).First(t => t != null);
        private static Type AppMonitor() => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Freyja.StudioProof.Editor.StudioProofApplicationMonitor")).First(t => t != null);
        private static MethodInfo ClassMethod(string name) => AppCatalog().GetMethod(name, Flags);
        private static object Const(string name) => AppCatalog().GetField(name, Flags).GetValue(null);
        private static string StudioSettingsPath() => (string)AppCatalog().GetProperty("SettingsPath", Flags).GetValue(null);
        private static T Field<T>(object target, string name) => (T)target.GetType().GetField(name, Flags).GetValue(target);

        private object Folders(params (string path, string label)[] entries)
        {
            var folders = Activator.CreateInstance(AppCatalog().GetNestedType("Folders", Flags), true);
            var type = AppCatalog().GetNestedType("AnimationFolder", Flags);
            var array = Array.CreateInstance(type, entries.Length);
            for (var i = 0; i < entries.Length; i++)
                array.SetValue(ClassMethod("CreateAnimationFolder").Invoke(null, new object[] { entries[i].path, entries[i].label }), i);
            folders.GetType().GetField("animationFolders", Flags).SetValue(folders, array);
            return folders;
        }

        private static void SetEnabled(object folders, bool enabled)
        {
            var list = (Array)Field<object>(folders, "animationFolders");
            foreach (var entry in list) entry.GetType().GetField("enabled", Flags).SetValue(entry, enabled);
        }

        private static object FolderEntry(object folders) => ((Array)Field<object>(folders, "animationFolders")).GetValue(0);

        private object[] Discover(object folders) =>
            ((IEnumerable)AppCatalog().GetMethod("Discover", Flags).Invoke(null, new[] { folders })).Cast<object>().ToArray();

        private object LoadFolders(string path) => AppCatalog().GetMethod("LoadFolders", Flags).Invoke(null, new object[] { path });

        private string WriteSettings(string json)
        {
            var path = Path.Combine(bridge, "folders-" + Guid.NewGuid().ToString("N") + ".json");
            File.WriteAllText(path, json);
            return path;
        }

        private void WriteBatchRequest(string requestId, params string[] ids)
        {
            var list = string.Join("\",\"", ids);
            File.WriteAllText(Path.Combine(bridge, "animation-prepare-batch-request.json"),
                "{\"requestId\":\"" + requestId + "\",\"createdAtUtc\":\"" + DateTime.UtcNow.ToString("o") + "\",\"ids\":[\"" + list + "\"]}");
        }

        private void Monitor(string method, params object[] extra)
        {
            var monitor = AppMonitor();
            var parameters = new object[] { bridge }.Concat(extra).ToArray();
            monitor.GetMethod(method, Flags).Invoke(null, parameters);
        }
    }
}
