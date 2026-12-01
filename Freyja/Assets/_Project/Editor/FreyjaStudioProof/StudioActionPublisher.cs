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

            var newActivities = (JObject)activities.DeepClone();
            var newRecipes = (JObject)recipesDoc.DeepClone();
            var newActivityList = (JArray)newActivities["activities"];
            var newRecipeList = (JArray)newRecipes["recipes"];
            if (existingActivity == null)
                newActivityList.Add(new JObject { ["id"] = activityId, ["targetKind"] = targetKind, ["label"] = "Studio: " + source.ActionId });
            if (existingRecipe == null) newRecipeList.Add(recipe);
            else newRecipeList[recipeIndex] = recipe;

            plan.ActivitiesJson = newActivities.ToString(Formatting.Indented) + "\n";
            plan.RecipesJson = newRecipes.ToString(Formatting.Indented) + "\n";
            try { ValidateWithGameLoaders(plan.ActivitiesJson, plan.RecipesJson); }
            catch (Exception e) { return Reject(plan, "loader_refused: " + e.Message); }

            plan.Status = existingRecipe == null ? "create" : "update";
            plan.Reason = existingRecipe == null ? "new" : "new_revision";
            plan.Diff = Diff(existingRecipe, recipe, existingActivity == null, activityId, source);
            return plan;
        }

        // Dois modelos fixos (spec 115 plano, decisão 2). Sem `equip_prop`: o prop vem dos eventos da ação.
        internal static JObject BuildRecipe(string activityId, PublishSource source, string template, string capability)
        {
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
