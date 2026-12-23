#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.StudioProof.Tests
{
    // T008 (spec 115): o loader aceita `source` (metadado de publicação) sem mudar a receita, e as receitas existentes continuam carregando.
    public sealed class RecipeSourceLoaderTests
    {
        private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private static readonly string RecipesPath = Path.Combine(Application.dataPath, "_Project/NpcScheduling/Data/execution/recipes.json");
        private const string Hash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

        private static IDictionary Catalog(params string[] ids)
        {
            Type definition = Find("Freyja.NpcScheduling.ActivityDefinition");
            object location = Enum.Parse(Find("Freyja.NpcScheduling.TargetKind"), "Location");
            var dict = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), definition));
            foreach (string id in ids) dict.Add(id, Activator.CreateInstance(definition, new object[] { id, location, id }));
            return dict;
        }

        private static object Load(string json, IDictionary catalog) =>
            Find("Freyja.NpcScheduling.Execution.ActivityRecipeLoader").GetMethod("Load").Invoke(null, new object[] { json, catalog, "recipes.json" });

        private static string Message(TargetInvocationException error) => error.InnerException.Message;

        private static string WithSource(string source)
        {
            string json = File.ReadAllText(RecipesPath);
            string anchor = "\"activityId\": \"idle\",";
            Assert.That(json, Does.Contain(anchor), "âncora do idle ausente no recipes.json");
            return json.Replace(anchor, anchor + " \"source\": " + source + ",");
        }

        // O catálogo e a contagem vêm dos arquivos do jogo: publicar uma ação nova no Studio não quebra o teste.
        private static readonly string ActivitiesPath = Path.Combine(Application.dataPath, "_Project/NpcScheduling/Data/activities.json");
        private static IDictionary AllCatalog() => Catalog(Values(ActivitiesPath, "id"));
        private static string[] RecipeIds() => Values(RecipesPath, "activityId");
        private static string[] Values(string path, string key) => Regex.Matches(File.ReadAllText(path), "\"" + key + "\"\\s*:\\s*\"([^\"]+)\"")
            .Cast<Match>().Select(match => match.Groups[1].Value).Distinct().ToArray();

        [Test] public void ExistingRecipesStillLoad()
        {
            var result = (IDictionary)Load(File.ReadAllText(RecipesPath), AllCatalog());
            Assert.That(result.Keys.Cast<string>(), Is.EquivalentTo(RecipeIds()));
            Assert.That(result.Keys.Cast<string>(), Is.SupersetOf(new[] { "idle", "wander", "sit", "fish", "collect_water",
                "studio_pescar_lancar", "studio_sentar_banco", "studio_buscar_agua", "stroll_to_point" }));
        }

        [Test] public void ValidSourceIsAcceptedAndRecipeStaysTheSame()
        {
            string source = "{ \"actionId\": \"0561ba65-657c-4835-a2b0-dd82efc7eb51\", \"revision\": \"rev-1\", \"template\": \"in_place\", \"hash\": \"" + Hash + "\" }";
            var result = (IDictionary)Load(WithSource(source), AllCatalog());
            Assert.That(result.Count, Is.EqualTo(RecipeIds().Length));
            object idle = result["idle"];
            var steps = (IList)idle.GetType().GetProperty("Steps").GetValue(idle);
            Assert.That(steps.Count, Is.EqualTo(2), "receita do idle não muda com source");
            var sourceValue = idle.GetType().GetProperty("Source").GetValue(idle);
            Assert.That(sourceValue, Is.Not.Null, "source é lido como metadado");
        }

        [Test] public void UnknownSourceFieldIsRejected()
        {
            string source = "{ \"actionId\": \"x\", \"revision\": \"r\", \"template\": \"in_place\", \"hash\": \"" + Hash + "\", \"extra\": 1 }";
            var error = Assert.Throws<TargetInvocationException>(() => Load(WithSource(source), AllCatalog()));
            Assert.That(Message(error), Does.Contain("extra"));
        }
    }
}
#endif
