using System;
using System.Collections.Generic;
using System.IO;
using Freyja.NpcScheduling.Unity;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.StudioProof.Editor
{
    [InitializeOnLoad]
    internal static class StudioProofApplicationMonitor
    {
        private const string MainScenePath = "Assets/_Project/Scenes/Ilha_Principal.unity";
        private static readonly string SessionId = Guid.NewGuid().ToString("N");

        private static double nextHeartbeatAt;
        private static double nextFolderSelectionAt;
        private static bool folderPickerInFlight;
        private static readonly Dictionary<string, ReferenceCache> ReferenceCaches = new Dictionary<string, ReferenceCache>(StringComparer.Ordinal);

        static StudioProofApplicationMonitor()
        {
            EditorApplication.update += Update;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.quitting += OnQuitting;
            EditorApplication.hierarchyChanged += RequestHeartbeat;
            Undo.undoRedoPerformed += RequestHeartbeat;
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorSceneManager.sceneClosed += OnSceneClosed;
            AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
            nextHeartbeatAt = 0;
        }

        private static void Update()
        {
            if (!folderPickerInFlight && EditorApplication.timeSinceStartup >= nextFolderSelectionAt)
            {
                nextFolderSelectionAt = EditorApplication.timeSinceStartup + 0.5;
                try { ProcessFolderSelectionRequest(); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
            if (EditorApplication.timeSinceStartup < nextHeartbeatAt) return;
            nextHeartbeatAt = EditorApplication.timeSinceStartup + 1.0;
            try
            {
                WriteSnapshot(BuildSnapshot());
            }
            catch (Exception exception)
            {
                WriteSnapshot(CreateUnavailable("monitor_error", exception.Message));
            }
        }

        private static string FolderBridgeRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/FreyjaStudioBridge"));

        private static void ProcessFolderSelectionRequest()
        {
            var requestPath = Path.Combine(FolderBridgeRoot, "folder-selection-request.json");
            if (!File.Exists(requestPath)) return;
            var request = JsonUtility.FromJson<StudioFolderSelectionRequest>(File.ReadAllText(requestPath));
            if (request == null || !Guid.TryParse(request.requestId, out _) ||
                (request.category != "animations" && request.category != "props"))
            {
                WriteFolderSelectionResult(new StudioFolderSelectionResult
                {
                    requestId = request?.requestId ?? "", status = "failed", diagnostic = "Solicitação de pasta inválida."
                });
                File.Delete(requestPath);
                return;
            }
            if (DateTime.TryParse(request.createdAtUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out var createdAt) &&
                (DateTime.UtcNow - createdAt.ToUniversalTime()).TotalMinutes >= 2)
            {
                WriteFolderSelectionResult(new StudioFolderSelectionResult
                {
                    requestId = request.requestId, status = "expired", diagnostic = "A solicitação de pasta expirou."
                });
                File.Delete(requestPath);
                return;
            }
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                WriteFolderSelectionResult(new StudioFolderSelectionResult
                {
                    requestId = request.requestId, status = "failed", diagnostic = "Saia do Play Mode para escolher uma pasta."
                });
                File.Delete(requestPath);
                return;
            }

            folderPickerInFlight = true;
            try
            {
                var label = request.category == "animations" ? "animações" : "props";
                var current = StudioProofSourceCatalog.LoadFolders();
                var currentFolder = request.category == "animations" ? current.animations : current.props;
                var start = StudioProofSourceCatalog.ResolveFolder(currentFolder);
                if (string.IsNullOrEmpty(start)) start = Application.dataPath;
                var selectedPath = EditorUtility.OpenFolderPanel("Selecionar pasta de " + label, start, "");
                if (string.IsNullOrEmpty(selectedPath))
                {
                    WriteFolderSelectionResult(new StudioFolderSelectionResult { requestId = request.requestId, status = "cancelled" });
                    File.Delete(requestPath);
                    return;
                }

                var assetsRoot = Path.GetFullPath(Application.dataPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                var fullPath = Path.GetFullPath(selectedPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (!string.Equals(fullPath, assetsRoot, StringComparison.OrdinalIgnoreCase) &&
                    !fullPath.StartsWith(assetsRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Escolha uma pasta dentro de Assets.");
                var assetPath = "Assets" + fullPath.Substring(assetsRoot.Length).Replace('\\', '/');
                if (!AssetDatabase.IsValidFolder(assetPath)) throw new InvalidOperationException("A pasta escolhida não existe no projeto Unity.");
                var guid = AssetDatabase.AssetPathToGUID(assetPath);
                if (string.IsNullOrEmpty(guid)) throw new InvalidOperationException("A pasta não possui um GUID de asset válido.");

                var previous = StudioProofSourceCatalog.LoadFolders();
                var chosen = request.category == "animations" ? current.animations : current.props;
                chosen.guid = guid;
                chosen.path = assetPath;
                chosen.diagnostic = "";
                if (request.category == "animations") current.animations = chosen; else current.props = chosen;
                try
                {
                    StudioProofSourceCatalog.SaveFolders(current);
                    StudioProofExporter.RefreshPublishedSourceCatalog();
                }
                catch
                {
                    StudioProofSourceCatalog.SaveFolders(previous);
                    throw;
                }
                WriteFolderSelectionResult(new StudioFolderSelectionResult
                {
                    requestId = request.requestId,
                    status = "selected",
                    folder = new StudioProofSourceCatalog.Folder { guid = guid, path = assetPath, diagnostic = "" }
                });
                File.Delete(requestPath);
            }
            catch (Exception exception)
            {
                WriteFolderSelectionResult(new StudioFolderSelectionResult
                {
                    requestId = request.requestId, status = "failed", diagnostic = exception.Message
                });
                if (File.Exists(requestPath)) File.Delete(requestPath);
            }
            finally { folderPickerInFlight = false; }
        }

        private static void WriteFolderSelectionResult(StudioFolderSelectionResult result)
        {
            Directory.CreateDirectory(FolderBridgeRoot);
            var path = Path.Combine(FolderBridgeRoot, "folder-selection-response.json");
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, JsonUtility.ToJson(result, true));
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        [Serializable]
        private sealed class StudioFolderSelectionRequest
        {
            public string requestId;
            public string category;
            public string createdAtUtc;
        }

        [Serializable]
        private sealed class StudioFolderSelectionResult
        {
            public string requestId;
            public string status;
            public StudioProofSourceCatalog.Folder folder;
            public string diagnostic;
        }

        private static StudioProofApplicationStatus BuildSnapshot()
        {
            var scene = EditorSceneManager.GetSceneByPath(MainScenePath);
            var unavailableReason = StudioProofAttachmentState.GetUnavailableReason(
                EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode, scene);
            if (!string.IsNullOrEmpty(unavailableReason))
                return CreateUnavailable(unavailableReason, unavailableReason == "play_mode"
                    ? "A confirmação fica indisponível durante o Play Mode."
                    : "Abra a cena principal para verificar a aplicação.");

            var applications = new[] { BuildSampleSnapshotSafe(scene, "collect_water"), BuildSampleSnapshotSafe(scene, "fish") };
            var water = applications[0];
            return new StudioProofApplicationStatus
            {
                sessionId = water.sessionId, sampleId = water.sampleId, observedAtUtc = water.observedAtUtc,
                status = water.status, reasonCode = water.reasonCode, diagnostic = water.diagnostic,
                destination = water.destination, document = water.document, sceneDirty = water.sceneDirty,
                appliedRevision = water.appliedRevision, currentStateHash = water.currentStateHash,
                appliedStateHash = water.appliedStateHash, destinationState = water.destinationState,
                applications = applications
            };
        }

        private static StudioProofApplicationStatus BuildSampleSnapshotSafe(Scene scene, string sampleId)
        {
            var destinationState = BuildDestinationStateSafe(scene, sampleId);
            StudioProofApplicationStatus status;
            try { status = BuildSampleSnapshot(scene, sampleId); }
            catch (Exception exception)
            {
                status = CreateUnavailable("sample_unavailable", exception.Message);
                status.sampleId = sampleId;
                var fields = StudioProofAttachmentState.GetAttachmentFields(sampleId);
                status.destination = new StudioProofApplicationDestination { npcId = "world_ivo", activityId = fields.activityId };
                status.document = new StudioProofApplicationDocument { id = fields.documentId };
            }
            status.destinationState = destinationState;
            return status;
        }

        private static StudioProofDestinationState BuildDestinationStateSafe(Scene scene, string sampleId)
        {
            try { return BuildDestinationState(scene, sampleId); }
            catch (Exception exception) { return new StudioProofDestinationState { status = "unavailable", reasonCode = "binding_unavailable", diagnostic = exception.Message }; }
        }

        private static StudioProofDestinationState BuildDestinationState(Scene scene, string sampleId)
        {
            var fields = StudioProofAttachmentState.GetAttachmentFields(sampleId);
            var controller = StudioProofAttachmentState.ResolveUniqueWorldIvoController(scene);
            var serializedController = new SerializedObject(controller);
            serializedController.Update();
            var ports = serializedController.FindProperty("activityPorts")?.objectReferenceValue as NpcUnityActivityPorts;
            if (!ports || ports.gameObject.scene != scene) throw new InvalidOperationException("O binding activityPorts de world_ivo está indisponível.");
            var root = PrefabUtility.GetOutermostPrefabInstanceRoot(ports.gameObject);
            var source = root ? PrefabUtility.GetCorrespondingObjectFromSource(root) as GameObject : null;
            var ivo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Moradores060/IvoBatista.prefab");
            if (!source || !ivo || source != ivo) throw new InvalidOperationException("O binding não pertence ao prefab de Ivo.");
            var animator = root.GetComponentInChildren<Animator>(true);
            if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                throw new InvalidOperationException("O binding não possui Avatar Humanoid válido.");
            var state = StudioProofAttachmentState.Read(ports, sampleId);
            var enabled = true;
            if (!string.IsNullOrEmpty(fields.overrideEnabled))
            {
                var serialized = new SerializedObject(ports);
                serialized.Update();
                var property = serialized.FindProperty(fields.overrideEnabled);
                enabled = property != null && property.boolValue;
            }
            var matches = enabled && !string.IsNullOrEmpty(state.appliedRevision) &&
                !string.IsNullOrEmpty(state.appliedStateHash) && state.currentStateHash == state.appliedStateHash;
            return new StudioProofDestinationState
            {
                status = matches ? "applied" : "not_applied",
                reasonCode = matches ? "" : !enabled ? "fish_override_disabled" :
                    string.IsNullOrEmpty(state.appliedRevision) ? "no_applied_revision" : "destination_state_mismatch",
                diagnostic = "", sceneDirty = scene.isDirty, overrideEnabled = enabled,
                appliedRevision = state.appliedRevision, currentStateHash = state.currentStateHash, appliedStateHash = state.appliedStateHash,
                destination = new StudioProofApplicationDestination { globalObjectId = GlobalObjectId.GetGlobalObjectIdSlow(ports).ToString(),
                    scenePath = scene.path, sceneName = scene.name, npcId = "world_ivo", activityId = fields.activityId }
            };
        }

        private static StudioProofApplicationStatus BuildSampleSnapshot(Scene scene, string sampleId)
        {
            var fields = StudioProofAttachmentState.GetAttachmentFields(sampleId);
            var references = ReadCurrentReferences(StudioProofAttachmentImporter.ResolveSamplePaths(sampleId), sampleId);
            var ports = StudioProofAttachmentState.ResolveWorldIvoBinding(scene, references.document, references.manifest);
            var state = StudioProofAttachmentState.Read(ports, sampleId);
            state.documentId = references.document.id;
            var expectedHash = StudioProofAttachmentState.ComputeDocumentStateHash(references.document);
            bool overrideEnabled = true;
            if (!string.IsNullOrEmpty(fields.overrideEnabled))
            {
                var serialized = new SerializedObject(ports);
                serialized.Update();
                var overrideProperty = serialized.FindProperty(fields.overrideEnabled);
                overrideEnabled = overrideProperty != null && overrideProperty.boolValue;
            }
            var documentMatches = !string.IsNullOrEmpty(references.document.revision) && overrideEnabled &&
                state.appliedRevision == references.document.revision &&
                state.currentStateHash == expectedHash && state.appliedStateHash == state.currentStateHash;
            var reason = !overrideEnabled ? "fish_override_disabled" :
                documentMatches ? "" : ResolveMismatchReason(references.document, state, expectedHash);
            return new StudioProofApplicationStatus
            {
                sessionId = SessionId,
                sampleId = sampleId,
                observedAtUtc = DateTime.UtcNow.ToString("o"),
                status = documentMatches ? "applied" : "not_applied",
                reasonCode = reason,
                diagnostic = "",
                destination = new StudioProofApplicationDestination
                {
                    globalObjectId = GlobalObjectId.GetGlobalObjectIdSlow(ports).ToString(),
                    scenePath = scene.path,
                    sceneName = scene.name,
                    npcId = "world_ivo",
                    activityId = fields.activityId
                },
                document = new StudioProofApplicationDocument
                {
                    id = references.document.id,
                    revision = references.document.revision,
                    generationId = references.document.generationId
                },
                sceneDirty = scene.isDirty,
                appliedRevision = state.appliedRevision,
                currentStateHash = state.currentStateHash,
                appliedStateHash = state.appliedStateHash
            };
        }

        private static string ResolveMismatchReason(StudioProofAttachmentApplier.AttachmentDocument document,
            StudioProofAttachmentState.Snapshot state, string expectedHash)
        {
            if (state.appliedRevision != document.revision) return "revision_mismatch";
            if (state.currentStateHash != expectedHash) return "destination_state_mismatch";
            return "registered_hash_mismatch";
        }

        private static CurrentReferences ReadCurrentReferences(StudioProofAttachmentImporter.SamplePaths paths, string sampleId)
        {
            var manifestSignature = GetFileSignature(paths.manifest);
            if (!ReferenceCaches.TryGetValue(sampleId, out var cache))
            {
                cache = new ReferenceCache();
                ReferenceCaches.Add(sampleId, cache);
            }
            if (cache.manifest == null || cache.manifestSignature != manifestSignature)
            {
                cache.manifestJson = File.ReadAllText(paths.manifest);
                cache.manifest = JsonConvert.DeserializeObject<StudioProofAttachmentApplier.PreviewManifest>(cache.manifestJson);
                cache.manifestSignature = manifestSignature;
                cache.validatedSignature = null;
                cache.documentSignature = null;
                cache.document = null;
            }

            var characterPath = Path.Combine(paths.previews, cache.manifest.character.previewPath);
            var propPath = Path.Combine(paths.previews, cache.manifest.props[0].previewPath);
            var integritySignature = manifestSignature + "|" + GetFileSignature(characterPath) + "|" + GetFileSignature(propPath);
            if (cache.validatedSignature != integritySignature)
            {
                StudioProofAttachmentApplier.ValidateManifestHashes(paths.previews, cache.manifestJson, cache.manifest);
                cache.validatedSignature = integritySignature;
                cache.documentSignature = null;
                cache.document = null;
            }

            var documentSignature = GetFileSignature(paths.document);
            if (cache.document == null || cache.documentSignature != documentSignature)
            {
                cache.document = JsonConvert.DeserializeObject<StudioProofAttachmentApplier.AttachmentDocument>(
                    File.ReadAllText(paths.document));
                if (cache.document.id != StudioProofAttachmentState.GetAttachmentFields(sampleId).documentId)
                    throw new InvalidOperationException("O documento não corresponde à amostra " + sampleId + ".");
                StudioProofAttachmentApplier.ValidateDocumentAndResolve(cache.manifest, cache.document);
                cache.documentSignature = documentSignature;
            }
            return new CurrentReferences { manifest = cache.manifest, document = cache.document };
        }

        private static string GetFileSignature(string path)
        {
            var info = new FileInfo(path);
            if (!info.Exists) throw new FileNotFoundException("Studio Proof reference is missing.", path);
            return info.Length.ToString() + ":" + info.CreationTimeUtc.Ticks.ToString() + ":" + info.LastWriteTimeUtc.Ticks.ToString();
        }

        private static StudioProofApplicationStatus CreateUnavailable(string reasonCode, string diagnostic)
        {
            return new StudioProofApplicationStatus
            {
                sessionId = SessionId,
                observedAtUtc = DateTime.UtcNow.ToString("o"),
                status = "unavailable",
                reasonCode = reasonCode,
                diagnostic = diagnostic
            };
        }

        private static void WriteSnapshot(StudioProofApplicationStatus status)
        {
            status.sessionId = SessionId;
            status.observedAtUtc = DateTime.UtcNow.ToString("o");
            var paths = StudioProofAttachmentApplier.GetToolPaths();
            var path = Path.Combine(Path.GetDirectoryName(paths.document), "unity-application-status.json");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temporary = path + "." + SessionId + ".tmp";
            File.WriteAllText(temporary, JsonConvert.SerializeObject(status, Formatting.Indented), new System.Text.UTF8Encoding(false));
            if (!File.Exists(path))
            {
                File.Move(temporary, path);
                return;
            }
            try
            {
                File.Replace(temporary, path, null);
            }
            catch (PlatformNotSupportedException)
            {
                File.Delete(path);
                File.Move(temporary, path);
            }
        }

        private static void RequestHeartbeat() => nextHeartbeatAt = 0;
        private static void OnSceneOpened(Scene scene, OpenSceneMode mode) => RequestHeartbeat();
        private static void OnSceneClosed(Scene scene) => RequestHeartbeat();
        private static void OnPlayModeChanged(PlayModeStateChange state) => RequestHeartbeat();
        private static void OnBeforeAssemblyReload() => PublishUnavailable("editor_reloading");
        private static void OnQuitting() => PublishUnavailable("editor_closed");

        private static void PublishUnavailable(string reasonCode)
        {
            try { WriteSnapshot(CreateUnavailable(reasonCode, "O Unity Editor está encerrando ou recarregando scripts.")); }
            catch { }
        }

        private sealed class CurrentReferences
        {
            public StudioProofAttachmentApplier.PreviewManifest manifest;
            public StudioProofAttachmentApplier.AttachmentDocument document;
        }

        private sealed class ReferenceCache
        {
            public string manifestSignature, validatedSignature, documentSignature, manifestJson;
            public StudioProofAttachmentApplier.PreviewManifest manifest;
            public StudioProofAttachmentApplier.AttachmentDocument document;
        }
    }
}
