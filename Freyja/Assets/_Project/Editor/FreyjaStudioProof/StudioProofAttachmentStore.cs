using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Editor
{
    internal static class StudioProofAttachmentStore
    {
        internal const string AssetRoot = "Assets/_Project/Studio/Attachments";
        internal static string AbsoluteRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "_Project/Studio/Attachments"));

        internal static string GetPath(string id)
        {
            if (!Guid.TryParseExact(id, "D", out var uuid) || id != uuid.ToString("D"))
                throw new InvalidOperationException("A definição precisa ter um UUID minúsculo válido.");
            if (!Directory.Exists(AbsoluteRoot) || (File.GetAttributes(AbsoluteRoot) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidOperationException("A pasta de definições está ausente ou é um link.");
            var path = Path.Combine(AbsoluteRoot, id + ".json");
            if (!File.Exists(path)) throw new FileNotFoundException("Definição salva não encontrada.", path);
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidOperationException("A definição salva não pode ser um link.");
            return path;
        }

        internal static string ReadAndImport(string id)
        {
            var path = GetPath(id);
            var json = File.ReadAllText(path);
            var document = JObject.Parse(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            if ((string)document["id"] != id || document["revision"]?.Type != JTokenType.String ||
                string.IsNullOrWhiteSpace((string)document["revision"]) || document["sampleId"]?.Type != JTokenType.String ||
                ((string)document["sampleId"] != "collect_water" && (string)document["sampleId"] != "fish"))
                throw new InvalidOperationException("ID, revisão ou destino da definição são inválidos.");
            AssetDatabase.ImportAsset(AssetRoot + "/" + id + ".json", ImportAssetOptions.ForceSynchronousImport);
            if (string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(AssetRoot + "/" + id + ".json")))
                throw new InvalidOperationException("O Unity não conseguiu importar a definição e seu .meta.");
            return json;
        }
    }
}
