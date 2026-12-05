#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Freyja.Studio.Actions;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.StudioProof.Tests
{
    // T010 (spec 128): publicador de ações com deslocamento (schema v6) em receita. Sem gravar no repositório.
    // Chamadas por reflexão, como em StudioActionPublishPlanTests, porque o publicador é internal no assembly do Editor.
    public sealed class StudioActionPublisherGotoTests
    {
        private const string Id = "studio_teste_rota_agua"; // id próprio do teste: "studio_buscar_agua" já existe de verdade em activities.json
        private const string ActionId = "0561ba65-657c-4835-a2b0-dd82efc7eb51";
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private string activitiesOriginal, recipesOriginal;

        [SetUp] public void Setup()
        {
            activitiesOriginal = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/NpcScheduling/Data/activities.json"));
            recipesOriginal = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/NpcScheduling/Data/execution/recipes.json"));
        }

        // ---- fachada de reflexão ----
        private static Type Publisher() => FindType("Freyja.StudioProof.Editor.StudioActionPublisher");
        private static Type FindType(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);

        private static object Source(string rev, bool untilStop, IList<StudioActionRouteStep> route, string actionId = ActionId)
        {
            Type t = FindType("Freyja.StudioProof.Editor.PublishSource");
            object s = Activator.CreateInstance(t);
            t.GetField("ActionId", Any).SetValue(s, actionId);
            t.GetField("Revision", Any).SetValue(s, rev);
            t.GetField("UntilStop", Any).SetValue(s, untilStop);
            t.GetField("Route", Any).SetValue(s, route == null ? null : new List<StudioActionRouteStep>(route));
            return s;
        }

        private object Plan(string activities, string recipes, object source, string template = "in_place", string capability = null, string id = Id) =>
            Publisher().GetMethod("Plan", Any).Invoke(null, new object[] { activities, recipes, source, id, template, capability });

        private static string Str(object plan, string field) => (string)plan.GetType().GetField(field, Any).GetValue(plan);
        private static bool Writes(object plan) => (bool)plan.GetType().GetProperty("Writes", Any).GetValue(plan);

        private static string RecipeBlock(string recipes, string id)
        {
            int start = recipes.IndexOf("\"activityId\": \"" + id + "\"", StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThanOrEqualTo(0), "receita " + id + " ausente");
            int next = recipes.IndexOf("\"activityId\"", start + 1, StringComparison.Ordinal);
            return next < 0 ? recipes.Substring(start) : recipes.Substring(start, next - start);
        }

        private static string[] Actions(string recipeBlock) =>
            Regex.Matches(recipeBlock, "\"action\": \"(\\w+)\"").Cast<Match>().Select(m => m.Groups[1].Value).ToArray();

        // Passos com o campo: o texto do passo `action` até o próximo passo.
        private static string StepWith(string recipeBlock, string action, string text) =>
            Regex.Matches(recipeBlock, "\\{ \"action\": \"" + action + "\"[^}]*\\}").Cast<Match>().Select(m => m.Value).FirstOrDefault(v => v.Contains(text)) ?? "";

        private static StudioActionRouteStep Goto(string role = null, string location = null) => new StudioActionRouteStep("goto", role, location, -1);
        private static StudioActionRouteStep Play(int piece) => new StudioActionRouteStep("play", null, null, piece);

        // ---- receita por papel e por local ----
        [Test] public void TargetGotoCompilesToMoveToTargetAndPieceAnimation()
        {
            var plan = Plan(activitiesOriginal, recipesOriginal, Source("rev-1", false, new[] { Goto("target"), Play(0) }));
            Assert.That(Str(plan, "Status"), Is.EqualTo("create"), Str(plan, "Reason"));
            string recipe = RecipeBlock(Str(plan, "RecipesJson"), Id);
            CollectionAssert.AreEqual(new[] { "move_to", "play_animation" }, Actions(recipe));
            Assert.That(recipe, Does.Contain("\"point\": \"target\""));
            Assert.That(recipe, Does.Contain("\"animation\": \"studio:" + ActionId + "#0\""));
            Assert.That(recipe, Does.Not.Contain("\"until\""));
        }

        [Test] public void ApproachGotoReservesSlotBeforeMovingAndReleasesAtEnd()
        {
            var plan = Plan(activitiesOriginal, recipesOriginal, Source("rev-1", false, new[] { Goto("approach"), Play(0) }), "at_slot", "sit");
            Assert.That(Str(plan, "Status"), Is.EqualTo("create"), Str(plan, "Reason"));
            CollectionAssert.AreEqual(new[] { "find_target", "reserve_slot", "move_to", "play_animation", "release_slot" },
                Actions(RecipeBlock(Str(plan, "RecipesJson"), Id)));
            Assert.That(RecipeBlock(Str(plan, "RecipesJson"), Id), Does.Contain("\"point\": \"approach\""));
        }

        [Test] public void PoseGotoAlignsAndOccupiesAfterApproach()
        {
            var plan = Plan(activitiesOriginal, recipesOriginal, Source("rev-1", false, new[] { Goto("approach"), Goto("pose"), Play(0) }), "at_slot", "sit");
            Assert.That(Str(plan, "Status"), Is.EqualTo("create"), Str(plan, "Reason"));
            string recipe = RecipeBlock(Str(plan, "RecipesJson"), Id);
            CollectionAssert.AreEqual(new[] { "find_target", "reserve_slot", "move_to", "align_to", "occupy_slot", "play_animation", "release_slot" }, Actions(recipe));
            Assert.That(StepWith(recipe, "align_to", "\"point\": \"pose\""), Is.Not.Empty);
        }

        [Test] public void DeliveryGotoFindsWaypointsAndMovesToNext()
        {
            var plan = Plan(activitiesOriginal, recipesOriginal, Source("rev-1", false, new[] { Goto("delivery_target"), Play(0) }));
            Assert.That(Str(plan, "Status"), Is.EqualTo("create"), Str(plan, "Reason"));
            string recipe = RecipeBlock(Str(plan, "RecipesJson"), Id);
            CollectionAssert.AreEqual(new[] { "find_waypoints", "move_to", "play_animation" }, Actions(recipe));
            Assert.That(StepWith(recipe, "find_waypoints", "\"target\": \"delivery_target\""), Is.Not.Empty);
            Assert.That(StepWith(recipe, "move_to", "\"point\": \"next\""), Is.Not.Empty);
        }

        [Test] public void LocationGotoMovesToNamedPoint()
        {
            var plan = Plan(activitiesOriginal, recipesOriginal, Source("rev-1", false, new[] { Goto(location: "pier_fishing_point"), Play(0) }));
            Assert.That(Str(plan, "Status"), Is.EqualTo("create"), Str(plan, "Reason"));
            string recipe = RecipeBlock(Str(plan, "RecipesJson"), Id);
            CollectionAssert.AreEqual(new[] { "move_to", "play_animation" }, Actions(recipe));
            Assert.That(StepWith(recipe, "move_to", "\"point\": \"pier_fishing_point\""), Is.Not.Empty);
        }

        // ---- trechos e término pela agenda ----
        [Test] public void EachPieceBecomesItsOwnPlayStepAndOnlyTheFinalPieceGetsScheduleEnd()
        {
            var route = new[] { Goto(location: "pier_fishing_point"), Play(0), Goto(location: "square_largo"), Play(1) };
            var plan = Plan(activitiesOriginal, recipesOriginal, Source("rev-1", true, route));
            Assert.That(Str(plan, "Status"), Is.EqualTo("create"), Str(plan, "Reason"));
            string recipe = RecipeBlock(Str(plan, "RecipesJson"), Id);
            CollectionAssert.AreEqual(new[] { "move_to", "play_animation", "move_to", "play_animation" }, Actions(recipe));
            Assert.That(recipe, Does.Contain("\"animation\": \"studio:" + ActionId + "#0\""));
            Assert.That(recipe, Does.Contain("\"animation\": \"studio:" + ActionId + "#1\""));
            Assert.That(Regex.Matches(recipe, "\"until\": \"schedule_end\"").Count, Is.EqualTo(1), "só o trecho final recebe schedule_end");
            Assert.That(StepWith(recipe, "play_animation", "#1"), Does.Contain("\"until\": \"schedule_end\""));
        }

        // ---- no-op, diff e recusas ----
        [Test] public void SameRevisionOfRoutedActionIsNoop()
        {
            var route = new[] { Goto(location: "pier_fishing_point"), Play(0) };
            var first = Plan(activitiesOriginal, recipesOriginal, Source("rev-1", false, route));
            var second = Plan(Str(first, "ActivitiesJson"), Str(first, "RecipesJson"), Source("rev-1", false, route));
            Assert.That(Str(second, "Status"), Is.EqualTo("noop"), Str(second, "Reason"));
            Assert.That(Writes(second), Is.False);
        }

        [Test] public void NewRevisionOfRoutedActionShowsDiffWithSteps()
        {
            var route = new[] { Goto(location: "pier_fishing_point"), Play(0) };
            var first = Plan(activitiesOriginal, recipesOriginal, Source("rev-1", false, route));
            var second = Plan(Str(first, "ActivitiesJson"), Str(first, "RecipesJson"), Source("rev-2", false, route));
            Assert.That(Str(second, "Status"), Is.EqualTo("update"), Str(second, "Reason"));
            Assert.That(Str(second, "Diff"), Does.Contain("rev-1 -> rev-2"));
            Assert.That(Str(second, "Diff"), Does.Contain("move_to → play_animation"));
        }

        [Test] public void ChangingDestinationChangesRevision()
        {
            var first = Plan(activitiesOriginal, recipesOriginal, Source("rev-1", false, new[] { Goto(location: "pier_fishing_point"), Play(0) }));
            var second = Plan(Str(first, "ActivitiesJson"), Str(first, "RecipesJson"), Source("rev-1", false, new[] { Goto(location: "square_largo"), Play(0) }));
            Assert.That(Str(second, "Status"), Is.EqualTo("blocked_manual_edit").Or.EqualTo("update"),
                "mudar o destino com a mesma revisão não é no-op");
            Assert.That(Str(second, "Status"), Is.Not.EqualTo("noop"));
        }

        [Test] public void PoseWithoutApproachIsRejected()
        {
            var plan = Plan(activitiesOriginal, recipesOriginal, Source("rev-1", false, new[] { Goto("pose"), Play(0) }), "at_slot", "sit");
            Assert.That(Str(plan, "Status"), Is.EqualTo("rejected"));
            Assert.That(Str(plan, "Reason"), Is.EqualTo("pose_without_approach"));
            Assert.That(Writes(plan), Is.False);
        }

        [Test] public void ApproachNeedsSlotTemplate()
        {
            var plan = Plan(activitiesOriginal, recipesOriginal, Source("rev-1", false, new[] { Goto("approach"), Play(0) }));
            Assert.That(Str(plan, "Reason"), Is.EqualTo("approach_requires_at_slot"));
        }

        [Test] public void RoutedRecipeWithLeadingMoveBeforeSlotPassesGameLoaders()
        {
            var plan = Plan(activitiesOriginal, recipesOriginal, Source("rev-1", false, new[] { Goto(location: "square_largo"), Goto("approach"), Goto("pose"), Play(0) }), "at_slot", "sit");
            Assert.That(Str(plan, "Status"), Is.EqualTo("create"), Str(plan, "Reason"));
            Assert.DoesNotThrow(() => Publisher().GetMethod("ValidateWithGameLoaders", Any)
                .Invoke(null, new object[] { Str(plan, "ActivitiesJson"), Str(plan, "RecipesJson") }));
        }

        [Test] public void GeneratedRouteRecipeIsAcceptedByTheLoaderAndHasNoUnexpectedTargetPoint()
        {
            var plan = Plan(activitiesOriginal, recipesOriginal, Source("rev-1", false, new[] { Goto("target"), Play(0) }));
            string recipe = RecipeBlock(Str(plan, "RecipesJson"), Id);
            Assert.That(recipe, Does.Not.Contain("\"point\": \"approach\""));
            Assert.DoesNotThrow(() => Publisher().GetMethod("ValidateWithGameLoaders", Any)
                .Invoke(null, new object[] { Str(plan, "ActivitiesJson"), Str(plan, "RecipesJson") }));
        }
    }
}
#endif
