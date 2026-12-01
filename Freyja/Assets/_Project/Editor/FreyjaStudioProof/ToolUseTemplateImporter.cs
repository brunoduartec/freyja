using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Freyja.Studio.ToolUse;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Freyja.StudioProof.Editor
{
    /// <summary>
    /// Importa os arquivos .tooluse salvos pelo Freyja Studio como ToolUseTemplate.
    /// O arquivo JSON continua sendo a fonte: o Studio o reabre e regrava; o Unity só lê.
    /// </summary>
    [ScriptedImporter(1, ToolUseTemplateFile.Extension)]
    internal sealed class ToolUseTemplateImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            ToolUseTemplateFile.Data data;
            try { data = ToolUseTemplateFile.Parse(File.ReadAllText(ctx.assetPath)); }
            catch (Exception ex)
            {
                ctx.LogImportError("Template de ferramenta inválido: " + ex.Message);
                return;
            }

            var clip = ToolUseTemplateFile.Resolve<AnimationClip>(data.animation, ctx, out var clipPath);
            var prop = ToolUseTemplateFile.Resolve<GameObject>(data.prop, ctx, out var propPath);
            if (!clip) ctx.LogImportWarning($"Animação não encontrada ({data.animation?.name} · {data.animation?.guid}).");
            if (!prop) ctx.LogImportWarning($"Prop não encontrado ({data.prop?.name} · {data.prop?.guid}).");

            var template = ToolUseTemplate.Create(data.id, data.name, data.revision, clip, prop,
                data.hand == "LeftHand" ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand,
                ToVector3(data.localPosition), ToQuaternion(data.localRotation), ToVector3(data.localScale),
                data.prop?.preparedScaleFactor ?? 1f, ToVector3(data.localPivot));
            template.name = string.IsNullOrEmpty(data.name) ? Path.GetFileNameWithoutExtension(ctx.assetPath) : data.name;
            ctx.AddObjectToAsset("template", template);
            ctx.SetMainObject(template);
        }

        private static Vector3 ToVector3(float[] values) =>
            values != null && values.Length == 3 ? new Vector3(values[0], values[1], values[2]) : Vector3.zero;

        private static Quaternion ToQuaternion(float[] values)
        {
            if (values == null || values.Length != 4) return Quaternion.identity;
            var q = new Quaternion(values[0], values[1], values[2], values[3]);
            var magnitude = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return magnitude > 1e-6f ? new Quaternion(q.x / magnitude, q.y / magnitude, q.z / magnitude, q.w / magnitude) : Quaternion.identity;
        }
    }

    internal static class ToolUseTemplateFile
    {
        internal const string Extension = "tooluse";
        internal const string Kind = "freyja.tooluse";

        [Serializable] internal sealed class AssetRef { public string guid; public string localFileId; public string name; public float preparedScaleFactor = 1f; }
        [Serializable] internal sealed class Data
        {
            public int schemaVersion;
            public string kind;
            public string id;
            public string name;
            public string revision;
            public AssetRef animation;
            public AssetRef prop;
            public string hand;
            public float[] localPosition;
            public float[] localRotation;
            public float[] localScale;
            // Spec 126: opcional; arquivos sem o campo têm pivô zero.
            public float[] localPivot;
        }

        internal static Data Parse(string json)
        {
            var data = JsonUtility.FromJson<Data>(json);
            if (data == null || data.kind != Kind || data.schemaVersion != 1) throw new FormatException("esperado kind freyja.tooluse, schemaVersion 1.");
            if (data.animation == null || data.prop == null) throw new FormatException("animação e prop são obrigatórios.");
            if (data.hand != "RightHand" && data.hand != "LeftHand") throw new FormatException("mão deve ser RightHand ou LeftHand.");
            return data;
        }

        internal static T Resolve<T>(AssetRef reference, AssetImportContext ctx, out string path) where T : UnityEngine.Object
        {
            path = reference == null || string.IsNullOrEmpty(reference.guid) ? "" : AssetDatabase.GUIDToAssetPath(reference.guid);
            if (string.IsNullOrEmpty(path)) return null;
            ctx?.DependsOnSourceAsset(path);
            var candidates = AssetDatabase.LoadAllAssetsAtPath(path).OfType<T>().ToArray();
            var exact = candidates.FirstOrDefault(asset =>
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long localId) &&
                localId.ToString(CultureInfo.InvariantCulture) == reference.localFileId);
            if (exact) return exact;
            return typeof(T) == typeof(GameObject) ? AssetDatabase.LoadAssetAtPath<T>(path) : null;
        }
    }
}
