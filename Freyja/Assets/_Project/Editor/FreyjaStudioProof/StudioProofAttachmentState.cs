using System;
using System.Globalization;
using System.Text;
using Freyja.NpcScheduling.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.StudioProof.Editor
{
    internal static class StudioProofAttachmentState
    {
        internal const string MainScenePath = "Assets/_Project/Scenes/Ilha_Principal.unity";

        internal static string ReadStateHash(NpcUnityActivityPorts ports) => Read(ports).currentStateHash;

        internal static Snapshot Read(NpcUnityActivityPorts ports)
        {
            if (!ports) throw new ArgumentNullException(nameof(ports));
            var serialized = new SerializedObject(ports);
            serialized.Update();
            var prefab = Require(serialized, "collectWaterBucketPrefab").objectReferenceValue;
            var hand = (HumanBodyBones)Require(serialized, "collectWaterBucketHand").intValue;
            var position = Require(serialized, "collectWaterBucketLocalPosition").vector3Value;
            var euler = Require(serialized, "collectWaterBucketLocalEulerAngles").vector3Value;
            var scale = Require(serialized, "collectWaterBucketLocalScale").vector3Value;
            return new Snapshot
            {
                prefab = prefab,
                prefabIdentity = GetAssetIdentity(prefab),
                hand = hand,
                position = position,
                euler = euler,
                scale = scale,
                appliedRevision = Require(serialized, "collectWaterBucketAppliedRevision").stringValue,
                appliedStateHash = Require(serialized, "collectWaterBucketAppliedStateHash").stringValue,
                currentStateHash = ComputeStateHash(hand, position, euler, scale, GetAssetIdentity(prefab))
            };
        }

        internal static string ComputeDocumentStateHash(StudioProofAttachmentApplier.AttachmentDocument document)
        {
            if (document == null || document.bone == null || document.prop == null ||
                document.localPosition == null || document.localRotation == null || document.localScale == null)
                throw new InvalidOperationException("O documento não contém a transformação completa do prop.");
            var hand = StudioProofAttachmentApplier.GetHumanBodyBone(document.bone.semanticId);
            var rotation = StudioProofAttachmentApplier.ToQuaternion(document.localRotation);
            var prefabIdentity = document.prop.guid + ":" + document.prop.localFileId;
            return ComputeStateHash(hand, StudioProofAttachmentApplier.ToVector3(document.localPosition),
                rotation.eulerAngles, StudioProofAttachmentApplier.ToVector3(document.localScale), prefabIdentity);
        }

        internal static NpcUnityActivityPorts ResolveWorldIvoBinding(Scene scene,
            StudioProofAttachmentApplier.AttachmentDocument document,
            StudioProofAttachmentApplier.PreviewManifest manifest,
            NpcUnityActivityPorts expectedPorts = null)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.path != MainScenePath)
                throw new InvalidOperationException("A cena principal precisa estar aberta para verificar o vínculo de Ivo.");
            if (document == null || document.character == null || document.bone == null || manifest?.character == null)
                throw new InvalidOperationException("O manifesto ou documento de encaixe está incompleto.");

            var controller = ResolveUniqueWorldIvoController(scene);
            var controllerObject = new SerializedObject(controller);
            controllerObject.Update();
            var ports = controllerObject.FindProperty("activityPorts")?.objectReferenceValue as NpcUnityActivityPorts;
            if (!ports || ports.gameObject.scene != scene)
                throw new InvalidOperationException("O binding activityPorts de world_ivo está ausente ou fora da cena principal.");
            if (expectedPorts && ports != expectedPorts)
                throw new InvalidOperationException("O componente selecionado não é o binding collect_water de world_ivo.");

            var sceneRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(ports.gameObject);
            if (!sceneRoot) throw new InvalidOperationException("O binding não pertence a uma instância de prefab de personagem.");
            var sourceRoot = PrefabUtility.GetCorrespondingObjectFromSource(sceneRoot) as GameObject;
            if (!sourceRoot || !HasIdentity(sourceRoot, document.character))
                throw new InvalidOperationException("O prefab do destino não corresponde ao personagem do documento salvo.");

            var animator = sceneRoot.GetComponentInChildren<Animator>(true);
            if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                throw new InvalidOperationException("O destino não contém um Avatar Humanoid válido.");
            if (!string.Equals(StudioProofAttachmentApplier.ComputeRigSignature(animator.transform),
                    manifest.character.rigSignature, StringComparison.Ordinal))
                throw new InvalidOperationException("O rig do destino difere da geração exportada.");

            var hand = StudioProofAttachmentApplier.GetHumanBodyBone(document.bone.semanticId);
            var handTransform = animator.GetBoneTransform(hand);
            if (!handTransform || !handTransform.IsChildOf(sceneRoot.transform))
                throw new InvalidOperationException(document.bone.semanticId + " não está mapeada no Avatar do destino.");
            var handPath = StudioProofAttachmentApplier.GetRelativePath(sceneRoot.transform, handTransform);
            if (!string.Equals(handPath, document.bone.nodePath, StringComparison.Ordinal))
                throw new InvalidOperationException("O caminho da mão salvo não corresponde ao rig do destino.");
            return ports;
        }

        internal static NpcActivityController ResolveUniqueWorldIvoController(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException("A cena do destino está fechada ou indisponível.");
            var controllers = new System.Collections.Generic.List<NpcActivityController>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var controller in root.GetComponentsInChildren<NpcActivityController>(true))
                    if (controller && controller.NpcId == "world_ivo") controllers.Add(controller);
            if (controllers.Count != 1)
                throw new InvalidOperationException(controllers.Count == 0
                    ? "O binding único de world_ivo não existe na cena principal."
                    : "Há mais de um binding de world_ivo na cena principal.");
            return controllers[0];
        }

        internal static string GetUnavailableReason(bool playMode, Scene scene)
        {
            if (playMode) return "play_mode";
            if (!scene.IsValid() || !scene.isLoaded || scene.path != MainScenePath) return "main_scene_closed";
            return string.Empty;
        }

        internal static string ComputeStateHash(HumanBodyBones hand, Vector3 position, Vector3 euler,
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

        internal static string GetAssetIdentity(UnityEngine.Object asset)
        {
            if (!asset) return "missing";
            return AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out var guid, out long localId)
                ? guid + ":" + localId.ToString(CultureInfo.InvariantCulture)
                : "unresolved:" + asset.name;
        }

        private static bool HasIdentity(UnityEngine.Object asset, StudioProofAttachmentApplier.AssetIdentity expected)
        {
            return asset && expected != null &&
                   AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out var guid, out long localId) &&
                   guid == expected.guid && localId.ToString(CultureInfo.InvariantCulture) == expected.localFileId;
        }

        private static SerializedProperty Require(SerializedObject serialized, string name)
        {
            var property = serialized.FindProperty(name);
            if (property == null) throw new InvalidOperationException("Campo serializado ausente: " + name);
            return property;
        }

        private static string Format(float value) => value.ToString("R", CultureInfo.InvariantCulture);

        internal sealed class Snapshot
        {
            public UnityEngine.Object prefab;
            public string prefabIdentity;
            public HumanBodyBones hand;
            public Vector3 position;
            public Vector3 euler;
            public Vector3 scale;
            public string appliedRevision;
            public string appliedStateHash;
            public string currentStateHash;
        }
    }
}
