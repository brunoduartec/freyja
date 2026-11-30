using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Freyja.Studio.Actions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Editor
{
    public static class StudioProofActionImporter
    {
        internal sealed class Prepared
        {
            internal JObject document;
            internal AnimationClip[] clips;
            internal AnimationClip clip => clips != null && clips.Length > 0 ? clips[0] : null;
            internal StudioAction destination;
            internal string path, before, destinationGuid, catalogPath, catalogHash, json;
            internal bool divergent, alreadyApplied;
        }

        internal static Action BeforeSaveForTests;

        [MenuItem("Freyja/Studio Proof/Import action")]
        private static void Import()
        {
            try
            {
                var source = EditorUtility.OpenFilePanel("Ação exportada", "", "json");
                if (string.IsNullOrEmpty(source)) return;
                var destination = EditorUtility.SaveFilePanelInProject("Destino da ação", "StudioAction", "asset", "Selecione o asset de destino");
                if (string.IsNullOrEmpty(destination)) return;
                var catalog = Path.Combine(StudioProofAttachmentApplier.GetToolPaths().previews, "source-catalog.json");
                var prepared = Prepare(File.ReadAllText(source), catalog, destination);
                var old = prepared.destination ? prepared.destination.Revision : "(novo)";
                if (prepared.alreadyApplied) { EditorUtility.DisplayDialog("Ação", "Revisão já aplicada sem alterações locais.", "OK"); return; }
                var summary = "Destino: " + destination + "\nAção: " + (string)prepared.document["id"] +
                    "\nRevisão: " + old + " → " + (string)prepared.document["revision"] +
                    "\nClip(s): " + string.Join(" → ", prepared.clips.Select(clip => clip.name)) + "\nRig: " + (string)prepared.document["rig"]["signature"] +
                    (prepared.divergent ? "\n\nO destino contém alterações locais; confirmar substituição." : "");
                if (!EditorUtility.DisplayDialog("Prévia da ação", summary, "Aplicar", "Cancelar")) return;
                if (File.ReadAllText(source) != prepared.json) throw new InvalidOperationException("O documento mudou após a prévia.");
                Apply(prepared);
            }
            catch (Exception e) { Debug.LogException(e); EditorUtility.DisplayDialog("Importação recusada", e.Message, "OK"); }
        }

        internal static Prepared Prepare(string json, string catalogPath, string path)
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Importação indisponível em Play Mode.");
            if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/_Project/", StringComparison.Ordinal) || !path.EndsWith(".asset", StringComparison.Ordinal))
                throw new InvalidOperationException("Destino deve ser um asset em Assets/_Project/.");
            var existing = AssetDatabase.LoadMainAssetAtPath(path);
            if (existing && !(existing is StudioAction)) throw new InvalidOperationException("Destino ocupado por outro tipo de asset.");
            var doc = ParseObject(json);
            Fields(doc, "schemaVersion,id,name,catalogGenerationId,rig,segments,revision");
            if (doc["schemaVersion"]?.Type != JTokenType.Integer || ((int)doc["schemaVersion"] != 1 && (int)doc["schemaVersion"] != 2)) throw new InvalidOperationException("Schema inválido.");
            var schemaVersion = (int)doc["schemaVersion"];
            Uuid(doc["id"]); Str(doc["name"]); Hex(doc["revision"], 64); Hex(doc["catalogGenerationId"], 32);
            var rig = doc["rig"] as JObject; Fields(rig, "guid,localFileId,signature"); Identity(rig); Hex(rig["signature"],64);
            var segments = doc["segments"] as JArray;
            if (segments == null || segments.Count < 1 || segments.Count > (schemaVersion == 1 ? 1 : 3))
                throw new InvalidOperationException(schemaVersion == 1 ? "A v1 exige exatamente um segmento." : "A v2 exige de um a três segmentos.");
            var segmentIds = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            var copy = (JObject)doc.DeepClone(); copy.Remove("revision");
            if (Hash(Canonical(copy)) != (string)doc["revision"]) throw new InvalidOperationException("Revisão não corresponde ao conteúdo.");
            var catalogJson = File.ReadAllText(catalogPath);
            var catalog = ParseObject(catalogJson);
            if ((int?)catalog["schemaVersion"] != 1 || (string)catalog["generationId"] != (string)doc["catalogGenerationId"] || !(catalog["items"] is JArray items))
                throw new InvalidOperationException("Catálogo ausente ou geração obsoleta.");
            var character = Resolve(rig) as GameObject;
            if (!character) throw new InvalidOperationException("Rig original indisponível.");
            var animator = character.GetComponentInChildren<Animator>(true);
            if (!animator || !animator.isHuman || RigSignature(animator.transform) != (string)rig["signature"])
                throw new InvalidOperationException("A hierarquia do rig original mudou.");
            var clips = new AnimationClip[segments.Count];
            for (var i = 0; i < segments.Count; i++)
            {
                if (!(segments[i] is JObject segment)) throw new InvalidOperationException($"Segmento {i + 1} inválido.");
                Fields(segment, "id,clip,durationSeconds,playback,speed"); Uuid(segment["id"]);
                if (!segmentIds.Add((string)segment["id"])) throw new InvalidOperationException("IDs de segmento devem ser únicos.");
                var clipId = segment["clip"] as JObject; Fields(clipId,"guid,localFileId"); Identity(clipId);
                if ((string)segment["playback"] != "once" || !Number(segment["speed"], out var speed) || speed != 1 ||
                    !Number(segment["durationSeconds"], out var duration) || duration <= 0)
                    throw new InvalidOperationException($"Playback ou duração inválidos no segmento {i + 1}.");
                var matches = items.OfType<JObject>().Where(item => (string)item["type"] == "animation" &&
                    (string)item["guid"] == (string)clipId["guid"] && (string)item["localFileId"] == (string)clipId["localFileId"]).ToArray();
                if (matches.Length != 1) throw new InvalidOperationException($"Clip ausente ou duplicado no catálogo no segmento {i + 1}.");
                var item = matches[0];
                if ((string)item["status"] != "ready" || (bool?)item["loop"] != false ||
                    (string)item["sourceAsset"]?["guid"] != (string)clipId["guid"] || (string)item["sourceAsset"]?["localFileId"] != (string)clipId["localFileId"] ||
                    (string)item["character"]?["guid"] != (string)rig["guid"] || (string)item["character"]?["localFileId"] != (string)rig["localFileId"] ||
                    (string)item["rigSignature"] != (string)rig["signature"] || !Number(item["durationSeconds"], out var catalogDuration) || catalogDuration != duration)
                    throw new InvalidOperationException($"Catálogo, rig ou duração incompatíveis no segmento {i + 1}.");
                var clip = Resolve(clipId) as AnimationClip;
                if (!clip || !clip.isHumanMotion || AnimationUtility.GetAnimationClipSettings(clip).loopTime || Math.Abs(clip.length - duration) > 0.00001)
                    throw new InvalidOperationException($"Clip original indisponível ou incompatível no segmento {i + 1}.");
                clips[i] = clip;
            }
            var asset = existing as StudioAction;
            if (asset && !string.IsNullOrEmpty(asset.ActionId) && asset.ActionId != (string)doc["id"]) throw new InvalidOperationException("O destino pertence a outra ação.");
            var before = asset ? EditorJsonUtility.ToJson(asset) : null;
            var so = asset ? new SerializedObject(asset) : null;
            var stored = so?.FindProperty("appliedStateHash").stringValue;
            var actual = asset ? StateHash(asset) : null;
            return new Prepared { document=doc, clips=clips, destination=asset, path=path, before=before, json=json,
                destinationGuid=asset ? AssetDatabase.AssetPathToGUID(path) : null, catalogPath=catalogPath, catalogHash=Hash(catalogJson), divergent=asset && stored != actual,
                alreadyApplied=asset && stored == actual && asset.Revision == (string)doc["revision"] };
        }

        internal static void Apply(Prepared p)
        {
            if (p == null) throw new ArgumentNullException(nameof(p));
            var fresh = Prepare(p.json, p.catalogPath, p.path);
            if (fresh.destination != p.destination || fresh.destinationGuid != p.destinationGuid || fresh.before != p.before || fresh.catalogHash != p.catalogHash || !fresh.clips.SequenceEqual(p.clips)) throw new InvalidOperationException("O destino ou catálogo mudou após a prévia.");
            if (fresh.alreadyApplied) return;
            Undo.IncrementCurrentGroup(); var group = Undo.GetCurrentGroup();
            StudioAction asset = fresh.destination; bool created = false;
            try
            {
                if (!asset) { asset = ScriptableObject.CreateInstance<StudioAction>(); AssetDatabase.CreateAsset(asset,p.path); created=true; Undo.RegisterCreatedObjectUndo(asset,"Import action"); }
                else Undo.RecordObject(asset,"Import action");
                var s = new SerializedObject(asset); var d=p.document; var rig=d["rig"]; var seg=(JObject)d["segments"][0];
                Set(s,"actionId",d["id"]); Set(s,"actionName",d["name"]); Set(s,"revision",d["revision"]); Set(s,"catalogGenerationId",d["catalogGenerationId"]);
                Set(s,"rigGuid",rig["guid"]); Set(s,"rigLocalFileId",rig["localFileId"]); Set(s,"rigSignature",rig["signature"]);
                Set(s,"segmentId",seg["id"]); Set(s,"clipGuid",seg["clip"]["guid"]); Set(s,"clipLocalFileId",seg["clip"]["localFileId"]);
                s.FindProperty("durationSeconds").floatValue=(float)(double)seg["durationSeconds"]; s.FindProperty("clip").objectReferenceValue=p.clip;
                var serializedSegments=s.FindProperty("segments"); serializedSegments.arraySize=((JArray)d["segments"]).Count;
                for(var i=0;i<serializedSegments.arraySize;i++)
                {
                    var source=(JObject)d["segments"][i]; var target=serializedSegments.GetArrayElementAtIndex(i);
                    target.FindPropertyRelative("segmentId").stringValue=(string)source["id"];
                    target.FindPropertyRelative("clipGuid").stringValue=(string)source["clip"]["guid"];
                    target.FindPropertyRelative("clipLocalFileId").stringValue=(string)source["clip"]["localFileId"];
                    target.FindPropertyRelative("durationSeconds").floatValue=(float)(double)source["durationSeconds"];
                    target.FindPropertyRelative("clip").objectReferenceValue=p.clips[i];
                }
                s.ApplyModifiedProperties();
                s.Update(); s.FindProperty("appliedStateHash").stringValue=StateHash(asset); s.ApplyModifiedProperties();
                EditorUtility.SetDirty(asset); BeforeSaveForTests?.Invoke(); AssetDatabase.SaveAssetIfDirty(asset); Undo.CollapseUndoOperations(group);
            }
            catch { Undo.RevertAllDownToGroup(group); if (created) AssetDatabase.DeleteAsset(p.path); else if (asset && p.before != null) { EditorJsonUtility.FromJsonOverwrite(p.before,asset); EditorUtility.SetDirty(asset); } throw; }
        }
        private static void Set(SerializedObject s,string key,JToken value) => s.FindProperty(key).stringValue=(string)value;
        private static string StateHash(StudioAction asset)
        {
            var s = new SerializedObject(asset);
            var fields = new[] { "actionId", "actionName", "revision", "catalogGenerationId", "rigGuid", "rigLocalFileId", "rigSignature", "segmentId", "clipGuid", "clipLocalFileId" };
            var values = fields.Select(key => s.FindProperty(key).stringValue ?? "").ToList();
            values.Add(s.FindProperty("durationSeconds").floatValue.ToString("R", CultureInfo.InvariantCulture));
            var clips=s.FindProperty("segments");
            if(clips.arraySize>0) values.Add("segments="+clips.arraySize.ToString(CultureInfo.InvariantCulture));
            for(var i=0;i<clips.arraySize;i++)
            {
                var segment=clips.GetArrayElementAtIndex(i); var clip=segment.FindPropertyRelative("clip").objectReferenceValue;
                values.Add(segment.FindPropertyRelative("segmentId").stringValue ?? "");
                values.Add(segment.FindPropertyRelative("clipGuid").stringValue ?? "");
                values.Add(segment.FindPropertyRelative("clipLocalFileId").stringValue ?? "");
                values.Add(segment.FindPropertyRelative("durationSeconds").floatValue.ToString("R",CultureInfo.InvariantCulture));
                if (clip && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(clip,out string guid,out long id)) values.Add(guid+":"+id.ToString(CultureInfo.InvariantCulture));
                else values.Add(clip ? "unstable-reference" : "missing-reference");
            }
            if(clips.arraySize==0)
            {
                var legacy=s.FindProperty("clip").objectReferenceValue;
                if (legacy && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(legacy,out string guid,out long id)) values.Add(guid+":"+id.ToString(CultureInfo.InvariantCulture));
                else values.Add(legacy ? "unstable-reference" : "missing-reference");
            }
            return Hash(JsonConvert.SerializeObject(values));
        }
        private static UnityEngine.Object Resolve(JObject id) => StudioProofSourceCatalog.Resolve(new StudioProofSourceCatalog.Item { guid=(string)id["guid"], localFileId=(string)id["localFileId"] });
        private static string RigSignature(Transform root) => Hash(string.Join("\n",root.GetComponentsInChildren<Transform>(true).Select(t => { var parts=new System.Collections.Generic.Stack<string>(); for(var c=t;c && c!=root;c=c.parent) parts.Push(c.name); return string.Join("/",parts); })));
        private static string Hash(string value) { using var sha=SHA256.Create(); return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant(); }
        private static void Fields(JObject o,string fields) { if (o == null || !o.Properties().Select(p=>p.Name).OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(fields.Split(',').OrderBy(x=>x,StringComparer.Ordinal))) throw new InvalidOperationException("Campos ausentes ou não suportados."); }
        private static void Str(JToken t) { if (t?.Type != JTokenType.String || string.IsNullOrWhiteSpace((string)t)) throw new InvalidOperationException("Texto inválido."); }
        private static void Hex(JToken t,int length) { Str(t); if (!Regex.IsMatch((string)t,"^[a-f0-9]{"+length+"}$")) throw new InvalidOperationException("Identidade inválida."); }
        private static void Uuid(JToken t) { Str(t); if (!Guid.TryParseExact((string)t,"D",out _)) throw new InvalidOperationException("UUID inválido."); }
        private static void Identity(JObject o) { Hex(o["guid"],32); Str(o["localFileId"]); if (!long.TryParse((string)o["localFileId"],NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out _)) throw new InvalidOperationException("localFileId inválido."); }
        private static bool Number(JToken t,out double n) { n=0; if (t == null || (t.Type != JTokenType.Float && t.Type != JTokenType.Integer)) return false; n=(double)t; return !double.IsNaN(n) && !double.IsInfinity(n); }
        private static JObject ParseObject(string json)
        {
            using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
            var result = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            if (reader.Read()) throw new InvalidOperationException("Conteúdo após o documento JSON.");
            return result;
        }
        // Matches JSON.stringify, including well-formed escaping of unpaired UTF-16 surrogates.
        private static string CanonicalString(string value)
        {
            var result = new StringBuilder("\"");
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '"': result.Append("\\\""); break;
                    case '\\': result.Append("\\\\"); break;
                    case '\b': result.Append("\\b"); break;
                    case '\f': result.Append("\\f"); break;
                    case '\n': result.Append("\\n"); break;
                    case '\r': result.Append("\\r"); break;
                    case '\t': result.Append("\\t"); break;
                    default:
                        if (c < 0x20 || char.IsLowSurrogate(c) ||
                            (char.IsHighSurrogate(c) && (i + 1 >= value.Length || !char.IsLowSurrogate(value[i + 1]))))
                            result.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else if (char.IsHighSurrogate(c)) { result.Append(c).Append(value[++i]); }
                        else result.Append(c);
                        break;
                }
            }
            return result.Append('"').ToString();
        }
        private static string Canonical(JToken t)
        {
            if (t is JObject o) return "{"+string.Join(",",o.Properties().OrderBy(p=>p.Name,StringComparer.Ordinal).Select(p=>CanonicalString(p.Name)+":"+Canonical(p.Value)))+"}";
            if (t is JArray a) return "["+string.Join(",",a.Select(Canonical))+"]";
            if (t.Type == JTokenType.String) return CanonicalString((string)t);
            if (t.Type == JTokenType.Float || t.Type == JTokenType.Integer)
            {
                double n = (double)t;
                long bits = BitConverter.DoubleToInt64Bits(n == 0 ? 0 : n);
                return "N" + unchecked((ulong)bits).ToString("x16", CultureInfo.InvariantCulture);
            }
            return t.ToString(Formatting.None);
        }
    }
}
