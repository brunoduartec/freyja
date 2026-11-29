using System;
using System.Globalization;
using System.IO;
using System.Text;
using Freyja.NpcScheduling.Unity;
using Newtonsoft.Json;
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
        private const float TransformTolerance = 0.00001f;

        [MenuItem(MenuPath)]
        private static void ApplySelected()
        {
            try
            {
                var prepared = Prepare(Selection.activeGameObject ?
                    Selection.activeGameObject.GetComponent<NpcUnityActivityPorts>() : null);
                if (IsAlreadyApplied(prepared))
                {
                    EditorUtility.DisplayDialog("Freyja Studio", "A revisão " + prepared.document.revision +
                        " já está aplicada sem alterações locais.", "OK");
                    return;
                }

                if (prepared.hasLocalDivergence && !EditorUtility.DisplayDialog(
                        "Configuração local divergente",
                        "Os valores atuais do balde mudaram desde a última aplicação ou diferem do encaixe-base. " +
                        "Substituir a configuração local pela revisão " + prepared.document.revision + "?",
                        "Substituir", "Cancelar"))
                    return;

                var summary = "Destino: " + prepared.ports.gameObject.name + " · collect_water\n" +
                    "Revisão: " + prepared.document.revision + "\n\n" +
                    "Prop: " + DescribePrefab(prepared.currentPrefab) + " → " + DescribePrefab(prepared.nextPrefab) + "\n\n" +
                    DescribeState("Atual", prepared.currentHand, prepared.currentPosition,
                        prepared.currentEuler, prepared.currentScale) + "\n\n" +
                    DescribeState("Proposto", prepared.nextHand, prepared.nextPosition,
                        prepared.nextEuler, prepared.nextScale);
                if (!EditorUtility.DisplayDialog("Prévia do encaixe", summary, "Aplicar e salvar", "Cancelar"))
                    return;

                ApplyPrepared(prepared);
                EditorUtility.DisplayDialog("Freyja Studio",
                    "Revisão " + prepared.document.revision + " aplicada e salva em " + MainScenePath +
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

        internal static PreparedImport Prepare(NpcUnityActivityPorts ports)
        {
            if (!ports) throw new InvalidOperationException("Selecione o componente de atividade de Ivo na Hierarchy.");
            if (EditorUtility.IsPersistent(ports) || PrefabUtility.IsPartOfPrefabAsset(ports))
                throw new InvalidOperationException("O destino precisa ser uma instância de cena, não um asset prefab.");
            if (ports.gameObject.scene.path != MainScenePath || !ports.gameObject.scene.isLoaded)
                throw new InvalidOperationException("Abra " + MainScenePath + " e selecione o binding de Ivo.");
            if (ports.gameObject.scene.isDirty)
                throw new InvalidOperationException("Salve ou descarte as alterações atuais da cena antes de importar a revisão.");

            var paths = StudioProofAttachmentApplier.GetToolPaths();
            if (!File.Exists(paths.manifest)) throw new FileNotFoundException("Manifesto da prévia não encontrado.", paths.manifest);
            if (!File.Exists(paths.document)) throw new FileNotFoundException("Documento de encaixe não encontrado.", paths.document);
            var manifestJson = File.ReadAllText(paths.manifest);
            var manifest = JsonConvert.DeserializeObject<StudioProofAttachmentApplier.PreviewManifest>(manifestJson);
            var document = JsonConvert.DeserializeObject<StudioProofAttachmentApplier.AttachmentDocument>(
                File.ReadAllText(paths.document));
            StudioProofAttachmentApplier.ValidateManifestHashes(paths.previews, manifestJson, manifest);
            var references = StudioProofAttachmentApplier.ValidateDocumentAndResolve(manifest, document);

            var sceneRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(ports.gameObject);
            if (!sceneRoot) throw new InvalidOperationException("O binding selecionado não pertence a uma instância do prefab de Ivo.");
            var sourceRoot = PrefabUtility.GetCorrespondingObjectFromSource(sceneRoot) as GameObject;
            if (!sourceRoot || !HasIdentity(sourceRoot, document.character))
                throw new InvalidOperationException("O destino selecionado não corresponde ao prefab de personagem salvo no manifesto.");

            var animator = sceneRoot.GetComponentInChildren<Animator>(true);
            if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                throw new InvalidOperationException("O destino não contém um Avatar Humanoid válido.");
            if (!string.Equals(StudioProofAttachmentApplier.ComputeRigSignature(animator.transform),
                    manifest.character.rigSignature, StringComparison.Ordinal))
                throw new InvalidOperationException("O rig do destino difere da geração exportada.");

            var nextHand = StudioProofAttachmentApplier.GetHumanBodyBone(document.bone.semanticId);
            var handTransform = animator.GetBoneTransform(nextHand);
            if (!handTransform || !handTransform.IsChildOf(sceneRoot.transform))
                throw new InvalidOperationException(document.bone.semanticId + " não está mapeada no Avatar do destino.");
            var handPath = StudioProofAttachmentApplier.GetRelativePath(sceneRoot.transform, handTransform);
            if (!string.Equals(handPath, document.bone.nodePath, StringComparison.Ordinal))
                throw new InvalidOperationException("O caminho " + document.bone.nodePath +
                    " não corresponde à mão resolvida no destino (" + handPath + ").");

            var serialized = new SerializedObject(ports);
            serialized.Update();
            var bucketProperty = RequireProperty(serialized, "collectWaterBucketPrefab");
            var currentPrefab = bucketProperty.objectReferenceValue as GameObject;

            var prepared = new PreparedImport
            {
                ports = ports,
                scene = ports.gameObject.scene,
                document = document,
                currentPrefab = currentPrefab,
                nextPrefab = references.bucketPrefab,
                currentPrefabIdentity = GetAssetIdentity(currentPrefab),
                nextPrefabIdentity = document.prop.guid + ":" + document.prop.localFileId,
                nextHand = nextHand,
                nextPosition = StudioProofAttachmentApplier.ToVector3(document.localPosition),
                nextRotation = StudioProofAttachmentApplier.ToQuaternion(document.localRotation),
                nextScale = StudioProofAttachmentApplier.ToVector3(document.localScale),
                currentHand = (HumanBodyBones)RequireProperty(serialized, "collectWaterBucketHand").intValue,
                currentPosition = RequireProperty(serialized, "collectWaterBucketLocalPosition").vector3Value,
                currentEuler = RequireProperty(serialized, "collectWaterBucketLocalEulerAngles").vector3Value,
                currentScale = RequireProperty(serialized, "collectWaterBucketLocalScale").vector3Value,
                previousRevision = RequireProperty(serialized, "collectWaterBucketAppliedRevision").stringValue,
                previousStateHash = RequireProperty(serialized, "collectWaterBucketAppliedStateHash").stringValue
            };
            prepared.nextEuler = prepared.nextRotation.eulerAngles;
            prepared.currentStateHash = ComputeStateHash(prepared.currentHand, prepared.currentPosition,
                prepared.currentEuler, prepared.currentScale, prepared.currentPrefabIdentity);
            prepared.nextStateHash = ComputeStateHash(prepared.nextHand, prepared.nextPosition,
                prepared.nextEuler, prepared.nextScale, prepared.nextPrefabIdentity);
            prepared.hasLocalDivergence = DetectLocalDivergence(prepared, document);
            return prepared;
        }

        internal static bool IsAlreadyApplied(PreparedImport prepared)
        {
            return prepared.previousRevision == prepared.document.revision &&
                   prepared.currentStateHash == prepared.nextStateHash &&
                   prepared.previousStateHash == prepared.currentStateHash;
        }

        internal static void ApplyPrepared(PreparedImport prepared)
        {
            if (prepared == null || !prepared.ports) throw new ArgumentNullException(nameof(prepared));
            var group = Undo.GetCurrentGroup();
            Undo.IncrementCurrentGroup();
            group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply Freyja Studio attachment");
            try
            {
                Undo.RecordObject(prepared.ports, "Apply Freyja Studio attachment");
                var serialized = new SerializedObject(prepared.ports);
                serialized.Update();
                RequireProperty(serialized, "collectWaterBucketPrefab").objectReferenceValue = prepared.nextPrefab;
                RequireProperty(serialized, "collectWaterBucketHand").intValue = (int)prepared.nextHand;
                RequireProperty(serialized, "collectWaterBucketLocalPosition").vector3Value = prepared.nextPosition;
                RequireProperty(serialized, "collectWaterBucketLocalEulerAngles").vector3Value = prepared.nextEuler;
                RequireProperty(serialized, "collectWaterBucketLocalScale").vector3Value = prepared.nextScale;
                RequireProperty(serialized, "collectWaterBucketAppliedRevision").stringValue = prepared.document.revision;
                RequireProperty(serialized, "collectWaterBucketAppliedStateHash").stringValue = prepared.nextStateHash;
                serialized.ApplyModifiedProperties();

                var verification = new SerializedObject(prepared.ports);
                verification.Update();
                var verifiedHash = ComputeStateHash(
                    (HumanBodyBones)RequireProperty(verification, "collectWaterBucketHand").intValue,
                    RequireProperty(verification, "collectWaterBucketLocalPosition").vector3Value,
                    RequireProperty(verification, "collectWaterBucketLocalEulerAngles").vector3Value,
                    RequireProperty(verification, "collectWaterBucketLocalScale").vector3Value,
                    GetAssetIdentity(RequireProperty(verification, "collectWaterBucketPrefab").objectReferenceValue));
                if (verifiedHash != prepared.nextStateHash ||
                    RequireProperty(verification, "collectWaterBucketAppliedRevision").stringValue != prepared.document.revision ||
                    RequireProperty(verification, "collectWaterBucketAppliedStateHash").stringValue != prepared.nextStateHash)
                    throw new InvalidOperationException("A configuração gravada não corresponde à revisão validada.");

                EditorUtility.SetDirty(prepared.ports);
                EditorSceneManager.MarkSceneDirty(prepared.scene);
                if (!EditorSceneManager.SaveScene(prepared.scene))
                    throw new InvalidOperationException("O Unity não conseguiu salvar a cena após a aplicação.");
                Undo.CollapseUndoOperations(group);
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

        private static bool Near(Vector3 left, Vector3 right)
        {
            return (left - right).sqrMagnitude <= TransformTolerance * TransformTolerance;
        }

        private static string ComputeStateHash(HumanBodyBones hand, Vector3 position, Vector3 euler,
            Vector3 scale, string prefabIdentity)
        {
            var state = string.Join("|", new[]
            {
                hand.ToString(), prefabIdentity,
                Format(position.x), Format(position.y), Format(position.z),
                Format(euler.x), Format(euler.y), Format(euler.z),
                Format(scale.x), Format(scale.y), Format(scale.z)
            });
            return StudioProofAttachmentApplier.Hash(Encoding.UTF8.GetBytes(state));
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

        private static bool HasIdentity(UnityEngine.Object asset,
            StudioProofAttachmentApplier.AssetIdentity expected)
        {
            return asset && expected != null &&
                   AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out var guid, out long localId) &&
                   guid == expected.guid && localId.ToString(CultureInfo.InvariantCulture) == expected.localFileId;
        }

        private static string GetAssetIdentity(UnityEngine.Object asset)
        {
            if (!asset) return "missing";
            return AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out var guid, out long localId)
                ? guid + ":" + localId.ToString(CultureInfo.InvariantCulture)
                : "unresolved:" + asset.name;
        }

        private static string DescribePrefab(GameObject prefab)
        {
            return prefab ? prefab.name + " (" + AssetDatabase.GetAssetPath(prefab) + ")" : "ausente";
        }

        internal sealed class PreparedImport
        {
            public NpcUnityActivityPorts ports;
            public Scene scene;
            public StudioProofAttachmentApplier.AttachmentDocument document;
            public GameObject currentPrefab, nextPrefab;
            public HumanBodyBones nextHand, currentHand;
            public Vector3 nextPosition, nextEuler, nextScale;
            public Quaternion nextRotation;
            public Vector3 currentPosition, currentEuler, currentScale;
            public string previousRevision, previousStateHash, currentStateHash, nextStateHash;
            public string currentPrefabIdentity, nextPrefabIdentity;
            public bool hasLocalDivergence;
        }
    }
}
