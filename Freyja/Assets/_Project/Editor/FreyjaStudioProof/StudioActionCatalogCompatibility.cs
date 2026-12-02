using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Freyja.StudioProof.Editor
{
    // Spec 131: compatibilidade de uma ação com o catálogo publicado, por ativos e não por geração.
    // Mesma regra do servidor (Tools/FreyjaStudioProof, predicado de compatibilidade de catálogo):
    // compatível se a geração é igual; senão o rig (item model + assinatura) e cada clipe de segmento
    // (não deslocamento) e cada prop precisam existir como ativos prontos com a mesma identidade, duração-base e loop.
    public static class StudioActionCatalogCompatibility
    {
        public sealed class Result
        {
            public bool Compatible;
            public string Reason;
            public string Field;
        }

        private const double DurationTolerance = 1e-4;

        public static Result Check(JObject action, JObject catalog)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            var generation = (string)action["catalogGenerationId"];
            if (generation != null && generation == (string)catalog["generationId"]) return Compatible();

            var items = (catalog["items"] as JArray)?.OfType<JObject>().ToList();
            if (items == null) return Incompatible("catalogGenerationId", "Catálogo indisponível ou inválido.");

            var version = (int?)action["schemaVersion"] ?? 0;
            var rig = action["rig"] as JObject;
            if (rig == null) return Incompatible("rig", "Rig ausente na ação.");
            var model = items.FirstOrDefault(item => (string)item["type"] == "model" && Same(item, rig));
            if (model == null || (string)model["rigSignature"] != (string)rig["signature"])
                return Incompatible("rig", "Rig mudou: o modelo de referência saiu do catálogo ou tem outra assinatura.");

            var segments = action["segments"] as JArray;
            if (segments == null) return Incompatible("segments", "Segmentos ausentes na ação.");
            for (var i = 0; i < segments.Count; i++)
            {
                var segment = segments[i] as JObject;
                var field = "segments[" + i + "]";
                var number = i + 1;
                if (segment == null) return Incompatible(field, "Segmento " + number + " inválido.");
                // Deslocamento (v6) não tem clipe: não afeta a compatibilidade.
                if ((string)segment["kind"] == "goto") continue;

                var clip = segment["clip"] as JObject;
                var anim = items.FirstOrDefault(item => (string)item["type"] == "animation" && Same(item, clip));
                if (anim == null) return Incompatible(field + ".clip", "Clipe do segmento " + number + " ausente no catálogo.");
                if ((string)anim["status"] != "ready") return Incompatible(field + ".clip", "Clipe do segmento " + number + " não está pronto no catálogo.");
                if (!Same(anim["sourceAsset"], clip)) return Incompatible(field + ".clip", "Clipe do segmento " + number + " mudou de identidade no catálogo.");
                if (!Same(anim["character"], rig) || (string)anim["rigSignature"] != (string)rig["signature"])
                    return Incompatible("rig", "Rig mudou: o clipe do segmento " + number + " usa outro rig.");

                // Spec 129: loop só na v5 e na fase Execução; qualquer outro caso precisa dizer false.
                var loop = (bool?)anim["loop"];
                var loopAllowed = loop == true && version >= 5 && (string)segment["phase"] == "execute";
                if (loop != false && !loopAllowed)
                    return Incompatible(field + ".clip", "Loop do clipe do segmento " + number + " mudou ou não é aceito nesta fase.");

                var catalogDuration = (double?)anim["durationSeconds"];
                if (catalogDuration == null) return Incompatible(field + ".clip", "Duração do clipe do segmento " + number + " ausente no catálogo.");
                if (version >= 5)
                {
                    // v5: a duração gravada é efetiva (trecho e velocidade); o que se confere é o fim do trecho.
                    var clipOut = (double?)segment["clipOut"];
                    if (clipOut == null || clipOut.Value > catalogDuration.Value + DurationTolerance)
                        return Incompatible(field + ".clipOut", "O trecho do clipe do segmento " + number + " passa da duração no catálogo.");
                }
                else
                {
                    var duration = (double?)segment["durationSeconds"];
                    if (duration == null || Math.Abs(catalogDuration.Value - duration.Value) > DurationTolerance)
                        return Incompatible(field + ".durationSeconds", "Duração do clipe do segmento " + number + " mudou (ação " + Describe(duration) + ", catálogo " + Describe(catalogDuration) + ").");
                }
            }

            var instances = new List<JObject>();
            if (version >= 7)
            {
                if (action["props"] is JArray list) instances.AddRange(list.OfType<JObject>());
            }
            else if (action["prop"] is JObject single) instances.Add(single);
            for (var k = 0; k < instances.Count; k++)
            {
                var field = version >= 7 ? "props[" + k + "].asset" : "prop.asset";
                var asset = instances[k]["asset"] as JObject;
                var propItem = items.FirstOrDefault(item => (string)item["type"] == "prop" && Same(item, asset));
                if (propItem == null || (string)propItem["status"] != "ready" || !Same(propItem["sourceAsset"], asset))
                    return Incompatible(field, "Prop da instância " + (k + 1) + " indisponível ou ausente no catálogo.");
            }

            return Compatible();
        }

        private static Result Compatible() => new Result { Compatible = true };
        private static Result Incompatible(string field, string reason) => new Result { Compatible = false, Field = field, Reason = reason };
        private static string Describe(double? value) => value?.ToString("R", System.Globalization.CultureInfo.InvariantCulture) ?? "ausente";

        // Identidade por guid + localFileId (mesma comparação usada pelo importador).
        private static bool Same(JToken candidate, JToken expected)
        {
            var a = candidate as JObject;
            var b = expected as JObject;
            if (a == null || b == null) return false;
            var guid = (string)a["guid"];
            return guid != null && guid == (string)b["guid"] && (string)a["localFileId"] == (string)b["localFileId"];
        }
    }
}
