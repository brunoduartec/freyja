using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.StudioProof.Editor
{
    /// <summary>
    /// Sessão de teste do ui-save-apply (spec 123): guarda uma cópia da cena principal antes do teste
    /// e a restaura no fim, para que aplicar encaixes de verdade não deixe alterações no projeto.
    /// Pedidos chegam por arquivos em Library/FreyjaStudioBridge, como os demais pedidos do Studio.
    /// </summary>
    [InitializeOnLoad]
    internal static class StudioProofTestSession
    {
        internal const string MainScenePath = "Assets/_Project/Scenes/Ilha_Principal.unity";
        private const string RequestFile = "test-session-request.json";
        private const string ResponseFile = "test-session-response.json";
        private const string SessionFolder = "test-session";
        private const string StateFile = "state.json";
        private const string BackupFile = "scene.unity.bak";
        private const double AbandonedAfterMinutes = 15;

        [Serializable] internal sealed class Request { public string requestId; public string action; public string createdAtUtc; }
        [Serializable] internal sealed class Response { public string requestId; public string action; public string status; public string sceneHash; public string diagnostic; }
        [Serializable] internal sealed class State { public string requestId; public string startedAtUtc; public string sceneHash; public string[] attachmentsBefore = Array.Empty<string>(); }
        internal sealed class Result { public string status; public string sceneHash = ""; public string diagnostic = ""; }

        private static double nextPollAt;
        private static bool abandonedWarned;

        static StudioProofTestSession()
        {
            EditorApplication.update += Update;
        }

        private static string BridgeRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/FreyjaStudioBridge"));
        private static string MainSceneFile => Path.GetFullPath(Path.Combine(Application.dataPath, "..", MainScenePath));
        private static string AttachmentsDir => Path.GetFullPath(Path.Combine(Application.dataPath, "_Project/Studio/Attachments"));

        private static string[] ListDocuments(string attachmentsDir) => string.IsNullOrEmpty(attachmentsDir) || !Directory.Exists(attachmentsDir)
            ? Array.Empty<string>()
            : Array.ConvertAll(Directory.GetFiles(attachmentsDir, "*.json"), Path.GetFileName);

        // ---------- Lógica pura (testada no EditMode com diretório temporário) ----------

        internal static bool HasOpenSession(string bridgeRoot) => File.Exists(Path.Combine(bridgeRoot, SessionFolder, StateFile));

        internal static State ReadState(string bridgeRoot)
        {
            var path = Path.Combine(bridgeRoot, SessionFolder, StateFile);
            return File.Exists(path) ? JsonUtility.FromJson<State>(File.ReadAllText(path)) : null;
        }

        internal static Result Begin(string bridgeRoot, string sceneFile, bool sceneDirty, string requestId = "", string attachmentsDir = null)
        {
            if (sceneDirty) return Refused("A cena principal tem alterações não salvas; salve ou descarte antes do teste.");
            if (HasOpenSession(bridgeRoot)) return Refused("Já existe uma sessão de teste aberta. Use Freyja › Studio › Restaurar cena do teste ou Descartar cópia do teste.");
            if (!File.Exists(sceneFile)) return Failed("Cena principal não encontrada: " + sceneFile);
            var folder = Path.Combine(bridgeRoot, SessionFolder);
            Directory.CreateDirectory(folder);
            File.Copy(sceneFile, Path.Combine(folder, BackupFile), true);
            var hash = Hash(sceneFile);
            if (Hash(Path.Combine(folder, BackupFile)) != hash) return Failed("A cópia da cena não confere com o original.");
            WriteAtomic(Path.Combine(folder, StateFile), JsonUtility.ToJson(new State
            {
                requestId = requestId, startedAtUtc = DateTime.UtcNow.ToString("o"), sceneHash = hash,
                attachmentsBefore = ListDocuments(attachmentsDir),
            }, true));
            return new Result { status = "ok", sceneHash = hash };
        }

        internal static Result Restore(string bridgeRoot, string sceneFile, bool sceneDirty, string attachmentsDir = null)
        {
            var state = ReadState(bridgeRoot);
            if (state == null) return Refused("Não há sessão de teste aberta.");
            if (sceneDirty) return Refused("A cena principal tem alterações não salvas; a cópia do teste foi mantida para não apagá-las.");
            var backup = Path.Combine(bridgeRoot, SessionFolder, BackupFile);
            if (!File.Exists(backup)) return Failed("A cópia da cena sumiu de " + backup + ".");
            File.Copy(backup, sceneFile, true);
            var hash = Hash(sceneFile);
            if (hash != state.sceneHash) return Failed($"A cena restaurada não confere com a cópia (esperado {state.sceneHash}, obtido {hash}). A cópia foi mantida.");
            // Documentos de encaixe que surgiram durante a sessão são do teste (o check também os apaga; aqui cobre testes interrompidos).
            var before = new System.Collections.Generic.HashSet<string>(state.attachmentsBefore ?? Array.Empty<string>(), StringComparer.Ordinal);
            foreach (var document in ListDocuments(attachmentsDir))
            {
                if (before.Contains(document)) continue;
                File.Delete(Path.Combine(attachmentsDir, document));
                var meta = Path.Combine(attachmentsDir, document + ".meta");
                if (File.Exists(meta)) File.Delete(meta);
            }
            Directory.Delete(Path.Combine(bridgeRoot, SessionFolder), true);
            return new Result { status = "ok", sceneHash = hash };
        }

        internal static void Discard(string bridgeRoot)
        {
            var folder = Path.Combine(bridgeRoot, SessionFolder);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        internal static string Hash(string file)
        {
            using var sha = SHA256.Create();
            using var stream = File.OpenRead(file);
            var bytes = sha.ComputeHash(stream);
            var builder = new StringBuilder(bytes.Length * 2);
            foreach (var value in bytes) builder.Append(value.ToString("x2"));
            return builder.ToString();
        }

        private static Result Refused(string message) => new Result { status = "refused", diagnostic = message };
        private static Result Failed(string message) => new Result { status = "failed", diagnostic = message };

        private static void WriteAtomic(string path, string contents)
        {
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(temporary, contents + "\n", new UTF8Encoding(false));
            if (File.Exists(path)) File.Delete(path);
            File.Move(temporary, path);
        }

        // ---------- Integração com o Editor ----------

        private static void Update()
        {
            if (EditorApplication.timeSinceStartup < nextPollAt) return;
            nextPollAt = EditorApplication.timeSinceStartup + 0.5;
            try { ProcessRequest(); }
            catch (Exception exception) { Debug.LogException(exception); }
            WarnIfAbandoned();
        }

        private static void ProcessRequest()
        {
            var requestPath = Path.Combine(BridgeRoot, RequestFile);
            if (!File.Exists(requestPath)) return;
            var request = JsonUtility.FromJson<Request>(File.ReadAllText(requestPath));
            File.Delete(requestPath);
            if (request == null || string.IsNullOrEmpty(request.requestId)) return;
            var result = request.action switch
            {
                "begin" => BeginInEditor(request.requestId),
                "end" => RestoreInEditor(),
                _ => Refused("Ação desconhecida: " + request.action),
            };
            WriteAtomic(Path.Combine(BridgeRoot, ResponseFile), JsonUtility.ToJson(new Response
            {
                requestId = request.requestId, action = request.action, status = result.status,
                sceneHash = result.sceneHash, diagnostic = result.diagnostic,
            }, true));
            var log = $"Freyja Studio · sessão de teste {request.action}: {result.status}" + (string.IsNullOrEmpty(result.diagnostic) ? "" : " · " + result.diagnostic);
            if (result.status == "ok") Debug.Log(log); else Debug.LogWarning(log);
        }

        private static Result BeginInEditor(string requestId)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Refused("Saia do Play Mode antes do teste.");
            var scene = SceneManager.GetSceneByPath(MainScenePath);
            if (!scene.IsValid() || !scene.isLoaded) return Refused("Abra " + MainScenePath + " antes do teste.");
            if (SceneManager.sceneCount > 1) return Refused("Feche as cenas aditivas antes do teste; a restauração reabre só a cena principal.");
            abandonedWarned = false;
            return Begin(BridgeRoot, MainSceneFile, scene.isDirty, requestId, AttachmentsDir);
        }

        private static Result RestoreInEditor()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Refused("Saia do Play Mode para restaurar a cena.");
            var scene = SceneManager.GetSceneByPath(MainScenePath);
            var loaded = scene.IsValid() && scene.isLoaded;
            var result = Restore(BridgeRoot, MainSceneFile, loaded && scene.isDirty, AttachmentsDir);
            if (result.status != "ok") return result;
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (loaded) EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            return result;
        }

        private static void WarnIfAbandoned()
        {
            if (abandonedWarned) return;
            var state = ReadState(BridgeRoot);
            if (state == null || !DateTime.TryParse(state.startedAtUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out var started)) return;
            var age = DateTime.UtcNow - started.ToUniversalTime();
            // Logo após abrir o Editor também avisa: um teste não sobrevive a reiniciar o Unity.
            if (age.TotalMinutes < AbandonedAfterMinutes && EditorApplication.timeSinceStartup > 60) return;
            abandonedWarned = true;
            Debug.LogWarning($"Freyja Studio: há uma sessão de teste aberta desde {state.startedAtUtc}. A cena principal pode conter encaixes de teste. " +
                             "Use Freyja › Studio › Restaurar cena do teste (ou Descartar cópia do teste, se quiser manter a cena atual).");
        }

        [MenuItem("Freyja/Studio/Restaurar cena do teste")]
        private static void RestoreMenu()
        {
            var result = RestoreInEditor();
            EditorUtility.DisplayDialog("Restaurar cena do teste",
                result.status == "ok" ? "Cena principal restaurada para a cópia do início do teste." : result.diagnostic, "OK");
        }

        [MenuItem("Freyja/Studio/Restaurar cena do teste", true)]
        [MenuItem("Freyja/Studio/Descartar cópia do teste", true)]
        private static bool HasSessionMenu() => HasOpenSession(BridgeRoot);

        [MenuItem("Freyja/Studio/Descartar cópia do teste")]
        private static void DiscardMenu()
        {
            if (!EditorUtility.DisplayDialog("Descartar cópia do teste",
                    "A cena principal fica como está agora, inclusive com eventuais encaixes de teste. Descartar a cópia?", "Descartar", "Cancelar")) return;
            Discard(BridgeRoot);
            Debug.Log("Freyja Studio: cópia da sessão de teste descartada.");
        }
    }
}
