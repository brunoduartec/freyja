#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.StudioProof.Tests
{
    // T007 (spec 115): publicador, sem gravar no repositório. Usa cópias temporárias dos JSON reais.
    // O publicador fica no assembly do Editor (sem asmdef) e o Newtonsoft não é referenciado aqui,
    // então os testes chamam por reflexão e inspecionam o texto JSON por blocos.
    public sealed class StudioActionPublishPlanTests
    {
        private const string Id = "studio_varrer_patio";
        private const string ActionId = "0561ba65-657c-4835-a2b0-dd82efc7eb51";
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private string dir;
        private string activitiesOriginal, recipesOriginal;

        [SetUp] public void Setup()
        {
            dir = Path.Combine(Application.temporaryCachePath, "publish-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            activitiesOriginal = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/NpcScheduling/Data/activities.json"));
            recipesOriginal = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/NpcScheduling/Data/execution/recipes.json"));
        }

        [TearDown] public void Cleanup()
        {
            Publisher().GetField("BeforeReplaceForTests", Any).SetValue(null, null);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        // ---- fachada de reflexão ----
        private static Type Publisher() => FindType("Freyja.StudioProof.Editor.StudioActionPublisher");
        private static Type FindType(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);

        private static object Source(string rev = "rev-1", bool untilStop = false, string actionId = ActionId)
        {
            Type t = FindType("Freyja.StudioProof.Editor.PublishSource");
            object s = Activator.CreateInstance(t);
            t.GetField("ActionId", Any).SetValue(s, actionId);
            t.GetField("Revision", Any).SetValue(s, rev);
            t.GetField("UntilStop", Any).SetValue(s, untilStop);
            return s;
        }

        private static object Plan(string activities, string recipes, object source, string id = Id, string template = "in_place", string capability = null) =>
            Publisher().GetMethod("Plan", Any).Invoke(null, new object[] { activities, recipes, source, id, template, capability });

        private static string Str(object plan, string field) => (string)plan.GetType().GetField(field, Any).GetValue(plan);
        private static bool Writes(object plan) => (bool)plan.GetType().GetProperty("Writes", Any).GetValue(plan);

        // ---- blocos do JSON (por texto) ----
        // Bloco da receita: do `activityId` até o próximo `activityId` (ou fim do texto).
        private static string RecipeBlock(string recipes, string id)
        {
            int start = recipes.IndexOf("\"activityId\": \"" + id + "\"", StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThanOrEqualTo(0), "receita " + id + " ausente");
            int next = recipes.IndexOf("\"activityId\"", start + 1, StringComparison.Ordinal);
            return next < 0 ? recipes.Substring(start) : recipes.Substring(start, next - start);
        }

        private static string ActivityBlock(string activities, string id)
        {
            int start = activities.IndexOf("\"id\": \"" + id + "\"", StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThanOrEqualTo(0), "atividade " + id + " ausente");
            int next = activities.IndexOf("\"id\"", start + 1, StringComparison.Ordinal);
            return next < 0 ? activities.Substring(start) : activities.Substring(start, next - start);
        }

        private static string[] Actions(string recipeBlock) =>
            Regex.Matches(recipeBlock, "\"action\": \"(\\w+)\"").Cast<Match>().Select(m => m.Groups[1].Value).ToArray();

        // ---- casos ----
        private object Create(bool untilStop = false) => Plan(activitiesOriginal, recipesOriginal, Source("rev-1", untilStop));

        [Test] public void InPlaceCreatesActivityAndRecipeWithTwoSteps()
        {
            var plan = Create();
            Assert.That(Str(plan, "Status"), Is.EqualTo("create"), Str(plan, "Reason"));
            string recipe = RecipeBlock(Str(plan, "RecipesJson"), Id);
            CollectionAssert.AreEqual(new[] { "move_to", "play_animation" }, Actions(recipe));
            Assert.That(recipe, Does.Contain("\"animation\": \"studio:" + ActionId + "\""));
            Assert.That(ActivityBlock(Str(plan, "ActivitiesJson"), Id), Does.Contain("\"targetKind\": \"location\""));
        }

        [Test] public void UntilStopAddsScheduleEndOnlyToPlayAnimation()
        {
            var plan = Create(untilStop: true);
            string recipe = RecipeBlock(Str(plan, "RecipesJson"), Id);
            Assert.That(Regex.Matches(recipe, "\"until\"").Count, Is.EqualTo(1), "só o play_animation recebe until");
            Assert.That(recipe, Does.Contain("\"until\": \"schedule_end\""));
        }

        [Test] public void AtSlotBuildsSlotStepsWithObjectTarget()
        {
            var plan = Plan(activitiesOriginal, recipesOriginal, Source(), Id, "at_slot", "sit");
            Assert.That(Str(plan, "Status"), Is.EqualTo("create"), Str(plan, "Reason"));
            CollectionAssert.AreEqual(new[] { "find_target", "reserve_slot", "move_to", "align_to", "occupy_slot", "play_animation", "release_slot" },
                Actions(RecipeBlock(Str(plan, "RecipesJson"), Id)));
            Assert.That(ActivityBlock(Str(plan, "ActivitiesJson"), Id), Does.Contain("\"targetKind\": \"object\""));
        }

        [Test] public void SameRevisionIsIdempotentNoop()
        {
            var first = Create();
            var second = Plan(Str(first, "ActivitiesJson"), Str(first, "RecipesJson"), Source("rev-1"));
            Assert.That(Str(second, "Status"), Is.EqualTo("noop"));
            Assert.That(Writes(second), Is.False);
            Assert.That(Str(second, "ActivitiesJson"), Is.EqualTo(Str(first, "ActivitiesJson")));
        }

        [Test] public void NewRevisionShowsDiffAndUpdates()
        {
            var first = Create();
            var second = Plan(Str(first, "ActivitiesJson"), Str(first, "RecipesJson"), Source("rev-2"));
            Assert.That(Str(second, "Status"), Is.EqualTo("update"), Str(second, "Reason"));
            Assert.That(Str(second, "Diff"), Does.Contain("rev-1 -> rev-2"));
        }

        [Test] public void ManualEditOfGeneratedRecipeIsBlocked()
        {
            var first = Create();
            string recipes = Str(first, "RecipesJson");
            string edited = recipes.Replace("\"point\": \"target\"", "\"point\": \"next\"");
            Assert.That(edited, Is.Not.EqualTo(recipes), "a edição de teste precisa mudar o texto");
            var second = Plan(Str(first, "ActivitiesJson"), edited, Source("rev-2"));
            Assert.That(Str(second, "Status"), Is.EqualTo("blocked_manual_edit"));
            Assert.That(Writes(second), Is.False);
        }

        [Test] public void IdUsedByAnotherActionIsRejected()
        {
            var first = Create();
            var plan = Plan(Str(first, "ActivitiesJson"), Str(first, "RecipesJson"), Source("rev-1", false, "99999999-9999-4999-8999-999999999999"));
            Assert.That(Str(plan, "Status"), Is.EqualTo("rejected"));
            Assert.That(Str(plan, "Reason"), Is.EqualTo("activity_id_in_use"));
        }

        [Test] public void IdUsedByManualActivityWithoutRecipeIsRejected()
        {
            // Atividade manual com o mesmo ID, sem receita nem origem.
            string activities = activitiesOriginal.Replace("\"activities\": [",
                "\"activities\": [ { \"id\": \"" + Id + "\", \"targetKind\": \"location\", \"label\": \"Manual\" },");
            var plan = Plan(activities, recipesOriginal, Source());
            Assert.That(Str(plan, "Status"), Is.EqualTo("rejected"));
            Assert.That(Str(plan, "Reason"), Is.EqualTo("activity_id_in_use"));
        }

        [TestCase("Varrer")]
        [TestCase("studio_x")]
        [TestCase("idle")]
        public void InvalidActivityIdIsRejectedWithoutWrite(string id)
        {
            var plan = Plan(activitiesOriginal, recipesOriginal, Source(), id);
            Assert.That(Str(plan, "Status"), Is.EqualTo("rejected"));
            Assert.That(Str(plan, "Reason"), Is.EqualTo("activity_id_invalid"));
            Assert.That(Writes(plan), Is.False);
        }

        [Test] public void AtSlotWithoutCapabilityIsRejected()
        {
            var plan = Plan(activitiesOriginal, recipesOriginal, Source(), Id, "at_slot", "");
            Assert.That(Str(plan, "Reason"), Is.EqualTo("capability_required"));
        }

        [Test] public void LoaderRefusalRejectsRecipeReferencingMissingActivity()
        {
            string recipes = recipesOriginal.Replace("\"recipes\": [",
                "\"recipes\": [ { \"activityId\": \"fantasma\", \"steps\": [ { \"action\": \"move_to\", \"point\": \"target\" } ] },");
            var error = Assert.Throws<TargetInvocationException>(() =>
                Publisher().GetMethod("ValidateWithGameLoaders", Any).Invoke(null, new object[] { activitiesOriginal, recipes }));
            Assert.That(error.InnerException.Message, Does.Contain("fantasma"));
        }

        [Test] public void ApplyWritesBothFilesAndTheResultLoads()
        {
            var plan = Create();
            var (activities, recipes) = CopyToTemp();
            Apply(plan, activities, recipes);
            Assert.That(File.ReadAllText(recipes), Is.EqualTo(Str(plan, "RecipesJson")));
            Assert.That(File.ReadAllText(activities), Is.EqualTo(Str(plan, "ActivitiesJson")));
            Assert.DoesNotThrow(() => Publisher().GetMethod("ValidateWithGameLoaders", Any)
                .Invoke(null, new object[] { File.ReadAllText(activities), File.ReadAllText(recipes) }));
        }

        [Test] public void FailureDuringSecondReplaceRestoresBothFiles()
        {
            var plan = Create();
            var (activities, recipes) = CopyToTemp();
            string beforeActivities = File.ReadAllText(activities), beforeRecipes = File.ReadAllText(recipes);
            Action<string> fail = path => { if (path == recipes) throw new IOException("falha simulada"); };
            Publisher().GetField("BeforeReplaceForTests", Any).SetValue(null, fail);
            Assert.Throws<TargetInvocationException>(() => Apply(plan, activities, recipes));
            Assert.That(File.ReadAllText(activities), Is.EqualTo(beforeActivities), "atividades restauradas, sem escrita parcial");
            Assert.That(File.ReadAllText(recipes), Is.EqualTo(beforeRecipes));
            Assert.That(File.Exists(activities + ".tmp"), Is.False);
        }

        // Publicar muda só as linhas da entrada nova e a vírgula da última entrada, no estilo do arquivo.
        [Test] public void PublishChangesOnlyTheNewEntryLines()
        {
            var plan = Create();
            Assert.That(Str(plan, "Status"), Is.EqualTo("create"), Str(plan, "Reason"));
            AssertOnlyEntryAdded(activitiesOriginal, Str(plan, "ActivitiesJson"), "activities", 5, "\"id\": \"" + Id + "\"");
            AssertOnlyEntryAdded(recipesOriginal, Str(plan, "RecipesJson"), "recipes", 8, "\"activityId\": \"" + Id + "\"");
            Assert.That(Str(plan, "RecipesJson"), Does.Contain("        { \"action\": \"move_to\", \"point\": \"target\" },"),
                "passo no estilo de uma linha, como no arquivo");
        }

        // Compara linha a linha: o original deve aparecer igual, exceto a vírgula do fecho da última entrada,
        // e o bloco novo (blockLines linhas) entra antes do fecho do array.
        private static void AssertOnlyEntryAdded(string original, string updated, string arrayKey, int blockLines, string idLine)
        {
            var before = original.Replace("\r\n", "\n").Split('\n').ToList();
            var after = updated.Replace("\r\n", "\n").Split('\n').ToList();
            int arrayAt = before.FindIndex(l => l.TrimStart().StartsWith("\"" + arrayKey + "\": [", StringComparison.Ordinal));
            int close = before.FindIndex(arrayAt + 1, l => l == "  ]");
            int last = close - 1;
            while (before[last].Trim() == "") last--;
            Assert.That(after.Count - before.Count, Is.EqualTo(blockLines), "linhas acrescentadas: só o bloco da entrada nova");
            for (int i = 0; i < last; i++) Assert.That(after[i], Is.EqualTo(before[i]), "linha " + i + " mudou");
            Assert.That(after[last], Is.EqualTo(before[last] + ","), "fecho da última entrada ganha vírgula");
            var block = after.Skip(last + 1).Take(blockLines).ToList();
            Assert.That(block.Any(l => l.Contains(idLine)), Is.True, "bloco contém a entrada publicada");
            Assert.That(block.First(), Is.EqualTo("    {"));
            Assert.That(block.Last(), Is.EqualTo("    }"));
            for (int i = last + 1; i < before.Count; i++)
                Assert.That(after[i + blockLines], Is.EqualTo(before[i]), "linha original " + i + " mudou");
        }

        private static void Apply(object plan, string activities, string recipes) =>
            Publisher().GetMethod("Apply", Any).Invoke(null, new object[] { plan, activities, recipes });

        private (string activities, string recipes) CopyToTemp()
        {
            string a = Path.Combine(dir, "activities.json"), r = Path.Combine(dir, "recipes.json");
            File.WriteAllText(a, activitiesOriginal);
            File.WriteAllText(r, recipesOriginal);
            return (a, r);
        }
    }
}
#endif
