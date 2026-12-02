using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Freyja.Studio.Actions;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Editor
{
    // Dados da ação que a publicação precisa; a definição completa continua no StudioAction importado.
    internal sealed class PublishSource
    {
        public string ActionId, Revision;
        public bool UntilStop;
        // v6 (spec 128): rota compilada da ação (deslocamentos e trechos). Nula ou sem deslocamento = ação legada.
        public List<StudioActionRouteStep> Route;
    }

    // Resultado do planejamento. Nada é gravado até Apply; status "noop" e "blocked_manual_edit" não escrevem.
    internal sealed class PublishPlan
    {
        public string Status, Reason, Diff, ActivityId, ActivitiesJson, RecipesJson, RecipeHash;
        public bool Writes => Status == "create" || Status == "update";
    }

    // Publicador (spec 115, FR-001/FR-002/FR-007). Gera receita e atividade a partir de dois modelos,
    // valida com os loaders do jogo, mostra o diff e grava os dois JSON de forma atômica.
    public static class StudioActionPublisher
    {
        internal const string ActivitiesPath = "Assets/_Project/NpcScheduling/Data/activities.json";
        internal const string RecipesPath = "Assets/_Project/NpcScheduling/Data/execution/recipes.json";
        // Teste de rollback: chamado antes de cada troca de arquivo; pode lançar para simular falha.
        internal static Action<string> BeforeReplaceForTests;

        private static readonly Regex ActivityIdPattern = new Regex("^studio_[a-z0-9_]{3,40}$");

        internal static PublishPlan Plan(string activitiesJson, string recipesJson, PublishSource source,
            string activityId, string template, string capability)
        {
            var plan = new PublishPlan { ActivityId = activityId };
            if (activityId == null || !ActivityIdPattern.IsMatch(activityId)) return Reject(plan, "activity_id_invalid");
            if (source == null || string.IsNullOrWhiteSpace(source.ActionId) || string.IsNullOrWhiteSpace(source.Revision))
                return Reject(plan, "action_invalid");
            if (template != "in_place" && template != "at_slot") return Reject(plan, "template_invalid");
            if (template == "at_slot" && string.IsNullOrWhiteSpace(capability)) return Reject(plan, "capability_required");
            string routeReason = IsRouted(source) ? ValidateRoute(source, template) : null;
            if (routeReason != null) return Reject(plan, routeReason);

            JObject activities, recipesDoc;
            try
            {
                activities = JObject.Parse(activitiesJson);
                recipesDoc = JObject.Parse(recipesJson);
            }
            catch (JsonException e) { return Reject(plan, "json_invalid: " + e.Message); }
            var activityList = (JArray)activities["activities"];
            var recipeList = (JArray)recipesDoc["recipes"];

            JObject existingActivity = activityList.OfType<JObject>().FirstOrDefault(a => (string)a["id"] == activityId);
            int recipeIndex = -1;
            for (int i = 0; i < recipeList.Count; i++)
                if ((string)recipeList[i]["activityId"] == activityId) { recipeIndex = i; break; }
            JObject existingRecipe = recipeIndex >= 0 ? (JObject)recipeList[recipeIndex] : null;

            if (existingRecipe != null)
            {
                var sourceValue = existingRecipe["source"] as JObject;
                // Receita sem origem ou de outra ação: o ID já está em uso.
                if (sourceValue == null || (string)sourceValue["actionId"] != source.ActionId)
                    return Reject(plan, "activity_id_in_use");
                // Edição manual: o hash gravado não bate com a receita atual.
                if ((string)sourceValue["hash"] != HashRecipe(existingRecipe))
                {
                    plan.Status = "blocked_manual_edit";
                    plan.Reason = "recipe_manually_edited";
                    return plan;
                }
            }
            else if (existingActivity != null)
                return Reject(plan, "activity_id_in_use");

            string targetKind = template == "in_place" ? "location" : "object";
            if (existingActivity != null && (string)existingActivity["targetKind"] != targetKind)
                return Reject(plan, "activity_kind_mismatch");

            JObject recipe = BuildRecipe(activityId, source, template, capability);
            plan.RecipeHash = HashRecipe(recipe);
            ((JObject)recipe["source"])["hash"] = plan.RecipeHash;

            if (existingRecipe != null && existingActivity != null && JToken.DeepEquals(existingRecipe, recipe))
            {
                plan.Status = "noop";
                plan.Reason = "same_revision";
                plan.ActivitiesJson = activitiesJson;
                plan.RecipesJson = recipesJson;
                return plan;
            }

            // Escrita por linhas: só a entrada publicada muda; o resto do arquivo mantém o estilo original.
            string activityBlock = FormatActivity(activityId, targetKind, "Studio: " + source.ActionId);
            plan.ActivitiesJson = existingActivity == null
                ? InsertEntry(activitiesJson, "activities", activityBlock)
                : activitiesJson;
            string recipeBlock = FormatRecipe(recipe);
            plan.RecipesJson = existingRecipe == null
                ? InsertEntry(recipesJson, "recipes", recipeBlock)
                : ReplaceEntry(recipesJson, "activityId", activityId, recipeBlock);
            try { ValidateWithGameLoaders(plan.ActivitiesJson, plan.RecipesJson); }
            catch (Exception e) { return Reject(plan, "loader_refused: " + e.Message); }

            plan.Status = existingRecipe == null ? "create" : "update";
            plan.Reason = existingRecipe == null ? "new" : "new_revision";
            plan.Diff = Diff(existingRecipe, recipe, existingActivity == null, activityId, source);
            return plan;
        }

        // ---- formatação no estilo dos arquivos do repositório (uma linha por passo, entradas de quatro espaços) ----

        private static string Line(JToken token) => token.ToString(Formatting.None);

        private static string FormatActivity(string id, string targetKind, string label) => string.Join("\n", new[]
        {
            "    {",
            "      \"id\": " + Line(new JValue(id)) + ",",
            "      \"targetKind\": " + Line(new JValue(targetKind)) + ",",
            "      \"label\": " + Line(new JValue(label)),
            "    }"
        });

        private static string FormatRecipe(JObject recipe)
        {
            var lines = new List<string> { "    {", "      \"activityId\": " + Line(recipe["activityId"]) + "," };
            var source = (JObject)recipe["source"];
            lines.Add("      \"source\": { " + string.Join(", ", source.Properties().Select(p => "\"" + p.Name + "\": " + Line(p.Value))) + " },");
            lines.Add("      \"steps\": [");
            var steps = ((JArray)recipe["steps"]).OfType<JObject>().ToList();
            for (int i = 0; i < steps.Count; i++)
            {
                string step = "{ " + string.Join(", ", steps[i].Properties().Select(p => "\"" + p.Name + "\": " + Line(p.Value))) + " }";
                lines.Add("        " + step + (i < steps.Count - 1 ? "," : ""));
            }
            lines.Add("      ]");
            lines.Add("    }");
            return string.Join("\n", lines);
        }

        // Insere a entrada no fim do array: a última entrada ganha vírgula e a nova fica sem.
        internal static string InsertEntry(string text, string arrayKey, string block)
        {
            var lines = text.Replace("\r\n", "\n").Split('\n').ToList();
            int start = lines.FindIndex(l => l.TrimStart().StartsWith("\"" + arrayKey + "\": [", StringComparison.Ordinal));
            if (start < 0) throw new InvalidOperationException("array ausente: " + arrayKey);
            int close = lines.FindIndex(start + 1, l => l == "  ]");
            if (close < 0) throw new InvalidOperationException("fim do array ausente: " + arrayKey);
            int previous = close - 1;
            while (previous > start && lines[previous].Trim() == "") previous--;
            if (previous > start && !lines[previous].EndsWith(",", StringComparison.Ordinal)) lines[previous] += ",";
            lines.InsertRange(close, block.Split('\n'));
            return string.Join("\n", lines);
        }

        // Substitui só o bloco da entrada cujo campo-chave tem o ID; mantém a vírgula final original.
        internal static string ReplaceEntry(string text, string keyField, string id, string block)
        {
            var lines = text.Replace("\r\n", "\n").Split('\n').ToList();
            string key = "\"" + keyField + "\": \"" + id + "\"";
            int at = lines.FindIndex(l => l.Trim().StartsWith(key, StringComparison.Ordinal) &&
                (l.Trim() == key || l.Trim() == key + ","));
            if (at < 0) throw new InvalidOperationException("entrada ausente: " + id);
            int first = at;
            while (first > 0 && lines[first] != "    {") first--;
            int last = at;
            while (last < lines.Count - 1 && lines[last] != "    }" && lines[last] != "    },") last++;
            bool comma = lines[last] == "    },";
            var replacement = block.Split('\n').ToList();
            if (comma) replacement[replacement.Count - 1] += ",";
            lines.RemoveRange(first, last - first + 1);
            lines.InsertRange(first, replacement);
            return string.Join("\n", lines);
        }

        // v6 (spec 128): rota com deslocamento. Sem deslocamento, a ação segue o caminho legado abaixo.
        internal static bool IsRouted(PublishSource source) => source?.Route != null && source.Route.Any(s => s.Kind == "goto");

        // Recusas da rota antes de compilar: pose sem aproximação, aproximação repetida, aproximação fora do modelo de slot,
        // ação sem trecho. Devolve o motivo ou null.
        internal static string ValidateRoute(PublishSource source, string template)
        {
            if (!source.Route.Any(s => s.Kind == "play")) return "route_without_piece";
            bool approachSeen = false;
            foreach (var element in source.Route)
            {
                if (element.Kind != "goto" || element.LocationId != null) continue;
                if (element.Role == "approach")
                {
                    if (approachSeen) return "approach_repeated";
                    if (template != "at_slot") return "approach_requires_at_slot";
                    approachSeen = true;
                }
                else if (element.Role == "pose" && !approachSeen) return "pose_without_approach";
            }
            return null;
        }

        // Rota compilada (spec 128, tabela do data-model): cada trecho vira `studio:<id>#k`; o último recebe schedule_end
        // quando a repetição é "até o término"; release_slot ao fim quando houve reserva.
        private static JObject BuildRoutedRecipe(string activityId, PublishSource source, string template, string capability)
        {
            var steps = new JArray();
            bool reserved = false;
            int lastPiece = source.Route.Where(s => s.Kind == "play").Select(s => s.Piece).Max();
            foreach (var element in source.Route)
            {
                if (element.Kind == "play")
                {
                    var play = new JObject { ["action"] = "play_animation", ["animation"] = "studio:" + source.ActionId + "#" + element.Piece };
                    if (source.UntilStop && element.Piece == lastPiece) play["until"] = "schedule_end";
                    steps.Add(play);
                    continue;
                }
                if (element.LocationId != null)
                {
                    steps.Add(new JObject { ["action"] = "move_to", ["point"] = element.LocationId });
                    continue;
                }
                switch (element.Role)
                {
                    case "target":
                        steps.Add(new JObject { ["action"] = "move_to", ["point"] = "target" });
                        break;
                    case "approach":
                        steps.Add(new JObject { ["action"] = "find_target", ["capability"] = capability, ["target"] = "intent_target" });
                        steps.Add(new JObject { ["action"] = "reserve_slot" });
                        steps.Add(new JObject { ["action"] = "move_to", ["point"] = "approach" });
                        reserved = true;
                        break;
                    case "pose":
                        steps.Add(new JObject { ["action"] = "align_to", ["point"] = "pose" });
                        steps.Add(new JObject { ["action"] = "occupy_slot" });
                        break;
                    case "delivery_target":
                        steps.Add(new JObject { ["action"] = "find_waypoints", ["target"] = "delivery_target" });
                        steps.Add(new JObject { ["action"] = "move_to", ["point"] = "next" });
                        break;
                }
            }
            if (reserved) steps.Add(new JObject { ["action"] = "release_slot" });
            return new JObject
            {
                ["activityId"] = activityId,
                ["source"] = new JObject
                {
                    ["actionId"] = source.ActionId,
                    ["revision"] = source.Revision,
                    ["template"] = template,
                    ["hash"] = ""
                },
                ["steps"] = steps
            };
        }

        // Dois modelos fixos (spec 115 plano, decisão 2). Sem `equip_prop`: o prop vem dos eventos da ação.
        internal static JObject BuildRecipe(string activityId, PublishSource source, string template, string capability)
        {
            if (IsRouted(source)) return BuildRoutedRecipe(activityId, source, template, capability);
            var steps = new JArray();
            if (template == "in_place")
            {
                steps.Add(new JObject { ["action"] = "move_to", ["point"] = "target" });
                steps.Add(PlayStep(source));
            }
            else
            {
                steps.Add(new JObject { ["action"] = "find_target", ["capability"] = capability, ["target"] = "intent_target" });
                steps.Add(new JObject { ["action"] = "reserve_slot" });
                steps.Add(new JObject { ["action"] = "move_to", ["point"] = "approach" });
                steps.Add(new JObject { ["action"] = "align_to", ["point"] = "pose" });
                steps.Add(new JObject { ["action"] = "occupy_slot" });
                steps.Add(PlayStep(source));
                steps.Add(new JObject { ["action"] = "release_slot" });
            }
            return new JObject
            {
                ["activityId"] = activityId,
                ["source"] = new JObject
                {
                    ["actionId"] = source.ActionId,
                    ["revision"] = source.Revision,
                    ["template"] = template,
                    ["hash"] = ""
                },
                ["steps"] = steps
            };
        }

        private static JObject PlayStep(PublishSource source)
        {
            var step = new JObject { ["action"] = "play_animation", ["animation"] = "studio:" + source.ActionId };
            if (source.UntilStop) step["until"] = "schedule_end";
            return step;
        }

        // Hash da receita sem o campo `source` (detecção de edição manual e idempotência).
        internal static string HashRecipe(JObject recipe)
        {
            var copy = (JObject)recipe.DeepClone();
            copy.Remove("source");
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(copy.ToString(Formatting.None))))
                .Replace("-", "").ToLowerInvariant();
        }

        // Valida com os mesmos loaders do jogo: catálogo de atividades e receitas (ActivityRecipeLoader).
        internal static void ValidateWithGameLoaders(string activitiesJson, string recipesJson)
        {
            Type definitionType = FindType("Freyja.NpcScheduling.ActivityDefinition");
            Type kindType = FindType("Freyja.NpcScheduling.TargetKind");
            var catalog = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), definitionType));
            foreach (JObject row in (JArray)JObject.Parse(activitiesJson)["activities"])
            {
                string kind = (string)row["targetKind"];
                object kindValue = Enum.Parse(kindType, kind == "location" ? "Location" : kind == "object" ? "Object" : "None");
                string id = (string)row["id"];
                catalog.Add(id, Activator.CreateInstance(definitionType, new object[] { id, kindValue, (string)row["label"] }));
            }
            try
            {
                FindType("Freyja.NpcScheduling.Execution.ActivityRecipeLoader").GetMethod("Load")
                    .Invoke(null, new object[] { recipesJson, catalog, "recipes.json" });
            }
            catch (TargetInvocationException e) when (e.InnerException != null)
            {
                throw new InvalidOperationException(e.InnerException.Message, e.InnerException);
            }
        }

        private static Type FindType(string name) =>
            AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);

        // Escrita atômica: os dois arquivos ficam como estavam se qualquer troca falhar.
        internal static void Apply(PublishPlan plan, string activitiesPath, string recipesPath)
        {
            if (plan == null || !plan.Writes) return;
            string oldActivities = File.ReadAllText(activitiesPath), oldRecipes = File.ReadAllText(recipesPath);
            string tmpActivities = activitiesPath + ".tmp", tmpRecipes = recipesPath + ".tmp";
            try
            {
                File.WriteAllText(tmpActivities, plan.ActivitiesJson);
                File.WriteAllText(tmpRecipes, plan.RecipesJson);
                BeforeReplaceForTests?.Invoke(activitiesPath);
                File.Copy(tmpActivities, activitiesPath, true);
                BeforeReplaceForTests?.Invoke(recipesPath);
                File.Copy(tmpRecipes, recipesPath, true);
            }
            catch
            {
                File.WriteAllText(activitiesPath, oldActivities);
                File.WriteAllText(recipesPath, oldRecipes);
                throw;
            }
            finally
            {
                if (File.Exists(tmpActivities)) File.Delete(tmpActivities);
                if (File.Exists(tmpRecipes)) File.Delete(tmpRecipes);
            }
        }

        private static string Diff(JObject before, JObject after, bool newActivity, string activityId, PublishSource source)
        {
            var sb = new StringBuilder();
            sb.AppendLine((newActivity ? "Nova atividade " : "Atualiza atividade ") + activityId + " a partir de " + source.ActionId + " rev " + source.Revision);
            if (before != null) sb.AppendLine("Receita anterior: " + ((string)before["source"]?["revision"] ?? "sem origem") + " -> " + source.Revision);
            sb.AppendLine("Passos novos: " + string.Join(" → ", ((JArray)after["steps"]).Select(s => (string)s["action"])));
            return sb.ToString().TrimEnd();
        }

        private static PublishPlan Reject(PublishPlan plan, string reason)
        {
            plan.Status = "rejected";
            plan.Reason = reason;
            return plan;
        }
    }
}
