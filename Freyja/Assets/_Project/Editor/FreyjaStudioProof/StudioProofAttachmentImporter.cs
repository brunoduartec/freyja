using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Freyja.NpcScheduling.Unity;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.StudioProof.Editor
{
    public static class StudioProofAttachmentImporter
    {
        private const string MainScenePath = "Assets/_Project/Scenes/Ilha_Principal.unity";
        private const string MenuPath = "Freyja/Studio Proof/Apply saved attachment to selected Ivo";
        private const string FishMenuPath = "Freyja/Studio Proof/Apply saved fishing rod attachment to selected Ivo";
        private const string StoredMenuPath = "Freyja/Studio Proof/Apply project attachment to selected Ivo";
        private const string SnapshotMenuPath = "Freyja/Studio Proof/Apply exported attachment to selected Ivo";
        private const float TransformTolerance = 0.00001f;

        [MenuItem(MenuPath)]
        private static void ApplySelected() => ApplySelected(ports => Prepare(ports, "collect_water"));

        [MenuItem(FishMenuPath)]
        private static void ApplySelectedFish() => ApplySelected(ports => Prepare(ports, "fish"));

        [MenuItem(SnapshotMenuPath)]
        private static void ApplySelectedSnapshot()
        {
            var path = EditorUtility.OpenFilePanel("Selecione o JSON exportado pelo Freyja Studio", "", "json");
            if (!string.IsNullOrEmpty(path)) ApplySelected(ports => PrepareSnapshot(ports, path));
        }

        [MenuItem(StoredMenuPath)]
        private static void ApplySelectedStored()
        {
            var path = EditorUtility.OpenFilePanel("Selecione uma definição do projeto", StudioProofAttachmentStore.AbsoluteRoot, "json");
            if (string.IsNullOrEmpty(path)) return;
            var id = Path.GetFileNameWithoutExtension(path);
            try
            {
                if (!string.Equals(Path.GetFullPath(path), StudioProofAttachmentStore.GetPath(id), StringComparison.Ordinal))
                    throw new InvalidOperationException("Selecione uma definição na pasta versionável do projeto.");
                ApplySelected(ports => PrepareStored(ports, id));
            }
            catch (Exception exception) { EditorUtility.DisplayDialog("Importação recusada", exception.Message, "OK"); }
        }

        private static void ApplySelected(Func<NpcUnityActivityPorts, PreparedImport> prepare)
        {
            try
            {
                var ports = Selection.activeGameObject ? Selection.activeGameObject.GetComponent<NpcUnityActivityPorts>() : null;
                var prepared = prepare(ports);
                var destination = prepared.ports.gameObject.name + " · " + prepared.activityId;
                var identity = "Destino: " + destination + "\nDocumento: " + prepared.documentId +
                    "\nRevisão: " + prepared.document.revision;
                if (IsAlreadyApplied(prepared))
                {
                    EditorUtility.DisplayDialog("Freyja Studio", identity + "\n\nJá aplicada sem alterações locais.", "OK");
                    return;
                }

                if (prepared.hasLocalDivergence && !EditorUtility.DisplayDialog(
                        "Configuração local divergente",
                        "Os valores atuais do encaixe mudaram desde a última aplicação ou diferem do encaixe-base. " +
                        "Substituir a configuração local pela revisão " + prepared.document.revision + "?",
                        "Substituir", "Cancelar"))
                    return;

                var summary = identity + "\n\n" +
                    "Prop: " + DescribePrefab(prepared.currentPrefab) + " → " + DescribePrefab(prepared.nextPrefab) + "\n\n" +
                    DescribeState("Atual", prepared.currentHand, prepared.currentPosition,
                        prepared.currentEuler, prepared.currentScale) + "\n\n" +
                    DescribeState("Proposto", prepared.nextHand, prepared.nextPosition,
                        prepared.nextEuler, prepared.nextScale);
                if (!EditorUtility.DisplayDialog("Prévia do encaixe", summary, "Aplicar e salvar", "Cancelar"))
                    return;

                EnsureUnchanged(prepared, prepare(ports));
                ApplyPrepared(prepared);
                EditorUtility.DisplayDialog("Freyja Studio",
                    identity + "\n\nAplicada e salva em " + MainScenePath +
                    ". Use Undo para restaurar os valores anteriores.", "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Importação recusada", exception.Message, "OK");
            }
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateMenu()
        {
            var selected = Selection.activeGameObject;
            return !EditorApplication.isPlaying && selected != null &&
                   selected.GetComponent<NpcUnityActivityPorts>() != null;
        }

        [MenuItem(FishMenuPath, true)]
        private static bool ValidateFishMenu() => ValidateMenu();

        [MenuItem(StoredMenuPath, true)]
        private static bool ValidateStoredMenu() => ValidateMenu();

        [MenuItem(SnapshotMenuPath, true)]
        private static bool ValidateSnapshotMenu() => ValidateMenu();

        internal static PreparedImport Prepare(NpcUnityActivityPorts ports) => Prepare(ports, "collect_water");

        internal static PreparedImport Prepare(NpcUnityActivityPorts ports, string sampleId) =>
            PrepareImport(ports, sampleId);

        internal static PreparedImport PrepareStored(NpcUnityActivityPorts ports, string id)
        {
            var json = StudioProofAttachmentStore.ReadAndImport(id);
            var document = JObject.Parse(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            return PrepareImport(ports, (string)document["sampleId"],
                document.ToObject<StudioProofAttachmentApplier.AttachmentDocument>(), json);
        }

        internal static PreparedImport PrepareSnapshot(NpcUnityActivityPorts ports, string path)
        {
            var json = File.ReadAllText(path);
            var snapshot = JObject.Parse(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            if (snapshot["sampleId"]?.Type != JTokenType.String)
                throw new InvalidOperationException("O snapshot exportado precisa indicar a amostra em sampleId.");
            var document = snapshot.ToObject<StudioProofAttachmentApplier.AttachmentDocument>();
            if (snapshot["id"]?.Type != JTokenType.String || document.id != (string)snapshot["id"] ||
                !Guid.TryParseExact(document.id, "D", out _))
                throw new InvalidOperationException("O snapshot exportado precisa conter um ID de documento UUID.");
            return PrepareImport(ports, (string)snapshot["sampleId"], document, json);
        }

        private static PreparedImport PrepareImport(NpcUnityActivityPorts ports, string sampleId,
            StudioProofAttachmentApplier.AttachmentDocument snapshot = null, string snapshotJson = null)
        {
            var fields = StudioProofAttachmentState.GetAttachmentFields(sampleId);
            if (!ports) throw new InvalidOperationException("Selecione o componente de atividade de Ivo na Hierarchy.");
            if (EditorUtility.IsPersistent(ports) || PrefabUtility.IsPartOfPrefabAsset(ports))
                throw new InvalidOperationException("O destino precisa ser uma instância de cena, não um asset prefab.");
            if (ports.gameObject.scene.path != MainScenePath || !ports.gameObject.scene.isLoaded)
                throw new InvalidOperationException("Abra " + MainScenePath + " e selecione o binding de Ivo.");
            if (ports.gameObject.scene.isDirty)
                throw new InvalidOperationException("Salve ou descarte as alterações atuais da cena antes de importar a revisão.");

            var sourceCatalog = snapshotJson != null && (bool?)(JObject.Parse(snapshotJson)["sourceCatalog"]) == true;
            var paths = sourceCatalog ? new SamplePaths { previews = StudioProofAttachmentApplier.GetToolPaths().previews } : ResolveSamplePaths(sampleId);
            string manifestJson = null;
            StudioProofAttachmentApplier.PreviewManifest manifest = null;
            if (!sourceCatalog)
            {
                if (!File.Exists(paths.manifest)) throw new FileNotFoundException("Manifesto da prévia não encontrado.", paths.manifest);
                manifestJson = File.ReadAllText(paths.manifest);
                manifest = JsonConvert.DeserializeObject<StudioProofAttachmentApplier.PreviewManifest>(manifestJson);
            }
            var document = snapshot;
            if (document == null)
            {
                if (!File.Exists(paths.document)) throw new FileNotFoundException("Documento de encaixe não encontrado.", paths.document);
                document = JsonConvert.DeserializeObject<StudioProofAttachmentApplier.AttachmentDocument>(File.ReadAllText(paths.document));
                if (document == null || document.id != fields.documentId)
                    throw new InvalidOperationException("O documento salvo não corresponde à amostra " + sampleId + ".");
            }
            if (sourceCatalog) manifest = StudioProofSourceAttachmentManifest.Load(paths.previews, document, out manifestJson);
            else StudioProofAttachmentApplier.ValidateManifestHashes(paths.previews, manifestJson, manifest);
            var references = StudioProofAttachmentApplier.ValidateDocumentAndResolve(manifest, document);
            StudioProofAttachmentState.ResolveWorldIvoBinding(ports.gameObject.scene, document, manifest, ports);
            var nextHand = StudioProofAttachmentApplier.GetHumanBodyBone(document.bone.semanticId);

            var serialized = new SerializedObject(ports);
            serialized.Update();
            var bucketProperty = RequireProperty(serialized, fields.prefab);
            var currentPrefab = bucketProperty.objectReferenceValue as GameObject;

            var prepared = new PreparedImport
            {
                ports = ports,
                scene = ports.gameObject.scene,
                sampleId = fields.sampleId,
                activityId = fields.activityId,
                documentId = document.id,
                document = document,
                snapshotJson = snapshotJson,
                manifestJson = manifestJson,
                currentPrefab = currentPrefab,
                nextPrefab = references.bucketPrefab,
                currentPrefabIdentity = StudioProofAttachmentState.GetAssetIdentity(currentPrefab),
                nextPrefabIdentity = document.prop.guid + ":" + document.prop.localFileId,
                nextHand = nextHand,
                nextPosition = StudioProofAttachmentApplier.ToVector3(document.localPosition),
                nextRotation = StudioProofAttachmentApplier.ToQuaternion(document.localRotation),
                nextScale = StudioProofAttachmentApplier.ToVector3(document.localScale),
                currentHand = (HumanBodyBones)RequireProperty(serialized, fields.hand).intValue,
                currentPosition = RequireProperty(serialized, fields.position).vector3Value,
                currentEuler = RequireProperty(serialized, fields.euler).vector3Value,
                currentScale = RequireProperty(serialized, fields.scale).vector3Value,
                previousRevision = RequireProperty(serialized, fields.revision).stringValue,
                previousStateHash = RequireProperty(serialized, fields.stateHash).stringValue,
                currentOverrideEnabled = string.IsNullOrEmpty(fields.overrideEnabled) ||
                    RequireProperty(serialized, fields.overrideEnabled).boolValue
            };
            prepared.nextEuler = prepared.nextRotation.eulerAngles;
            prepared.currentStateHash = StudioProofAttachmentState.ComputeStateHash(prepared.currentHand, prepared.currentPosition,
                prepared.currentEuler, prepared.currentScale, prepared.currentPrefabIdentity);
            prepared.nextStateHash = StudioProofAttachmentState.ComputeStateHash(prepared.nextHand, prepared.nextPosition,
                prepared.nextEuler, prepared.nextScale, prepared.nextPrefabIdentity);
            prepared.hasLocalDivergence = DetectLocalDivergence(prepared, document);
            return prepared;
        }

        internal static bool IsAlreadyApplied(PreparedImport prepared)
        {
            return prepared.previousRevision == prepared.document.revision &&
                   prepared.currentStateHash == prepared.nextStateHash &&
                   prepared.previousStateHash == prepared.currentStateHash &&
                   (prepared.sampleId != "fish" || prepared.currentOverrideEnabled);
        }

        internal static void ApplyPrepared(PreparedImport prepared)
        {
            if (prepared == null || !prepared.ports) throw new ArgumentNullException(nameof(prepared));
            var fields = StudioProofAttachmentState.GetAttachmentFields(
                string.IsNullOrEmpty(prepared.sampleId) ? "collect_water" : prepared.sampleId);
            var group = Undo.GetCurrentGroup();
            Undo.IncrementCurrentGroup();
            group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply Freyja Studio attachment");
            try
            {
                Undo.RecordObject(prepared.ports, "Apply Freyja Studio attachment");
                var serialized = new SerializedObject(prepared.ports);
                serialized.Update();
                RequireProperty(serialized, fields.prefab).objectReferenceValue = prepared.nextPrefab;
                RequireProperty(serialized, fields.hand).intValue = (int)prepared.nextHand;
                RequireProperty(serialized, fields.position).vector3Value = prepared.nextPosition;
                RequireProperty(serialized, fields.euler).vector3Value = prepared.nextEuler;
                RequireProperty(serialized, fields.scale).vector3Value = prepared.nextScale;
                RequireProperty(serialized, fields.revision).stringValue = prepared.document.revision;
                RequireProperty(serialized, fields.stateHash).stringValue = prepared.nextStateHash;
                if (!string.IsNullOrEmpty(fields.overrideEnabled)) RequireProperty(serialized, fields.overrideEnabled).boolValue = true;
                serialized.ApplyModifiedProperties();

                var verification = new SerializedObject(prepared.ports);
                verification.Update();
                var verifiedHash = StudioProofAttachmentState.ComputeStateHash(
                    (HumanBodyBones)RequireProperty(verification, fields.hand).intValue,
                    RequireProperty(verification, fields.position).vector3Value,
                    RequireProperty(verification, fields.euler).vector3Value,
                    RequireProperty(verification, fields.scale).vector3Value,
                    StudioProofAttachmentState.GetAssetIdentity(RequireProperty(verification, fields.prefab).objectReferenceValue));
                if (verifiedHash != prepared.nextStateHash ||
                    RequireProperty(verification, fields.revision).stringValue != prepared.document.revision ||
                    RequireProperty(verification, fields.stateHash).stringValue != prepared.nextStateHash ||
                    (!string.IsNullOrEmpty(fields.overrideEnabled) && !RequireProperty(verification, fields.overrideEnabled).boolValue))
                    throw new InvalidOperationException("A configuração gravada não corresponde à revisão validada.");

                // Colapsar antes de salvar: o colapso publica as modificações de Undo e marcaria
                // a cena como suja depois do save, recusando a próxima aplicação idempotente.
                Undo.CollapseUndoOperations(group);
                EditorUtility.SetDirty(prepared.ports);
                EditorSceneManager.MarkSceneDirty(prepared.scene);
                if (!EditorSceneManager.SaveScene(prepared.scene))
                    throw new InvalidOperationException("O Unity não conseguiu salvar a cena após a aplicação.");
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
        }

        private static bool DetectLocalDivergence(PreparedImport prepared,
            StudioProofAttachmentApplier.AttachmentDocument document)
        {
            if (prepared.sampleId == "fish" && !prepared.currentOverrideEnabled) return true;
            if (!string.IsNullOrEmpty(prepared.previousRevision))
                return string.IsNullOrEmpty(prepared.previousStateHash) ||
                       prepared.previousStateHash != prepared.currentStateHash;

            var baseline = document.baselineTransform;
            if (baseline == null || baseline.localPosition == null || baseline.localRotation == null || baseline.localScale == null)
                return true;
            var baselinePosition = StudioProofAttachmentApplier.ToVector3(baseline.localPosition);
            var baselineRotation = StudioProofAttachmentApplier.ToQuaternion(baseline.localRotation);
            var baselineScale = StudioProofAttachmentApplier.ToVector3(baseline.localScale);
            return prepared.currentHand != HumanBodyBones.RightHand ||
                   prepared.currentPrefabIdentity != prepared.nextPrefabIdentity ||
                   !Near(prepared.currentPosition, baselinePosition) ||
                   Quaternion.Angle(Quaternion.Euler(prepared.currentEuler), baselineRotation) > 0.01f ||
                   !Near(prepared.currentScale, baselineScale);
        }

        private static void EnsureUnchanged(PreparedImport original, PreparedImport current)
        {
            if (original.ports != current.ports || original.sampleId != current.sampleId ||
                original.snapshotJson != current.snapshotJson || original.manifestJson != current.manifestJson ||
                original.documentId != current.documentId || original.document.revision != current.document.revision ||
                original.document.generationId != current.document.generationId ||
                original.currentStateHash != current.currentStateHash ||
                original.nextStateHash != current.nextStateHash || original.nextPrefabIdentity != current.nextPrefabIdentity ||
                original.previousRevision != current.previousRevision || original.previousStateHash != current.previousStateHash ||
                original.currentOverrideEnabled != current.currentOverrideEnabled)
                throw new InvalidOperationException("O documento ou destino mudou após a prévia. Reabra o diff antes de aplicar.");
        }

        internal static SamplePaths ResolveSamplePaths(string sampleId)
        {
            var legacy = StudioProofAttachmentApplier.GetToolPaths();
            if (sampleId == "collect_water")
                return new SamplePaths { document = legacy.document, manifest = legacy.manifest, previews = legacy.previews };
            if (sampleId != "fish") throw new InvalidOperationException("Amostra de encaixe desconhecida: " + sampleId + ".");

            var repositoryRoot = Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName;
            var toolRoot = Path.Combine(repositoryRoot, "Tools", "FreyjaStudioProof");
            var previews = Path.Combine(toolRoot, "previews");
            var catalogPath = Path.Combine(previews, "catalog.json");
            if (!File.Exists(catalogPath)) throw new FileNotFoundException("Índice do catálogo não encontrado.", catalogPath);
            var catalog = JObject.Parse(File.ReadAllText(catalogPath));
            var entries = catalog["samples"] as JArray ?? catalog["entries"] as JArray;
            var entry = entries?.OfType<JObject>().FirstOrDefault(item =>
                (string)(item["sampleId"] ?? item["id"]) == sampleId);
            if (entry == null) throw new InvalidOperationException("A amostra " + sampleId + " não está publicada no catálogo.");

            var relativeManifest = (string)(entry["manifestPath"] ?? entry["manifest"]);
            var relativeDocument = (string)entry["documentPath"] ?? Path.Combine("data", "attachment-fish.json");
            if (string.IsNullOrWhiteSpace(relativeManifest))
            {
                var generationId = (string)(entry["generationId"] ?? entry["generation"]?["id"]);
                if (!string.IsNullOrWhiteSpace(generationId))
                    relativeManifest = Path.Combine("generations", generationId, "manifest.json");
            }
            if (string.IsNullOrWhiteSpace(relativeManifest))
                throw new InvalidOperationException("O índice não informa a geração do manifesto para " + sampleId + ".");
            if (relativeManifest.StartsWith("previews/", StringComparison.Ordinal)) relativeManifest = relativeManifest.Substring("previews/".Length);
            var manifestPath = Path.GetFullPath(Path.Combine(previews, relativeManifest));
            if (!manifestPath.StartsWith(Path.GetFullPath(previews) + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                throw new InvalidOperationException("O catálogo contém um caminho de manifesto fora da biblioteca.");
            var documentPath = Path.GetFullPath(Path.Combine(toolRoot, relativeDocument));
            if (!documentPath.StartsWith(Path.GetFullPath(Path.Combine(toolRoot, "data")) + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                throw new InvalidOperationException("O catálogo contém um caminho de documento fora da biblioteca de dados.");
            return new SamplePaths { document = documentPath, manifest = manifestPath, previews = previews };
        }

        private static bool Near(Vector3 left, Vector3 right)
        {
            return (left - right).sqrMagnitude <= TransformTolerance * TransformTolerance;
        }

        private static string Format(float value) => value.ToString("R", CultureInfo.InvariantCulture);

        private static string DescribeState(string label, HumanBodyBones hand, Vector3 position,
            Vector3 euler, Vector3 scale)
        {
            return label + "\nMão: " + (hand == HumanBodyBones.RightHand ? "direita" :
                hand == HumanBodyBones.LeftHand ? "esquerda" : hand.ToString()) +
                "\nPosição: " + FormatVector(position) + "\nRotação: " + FormatVector(euler) +
                "\nEscala: " + FormatVector(scale);
        }

        private static string FormatVector(Vector3 value)
        {
            return "(" + Format(value.x) + ", " + Format(value.y) + ", " + Format(value.z) + ")";
        }

        private static SerializedProperty RequireProperty(SerializedObject serialized, string name)
        {
            var property = serialized.FindProperty(name);
            if (property == null) throw new InvalidOperationException("Serialized field is missing: " + name + ".");
            return property;
        }

        private static string DescribePrefab(GameObject prefab)
        {
            return prefab ? prefab.name + " (" + AssetDatabase.GetAssetPath(prefab) + ")" : "ausente";
        }

        internal sealed class PreparedImport
        {
            public NpcUnityActivityPorts ports;
            public Scene scene;
            public string sampleId, activityId, documentId;
            public StudioProofAttachmentApplier.AttachmentDocument document;
            public string snapshotJson, manifestJson;
            public GameObject currentPrefab, nextPrefab;
            public HumanBodyBones nextHand, currentHand;
            public Vector3 nextPosition, nextEuler, nextScale;
            public Quaternion nextRotation;
            public Vector3 currentPosition, currentEuler, currentScale;
            public string previousRevision, previousStateHash, currentStateHash, nextStateHash;
            public string currentPrefabIdentity, nextPrefabIdentity;
            public bool currentOverrideEnabled;
            public bool hasLocalDivergence;
        }

        internal sealed class SamplePaths { public string manifest, document, previews; }
    }
}
