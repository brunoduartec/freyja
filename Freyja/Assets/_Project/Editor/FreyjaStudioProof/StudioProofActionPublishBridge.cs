using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Freyja.Studio.Actions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Editor
{
    // Ponte do botão Publicar (spec 155, T001). O servidor grava action-publish-request.json; o Editor decide com
    // StudioActionPublisher.Plan/Apply e responde action-publish-response.json. Nada novo na receita.
    internal static class StudioProofActionPublishBridge
    {
        internal const string RequestFileName = "action-publish-request.json";
        internal const string ResponseFileName = "action-publish-response.json";

        [Serializable] internal sealed class ActionPublishRequest
        {
            public string requestId, actionId, revision, activityId, template, capability, createdAtUtc;
            public bool confirm;
        }

        [Serializable] internal sealed class ActionPublishSuggestions { public string activityId, template; }

        [Serializable] internal sealed class ActionPublishResponse
        {
            public string requestId, actionId, revision, status, diagnostic, activityId, template, capability, diff, recipeHash, observedAtUtc;
            public ActionPublishSuggestions suggestions;
        }

        // Recusas (pedido inválido ou expirado, Play Mode, compilação, revisão diferente, receita editada à mão, ID em uso)
        // não gravam nada. Os parâmetros finais existem para os testes Edit Mode; em uso normal são nulos.
        // Diagnósticos de recusa começam com o código (play_mode, compiling, revision_mismatch): o servidor casa por prefixo.
        internal static void Handle(string bridgeRoot, string activitiesPath = null, string recipesPath = null,
            Func<bool> isPlaying = null, Func<string, StudioAction> findAction = null, Func<bool> isCompiling = null)
        {
            var requestPath = Path.Combine(bridgeRoot, RequestFileName);
            if (!File.Exists(requestPath)) return;
            ActionPublishRequest request = null;
            var response = new ActionPublishResponse();
            try
            {
                request = JsonConvert.DeserializeObject<ActionPublishRequest>(File.ReadAllText(requestPath));
                Decide(request, response, activitiesPath ?? StudioActionPublisher.ActivitiesPath,
                    recipesPath ?? StudioActionPublisher.RecipesPath, isPlaying ?? DefaultIsPlaying,
                    isCompiling ?? DefaultIsCompiling, findAction ?? FindLibraryAction);
            }
            catch (Exception exception)
            {
                response.status = "refused";
                response.diagnostic = exception.Message;
            }
            finally
            {
                if (File.Exists(requestPath)) File.Delete(requestPath);
            }
            response.requestId = request?.requestId ?? "";
            response.actionId = request?.actionId ?? "";
            response.revision = request?.revision ?? "";
            WriteResponse(bridgeRoot, response);
        }

        private static void Decide(ActionPublishRequest request, ActionPublishResponse response, string activitiesPath,
            string recipesPath, Func<bool> isPlaying, Func<bool> isCompiling, Func<string, StudioAction> findAction)
        {
            Validate(request);
            if (isPlaying()) throw new InvalidOperationException("play_mode: Saia do Play Mode para publicar a ação.");
            if (isCompiling()) throw new InvalidOperationException("compiling: O Unity está compilando scripts. Aguarde terminar para publicar.");
            StudioAction action = findAction(request.actionId);
            if (action == null) throw new InvalidOperationException("A ação não está importada na biblioteca.");
            if (action.Revision != request.revision)
                throw new InvalidOperationException("revision_mismatch: A revisão pedida não é a revisão importada da ação.");

            string activitiesJson = File.ReadAllText(activitiesPath);
            string recipesJson = File.ReadAllText(recipesPath);
            JObject existing = FindRecipeForAction(recipesJson, action.ActionId);
            string activityId = Clean(request.activityId) ?? Text(existing?["activityId"]);
            string template = Clean(request.template) ?? Text((existing?["source"] as JObject)?["template"]);
            string capability = Clean(request.capability) ?? FindCapability(existing);

            if (activityId == null || template == null || (template == "at_slot" && capability == null))
            {
                response.status = "needs_input";
                response.diagnostic = "Informe o ID da atividade, o modelo e, no modelo no slot, a capability.";
                response.suggestions = new ActionPublishSuggestions
                {
                    activityId = SuggestActivityId(DisplayName(action)),
                    template = action.HasGoto && action.Route().Any(s => s.Kind == "goto" && s.Role == "approach") ? "at_slot" : "in_place"
                };
                return;
            }

            var source = new PublishSource
            {
                ActionId = action.ActionId, Revision = action.Revision,
                UntilStop = action.IsLifecycle && action.RepeatMode == "until_stop",
                Route = action.HasGoto ? new List<StudioActionRouteStep>(action.Route()) : null
            };
            PublishPlan plan = StudioActionPublisher.Plan(activitiesJson, recipesJson, source, activityId, template, capability);
            response.activityId = activityId;
            response.template = template;
            response.capability = capability;
            response.recipeHash = plan.RecipeHash;
            response.diff = plan.Diff;

            if (plan.Status == "rejected" || plan.Status == "blocked_manual_edit")
            {
                response.status = "refused";
                response.diagnostic = plan.Reason;
                return;
            }
            if (plan.Status == "noop")
            {
                response.status = "noop";
                response.diagnostic = plan.Reason;
                return;
            }
            // Primeira publicação (receita nova) só grava com confirmação explícita; republicação aplica direto.
            if (plan.Status == "create" && !request.confirm)
            {
                response.status = "planned";
                response.diagnostic = "Primeira publicação: confirme para gravar.";
                return;
            }
            try
            {
                StudioActionPublisher.Apply(plan, activitiesPath, recipesPath);
                AssetDatabase.Refresh();
            }
            catch (Exception exception)
            {
                response.status = "failed";
                response.diagnostic = exception.Message;
                return;
            }
            response.status = "published";
            response.diagnostic = "Ação publicada como atividade.";
        }

        private static void Validate(ActionPublishRequest request)
        {
            if (request == null || !Guid.TryParse(request.requestId, out _) || !Guid.TryParse(request.actionId, out _) ||
                !Regex.IsMatch(request.revision ?? "", "^[a-f0-9]{64}$") ||
                !DateTime.TryParse(request.createdAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var createdAt))
                throw new InvalidOperationException("Solicitação de publicação inválida.");
            if ((DateTime.UtcNow - createdAt.ToUniversalTime()).TotalMinutes >= 3)
                throw new InvalidOperationException("A solicitação de publicação expirou.");
        }

        private static JObject FindRecipeForAction(string recipesJson, string actionId)
        {
            var recipes = JObject.Parse(recipesJson)["recipes"] as JArray;
            return recipes?.OfType<JObject>().FirstOrDefault(r => Text((r["source"] as JObject)?["actionId"]) == actionId);
        }

        // Capability do passo find_target da receita existente (só existe no modelo no slot).
        private static string FindCapability(JObject recipe)
        {
            var steps = recipe?["steps"] as JArray;
            var find = steps?.OfType<JObject>().FirstOrDefault(s => Text(s["action"]) == "find_target");
            return Text(find?["capability"]);
        }

        // ID sugerido: "studio_" + nome sem acento, minúsculo, [a-z0-9_], com 3 a 40 caracteres no trecho variável.
        internal static string SuggestActivityId(string name)
        {
            var plain = new string((name ?? "").Normalize(NormalizationForm.FormD)
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()).ToLowerInvariant();
            var body = Regex.Replace(plain, "[^a-z0-9]+", "_").Trim('_');
            if (body.Length > 40) body = body.Substring(0, 40).TrimEnd('_');
            if (body.Length < 3) body = "acao";
            return "studio_" + body;
        }

        private static string DisplayName(StudioAction action) =>
            new SerializedObject(action).FindProperty("actionName")?.stringValue ?? action.name;

        private static StudioAction FindLibraryAction(string actionId)
        {
            var library = AssetDatabase.LoadAssetAtPath<StudioActionLibrary>(StudioProofActionImporter.LibraryPath);
            return library ? library.Actions.FirstOrDefault(a => a.ActionId == actionId) : null;
        }

        private static bool DefaultIsPlaying() => EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode;

        private static bool DefaultIsCompiling() => EditorApplication.isCompiling;

        private static string Clean(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private static string Text(JToken token) => token != null && token.Type == JTokenType.String ? (string)token : null;

        // Escrita atômica (mesmo padrão do import): tmp + Replace/Move, sem resposta parcial.
        private static void WriteResponse(string bridgeRoot, ActionPublishResponse response)
        {
            Directory.CreateDirectory(bridgeRoot);
            response.observedAtUtc = DateTime.UtcNow.ToString("o");
            var path = Path.Combine(bridgeRoot, ResponseFileName);
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                var settings = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore, Formatting = Formatting.Indented };
                File.WriteAllText(temporary, JsonConvert.SerializeObject(response, settings), new UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(temporary, path, null); else File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
    }
}
