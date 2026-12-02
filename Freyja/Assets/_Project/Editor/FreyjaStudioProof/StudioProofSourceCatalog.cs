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
        [Serializable] internal sealed class Folders
        {
            public Folder models = new();
            public Folder animations = new();
            public Folder props = new();
            public Folder animationOutput = new();
            public Folder propOutput = new();
        }
        [Serializable] internal sealed class Bone { public string id; public string name; public string semanticId; public string nodePath; }
        [Serializable] internal sealed class TransformData { public float[] localPosition; public float[] localRotation; public float[] localScale; }
        [Serializable] internal sealed class Item
        {
            public string id, guid, localFileId, name, path, type, status, diagnostic, previewPath, hash;
            public Identity sourceAsset, character;
            public string characterName, characterPath;
            public string exportedName, rigSignature;
            public float durationSeconds, heightMeters;
            // Spec 129 (T007): escala da mão relativa à raiz do personagem, medida no modelo preparado (0 = não medida).
            public float handScale, leftHandScale;
            public float preparedScaleFactor = 1f;
            public bool loop, scaleProfileApplied;
            public Bone[] bones;
            public float[] localScale;
            public float[] preparedDimensionsMeters;
            public TransformData baselineTransform;
        }
        [Serializable] internal sealed class Manifest { public int schemaVersion; public string generationId; public float referenceCharacterHeightMeters; public Folders folders; public Item[] items; }

        // Pastas fixas dos templates de ferramenta (spec 120): o Studio não pede mais para escolher pastas.
        internal const string DefaultModelsFolder = "Assets/_Project/Art/Characters/Residents/Moradores060/IvoBatista";
        internal const string DefaultAnimationsFolder = "Assets/_Project/Art/Animations/Tools";
        internal const string DefaultPropsFolder = "Assets/_Project/Art/Props/Tools";

        internal static string SettingsPath => Path.GetFullPath(Path.Combine(Application.dataPath, "../ProjectSettings/FreyjaStudioFolders.json"));
        internal static Folders LoadFolders(string path = null)
        {
            try
            {
                path ??= SettingsPath;
                var result = File.Exists(path)
                    ? JsonUtility.FromJson<Folders>(File.ReadAllText(path)) ?? new Folders()
                    : new Folders();
                result.models ??= new Folder();
                result.animations ??= new Folder();
                result.props ??= new Folder();
                result.animationOutput ??= new Folder();
                result.propOutput ??= new Folder();
                ApplyFixedFolder(result.models, DefaultModelsFolder);
                ApplyFixedFolder(result.animations, DefaultAnimationsFolder);
                ApplyFixedFolder(result.props, DefaultPropsFolder);
                EnsureOutputFolder(result.animationOutput, "Assets/_Project/Studio/Prepared/Animations");
                EnsureOutputFolder(result.propOutput, "Assets/_Project/Studio/Prepared/Props");
                return result;
            }
            catch (Exception ex) { Debug.LogWarning("Configuração de pastas do Studio indisponível: " + ex.Message); return new Folders(); }
        }
        /// <summary>Aponta a origem para a pasta fixa do projeto, ignorando escolhas antigas.</summary>
        private static void ApplyFixedFolder(Folder folder, string fixedPath)
        {
            folder.path = fixedPath;
            folder.guid = AssetDatabase.IsValidFolder(fixedPath) ? AssetDatabase.AssetPathToGUID(fixedPath) : "";
            folder.diagnostic = "";
        }

        private static void EnsureOutputFolder(Folder folder, string defaultPath)
        {
            var isDefault = string.IsNullOrEmpty(folder.path);
            if (isDefault) folder.path = defaultPath;
            else if (!string.IsNullOrEmpty(folder.guid))
            {
                var resolved = AssetDatabase.GUIDToAssetPath(folder.guid);
                if (!string.IsNullOrEmpty(resolved) && AssetDatabase.IsValidFolder(resolved)) folder.path = resolved;
            }
            if (isDefault && !AssetDatabase.IsValidFolder(folder.path)) CreateAssetFolder(folder.path);
            if (!AssetDatabase.IsValidFolder(folder.path))
                throw new InvalidOperationException("Pasta de saída indisponível; selecione novamente: " + folder.path);
            var currentGuid = AssetDatabase.AssetPathToGUID(folder.path);
            if (string.IsNullOrEmpty(currentGuid)) throw new InvalidOperationException("Pasta de saída sem GUID Unity válido: " + folder.path);
            folder.guid = currentGuid;
            folder.diagnostic = "";
        }
        private static void CreateAssetFolder(string assetPath)
        {
            if (!assetPath.StartsWith("Assets/", StringComparison.Ordinal) || assetPath.Contains(".."))
                throw new InvalidOperationException("Pasta de saída precisa estar dentro de Assets.");
            var parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(parent)) throw new InvalidOperationException("Caminho de pasta inválido.");
            if (!AssetDatabase.IsValidFolder(parent)) CreateAssetFolder(parent);
            var name = Path.GetFileName(assetPath);
            if (!AssetDatabase.IsValidFolder(assetPath)) AssetDatabase.CreateFolder(parent, name);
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
            AddFolder(folders.models, "model", result);
            AddFolder(folders.animations, "animation", result);
            AddFolder(folders.props, "prop", result);
            return result.OrderBy(item => item.name, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.path, StringComparer.Ordinal).ThenBy(item => item.id, StringComparer.Ordinal).ToList();
        }
        private static void AddFolder(Folder folder, string type, List<Item> result)
        {
            var root = ResolveFolder(folder);
            if (string.IsNullOrEmpty(root)) return;
            if (type != "animation" && string.Equals(root, "Assets", StringComparison.OrdinalIgnoreCase))
            {
                folder.diagnostic = "A raiz Assets é ampla demais para " + (type == "model" ? "modelos" : "props") + "; selecione uma pasta dedicada.";
                return;
            }
            try
            {
                foreach (var guid in AssetDatabase.FindAssets("", new[] { root }).Distinct())
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (AssetDatabase.IsValidFolder(path)) continue;
                    var assets = type == "animation" ? AssetDatabase.LoadAllAssetsAtPath(path).Where(a => a is AnimationClip && !IsImporterPreviewClip(a)) :
                        new UnityEngine.Object[] { AssetDatabase.LoadAssetAtPath<GameObject>(path) }.Where(a => a);
                    foreach (var asset in assets)
                    {
                        var normalizedPath = path.Replace('\\', '/');
                        if (type == "prop" && IsNonHandheldArtPath(normalizedPath)) continue;
                        if (type == "prop" && IsRiggedCharacter(asset as GameObject)) continue;
                        if (type == "model" && !IsCharacterModel(asset as GameObject)) continue;
                        var identity = Identify(asset);
                        if (result.Any(item => item.type == type && item.guid == identity.guid && item.localFileId == identity.localFileId)) continue;
                        result.Add(new Item { id = identity.guid + ":" + identity.localFileId, guid = identity.guid, localFileId = identity.localFileId,
                            sourceAsset = identity, name = asset.name, path = path, type = type, status = "not-prepared", diagnostic = "" });
                    }
                }
                if (type == "model") RemoveModelSourcesWithPrefab(result);
                if (!result.Any(item => item.type == type)) folder.diagnostic = "Nenhum recurso encontrado nesta pasta.";
            }
            catch (Exception ex) { folder.diagnostic = "Falha ao ler pasta: " + ex.Message; }
        }

        /// <summary>Quando um prefab de personagem foi criado a partir de um FBX da mesma pasta, lista só o prefab.</summary>
        private static void RemoveModelSourcesWithPrefab(List<Item> result)
        {
            var sources = new HashSet<string>(StringComparer.Ordinal);
            foreach (var model in result.Where(item => item.type == "model" && item.path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)))
            {
                foreach (var dependency in AssetDatabase.GetDependencies(model.path, false))
                    if (dependency != model.path && !dependency.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) sources.Add(dependency);
            }
            result.RemoveAll(item => item.type == "model" && sources.Contains(item.path));
        }

        /// <summary>O importador de modelos cria cópias "__preview__" de cada clip só para a janela de prévia do Unity.</summary>
        internal static bool IsImporterPreviewClip(UnityEngine.Object asset) =>
            asset && asset.name.StartsWith("__preview__", StringComparison.Ordinal);

        internal static bool IsRiggedCharacter(GameObject asset)
        {
            if (!asset) return false;
            return asset.GetComponentsInChildren<Animator>(true).Any(animator => animator && animator.isHuman);
        }

        internal static bool IsCharacterModel(GameObject asset)
        {
            return IsRiggedCharacter(asset) && asset.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(renderer => renderer && renderer.sharedMesh);
        }

        private static bool IsNonHandheldArtPath(string path)
        {
            return path.IndexOf("/Art/Environment/", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   path.IndexOf("/Art/Characters/", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   path.IndexOf("/Art/Animations/", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   path.IndexOf("/Art/Shared/", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   path.IndexOf("/Art/Materials/", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
