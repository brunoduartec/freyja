using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Freyja.Studio.ToolUse;
using UnityEngine.SceneManagement;
using UnityGLTF;

namespace Freyja.StudioProof.Editor
{
    internal sealed class StudioProofExporter : EditorWindow
    {
        private const string IvoPath = "Assets/_Project/Art/Characters/Residents/Moradores060/IvoBatista/IvoBatista.prefab";
        private const string BucketPath = "Assets/_Project/Art/Props/Tools/WaterBucket.prefab";
        private const string FishingRodPath = "Assets/_Project/Art/Props/Tools/FishingRod.prefab";
        private const string FishingLoopPath = "Assets/Kevin Iglesias/Human Animations/Animations/Female/Work/Fishing/HumanF@Fishing01 - Loop.fbx";
        private const float DimensionColumnWidth = 148f;

        [SerializeField] private GameObject characterPrefab;
        [SerializeField] private GameObject bucketPrefab;
        [SerializeField] private GameObject fishingRodPrefab;
        [SerializeField] private AnimationClip fishingLoopClip;
        [SerializeField] private AnimationClip firstClip;
        [SerializeField] private AnimationClip secondClip;
        [SerializeField] private GameObject extraScaleProp;

        private readonly StudioProofPropScaleProfiles scaleProfiles = new StudioProofPropScaleProfiles();
        private readonly Dictionary<StudioProofPropScaleProfiles.AssetIdentity, float> draftFactors = new();
        private readonly Dictionary<(GameObject, bool), (Vector3 Size, string Error)> measurements = new();
        private Vector2 scrollPosition;
        private string profileError;
        private string scaleMessage;
        private MessageType scaleMessageType;
        private StudioProofSourceCatalog.Folders sourceFolders;
        private List<StudioProofSourceCatalog.Item> sourceItems = new();
        private readonly HashSet<string> selectedSources = new();
        private string sourceMessage;
        [NonSerialized] private GameObject preparationCharacter;

        [MenuItem("Freyja/Studio Proof/Export sample")]
        private static void Open() => GetWindow<StudioProofExporter>("Studio Proof Export");

        private void OnEnable()
        {
            characterPrefab ??= AssetDatabase.LoadAssetAtPath<GameObject>(IvoPath);
            bucketPrefab ??= AssetDatabase.LoadAssetAtPath<GameObject>(BucketPath);
            fishingRodPrefab ??= AssetDatabase.LoadAssetAtPath<GameObject>(FishingRodPath);
            fishingLoopClip ??= AssetDatabase.LoadAssetAtPath<AnimationClip>(FishingLoopPath);
            minSize = new Vector2(780, 380);
            RefreshScaleTable();
            sourceFolders = StudioProofSourceCatalog.LoadFolders();
            RefreshSources();
            EditorApplication.projectChanged += RefreshScaleTable;
        }

        private void OnDisable() => EditorApplication.projectChanged -= RefreshScaleTable;

        private void RefreshScaleTable()
        {
            measurements.Clear();
            scaleProfiles.TryLoad(out profileError);
            Repaint();
        }

        private void OnGUI()
        {
            using var scroll = new EditorGUILayout.ScrollViewScope(scrollPosition);
            scrollPosition = scroll.scrollPosition;
            EditorGUILayout.HelpBox("Exports a temporary Ivo instance with the two explicitly selected animation clips, plus the bucket as a separate GLB. No scene or source asset is modified.", MessageType.Info);
            characterPrefab = (GameObject)EditorGUILayout.ObjectField("Ivo prefab", characterPrefab, typeof(GameObject), false);
            bucketPrefab = (GameObject)EditorGUILayout.ObjectField("Bucket prefab", bucketPrefab, typeof(GameObject), false);
            fishingRodPrefab = (GameObject)EditorGUILayout.ObjectField("Fishing rod prefab", fishingRodPrefab, typeof(GameObject), false);
            fishingLoopClip = (AnimationClip)EditorGUILayout.ObjectField("Fishing loop clip", fishingLoopClip, typeof(AnimationClip), false);
            if (!fishingRodPrefab || !fishingLoopClip)
            {
                var missing = new System.Collections.Generic.List<string>();
                if (!fishingRodPrefab) missing.Add(FishingRodPath);
                if (!fishingLoopClip) missing.Add(FishingLoopPath);
                EditorGUILayout.HelpBox("Fish sample cannot be exported. Missing reference(s):\n" + string.Join("\n", missing), MessageType.Error);
            }
            firstClip = (AnimationClip)EditorGUILayout.ObjectField("Clip 1", firstClip, typeof(AnimationClip), false);
            secondClip = (AnimationClip)EditorGUILayout.ObjectField("Clip 2", secondClip, typeof(AnimationClip), false);

            using (new EditorGUI.DisabledScope(!characterPrefab || !bucketPrefab || !firstClip || !secondClip))
            {
                if (GUILayout.Button("Export GLB and manifest"))
                {
                    try
                    {
                        Export();
                        EditorUtility.DisplayDialog("Studio Proof", "Water sample exported. Existing manifest path is preserved.", "OK");
                    }
                    catch (Exception exception)
                    {
                        Debug.LogException(exception);
                        EditorUtility.DisplayDialog("Studio Proof export failed", exception.Message, "OK");
                    }
                }
            }

            using (new EditorGUI.DisabledScope(!characterPrefab || !fishingRodPrefab || !fishingLoopClip))
            {
                if (GUILayout.Button("Export catalog (water + animated fish)"))
                {
                    try
                    {
                        ExportCatalog();
                        EditorUtility.DisplayDialog("Studio Proof", "Catalog exported with the animated fishing sample.", "OK");
                    }
                    catch (Exception exception)
                    {
                        Debug.LogException(exception);
                        EditorUtility.DisplayDialog("Studio Proof catalog export failed", exception.Message, "OK");
                    }
                }
            }

            DrawSourceCatalog();
            DrawScaleTable();
        }

        private void RefreshSources()
        {
            sourceItems = StudioProofSourceCatalog.Discover(sourceFolders);
            Repaint();
        }

        internal static void RefreshPublishedSourceCatalog()
        {
            var window = Resources.FindObjectsOfTypeAll<StudioProofExporter>().FirstOrDefault();
            var temporary = !window;
            if (!window) window = CreateInstance<StudioProofExporter>();
            try
            {
                window.sourceFolders = StudioProofSourceCatalog.LoadFolders();
                window.RefreshSources();
                window.PublishSources(prepareSelected: false);
            }
            finally { if (temporary) DestroyImmediate(window); }
        }

        internal static List<StudioProofSourceCatalog.Item> PrepareSelectedSources(
            IEnumerable<StudioProofSourceCatalog.Item> requested, GameObject character = null)
        {
            var requestedItems = requested?.ToList() ?? new List<StudioProofSourceCatalog.Item>();
            if (requestedItems.Count == 0) throw new InvalidOperationException("Nenhum recurso foi solicitado.");
            var window = Resources.FindObjectsOfTypeAll<StudioProofExporter>().FirstOrDefault();
            var temporary = !window;
            if (!window) window = CreateInstance<StudioProofExporter>();
            try
            {
                window.sourceFolders = StudioProofSourceCatalog.LoadFolders();
                window.RefreshSources();
                window.selectedSources.Clear();
                foreach (var item in requestedItems) window.selectedSources.Add(item.id);
                window.preparationCharacter = character;
                window.PublishSources(prepareSelected: true);
                return window.sourceItems.Where(item => requestedItems.Any(requestedItem =>
                    requestedItem.id == item.id && requestedItem.type == item.type)).ToList();
            }
            finally
            {
                window.preparationCharacter = null;
                if (temporary) DestroyImmediate(window);
            }
        }

        /// <summary>
        /// Prepara um lote de clipes de animação (spec 130). Uma varredura, depois blocos de 5 clipes; cada bloco publica o catálogo.
        /// <paramref name="onClip"/> recebe (id, ok, motivo) por clipe; <paramref name="cancelRequested"/> é checado antes de cada clipe.
        /// </summary>
        internal static void PrepareAnimationBatch(IList<string> ids, string characterId, Func<bool> cancelRequested,
            Action<string, bool, string> onClip, int chunkSize = 5)
        {
            var window = Resources.FindObjectsOfTypeAll<StudioProofExporter>().FirstOrDefault();
            var temporary = !window;
            if (!window) window = CreateInstance<StudioProofExporter>();
            try
            {
                window.sourceFolders = StudioProofSourceCatalog.LoadFolders();
                window.RefreshSources();
                var discovered = window.sourceItems;
                if (string.IsNullOrEmpty(characterId))
                    characterId = discovered.FirstOrDefault(item => item.type == "model" && item.status == "ready")?.id ?? discovered.FirstOrDefault(item => item.type == "model")?.id;
                var character = ResolvePreparationCharacter(characterId, discovered);
                var pending = new List<string>();
                foreach (var id in ids.Distinct(StringComparer.Ordinal))
                {
                    var item = discovered.FirstOrDefault(candidate => candidate.type == "animation" && candidate.id == id);
                    if (item == null) onClip(id, false, "Clipe ausente, fora das pastas ativas ou de categoria incompatível.");
                    else if (item.state == "incompatible" || item.state == "ignored") onClip(id, false, item.diagnostic);
                    else pending.Add(id);
                }
                window.preparationCharacter = character;
                for (var offset = 0; offset < pending.Count; offset += chunkSize)
                {
                    if (cancelRequested != null && cancelRequested()) break;
                    var chunk = pending.Skip(offset).Take(chunkSize).ToList();
                    window.selectedSources.Clear();
                    foreach (var id in chunk) window.selectedSources.Add(id);
                    window.PublishSources(prepareSelected: true, cancelRequested: cancelRequested, onItemPrepared: item =>
                    {
                        if (item.type != "animation" || !chunk.Contains(item.id)) return;
                        onClip(item.id, item.status == "ready", item.status == "ready" ? null : item.diagnostic);
                    });
                }
            }
            finally
            {
                window.preparationCharacter = null;
                window.selectedSources.Clear();
                if (temporary) DestroyImmediate(window);
            }
        }

        internal static GameObject ResolvePreparationCharacter(string characterId, IEnumerable<StudioProofSourceCatalog.Item> discovered)
        {
            if (string.IsNullOrEmpty(characterId)) return null;
            var model = discovered?.FirstOrDefault(item => item.type == "model" && item.id == characterId);
            var asset = model != null ? StudioProofSourceCatalog.Resolve(model) as GameObject : null;
            if (!asset)
            {
                var sample = AssetDatabase.LoadAssetAtPath<GameObject>(IvoPath);
                if (sample && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sample, out string guid, out long localId) &&
                    string.Equals(guid + ":" + localId.ToString(System.Globalization.CultureInfo.InvariantCulture), characterId, StringComparison.OrdinalIgnoreCase))
                    asset = sample;
            }
            if (!asset) throw new InvalidOperationException("O modelo escolhido não está na pasta de modelos; atualize a biblioteca.");
            if (!StudioProofSourceCatalog.IsRiggedCharacter(asset)) throw new InvalidOperationException("O modelo escolhido não possui rig humanoide.");
            return asset;
        }

        private void DrawSourceCatalog()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Pastas do Studio", EditorStyles.boldLabel);
            DrawFolder("Modelos", sourceFolders.models);
            EditorGUILayout.LabelField("Pastas de animação (spec 130)", EditorStyles.boldLabel);
            foreach (var entry in sourceFolders.animationFolders ?? Array.Empty<StudioProofSourceCatalog.AnimationFolder>())
                EditorGUILayout.LabelField(entry.label + (entry.enabled ? "" : " (desativada)"), string.IsNullOrEmpty(entry.diagnostic) ? entry.path : entry.path + " — " + entry.diagnostic);
            DrawFolder("Props", sourceFolders.props);
            EditorGUILayout.LabelField("Destinos dos catálogos preparados", EditorStyles.boldLabel);
            DrawFolder("Saída de animações", sourceFolders.animationOutput);
            DrawFolder("Saída de props", sourceFolders.propOutput);
            if (GUILayout.Button("Atualizar lista")) RefreshSources();
            foreach (var item in sourceItems)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    var selected = selectedSources.Contains(item.id);
                    var next = EditorGUILayout.Toggle(selected, GUILayout.Width(18));
                    if (next) selectedSources.Add(item.id); else selectedSources.Remove(item.id);
                    EditorGUILayout.LabelField($"{item.name} — {item.path} ({item.type})");
                }
            }
            if (sourceItems.Count == 0) EditorGUILayout.HelpBox("Nenhum recurso encontrado nas pastas selecionadas.", MessageType.Info);
            using (new EditorGUI.DisabledScope(!characterPrefab || selectedSources.Count == 0))
            {
                if (GUILayout.Button("Preparar recursos selecionados"))
                {
                    try { PublishSources(); sourceMessage = "Catálogo atualizado."; }
                    catch (Exception ex) { sourceMessage = ex.Message; Debug.LogException(ex); }
                }
            }
            if (!string.IsNullOrEmpty(sourceMessage)) EditorGUILayout.HelpBox(sourceMessage, MessageType.Info);
        }

        private void DrawFolder(string label, StudioProofSourceCatalog.Folder folder)
        {
            var path = StudioProofSourceCatalog.ResolveFolder(folder);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(label, string.IsNullOrEmpty(path) ? "Pasta não selecionada ou indisponível: " + folder.path : path);
                if (GUILayout.Button("Selecionar…", GUILayout.Width(100)))
                {
                    var absolute = EditorUtility.OpenFolderPanel("Selecionar pasta de " + label, Application.dataPath, "");
                    if (!string.IsNullOrEmpty(absolute))
                    {
                        var assets = Path.GetFullPath(Application.dataPath).TrimEnd(Path.DirectorySeparatorChar);
                        absolute = Path.GetFullPath(absolute).TrimEnd(Path.DirectorySeparatorChar);
                        if (absolute != assets && !absolute.StartsWith(assets + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                            sourceMessage = "Escolha uma pasta dentro de Assets.";
                        else
                        {
                            var chosen = "Assets" + absolute.Substring(assets.Length).Replace('\\', '/');
                            folder.guid = AssetDatabase.AssetPathToGUID(chosen);
                            folder.path = chosen;
                            StudioProofSourceCatalog.SaveFolders(sourceFolders);
                            RefreshSources();
                            sourceMessage = null;
                        }
                    }
                }
            }
        }

        private void PublishSources(string previewRoot = null, bool prepareSelected = true,
            Func<bool> cancelRequested = null, Action<StudioProofSourceCatalog.Item> onItemPrepared = null)
        {
            var root = previewRoot ?? Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tools/FreyjaStudioProof/previews"));
            Directory.CreateDirectory(root);
            var generation = Guid.NewGuid().ToString("N");
            var relative = "generations/sources/" + generation;
            var output = Path.Combine(root, relative);
            Directory.CreateDirectory(output);
            var preserveGeneration = false;
            var oldPath = Path.Combine(root, "source-catalog.json");
            StudioProofSourceCatalog.Manifest previous = null;
            try { if (File.Exists(oldPath)) previous = JsonUtility.FromJson<StudioProofSourceCatalog.Manifest>(File.ReadAllText(oldPath)); }
            catch (Exception ex) { Debug.LogWarning("Catálogo anterior indisponível: " + ex.Message); }
            try
            {
                var ivoSize = characterPrefab ? StudioProofPropScale.Measure(characterPrefab, true) : Vector3.zero;
                var ivoHeightMeters = ivoSize.y;
                for (var i = 0; i < sourceItems.Count; i++)
                {
                    var item = sourceItems[i];
                    var old = previous?.items?.FirstOrDefault(entry => entry.id == item.id && entry.type == item.type && !string.IsNullOrEmpty(entry.previewPath));
                    if (!prepareSelected || !selectedSources.Contains(item.id))
                    {
                        if (old != null) { old.name = item.name; old.path = item.path; CopyAnimationMetadata(item, old); sourceItems[i] = old; }
                        continue;
                    }
                    if (cancelRequested != null && cancelRequested()) break;
                    EditorUtility.DisplayProgressBar("Freyja Studio", $"Preparando {item.name} ({i + 1}/{sourceItems.Count})", (float)i / sourceItems.Count);
                    try
                    {
                        var asset = StudioProofSourceCatalog.Resolve(item);
                        if (!asset) throw new InvalidOperationException("Recurso não encontrado; atualize a lista.");
                        if (item.type == "animation" && (item.state == "incompatible" || item.state == "ignored"))
                            throw new InvalidOperationException(item.diagnostic);
                        var filename = item.guid + "_" + item.localFileId;
                        if (item.type == "prop")
                        {
                            var prop = (GameObject)asset;
                            var factor = 1f;
                            var hasScaleProfile = StudioProofPropScaleProfiles.TryIdentify(prop, out var identity) &&
                                scaleProfiles.TryGetFactor(identity, out factor);
                            var dimensions = StudioProofPropScale.Measure(prop);
                            if (!StudioProofPropScale.TryScale(dimensions, factor, out var preparedDimensions))
                                throw new InvalidOperationException("O fator de preparação do objeto é inválido.");
                            PrepareSourceProp(prop, output, filename, factor);
                            item.localScale = new[] { 1f, 1f, 1f };
                            item.preparedScaleFactor = factor;
                            item.scaleProfileApplied = hasScaleProfile;
                            item.preparedDimensionsMeters = new[] { preparedDimensions.x, preparedDimensions.y, preparedDimensions.z };
                            item.baselineTransform = new StudioProofSourceCatalog.TransformData { localPosition = new[] { 0f, 0f, 0f }, localRotation = new[] { 0f, 0f, 0f, 1f }, localScale = new[] { 1f, 1f, 1f } };
                        }
                        else if (item.type == "model") PrepareSourceModel((GameObject)asset, item, output, filename);
                        else PrepareSourceAnimation((AnimationClip)asset, item, output, filename);
                        var file = Path.Combine(output, filename + ".glb");
                        item.previewPath = relative + "/" + filename + ".glb";
                        item.hash = HashBytes(File.ReadAllBytes(file));
                        item.status = "ready";
                        item.diagnostic = "";
                        if (item.type == "animation") item.state = "ready";
                        if (item.type == "animation") ApplyRootHeightWarning(item, (AnimationClip)asset);
                    }
                    catch (Exception ex)
                    {
                        if (old != null) { old.name = item.name; old.path = item.path; CopyAnimationMetadata(item, old); item = old; sourceItems[i] = old; }
                        item.status = "failed";
                        item.diagnostic = ex.Message + (old != null ? " A prévia anterior foi preservada." : "");
                        if (item.type == "animation" && item.state != "incompatible" && item.state != "ignored") item.state = old != null ? "ready" : "not-prepared";
                    }
                    onItemPrepared?.Invoke(item);
                }
                var manifest = new StudioProofSourceCatalog.Manifest { schemaVersion = 1, generationId = generation,
                    referenceCharacterHeightMeters = ivoHeightMeters, folders = sourceFolders, items = sourceItems.ToArray(),
                    interactionObjects = StudioProofSourceCatalog.ReadInteractionObjects() };
                preserveGeneration = true;
                PublishPreparedCategoryCatalogs(sourceItems, generation);
                WriteCatalogAtomically(Path.Combine(root, "source-catalog.json"), JsonUtility.ToJson(manifest, true) + "\n");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                if (!preserveGeneration && Directory.Exists(output)) Directory.Delete(output, true);
            }
        }

        /// <summary>Copia os metadados atuais do catálogo (pacote, grupo, nome, estado) para uma prévia preservada do catálogo anterior.</summary>
        private static void CopyAnimationMetadata(StudioProofSourceCatalog.Item current, StudioProofSourceCatalog.Item preserved)
        {
            if (current.type != "animation") return;
            preserved.package = current.package;
            preserved.group = current.group;
            preserved.displayName = current.displayName;
            preserved.state = preserved.status == "ready" ? "ready" : current.state;
        }

        /// <summary>
        /// Spec 150 (T004): aviso não bloqueante de altura de raiz. Só leitura: não muda state, hash nem diagnostic.
        /// Falha da sonda vira LogWarning e deixa os campos vazios; nunca derruba o preparo.
        /// </summary>
        private static void ApplyRootHeightWarning(StudioProofSourceCatalog.Item item, AnimationClip clip)
        {
            item.heightClass = "";
            item.heightWarning = "";
            try
            {
                var measure = StudioClipHeightProbe.Measure(clip);
                if (!measure.hasRootCurve) return;
                var verdict = StudioRootHeightClassifier.Classify(measure.rootStart, measure.rootEnd, measure.hipsStart, measure.hipsEnd, clip.name);
                if (verdict.classification == StudioRootHeightClassifier.Ok) return;
                item.heightClass = verdict.classification;
                item.heightWarning = verdict.warning;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Altura de raiz não verificada em " + item.name + ": " + ex.Message);
            }
        }

        private static void PublishPreparedCategoryCatalogs(IEnumerable<StudioProofSourceCatalog.Item> items, string generation)
        {
            var folders = StudioProofSourceCatalog.LoadFolders();
            PublishCategory("animation", folders.animationOutput.path, items.Where(item => item.type == "animation" && item.status == "ready"), generation);
            PublishCategory("prop", folders.propOutput.path, items.Where(item => item.type == "prop" && item.status == "ready"), generation);
            PublishCategory("model", folders.animationOutput.path, items.Where(item => item.type == "model" && item.status == "ready"), generation);
            AssetDatabase.Refresh();
        }

        private static void PublishCategory(string category, string folderPath,
            IEnumerable<StudioProofSourceCatalog.Item> items, string generation)
        {
            if (!AssetDatabase.IsValidFolder(folderPath) || !folderPath.StartsWith("Assets/", StringComparison.Ordinal))
                throw new InvalidOperationException("Destino de catálogo indisponível para " + category + ": " + folderPath);
            var outputPath = Path.GetFullPath(Path.Combine(Application.dataPath, folderPath.Substring("Assets/".Length)));
            Directory.CreateDirectory(outputPath);
            var catalog = new PreparedCategoryManifest
            {
                schemaVersion = 1,
                category = category,
                generationId = generation,
                generatedAtUtc = DateTime.UtcNow.ToString("o"),
                items = items.Select(item => new PreparedCategoryItem
                {
                    id = item.id, name = item.name, sourcePath = item.path, sourceAsset = item.sourceAsset,
                    preparedScaleFactor = item.preparedScaleFactor, preparedDimensionsMeters = item.preparedDimensionsMeters,
                    durationSeconds = item.durationSeconds, heightMeters = item.heightMeters, rigSignature = item.rigSignature,
                    character = item.character, characterName = item.characterName, characterPath = item.characterPath,
                    previewPath = item.previewPath, previewHash = item.hash,
                    package = item.package, group = item.group, displayName = item.displayName, state = item.state
                }).ToArray()
            };
            var filename = category == "animation" ? "animations.json" : category == "model" ? "models.json" : "props.json";
            WriteCatalogAtomically(Path.Combine(outputPath, filename), JsonUtility.ToJson(catalog, true) + "\n");
        }

        [Serializable] private sealed class PreparedCategoryManifest
        {
            public int schemaVersion;
            public string category, generationId, generatedAtUtc;
            public PreparedCategoryItem[] items;
        }
        [Serializable] private sealed class PreparedCategoryItem
        {
            public string id, name, sourcePath, previewPath, previewHash, rigSignature, characterName, characterPath;
            public string package, group, displayName, state;
            public StudioProofSourceCatalog.Identity sourceAsset, character;
            public float preparedScaleFactor, durationSeconds, heightMeters;
            public float[] preparedDimensionsMeters;
        }

        private void PrepareSourceProp(GameObject source, string output, string filename, float factor)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject instance = null;
            try
            {
                instance = PrefabUtility.InstantiatePrefab(source, scene) as GameObject;
                if (!instance) throw new InvalidOperationException("Não foi possível instanciar o prop.");
                instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                instance.transform.localScale = Vector3.one * factor;
                ExportPropGlb(instance, output, filename);
            }
            finally { if (instance) DestroyImmediate(instance); if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene); }
        }

        private void PrepareSourceModel(GameObject model, StudioProofSourceCatalog.Item item, string output, string filename)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject instance = null;
            try
            {
                instance = PrefabUtility.InstantiatePrefab(model, scene) as GameObject;
                if (!instance) throw new InvalidOperationException("Não foi possível instanciar o modelo.");
                instance.name = model.name;
                instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                var animator = instance.GetComponentInChildren<Animator>(true);
                if (!animator || !animator.isHuman) throw new InvalidOperationException("O modelo não possui rig humanoide.");
                animator.runtimeAnimatorController = null;
                var right = animator.GetBoneTransform(HumanBodyBones.RightHand);
                if (!right) throw new InvalidOperationException("O modelo não possui mão direita humanoide.");
                // Spec 129 (T007): a mesma conta que o ToolUseTemplate usa na equivalência (osso da mão ÷ raiz).
                item.handScale = ToolUseTemplate.HandScale(animator.transform, right);
                var bones = new List<StudioProofSourceCatalog.Bone> { new StudioProofSourceCatalog.Bone { id = "right-hand", name = "Mão direita", semanticId = "RightHand", nodePath = GetRelativePath(instance.transform, right) } };
                var left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                if (left) item.leftHandScale = ToolUseTemplate.HandScale(animator.transform, left);
                if (left) bones.Add(new StudioProofSourceCatalog.Bone { id = "left-hand", name = "Mão esquerda", semanticId = "LeftHand", nodePath = GetRelativePath(instance.transform, left) });
                ExportRoot(instance.transform, GLTFSettings.GetOrCreateSettings(), output, filename);
                item.character = StudioProofSourceCatalog.Identify(model);
                item.characterName = model.name;
                item.characterPath = AssetDatabase.GetAssetPath(model);
                item.rigSignature = CreateRigSignature(animator.transform);
                item.bones = bones.ToArray();
                item.heightMeters = StudioProofPropScale.Measure(model, true).y;
            }
            finally
            {
                if (instance) DestroyImmediate(instance);
                if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private void PrepareSourceAnimation(AnimationClip clip, StudioProofSourceCatalog.Item item, string output, string filename)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject instance = null;
            string controllerPath = null;
            try
            {
                var character = preparationCharacter ? preparationCharacter : characterPrefab;
                if (!character) throw new InvalidOperationException("Escolha um modelo de personagem antes de preparar animações.");
                instance = PrefabUtility.InstantiatePrefab(character, scene) as GameObject;
                if (!instance) throw new InvalidOperationException("Não foi possível instanciar o personagem.");
                instance.name = character.name;
                var animator = instance.GetComponentInChildren<Animator>(true);
                if (!animator || !animator.isHuman || !clip.isHumanMotion)
                    throw new InvalidOperationException("A animação ou o personagem não é compatível com o rig humanoide.");
                if (!GLTFSettings.GetOrCreateSettings().ExportAnimations) throw new InvalidOperationException("Exportação de animações desativada no UnityGLTF.");
                controllerPath = "Assets/__StudioProof_Source_" + Guid.NewGuid().ToString("N") + ".controller";
                animator.runtimeAnimatorController = CreateClipController(new[] { clip }, controllerPath);
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var right = animator.GetBoneTransform(HumanBodyBones.RightHand);
                if (!right) throw new InvalidOperationException("O personagem não possui mão direita humanoide.");
                var bones = new List<StudioProofSourceCatalog.Bone> { new StudioProofSourceCatalog.Bone { id = "right-hand", name = "Mão direita", semanticId = "RightHand", nodePath = GetRelativePath(instance.transform, right) } };
                var left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                if (left) bones.Add(new StudioProofSourceCatalog.Bone { id = "left-hand", name = "Mão esquerda", semanticId = "LeftHand", nodePath = GetRelativePath(instance.transform, left) });
                ExportRoot(instance.transform, GLTFSettings.GetOrCreateSettings(), output, filename);
                item.character = StudioProofSourceCatalog.Identify(character);
                item.characterName = character.name;
                item.characterPath = AssetDatabase.GetAssetPath(character);
                item.rigSignature = CreateRigSignature(animator.transform);
                item.bones = bones.ToArray();
                item.exportedName = clip.name;
                item.durationSeconds = clip.length;
                item.loop = AnimationUtility.GetAnimationClipSettings(clip).loopTime;
            }
            finally
            {
                if (instance) DestroyImmediate(instance);
                if (!string.IsNullOrEmpty(controllerPath)) AssetDatabase.DeleteAsset(controllerPath);
                if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private void DrawScaleTable()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Escala dos props", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Dimensões X / Y / Z em unidades Unity, com o prop solto.");
            extraScaleProp = (GameObject)EditorGUILayout.ObjectField("Outro modelo", extraScaleProp, typeof(GameObject), false);
            var ivo = GetMeasurement(AssetDatabase.LoadAssetAtPath<GameObject>(IvoPath), true);
            var ivoHeight = ivo.Error == null ? ivo.Size.y : 0f;
            EditorGUILayout.LabelField(ivoHeight > 0f
                ? $"Altura de Ivo na pose de referência: {ivoHeight:0.###} u"
                : "Altura de Ivo indisponível.");
            if (GUILayout.Button("Atualizar medidas e perfis", GUILayout.ExpandWidth(false))) RefreshScaleTable();
            if (profileError != null) EditorGUILayout.HelpBox(profileError, MessageType.Warning);

            var rows = new Dictionary<StudioProofPropScaleProfiles.AssetIdentity, GameObject>();
            AddProp(AssetDatabase.LoadAssetAtPath<GameObject>(BucketPath));
            AddProp(AssetDatabase.LoadAssetAtPath<GameObject>(FishingRodPath));
            AddProp(bucketPrefab);
            AddProp(fishingRodPrefab);
            AddProp(extraScaleProp);
            foreach (var identity in scaleProfiles.Identities.ToArray())
                if (!rows.ContainsKey(identity)) rows.Add(identity, StudioProofPropScaleProfiles.ResolveAsset(identity));

            if (extraScaleProp && !StudioProofPropScaleProfiles.TryIdentify(extraScaleProp, out _))
                EditorGUILayout.HelpBox("O modelo selecionado não tem identidade de asset no projeto.", MessageType.Warning);

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Prop", EditorStyles.boldLabel, GUILayout.MinWidth(100));
                GUILayout.Label("Origem X / Y / Z", EditorStyles.boldLabel, GUILayout.Width(DimensionColumnWidth));
                GUILayout.Label("Fator", EditorStyles.boldLabel, GUILayout.Width(62));
                GUILayout.Label("Final X / Y / Z", EditorStyles.boldLabel, GUILayout.Width(DimensionColumnWidth));
                GUILayout.Label("% de Ivo", EditorStyles.boldLabel, GUILayout.Width(90));
                GUILayout.Space(181);
            }
            foreach (var entry in rows) DrawScaleRow(entry.Key, entry.Value, ivoHeight);
            if (scaleMessage != null) EditorGUILayout.HelpBox(scaleMessage, scaleMessageType);

            void AddProp(GameObject asset)
            {
                if (StudioProofPropScaleProfiles.TryIdentify(asset, out var identity)) rows[identity] = asset;
            }
        }

        private void DrawScaleRow(StudioProofPropScaleProfiles.AssetIdentity identity, GameObject asset, float ivoHeight)
        {
            var hasProfile = scaleProfiles.TryGetFactor(identity, out var savedFactor);
            var factor = draftFactors.TryGetValue(identity, out var draft) ? draft : savedFactor;
            var measurement = GetMeasurement(asset, false);
            var validFactor = StudioProofPropScale.TryScale(measurement.Size, factor, out var final);
            using (new EditorGUILayout.HorizontalScope())
            {
                var name = asset ? asset.name : "Modelo indisponível";
                GUILayout.Label(name, GUILayout.MinWidth(100));
                GUILayout.Label(measurement.Error == null ? FormatSize(measurement.Size) : "Indisponível",
                    EditorStyles.miniLabel, GUILayout.Width(DimensionColumnWidth));
                var next = factor;
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(62)))
                {
                    if (measurement.Error == null) next = EditorGUILayout.DelayedFloatField(factor, GUILayout.Width(59));
                    else GUILayout.Label(hasProfile ? factor.ToString("G", CultureInfo.CurrentCulture) : "—");
                    GUILayout.Label(draftFactors.ContainsKey(identity) ? "Em edição" : hasProfile ? "Salvo" :
                        measurement.Error == null ? "Padrão" : "", EditorStyles.miniLabel);
                }
                if (!next.Equals(factor))
                {
                    if (next.Equals(savedFactor)) draftFactors.Remove(identity);
                    else draftFactors[identity] = next;
                    factor = next;
                    validFactor = StudioProofPropScale.TryScale(measurement.Size, factor, out final);
                }
                GUILayout.Label(validFactor ? FormatSize(final) : "—", EditorStyles.miniLabel,
                    GUILayout.Width(DimensionColumnWidth));
                GUILayout.Label(validFactor && ivoHeight > 0f
                    ? (Mathf.Max(final.x, Mathf.Max(final.y, final.z)) / ivoHeight).ToString("P0", CultureInfo.CurrentCulture)
                    : "—", GUILayout.Width(90));
                using (new EditorGUI.DisabledScope(!asset || !validFactor || profileError != null || (hasProfile && savedFactor.Equals(factor))))
                {
                    if (GUILayout.Button("Guardar fator", GUILayout.Width(84)))
                    {
                        if (scaleProfiles.TrySave(identity, factor, out var error))
                        {
                            draftFactors.Remove(identity);
                            SetScaleMessage($"Fator guardado para {asset.name}.", MessageType.Info);
                        }
                        else SetScaleMessage(error, MessageType.Error);
                    }
                }
                using (new EditorGUI.DisabledScope(!asset || !validFactor || profileError != null))
                    if (GUILayout.Button(new GUIContent("Exportar…", "Preparar e exportar com o fator exibido"),
                        GUILayout.Width(83))) ExportScaleProp(asset, factor);
            }
            if (measurement.Error != null) EditorGUILayout.HelpBox(
                asset ? $"{asset.name}: {measurement.Error}" : $"Modelo ausente: {identity.Guid} / {identity.LocalFileId}",
                MessageType.Warning);
            else if (!validFactor) EditorGUILayout.HelpBox("Informe um fator que produza dimensões positivas e finitas.", MessageType.Warning);
        }

        private (Vector3 Size, string Error) GetMeasurement(GameObject asset, bool skinned)
        {
            if (!asset) return (Vector3.zero, "Modelo indisponível.");
            var key = (asset, skinned);
            if (!measurements.TryGetValue(key, out var measurement))
            {
                try { measurement = (StudioProofPropScale.Measure(asset, skinned), null); }
                catch (Exception exception) { measurement = (Vector3.zero, exception.Message); }
                measurements[key] = measurement;
            }
            return measurement;
        }

        private static string FormatSize(Vector3 size) => $"{size.x:0.####} / {size.y:0.####} / {size.z:0.####}";

        private void SetScaleMessage(string message, MessageType type)
        {
            scaleMessage = message;
            scaleMessageType = type;
        }

        private void ExportScaleProp(GameObject asset, float factor)
        {
            const string defaultFolder = "Assets/_Project/Art/Props/Gameplay/Prepared";
            var name = asset.name + "_Prepared";
            var prefabPath = EditorUtility.SaveFilePanelInProject("Salvar prefab preparado", name, "prefab",
                "Escolha um caminho novo para o prefab.",
                AssetDatabase.IsValidFolder(defaultFolder) ? defaultFolder : "Assets/_Project/Art/Props");
            if (string.IsNullOrEmpty(prefabPath)) return;
            var glbPath = EditorUtility.SaveFilePanel("Exportar GLB preparado", "", name, "glb");
            if (string.IsNullOrEmpty(glbPath)) return;
            try
            {
                StudioProofPropScale.PrepareAndExport(asset, factor, prefabPath, glbPath, WritePreparedGlb);
                SetScaleMessage($"Prefab: {prefabPath}\nGLB: {glbPath}", MessageType.Info);
            }
            catch (Exception exception) { SetScaleMessage(exception.Message, MessageType.Error); }
        }

        private static void WritePreparedGlb(GameObject root, Stream stream, string name) =>
            WritePropGlb(root, stream, name);

        private static bool ExportPropGlb(GameObject root, string output, string name)
        {
            using var stream = File.Create(Path.Combine(output, name + ".glb"));
            return WritePropGlb(root, stream, name);
        }

        internal static bool WritePropGlb(GameObject root, Stream stream, string name)
        {
            var temporaryMaterials = new List<Material>();
            var originalMaterials = root.GetComponentsInChildren<Renderer>(true)
                .ToDictionary(renderer => renderer, renderer => renderer.sharedMaterials);
            try
            {
                var usedFallback = ApplyPreviewMaterialToUnassignedRenderers(root, temporaryMaterials);
                var exporter = CreateGlbExporter(root.transform, GLTFSettings.GetOrCreateSettings(), allLayers: true);
                exporter.ExportDisabledGameObjects = false;
                exporter.SaveGLBToStream(stream, name);
                return usedFallback;
            }
            finally
            {
                foreach (var pair in originalMaterials) pair.Key.sharedMaterials = pair.Value;
                foreach (var material in temporaryMaterials) if (material) DestroyImmediate(material);
            }
        }

        private void ExportCatalog(string previewRoot = null)
        {
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(fishingRodPrefab, out string rodGuid, out long rodLocalId))
                throw new InvalidOperationException("The fishing rod prefab has no stable AssetDatabase identity.");
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(characterPrefab, out string characterGuid, out long characterLocalId))
                throw new InvalidOperationException("The Ivo prefab has no stable AssetDatabase identity.");

            previewRoot ??= Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tools/FreyjaStudioProof/previews"));
            if (!File.Exists(Path.Combine(previewRoot, "manifest.json")) || !File.Exists(Path.Combine(previewRoot, "ivo.glb")) || !File.Exists(Path.Combine(previewRoot, "bucket.glb")))
                throw new InvalidOperationException("The existing collect_water manifest and GLBs must exist before publishing the catalog.");
            var generationId = Guid.NewGuid().ToString("N");
            var generationRelativePath = "generations/fish/" + generationId;
            var output = Path.Combine(previewRoot, generationRelativePath);
            Directory.CreateDirectory(output);
            var previewScene = EditorSceneManager.NewPreviewScene();
            GameObject character = null;
            GameObject rod = null;
            AnimatorController controller = null;
            string controllerAssetPath = null;
            var published = false;
            try
            {
                character = PrefabUtility.InstantiatePrefab(characterPrefab, previewScene) as GameObject;
                rod = PrefabUtility.InstantiatePrefab(fishingRodPrefab, previewScene) as GameObject;
                if (!character || !rod) throw new InvalidOperationException("Could not instantiate the catalog preview assets.");
                character.name = "Ivo";
                rod.name = "FishingRod";
                var animator = character.GetComponentInChildren<Animator>(true);
                if (!animator || !animator.isHuman) throw new InvalidOperationException("The selected Ivo prefab has no Humanoid Animator.");
                animator.runtimeAnimatorController = null;
                if (!GLTFSettings.GetOrCreateSettings().ExportAnimations)
                    throw new InvalidOperationException("UnityGLTF ExportAnimations is disabled in its settings.");
                controllerAssetPath = "Assets/__StudioProof_Fish_" + Guid.NewGuid().ToString("N") + ".controller";
                controller = CreateClipController(new[] { fishingLoopClip }, controllerAssetPath);
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                if (!rightHand) throw new InvalidOperationException("The Ivo Animator does not expose a Humanoid RightHand bone.");

                var settings = GLTFSettings.GetOrCreateSettings();
                ExportRoot(character.transform, settings, output, "ivo");
                var rodUsesNeutralMaterial = ExportPropGlb(rod, output, "rod");
                var bones = new System.Collections.Generic.List<BonePreview>
                {
                    new BonePreview { id = "right-hand", name = "Mão direita", semanticId = "RightHand", nodePath = GetRelativePath(character.transform, rightHand) }
                };
                var leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                if (leftHand) bones.Add(new BonePreview { id = "left-hand", name = "Mão esquerda", semanticId = "LeftHand", nodePath = GetRelativePath(character.transform, leftHand) });
                var manifest = new PreviewManifest
                {
                    schemaVersion = 1,
                    generationId = generationId,
                    compatibleGenerations = FindCompatibleFishGenerations(previewRoot, characterPrefab, fishingRodPrefab, fishingLoopClip),
                    exporter = new ExporterInfo { name = "UnityGLTF", version = "2.25.1" },
                    character = new AssetPreview
                    {
                        id = "ivo", name = "Ivo",
                        sourceAsset = new AssetIdentity { guid = characterGuid, localFileId = characterLocalId.ToString(CultureInfo.InvariantCulture) },
                        previewPath = generationRelativePath + "/ivo.glb",
                        rigSignature = CreateRigSignature(animator.transform)
                    },
                    clips = new[]
                    {
                        new ClipPreview
                        {
                            id = GetIdentity(fishingLoopClip).guid + ":" + GetIdentity(fishingLoopClip).localFileId,
                            name = fishingLoopClip.name,
                            sourceAsset = GetIdentity(fishingLoopClip),
                            exportedName = fishingLoopClip.name,
                            durationSeconds = fishingLoopClip.length,
                            loop = AnimationUtility.GetAnimationClipSettings(fishingLoopClip).loopTime,
                            rootMotion = false
                        }
                    },
                    bones = bones.ToArray(),
                    props = new[]
                    {
                        new PropPreview
                        {
                            id = "fishing-rod", name = "Fishing Rod",
                            sourceAsset = new AssetIdentity { guid = rodGuid, localFileId = rodLocalId.ToString(CultureInfo.InvariantCulture) },
                            previewPath = generationRelativePath + "/rod.glb",
                            localScale = new[] { 1f, 1f, 1f },
                            baselineTransform = new PropTransform
                            {
                                localPosition = new[] { 0f, 0f, 0f }, localRotation = new[] { 0f, 0f, 0f, 1f }, localScale = new[] { 1f, 1f, 1f }
                            }
                        }
                    },
                    limitations = rodUsesNeutralMaterial
                        ? new[] { "Source prop material was missing; export used a temporary neutral Built-in Standard material." }
                        : Array.Empty<string>()
                };
                manifest.integrity = BuildIntegrity(manifest, Path.Combine(output, "ivo.glb"), Path.Combine(output, "rod.glb"));
                File.WriteAllText(Path.Combine(output, "manifest.json"), JsonUtility.ToJson(manifest, true), new UTF8Encoding(false));
                var catalog = new CatalogManifest
                {
                    schemaVersion = 1,
                    samples = new[]
                    {
                        new CatalogSample { id = "collect_water", name = "Coleta de água", manifestPath = "manifest.json", documentPath = "data/attachment.json", available = true, diagnostics = Array.Empty<string>() },
                        new CatalogSample { id = "fish", name = "Pesca", manifestPath = generationRelativePath + "/manifest.json", documentPath = "data/attachment-fish.json", available = true, diagnostics = Array.Empty<string>() }
                    }
                };
                WriteCatalogAtomically(Path.Combine(previewRoot, "catalog.json"),
                    JsonUtility.ToJson(catalog, true) + "\n");
                published = true;
                AssetDatabase.Refresh();
                Debug.Log($"Freyja Studio catalog exported. Animated fish generation {generationId} using '{fishingLoopClip.name}'.");
            }
            finally
            {
                if (character) DestroyImmediate(character);
                if (rod) DestroyImmediate(rod);
                if (!string.IsNullOrEmpty(controllerAssetPath)) AssetDatabase.DeleteAsset(controllerAssetPath);
                if (previewScene.IsValid()) EditorSceneManager.ClosePreviewScene(previewScene);
                if (!published && Directory.Exists(output)) Directory.Delete(output, true);
            }
        }

        private static string[] FindCompatibleFishGenerations(string previewRoot, GameObject characterPrefab,
            GameObject rodPrefab, AnimationClip fishingClip)
        {
            try
            {
                var catalogPath = Path.Combine(previewRoot, "catalog.json");
                if (!File.Exists(catalogPath)) return Array.Empty<string>();
                var catalog = JsonUtility.FromJson<CatalogManifest>(File.ReadAllText(catalogPath));
                var previous = catalog?.samples?.FirstOrDefault(sample => sample.id == "fish" && sample.available);
                if (previous == null || string.IsNullOrWhiteSpace(previous.manifestPath)) return Array.Empty<string>();
                var previousPath = Path.GetFullPath(Path.Combine(previewRoot, previous.manifestPath));
                var normalizedRoot = Path.GetFullPath(previewRoot) + Path.DirectorySeparatorChar;
                if (!previousPath.StartsWith(normalizedRoot, StringComparison.Ordinal) || !File.Exists(previousPath)) return Array.Empty<string>();
                var oldManifest = JsonUtility.FromJson<PreviewManifest>(File.ReadAllText(previousPath));
                if (oldManifest == null || string.IsNullOrEmpty(oldManifest.generationId) ||
                    !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(characterPrefab, out var characterGuid, out long characterLocalId) ||
                    !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(rodPrefab, out var rodGuid, out long rodLocalId))
                    return Array.Empty<string>();
                var clipIdentity = GetIdentity(fishingClip);
                var animator = characterPrefab.GetComponentInChildren<Animator>(true);
                if (!animator || !animator.isHuman) return Array.Empty<string>();
                var oldClip = oldManifest.clips?.SingleOrDefault(item => item.sourceAsset.guid == clipIdentity.guid &&
                    item.sourceAsset.localFileId == clipIdentity.localFileId);
                var rodLocalIdText = rodLocalId.ToString(CultureInfo.InvariantCulture);
                var oldProp = oldManifest.props?.SingleOrDefault(item => item.sourceAsset.guid == rodGuid && item.sourceAsset.localFileId == rodLocalIdText);
                var oldRightHand = oldManifest.bones?.SingleOrDefault(item => item.semanticId == "RightHand");
                var oldLeftHand = oldManifest.bones?.SingleOrDefault(item => item.semanticId == "LeftHand");
                var rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                var leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                var rigSignature = CreateRigSignature(animator.transform);
                if (oldManifest.character?.sourceAsset.guid != characterGuid ||
                    oldManifest.character.sourceAsset.localFileId != characterLocalId.ToString(CultureInfo.InvariantCulture) ||
                    oldManifest.character.rigSignature != rigSignature || oldClip == null || oldProp == null ||
                    !rightHand || oldRightHand == null || oldRightHand.nodePath != GetRelativePath(characterPrefab.transform, rightHand) ||
                    (leftHand && (oldLeftHand == null || oldLeftHand.nodePath != GetRelativePath(characterPrefab.transform, leftHand))))
                    return Array.Empty<string>();
                var compatible = new System.Collections.Generic.List<string> { oldManifest.generationId };
                if (oldManifest.compatibleGenerations != null)
                    compatible.AddRange(oldManifest.compatibleGenerations.Where(id => !string.IsNullOrWhiteSpace(id)));
                return compatible.Distinct(StringComparer.Ordinal).ToArray();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Could not build fish generation compatibility map; previous saved attachments will need review. " + exception.Message);
                return Array.Empty<string>();
            }
        }

        private static void WriteCatalogAtomically(string path, string contents)
        {
            var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporaryPath, contents, new UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(temporaryPath, path, null);
                else File.Move(temporaryPath, path);
            }
            finally
            {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }
        }

        [Serializable] private sealed class CatalogManifest { public int schemaVersion; public CatalogSample[] samples; }
        [Serializable] private sealed class CatalogSample { public string id; public string name; public string manifestPath; public string documentPath; public bool available; public string[] diagnostics; }

        private void Export()
        {
            if (firstClip == secondClip)
                throw new InvalidOperationException("Choose two different clips.");
            var clips = new[] { firstClip, secondClip };
            var clipIdentities = clips.Select(GetIdentity).ToArray();
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(characterPrefab, out string characterGuid, out long characterLocalId))
                throw new InvalidOperationException("The Ivo prefab has no stable AssetDatabase identity.");
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(bucketPrefab, out string bucketGuid, out long bucketLocalId))
                throw new InvalidOperationException("The bucket prefab has no stable AssetDatabase identity.");

            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tools/FreyjaStudioProof/previews"));
            Directory.CreateDirectory(output);
            var previewScene = EditorSceneManager.NewPreviewScene();
            GameObject character = null;
            GameObject bucket = null;
            AnimatorController controller = null;
            string controllerAssetPath = null;
            var bucketUsesNeutralMaterial = false;
            try
            {
                character = PrefabUtility.InstantiatePrefab(characterPrefab, previewScene) as GameObject;
                if (!character) throw new InvalidOperationException("Could not create a temporary Ivo instance.");
                character.name = "Ivo";
                var animator = character.GetComponentInChildren<Animator>(true);
                if (!animator) throw new InvalidOperationException("The selected Ivo prefab has no Animator.");

                controllerAssetPath = "Assets/__StudioProof_" + Guid.NewGuid().ToString("N") + ".controller";
                controller = CreateClipController(clips, controllerAssetPath);
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                var settings = GLTFSettings.GetOrCreateSettings();
                if (!settings.ExportAnimations)
                    throw new InvalidOperationException("UnityGLTF ExportAnimations is disabled in its settings.");
                ExportRoot(character.transform, settings, output, "ivo");

                bucket = PrefabUtility.InstantiatePrefab(bucketPrefab, previewScene) as GameObject;
                if (!bucket) throw new InvalidOperationException("Could not create a temporary bucket instance.");
                bucket.name = "WaterBucket";
                bucket.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                bucket.transform.localScale = Vector3.one;
                bucketUsesNeutralMaterial = ExportPropGlb(bucket, output, "bucket");

                var rightHand = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
                if (!rightHand) throw new InvalidOperationException("The Ivo Animator does not expose a Humanoid RightHand bone.");
                var bones = new System.Collections.Generic.List<BonePreview>
                {
                    new BonePreview
                    {
                        id = "right-hand",
                        name = "Mão direita",
                        semanticId = "RightHand",
                        nodePath = GetRelativePath(character.transform, rightHand)
                    }
                };
                var leftHand = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.LeftHand) : null;
                if (leftHand)
                {
                    bones.Add(new BonePreview
                    {
                        id = "left-hand",
                        name = "Mão esquerda",
                        semanticId = "LeftHand",
                        nodePath = GetRelativePath(character.transform, leftHand)
                    });
                }
                var manifest = new PreviewManifest
                {
                    schemaVersion = 1,
                    generationId = Guid.NewGuid().ToString("N"),
                    exporter = new ExporterInfo { name = "UnityGLTF", version = "2.25.1" },
                    character = new AssetPreview
                    {
                        id = "ivo",
                        name = "Ivo",
                        sourceAsset = new AssetIdentity { guid = characterGuid, localFileId = characterLocalId.ToString(CultureInfo.InvariantCulture) },
                        previewPath = "ivo.glb",
                        rigSignature = CreateRigSignature(animator.transform)
                    },
                    clips = clips.Select((source, index) => new ClipPreview
                    {
                        id = clipIdentities[index].guid + ":" + clipIdentities[index].localFileId,
                        name = source.name,
                        sourceAsset = clipIdentities[index],
                        exportedName = source.name,
                        durationSeconds = source.length,
                        loop = AnimationUtility.GetAnimationClipSettings(source).loopTime,
                        rootMotion = false
                    }).ToArray(),
                    bones = bones.ToArray(),
                    props = new[]
                    {
                        new PropPreview
                        {
                            id = "bucket",
                            name = "Water Bucket",
                            sourceAsset = new AssetIdentity { guid = bucketGuid, localFileId = bucketLocalId.ToString(CultureInfo.InvariantCulture) },
                            previewPath = "bucket.glb",
                            localScale = new[] { 0.01f, 0.01f, 0.01f },
                            baselineTransform = new PropTransform
                            {
                                localPosition = new[] { 0f, -0.0007f, 0f },
                                localRotation = new[] { -0.70710677f, 0f, 0f, 0.70710677f },
                                localScale = new[] { 0.01f, 0.01f, 0.01f }
                            }
                        }
                    },
                    limitations = bucketUsesNeutralMaterial
                        ? new[] { "Bucket source material was missing; export used a temporary neutral Built-in Standard material on the preview instance." }
                        : Array.Empty<string>()
                };
                manifest.integrity = BuildIntegrity(manifest, Path.Combine(output, "ivo.glb"), Path.Combine(output, "bucket.glb"));
                File.WriteAllText(Path.Combine(output, "manifest.json"), JsonUtility.ToJson(manifest, true), new UTF8Encoding(false));
                AssetDatabase.Refresh();
                Debug.Log($"Freyja Studio Proof exported clips '{firstClip.name}' and '{secondClip.name}' to {output}");
            }
            finally
            {
                if (character) DestroyImmediate(character);
                if (bucket) DestroyImmediate(bucket);
                if (!string.IsNullOrEmpty(controllerAssetPath)) AssetDatabase.DeleteAsset(controllerAssetPath);
                if (previewScene.IsValid()) EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        private static AnimatorController CreateClipController(AnimationClip[] clips, string assetPath)
        {
            var controller = AnimatorController.CreateAnimatorControllerAtPath(assetPath);
            if (!controller) throw new InvalidOperationException("Unity could not create a temporary AnimatorController asset.");
            controller.AddLayer("Base Layer");
            var machine = controller.layers[0].stateMachine;
            for (var i = 0; i < clips.Length; i++)
            {
                var state = machine.AddState(clips[i].name);
                state.motion = clips[i];
                if (i == 0) machine.defaultState = state;
            }
            return controller;
        }

        private static AssetIdentity GetIdentity(UnityEngine.Object asset)
        {
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long localId))
                throw new InvalidOperationException($"The selected clip '{asset.name}' has no stable AssetDatabase identity.");
            return new AssetIdentity { guid = guid, localFileId = localId.ToString(CultureInfo.InvariantCulture) };
        }

        private static void ExportRoot(Transform root, GLTFSettings settings, string output, string filename)
        {
            CreateGlbExporter(root, settings).SaveGLB(output, filename);
        }

        private static GLTFSceneExporter CreateGlbExporter(Transform root, GLTFSettings settings, bool allLayers = false)
        {
            var context = new ExportContext(settings) { TexturePathRetriever = texture => texture.name };
            if (allLayers) context.ExportLayers = -1;
            return new GLTFSceneExporter(root, context);
        }

        private static bool ApplyPreviewMaterialToUnassignedRenderers(GameObject root, List<Material> temporaryMaterials)
        {
            var usedFallback = false;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                if (renderer.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh &&
                    materials.Length < filter.sharedMesh.subMeshCount)
                    Array.Resize(ref materials, filter.sharedMesh.subMeshCount);
                if (materials.Length == 0 || materials.All(material => material)) continue;
                usedFallback = true;
                var shader = Shader.Find("Standard");
                if (!shader) throw new InvalidOperationException("Unity Built-in Standard shader is unavailable for the bucket preview.");
                var previewMaterial = new Material(shader) { name = "StudioProof_TemporaryNeutralMaterial", hideFlags = HideFlags.HideAndDontSave };
                temporaryMaterials.Add(previewMaterial);
                for (var i = 0; i < materials.Length; i++) if (!materials[i]) materials[i] = previewMaterial;
                renderer.sharedMaterials = materials;
            }
            return usedFallback;
        }

        private static string GetRelativePath(Transform root, Transform target)
        {
            var parts = new System.Collections.Generic.Stack<string>();
            for (var current = target; current && current != root; current = current.parent) parts.Push(current.name);
            return string.Join("/", parts);
        }

        private static string CreateRigSignature(Transform root)
        {
            var hierarchy = string.Join("\n", root.GetComponentsInChildren<Transform>(true).Select(t => GetRelativePath(root, t)));
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(hierarchy))).Replace("-", "").ToLowerInvariant();
        }

        private static IntegrityInfo BuildIntegrity(PreviewManifest manifest, string characterPath, string propPath)
        {
            var characterHash = HashBytes(File.ReadAllBytes(characterPath));
            var propHash = HashBytes(File.ReadAllBytes(propPath));
            var integrity = new IntegrityInfo
            {
                algorithm = "SHA-256",
                characterGlb = characterHash,
                propGlb = propHash
            };
            manifest.integrity = integrity;
            var serialized = JsonUtility.ToJson(manifest, true);
            var unsignedPayload = Regex.Replace(serialized, ",\\s*\\\"integrity\\\"\\s*:\\s*\\{[^{}]*\\}\\s*(?=\\})", string.Empty, RegexOptions.Singleline);
            integrity.manifestPayload = HashBytes(Encoding.UTF8.GetBytes(unsignedPayload));
            integrity.generation = HashBytes(Encoding.UTF8.GetBytes(manifest.generationId + "\n" + characterHash + "\n" + propHash + "\n" + integrity.manifestPayload));
            return integrity;
        }

        private static string HashBytes(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        [Serializable] private sealed class PreviewManifest
        {
            public int schemaVersion;
            public string generationId;
            public string[] compatibleGenerations;
            public ExporterInfo exporter;
            public AssetPreview character;
            public ClipPreview[] clips;
            public BonePreview[] bones;
            public PropPreview[] props;
            public string[] limitations;
            public IntegrityInfo integrity;
        }
        [Serializable] private sealed class IntegrityInfo
        {
            public string algorithm;
            public string characterGlb;
            public string propGlb;
            public string manifestPayload;
            public string generation;
        }
        [Serializable] private sealed class ExporterInfo { public string name; public string version; }
        [Serializable] private sealed class AssetIdentity { public string guid; public string localFileId; }
        [Serializable] private sealed class AssetPreview
        {
            public string id;
            public string name;
            public AssetIdentity sourceAsset;
            public string previewPath;
            public string rigSignature;
        }
        [Serializable] private sealed class ClipPreview
        {
            public string id;
            public string name;
            public AssetIdentity sourceAsset;
            public string exportedName;
            public float durationSeconds;
            public bool loop;
            public bool rootMotion;
        }
        [Serializable] private sealed class BonePreview { public string id; public string name; public string semanticId; public string nodePath; }
        [Serializable] private sealed class PropPreview
        {
            public string id;
            public string name;
            public AssetIdentity sourceAsset;
            public string previewPath;
            public float[] localScale;
            public PropTransform baselineTransform;
        }
        [Serializable] private sealed class PropTransform { public float[] localPosition; public float[] localRotation; public float[] localScale; }
    }
}
