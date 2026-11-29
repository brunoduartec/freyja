using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Freyja.StudioProof.Editor
{
    internal static class StudioProofSourceAttachmentManifest
    {
        internal static StudioProofAttachmentApplier.PreviewManifest Load(string previews, StudioProofAttachmentApplier.AttachmentDocument document, out string json)
        {
            if (document?.clip == null || document.prop == null) throw new InvalidOperationException("A definição não informa animação e prop.");
            var catalogPath = SafeFile(previews, "source-catalog.json");
            json = File.ReadAllText(catalogPath);
            var catalog = JObject.Parse(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            var generation = (string)catalog["generationId"];
            if ((int?)catalog["schemaVersion"] != 1 || !Regex.IsMatch(generation ?? "", "^[a-f0-9]{32}$") || generation != document.generationId || !(catalog["items"] is JArray items))
                throw new InvalidOperationException("A geração do catálogo mudou ou é inválida; prepare e salve novamente.");
            var clip = FindItem(items, "animation", document.clip);
            var prop = FindItem(items, "prop", document.prop);
            VerifyFile(previews, clip);
            VerifyFile(previews, prop);
            var character = clip["character"]?.ToObject<StudioProofAttachmentApplier.AssetIdentity>();
            var rig = (string)clip["rigSignature"];
            var bones = clip["bones"]?.ToObject<StudioProofAttachmentApplier.BoneIdentity[]>();
            if (character == null || !Regex.IsMatch(rig ?? "", "^[a-f0-9]{64}$") || bones == null || bones.Length == 0)
                throw new InvalidOperationException("A animação preparada não contém um rig válido.");
            return new StudioProofAttachmentApplier.PreviewManifest
            {
                schemaVersion = 1,
                generationId = generation,
                character = new StudioProofAttachmentApplier.ManifestAsset { sourceAsset = character, rigSignature = rig, previewPath = (string)clip["previewPath"] },
                clips = new[] { clip.ToObject<StudioProofAttachmentApplier.ClipAsset>() },
                bones = bones,
                props = new[] { prop.ToObject<StudioProofAttachmentApplier.PropAsset>() }
            };
        }

        private static JObject FindItem(JArray items, string type, StudioProofAttachmentApplier.AssetIdentity expected)
        {
            if (expected.id != expected.guid + ":" + expected.localFileId)
                throw new InvalidOperationException("A identidade do recurso não corresponde ao GUID e localFileId.");
            var matches = items.OfType<JObject>().Where(item => (string)item["type"] == type && (string)item["id"] == expected.id).ToArray();
            if (matches.Length != 1 || (string)matches[0]["status"] != "ready")
                throw new InvalidOperationException("Recurso ausente, duplicado ou não preparado no catálogo.");
            var identity = matches[0]["sourceAsset"]?.ToObject<StudioProofAttachmentApplier.AssetIdentity>();
            StudioProofAttachmentApplier.ValidateIdentity(expected, identity, type);
            if ((string)matches[0]["guid"] != expected.guid || (string)matches[0]["localFileId"] != expected.localFileId)
                throw new InvalidOperationException("Identidade inconsistente no catálogo.");
            return matches[0];
        }

        private static void VerifyFile(string previews, JObject item)
        {
            var hash = (string)item["hash"];
            var relative = (string)item["previewPath"];
            if (!Regex.IsMatch(hash ?? "", "^[a-f0-9]{64}$") || string.IsNullOrWhiteSpace(relative) ||
                !relative.StartsWith("generations/sources/", StringComparison.Ordinal))
                throw new InvalidOperationException("A prévia publicada não contém caminho e hash válidos.");
            var actual = StudioProofAttachmentApplier.Hash(File.ReadAllBytes(SafeFile(previews, relative)));
            if (actual != hash) throw new InvalidOperationException("O hash da prévia diverge do catálogo publicado.");
        }

        private static string SafeFile(string root, string relative)
        {
            if (Path.IsPathRooted(relative) || relative.Contains("\\")) throw new InvalidOperationException("Caminho de prévia inválido.");
            var parts = relative.Split('/');
            if (parts.Any(part => string.IsNullOrEmpty(part) || part == "." || part == "..")) throw new InvalidOperationException("Caminho de prévia inválido.");
            var path = Path.GetFullPath(root);
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) throw new InvalidOperationException("A biblioteca de prévias não pode ser um link.");
            foreach (var part in parts)
            {
                path = Path.Combine(path, part);
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) throw new InvalidOperationException("A prévia não pode atravessar links.");
            }
            return path;
        }
    }
}
