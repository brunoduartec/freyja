using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityGLTF;

namespace Freyja.StudioProof.Editor
{
    internal sealed class StudioProofExporter : EditorWindow
    {
        private const string IvoPath = "Assets/_Project/Prefabs/Moradores060/IvoBatista.prefab";
        private const string BucketPath = "Assets/_Project/Art/Props/StudioProof/WaterBucket.prefab";

        [SerializeField] private GameObject characterPrefab;
        [SerializeField] private GameObject bucketPrefab;
        [SerializeField] private AnimationClip firstClip;
        [SerializeField] private AnimationClip secondClip;

        [MenuItem("Freyja/Studio Proof/Export sample")]
        private static void Open() => GetWindow<StudioProofExporter>("Studio Proof Export");

        private void OnEnable()
        {
            characterPrefab ??= AssetDatabase.LoadAssetAtPath<GameObject>(IvoPath);
            bucketPrefab ??= AssetDatabase.LoadAssetAtPath<GameObject>(BucketPath);
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Exports a temporary Ivo instance with the two explicitly selected animation clips, plus the bucket as a separate GLB. No scene or source asset is modified.", MessageType.Info);
            characterPrefab = (GameObject)EditorGUILayout.ObjectField("Ivo prefab", characterPrefab, typeof(GameObject), false);
            bucketPrefab = (GameObject)EditorGUILayout.ObjectField("Bucket prefab", bucketPrefab, typeof(GameObject), false);
            firstClip = (AnimationClip)EditorGUILayout.ObjectField("Clip 1", firstClip, typeof(AnimationClip), false);
            secondClip = (AnimationClip)EditorGUILayout.ObjectField("Clip 2", secondClip, typeof(AnimationClip), false);

            using (new EditorGUI.DisabledScope(!characterPrefab || !bucketPrefab || !firstClip || !secondClip))
            {
                if (GUILayout.Button("Export GLB and manifest"))
                {
                    try
                    {
                        Export();
                        EditorUtility.DisplayDialog("Studio Proof", "Export complete. See Tools/FreyjaStudioProof/previews/manifest.json.", "OK");
                    }
                    catch (Exception exception)
                    {
                        Debug.LogException(exception);
                        EditorUtility.DisplayDialog("Studio Proof export failed", exception.Message, "OK");
                    }
                }
            }
        }

        private void Export()
        {
            if (firstClip == secondClip)
                throw new InvalidOperationException("Choose two different clips.");
            var clips = new[] { firstClip, secondClip };
            var clipIdentities = clips.Select(GetIdentity).ToArray();
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(characterPrefab, out string characterGuid, out long characterLocalId))
                throw new InvalidOperationException("The Ivo prefab has no stable AssetDatabase identity.");
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(bucketPrefab, out string bucketGuid, out long bucketLocalId))
                throw new InvalidOperationException("The bucket prefab has no stable AssetDatabase identity.");

            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tools/FreyjaStudioProof/previews"));
            Directory.CreateDirectory(output);
            var previewScene = EditorSceneManager.NewPreviewScene();
            GameObject character = null;
            GameObject bucket = null;
            AnimatorController controller = null;
            string controllerAssetPath = null;
            var temporaryMaterials = new System.Collections.Generic.List<Material>();
            var bucketUsesNeutralMaterial = false;
            try
            {
                character = PrefabUtility.InstantiatePrefab(characterPrefab, previewScene) as GameObject;
                if (!character) throw new InvalidOperationException("Could not create a temporary Ivo instance.");
                character.name = "Ivo";
                var animator = character.GetComponentInChildren<Animator>(true);
                if (!animator) throw new InvalidOperationException("The selected Ivo prefab has no Animator.");

                controllerAssetPath = "Assets/__StudioProof_" + Guid.NewGuid().ToString("N") + ".controller";
                controller = CreateClipController(clips, controllerAssetPath);
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                var settings = GLTFSettings.GetOrCreateSettings();
                if (!settings.ExportAnimations)
                    throw new InvalidOperationException("UnityGLTF ExportAnimations is disabled in its settings.");
                ExportRoot(character.transform, settings, output, "ivo");

                bucket = PrefabUtility.InstantiatePrefab(bucketPrefab, previewScene) as GameObject;
                if (!bucket) throw new InvalidOperationException("Could not create a temporary bucket instance.");
                bucket.name = "WaterBucket";
                bucket.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                bucket.transform.localScale = Vector3.one;
                bucketUsesNeutralMaterial = ApplyPreviewMaterialToUnassignedRenderers(bucket, temporaryMaterials);
                ExportRoot(bucket.transform, settings, output, "bucket");

                var rightHand = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
                if (!rightHand) throw new InvalidOperationException("The Ivo Animator does not expose a Humanoid RightHand bone.");
                var bones = new System.Collections.Generic.List<BonePreview>
                {
                    new BonePreview
                    {
                        id = "right-hand",
                        name = "Mão direita",
                        semanticId = "RightHand",
                        nodePath = GetRelativePath(character.transform, rightHand)
                    }
                };
                var leftHand = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.LeftHand) : null;
                if (leftHand)
                {
                    bones.Add(new BonePreview
                    {
                        id = "left-hand",
                        name = "Mão esquerda",
                        semanticId = "LeftHand",
                        nodePath = GetRelativePath(character.transform, leftHand)
                    });
                }
                var manifest = new PreviewManifest
                {
                    schemaVersion = 1,
                    generationId = Guid.NewGuid().ToString("N"),
                    exporter = new ExporterInfo { name = "UnityGLTF", version = "2.25.1" },
                    character = new AssetPreview
                    {
                        id = "ivo",
                        name = "Ivo",
                        sourceAsset = new AssetIdentity { guid = characterGuid, localFileId = characterLocalId.ToString(CultureInfo.InvariantCulture) },
                        previewPath = "ivo.glb",
                        rigSignature = CreateRigSignature(animator.transform)
                    },
                    clips = clips.Select((source, index) => new ClipPreview
                    {
                        id = clipIdentities[index].guid + ":" + clipIdentities[index].localFileId,
                        name = source.name,
                        sourceAsset = clipIdentities[index],
                        exportedName = source.name,
                        durationSeconds = source.length,
                        loop = AnimationUtility.GetAnimationClipSettings(source).loopTime,
                        rootMotion = false
                    }).ToArray(),
                    bones = bones.ToArray(),
                    props = new[]
                    {
                        new PropPreview
                        {
                            id = "bucket",
                            name = "Water Bucket",
                            sourceAsset = new AssetIdentity { guid = bucketGuid, localFileId = bucketLocalId.ToString(CultureInfo.InvariantCulture) },
                            previewPath = "bucket.glb",
                            localScale = new[] { 0.01f, 0.01f, 0.01f },
                            baselineTransform = new PropTransform
                            {
                                localPosition = new[] { 0f, -0.0007f, 0f },
                                localRotation = new[] { -0.70710677f, 0f, 0f, 0.70710677f },
                                localScale = new[] { 0.01f, 0.01f, 0.01f }
                            }
                        }
                    },
                    limitations = bucketUsesNeutralMaterial
                        ? new[] { "Bucket source material was missing; export used a temporary neutral Built-in Standard material on the preview instance." }
                        : Array.Empty<string>()
                };
                manifest.integrity = BuildIntegrity(manifest, Path.Combine(output, "ivo.glb"), Path.Combine(output, "bucket.glb"));
                File.WriteAllText(Path.Combine(output, "manifest.json"), JsonUtility.ToJson(manifest, true), new UTF8Encoding(false));
                AssetDatabase.Refresh();
                Debug.Log($"Freyja Studio Proof exported clips '{firstClip.name}' and '{secondClip.name}' to {output}");
            }
            finally
            {
                if (character) DestroyImmediate(character);
                if (bucket) DestroyImmediate(bucket);
                foreach (var material in temporaryMaterials) if (material) DestroyImmediate(material);
                if (!string.IsNullOrEmpty(controllerAssetPath)) AssetDatabase.DeleteAsset(controllerAssetPath);
                if (previewScene.IsValid()) EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        private static AnimatorController CreateClipController(AnimationClip[] clips, string assetPath)
        {
            var controller = AnimatorController.CreateAnimatorControllerAtPath(assetPath);
            if (!controller) throw new InvalidOperationException("Unity could not create a temporary AnimatorController asset.");
            controller.AddLayer("Base Layer");
            var machine = controller.layers[0].stateMachine;
            for (var i = 0; i < clips.Length; i++)
            {
                var state = machine.AddState(clips[i].name);
                state.motion = clips[i];
                if (i == 0) machine.defaultState = state;
            }
            return controller;
        }

        private static AssetIdentity GetIdentity(UnityEngine.Object asset)
        {
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long localId))
                throw new InvalidOperationException($"The selected clip '{asset.name}' has no stable AssetDatabase identity.");
            return new AssetIdentity { guid = guid, localFileId = localId.ToString(CultureInfo.InvariantCulture) };
        }

        private static void ExportRoot(Transform root, GLTFSettings settings, string output, string filename)
        {
            var context = new ExportContext(settings) { TexturePathRetriever = texture => texture.name };
            var exporter = new GLTFSceneExporter(root, context);
            exporter.SaveGLB(output, filename);
        }

        private static bool ApplyPreviewMaterialToUnassignedRenderers(GameObject root, System.Collections.Generic.List<Material> temporaryMaterials)
        {
            var usedFallback = false;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                if (materials.Length == 0 || materials.All(material => material)) continue;
                usedFallback = true;
                var shader = Shader.Find("Standard");
                if (!shader) throw new InvalidOperationException("Unity Built-in Standard shader is unavailable for the bucket preview.");
                var previewMaterial = new Material(shader) { name = "StudioProof_TemporaryNeutralMaterial", hideFlags = HideFlags.HideAndDontSave };
                temporaryMaterials.Add(previewMaterial);
                for (var i = 0; i < materials.Length; i++) if (!materials[i]) materials[i] = previewMaterial;
                renderer.sharedMaterials = materials;
            }
            return usedFallback;
        }

        private static string GetRelativePath(Transform root, Transform target)
        {
            var parts = new System.Collections.Generic.Stack<string>();
            for (var current = target; current && current != root; current = current.parent) parts.Push(current.name);
            return string.Join("/", parts);
        }

        private static string CreateRigSignature(Transform root)
        {
            var hierarchy = string.Join("\n", root.GetComponentsInChildren<Transform>(true).Select(t => GetRelativePath(root, t)));
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(hierarchy))).Replace("-", "").ToLowerInvariant();
        }

        private static IntegrityInfo BuildIntegrity(PreviewManifest manifest, string characterPath, string propPath)
        {
            var characterHash = HashBytes(File.ReadAllBytes(characterPath));
            var propHash = HashBytes(File.ReadAllBytes(propPath));
            var integrity = new IntegrityInfo
            {
                algorithm = "SHA-256",
                characterGlb = characterHash,
                propGlb = propHash
            };
            manifest.integrity = integrity;
            var serialized = JsonUtility.ToJson(manifest, true);
            var unsignedPayload = Regex.Replace(serialized, ",\\s*\\\"integrity\\\"\\s*:\\s*\\{[^{}]*\\}\\s*(?=\\})", string.Empty, RegexOptions.Singleline);
            integrity.manifestPayload = HashBytes(Encoding.UTF8.GetBytes(unsignedPayload));
            integrity.generation = HashBytes(Encoding.UTF8.GetBytes(manifest.generationId + "\n" + characterHash + "\n" + propHash + "\n" + integrity.manifestPayload));
            return integrity;
        }

        private static string HashBytes(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        [Serializable] private sealed class PreviewManifest
        {
            public int schemaVersion;
            public string generationId;
            public ExporterInfo exporter;
            public AssetPreview character;
            public ClipPreview[] clips;
            public BonePreview[] bones;
            public PropPreview[] props;
            public string[] limitations;
            public IntegrityInfo integrity;
        }
        [Serializable] private sealed class IntegrityInfo
        {
            public string algorithm;
            public string characterGlb;
            public string propGlb;
            public string manifestPayload;
            public string generation;
        }
        [Serializable] private sealed class ExporterInfo { public string name; public string version; }
        [Serializable] private sealed class AssetIdentity { public string guid; public string localFileId; }
        [Serializable] private sealed class AssetPreview
        {
            public string id;
            public string name;
            public AssetIdentity sourceAsset;
            public string previewPath;
            public string rigSignature;
        }
        [Serializable] private sealed class ClipPreview
        {
            public string id;
            public string name;
            public AssetIdentity sourceAsset;
            public string exportedName;
            public float durationSeconds;
            public bool loop;
            public bool rootMotion;
        }
        [Serializable] private sealed class BonePreview { public string id; public string name; public string semanticId; public string nodePath; }
        [Serializable] private sealed class PropPreview
        {
            public string id;
            public string name;
            public AssetIdentity sourceAsset;
            public string previewPath;
            public float[] localScale;
            public PropTransform baselineTransform;
        }
        [Serializable] private sealed class PropTransform { public float[] localPosition; public float[] localRotation; public float[] localScale; }
    }
}
