using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Freyja.SmartObjects;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Editor
{
    internal static class StudioProofSourceCatalog
    {
        [Serializable] internal sealed class Identity { public string guid; public string localFileId; }
        [Serializable] internal sealed class Folder { public string guid = ""; public string path = ""; public string diagnostic = ""; }
        /// <summary>Pasta de animações configurável (spec 130). Várias pastas podem estar ativas ao mesmo tempo.</summary>
        [Serializable] internal sealed class AnimationFolder
        {
            public string path = "", guid = "", label = "", diagnostic = "";
            public bool enabled = true;
        }
        [Serializable] internal sealed class Folders
        {
            public Folder models = new();
            /// <summary>Campo único da spec 120; mantido só para leitura de configurações antigas (migração para animationFolders).</summary>
            public Folder animations = new();
            // null = configuração sem a lista (migração); lista vazia = o usuário desativou/removeu todas.
            public AnimationFolder[] animationFolders;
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
            // Spec 130: metadados do catálogo de animações (opcionais; itens antigos continuam válidos).
            public string package, group, displayName, state;
            public float durationSeconds, heightMeters;
            // Spec 129 (T007): escala da mão relativa à raiz do personagem, medida no modelo preparado (0 = não medida).
            public float handScale, leftHandScale;
            public float preparedScaleFactor = 1f;
            public bool loop, scaleProfileApplied;
            public Bone[] bones;
            public float[] localScale;
            public float[] preparedDimensionsMeters;
            public TransformData baselineTransform;
            // Spec 150: aviso não bloqueante de altura de raiz (clip animação). Vazio = sem aviso; itens antigos continuam válidos.
            public string heightClass, heightWarning;
        }
        [Serializable] internal sealed class Manifest { public int schemaVersion; public string generationId; public float referenceCharacterHeightMeters; public Folders folders; public Item[] items; public InteractionObject[] interactionObjects; }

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
                MigrateAnimationFolders(result);
                ApplyFixedFolder(result.models, DefaultModelsFolder);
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

        internal const string DefaultAnimationLabel = "Projeto · Tools";
        internal const string KevinBasicMotionsFolder = "Assets/ThirdParty/Kevin Iglesias/Human Basic Motions FREE";
        internal const string KevinHumanAnimationsFolder = "Assets/Kevin Iglesias/Human Animations";
        internal const int MaxSuggestedAnimationFolders = 10;

        [Serializable] internal sealed class AnimationFolderSuggestion { public string path = "", label = ""; public int fbxCount; }

        /// <summary>
        /// Migração da configuração (spec 130): sem a lista, ela nasce com a pasta padrão Tools; a pasta única antiga,
        /// se diferente, entra depois. Com a lista, só completa rótulos vazios. Modelos e props não passam por aqui.
        /// </summary>
        internal static void MigrateAnimationFolders(Folders folders)
        {
            if (folders.animationFolders != null)
            {
                foreach (var entry in folders.animationFolders)
                {
                    if (entry == null) continue;
                    entry.path ??= ""; entry.guid ??= ""; entry.label ??= ""; entry.diagnostic ??= "";
                    if (string.IsNullOrEmpty(entry.label)) entry.label = DefaultLabelFor(entry.path);
                }
                folders.animationFolders = folders.animationFolders.Where(entry => entry != null).ToArray();
                return;
            }
            var list = new List<AnimationFolder> { CreateAnimationFolder(DefaultAnimationsFolder, DefaultAnimationLabel) };
            var legacy = folders.animations?.path ?? "";
            if (legacy.Length > 0 && !string.Equals(legacy, DefaultAnimationsFolder, StringComparison.Ordinal))
                list.Add(CreateAnimationFolder(legacy, DefaultLabelFor(legacy)));
            folders.animationFolders = list.ToArray();
        }

        internal static AnimationFolder CreateAnimationFolder(string path, string label = null)
        {
            var valid = !string.IsNullOrEmpty(path) && AssetDatabase.IsValidFolder(path);
            return new AnimationFolder
            {
                path = path ?? "", label = string.IsNullOrEmpty(label) ? DefaultLabelFor(path) : label, enabled = true,
                guid = valid ? AssetDatabase.AssetPathToGUID(path) : "",
                diagnostic = valid ? "" : "Pasta não encontrada."
            };
        }

        [Serializable] internal sealed class AnimationFolderRequestEntry { public string path = "", label = ""; public bool enabled = true; }

        /// <summary>Valida a lista pedida pelo Studio: só pastas dentro de Assets, sem raiz e sem duplicatas. Lança ArgumentException (pedido recusado).</summary>
        internal static List<AnimationFolderRequestEntry> ValidateAnimationFolderRequest(IEnumerable<AnimationFolderRequestEntry> entries)
        {
            var result = new List<AnimationFolderRequestEntry>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in entries)
            {
                var path = (entry?.path ?? "").Trim().Replace('\\', '/').TrimEnd('/');
                if (path.Length == 0) throw new ArgumentException("Pasta de animação vazia.");
                if (!path.StartsWith("Assets/", StringComparison.Ordinal) || path.Contains("..")) throw new ArgumentException("A pasta de animação precisa estar dentro de Assets: " + path);
                if (path == "Assets") throw new ArgumentException("A raiz Assets é ampla demais para animações; escolha uma pasta dedicada.");
                if (!seen.Add(path)) continue;
                result.Add(new AnimationFolderRequestEntry { path = path, label = (entry.label ?? "").Trim(), enabled = entry.enabled });
            }
            return result;
        }

        internal static string PreviewsRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tools/FreyjaStudioProof/previews"));

        /// <summary>Pastas como ficaram no último catálogo publicado (com guid e diagnóstico); null se não há catálogo.</summary>
        internal static AnimationFolder[] ReadPublishedAnimationFolders()
        {
            var path = Path.Combine(PreviewsRoot, "source-catalog.json");
            if (!File.Exists(path)) return null;
            try { return JsonUtility.FromJson<Manifest>(File.ReadAllText(path))?.folders?.animationFolders; }
            catch (Exception ex) { Debug.LogWarning("Pastas do catálogo indisponíveis: " + ex.Message); return null; }
        }

        /// <summary>Rótulo de pacote padrão: conhecidos têm nome amigável; o resto usa o nome da pasta.</summary>
        internal static string DefaultLabelFor(string path)
        {
            var normalized = (path ?? "").Replace('\\', '/').TrimEnd('/');
            if (string.Equals(normalized, DefaultAnimationsFolder, StringComparison.Ordinal)) return DefaultAnimationLabel;
            if (string.Equals(normalized, KevinBasicMotionsFolder, StringComparison.Ordinal)) return "Kevin Iglesias · Basic Motions";
            if (string.Equals(normalized, KevinHumanAnimationsFolder, StringComparison.Ordinal)) return "Kevin Iglesias · Human Animations";
            var slash = normalized.LastIndexOf('/');
            return slash >= 0 ? normalized.Substring(slash + 1) : normalized;
        }

        /// <summary>
        /// Nome de exibição limpo (spec 130): "HumanF@Fishing01 - Begin" → "Fishing 01 · Begin"; "Human@Idle01-Idle02" → "Idle 01 · Idle 02".
        /// O id e o nome original não mudam.
        /// </summary>
        internal static string DisplayNameOf(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            var text = raw;
            var at = text.IndexOf('@');
            if (at >= 0 && at < text.Length - 1) text = text.Substring(at + 1);
            text = text.Replace('_', ' ');
            text = System.Text.RegularExpressions.Regex.Replace(text, @"\s+-\s+|-", " · ");
            text = System.Text.RegularExpressions.Regex.Replace(text, @"(?<=[A-Za-z])(?=[0-9])|(?<=[0-9])(?=[A-Za-z])|(?<=[a-z])(?=[A-Z])", " ");
            text = System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ").Trim();
            return text.Length > 0 ? text : raw;
        }

        /// <summary>Grupo = pasta relativa à raiz configurada (ex.: "Animations/Female/Work/Fishing"); vazio se o clipe estiver na raiz.</summary>
        internal static string GroupOf(string root, string assetPath)
        {
            var directory = (Path.GetDirectoryName(assetPath) ?? "").Replace('\\', '/');
            if (string.Equals(directory, root, StringComparison.Ordinal)) return "";
            return directory.StartsWith(root + "/", StringComparison.Ordinal) ? directory.Substring(root.Length + 1) : directory;
        }

        /// <summary>Um clipe é humanoide quando o clipe e, se houver, a importação do FBX declaram rig humanoide.</summary>
        internal static bool IsHumanoidClip(AnimationClip clip, string assetPath)
        {
            if (!clip || !clip.isHumanMotion) return false;
            if (assetPath != null && assetPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
            {
                var importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
                if (importer && importer.animationType != ModelImporterAnimationType.Human) return false;
            }
            return true;
        }

        /// <summary>Clipes já preparados (previews existentes) por id, lidos do último catálogo publicado.</summary>
        internal static Dictionary<string, StudioProofSourceCatalog.Item> ReadPreparedAnimations()
        {
            var result = new Dictionary<string, Item>(StringComparer.Ordinal);
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tools/FreyjaStudioProof/previews/source-catalog.json"));
            if (!File.Exists(path)) return result;
            try
            {
                var previous = JsonUtility.FromJson<Manifest>(File.ReadAllText(path));
                var root = Path.GetDirectoryName(path);
                foreach (var entry in previous?.items ?? Array.Empty<Item>())
                {
                    if (entry == null || entry.type != "animation" || string.IsNullOrEmpty(entry.previewPath)) continue;
                    if (!File.Exists(Path.Combine(root, entry.previewPath))) continue;
                    result[entry.id] = entry;
                }
            }
            catch (Exception ex) { Debug.LogWarning("Catálogo anterior de animações indisponível: " + ex.Message); }
            return result;
        }

        /// <summary>Varre todas as pastas de animação ativas: expande FBX em clipes e dedupe por GUID+fileID.</summary>
        internal static void AddAnimationFolders(AnimationFolder[] folders, List<Item> result)
        {
            if (folders == null) return;
            var prepared = ReadPreparedAnimations();
            var seen = new HashSet<string>(result.Where(item => item.type == "animation").Select(item => item.id), StringComparer.Ordinal);
            foreach (var entry in folders)
            {
                if (entry == null) continue;
                if (!entry.enabled) { entry.diagnostic = "Pasta desativada."; continue; }
                var root = ResolveAnimationFolder(entry);
                if (string.IsNullOrEmpty(root)) continue;
                var label = string.IsNullOrEmpty(entry.label) ? DefaultLabelFor(root) : entry.label;
                var fbxCount = 0; var fbxWithoutClip = 0; var clipCount = 0; var previewCount = 0; var duplicates = 0; var added = 0;
                try
                {
                    foreach (var guid in AssetDatabase.FindAssets("", new[] { root }).Distinct())
                    {
                        var path = AssetDatabase.GUIDToAssetPath(guid);
                        if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) continue;
                        var main = AssetDatabase.GetMainAssetTypeAtPath(path);
                        var isFbx = path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) && main == typeof(GameObject);
                        if (!isFbx && main != typeof(AnimationClip)) continue;
                        var clipsHere = 0;
                        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                        {
                            if (asset is not AnimationClip clip) continue;
                            if (IsImporterPreviewClip(clip)) { previewCount++; continue; }
                            clipsHere++;
                            var identity = Identify(clip);
                            var id = identity.guid + ":" + identity.localFileId;
                            if (!seen.Add(id)) { duplicates++; continue; }
                            var item = CreateAnimationItem(clip, identity, id, path, root, label);
                            if (prepared.TryGetValue(id, out var previous) && item.state == "not-prepared")
                            {
                                item.status = "ready"; item.state = "ready"; item.previewPath = previous.previewPath; item.hash = previous.hash;
                            }
                            result.Add(item);
                            added++;
                        }
                        if (isFbx) { fbxCount++; if (clipsHere == 0) fbxWithoutClip++; }
                        clipCount += clipsHere;
                    }
                    entry.diagnostic = added == 0 && clipCount == 0 && previewCount == 0
                        ? "Nenhum clipe encontrado nesta pasta."
                        : $"{fbxCount} FBX ({fbxWithoutClip} sem clipe, ignorados); {clipCount} clipes; {previewCount} de prévia do importador ignorados; {duplicates} duplicados ignorados.";
                }
                catch (Exception ex) { entry.diagnostic = "Falha ao ler pasta: " + ex.Message; }
            }
        }

        private static Item CreateAnimationItem(AnimationClip clip, Identity identity, string id, string path, string root, string label)
        {
            var item = new Item
            {
                id = id, guid = identity.guid, localFileId = identity.localFileId, sourceAsset = identity,
                name = clip.name, path = path, type = "animation", status = "not-prepared", diagnostic = "",
                package = label, group = GroupOf(root, path), displayName = DisplayNameOf(clip.name),
                durationSeconds = clip.length, loop = AnimationUtility.GetAnimationClipSettings(clip).loopTime, state = "not-prepared"
            };
            if (!IsHumanoidClip(clip, path))
            {
                item.state = "incompatible";
                item.diagnostic = "Clipe não humanoide: o Studio só usa animações de rig humanoide.";
            }
            else if (clip.length <= 0f)
            {
                item.state = "ignored";
                item.diagnostic = "Clipe sem duração.";
            }
            return item;
        }

        private static string ResolveAnimationFolder(AnimationFolder entry)
        {
            var path = !string.IsNullOrEmpty(entry.guid) ? AssetDatabase.GUIDToAssetPath(entry.guid) : "";
            if (string.IsNullOrEmpty(path) || !AssetDatabase.IsValidFolder(path))
                path = !string.IsNullOrEmpty(entry.path) && AssetDatabase.IsValidFolder(entry.path) ? entry.path : "";
            if (string.IsNullOrEmpty(path))
            {
                entry.diagnostic = "Pasta indisponível ou movida: " + entry.path + ". Selecione novamente.";
                return "";
            }
            if (string.Equals(path, "Assets", StringComparison.Ordinal))
            {
                entry.diagnostic = "A raiz Assets é ampla demais para animações; selecione uma pasta dedicada.";
                return "";
            }
            entry.path = path;
            entry.guid = AssetDatabase.AssetPathToGUID(path);
            return path;
        }

        /// <summary>Sugestões (nunca aplicadas sem confirmação): pacotes Kevin Iglesias conhecidos e pastas fora de _Project com FBX humanoide (varredura rasa).</summary>
        internal static List<AnimationFolderSuggestion> SuggestAnimationFolders(AnimationFolder[] current)
        {
            var active = (current ?? Array.Empty<AnimationFolder>()).Where(entry => entry != null && entry.enabled)
                .Select(entry => entry.path ?? "").ToList();
            var suggestions = new List<AnimationFolderSuggestion>();
            bool Covered(string dir) => active.Any(p => p.Length > 0 && (dir == p || dir.StartsWith(p + "/", StringComparison.Ordinal))) ||
                suggestions.Any(s => dir == s.path || dir.StartsWith(s.path + "/", StringComparison.Ordinal));
            foreach (var known in new[] { KevinBasicMotionsFolder, KevinHumanAnimationsFolder })
            {
                if (!AssetDatabase.IsValidFolder(known) || Covered(known)) continue;
                suggestions.Add(new AnimationFolderSuggestion { path = known, label = DefaultLabelFor(known), fbxCount = CountHumanoidFbx(known) });
            }
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var guid in AssetDatabase.FindAssets("t:Model"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) || !path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;
                if (path.StartsWith("Assets/_Project/", StringComparison.Ordinal)) continue;
                var directory = (Path.GetDirectoryName(path) ?? "").Replace('\\', '/');
                if (Covered(directory)) continue;
                if (!(AssetImporter.GetAtPath(path) is ModelImporter importer) || importer.animationType != ModelImporterAnimationType.Human) continue;
                counts[directory] = counts.TryGetValue(directory, out var n) ? n + 1 : 1;
            }
            foreach (var pair in counts.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key, StringComparer.Ordinal))
            {
                if (suggestions.Count >= MaxSuggestedAnimationFolders) break;
                if (Covered(pair.Key)) continue;
                suggestions.Add(new AnimationFolderSuggestion { path = pair.Key, label = DefaultLabelFor(pair.Key), fbxCount = pair.Value });
            }
            return suggestions;
        }

        private static int CountHumanoidFbx(string folder)
        {
            return AssetDatabase.FindAssets("t:Model", new[] { folder }).Select(guid => AssetDatabase.GUIDToAssetPath(guid))
                .Count(path => path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) &&
                    AssetImporter.GetAtPath(path) is ModelImporter importer && importer.animationType == ModelImporterAnimationType.Human);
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
            // Compatibilidade com leitores antigos: o campo único passa a espelhar a primeira pasta da lista.
            var first = folders.animationFolders?.FirstOrDefault(entry => entry != null && entry.enabled);
            if (first != null) folders.animations = new Folder { guid = first.guid, path = first.path, diagnostic = "" };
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
            AddAnimationFolders(folders.animationFolders, result);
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

        // Spec 132 (T005): objetos interativos para o Studio (referencial local e geometria de preview; sem malha no runtime).
        // Seleção fixa e estreita. O cais é objeto de cena, sem prefab, e não entra aqui.
        // Os provisórios da pasta SmartObjectsStudio entram sozinhos: criar o prefab basta.
        private const string StudioSmartObjectsFolder = "Assets/_Project/Prefabs/SmartObjectsStudio";

        internal static readonly string[] InteractionPrefabPaths = new[]
        {
            "Assets/_Project/Prefabs/SmartObjects085/BenchProvisional.prefab",
            "Assets/_Project/Art/Environment/CollectWater/StoneWell_CollectWater.prefab",
        }.Concat(Directory.Exists(StudioSmartObjectsFolder)
            ? Directory.GetFiles(StudioSmartObjectsFolder, "*.prefab").Select(path => path.Replace('\\', '/'))
            : new string[0]).ToArray();
        private const float UniformScaleTolerance = 1e-5f;

        /// <summary>Pose local ao SmartObject: posição e quaternion, +Z frente.</summary>
        [Serializable] internal sealed class InteractionPose { public float[] position; public float[] rotation; }
        [Serializable] internal sealed class InteractionSlotEntry { public string slotId; public string[] activityIds; public InteractionPose approach; public InteractionPose pose; }
        [Serializable] internal sealed class InteractionBounds { public float[] center; public float[] size; }
        /// <summary>
        /// Visual de preview (spec 133, T005b): glb servível ao Studio ou null com reason; assetPath é a origem do mesh no projeto.
        /// localPosition/localRotation: transform do visual em relação ao root do SmartObject, convenção Unity (+Z frente).
        /// </summary>
        [Serializable] internal sealed class InteractionVisual
        {
            public string glb, assetPath, reason;
            public float[] localPosition, localRotation;
        }
        /// <summary>status: ok | unsupported (escala do root fora de uniforme positiva, com reason) | failed (prefab ausente ou sem SmartObject).</summary>
        [Serializable] internal sealed class InteractionObject
        {
            public string prefabGuid = "", fileId = "", displayPath = "", name = "", status = "", reason = "", objectId = "", regionId = "";
            public float[] scale;
            public InteractionBounds bounds;
            public InteractionVisual visual;
            public InteractionSlotEntry[] slots = Array.Empty<InteractionSlotEntry>();
        }

        /// <summary>
        /// Lê os SmartObjects dos prefabs pedidos direto do asset, sem instanciar: uma instância ativa registraria o ID
        /// no SmartObjectRegistry e conflitaria com o objeto da cena. Ordem determinística por caminho e fileID.
        /// </summary>
        internal static InteractionObject[] ReadInteractionObjects(IEnumerable<string> prefabPaths = null)
        {
            var result = new List<InteractionObject>();
            foreach (var path in (prefabPaths ?? InteractionPrefabPaths).Distinct(StringComparer.Ordinal))
            {
                var guid = AssetDatabase.AssetPathToGUID(path);
                var asset = string.IsNullOrEmpty(guid) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!asset) { result.Add(FailedInteraction(guid, path, "", "Prefab não encontrado.")); continue; }
                var components = asset.GetComponentsInChildren<SmartObject>(true);
                if (components.Length == 0) { result.Add(FailedInteraction(guid, path, "", "Prefab sem SmartObject.")); continue; }
                foreach (var smartObject in components)
                {
                    try
                    {
                        var identity = Identify(smartObject);
                        result.Add(DescribeSmartObject(smartObject, path, identity.guid, identity.localFileId));
                    }
                    catch (Exception ex) { result.Add(FailedInteraction(guid, path, "", ex.Message)); }
                }
            }
            return result.OrderBy(item => item.displayPath, StringComparer.Ordinal).ThenBy(item => item.fileId, StringComparer.Ordinal).ToArray();
        }

        /// <summary>Descreve um SmartObject no referencial do próprio root (posição e quaternion locais; escala do root).</summary>
        internal static InteractionObject DescribeSmartObject(SmartObject smartObject, string displayPath, string prefabGuid, string fileId)
        {
            var root = smartObject.transform;
            var scale = root.localScale;
            var item = new InteractionObject
            {
                prefabGuid = prefabGuid ?? "", fileId = fileId ?? "", displayPath = displayPath ?? "", name = root.name,
                objectId = smartObject.ObjectId ?? "", regionId = smartObject.RegionId ?? "",
                scale = new[] { scale.x, scale.y, scale.z }, status = "ok",
            };
            if (!IsUniformPositive(scale, out var scaleReason))
            {
                item.status = "unsupported";
                item.reason = scaleReason;
                return item;
            }
            item.bounds = MeasureRendererBounds(root);
            item.visual = DescribeVisual(smartObject);
            item.slots = smartObject.Slots.Where(slot => slot != null).Select(slot => DescribeSlot(slot, root)).ToArray();
            return item;
        }

        /// <summary>
        /// Visual do objeto (spec 133, T005b). O preview do Studio só lê GLB: origem GLB sai como glb; origem não-GLB (ex.: FBX)
        /// sai com glb relativo a previews/ quando o GLB exportado existe (StudioProofInteractionVisuals), senão glb null e o motivo.
        /// Null quando o SmartObject não tem malha. Pose no referencial do root, como os slots.
        /// </summary>
        internal static InteractionVisual DescribeVisual(SmartObject smartObject, string previewRoot = null)
        {
            Transform root = smartObject.transform;
            Transform visual = FindVisualRoot(smartObject);
            if (visual == null) return null;
            GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(visual.gameObject);
            string assetPath = source != null ? AssetDatabase.GetAssetPath(source) : "";
            string glb = null;
            string reason = null;
            if (assetPath.EndsWith(".glb", StringComparison.OrdinalIgnoreCase)) glb = assetPath;
            else if (assetPath.Length == 0) reason = "Visual sem asset de origem; sem GLB para o preview.";
            else
            {
                string exported = StudioProofInteractionVisuals.GlbRelativePath(assetPath);
                if (File.Exists(Path.Combine(previewRoot ?? PreviewsRoot, exported))) glb = exported;
                else reason = "Origem " + Path.GetExtension(assetPath).TrimStart('.').ToUpperInvariant() + " sem GLB exportado; o preview do Studio só lê GLB.";
            }
            InteractionPose pose = DescribeLocalPose(visual, root);
            return new InteractionVisual
            {
                glb = glb,
                assetPath = assetPath,
                reason = reason,
                localPosition = pose?.position,
                localRotation = pose?.rotation,
            };
        }

        /// <summary>O próprio root quando ele tem malha; senão o primeiro filho direto com malha que não seja ponto de slot.</summary>
        internal static Transform FindVisualRoot(SmartObject smartObject)
        {
            Transform root = smartObject.transform;
            if (root.GetComponent<Renderer>() != null) return root;
            var points = new HashSet<Transform>();
            foreach (InteractionSlot slot in smartObject.Slots)
            {
                if (slot == null) continue;
                points.Add(slot.Approach);
                points.Add(slot.Pose);
            }
            foreach (Transform child in root)
                if (!points.Contains(child) && child.GetComponentInChildren<Renderer>(true) != null) return child;
            return null;
        }

        private static InteractionObject FailedInteraction(string guid, string path, string fileId, string reason) =>
            new InteractionObject { prefabGuid = guid ?? "", fileId = fileId, displayPath = path, status = "failed", reason = reason };

        private static InteractionSlotEntry DescribeSlot(InteractionSlot slot, Transform root) => new InteractionSlotEntry
        {
            slotId = slot.SlotId ?? "",
            activityIds = slot.ActivityIds.Where(id => !string.IsNullOrWhiteSpace(id)).Select(id => id.Trim()).ToArray(),
            approach = DescribeLocalPose(slot.Approach, root),
            pose = DescribeLocalPose(slot.Pose, root),
        };

        /// <summary>Pose do alvo no referencial do root; null se o alvo não estiver sob o root.</summary>
        private static InteractionPose DescribeLocalPose(Transform target, Transform root)
        {
            if (!target || !IsUnder(target, root)) return null;
            var position = PointToRoot(target, root, Vector3.zero);
            var rotation = RotationToRoot(target, root);
            return new InteractionPose
            {
                position = new[] { position.x, position.y, position.z },
                rotation = new[] { rotation.x, rotation.y, rotation.z, rotation.w },
            };
        }

        private static bool IsUnder(Transform target, Transform root)
        {
            for (var a = target; a != null; a = a.parent) if (a == root) return true;
            return false;
        }

        /// <summary>Leva um ponto do referencial de `from` ao do `root`, pela cadeia de pais. Não aplica o TRS do próprio root.</summary>
        private static Vector3 PointToRoot(Transform from, Transform root, Vector3 point)
        {
            for (var a = from; a != null && a != root; a = a.parent)
                point = a.localPosition + a.localRotation * Vector3.Scale(a.localScale, point);
            return point;
        }

        private static Quaternion RotationToRoot(Transform from, Transform root)
        {
            var q = Quaternion.identity;
            for (var a = from; a != null && a != root; a = a.parent) q = a.localRotation * q;
            return q;
        }

        /// <summary>Caixa (centro/tamanho) das malhas sob o root, no referencial do root. Null se não houver malha.</summary>
        private static InteractionBounds MeasureRendererBounds(Transform root)
        {
            var min = Vector3.positiveInfinity;
            var max = Vector3.negativeInfinity;
            var meshes = 0;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Mesh mesh = null;
                if (renderer is SkinnedMeshRenderer skinned) mesh = skinned.sharedMesh;
                else
                {
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (filter) mesh = filter.sharedMesh;
                }
                if (!mesh) continue;
                meshes++;
                var bounds = mesh.bounds;
                for (var corner = 0; corner < 8; corner++)
                {
                    var local = new Vector3(
                        (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                        (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                        (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
                    var point = PointToRoot(renderer.transform, root, local);
                    min = Vector3.Min(min, point);
                    max = Vector3.Max(max, point);
                }
            }
            if (meshes == 0) return null;
            var center = (min + max) * 0.5f;
            var size = max - min;
            return new InteractionBounds
            {
                center = new[] { center.x, center.y, center.z },
                size = new[] { size.x, size.y, size.z },
            };
        }

        private static bool IsUniformPositive(Vector3 scale, out string reason)
        {
            reason = "";
            if (scale.x <= 0f || scale.y <= 0f || scale.z <= 0f)
            {
                reason = "Escala zero ou negativa; o referencial exige escala uniforme positiva.";
                return false;
            }
            var max = Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
            var min = Mathf.Min(scale.x, Mathf.Min(scale.y, scale.z));
            if (max - min > UniformScaleTolerance * max)
            {
                reason = string.Format(CultureInfo.InvariantCulture, "Escala não uniforme ({0:0.###}, {1:0.###}, {2:0.###}); só escala uniforme é suportada.", scale.x, scale.y, scale.z);
                return false;
            }
            return true;
        }
    }
}
