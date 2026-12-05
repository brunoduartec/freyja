using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Freyja.InteractionProfiles.Editor;
using Freyja.NpcScheduling.Editor;
using Freyja.NpcScheduling.Unity;
using Freyja.Studio.Actions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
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
        private static bool preparationInFlight;
        private static bool applicationInFlight;
        private static bool actionImportInFlight;
        private static bool actionPublishInFlight;
        private static bool scheduleDayInFlight;
        private static bool animationFoldersInFlight;
        private static bool animationBatchInFlight;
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
            if (!preparationInFlight)
            {
                try { ProcessPreparationRequest(); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
            if (!applicationInFlight)
            {
                try { ProcessAttachmentApplicationRequest(); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
            if (!actionImportInFlight)
            {
                try { ProcessActionImportRequest(); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
            if (!actionPublishInFlight)
            {
                try { ProcessActionPublishRequest(); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
            if (!scheduleDayInFlight)
            {
                try { ProcessScheduleDayRequest(); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
            // Perfil de interação (spec 132, T009): um pedido por vez; o consumidor fica em Editor/InteractionProfiles.
            try
            {
                InteractionApplyBridge.Process(FolderBridgeRoot, StudioProofAttachmentApplier.GetToolPaths().previews,
                    () => EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode, StudioProofInteractionCatalog.Build);
            }
            catch (Exception exception) { Debug.LogException(exception); }
            if (!animationFoldersInFlight)
            {
                animationFoldersInFlight = true;
                try { HandleAnimationFoldersRequest(FolderBridgeRoot); }
                catch (Exception exception) { Debug.LogException(exception); }
                finally { animationFoldersInFlight = false; }
            }
            if (!animationBatchInFlight)
            {
                animationBatchInFlight = true;
                try { HandleAnimationPrepareBatchRequest(FolderBridgeRoot); }
                catch (Exception exception) { Debug.LogException(exception); }
                finally { animationBatchInFlight = false; }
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

        private static void ProcessAttachmentApplicationRequest()
        {
            var requestPath = Path.Combine(FolderBridgeRoot, "attachment-apply-request.json");
            if (!File.Exists(requestPath)) return;
            applicationInFlight = true;
            StudioAttachmentApplyRequest request = null;
            try
            {
                request = JsonConvert.DeserializeObject<StudioAttachmentApplyRequest>(File.ReadAllText(requestPath));
                ValidateAttachmentApplicationRequest(request);
                if (DateTime.TryParse(request.createdAtUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out var createdAt) &&
                    (DateTime.UtcNow - createdAt.ToUniversalTime()).TotalMinutes >= 3)
                    throw new InvalidOperationException("A solicitação de aplicação expirou.");
                var scene = EditorSceneManager.GetSceneByPath(MainScenePath);
                var unavailable = StudioProofAttachmentState.GetUnavailableReason(
                    EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode, scene);
                if (!string.IsNullOrEmpty(unavailable))
                    throw new InvalidOperationException(unavailable == "play_mode"
                        ? "Saia do Play Mode para aplicar o encaixe."
                        : "Abra a cena principal para aplicar o encaixe.");
                var controller = StudioProofAttachmentState.ResolveUniqueWorldIvoController(scene);
                var serializedController = new SerializedObject(controller);
                serializedController.Update();
                var ports = serializedController.FindProperty("activityPorts")?.objectReferenceValue as NpcUnityActivityPorts;
                if (!ports || ports.gameObject.scene != scene)
                    throw new InvalidOperationException("O binding activityPorts de world_ivo está indisponível.");
                var prepared = StudioProofAttachmentImporter.PrepareStored(ports, request.documentId);
                if (prepared.sampleId != request.sampleId || prepared.document.revision != request.revision)
                    throw new InvalidOperationException("A revisão salva mudou antes da aplicação. Salve novamente e tente outra vez.");

                var response = new StudioAttachmentApplyResponse
                {
                    requestId = request.requestId, documentId = request.documentId, revision = request.revision,
                    sampleId = request.sampleId, destination = CreateApplicationDestination(prepared),
                    currentStateHash = prepared.currentStateHash, observedAtUtc = DateTime.UtcNow.ToString("o")
                };
                if (StudioProofAttachmentImporter.IsAlreadyApplied(prepared))
                {
                    response.status = "already-applied";
                    response.diagnostic = "A mesma revisão já está aplicada no destino.";
                    WriteAttachmentApplicationResponse(response);
                    return;
                }
                if (request.choice == "replace" &&
                    !string.Equals(request.expectedStateHash, prepared.currentStateHash, StringComparison.Ordinal))
                {
                    response.status = "conflict";
                    response.diagnostic = "O destino mudou depois da confirmação. Revise a divergência atual antes de substituir.";
                    WriteAttachmentApplicationResponse(response);
                    return;
                }
                if (request.choice == "apply" && prepared.hasLocalDivergence)
                {
                    response.status = "conflict";
                    response.diagnostic = "A configuração local diverge da revisão salva. Escolha manter Unity ou substituir.";
                    WriteAttachmentApplicationResponse(response);
                    return;
                }
                StudioProofAttachmentImporter.ApplyPrepared(prepared);
                if (!StudioProofAttachmentImporter.IsAlreadyApplied(StudioProofAttachmentImporter.PrepareStored(ports, request.documentId)))
                    throw new InvalidOperationException("O Editor salvou a cena, mas a releitura não confirmou a revisão solicitada.");
                response.status = "applied";
                response.diagnostic = "A revisão foi aplicada e salva na cena principal.";
                response.currentStateHash = prepared.nextStateHash;
                response.appliedAtUtc = DateTime.UtcNow.ToString("o");
                WriteAttachmentApplicationResponse(response);
                RequestHeartbeat();
            }
            catch (Exception exception)
            {
                WriteAttachmentApplicationResponse(new StudioAttachmentApplyResponse
                {
                    requestId = request?.requestId ?? "", documentId = request?.documentId ?? "",
                    revision = request?.revision ?? "", sampleId = request?.sampleId ?? "",
                    status = "failed", diagnostic = exception.Message, observedAtUtc = DateTime.UtcNow.ToString("o")
                });
            }
            finally
            {
                if (File.Exists(requestPath)) File.Delete(requestPath);
                applicationInFlight = false;
            }
        }

        // Importação de ação pela ponte (spec 116): um pedido por vez; o Editor só responde, sem diálogos.
        private static void ProcessActionImportRequest()
        {
            if (!File.Exists(Path.Combine(FolderBridgeRoot, "action-import-request.json"))) return;
            actionImportInFlight = true;
            try
            {
                HandleActionImportRequest(FolderBridgeRoot, Path.Combine(StudioProofAttachmentApplier.GetToolPaths().previews, "source-catalog.json"));
            }
            finally
            {
                actionImportInFlight = false;
            }
        }

        // Retrato da Rotina (spec 127): um pedido por vez; sem diálogos; lê os dados atuais do projeto.
        private static void ProcessScheduleDayRequest()
        {
            if (!File.Exists(Path.Combine(FolderBridgeRoot, "schedule-day-request.json"))) return;
            scheduleDayInFlight = true;
            try
            {
                HandleScheduleDayRequest(FolderBridgeRoot, LoadScheduleDayInputsFromProject);
            }
            finally
            {
                scheduleDayInFlight = false;
            }
        }

        // Status: ok | refused (contexto inválido ou dados recusados pelo loader) | expired | failed.
        internal static void HandleScheduleDayRequest(string bridgeRoot, Func<ScheduleDayInputs> loadInputs)
        {
            var requestPath = Path.Combine(bridgeRoot, "schedule-day-request.json");
            if (!File.Exists(requestPath)) return;
            ScheduleDayRequest request = null;
            string status = "failed", diagnostic = null;
            JObject day = null;
            try
            {
                request = JsonConvert.DeserializeObject<ScheduleDayRequest>(File.ReadAllText(requestPath));
                if (request == null || !Guid.TryParse(request.requestId, out _) || string.IsNullOrEmpty(request.dayOfWeek))
                    throw new ArgumentException("Solicitação de rotina inválida.");
                if (DateTime.TryParse(request.createdAtUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out var createdAt) &&
                    (DateTime.UtcNow - createdAt.ToUniversalTime()).TotalMinutes >= 3)
                {
                    status = "expired";
                    throw new InvalidOperationException("A solicitação de rotina expirou.");
                }
                var inputs = loadInputs();
                var context = new ScheduleDayContext
                {
                    dayOfWeek = request.dayOfWeek, weather = request.weather, flags = request.flags?.ToList() ?? new List<string>()
                };
                string error;
                if (!StudioScheduleDayExporter.TryValidateContext(inputs, context, out error))
                {
                    status = "refused";
                    throw new ArgumentException(error);
                }
                var portrait = StudioScheduleDayExporter.Build(inputs, context, DateTime.UtcNow.ToString("o"));
                day = JObject.Parse(StudioScheduleDayExporter.ToJson(portrait));
                status = "ok";
                diagnostic = "Retrato do dia gerado pelo resolvedor do Unity.";
            }
            catch (ArgumentException exception)
            {
                if (status == "failed") status = "refused";
                diagnostic = exception.Message;
            }
            catch (Exception exception)
            {
                diagnostic = exception.Message;
            }
            finally
            {
                if (File.Exists(requestPath)) File.Delete(requestPath);
            }
            WriteScheduleDayResponse(bridgeRoot, new ScheduleDayResponse
            {
                requestId = request?.requestId ?? "", status = status, diagnostic = diagnostic ?? "",
                observedAtUtc = DateTime.UtcNow.ToString("o"), day = day,
            });
        }

        // Dados do projeto pelo validador do Schedule Editor: os mesmos documentos e o mesmo loader do jogo.
        private static ScheduleDayInputs LoadScheduleDayInputsFromProject()
        {
            var repository = new NpcScheduleEditorRepository();
            repository.Refresh();
            var inputs = new ScheduleDayInputs
            {
                actionLibrary = AssetDatabase.LoadAssetAtPath<StudioActionLibrary>("Assets/_Project/Studio/Actions/StudioActionLibrary.asset"),
            };
            foreach (NpcScheduleDocument document in repository.Documents)
            {
                var item = new KeyValuePair<string, string>(document.AssetPath, document.Text);
                switch (document.Kind)
                {
                    case NpcScheduleDocumentKind.Catalog: inputs.activitiesJson = document.Text; break;
                    case NpcScheduleDocumentKind.Recipes: inputs.recipesJson = document.Text; break;
                    case NpcScheduleDocumentKind.Template: inputs.templates.Add(item); break;
                    case NpcScheduleDocumentKind.Npc: inputs.npcs.Add(item); break;
                    case NpcScheduleDocumentKind.Override: inputs.overrides.Add(item); break;
                }
                if (document.ValidationStatus == "válido") continue;
                inputs.validatorDiagnostics.Add(new ScheduleDayDiagnosticInput
                {
                    scope = document.Kind == NpcScheduleDocumentKind.Npc ? document.Id : "",
                    code = document.ValidationReason.IndexOf("receita", StringComparison.Ordinal) >= 0 ? "recipe_missing"
                        : document.ValidationReason.IndexOf("destino", StringComparison.Ordinal) >= 0 ? "target_unresolved" : "validator",
                    message = document.AssetPath + ": " + document.ValidationReason,
                });
            }
            return inputs;
        }

        private static void WriteScheduleDayResponse(string bridgeRoot, ScheduleDayResponse response)
        {
            Directory.CreateDirectory(bridgeRoot);
            var path = Path.Combine(bridgeRoot, "schedule-day-response.json");
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, JsonConvert.SerializeObject(response, Formatting.Indented));
                if (File.Exists(path)) File.Replace(temporary, path, null); else File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        // Publicação de ação (spec 155): um pedido por vez; a decisão fica em StudioProofActionPublishBridge.
        private static void ProcessActionPublishRequest()
        {
            if (!File.Exists(Path.Combine(FolderBridgeRoot, StudioProofActionPublishBridge.RequestFileName))) return;
            actionPublishInFlight = true;
            try { StudioProofActionPublishBridge.Handle(FolderBridgeRoot); }
            finally { actionPublishInFlight = false; }
        }

        [Serializable] internal sealed class ScheduleDayRequest { public string requestId; public string createdAtUtc; public string dayOfWeek; public string weather; public string[] flags; }
        [Serializable] internal sealed class ScheduleDayResponse { public string requestId; public string status; public string diagnostic; public string observedAtUtc; public JObject day; }

        // Recusas (Play Mode, pedido inválido ou expirado, revisão diferente, destino fora de Assets/_Project)
        // deixam a biblioteca e os assets como estavam. Sucesso e "já aplicada" também gravam a resposta.
        internal static void HandleActionImportRequest(string bridgeRoot, string catalogPath)
        {
            var requestPath = Path.Combine(bridgeRoot, "action-import-request.json");
            if (!File.Exists(requestPath)) return;
            StudioActionImportRequest request = null;
            string status, diagnostic;
            try
            {
                request = JsonConvert.DeserializeObject<StudioActionImportRequest>(File.ReadAllText(requestPath));
                ValidateActionImportRequest(request);
                if (DateTime.TryParse(request.createdAtUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out var createdAt) &&
                    (DateTime.UtcNow - createdAt.ToUniversalTime()).TotalMinutes >= 3)
                    throw new InvalidOperationException("A solicitação de importação expirou.");
                if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
                    throw new InvalidOperationException("Saia do Play Mode para importar a ação.");
                var prepared = StudioProofActionImporter.Prepare(request.documentJson, catalogPath, request.destinationPath);
                if ((string)prepared.document["revision"] != request.revision)
                    throw new InvalidOperationException("A revisão solicitada não é a revisão do documento.");
                if (prepared.alreadyApplied)
                {
                    status = "already-applied";
                    diagnostic = "A mesma revisão já está importada no destino.";
                }
                else
                {
                    try { StudioProofActionImporter.Apply(prepared); }
                    catch (Exception exception)
                    {
                        WriteActionImportResponse(request, "failed", exception.Message);
                        return;
                    }
                    status = "applied";
                    diagnostic = "A ação foi importada e registrada na biblioteca.";
                }
            }
            catch (Exception exception)
            {
                status = "refused";
                diagnostic = exception.Message;
            }
            finally
            {
                if (File.Exists(requestPath)) File.Delete(requestPath);
            }
            WriteActionImportResponse(request, status, diagnostic, bridgeRoot);
        }

        private static void ValidateActionImportRequest(StudioActionImportRequest request)
        {
            if (request == null || !Guid.TryParse(request.requestId, out _) || !Guid.TryParse(request.actionId, out _) ||
                !System.Text.RegularExpressions.Regex.IsMatch(request.revision ?? "", "^[a-f0-9]{64}$") ||
                string.IsNullOrEmpty(request.documentJson) || string.IsNullOrEmpty(request.destinationPath) ||
                !request.destinationPath.StartsWith("Assets/_Project/", StringComparison.Ordinal) ||
                !request.destinationPath.EndsWith(".asset", StringComparison.Ordinal) || request.destinationPath.Contains(".."))
                throw new InvalidOperationException("Solicitação de importação inválida.");
        }

        private static void WriteActionImportResponse(StudioActionImportRequest request, string status, string diagnostic, string bridgeRoot = null)
        {
            var root = bridgeRoot ?? FolderBridgeRoot;
            Directory.CreateDirectory(root);
            var response = new StudioActionImportResponse
            {
                requestId = request?.requestId ?? "", actionId = request?.actionId ?? "", revision = request?.revision ?? "",
                destinationPath = request?.destinationPath ?? "", status = status, diagnostic = diagnostic,
                observedAtUtc = DateTime.UtcNow.ToString("o"),
            };
            var path = Path.Combine(root, "action-import-response.json");
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, JsonConvert.SerializeObject(response, Formatting.Indented));
                if (File.Exists(path)) File.Replace(temporary, path, null); else File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        private static void ValidateAttachmentApplicationRequest(StudioAttachmentApplyRequest request)
        {
            if (request == null || !Guid.TryParse(request.requestId, out _) || !Guid.TryParse(request.documentId, out _) ||
                !Guid.TryParse(request.revision, out _) || (request.sampleId != "collect_water" && request.sampleId != "fish") ||
                (request.choice != "apply" && request.choice != "replace"))
                throw new InvalidOperationException("Solicitação de aplicação inválida.");
            if (request.choice == "replace" && (string.IsNullOrEmpty(request.expectedStateHash) ||
                request.expectedStateHash.Length != 64 || !request.expectedStateHash.All(Uri.IsHexDigit)))
                throw new InvalidOperationException("A substituição exige o estado confirmado do conflito.");
        }

        private static StudioProofApplicationDestination CreateApplicationDestination(StudioProofAttachmentImporter.PreparedImport prepared)
        {
            return new StudioProofApplicationDestination
            {
                globalObjectId = GlobalObjectId.GetGlobalObjectIdSlow(prepared.ports).ToString(),
                scenePath = prepared.scene.path, sceneName = prepared.scene.name,
                npcId = "world_ivo", activityId = prepared.activityId
            };
        }

        private static void WriteAttachmentApplicationResponse(StudioAttachmentApplyResponse response)
        {
            Directory.CreateDirectory(FolderBridgeRoot);
            var path = Path.Combine(FolderBridgeRoot, "attachment-apply-response.json");
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, JsonConvert.SerializeObject(response, Formatting.Indented));
                if (File.Exists(path)) File.Replace(temporary, path, null); else File.Move(temporary, path);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }

        private static void ProcessPreparationRequest()
        {
            var requestPath = Path.Combine(FolderBridgeRoot, "source-preparation-request.json");
            if (!File.Exists(requestPath)) return;
            preparationInFlight = true;
            var request = default(StudioPreparationRequest);
            try
            {
                request = JsonUtility.FromJson<StudioPreparationRequest>(File.ReadAllText(requestPath));
                ValidatePreparationRequest(request);
                if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
                    throw new InvalidOperationException("Saia do Play Mode para preparar recursos.");
                var folders = StudioProofSourceCatalog.LoadFolders();
                var discovered = StudioProofSourceCatalog.Discover(folders);
                var requested = new List<StudioProofSourceCatalog.Item>();
                var outcomes = new List<StudioPreparationOutcome>();
                foreach (var item in request.items)
                {
                    try { requested.Add(ResolveRequestedItem(item, discovered)); }
                    catch (Exception exception)
                    {
                        outcomes.Add(new StudioPreparationOutcome
                        {
                            id = item.id, type = item.type, status = "failed", diagnostic = exception.Message
                        });
                    }
                }
                if (requested.Count > 0)
                {
                    try
                    {
                        var character = StudioProofExporter.ResolvePreparationCharacter(request.characterId, discovered);
                        outcomes.AddRange(ToPreparationOutcomes(StudioProofExporter.PrepareSelectedSources(requested, character)));
                    }
                    catch (Exception exception)
                    {
                        outcomes.AddRange(requested.Select(item => new StudioPreparationOutcome
                        {
                            id = item.id, type = item.type, status = "failed", diagnostic = exception.Message
                        }));
                    }
                }
                var byIdentity = outcomes.ToDictionary(item => item.type + ":" + item.id, StringComparer.Ordinal);
                var orderedOutcomes = request.items.Select(item => byIdentity[item.type + ":" + item.id]).ToList();
                var response = BuildPreparationResponse(request.requestId, orderedOutcomes);
                WritePreparationResponse(response);
            }
            catch (Exception exception)
            {
                var expired = exception.Message.IndexOf("expirou", StringComparison.OrdinalIgnoreCase) >= 0;
                WritePreparationResponse(new StudioPreparationResponse
                {
                    requestId = request?.requestId ?? "",
                    status = expired ? "expired" : "failed",
                    diagnostic = exception.Message,
                    items = request?.items?.Select(item => new StudioPreparationOutcome
                    {
                        id = item.id, type = item.type, status = "failed", diagnostic = exception.Message
                    }).ToArray() ?? Array.Empty<StudioPreparationOutcome>()
                });
            }
            finally
            {
                if (File.Exists(requestPath)) File.Delete(requestPath);
                preparationInFlight = false;
            }
        }

        private static void ValidatePreparationRequest(StudioPreparationRequest request)
        {
            if (request == null || !Guid.TryParse(request.requestId, out _) || request.items == null ||
                request.items.Length == 0 || request.items.Length > 8)
                throw new InvalidOperationException("Solicitação de preparação inválida.");
            if (DateTime.TryParse(request.createdAtUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out var createdAt) &&
                (DateTime.UtcNow - createdAt.ToUniversalTime()).TotalMinutes >= 3)
                throw new InvalidOperationException("A solicitação de preparação expirou.");
            if (request.items.Any(item => item == null || (item.type != "animation" && item.type != "prop" && item.type != "model") ||
                !IsStableIdentity(item.id)) || request.items.GroupBy(item => item.id + ":" + item.type).Any(group => group.Count() > 1))
                throw new InvalidOperationException("A solicitação contém categoria ou identidade inválida.");
            if (request.items.Any(item => item.type == "animation") && !IsStableIdentity(request.characterId))
                throw new InvalidOperationException("Escolha um modelo de personagem antes de preparar animações.");
        }

        private static bool IsStableIdentity(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            var separator = value.IndexOf(':');
            return separator > 0 && separator < value.Length - 1 && Guid.TryParse(value.Substring(0, separator), out _) &&
                   long.TryParse(value.Substring(separator + 1), out _);
        }

        private static StudioProofSourceCatalog.Item ResolveRequestedItem(StudioPreparationItem requested,
            List<StudioProofSourceCatalog.Item> discovered)
        {
            var item = discovered.FirstOrDefault(candidate => candidate.type == requested.type && candidate.id == requested.id);
            if (item == null) throw new InvalidOperationException("Recurso ausente, fora da pasta configurada ou de categoria incompatível: " + requested.id);
            return item;
        }

        private static IEnumerable<StudioPreparationOutcome> ToPreparationOutcomes(
            IEnumerable<StudioProofSourceCatalog.Item> prepared)
        {
            return prepared.Select(item => new StudioPreparationOutcome
            {
                id = item.id, type = item.type, status = item.status, diagnostic = item.diagnostic, previewPath = item.previewPath
            });
        }

        private static StudioPreparationResponse BuildPreparationResponse(string requestId,
            List<StudioPreparationOutcome> outcomes)
        {
            var ready = outcomes.Count(item => item.status == "ready");
            return new StudioPreparationResponse
            {
                requestId = requestId,
                status = ready == outcomes.Count ? "completed" : ready == 0 ? "failed" : "partial",
                generationId = ReadPublishedGenerationId(), items = outcomes.ToArray()
            };
        }

        private static string ReadPublishedGenerationId()
        {
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tools/FreyjaStudioProof/previews/source-catalog.json"));
            if (!File.Exists(path)) return "";
            try { return JsonUtility.FromJson<StudioProofSourceCatalog.Manifest>(File.ReadAllText(path))?.generationId ?? ""; }
            catch { return ""; }
        }

        private static void WritePreparationResponse(StudioPreparationResponse response)
        {
            Directory.CreateDirectory(FolderBridgeRoot);
            var path = Path.Combine(FolderBridgeRoot, "source-preparation-response.json");
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, JsonUtility.ToJson(response, true));
                if (File.Exists(path)) File.Replace(temporary, path, null); else File.Move(temporary, path);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }

        /// <summary>Pedido da lista de pastas de animação (spec 130): substitui a lista inteira, grava, regenera o catálogo e responde com diagnósticos e sugestões.</summary>
        internal static void HandleAnimationFoldersRequest(string bridgeRoot)
        {
            var requestPath = Path.Combine(bridgeRoot, "animation-folders-request.json");
            if (!File.Exists(requestPath)) return;
            AnimationFoldersRequest request = null;
            var response = new AnimationFoldersResponse { status = "failed" };
            try
            {
                request = JsonConvert.DeserializeObject<AnimationFoldersRequest>(File.ReadAllText(requestPath));
                if (request == null || !Guid.TryParse(request.requestId, out _) || (request.animationFolders == null && !request.query))
                    throw new ArgumentException("Solicitação de pastas de animação inválida.");
                response.requestId = request.requestId;
                if (request.query)
                {
                    // Leitura (GET /api/source-folders): devolve a lista atual e as sugestões sem alterar nada nem regenerar o catálogo.
                    var currentList = StudioProofSourceCatalog.ReadPublishedAnimationFolders() ?? StudioProofSourceCatalog.LoadFolders().animationFolders;
                    response.status = "ok";
                    response.animationFolders = currentList;
                    response.suggestions = StudioProofSourceCatalog.SuggestAnimationFolders(currentList).ToArray();
                    return;
                }
                if (DateTime.TryParse(request.createdAtUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out var createdAt) &&
                    (DateTime.UtcNow - createdAt.ToUniversalTime()).TotalMinutes >= 3)
                    throw new InvalidOperationException("A solicitação de pastas de animação expirou.");
                if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
                    throw new InvalidOperationException("Saia do Play Mode para alterar as pastas de animação.");
                var requested = StudioProofSourceCatalog.ValidateAnimationFolderRequest(request.animationFolders
                    .Select(entry => new StudioProofSourceCatalog.AnimationFolderRequestEntry { path = entry?.path, label = entry?.label, enabled = entry == null || entry.enabled }));

                var current = StudioProofSourceCatalog.LoadFolders();
                var previousList = current.animationFolders;
                current.animationFolders = requested.Select(entry =>
                {
                    var folder = StudioProofSourceCatalog.CreateAnimationFolder(entry.path, entry.label);
                    folder.enabled = entry.enabled;
                    return folder;
                }).ToArray();
                try
                {
                    StudioProofSourceCatalog.SaveFolders(current);
                    StudioProofExporter.RefreshPublishedSourceCatalog();
                }
                catch
                {
                    current.animationFolders = previousList;
                    StudioProofSourceCatalog.SaveFolders(current);
                    throw;
                }
                var applied = StudioProofSourceCatalog.ReadPublishedAnimationFolders() ?? StudioProofSourceCatalog.LoadFolders().animationFolders;
                response.status = "ok";
                response.animationFolders = applied;
                response.suggestions = StudioProofSourceCatalog.SuggestAnimationFolders(applied).ToArray();
            }
            catch (ArgumentException exception)
            {
                response.status = "refused";
                response.diagnostic = exception.Message;
            }
            catch (Exception exception)
            {
                response.status = exception.Message.IndexOf("expirou", StringComparison.OrdinalIgnoreCase) >= 0 ? "expired" : "failed";
                response.diagnostic = exception.Message;
            }
            finally
            {
                response.observedAtUtc = DateTime.UtcNow.ToString("o");
                WriteJsonAtomically(Path.Combine(bridgeRoot, "animation-folders-response.json"), JsonUtility.ToJson(response, true));
                if (File.Exists(requestPath)) File.Delete(requestPath);
            }
        }

        /// <summary>Lote de preparação de clipes (spec 130): um pedido por vez, sem diálogos, com progresso por clipe e cancelamento.</summary>
        internal static void HandleAnimationPrepareBatchRequest(string bridgeRoot,
            Action<IList<string>, string, Func<bool>, Action<string, bool, string>> prepare = null)
        {
            var requestPath = Path.Combine(bridgeRoot, "animation-prepare-batch-request.json");
            if (!File.Exists(requestPath)) return;
            var cancelPath = Path.Combine(bridgeRoot, "animation-prepare-batch-cancel.json");
            AnimationPrepareBatchRequest request = null;
            var failures = new List<AnimationBatchFailure>();
            var done = 0;
            var cancelled = false;
            var status = "failed";
            var diagnostic = "";
            try
            {
                request = JsonConvert.DeserializeObject<AnimationPrepareBatchRequest>(File.ReadAllText(requestPath));
                ValidateAnimationBatchRequest(request);
                if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
                    throw new InvalidOperationException("Saia do Play Mode para preparar animações.");
                var requestId = request.requestId;
                Func<bool> cancelRequested = () =>
                {
                    if (cancelled) return true;
                    if (!IsBatchCancelRequested(cancelPath, requestId)) return false;
                    cancelled = true;
                    return true;
                };
                var total = request.ids.Length;
                void Report(string id, bool ok, string reason)
                {
                    done++;
                    if (!ok) failures.Add(new AnimationBatchFailure { id = id, reason = reason ?? "Falha desconhecida." });
                    WriteAnimationBatchResponse(bridgeRoot, requestId, "running", total, done, failures, "");
                }
                WriteAnimationBatchResponse(bridgeRoot, requestId, "running", total, 0, failures, "");
                var run = prepare ?? ((ids, characterId, cancel, onClip) => StudioProofExporter.PrepareAnimationBatch(ids, characterId, cancel, onClip));
                run(request.ids, request.characterId, cancelRequested, Report);
                status = cancelled ? "cancelled" : "done";
            }
            catch (Exception exception)
            {
                status = exception.Message.IndexOf("expirou", StringComparison.OrdinalIgnoreCase) >= 0 ? "expired" : "failed";
                diagnostic = exception.Message;
            }
            finally
            {
                var requestId = request?.requestId ?? "";
                WriteAnimationBatchResponse(bridgeRoot, requestId, status, request?.ids?.Length ?? 0, done, failures, diagnostic);
                if (File.Exists(requestPath)) File.Delete(requestPath);
                if (File.Exists(cancelPath)) File.Delete(cancelPath);
            }
        }

        private static void ValidateAnimationBatchRequest(AnimationPrepareBatchRequest request)
        {
            if (request == null || !Guid.TryParse(request.requestId, out _) || request.ids == null || request.ids.Length == 0 || request.ids.Length > 500)
                throw new ArgumentException("Solicitação de preparação em lote inválida.");
            if (DateTime.TryParse(request.createdAtUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out var createdAt) &&
                (DateTime.UtcNow - createdAt.ToUniversalTime()).TotalMinutes >= 3)
                throw new InvalidOperationException("A solicitação de preparação em lote expirou.");
            if (request.ids.Any(id => !IsStableIdentity(id)) || !string.IsNullOrEmpty(request.characterId) && !IsStableIdentity(request.characterId))
                throw new ArgumentException("A solicitação de preparação em lote contém identidade inválida.");
        }

        private static bool IsBatchCancelRequested(string cancelPath, string requestId)
        {
            try
            {
                if (!File.Exists(cancelPath)) return false;
                var cancel = JsonConvert.DeserializeObject<AnimationPrepareBatchCancel>(File.ReadAllText(cancelPath));
                return cancel != null && string.Equals(cancel.requestId, requestId, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        private static void WriteAnimationBatchResponse(string bridgeRoot, string requestId, string status, int total, int done,
            List<AnimationBatchFailure> failures, string diagnostic)
        {
            var response = new AnimationPrepareBatchResponse
            {
                requestId = requestId ?? "", status = status, total = total, done = done, diagnostic = diagnostic ?? "",
                failed = failures.ToArray(), updatedAtUtc = DateTime.UtcNow.ToString("o")
            };
            WriteJsonAtomically(Path.Combine(bridgeRoot, "animation-prepare-batch-response.json"), JsonUtility.ToJson(response, true));
        }

        private static void WriteJsonAtomically(string path, string json)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, json, new System.Text.UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(temporary, path, null); else File.Move(temporary, path);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }

        [Serializable] internal sealed class AnimationFoldersRequest { public string requestId, createdAtUtc; public bool query; public StudioProofSourceCatalog.AnimationFolderRequestEntry[] animationFolders; }
        [Serializable] internal sealed class AnimationFoldersResponse
        {
            public string requestId, status, diagnostic, observedAtUtc;
            public StudioProofSourceCatalog.AnimationFolder[] animationFolders = Array.Empty<StudioProofSourceCatalog.AnimationFolder>();
            public StudioProofSourceCatalog.AnimationFolderSuggestion[] suggestions = Array.Empty<StudioProofSourceCatalog.AnimationFolderSuggestion>();
        }
        [Serializable] internal sealed class AnimationPrepareBatchRequest { public string requestId, createdAtUtc, characterId; public string[] ids; }
        [Serializable] internal sealed class AnimationPrepareBatchCancel { public string requestId; }
        [Serializable] internal sealed class AnimationBatchFailure { public string id, reason; }
        [Serializable] internal sealed class AnimationPrepareBatchResponse
        {
            public string requestId, status, diagnostic, updatedAtUtc;
            public int total, done;
            public AnimationBatchFailure[] failed = Array.Empty<AnimationBatchFailure>();
        }

        private static void ProcessFolderSelectionRequest()
        {
            var requestPath = Path.Combine(FolderBridgeRoot, "folder-selection-request.json");
            if (!File.Exists(requestPath)) return;
            var request = JsonUtility.FromJson<StudioFolderSelectionRequest>(File.ReadAllText(requestPath));
            if (request == null || !Guid.TryParse(request.requestId, out _) ||
                (request.category != "models" && request.category != "animations" && request.category != "props" &&
                 request.category != "animationOutput" && request.category != "propOutput"))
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
                var label = request.category switch
                {
                    "models" => "modelos",
                    "animations" => "animações",
                    "props" => "props",
                    "animationOutput" => "saída preparada de animações",
                    _ => "saída preparada de props"
                };
                var current = StudioProofSourceCatalog.LoadFolders();
                var currentFolder = GetFolder(current, request.category);
                var start = StudioProofSourceCatalog.ResolveFolder(currentFolder);
                if (string.IsNullOrEmpty(start)) start = Application.dataPath;
                var selectedPath = EditorUtility.OpenFolderPanel("Selecionar pasta de " + label, start, "");
                if (!IsFolderRequestStillPending(requestPath, request.requestId)) return;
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
                if (request.category.EndsWith("Output", StringComparison.Ordinal) && assetPath == "Assets")
                    throw new InvalidOperationException("Escolha uma subpasta de Assets para o destino do catálogo.");
                if ((request.category == "models" || request.category == "props") && assetPath == "Assets")
                    throw new InvalidOperationException("A raiz Assets é ampla demais para " + label + "; escolha uma subpasta dedicada.");
                if (!AssetDatabase.IsValidFolder(assetPath)) throw new InvalidOperationException("A pasta escolhida não existe no projeto Unity.");
                var guid = AssetDatabase.AssetPathToGUID(assetPath);
                if (string.IsNullOrEmpty(guid)) throw new InvalidOperationException("A pasta não possui um GUID de asset válido.");

                var previous = StudioProofSourceCatalog.LoadFolders();
                var chosen = GetFolder(current, request.category);
                chosen.guid = guid;
                chosen.path = assetPath;
                chosen.diagnostic = "";
                SetFolder(current, request.category, chosen);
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

        private static StudioProofSourceCatalog.Folder GetFolder(StudioProofSourceCatalog.Folders folders, string category)
        {
            return category switch
            {
                "models" => folders.models,
                "animations" => folders.animations,
                "props" => folders.props,
                "animationOutput" => folders.animationOutput,
                "propOutput" => folders.propOutput,
                _ => throw new InvalidOperationException("Categoria de pasta inválida.")
            };
        }

        private static void SetFolder(StudioProofSourceCatalog.Folders folders, string category, StudioProofSourceCatalog.Folder folder)
        {
            switch (category)
            {
                case "models": folders.models = folder; break;
                case "animations": folders.animations = folder; break;
                case "props": folders.props = folder; break;
                case "animationOutput": folders.animationOutput = folder; break;
                case "propOutput": folders.propOutput = folder; break;
                default: throw new InvalidOperationException("Categoria de pasta inválida.");
            }
        }

        internal static bool IsFolderRequestStillPending(string requestPath, string requestId)
        {
            try
            {
                if (!File.Exists(requestPath)) return false;
                var current = JsonUtility.FromJson<StudioFolderSelectionRequest>(File.ReadAllText(requestPath));
                return current != null && string.Equals(current.requestId, requestId, StringComparison.Ordinal);
            }
            catch { return false; }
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

        [Serializable] private sealed class StudioPreparationRequest { public string requestId; public string createdAtUtc; public string characterId; public StudioPreparationItem[] items; }
        [Serializable] private sealed class StudioPreparationItem { public string id; public string type; }
        [Serializable] private sealed class StudioPreparationOutcome { public string id; public string type; public string status; public string diagnostic; public string previewPath; }
        [Serializable] private sealed class StudioPreparationResponse { public string requestId; public string status; public string diagnostic; public string generationId; public StudioPreparationOutcome[] items; }
        [Serializable] internal sealed class StudioActionImportRequest { public string requestId; public string actionId; public string revision; public string destinationPath; public string documentJson; public string createdAtUtc; public string status; }
        [Serializable] internal sealed class StudioActionImportResponse { public string requestId; public string actionId; public string revision; public string status; public string diagnostic; public string destinationPath; public string observedAtUtc; }
        private sealed class StudioAttachmentApplyRequest { public string requestId; public string documentId; public string revision; public string sampleId; public string choice; public string expectedStateHash; public string createdAtUtc; public string status; }
        private sealed class StudioAttachmentApplyResponse { public string requestId; public string documentId; public string revision; public string sampleId; public string status; public string diagnostic; public string currentStateHash; public string observedAtUtc; public string appliedAtUtc; public StudioProofApplicationDestination destination; }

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
            var ivo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Characters/Residents/Moradores060/IvoBatista/IvoBatista.prefab");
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
