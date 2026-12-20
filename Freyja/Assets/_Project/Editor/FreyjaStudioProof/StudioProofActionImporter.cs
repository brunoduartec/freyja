using System;
using System.Collections.Generic;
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
            internal AnimationClip clip => clips != null ? clips.FirstOrDefault(c => c != null) : null;
            internal StudioAction destination;
            internal string path, before, destinationGuid, catalogPath, catalogHash, json;
            internal bool divergent, alreadyApplied;
            internal GameObject propPrefab;
            internal Vector2 handScales;
            // v7 (spec 119): prefab de cada instância, na ordem de `props`.
            internal GameObject[] propPrefabs = Array.Empty<GameObject>();
            internal double[] eventTimes = Array.Empty<double>();
        }

        internal static Action BeforeSaveForTests;

        // Biblioteca única de ações Studio (spec 115): um asset só, criado sob demanda.
        internal const string LibraryPath = "Assets/_Project/Studio/Actions/StudioActionLibrary.asset";
        // Testes Edit Mode desligam o registro para não poluir a biblioteca real (ver StudioActionLibrarySandbox).
        internal static bool RegisterInLibraryEnabled = true;

        internal static StudioActionLibrary LoadOrCreateLibrary()
        {
            var library = AssetDatabase.LoadAssetAtPath<StudioActionLibrary>(LibraryPath);
            if (library) return library;
            library = ScriptableObject.CreateInstance<StudioActionLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
            return library;
        }

        // Registra a ação importada na biblioteca; idempotente pelo ActionId.
        internal static void RegisterInLibrary(StudioAction asset)
        {
            var library = LoadOrCreateLibrary();
            if (!library.TryRegister(asset, out string reason))
                throw new InvalidOperationException("Biblioteca de ações: " + reason);
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssetIfDirty(library);
        }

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
                    "\nClip(s): " + string.Join(" → ", prepared.clips.Where(clip => clip != null).Select(clip => clip.name)) + "\nRig: " + (string)prepared.document["rig"]["signature"] +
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
            var declaredVersion = doc["schemaVersion"]?.Type == JTokenType.Integer ? (int)doc["schemaVersion"] : 0;
            Fields(doc, declaredVersion >= 7
                ? "schemaVersion,id,name,catalogGenerationId,rig,segments,props,events,repeat,revision"
                : declaredVersion >= 4
                ? "schemaVersion,id,name,catalogGenerationId,rig,segments,prop,events,repeat,revision"
                : declaredVersion == 3
                ? "schemaVersion,id,name,catalogGenerationId,rig,segments,prop,events,revision"
                : "schemaVersion,id,name,catalogGenerationId,rig,segments,revision");
            if (doc["schemaVersion"]?.Type != JTokenType.Integer || ((int)doc["schemaVersion"] < 1 || (int)doc["schemaVersion"] > 7)) throw new InvalidOperationException("Schema inválido.");
            var schemaVersion = (int)doc["schemaVersion"];
            Uuid(doc["id"]); Str(doc["name"]); Hex(doc["revision"], 64); Hex(doc["catalogGenerationId"], 32);
            var rig = doc["rig"] as JObject; Fields(rig, "guid,localFileId,signature"); Identity(rig); Hex(rig["signature"],64);
            var segments = doc["segments"] as JArray;
            if (segments == null || segments.Count < 1 || segments.Count > (schemaVersion == 1 ? 1 : schemaVersion >= 4 ? 6 : 3))
                throw new InvalidOperationException(schemaVersion == 1 ? "A v1 exige exatamente um segmento." : schemaVersion >= 4 ? "A v4 ou v5 exige de um a seis segmentos." : "A v2 exige de um a três segmentos.");
            var segmentIds = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            var copy = (JObject)doc.DeepClone(); copy.Remove("revision");
            if (Hash(Canonical(copy)) != (string)doc["revision"]) throw new InvalidOperationException("Revisão não corresponde ao conteúdo.");
            var catalogJson = File.ReadAllText(catalogPath);
            var catalog = ParseObject(catalogJson);
            if ((int?)catalog["schemaVersion"] != 1 || !(catalog["items"] is JArray items))
                throw new InvalidOperationException("Catálogo ausente ou inválido.");
            // Spec 131: a geração pode mudar sem mudar os ativos usados; vale o predicado por ativos (mensagem diz o que mudou).
            var compatibility = StudioActionCatalogCompatibility.Check(doc, catalog);
            if (!compatibility.Compatible) throw new InvalidOperationException(compatibility.Reason);
            var character = Resolve(rig) as GameObject;
            if (!character) throw new InvalidOperationException("Rig original indisponível.");
            var animator = character.GetComponentInChildren<Animator>(true);
            if (!animator || !animator.isHuman || RigSignature(animator.transform) != (string)rig["signature"])
                throw new InvalidOperationException("A hierarquia do rig original mudou.");
            var clips = new AnimationClip[segments.Count];
            var catalogItems = new JObject[segments.Count];
            var durations = new double[segments.Count];
            for (var i = 0; i < segments.Count; i++)
            {
                if (!(segments[i] is JObject segment)) throw new InvalidOperationException($"Segmento {i + 1} inválido.");
                // v6 (spec 128): deslocamento não tem clip; só entra na sequência e é validado pelas regras de goto.
                if ((string)segment["kind"] == "goto")
                {
                    if (schemaVersion < 6) throw new InvalidOperationException("Deslocamento exige a versão 6 da ação.");
                    ValidateGotoSegment(segment, i + 1, segmentIds);
                    continue;
                }
                FieldsWithOptional(segment, schemaVersion >= 5 ? "id,clip,durationSeconds,playback,speed,phase,clipIn,clipOut,transitionIn"
                    : schemaVersion == 4 ? "id,clip,durationSeconds,playback,speed,phase" : "id,clip,durationSeconds,playback,speed",
                    (schemaVersion >= 5 ? "source" : "") + (schemaVersion >= 6 ? ",kind" : "")); Uuid(segment["id"]);
                if (segment["kind"] != null && (string)segment["kind"] != "clip") throw new InvalidOperationException($"Tipo de segmento desconhecido no segmento {i + 1}.");
                TemplateSource(segment["source"]);
                if (!segmentIds.Add((string)segment["id"])) throw new InvalidOperationException("IDs de segmento devem ser únicos.");
                var clipId = segment["clip"] as JObject; Fields(clipId,"guid,localFileId"); Identity(clipId);
                if (!Number(segment["speed"], out var speed) || (schemaVersion < 5 && speed != 1) ||
                    (string)segment["playback"] != "once" || !Number(segment["durationSeconds"], out var duration) || duration <= 0)
                    throw new InvalidOperationException($"Playback ou duração inválidos no segmento {i + 1}.");
                // v5 (spec 118): trecho e velocidade; a duração é efetiva, (fim − início) / velocidade.
                double clipIn = 0, clipOut = 0;
                if (schemaVersion >= 5) ValidateTimingV5(segment, speed, duration, i + 1, (string)doc["catalogGenerationId"], (string)rig["signature"], out clipIn, out clipOut);
                var matches = items.OfType<JObject>().Where(item => (string)item["type"] == "animation" &&
                    (string)item["guid"] == (string)clipId["guid"] && (string)item["localFileId"] == (string)clipId["localFileId"]).ToArray();
                if (matches.Length != 1) throw new InvalidOperationException($"Clip ausente ou duplicado no catálogo no segmento {i + 1}.");
                var item = matches[0];
                catalogItems[i] = item; durations[i] = duration;
                // Spec 129: clip em loop só na v5 e só na fase execute; nas demais o catálogo precisa dizer false.
                var loop = (bool?)item["loop"];
                var loopAllowed = loop == true && schemaVersion >= 5 && (string)segment["phase"] == "execute";
                if ((string)item["status"] != "ready" || (loop != false && !loopAllowed) ||
                    (string)item["sourceAsset"]?["guid"] != (string)clipId["guid"] || (string)item["sourceAsset"]?["localFileId"] != (string)clipId["localFileId"] ||
                    (string)item["character"]?["guid"] != (string)rig["guid"] || (string)item["character"]?["localFileId"] != (string)rig["localFileId"] ||
                    (string)item["rigSignature"] != (string)rig["signature"] || !Number(item["durationSeconds"], out var catalogDuration) ||
                    (schemaVersion < 5 && Math.Abs(catalogDuration - duration) > 1e-4) || (schemaVersion >= 5 && clipOut > catalogDuration + 1e-4))
                    throw new InvalidOperationException($"Catálogo, rig ou duração incompatíveis no segmento {i + 1}.");
                var clip = Resolve(clipId) as AnimationClip;
                var clipOk = schemaVersion >= 5
                    ? clip && clip.isHumanMotion && AnimationUtility.GetAnimationClipSettings(clip).loopTime == (loop == true) && clip.length + 1e-4 >= clipOut
                    : clip && clip.isHumanMotion && !AnimationUtility.GetAnimationClipSettings(clip).loopTime && Math.Abs(clip.length - duration) <= 0.00001;
                if (!clipOk)
                    throw new InvalidOperationException($"Clip original indisponível ou incompatível no segmento {i + 1}.");
                if (schemaVersion >= 5 && (clipIn > 0 || clipOut < catalogDuration - 1e-4)) RequireCapability("trim", i + 1, (string)doc["catalogGenerationId"], (string)rig["signature"]);
                clips[i] = clip;
            }
            if (schemaVersion >= 4) { ValidatePhases(segments); ValidateRepeat(doc["repeat"]); }
            if (schemaVersion >= 6) ValidateGotoSequence(segments, (JObject)doc["repeat"]);
            GameObject propPrefab = null;
            GameObject[] propPrefabs = Array.Empty<GameObject>();
            var eventTimes = Array.Empty<double>();
            if (schemaVersion == 7) (propPrefabs, eventTimes) = ValidatePropsV7(doc, items, catalogItems, durations);
            else if (schemaVersion >= 3) (propPrefab, eventTimes) = ValidateProp(doc, items, catalogItems, durations, schemaVersion);
            var asset = existing as StudioAction;
            if (asset && !string.IsNullOrEmpty(asset.ActionId) && asset.ActionId != (string)doc["id"]) throw new InvalidOperationException("O destino pertence a outra ação.");
            var before = asset ? EditorJsonUtility.ToJson(asset) : null;
            var so = asset ? new SerializedObject(asset) : null;
            var stored = so?.FindProperty("appliedStateHash").stringValue;
            var actual = asset ? StateHash(asset) : null;
            float HandScale(HumanBodyBones bone)
            {
                var hand = animator.GetBoneTransform(bone);
                return hand ? Mathf.Abs(hand.lossyScale.x / animator.transform.lossyScale.x) : 0f;
            }
            var handScales = propPrefab || propPrefabs.Length > 0
                ? new Vector2(HandScale(HumanBodyBones.LeftHand), HandScale(HumanBodyBones.RightHand))
                : Vector2.zero;
            return new Prepared { document=doc, clips=clips, destination=asset, path=path, before=before, json=json,
                destinationGuid=asset ? AssetDatabase.AssetPathToGUID(path) : null, catalogPath=catalogPath, catalogHash=Hash(catalogJson), divergent=asset && stored != actual,
                handScales=handScales,
                alreadyApplied=asset && stored == actual && asset.Revision == (string)doc["revision"] && asset.SourceHandScales == handScales,
                propPrefab=propPrefab, propPrefabs=propPrefabs, eventTimes=eventTimes };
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
                var s = new SerializedObject(asset); var d=p.document; var rig=d["rig"];
                // v6: o primeiro segmento de clip é o representante legado (id, clip e duração da ação).
                var seg=(JObject)d["segments"].First(t => (string)t["kind"] != "goto"); var firstClip=p.clips.First(c => c != null);
                Set(s,"actionId",d["id"]); Set(s,"actionName",d["name"]); Set(s,"revision",d["revision"]); Set(s,"catalogGenerationId",d["catalogGenerationId"]);
                Set(s,"rigGuid",rig["guid"]); Set(s,"rigLocalFileId",rig["localFileId"]); Set(s,"rigSignature",rig["signature"]);
                s.FindProperty("sourceHandScales").vector2Value=fresh.handScales;
                Set(s,"segmentId",seg["id"]); Set(s,"clipGuid",seg["clip"]["guid"]); Set(s,"clipLocalFileId",seg["clip"]["localFileId"]);
                var version=(int)d["schemaVersion"]; s.FindProperty("schemaVersion").intValue=version;
                var repeat=version>=4?(JObject)d["repeat"]:null;
                s.FindProperty("repeatMode").stringValue=repeat==null?"once":(string)repeat["mode"];
                s.FindProperty("repeatCount").intValue=repeat!=null&&repeat["count"]?.Type==JTokenType.Integer?(int)repeat["count"]:0;
                s.FindProperty("stopMaxWaitSeconds").floatValue=repeat!=null&&repeat["stop"] is JObject stop?(float)(double)stop["maxWaitSeconds"]:0f;
                s.FindProperty("durationSeconds").floatValue=(float)(double)seg["durationSeconds"]; s.FindProperty("clip").objectReferenceValue=firstClip;
                var serializedSegments=s.FindProperty("segments"); serializedSegments.arraySize=((JArray)d["segments"]).Count;
                for(var i=0;i<serializedSegments.arraySize;i++)
                {
                    var source=(JObject)d["segments"][i]; var target=serializedSegments.GetArrayElementAtIndex(i);
                    target.FindPropertyRelative("segmentId").stringValue=(string)source["id"];
                    target.FindPropertyRelative("kind").stringValue=(string)source["kind"]=="goto"?"goto":"clip";
                    if ((string)source["kind"]=="goto")
                    {
                        // Deslocamento: sem clip nem duração de jogo; destino e prévia só para a timeline e a rota.
                        var destination=(JObject)source["destination"];
                        target.FindPropertyRelative("clipGuid").stringValue="";
                        target.FindPropertyRelative("clipLocalFileId").stringValue="";
                        target.FindPropertyRelative("durationSeconds").floatValue=0f;
                        target.FindPropertyRelative("clip").objectReferenceValue=null;
                        target.FindPropertyRelative("phase").stringValue=(string)source["phase"];
                        target.FindPropertyRelative("speed").floatValue=1f;
                        target.FindPropertyRelative("clipIn").floatValue=0f;
                        target.FindPropertyRelative("clipOut").floatValue=0f;
                        target.FindPropertyRelative("destinationRole").stringValue=(string)destination["role"]??"";
                        target.FindPropertyRelative("destinationLocation").stringValue=(string)destination["location"]??"";
                        target.FindPropertyRelative("previewSeconds").floatValue=(float)(double)source["previewSeconds"];
                        continue;
                    }
                    target.FindPropertyRelative("clipGuid").stringValue=(string)source["clip"]["guid"];
                    target.FindPropertyRelative("clipLocalFileId").stringValue=(string)source["clip"]["localFileId"];
                    target.FindPropertyRelative("durationSeconds").floatValue=(float)(double)source["durationSeconds"];
                    target.FindPropertyRelative("clip").objectReferenceValue=p.clips[i];
                    target.FindPropertyRelative("phase").stringValue=version>=4?(string)source["phase"]:"execute";
                    target.FindPropertyRelative("speed").floatValue=version>=5?(float)(double)source["speed"]:1f;
                    target.FindPropertyRelative("clipIn").floatValue=version>=5?(float)(double)source["clipIn"]:0f;
                    target.FindPropertyRelative("clipOut").floatValue=version>=5?(float)(double)source["clipOut"]:(float)(double)source["durationSeconds"];
                    target.FindPropertyRelative("destinationRole").stringValue="";
                    target.FindPropertyRelative("destinationLocation").stringValue="";
                    target.FindPropertyRelative("previewSeconds").floatValue=0f;
                }
                if (version >= 7) ApplyPropsV7(s, d, p); else ApplyProp(s, d, p);
                s.ApplyModifiedProperties();
                s.Update(); s.FindProperty("appliedStateHash").stringValue=StateHash(asset); s.ApplyModifiedProperties();
                EditorUtility.SetDirty(asset); BeforeSaveForTests?.Invoke(); AssetDatabase.SaveAssetIfDirty(asset); if (RegisterInLibraryEnabled) RegisterInLibrary(asset); Undo.CollapseUndoOperations(group);
            }
            catch { Undo.RevertAllDownToGroup(group); if (created) AssetDatabase.DeleteAsset(p.path); else if (asset && p.before != null) { EditorJsonUtility.FromJsonOverwrite(p.before,asset); EditorUtility.SetDirty(asset); } throw; }
        }
        private static void Set(SerializedObject s,string key,JToken value) => s.FindProperty(key).stringValue=(string)value;
        private static string VectorText(Vector3 v) => string.Join(",",new[]{v.x,v.y,v.z}.Select(x=>x.ToString("R",CultureInfo.InvariantCulture)));
        private static string VectorText(Quaternion q) => string.Join(",",new[]{q.x,q.y,q.z,q.w}.Select(x=>x.ToString("R",CultureInfo.InvariantCulture)));
        private static string StateHash(StudioAction asset)
        {
            var s = new SerializedObject(asset);
            var fields = new[] { "actionId", "actionName", "revision", "catalogGenerationId", "rigGuid", "rigLocalFileId", "rigSignature", "segmentId", "clipGuid", "clipLocalFileId" };
            var values = fields.Select(key => s.FindProperty(key).stringValue ?? "").ToList();
            if (asset.SourceHandScales != Vector2.zero)
                values.Add("hands=" + VectorText((Vector3)asset.SourceHandScales));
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
                // v6 (spec 128): tipo e destino do deslocamento entram na identidade do estado aplicado.
                if (s.FindProperty("schemaVersion").intValue>=6)
                    values.Add("v6|"+segment.FindPropertyRelative("kind").stringValue+"|"+segment.FindPropertyRelative("destinationRole").stringValue+"|"+
                        segment.FindPropertyRelative("destinationLocation").stringValue+"|"+segment.FindPropertyRelative("previewSeconds").floatValue.ToString("R",CultureInfo.InvariantCulture));
                if (s.FindProperty("schemaVersion").intValue>=5)
                    values.Add("v5|"+segment.FindPropertyRelative("speed").floatValue.ToString("R",CultureInfo.InvariantCulture)+"|"+
                        segment.FindPropertyRelative("clipIn").floatValue.ToString("R",CultureInfo.InvariantCulture)+"|"+
                        segment.FindPropertyRelative("clipOut").floatValue.ToString("R",CultureInfo.InvariantCulture));
                if (clip && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(clip,out string guid,out long id)) values.Add(guid+":"+id.ToString(CultureInfo.InvariantCulture));
                else values.Add(clip ? "unstable-reference" : "missing-reference");
            }
            if(clips.arraySize==0)
            {
                var legacy=s.FindProperty("clip").objectReferenceValue;
                if (legacy && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(legacy,out string guid,out long id)) values.Add(guid+":"+id.ToString(CultureInfo.InvariantCulture));
                else values.Add(legacy ? "unstable-reference" : "missing-reference");
            }
            var isLifecycle=s.FindProperty("schemaVersion").intValue>=4;
            if (isLifecycle)
            {
                values.Add("v4|"+s.FindProperty("repeatMode").stringValue+"|"+s.FindProperty("repeatCount").intValue.ToString(CultureInfo.InvariantCulture)+"|"+
                    s.FindProperty("stopMaxWaitSeconds").floatValue.ToString("R",CultureInfo.InvariantCulture));
                for(var i=0;i<clips.arraySize;i++) values.Add("phase="+clips.GetArrayElementAtIndex(i).FindPropertyRelative("phase").stringValue);
            }
            var propPrefabValue=s.FindProperty("propPrefab").objectReferenceValue;
            values.Add("prop="+(s.FindProperty("propInstanceId").stringValue ?? ""));
            values.Add(s.FindProperty("propAnchorSemanticId").stringValue ?? "");
            values.Add(s.FindProperty("propAnchorNodePath").stringValue ?? "");
            if (propPrefabValue && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(propPrefabValue,out string propGuid,out long propLocal)) values.Add(propGuid+":"+propLocal.ToString(CultureInfo.InvariantCulture));
            else values.Add(propPrefabValue ? "unstable-reference" : "missing-reference");
            var pos=s.FindProperty("propLocalPosition").vector3Value; var rot=s.FindProperty("propLocalRotation").quaternionValue;
            var scale=s.FindProperty("propLocalScale").vector3Value; var pivot=s.FindProperty("propLocalPivot").vector3Value;
            values.Add(string.Join(",",new[]{pos.x,pos.y,pos.z,rot.x,rot.y,rot.z,rot.w,scale.x,scale.y,scale.z,pivot.x,pivot.y,pivot.z}
                .Select(v=>v.ToString("R",CultureInfo.InvariantCulture))));
            var eventsProperty=s.FindProperty("events");
            for(var i=0;i<eventsProperty.arraySize;i++)
            {
                var ev=eventsProperty.GetArrayElementAtIndex(i);
                values.Add(string.Join("|",ev.FindPropertyRelative("eventId").stringValue ?? "",ev.FindPropertyRelative("propInstanceId").stringValue ?? "",
                    ev.FindPropertyRelative("eventType").stringValue ?? "",ev.FindPropertyRelative("segmentId").stringValue ?? "",
                    ev.FindPropertyRelative(isLifecycle?"localTimeSeconds":"globalTimeSeconds").floatValue.ToString("R",CultureInfo.InvariantCulture)));
                // v7 (spec 119): destino do transfer entra na identidade do estado aplicado.
                if (s.FindProperty("schemaVersion").intValue>=7)
                    values.Add("v7ev|"+ev.FindPropertyRelative("toAnchorSemanticId").stringValue+"|"+ev.FindPropertyRelative("toAnchorNodePath").stringValue+"|"+
                        VectorText(ev.FindPropertyRelative("toLocalPosition").vector3Value)+"|"+VectorText(ev.FindPropertyRelative("toLocalRotation").quaternionValue)+"|"+
                        VectorText(ev.FindPropertyRelative("toLocalScale").vector3Value)+"|"+VectorText(ev.FindPropertyRelative("toLocalPivot").vector3Value));
            }
            if (s.FindProperty("schemaVersion").intValue>=7)
            {
                // v7 (spec 119): instâncias de prop (id, mão, prefab e encaixe) entram na identidade do estado aplicado.
                var serializedProps=s.FindProperty("props");
                values.Add("v7|props="+serializedProps.arraySize.ToString(CultureInfo.InvariantCulture));
                for(var i=0;i<serializedProps.arraySize;i++)
                {
                    var prop=serializedProps.GetArrayElementAtIndex(i); var prefab=prop.FindPropertyRelative("prefab").objectReferenceValue;
                    string prefabId = prefab && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(prefab,out string pfGuid,out long pfLocal) ? pfGuid+":"+pfLocal.ToString(CultureInfo.InvariantCulture)
                        : prefab ? "unstable-reference" : "missing-reference";
                    values.Add(string.Join("|",prop.FindPropertyRelative("instanceId").stringValue ?? "",prop.FindPropertyRelative("anchorSemanticId").stringValue ?? "",
                        prop.FindPropertyRelative("anchorNodePath").stringValue ?? "",prefabId,VectorText(prop.FindPropertyRelative("localPosition").vector3Value),
                        VectorText(prop.FindPropertyRelative("localRotation").quaternionValue),VectorText(prop.FindPropertyRelative("localScale").vector3Value),
                        VectorText(prop.FindPropertyRelative("localPivot").vector3Value)));
                }
            }
            return Hash(JsonConvert.SerializeObject(values));
        }

        // Schema v3: um prop, âncora Humanoid presente em todo clip, referência direta ao prefab e dois eventos.
        private static (GameObject prefab, double[] eventTimes) ValidateProp(JObject doc, JArray items, JObject[] catalogItems, double[] durations, int schemaVersion)
        {
            var eventsToken = doc["events"] as JArray;
            if (eventsToken == null) throw new InvalidOperationException("Lista de eventos obrigatória.");
            if (doc["prop"] == null || doc["prop"].Type == JTokenType.Null)
            {
                if (eventsToken.Count != 0) throw new InvalidOperationException("Eventos exigem um prop.");
                return (null, Array.Empty<double>());
            }
            var prop = doc["prop"] as JObject;
            var prefab = ValidatePropInstance(prop, items, catalogItems, schemaVersion);

            var segments = (JArray)doc["segments"];
            if (schemaVersion >= 4) return (prefab, ValidateLifecycleEventsFor((string)prop["id"], eventsToken, segments, durations, schemaVersion >= 5));

            var starts = new System.Collections.Generic.Dictionary<string,(double start, double duration)>(StringComparer.Ordinal);
            double cursor = 0;
            for (var i = 0; i < segments.Count; i++) { starts[(string)segments[i]["id"]] = (cursor, durations[i]); cursor += durations[i]; }
            if (eventsToken.Count != 2) throw new InvalidOperationException("Com prop, a ação exige exatamente um attach e um detach.");
            var propId = (string)prop["id"];
            var ids = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            var times = new double[2];
            var byType = new System.Collections.Generic.Dictionary<string,double>(StringComparer.Ordinal);
            for (var i = 0; i < 2; i++)
            {
                var ev = eventsToken[i] as JObject;
                Fields(ev, "id,propInstanceId,type,segmentId,localTimeSeconds"); Uuid(ev["id"]);
                if (!ids.Add((string)ev["id"])) throw new InvalidOperationException("ID de evento repetido.");
                if ((string)ev["propInstanceId"] != propId) throw new InvalidOperationException("Evento referencia outra instância de prop.");
                var type = (string)ev["type"];
                if (type != "attach" && type != "detach") throw new InvalidOperationException("Tipo de evento não suportado.");
                if (byType.ContainsKey(type)) throw new InvalidOperationException("Cada tipo de evento aparece uma vez nesta versão.");
                if (!starts.TryGetValue((string)ev["segmentId"], out var segment)) throw new InvalidOperationException("O segmento do evento não existe na sequência.");
                if (!Number(ev["localTimeSeconds"], out var local) || local < 0 || local > segment.duration)
                    throw new InvalidOperationException("Tempo local fora da duração do segmento.");
                times[i] = segment.start + local;
                byType[type] = times[i];
            }
            if (!byType.ContainsKey("attach") || !byType.ContainsKey("detach")) throw new InvalidOperationException("A ação exige um attach e um detach.");
            var attach = byType["attach"]; var detach = byType["detach"];
            if (Math.Abs(attach - detach) < 1e-9) throw new InvalidOperationException("Attach e detach não podem ocupar o mesmo tempo global.");
            if (attach > detach) throw new InvalidOperationException("O attach deve preceder o detach na sequência.");
            return (prefab, times);
        }

        // Uma instância de prop (v3–v7): id, origem, âncora Humanoid presente em todo clip, encaixe e prefab por identidade.
        private static GameObject ValidatePropInstance(JObject prop, JArray items, JObject[] catalogItems, int schemaVersion)
        {
            FieldsWithOptional(prop, "id,asset,anchor,fit", schemaVersion >= 5 ? "source" : ""); Uuid(prop["id"]);
            TemplateSource(prop["source"]);
            var propAsset = prop["asset"] as JObject; Fields(propAsset, "guid,localFileId"); Identity(propAsset);
            var anchor = prop["anchor"] as JObject; Fields(anchor, "semanticId,nodePath");
            var semantic = (string)anchor["semanticId"];
            if (semantic != "RightHand" && semantic != "LeftHand") throw new InvalidOperationException("A âncora deve ser RightHand ou LeftHand.");
            Str(anchor["nodePath"]);
            var fit = prop["fit"] as JObject; Fields(fit, "localPosition,localRotation,localScale,localPivot");
            Vector(fit["localPosition"], 3, false, "posição"); Vector(fit["localRotation"], 4, false, "rotação");
            Vector(fit["localScale"], 3, true, "escala"); Vector(fit["localPivot"], 3, false, "pivot");
            var rotation = fit["localRotation"].Select(v => (double)v).ToArray();
            if (Math.Sqrt(rotation.Sum(v => v * v)) < 1e-8) throw new InvalidOperationException("Quaternion nulo.");
            // Deslocamentos (v6) não têm clip nem ossos: só os trechos de clip entram na conferência da âncora.
            foreach (var item in catalogItems.Where(entry => entry != null))
            {
                var bones = item["bones"] as JArray;
                if (bones == null || !bones.OfType<JObject>().Any(b => (string)b["semanticId"] == semantic && (string)b["nodePath"] == (string)anchor["nodePath"]))
                    throw new InvalidOperationException("A âncora do prop não existe no rig da ação.");
            }
            var propItems = items.OfType<JObject>().Where(item => (string)item["type"] == "prop" &&
                (string)item["guid"] == (string)propAsset["guid"] && (string)item["localFileId"] == (string)propAsset["localFileId"]).ToArray();
            if (propItems.Length != 1 || (string)propItems[0]["status"] != "ready")
                throw new InvalidOperationException("Prop ausente, duplicado ou indisponível no catálogo.");
            var prefab = Resolve(propAsset) as GameObject;
            if (!prefab) throw new InvalidOperationException("Prefab original do prop indisponível.");
            return prefab;
        }

        // v7 (spec 119): de duas a três instâncias de prop (id, origem e encaixe próprios). Eventos por propInstanceId:
        // attach, detach e transfer (este só com a capacidade aprovada). Regras por instância: attach/detach balanceados
        // por iteração, uma vez por iteração e sem acúmulo; duas instâncias não ocupam a mesma mão ao mesmo tempo;
        // ordem estável no mesmo instante: detach < transfer < attach, depois propInstanceId (ordinal) e id.
        private sealed class PropEventRecord
        {
            public JObject Json;
            public string Id, Type, Instance, Phase, ToSemantic, ToNodePath;
            public int Segment, Rank;
            public double Local;
        }

        private static (GameObject[] prefabs, double[] eventTimes) ValidatePropsV7(JObject doc, JArray items, JObject[] catalogItems, double[] durations)
        {
            var props = doc["props"] as JArray;
            if (props == null || props.Count < 2 || props.Count > 3) throw new InvalidOperationException("A v7 exige de duas a três instâncias de prop.");
            var prefabs = new GameObject[props.Count];
            var semanticOf = new Dictionary<string,string>(StringComparer.Ordinal);
            for (var i = 0; i < props.Count; i++)
            {
                var prop = props[i] as JObject;
                prefabs[i] = ValidatePropInstance(prop, items, catalogItems, 7);
                var id = (string)prop["id"];
                if (semanticOf.ContainsKey(id)) throw new InvalidOperationException("IDs de instância de prop devem ser únicos.");
                semanticOf[id] = (string)prop["anchor"]["semanticId"];
            }

            var eventsToken = doc["events"] as JArray;
            if (eventsToken == null) throw new InvalidOperationException("Lista de eventos obrigatória.");
            var segments = (JArray)doc["segments"];
            var segmentIndex = new Dictionary<string,int>(StringComparer.Ordinal);
            for (var i = 0; i < segments.Count; i++) segmentIndex[(string)segments[i]["id"]] = i;
            var records = new List<PropEventRecord>();
            var eventIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var token in eventsToken)
            {
                var ev = token as JObject;
                var type = (string)ev?["type"];
                if (type != "attach" && type != "detach" && type != "transfer") throw new InvalidOperationException("Tipo de evento não suportado.");
                FieldsWithOptional(ev, type == "transfer" ? "id,propInstanceId,type,segmentId,clipTimeSeconds,toAnchor,toFit" : "id,propInstanceId,type,segmentId,clipTimeSeconds", "");
                Uuid(ev["id"]);
                if (!eventIds.Add((string)ev["id"])) throw new InvalidOperationException("ID de evento repetido.");
                var instance = (string)ev["propInstanceId"];
                if (instance == null || !semanticOf.ContainsKey(instance)) throw new InvalidOperationException("Evento referencia instância de prop inexistente.");
                if (!segmentIndex.TryGetValue((string)ev["segmentId"] ?? string.Empty, out var si)) throw new InvalidOperationException("O segmento do evento não existe na sequência.");
                var segment = (JObject)segments[si];
                if ((string)segment["kind"] == "goto") throw new InvalidOperationException("Evento de prop só pode ficar em segmento de clip.");
                if (!Number(ev["clipTimeSeconds"], out var clipTime)) throw new InvalidOperationException("Tempo do clip inválido.");
                var record = new PropEventRecord { Json = ev, Id = (string)ev["id"], Type = type, Instance = instance, Segment = si,
                    Phase = (string)segment["phase"], Local = ClipToEffective(segment, clipTime), Rank = type == "detach" ? 0 : type == "transfer" ? 1 : 2 };
                if (type == "transfer")
                {
                    var target = ValidateTransferTarget(ev, items, catalogItems);
                    record.ToSemantic = target.semantic; record.ToNodePath = target.nodePath;
                    RequireCapability("transfer", si + 1, (string)doc["catalogGenerationId"], (string)doc["rig"]["signature"]);
                }
                records.Add(record);
            }
            records.Sort((a, b) =>
            {
                var c = a.Segment.CompareTo(b.Segment); if (c != 0) return c;
                c = a.Local.CompareTo(b.Local); if (c != 0) return c;
                c = a.Rank.CompareTo(b.Rank); if (c != 0) return c;
                c = string.CompareOrdinal(a.Instance, b.Instance); if (c != 0) return c;
                return string.CompareOrdinal(a.Id, b.Id);
            });
            var sorted = new JArray();
            foreach (var record in records) sorted.Add(record.Json.DeepClone());
            doc["events"] = sorted;

            // Simulação por instância: estado de anexo, mão atual e ocupação de cada mão.
            var sameInstant = new HashSet<string>(StringComparer.Ordinal);
            foreach (var record in records)
                if (!sameInstant.Add(record.Segment.ToString(CultureInfo.InvariantCulture) + "|" + record.Local.ToString("R", CultureInfo.InvariantCulture) + "|" + record.Instance))
                    throw new InvalidOperationException("Eventos da mesma instância não podem ocupar o mesmo tempo.");
            var attached = new Dictionary<string,bool>(StringComparer.Ordinal);
            var anchorOf = new Dictionary<string,string>(StringComparer.Ordinal);
            var owner = new Dictionary<string,string>(StringComparer.Ordinal);
            foreach (var pair in semanticOf) { attached[pair.Key] = false; anchorOf[pair.Key] = pair.Value; }
            void Step(PropEventRecord r)
            {
                var inst = r.Instance;
                switch (r.Type)
                {
                    case "attach":
                        if (attached[inst]) throw new InvalidOperationException("Attach com prop já anexado.");
                        if (owner.ContainsKey(anchorOf[inst])) throw new InvalidOperationException("Duas instâncias não podem estar anexadas à mesma âncora ao mesmo tempo.");
                        attached[inst] = true; owner[anchorOf[inst]] = inst;
                        break;
                    case "detach":
                        if (!attached[inst]) throw new InvalidOperationException("Detach sem prop anexado.");
                        attached[inst] = false; owner.Remove(anchorOf[inst]);
                        break;
                    default:
                        if (!attached[inst]) throw new InvalidOperationException("Transfer exige instância anexada.");
                        if (r.ToSemantic == anchorOf[inst]) throw new InvalidOperationException("Transfer exige mão diferente da atual.");
                        if (owner.ContainsKey(r.ToSemantic)) throw new InvalidOperationException("Duas instâncias não podem estar anexadas à mesma âncora ao mesmo tempo.");
                        owner.Remove(anchorOf[inst]); anchorOf[inst] = r.ToSemantic; owner[r.ToSemantic] = inst;
                        break;
                }
            }
            foreach (var record in records) if (record.Phase == "enter") Step(record);
            var startAttached = new Dictionary<string,bool>(attached, StringComparer.Ordinal);
            var startAnchor = new Dictionary<string,string>(anchorOf, StringComparer.Ordinal);
            foreach (var record in records) if (record.Phase == "execute") Step(record);
            foreach (var id in attached.Keys)
            {
                if (attached[id] != startAttached[id]) throw new InvalidOperationException("Eventos de execução devem deixar o prop no estado inicial de cada iteração; anexo sem detach na mesma iteração acumularia.");
                if (anchorOf[id] != startAnchor[id]) throw new InvalidOperationException("Transfer na execução deve voltar ao encaixe inicial da iteração.");
            }
            foreach (var record in records) if (record.Phase == "exit") Step(record);
            foreach (var value in attached.Values) if (value) throw new InvalidOperationException("Ao fim da saída o prop deve estar desanexado.");
            return (prefabs, records.Select(record => record.Local).ToArray());
        }

        // transfer (spec 119): destino com mão compatível com o rig e encaixe (ajuste) válido.
        private static (string semantic, string nodePath) ValidateTransferTarget(JObject ev, JArray items, JObject[] catalogItems)
        {
            var to = ev["toAnchor"] as JObject;
            Fields(to, "semanticId,nodePath");
            var semantic = (string)to["semanticId"];
            if (semantic != "RightHand" && semantic != "LeftHand") throw new InvalidOperationException("O destino do transfer deve ser RightHand ou LeftHand.");
            Str(to["nodePath"]);
            var nodePath = (string)to["nodePath"];
            foreach (var item in catalogItems.Where(entry => entry != null))
            {
                var bones = item["bones"] as JArray;
                if (bones == null || !bones.OfType<JObject>().Any(b => (string)b["semanticId"] == semantic && (string)b["nodePath"] == nodePath))
                    throw new InvalidOperationException("O encaixe de destino do transfer não existe no rig da ação.");
            }
            var fit = ev["toFit"] as JObject;
            Fields(fit, "localPosition,localRotation,localScale,localPivot");
            Vector(fit["localPosition"], 3, false, "posição"); Vector(fit["localRotation"], 4, false, "rotação");
            Vector(fit["localScale"], 3, true, "escala"); Vector(fit["localPivot"], 3, false, "pivot");
            if (Math.Sqrt(fit["localRotation"].Select(v => (double)v).Sum(v => v * v)) < 1e-8) throw new InvalidOperationException("Quaternion nulo.");
            return (semantic, nodePath);
        }

        // v5 (spec 118): recusa velocidade, trecho e transição sem capacidade aprovada e mantém a Unity como autoridade.
        private static readonly string TimingCapabilitiesPath = Path.Combine(Application.dataPath, "_Project/Studio/Actions/timing-capabilities.json");
        // Testes Edit Mode apontam para um arquivo de fixture; em uso normal é nulo.
        internal static string TimingCapabilitiesOverride;
        private static void ValidateTimingV5(JObject segment, double speed, double duration, int number, string generationId, string rigSignature, out double clipIn, out double clipOut)
        {
            if (!Number(segment["clipIn"], out clipIn) || !Number(segment["clipOut"], out clipOut)) throw new InvalidOperationException($"Trecho inválido no segmento {number}.");
            if (speed < 0.25 - 1e-9 || speed > 4 + 1e-9) throw new InvalidOperationException($"Velocidade fora de 0,25–4 no segmento {number}.");
            if (clipIn < 0 || clipOut <= clipIn || clipOut - clipIn < 1.0 / 30 - 1e-9) throw new InvalidOperationException($"Trecho inválido no segmento {number}.");
            if (Math.Abs(duration - (clipOut - clipIn) / speed) > 1e-4) throw new InvalidOperationException($"Duração efetiva difere do trecho no segmento {number}.");
            var transition = segment["transitionIn"] as JObject;
            var kind = (string)transition?["kind"];
            if (kind == "crossfade") throw new InvalidOperationException($"Crossfade no segmento {number}: runtime de mistura ainda não implementado (capacidade não aprovada).");
            if (kind != "cut") throw new InvalidOperationException("Transição deve ser cut ou crossfade.");
            if (speed != 1) RequireCapability("speed", number, generationId, rigSignature);
        }
        private static void RequireCapability(string name, int number, string generationId, string rigSignature)
        {
            var path = TimingCapabilitiesOverride ?? TimingCapabilitiesPath;
            if (!File.Exists(path)) throw new InvalidOperationException("Capacidades de tempo ausentes.");
            var caps = ParseObject(File.ReadAllText(path));
            var entry = (caps["capabilities"] as JObject)?[name] as JObject;
            var sameGeneration = (string)caps["generationId"] == generationId && (string)caps["rigSignature"] == rigSignature;
            if ((bool?)entry?["enabled"] != true || !sameGeneration)
                throw new InvalidOperationException($"Capacidade de tempo \"{name}\" não aprovada para esta geração e rig no segmento {number}.");
        }
        private static double ClipToEffective(JObject segment, double clipTime)
        {
            Number(segment["clipIn"], out var clipIn); Number(segment["clipOut"], out var clipOut); Number(segment["speed"], out var speed);
            if (clipTime < clipIn - 1e-9 || clipTime > clipOut + 1e-9) throw new InvalidOperationException("Evento fora do trecho do segmento: reancore ou remova o evento.");
            return Math.Min(Math.Max((clipTime - clipIn) / speed, 0), (clipOut - clipIn) / speed);
        }

        // v6 (spec 128): mesmas regras de action-goto.js (validateGotoSegmentShape/validateGotoSequence/validateDestination).
        internal static string LocationsPathOverride;
        private static readonly string[] GotoRoles = { "target", "approach", "pose", "delivery_target" };
        private static void ValidateGotoSegment(JObject segment, int number, System.Collections.Generic.HashSet<string> segmentIds)
        {
            FieldsWithOptional(segment, "id,kind,phase,destination,previewSeconds", "");
            Uuid(segment["id"]);
            if (!segmentIds.Add((string)segment["id"])) throw new InvalidOperationException("IDs de segmento devem ser únicos.");
            var phase = (string)segment["phase"];
            if (phase != "enter" && phase != "execute" && phase != "exit") throw new InvalidOperationException($"Fase deve ser enter, execute ou exit no deslocamento {number}.");
            if (!Number(segment["previewSeconds"], out var seconds) || seconds < 0.5 - 1e-9 || seconds > 30 + 1e-9)
                throw new InvalidOperationException($"Duração de prévia deve estar entre 0,5 e 30 segundos no deslocamento {number}.");
            var destination = segment["destination"] as JObject;
            if (destination == null || destination.Count != 1) throw new InvalidOperationException($"Destino inválido no deslocamento {number}: escolha um papel ou um local (exatamente um).");
            var role = destination["role"];
            var location = destination["location"];
            if (role != null && role.Type == JTokenType.String)
            {
                if (!GotoRoles.Contains((string)role)) throw new InvalidOperationException($"Papel de destino desconhecido no deslocamento {number}.");
            }
            else if (location != null && location.Type == JTokenType.String)
            {
                var id = (string)location;
                if (string.IsNullOrWhiteSpace(id)) throw new InvalidOperationException($"Local de destino obrigatório no deslocamento {number}.");
                ValidateLocation(id, number);
            }
            else throw new InvalidOperationException($"Destino inválido no deslocamento {number}: escolha um papel ou um local (exatamente um).");
        }

        // Local nomeado: precisa ser um ponto de previews/locations.json (região é recusada). Sem a lista, recusa.
        private static void ValidateLocation(string id, int number)
        {
            var path = LocationsPathOverride ?? Path.Combine(StudioProofAttachmentApplier.GetToolPaths().previews, "locations.json");
            if (!File.Exists(path)) throw new InvalidOperationException($"Lista de locais indisponível: exporte os locais pela cena antes de publicar o deslocamento {number}.");
            var locations = (ParseObject(File.ReadAllText(path))["locations"] as JArray ?? new JArray()).OfType<JObject>().ToList();
            if (locations.Any(l => (string)l["id"] == id)) return;
            if (locations.Any(l => (string)l["regionId"] == id)) throw new InvalidOperationException($"Deslocamento {number}: \"{id}\" é uma região, não um ponto. Escolha um local dentro dela.");
            throw new InvalidOperationException($"Deslocamento {number}: local \"{id}\" não existe na lista exportada da cena.");
        }

        // Regras de sequência: sem deslocamentos adjacentes, nada de deslocamento na Execução com repetição, pose
        // precedida de aproximação, ao menos um clip. Extensão Unity: com repetição, a Execução vem após o último
        // deslocamento (o laço não deixa chegar a um deslocamento posterior).
        private static void ValidateGotoSequence(JArray segments, JObject repeat)
        {
            var mode = (string)repeat?["mode"] ?? "once";
            var loops = mode == "until_stop" || mode == "count";
            bool previousGoto = false, approachSeen = false, anyClip = false, executeSeen = false;
            for (var i = 0; i < segments.Count; i++)
            {
                var segment = (JObject)segments[i];
                var phase = (string)segment["phase"];
                if ((string)segment["kind"] != "goto")
                {
                    anyClip = true; previousGoto = false;
                    if (phase == "execute") executeSeen = true;
                    continue;
                }
                if (previousGoto) throw new InvalidOperationException("Dois deslocamentos seguidos não são aceitos: deixe um clip entre eles.");
                previousGoto = true;
                if (phase == "execute" && loops) throw new InvalidOperationException("Deslocamento não pode ficar na Execução com repetição \"até o término\" ou contagem.");
                if (loops && executeSeen) throw new InvalidOperationException("Com repetição \"até o término\" ou contagem, a Execução precisa vir depois do último deslocamento.");
                var role = (string)(segment["destination"] as JObject)?["role"];
                if (role == "pose" && !approachSeen) throw new InvalidOperationException("Pose do slot exige um deslocamento para a Aproximação antes dele na mesma ação.");
                if (role == "approach") approachSeen = true;
            }
            if (!anyClip) throw new InvalidOperationException("A ação precisa de ao menos um clip de animação.");
        }

        // v4 (spec 114): fases contíguas, até três segmentos por fase, ao menos uma execução.
        private static void ValidatePhases(JArray segments)
        {
            var rank = new System.Collections.Generic.Dictionary<string,int>(StringComparer.Ordinal) { ["enter"] = 0, ["execute"] = 1, ["exit"] = 2 };
            var counts = new int[3]; var last = 0;
            foreach (var token in segments)
            {
                var phase = (string)token["phase"];
                if (phase == null || !rank.TryGetValue(phase, out var r)) throw new InvalidOperationException("Fase deve ser enter, execute ou exit.");
                if (r < last) throw new InvalidOperationException("As fases devem ser contíguas e ordenadas: enter, execute, exit.");
                last = r; counts[r]++;
                if (counts[r] > 3) throw new InvalidOperationException("Cada fase aceita no máximo três segmentos.");
            }
            if (counts[1] == 0) throw new InvalidOperationException("A execução precisa de ao menos um segmento.");
        }

        // v4: once sem contagem nem término; count de 1 a 100; until_stop com prazo em (0, 30] e corte cut_to_exit.
        private static void ValidateRepeat(JToken token)
        {
            var repeat = token as JObject;
            Fields(repeat, "mode,count,stop");
            var mode = (string)repeat["mode"];
            if (mode == "once")
            {
                if (repeat["count"].Type != JTokenType.Null || repeat["stop"].Type != JTokenType.Null) throw new InvalidOperationException("Repetição once não aceita contagem nem término.");
            }
            else if (mode == "count")
            {
                if (repeat["count"].Type != JTokenType.Integer || (int)repeat["count"] < 1 || (int)repeat["count"] > 100) throw new InvalidOperationException("Contagem deve ser inteiro de 1 a 100.");
                if (repeat["stop"].Type != JTokenType.Null) throw new InvalidOperationException("Repetição count não aceita política de término.");
            }
            else if (mode == "until_stop")
            {
                if (repeat["count"].Type != JTokenType.Null) throw new InvalidOperationException("until_stop não aceita contagem.");
                var stop = repeat["stop"] as JObject;
                Fields(stop, "maxWaitSeconds,onDeadline");
                if (!Number(stop["maxWaitSeconds"], out var wait) || wait <= 0 || wait > 30) throw new InvalidOperationException("Prazo máximo de término deve estar em (0, 30] segundos.");
                if ((string)stop["onDeadline"] != "cut_to_exit") throw new InvalidOperationException("Regra de corte não suportada nesta versão.");
            }
            else throw new InvalidOperationException("Modo de repetição deve ser once, count ou until_stop.");
        }

        // Mesmas regras de validateLifecycleEvents no servidor: sem posições repetidas no mesmo segmento, anexo e
        // desanexo balanceados por iteração e prop desanexado ao fim da saída. Retorna o tempo local de cada evento.
        private static double[] ValidateLifecycleEvents(string propId, JArray eventsToken, JArray segments, double[] durations) =>
            ValidateLifecycleEventsFor(propId, eventsToken, segments, durations, false);

        private static double[] ValidateLifecycleEventsFor(string propId, JArray eventsToken, JArray segments, double[] durations, bool v5)
        {
            var index = new System.Collections.Generic.Dictionary<string,int>(StringComparer.Ordinal);
            for (var i = 0; i < segments.Count; i++) index[(string)segments[i]["id"]] = i;
            var ids = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            var locals = new double[eventsToken.Count];
            var parsed = new System.Collections.Generic.List<(string type, int seg, double local, string phase, int order)>();
            for (var i = 0; i < eventsToken.Count; i++)
            {
                var ev = eventsToken[i] as JObject;
                Fields(ev, v5 ? "id,propInstanceId,type,segmentId,clipTimeSeconds" : "id,propInstanceId,type,segmentId,localTimeSeconds"); Uuid(ev["id"]);
                if (!ids.Add((string)ev["id"])) throw new InvalidOperationException("ID de evento repetido.");
                if ((string)ev["propInstanceId"] != propId) throw new InvalidOperationException("Evento referencia outra instância de prop.");
                var type = (string)ev["type"];
                if (type != "attach" && type != "detach") throw new InvalidOperationException("Tipo de evento não suportado.");
                if (!index.TryGetValue((string)ev["segmentId"], out var si)) throw new InvalidOperationException("O segmento do evento não existe na sequência.");
                // v6 (spec 128): eventos de prop só ancoram em segmentos de clip; o prop atravessa o deslocamento.
                if ((string)segments[si]["kind"] == "goto") throw new InvalidOperationException("Evento de prop só pode ficar em segmento de clip.");
                double local;
                if (v5)
                {
                    // v5: tempo do clip; fora do trecho recusa (nunca descarta) e converte para tempo efetivo.
                    if (!Number(ev["clipTimeSeconds"], out var clipTime)) throw new InvalidOperationException("Tempo do clip inválido.");
                    local = ClipToEffective(segments[si] as JObject, clipTime);
                }
                else if (!Number(ev["localTimeSeconds"], out local) || local < 0 || local > durations[si]) throw new InvalidOperationException("Tempo local fora da duração do segmento.");
                locals[i] = local;
                parsed.Add((type, si, local, (string)segments[si]["phase"], i));
            }
            var byPhase = new System.Collections.Generic.Dictionary<string,System.Collections.Generic.List<(string type, int seg, double local, string phase, int order)>>(StringComparer.Ordinal)
                { ["enter"] = new(), ["execute"] = new(), ["exit"] = new() };
            foreach (var item in parsed) byPhase[item.phase].Add(item);
            foreach (var list in byPhase.Values)
            {
                list.Sort((a, b) => a.seg != b.seg ? a.seg.CompareTo(b.seg) : a.local.CompareTo(b.local));
                for (var i = 1; i < list.Count; i++)
                    if (list[i].seg == list[i - 1].seg && Math.Abs(list[i].local - list[i - 1].local) < 1e-9)
                        throw new InvalidOperationException("Dois eventos não podem ocupar o mesmo tempo no mesmo segmento.");
            }
            bool attached = false;
            bool Step(bool state, (string type, int seg, double local, string phase, int order) item)
            {
                if (item.type == "attach") { if (state) throw new InvalidOperationException("Attach com prop já anexado."); return true; }
                if (!state) throw new InvalidOperationException("Detach sem prop anexado.");
                return false;
            }
            foreach (var item in byPhase["enter"]) attached = Step(attached, item);
            var iterationStart = attached;
            foreach (var item in byPhase["execute"]) attached = Step(attached, item);
            if (attached != iterationStart) throw new InvalidOperationException("Eventos de execução devem deixar o prop no estado inicial de cada iteração; anexo sem detach na mesma iteração acumularia.");
            foreach (var item in byPhase["exit"]) attached = Step(attached, item);
            if (attached) throw new InvalidOperationException("Ao fim da saída o prop deve estar desanexado.");
            return locals;
        }

        private static void Vector(JToken token, int length, bool positive, string field)
        {
            if (!(token is JArray array) || array.Count != length) throw new InvalidOperationException("Vetor de " + field + " inválido.");
            foreach (var value in array)
            {
                if (!Number(value, out var n)) throw new InvalidOperationException("Vetor de " + field + " inválido.");
                if (positive && n <= 0) throw new InvalidOperationException("A escala deve ser positiva.");
            }
        }

        private static void ApplyProp(SerializedObject s, JObject d, Prepared p)
        {
            s.FindProperty("props").arraySize = 0;
            var prop = d["prop"] as JObject;
            var fit = prop?["fit"] as JObject;
            s.FindProperty("propInstanceId").stringValue = prop != null ? (string)prop["id"] : "";
            s.FindProperty("propAnchorSemanticId").stringValue = prop != null ? (string)prop["anchor"]["semanticId"] : "";
            s.FindProperty("propAnchorNodePath").stringValue = prop != null ? (string)prop["anchor"]["nodePath"] : "";
            s.FindProperty("propPrefab").objectReferenceValue = p.propPrefab;
            s.FindProperty("propLocalPosition").vector3Value = fit != null ? Vec3(fit["localPosition"]) : Vector3.zero;
            s.FindProperty("propLocalRotation").quaternionValue = fit != null ? Quat(fit["localRotation"]) : Quaternion.identity;
            s.FindProperty("propLocalScale").vector3Value = fit != null ? Vec3(fit["localScale"]) : Vector3.one;
            s.FindProperty("propLocalPivot").vector3Value = fit != null ? Vec3(fit["localPivot"]) : Vector3.zero;
            var events = (d["events"] as JArray) ?? new JArray();
            var serialized = s.FindProperty("events");
            serialized.arraySize = prop != null ? events.Count : 0;
            for (var i = 0; prop != null && i < events.Count; i++)
            {
                var source = (JObject)events[i]; var target = serialized.GetArrayElementAtIndex(i);
                target.FindPropertyRelative("eventId").stringValue = (string)source["id"];
                target.FindPropertyRelative("propInstanceId").stringValue = (string)source["propInstanceId"];
                target.FindPropertyRelative("eventType").stringValue = (string)source["type"];
                target.FindPropertyRelative("segmentId").stringValue = (string)source["segmentId"];
                if ((int)d["schemaVersion"] >= 4) target.FindPropertyRelative("localTimeSeconds").floatValue = (float)p.eventTimes[i];
                else target.FindPropertyRelative("globalTimeSeconds").floatValue = (float)p.eventTimes[i];
            }
        }

        // v7 (spec 119): instâncias em `props`; eventos com propInstanceId e destino do transfer. O campo único fica vazio.
        private static void ApplyPropsV7(SerializedObject s, JObject d, Prepared p)
        {
            s.FindProperty("propInstanceId").stringValue = ""; s.FindProperty("propAnchorSemanticId").stringValue = ""; s.FindProperty("propAnchorNodePath").stringValue = "";
            s.FindProperty("propPrefab").objectReferenceValue = null;
            s.FindProperty("propLocalPosition").vector3Value = Vector3.zero; s.FindProperty("propLocalRotation").quaternionValue = Quaternion.identity;
            s.FindProperty("propLocalScale").vector3Value = Vector3.one; s.FindProperty("propLocalPivot").vector3Value = Vector3.zero;
            var props = (JArray)d["props"];
            var serializedProps = s.FindProperty("props");
            serializedProps.arraySize = props.Count;
            for (var i = 0; i < props.Count; i++)
            {
                var source = (JObject)props[i]; var target = serializedProps.GetArrayElementAtIndex(i); var fit = (JObject)source["fit"];
                target.FindPropertyRelative("instanceId").stringValue = (string)source["id"];
                target.FindPropertyRelative("anchorSemanticId").stringValue = (string)source["anchor"]["semanticId"];
                target.FindPropertyRelative("anchorNodePath").stringValue = (string)source["anchor"]["nodePath"];
                target.FindPropertyRelative("prefab").objectReferenceValue = p.propPrefabs[i];
                target.FindPropertyRelative("localPosition").vector3Value = Vec3(fit["localPosition"]);
                target.FindPropertyRelative("localRotation").quaternionValue = Quat(fit["localRotation"]);
                target.FindPropertyRelative("localScale").vector3Value = Vec3(fit["localScale"]);
                target.FindPropertyRelative("localPivot").vector3Value = Vec3(fit["localPivot"]);
            }
            var events = (JArray)d["events"];
            var serialized = s.FindProperty("events");
            serialized.arraySize = events.Count;
            for (var i = 0; i < events.Count; i++)
            {
                var source = (JObject)events[i]; var target = serialized.GetArrayElementAtIndex(i);
                target.FindPropertyRelative("eventId").stringValue = (string)source["id"];
                target.FindPropertyRelative("propInstanceId").stringValue = (string)source["propInstanceId"];
                target.FindPropertyRelative("eventType").stringValue = (string)source["type"];
                target.FindPropertyRelative("segmentId").stringValue = (string)source["segmentId"];
                target.FindPropertyRelative("localTimeSeconds").floatValue = (float)p.eventTimes[i];
                var to = source["toAnchor"] as JObject; var toFit = source["toFit"] as JObject;
                target.FindPropertyRelative("toAnchorSemanticId").stringValue = to != null ? (string)to["semanticId"] : "";
                target.FindPropertyRelative("toAnchorNodePath").stringValue = to != null ? (string)to["nodePath"] : "";
                target.FindPropertyRelative("toLocalPosition").vector3Value = toFit != null ? Vec3(toFit["localPosition"]) : Vector3.zero;
                target.FindPropertyRelative("toLocalRotation").quaternionValue = toFit != null ? Quat(toFit["localRotation"]) : Quaternion.identity;
                target.FindPropertyRelative("toLocalScale").vector3Value = toFit != null ? Vec3(toFit["localScale"]) : Vector3.one;
                target.FindPropertyRelative("toLocalPivot").vector3Value = toFit != null ? Vec3(toFit["localPivot"]) : Vector3.zero;
            }
        }

        private static Vector3 Vec3(JToken t) { var a = (JArray)t; return new Vector3((float)(double)a[0], (float)(double)a[1], (float)(double)a[2]); }
        private static Quaternion Quat(JToken t)
        {
            var a = (JArray)t;
            return Quaternion.Normalize(new Quaternion((float)(double)a[0], (float)(double)a[1], (float)(double)a[2], (float)(double)a[3]));
        }
        private static UnityEngine.Object Resolve(JObject id) => StudioProofSourceCatalog.Resolve(new StudioProofSourceCatalog.Item { guid=(string)id["guid"], localFileId=(string)id["localFileId"] });
        private static string RigSignature(Transform root) => Hash(string.Join("\n",root.GetComponentsInChildren<Transform>(true).Select(t => { var parts=new System.Collections.Generic.Stack<string>(); for(var c=t;c && c!=root;c=c.parent) parts.Push(c.name); return string.Join("/",parts); })));
        private static string Hash(string value) { using var sha=SHA256.Create(); return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant(); }
        private static void Fields(JObject o,string fields) { if (o == null || !o.Properties().Select(p=>p.Name).OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(fields.Split(',').OrderBy(x=>x,StringComparer.Ordinal))) throw new InvalidOperationException("Campos ausentes ou não suportados."); }
        // Spec 129: campos obrigatórios e opcionais (o opcional pode faltar, mas nenhum outro é aceito).
        private static void FieldsWithOptional(JObject o, string required, string optional)
        {
            if (o == null) throw new InvalidOperationException("Campos ausentes ou não suportados.");
            var names = o.Properties().Select(p => p.Name).ToArray();
            var requiredNames = required.Split(',');
            var allowed = requiredNames.Concat(optional.Split(',').Where(x => x.Length > 0)).ToArray();
            if (requiredNames.Any(x => !names.Contains(x)) || names.Any(x => !allowed.Contains(x)))
                throw new InvalidOperationException("Campos ausentes ou não suportados.");
        }
        // Spec 129: origem do template (kind/templateId/revision). Ausente é válido; presente precisa ser exato.
        private static void TemplateSource(JToken source)
        {
            if (source == null) return;
            var o = source as JObject;
            FieldsWithOptional(o, "kind,templateId,revision", "");
            if ((string)o["kind"] != "tooluse") throw new InvalidOperationException("Origem desconhecida.");
            Uuid(o["templateId"]); Uuid(o["revision"]);
        }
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
