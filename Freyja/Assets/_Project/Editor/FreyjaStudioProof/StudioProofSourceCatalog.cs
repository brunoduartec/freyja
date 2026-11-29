using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Editor
{
    internal static class StudioProofSourceCatalog
    {
        [Serializable] internal sealed class Identity { public string guid; public string localFileId; }
        [Serializable] internal sealed class Folder { public string guid = ""; public string path = ""; public string diagnostic = ""; }
        [Serializable] internal sealed class Folders { public Folder animations = new(); public Folder props = new(); }
        [Serializable] internal sealed class Bone { public string id; public string name; public string semanticId; public string nodePath; }
        [Serializable] internal sealed class TransformData { public float[] localPosition; public float[] localRotation; public float[] localScale; }
        [Serializable] internal sealed class Item
        {
            public string id, guid, localFileId, name, path, type, status, diagnostic, previewPath, hash;
            public Identity sourceAsset, character;
            public string exportedName, rigSignature;
            public float durationSeconds;
            public float preparedScaleFactor = 1f;
            public bool loop, scaleProfileApplied;
            public Bone[] bones;
            public float[] localScale;
            public float[] preparedDimensionsMeters;
            public TransformData baselineTransform;
        }
        [Serializable] internal sealed class Manifest { public int schemaVersion; public string generationId; public float referenceCharacterHeightMeters; public Folders folders; public Item[] items; }

        internal static string SettingsPath => Path.GetFullPath(Path.Combine(Application.dataPath, "../ProjectSettings/FreyjaStudioFolders.json"));
        internal static Folders LoadFolders(string path = null)
        {
            try
            {
                path ??= SettingsPath;
                if (!File.Exists(path)) return new Folders();
                var result = JsonUtility.FromJson<Folders>(File.ReadAllText(path)) ?? new Folders();
                result.animations ??= new Folder();
                result.props ??= new Folder();
                return result;
            }
            catch (Exception ex) { Debug.LogWarning("Configuração de pastas do Studio indisponível: " + ex.Message); return new Folders(); }
        }
        internal static void SaveFolders(Folders folders, string path = null)
        {
            path ??= SettingsPath;
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temp, JsonUtility.ToJson(folders, true) + "\n", new UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        internal static string ResolveFolder(Folder folder)
        {
            var path = string.IsNullOrEmpty(folder.guid) ? "" : AssetDatabase.GUIDToAssetPath(folder.guid);
            if (string.IsNullOrEmpty(path) || !AssetDatabase.IsValidFolder(path))
            {
                folder.diagnostic = "Pasta não selecionada ou indisponível; selecione novamente.";
                return "";
            }
            folder.path = path;
            folder.diagnostic = "";
            return path;
        }
        internal static Identity Identify(UnityEngine.Object asset)
        {
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long localId))
                throw new InvalidOperationException("Recurso sem identidade Unity estável.");
            return new Identity { guid = guid, localFileId = localId.ToString(CultureInfo.InvariantCulture) };
        }
        internal static UnityEngine.Object Resolve(Item item)
        {
            var path = AssetDatabase.GUIDToAssetPath(item.guid);
            if (string.IsNullOrEmpty(path)) return null;
            return AssetDatabase.LoadAllAssetsAtPath(path).FirstOrDefault(asset => asset &&
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long localId) &&
                guid == item.guid && localId.ToString(CultureInfo.InvariantCulture) == item.localFileId);
        }
        internal static List<Item> Discover(Folders folders)
        {
            var result = new List<Item>();
            AddFolder(folders.animations, "animation", result);
            AddFolder(folders.props, "prop", result);
            return result.OrderBy(item => item.name, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.path, StringComparer.Ordinal).ThenBy(item => item.id, StringComparer.Ordinal).ToList();
        }
        private static void AddFolder(Folder folder, string type, List<Item> result)
        {
            var root = ResolveFolder(folder);
            if (string.IsNullOrEmpty(root)) return;
            try
            {
                foreach (var guid in AssetDatabase.FindAssets("", new[] { root }).Distinct())
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (AssetDatabase.IsValidFolder(path)) continue;
                    var assets = type == "animation" ? AssetDatabase.LoadAllAssetsAtPath(path).Where(a => a is AnimationClip) :
                        new UnityEngine.Object[] { AssetDatabase.LoadAssetAtPath<GameObject>(path) }.Where(a => a);
                    foreach (var asset in assets)
                    {
                        var identity = Identify(asset);
                        if (result.Any(item => item.type == type && item.guid == identity.guid && item.localFileId == identity.localFileId)) continue;
                        result.Add(new Item { id = identity.guid + ":" + identity.localFileId, guid = identity.guid, localFileId = identity.localFileId,
                            sourceAsset = identity, name = asset.name, path = path, type = type, status = "not-prepared", diagnostic = "" });
                    }
                }
                if (!result.Any(item => item.type == type)) folder.diagnostic = "Nenhum recurso encontrado nesta pasta.";
            }
            catch (Exception ex) { folder.diagnostic = "Falha ao ler pasta: " + ex.Message; }
        }
    }
}
