using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Freyja.InteractionProfiles.Editor
{
    // Ponte do pedido de aplicação de perfil (spec 132, FR-007, T009). Um pedido por vez, sem diálogos.
    // Lê interaction-apply-request.json na pasta da ponte, faz dry-run ou aplicação pelo importador e grava
    // interaction-apply-response.json. Só depois da resposta o pedido é apagado: o Studio nunca vê pedido sem resposta.
    // Com o Unity fechado o pedido fica pendente e sem efeito; o Studio lê esse estado por GET.
    public static class InteractionApplyBridge
    {
        public const string RequestFileName = "interaction-apply-request.json";
        public const string ResponseFileName = "interaction-apply-response.json";
        public const string ApplicationsFileName = "interaction-applications.json";
        public const string CatalogFileName = "interaction-catalog.json";

        private static readonly Regex ProfileIdPattern = new Regex("^[a-z0-9][a-z0-9_-]{1,63}$");
        private static readonly Regex HashPattern = new Regex("^[a-f0-9]{64}$");
        private static bool processing;

        // Chamado a cada tick do Editor. Re-entrada (ex.: refresh de assets durante a aplicação) é ignorada.
        public static void Process(string bridgeRoot, string previewsRoot, Func<bool> isPlaying, Func<JObject> buildCatalog)
        {
            string requestPath = Path.Combine(bridgeRoot, RequestFileName);
            if (processing || !File.Exists(requestPath)) return;
            processing = true;
            try
            {
                JObject response = Handle(File.ReadAllText(requestPath), previewsRoot, isPlaying, buildCatalog);
                WriteAtomically(Path.Combine(bridgeRoot, ResponseFileName), response.ToString(Formatting.Indented));
                File.Delete(requestPath);
            }
            finally
            {
                processing = false;
            }
        }

        // Resposta para um pedido. Não lança: recusas viram status "refused" com errors por campo.
        internal static JObject Handle(string requestJson, string previewsRoot, Func<bool> isPlaying, Func<JObject> buildCatalog)
        {
            JObject request;
            try { request = JObject.Parse(requestJson); }
            catch (JsonException e)
            {
                return Response(null, null, 0, false, "refused", "request_unreadable", "Pedido ilegível.", null, null,
                    new[] { Err("", "json_invalid", e.Message) }, null);
            }

            string requestId = Str(request["requestId"]);
            string profileId = Str(request["profileId"]);
            int revision = request["revision"] is JValue rv && rv.Type == JTokenType.Integer ? (int)rv : 0;
            bool dryRun = request["dryRun"] is JValue dv && dv.Type == JTokenType.Boolean && (bool)dv;
            string destination = Str(request["destinationPath"]);

            var errors = new List<InteractionProfileError>();
            ValidateRequest(request, errors);
            if (errors.Count > 0)
                return Response(requestId, profileId, revision, dryRun, "refused", "request_invalid",
                    "Pedido recusado: corrija os campos indicados.", null, destination, errors, null);
            if (isPlaying())
                return Response(requestId, profileId, revision, dryRun, "refused", "play_mode",
                    "Saia do Play Mode para aplicar o perfil.", null, destination, errors, null);
            try { WriteCatalog(previewsRoot, buildCatalog()); }
            catch (Exception e)
            {
                return Response(requestId, profileId, revision, dryRun, "refused", "catalog_failed",
                    "Catálogo de interação indisponível: " + e.Message, null, destination, errors, null);
            }

            InteractionProfilePlan plan = InteractionProfileImporter.Plan(request["profile"].ToString(Formatting.None), destination);
            if (!dryRun) plan = InteractionProfileImporter.Apply(plan, Str(request["expectedDestinationHash"]));
            if (!dryRun && (plan.Status == "applied" || plan.Status == "noop"))
            {
                // Dependência de exclusão no Studio e catálogo atualizados depois de qualquer aplicação aceita.
                TryRecord(plan, ApplicationsFileName, "registry_write_failed",
                    () => RecordApplication(previewsRoot, profileId, revision, destination, DateTime.UtcNow));
                TryRecord(plan, CatalogFileName, "catalog_write_failed", () => WriteCatalog(previewsRoot, buildCatalog()));
            }
            return Response(requestId, profileId, revision, dryRun, plan.Status, plan.Reason, plan.Diff, plan.DestinationHash,
                destination, plan.Errors, plan.Slots);
        }

        // Registro de aplicações (lista de dependências da exclusão no Studio): uma entrada por perfil e prefab.
        internal static void RecordApplication(string previewsRoot, string profileId, int revision, string prefab, DateTime appliedUtc)
        {
            string path = Path.Combine(previewsRoot, ApplicationsFileName);
            JArray list = File.Exists(path) ? JArray.Parse(File.ReadAllText(path)) : new JArray();
            foreach (JToken stale in list.Where(entry => entry is JObject o && Str(o["profileId"]) == profileId && Str(o["prefab"]) == prefab).ToList())
                stale.Remove();
            list.Add(new JObject
            {
                ["profileId"] = profileId, ["revision"] = revision, ["prefab"] = prefab, ["appliedUtc"] = appliedUtc.ToString("o"),
            });
            WriteAtomically(path, list.ToString(Formatting.Indented));
        }

        internal static void WriteCatalog(string previewsRoot, JObject catalog) =>
            WriteAtomically(Path.Combine(previewsRoot, CatalogFileName), catalog.ToString(Formatting.Indented));

        private static void ValidateRequest(JObject request, List<InteractionProfileError> errors)
        {
            if (!Guid.TryParse(Str(request["requestId"]) ?? string.Empty, out _))
                errors.Add(Err("requestId", "invalid_request_id", "requestId: GUID do pedido."));
            string profileId = Str(request["profileId"]);
            if (profileId == null || !ProfileIdPattern.IsMatch(profileId))
                errors.Add(Err("profileId", "invalid_id", "profileId inválido."));
            if (!(request["revision"] is JValue rv && rv.Type == JTokenType.Integer && (int)rv >= 1))
                errors.Add(Err("revision", "invalid_revision", "revision: inteiro a partir de 1."));
            if (!(request["dryRun"] is JValue dv && dv.Type == JTokenType.Boolean))
                errors.Add(Err("dryRun", "invalid_dry_run", "dryRun: booleano."));
            string destination = Str(request["destinationPath"]);
            if (destination == null || !destination.StartsWith("Assets/", StringComparison.Ordinal) ||
                !destination.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) || destination.Contains(".."))
                errors.Add(Err("destinationPath", "invalid_destination", "Destino: prefab (.prefab) dentro de Assets/."));
            bool dryRun = request["dryRun"] is JValue d && d.Type == JTokenType.Boolean && (bool)d;
            if (!dryRun && !HashPattern.IsMatch(Str(request["expectedDestinationHash"]) ?? string.Empty))
                errors.Add(Err("expectedDestinationHash", "hash_required", "Aplicar exige o hash do destino lido na prévia."));
            if (!(request["profile"] is JObject))
                errors.Add(Err("profile", "invalid_profile", "profile: documento do perfil ausente."));
        }

        private static void TryRecord(InteractionProfilePlan plan, string fileName, string code, Action write)
        {
            try { write(); }
            catch (Exception e) { plan.Errors.Add(Err(fileName, code, e.Message)); }
        }

        private static JObject Response(string requestId, string profileId, int revision, bool dryRun, string status, string reason,
            string diff, string destinationHash, string destination, IEnumerable<InteractionProfileError> errors,
            IEnumerable<InteractionSlotDiff> slots)
        {
            return new JObject
            {
                ["requestId"] = Nullable(requestId),
                ["profileId"] = Nullable(profileId),
                ["revision"] = revision,
                ["dryRun"] = dryRun,
                ["destinationPath"] = Nullable(destination),
                ["status"] = status,
                ["reason"] = Nullable(reason),
                ["diff"] = Nullable(diff),
                ["destinationHash"] = Nullable(destinationHash),
                ["errors"] = new JArray((errors ?? Array.Empty<InteractionProfileError>()).Select(e => new JObject
                {
                    ["path"] = e.Path, ["code"] = e.Code, ["message"] = e.Message,
                })),
                ["slots"] = new JArray((slots ?? Array.Empty<InteractionSlotDiff>()).Select(s => new JObject
                {
                    ["slotId"] = s.SlotId, ["status"] = s.Status,
                    ["fields"] = new JArray(s.Fields.Select(f => new JObject { ["field"] = f.Field, ["status"] = f.Status, ["detail"] = f.Detail })),
                })),
                ["observedAtUtc"] = DateTime.UtcNow.ToString("o"),
            };
        }

        // Grava em arquivo temporário do mesmo diretório e troca por substituição (sem janela sem arquivo).
        private static void WriteAtomically(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(temporary, text, new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }

        private static string Str(JToken token) => token is JValue value && value.Type == JTokenType.String ? (string)value : null;

        private static JToken Nullable(string value) => value == null ? JValue.CreateNull() : new JValue(value);

        private static InteractionProfileError Err(string path, string code, string message) =>
            new InteractionProfileError { Path = path, Code = code, Message = message };
    }
}
