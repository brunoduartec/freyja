using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Freyja.NpcScheduling;
using Freyja.NpcScheduling.Execution;
using Freyja.Studio.Actions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Freyja.StudioProof.Editor
{
    // Retrato do dia da Rotina (spec 127, FR-001/FR-002). O Unity resolve; o Studio só desenha.
    // Os blocos vêm do próprio ScheduleResolver: cada intenção devolve sua janela de validade
    // (ValidFrom..ValidUntil), e a próxima amostra começa na fronteira seguinte.
    internal sealed class ScheduleDayContext
    {
        public string dayOfWeek;
        public string weather;
        public List<string> flags = new List<string>();
    }

    internal sealed class ScheduleDayDiagnosticInput
    {
        // "" para diagnóstico do projeto; senão o ID do NPC que o diagnóstico marca.
        public string scope;
        public string code;
        public string message;
    }

    internal sealed class ScheduleDayInputs
    {
        public string activitiesJson;
        public string recipesJson;
        public List<KeyValuePair<string, string>> templates = new List<KeyValuePair<string, string>>();
        public List<KeyValuePair<string, string>> npcs = new List<KeyValuePair<string, string>>();
        public List<KeyValuePair<string, string>> overrides = new List<KeyValuePair<string, string>>();
        public List<ScheduleDayDiagnosticInput> validatorDiagnostics = new List<ScheduleDayDiagnosticInput>();
        public StudioActionLibrary actionLibrary;
    }

    internal sealed class ScheduleDayStudioForm
    {
        public string actionId;
        public string revision;
        public string status;
        public double? enterSeconds;
        public double? iterationSeconds;
        public double? exitSeconds;
        public string repeat;
        public int? repeatCount;
    }

    internal sealed class ScheduleDayBlock
    {
        public string entryId;
        public int start;
        public int end;
        public string activityId;
        public string targetId;
        public string origin;
        public string recipe;
        public ScheduleDayStudioForm studioAction;
    }

    internal sealed class ScheduleDayDiagnostic
    {
        public string entryId;
        public string code;
        public string message;
    }

    internal sealed class ScheduleDayNpc
    {
        public string npcId;
        public List<ScheduleDayBlock> blocks = new List<ScheduleDayBlock>();
        public List<ScheduleDayDiagnostic> diagnostics = new List<ScheduleDayDiagnostic>();
    }

    internal sealed class ScheduleDayPortrait
    {
        public int schemaVersion = 1;
        public ScheduleDayContext context;
        public string generatedAtUtc;
        public string dataHash;
        public List<ScheduleDayNpc> npcs = new List<ScheduleDayNpc>();
        public List<ScheduleDayDiagnostic> diagnostics = new List<ScheduleDayDiagnostic>();
    }

    internal static class StudioScheduleDayExporter
    {
        // Weekday 0 = monday (GameTimeSnapshot.Weekday com weekStartDay 0); sunday = 6, como em demo_sunday_market.
        internal static readonly string[] Days = { "monday", "tuesday", "wednesday", "thursday", "friday", "saturday", "sunday" };
        internal const string DefaultWeather = "clear";
        private const int MinutesPerDay = 1440;

        // Valores aceitos vêm dos próprios overrides do projeto (weather/flags que o resolvedor compara).
        internal static bool TryValidateContext(ScheduleDayInputs inputs, ScheduleDayContext context, out string error)
        {
            error = null;
            if (context == null) { error = "Contexto ausente."; return false; }
            if (context.weather == null || context.weather.Trim().Length == 0) context.weather = DefaultWeather;
            if (context.flags == null) context.flags = new List<string>();
            if (context.dayOfWeek == null || Array.IndexOf(Days, context.dayOfWeek) < 0)
            {
                error = "dayOfWeek inválido: '" + (context.dayOfWeek ?? "") + "'. Aceitos: " + string.Join(", ", Days) + ".";
                return false;
            }
            List<string> weather = AcceptedWeather(inputs);
            if (!weather.Contains(context.weather))
            {
                error = "weather inválido: '" + context.weather + "'. Aceitos: " + string.Join(", ", weather) + ".";
                return false;
            }
            List<string> flags = AcceptedFlags(inputs);
            foreach (string flag in context.flags)
            {
                if (flags.Contains(flag)) continue;
                error = "flag inválida: '" + flag + "'. Aceitas: " + (flags.Count == 0 ? "nenhuma" : string.Join(", ", flags)) + ".";
                return false;
            }
            return true;
        }

        internal static List<string> AcceptedWeather(ScheduleDayInputs inputs)
        {
            var set = new SortedSet<string>(StringComparer.Ordinal) { DefaultWeather };
            foreach (JObject conditions in OverrideConditions(inputs))
                foreach (JToken token in conditions["weather"] as JArray ?? new JArray())
                    if (token.Type == JTokenType.String) set.Add((string)token);
            return set.ToList();
        }

        internal static List<string> AcceptedFlags(ScheduleDayInputs inputs)
        {
            var set = new SortedSet<string>(StringComparer.Ordinal);
            foreach (JObject conditions in OverrideConditions(inputs))
                if (conditions["flags"] is JObject flags)
                    foreach (var property in flags.Properties()) set.Add(property.Name);
            return set.ToList();
        }

        private static IEnumerable<JObject> OverrideConditions(ScheduleDayInputs inputs)
        {
            foreach (var document in inputs.overrides)
            {
                JObject root;
                try { root = JObject.Parse(document.Value); }
                catch (JsonException) { continue; }
                if (root["conditions"] is JObject conditions) yield return conditions;
            }
        }

        // Lança InvalidDataException (loader) ou InvalidOperationException; o chamador recusa ou marca falha.
        internal static ScheduleDayPortrait Build(ScheduleDayInputs inputs, ScheduleDayContext context, string generatedAtUtc)
        {
            if (inputs == null) throw new ArgumentNullException("inputs");
            string error;
            if (!TryValidateContext(inputs, context, out error)) throw new ArgumentException(error);

            ScheduleDataLoadResult loaded = ScheduleDataLoader.Load(new ScheduleDataDocuments(
                inputs.activitiesJson, ToTextDocuments(inputs.templates), ToTextDocuments(inputs.npcs), ToTextDocuments(inputs.overrides)));
            IDictionary<string, ActivityRecipe> recipes = ActivityRecipeLoader.Load(inputs.recipesJson, loaded.Data.Activities, "execution/recipes.json");

            var npcDocs = new Dictionary<string, JObject>(StringComparer.Ordinal);
            foreach (var document in inputs.npcs)
            {
                var root = JObject.Parse(document.Value);
                npcDocs[(string)root["npcId"]] = root;
            }

            var flagValues = new Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (string flag in context.flags) flagValues[flag] = true;
            var world = new WorldContextSnapshot(context.weather, flagValues);
            var resolver = new ScheduleResolver(loaded.Data);
            int absoluteDay = Array.IndexOf(Days, context.dayOfWeek) + 1;

            var portrait = new ScheduleDayPortrait
            {
                context = context,
                generatedAtUtc = generatedAtUtc,
                dataHash = DataHash(inputs),
            };
            foreach (string diagnostic in loaded.Diagnostics)
                portrait.diagnostics.Add(new ScheduleDayDiagnostic { code = LoaderCode(diagnostic), message = diagnostic });

            foreach (string npcId in loaded.Data.NpcSchedules.Keys.OrderBy(x => x, StringComparer.Ordinal))
            {
                var npc = new ScheduleDayNpc { npcId = npcId };
                portrait.npcs.Add(npc);
                JObject npcDoc;
                npcDocs.TryGetValue(npcId, out npcDoc);
                HashSet<string> own = OwnEntryIds(npcDoc);

                int minute = 0;
                while (minute < MinutesPerDay)
                {
                    var intent = resolver.Resolve(npcId, new GameTimeSnapshot(absoluteDay, minute, 0), world).Intent;
                    int end = Math.Min(MinutesPerDay, intent.ValidUntil);
                    if (end <= minute) throw new InvalidOperationException("Janela de validade sem avanço em " + npcId + " às " + minute + ".");

                    var block = new ScheduleDayBlock
                    {
                        entryId = intent.EntryId,
                        start = minute,
                        end = end,
                        activityId = intent.ActivityId,
                        targetId = intent.TargetId,
                        origin = OriginOf(intent, own),
                    };
                    if (intent.Origin == ScheduleOrigin.Fallback)
                        npc.diagnostics.Add(new ScheduleDayDiagnostic
                        {
                            entryId = intent.EntryId, code = "gap",
                            message = "Lacuna às " + Clock(minute) + "; idle até a próxima fronteira da agenda."
                        });
                    AddActivityFacts(block, npc, intent.ActivityId, recipes, inputs.actionLibrary);
                    npc.blocks.Add(block);
                    minute = end;
                }
            }

            foreach (var diagnostic in inputs.validatorDiagnostics)
            {
                var target = string.IsNullOrEmpty(diagnostic.scope) ? null : portrait.npcs.FirstOrDefault(n => n.npcId == diagnostic.scope);
                var item = new ScheduleDayDiagnostic { code = diagnostic.code, message = diagnostic.message };
                if (target != null) target.diagnostics.Add(item); else portrait.diagnostics.Add(item);
            }
            return portrait;
        }

        private static void AddActivityFacts(ScheduleDayBlock block, ScheduleDayNpc npc, string activityId,
            IDictionary<string, ActivityRecipe> recipes, StudioActionLibrary library)
        {
            ActivityRecipe recipe;
            bool hasRecipe = recipes.TryGetValue(activityId, out recipe);
            block.recipe = hasRecipe ? "ok" : "missing";
            if (!hasRecipe)
                npc.diagnostics.Add(new ScheduleDayDiagnostic { entryId = block.entryId, code = "recipe_missing", message = "Atividade " + activityId + " sem receita executável." });

            string actionId = StudioActionIdOf(recipe) ?? (recipe != null && recipe.Source != null ? recipe.Source.ActionId : null);
            if (actionId == null && !activityId.StartsWith("studio_", StringComparison.Ordinal)) return;

            block.studioAction = BuildForm(actionId, recipe != null && recipe.Source != null ? recipe.Source.Revision : null, library);
            if (block.studioAction.status == "missing_action")
                npc.diagnostics.Add(new ScheduleDayDiagnostic { entryId = block.entryId, code = "studio_action_missing", message = "Ação " + (actionId ?? "sem ID") + " ausente da biblioteca de ações." });
            else if (block.studioAction.status == "revision_mismatch")
                npc.diagnostics.Add(new ScheduleDayDiagnostic { entryId = block.entryId, code = "studio_action_revision_mismatch", message = "Ação " + actionId + " tem revisão diferente da publicada." });
        }

        // Forma da ação lida da biblioteca: soma as durações por fase (enter, execute, exit).
        internal static ScheduleDayStudioForm BuildForm(string actionId, string revision, StudioActionLibrary library)
        {
            var form = new ScheduleDayStudioForm { actionId = actionId, revision = revision };
            StudioAction action = library != null && actionId != null ? library.Find(actionId) : null;
            if (action == null)
            {
                form.status = "missing_action";
                return form;
            }
            double enter = 0, execute = 0, exit = 0;
            for (int i = 0; i < action.SegmentCount; i++)
            {
                StudioActionSegment segment = action.GetSegment(i);
                if (segment.Phase == "enter") enter += segment.DurationSeconds;
                else if (segment.Phase == "exit") exit += segment.DurationSeconds;
                else execute += segment.DurationSeconds;
            }
            form.enterSeconds = enter;
            form.iterationSeconds = execute;
            form.exitSeconds = exit;
            form.repeat = action.RepeatMode;
            form.repeatCount = action.RepeatCount;
            form.status = string.Equals(action.Revision, revision, StringComparison.Ordinal) ? "ok" : "revision_mismatch";
            return form;
        }

        internal static string ToJson(ScheduleDayPortrait portrait)
        {
            return JsonConvert.SerializeObject(portrait, Formatting.Indented, new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore,
            });
        }

        private static string StudioActionIdOf(ActivityRecipe recipe)
        {
            const string prefix = "studio:";
            if (recipe == null || recipe.Steps == null) return null;
            foreach (ActivityStep step in recipe.Steps)
                if (step.Action == "play_animation" && step.Animation != null && step.Animation.StartsWith(prefix, StringComparison.Ordinal))
                {
                    // spec 128: studio:<id>#k referencia o trecho k da mesma ação; o ID é a parte antes de '#'.
                    string id = step.Animation.Substring(prefix.Length);
                    int hash = id.IndexOf('#');
                    return hash >= 0 ? id.Substring(0, hash) : id;
                }
            return null;
        }

        private static string OriginOf(ActivityIntent intent, HashSet<string> own)
        {
            if (intent.Origin == ScheduleOrigin.Override) return "override:" + intent.SourceId;
            if (intent.Origin == ScheduleOrigin.Fallback) return "fallback";
            return own.Contains(intent.EntryId) ? "npc" : "template";
        }

        private static HashSet<string> OwnEntryIds(JObject npcDoc)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (npcDoc == null) return ids;
            foreach (string key in new[] { "entries", "replaceEntries", "addEntries" })
                foreach (JToken token in npcDoc[key] as JArray ?? new JArray())
                    if (token["id"] != null) ids.Add((string)token["id"]);
            return ids;
        }

        private static string LoaderCode(string diagnostic)
        {
            if (diagnostic.IndexOf("lacuna", StringComparison.Ordinal) >= 0) return "gap";
            if (diagnostic.IndexOf("conflito", StringComparison.Ordinal) >= 0) return "priority_conflict";
            return "loader";
        }

        private static string Clock(int minute) => (minute / 60).ToString("D2") + ":" + (minute % 60).ToString("D2");

        private static List<ScheduleTextDocument> ToTextDocuments(List<KeyValuePair<string, string>> items)
        {
            return items.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => new ScheduleTextDocument(x.Key, x.Value)).ToList();
        }

        private static string DataHash(ScheduleDayInputs inputs)
        {
            var sb = new StringBuilder();
            sb.Append("activities\n").Append(inputs.activitiesJson).Append("\nrecipes\n").Append(inputs.recipesJson);
            foreach (var group in new[] { inputs.templates, inputs.npcs, inputs.overrides })
                foreach (var item in group.OrderBy(x => x.Key, StringComparer.Ordinal))
                    sb.Append('\n').Append(item.Key).Append('\n').Append(item.Value);
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()))).Replace("-", "").ToLowerInvariant();
        }
    }
}
