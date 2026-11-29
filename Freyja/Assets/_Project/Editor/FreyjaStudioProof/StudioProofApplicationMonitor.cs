using System;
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
        private static string cachedManifestSignature;
        private static string cachedValidatedSignature;
        private static string cachedDocumentSignature;
        private static StudioProofAttachmentApplier.PreviewManifest cachedManifest;
        private static StudioProofAttachmentApplier.AttachmentDocument cachedDocument;
        private static string cachedManifestJson;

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

        private static StudioProofApplicationStatus BuildSnapshot()
        {
            var scene = EditorSceneManager.GetSceneByPath(MainScenePath);
            var unavailableReason = StudioProofAttachmentState.GetUnavailableReason(
                EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode, scene);
            if (!string.IsNullOrEmpty(unavailableReason))
                return CreateUnavailable(unavailableReason, unavailableReason == "play_mode"
                    ? "A confirmação fica indisponível durante o Play Mode."
                    : "Abra a cena principal para verificar a aplicação.");

            var paths = StudioProofAttachmentApplier.GetToolPaths();
            var references = ReadCurrentReferences(paths);
            var ports = StudioProofAttachmentState.ResolveWorldIvoBinding(scene, references.document, references.manifest);
            var state = StudioProofAttachmentState.Read(ports);
            var expectedHash = StudioProofAttachmentState.ComputeDocumentStateHash(references.document);
            var documentMatches = !string.IsNullOrEmpty(references.document.revision) &&
                state.appliedRevision == references.document.revision &&
                state.currentStateHash == expectedHash && state.appliedStateHash == state.currentStateHash;

            return new StudioProofApplicationStatus
            {
                sessionId = SessionId,
                observedAtUtc = DateTime.UtcNow.ToString("o"),
                status = documentMatches ? "applied" : "not_applied",
                reasonCode = documentMatches ? "" : ResolveMismatchReason(references.document, state, expectedHash),
                diagnostic = "",
                destination = new StudioProofApplicationDestination
                {
                    globalObjectId = GlobalObjectId.GetGlobalObjectIdSlow(ports).ToString(),
                    scenePath = scene.path,
                    sceneName = scene.name,
                    npcId = "world_ivo",
                    activityId = "collect_water"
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

        private static CurrentReferences ReadCurrentReferences(StudioProofAttachmentApplier.ToolPaths paths)
        {
            var manifestSignature = GetFileSignature(paths.manifest);
            if (cachedManifest == null || cachedManifestSignature != manifestSignature)
            {
                cachedManifestJson = File.ReadAllText(paths.manifest);
                cachedManifest = JsonConvert.DeserializeObject<StudioProofAttachmentApplier.PreviewManifest>(cachedManifestJson);
                cachedManifestSignature = manifestSignature;
                cachedValidatedSignature = null;
                cachedDocumentSignature = null;
                cachedDocument = null;
            }

            var characterPath = Path.Combine(paths.previews, cachedManifest.character.previewPath);
            var propPath = Path.Combine(paths.previews, cachedManifest.props[0].previewPath);
            var integritySignature = manifestSignature + "|" + GetFileSignature(characterPath) + "|" + GetFileSignature(propPath);
            if (cachedValidatedSignature != integritySignature)
            {
                StudioProofAttachmentApplier.ValidateManifestHashes(paths.previews, cachedManifestJson, cachedManifest);
                cachedValidatedSignature = integritySignature;
                cachedDocumentSignature = null;
                cachedDocument = null;
            }

            var documentSignature = GetFileSignature(paths.document);
            if (cachedDocument == null || cachedDocumentSignature != documentSignature)
            {
                cachedDocument = JsonConvert.DeserializeObject<StudioProofAttachmentApplier.AttachmentDocument>(
                    File.ReadAllText(paths.document));
                StudioProofAttachmentApplier.ValidateDocumentAndResolve(cachedManifest, cachedDocument);
                cachedDocumentSignature = documentSignature;
            }
            return new CurrentReferences { manifest = cachedManifest, document = cachedDocument };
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
    }
}
