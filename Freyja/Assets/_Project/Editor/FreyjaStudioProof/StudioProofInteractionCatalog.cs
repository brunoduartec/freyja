using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Freyja.StudioProof.Editor
{
    // Catálogo de referências do perfil de interação (spec 132, T009): prefabs interativos válidos, ações publicadas
    // (revisão e capability da receita) e capability por atividade. Formato lido por interaction-profile.js e server.mjs.
    internal static class StudioProofInteractionCatalog
    {
        internal static JObject Build()
        {
            string[] prefabGuids = StudioProofSourceCatalog.ReadInteractionObjects()
                .Where(item => item.status == "ok" && !string.IsNullOrEmpty(item.prefabGuid))
                .Select(item => item.prefabGuid)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(guid => guid, StringComparer.Ordinal)
                .ToArray();

            var activities = ReadProjectJson(StudioActionPublisher.ActivitiesPath)["activities"] as JArray ?? new JArray();
            var recipes = ReadProjectJson(StudioActionPublisher.RecipesPath)["recipes"] as JArray ?? new JArray();

            var capabilityByActivity = new Dictionary<string, string>(StringComparer.Ordinal);
            var actions = new JObject();
            foreach (JObject recipe in recipes.OfType<JObject>())
            {
                string activityId = (string)recipe["activityId"];
                string capability = FindTargetCapability(recipe);
                if (!string.IsNullOrEmpty(activityId)) capabilityByActivity[activityId] = capability;
                var source = recipe["source"] as JObject;
                string actionId = (string)source?["actionId"];
                if (!string.IsNullOrEmpty(actionId) && !actions.ContainsKey(actionId))
                    actions[actionId] = new JObject { ["revision"] = Nullable((string)source["revision"]), ["capability"] = Nullable(capability) };
            }

            var activityCapabilities = new JObject();
            foreach (JObject activity in activities.OfType<JObject>())
            {
                string id = (string)activity["id"];
                if (string.IsNullOrEmpty(id)) continue;
                activityCapabilities[id] = Nullable(capabilityByActivity.TryGetValue(id, out string capability) ? capability : null);
            }

            return new JObject
            {
                ["schemaVersion"] = 1,
                ["generatedUtc"] = DateTime.UtcNow.ToString("o"),
                ["prefabGuids"] = new JArray(prefabGuids),
                ["actions"] = actions,
                ["activityCapabilities"] = activityCapabilities,
            };
        }

        // Capability do primeiro passo find_target da receita; null quando a receita não busca alvo (ex.: in_place).
        private static string FindTargetCapability(JObject recipe)
        {
            var step = (recipe["steps"] as JArray)?.OfType<JObject>().FirstOrDefault(s => (string)s["action"] == "find_target");
            return (string)step?["capability"];
        }

        private static JObject ReadProjectJson(string assetPath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return JObject.Parse(File.ReadAllText(Path.Combine(projectRoot, assetPath)));
        }

        private static JToken Nullable(string value) => value == null ? JValue.CreateNull() : new JValue(value);
    }
}
