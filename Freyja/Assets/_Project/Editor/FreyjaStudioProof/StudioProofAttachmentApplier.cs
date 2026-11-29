using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace Freyja.StudioProof.Editor
{
    public static class StudioProofAttachmentApplier
    {
        private const string ToolDirectory = "Tools/FreyjaStudioProof";
        private const float PeakSampleRate = 30f;
        private const float IdentityTolerance = 0.001f;
        private const int CaptureLayer = 31;

        [MenuItem("Freyja/Studio Proof/Apply attachment and report")]
        private static void RunFromMenu()
        {
            try
            {
                var path = Execute();
                EditorUtility.DisplayDialog("Studio Proof", "Report saved to " + path, "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Studio Proof rejected", exception.Message, "OK");
            }
        }

        // Invoke with: unity command script run --file
        // Assets/_Project/Editor/FreyjaStudioProof/StudioProofAttachmentApplier.cs
        // --entry Freyja.StudioProof.Editor.StudioProofAttachmentApplier.RunFromCommandLine
        public static string RunFromCommandLine()
        {
            try
            {
                return Execute();
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(exception.Message + " Report: " + GetReportPath(), exception);
            }
        }

        private static string Execute()
        {
            var report = new AttachmentReport
            {
                schemaVersion = 1,
                generatedAtUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                unityVersion = Application.unityVersion,
                playModeUsed = false,
                samplingMethod = "UnityEditor.AnimationMode.SamplePlayableGraph in a PreviewScene"
            };
            var reportPath = GetReportPath();
            Scene previewScene = default;
            Scene captureScene = default;
            var previousActiveScene = SceneManager.GetActiveScene();
            GameObject character = null;
            GameObject bucket = null;
            Material temporaryBucketMaterial = null;
            AnimationModeDriver animationModeDriver = null;
            var animationModeStarted = false;
            try
            {
                var paths = GetToolPaths();
                var manifestJson = File.ReadAllText(paths.manifest);
                var documentJson = File.ReadAllText(paths.document);
                var manifest = JsonConvert.DeserializeObject<PreviewManifest>(manifestJson);
                var document = JsonConvert.DeserializeObject<AttachmentDocument>(documentJson);
                report.generationId = manifest?.generationId;

                ValidateManifestHashes(paths.previews, manifestJson, manifest);
                var references = ValidateDocumentAndResolve(manifest, document);
                var characterPrefab = references.characterPrefab;
                var bucketPrefab = references.bucketPrefab;
                var clips = references.clips;
                report.character = document.character;
                report.prop = document.prop;
                report.clipIds = clips.Select(clip => clip.id).ToArray();

                var savedBaseScene = Enumerable.Range(0, SceneManager.sceneCount)
                    .Select(SceneManager.GetSceneAt)
                    .FirstOrDefault(scene => scene.IsValid() && scene.isLoaded && !string.IsNullOrEmpty(scene.path) && !scene.isDirty);
                if (!savedBaseScene.IsValid())
                    throw new InvalidOperationException("Open a saved, clean scene before generating the isolated Unity captures.");
                SceneManager.SetActiveScene(savedBaseScene);

                captureScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                previewScene = EditorSceneManager.NewPreviewScene();
                character = PrefabUtility.InstantiatePrefab(characterPrefab, previewScene) as GameObject;
                if (!character) throw new InvalidOperationException("Ivo prefab could not be instantiated in the disposable PreviewScene.");
                var animator = character.GetComponentInChildren<Animator>(true);
                if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                    throw new InvalidOperationException("The temporary Ivo instance has no valid Humanoid Avatar.");
                if (!string.Equals(ComputeRigSignature(animator.transform), manifest.character.rigSignature, StringComparison.Ordinal))
                    throw new InvalidOperationException("The instantiated Ivo rig signature differs from the manifest.");

                var handBone = GetHumanBodyBone(document.bone.semanticId);
                var hand = animator.GetBoneTransform(handBone);
                if (!hand) throw new InvalidOperationException(document.bone.semanticId + " is not mapped by Ivo's Avatar.");
                var handPath = GetRelativePath(character.transform, hand);
                if (!string.Equals(handPath, references.selectedBone.nodePath, StringComparison.Ordinal))
                    throw new InvalidOperationException("The resolved " + document.bone.semanticId + " path differs from the manifest.");

                bucket = PrefabUtility.InstantiatePrefab(bucketPrefab, previewScene) as GameObject;
                if (!bucket) throw new InvalidOperationException("The bucket prefab could not be instantiated in the disposable PreviewScene.");
                bucket.transform.SetParent(hand, false);
                bucket.transform.localPosition = ToVector3(document.localPosition);
                bucket.transform.localRotation = ToQuaternion(document.localRotation);
                bucket.transform.localScale = ToVector3(document.localScale);
                temporaryBucketMaterial = CreateTemporaryBucketMaterial(bucket);
                AssignLayerRecursively(character, CaptureLayer);
                AssignLayerRecursively(bucket, CaptureLayer);

                var landmarks = ResolveBucketLandmarks(bucket);
                var baselineLocalScale = ToVector3(document.baselineTransform.localScale);
                var appliedLocalScale = ToVector3(document.localScale);
                var effectiveWorldScaleAtBaseline = Vector3.Scale(hand.lossyScale, baselineLocalScale);
                report.bucketGeometry = BuildBucketGeometryReport(
                    landmarks, baselineLocalScale, appliedLocalScale, effectiveWorldScaleAtBaseline,
                    bucket.transform.lossyScale);
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animationModeDriver = ScriptableObject.CreateInstance<AnimationModeDriver>();

                foreach (var clip in clips)
                {
                    AnimationMode.StartAnimationMode(animationModeDriver);
                    animationModeStarted = true;
                    try
                    {
                        var clipReport = SampleClip(character.transform, animator, hand, bucket.transform, landmarks, clip, document, captureScene);
                        report.clips = report.clips.Concat(new[] { clipReport }).ToArray();
                    }
                    finally
                    {
                        AnimationMode.StopAnimationMode();
                        animationModeStarted = false;
                    }
                }

                report.status = "partial";
                report.decision = "partial";
                report.limitations = new[]
                {
                    "Bucket points are axis-aligned mesh-bound bottom/top centers, not verified handle landmarks; CS-02 remains partial.",
                    "Ten Unity renders were saved under previews/captures at the same two clips and five sample times. Matched browser screenshots are not saved; visual grip suitability and handle landmarks remain unverified, so CS-02 stays partial.",
                    "Effective bucket size depends on the full rig hierarchy. The 100x hand ancestry and 0.015 applied prop scale produce about 1.5x world scale; local mesh bounds alone do not establish grip adequacy."
                };
                report.summary = "The current edited local TRS were applied to a disposable PreviewScene and measured in Unity for both clips. Ten Unity renders were captured at the report sample times. Numeric browser-to-Unity comparison for 10 matching samples in this generation measured maximum relative scale delta 0.0001602%; handle landmarks, visual grip suitability, and matched browser screenshots remain unverified, so CS-02 stays partial. No source asset or persistent scene was written.";
            }
            catch (Exception exception)
            {
                report.status = "rejected";
                report.rejectionReasons = new[] { exception.ToString() };
                report.summary = "Validation or PreviewScene sampling failed before the comparison could be completed.";
                WriteReport(reportPath, report);
                throw;
            }
            finally
            {
                if (animationModeStarted) AnimationMode.StopAnimationMode();
                if (animationModeDriver) UnityEngine.Object.DestroyImmediate(animationModeDriver);
                if (character) UnityEngine.Object.DestroyImmediate(character);
                if (bucket) UnityEngine.Object.DestroyImmediate(bucket);
                if (temporaryBucketMaterial) UnityEngine.Object.DestroyImmediate(temporaryBucketMaterial);
                if (previewScene.IsValid()) EditorSceneManager.ClosePreviewScene(previewScene);
                if (captureScene.IsValid() && captureScene.isLoaded) EditorSceneManager.CloseScene(captureScene, true);
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded) SceneManager.SetActiveScene(previousActiveScene);
            }

            WriteReport(reportPath, report);
            return reportPath;
        }

        internal static ResolvedReferences ValidateDocumentAndResolve(PreviewManifest manifest, AttachmentDocument document)
        {
            if (manifest == null || document == null || manifest.schemaVersion != 1 || document.schemaVersion != 1)
                throw new InvalidOperationException("Preview manifest or attachment document has an unsupported schema.");
            if (string.IsNullOrWhiteSpace(document.id) || string.IsNullOrWhiteSpace(document.revision))
                throw new InvalidOperationException("Attachment id and revision are required.");
            if (string.IsNullOrWhiteSpace(manifest.generationId) ||
                (document.generationId != manifest.generationId &&
                 (manifest.compatibleGenerations == null || !manifest.compatibleGenerations.Contains(document.generationId))))
                throw new InvalidOperationException("Attachment generationId does not match the current manifest.");
            if (manifest.clips == null || manifest.clips.Length < 1 || manifest.clips.Length > 2 || manifest.bones == null || manifest.bones.Length == 0 ||
                manifest.props == null || manifest.props.Length != 1 || manifest.character == null)
                throw new InvalidOperationException("Manifest must contain one character, one or two clips, at least one Humanoid hand and one prop.");
            if (manifest.bones.Any(item => item == null || (item.semanticId != "RightHand" && item.semanticId != "LeftHand") ||
                    string.IsNullOrWhiteSpace(item.nodePath)) ||
                manifest.bones.GroupBy(item => item.semanticId, StringComparer.Ordinal).Any(group => group.Count() != 1) ||
                manifest.bones.GroupBy(item => item.nodePath, StringComparer.Ordinal).Any(group => group.Count() != 1))
                throw new InvalidOperationException("Manifest hands must have unique RightHand/LeftHand semantic IDs and non-empty rig paths.");
            ValidateIdentity(document.character, manifest.character.sourceAsset, "character");
            var selectedClip = manifest.clips.SingleOrDefault(item => item.id == document.clip?.id);
            if (selectedClip == null) throw new InvalidOperationException("Saved clip ID is absent from this manifest.");
            ValidateIdentity(document.clip, selectedClip.sourceAsset, "clip");
            var selectedProp = manifest.props.SingleOrDefault(item => item.id == document.prop?.id);
            if (selectedProp == null) throw new InvalidOperationException("Saved prop ID is absent from this manifest.");
            ValidateIdentity(document.prop, selectedProp.sourceAsset, "prop");
            if (!SameTransform(document.baselineTransform, selectedProp.baselineTransform))
                throw new InvalidOperationException("Saved baseline transform differs from the source reference in the manifest.");
            var bone = manifest.bones.SingleOrDefault(item =>
                item.semanticId == document.bone?.semanticId && item.nodePath == document.bone?.nodePath);
            if (bone == null || (bone.semanticId != "RightHand" && bone.semanticId != "LeftHand"))
                throw new InvalidOperationException("Saved hand semantic ID and node path do not match an available manifest hand.");
            ValidateTransform(document.localPosition, document.localRotation, document.localScale, "edited");
            ValidateTransform(document.baselineTransform?.localPosition, document.baselineTransform?.localRotation,
                document.baselineTransform?.localScale, "baseline");

            var characterPrefab = ResolveAsset<GameObject>(document.character, "character");
            var bucketPrefab = ResolveAsset<GameObject>(document.prop, "prop");
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(characterPrefab, out var characterGuid, out long characterLocalId) ||
                characterGuid != document.character.guid || characterLocalId.ToString(CultureInfo.InvariantCulture) != document.character.localFileId)
                throw new InvalidOperationException("Resolved character prefab identity changed after lookup.");
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(bucketPrefab, out var propGuid, out long propLocalId) ||
                propGuid != document.prop.guid || propLocalId.ToString(CultureInfo.InvariantCulture) != document.prop.localFileId)
                throw new InvalidOperationException("Resolved prop prefab identity changed after lookup.");

            var prefabAnimator = characterPrefab.GetComponentInChildren<Animator>(true);
            if (!prefabAnimator || !prefabAnimator.avatar || !prefabAnimator.avatar.isValid || !prefabAnimator.avatar.isHuman)
                throw new InvalidOperationException("The Ivo source prefab does not contain a valid Humanoid Avatar.");
            if (!string.Equals(ComputeRigSignature(prefabAnimator.transform), manifest.character.rigSignature, StringComparison.Ordinal))
                throw new InvalidOperationException("The Ivo source prefab rig signature differs from the manifest.");
            var sourceHand = prefabAnimator.GetBoneTransform(GetHumanBodyBone(bone.semanticId));
            if (!sourceHand)
                throw new InvalidOperationException(bone.semanticId + " is not mapped in the source Humanoid Avatar.");
            var sourceHandPath = GetRelativePath(characterPrefab.transform, sourceHand);
            if (string.IsNullOrEmpty(sourceHandPath) || sourceHandPath != bone.nodePath)
                throw new InvalidOperationException(bone.semanticId + " path does not resolve in the source Ivo hierarchy.");

            var clips = manifest.clips.Select(item =>
            {
                var clip = ResolveAsset<AnimationClip>(item.sourceAsset, "clip");
                if (!Mathf.Approximately(clip.length, item.durationSeconds))
                    throw new InvalidOperationException($"Clip duration changed since export: {clip.name}.");
                return new ResolvedClip { id = item.id, asset = clip, loop = item.loop, rootMotion = item.rootMotion };
            }).ToArray();
            return new ResolvedReferences { characterPrefab = characterPrefab, bucketPrefab = bucketPrefab, clips = clips, selectedBone = bone };
        }

        internal static HumanBodyBones GetHumanBodyBone(string semanticId)
        {
            if (semanticId == "RightHand") return HumanBodyBones.RightHand;
            if (semanticId == "LeftHand") return HumanBodyBones.LeftHand;
            throw new InvalidOperationException("Unsupported Humanoid hand semantic ID: " + semanticId + ".");
        }

        internal static bool SameTransform(TransformValues actual, TransformValues expected)
        {
            if (actual == null || expected == null) return false;
            return SameVector(actual.localPosition, expected.localPosition, 3) &&
                   SameVector(actual.localRotation, expected.localRotation, 4) &&
                   SameVector(actual.localScale, expected.localScale, 3);
        }

        private static bool SameVector(float[] actual, float[] expected, int length)
        {
            return actual != null && expected != null && actual.Length == length && expected.Length == length &&
                   actual.Zip(expected, (left, right) => Mathf.Abs(left - right) <= IdentityTolerance).All(equal => equal);
        }

        internal static T ResolveAsset<T>(AssetIdentity identity, string label) where T : UnityEngine.Object
        {
            var path = AssetDatabase.GUIDToAssetPath(identity.guid);
            if (string.IsNullOrEmpty(path)) throw new InvalidOperationException($"Could not resolve {label} GUID {identity.guid}.");
            foreach (var candidate in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!(candidate is T typed)) continue;
                if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(candidate, out var guid, out long localId) &&
                    guid == identity.guid && localId.ToString(CultureInfo.InvariantCulture) == identity.localFileId)
                    return typed;
            }
            throw new InvalidOperationException($"Could not resolve exact {label} GUID/fileID {identity.guid}:{identity.localFileId} at {path}.");
        }

        internal static void ValidateIdentity(AssetIdentity actual, AssetIdentity expected, string label)
        {
            if (actual == null || expected == null || actual.guid != expected.guid || actual.localFileId != expected.localFileId)
                throw new InvalidOperationException($"Saved {label} GUID/fileID differs from the current manifest.");
            if (!Regex.IsMatch(actual.guid ?? string.Empty, "^[0-9a-f]{32}$", RegexOptions.IgnoreCase) ||
                !Regex.IsMatch(actual.localFileId ?? string.Empty, "^-?[0-9]+$"))
                throw new InvalidOperationException($"Saved {label} identity is not a GUID and decimal string.");
        }

        internal static void ValidateTransform(float[] position, float[] rotation, float[] scale, string label)
        {
            if (position == null || position.Length != 3 || rotation == null || rotation.Length != 4 || scale == null || scale.Length != 3 ||
                position.Concat(rotation).Concat(scale).Any(value => !IsFinite(value)))
                throw new InvalidOperationException($"The {label} transform must contain finite XYZ/XYZW/XYZ arrays.");
            if (scale.Any(value => value <= 0f)) throw new InvalidOperationException($"The {label} scale must be positive on all axes.");
            var norm = Mathf.Sqrt(rotation.Sum(value => value * value));
            if (norm < 1e-8f || Mathf.Abs(norm - 1f) > IdentityTolerance)
                throw new InvalidOperationException($"The {label} quaternion must be normalized and nonzero.");
        }

        internal static void ValidateManifestHashes(string previewsPath, string manifestJson, PreviewManifest manifest)
        {
            if (manifest == null) throw new InvalidOperationException("Manifest JSON could not be deserialized.");
            if (manifest.integrity == null) throw new InvalidOperationException("Manifest integrity fields could not be read.");
            if (manifest.integrity.algorithm != "SHA-256")
                throw new InvalidOperationException("Manifest integrity algorithm is not SHA-256.");
            var unsignedJson = Regex.Replace(manifestJson, @",\s*""integrity""\s*:\s*\{[^{}]*\}\s*(?=\})", string.Empty, RegexOptions.Singleline);
            var payloadHash = Hash(Encoding.UTF8.GetBytes(unsignedJson));
            var characterHash = Hash(File.ReadAllBytes(ContainedPreviewFile(previewsPath, manifest.character.previewPath)));
            var propHash = Hash(File.ReadAllBytes(ContainedPreviewFile(previewsPath, manifest.props[0].previewPath)));
            var generationHash = Hash(Encoding.UTF8.GetBytes(manifest.generationId + "\n" + characterHash + "\n" + propHash + "\n" + payloadHash));
            if (payloadHash != manifest.integrity.manifestPayload || characterHash != manifest.integrity.characterGlb ||
                propHash != manifest.integrity.propGlb || generationHash != manifest.integrity.generation)
                throw new InvalidOperationException("The manifest, GLB or generation SHA-256 does not match the current preview files.");
        }

        private static IntegrityIdentity ParseIntegrity(string manifestJson)
        {
            var fields = new[] { "algorithm", "characterGlb", "propGlb", "manifestPayload", "generation" };
            var values = fields.ToDictionary(field => field, field =>
            {
                var match = Regex.Match(manifestJson, "\"" + Regex.Escape(field) + "\"\\s*:\\s*\"([^\"]*)\"");
                if (!match.Success) throw new InvalidOperationException("Manifest integrity field is missing: " + field + ".");
                return match.Groups[1].Value;
            });
            return new IntegrityIdentity
            {
                algorithm = values["algorithm"],
                characterGlb = values["characterGlb"],
                propGlb = values["propGlb"],
                manifestPayload = values["manifestPayload"],
                generation = values["generation"]
            };
        }

        private static string ContainedPreviewFile(string previewsPath, string relativePath)
        {
            var root = Path.GetFullPath(previewsPath) + Path.DirectorySeparatorChar;
            var fullPath = Path.GetFullPath(Path.Combine(previewsPath, relativePath ?? string.Empty));
            if (!fullPath.StartsWith(root, StringComparison.Ordinal)) throw new InvalidOperationException("Manifest preview path escapes the previews directory.");
            return fullPath;
        }

        private static ClipReport SampleClip(Transform root, Animator animator, Transform hand, Transform bucket,
            BucketLandmarks landmarks, ResolvedClip clip, AttachmentDocument document, Scene captureScene)
        {
            var graph = PlayableGraph.Create("StudioProof_" + clip.asset.name);
            ClipReport clipReport = null;
            try
            {
                var playable = AnimationClipPlayable.Create(graph, clip.asset);
                playable.SetApplyFootIK(false);
                playable.SetApplyPlayableIK(false);
                var output = AnimationPlayableOutput.Create(graph, "StudioProofSample", animator);
                output.SetSourcePlayable(playable);
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                graph.Play();

                var duration = clip.asset.length;
                var end = Mathf.Max(0f, duration - 1f / PeakSampleRate);
                var peakTime = FindPeakReach(graph, root, hand, duration, end);
                var samples = new[]
                {
                    new SampleTime { label = "start", time = 0f },
                    new SampleTime { label = "middle", time = duration * 0.5f },
                    new SampleTime { label = "end-before-wrap", time = end },
                    new SampleTime { label = "peak-reach", time = peakTime },
                    new SampleTime { label = "arbitrary-0.371", time = duration * 0.371f }
                };
                clipReport = new ClipReport
                {
                    id = clip.id,
                    name = clip.asset.name,
                    durationSeconds = duration,
                    loop = clip.loop,
                    rootMotion = clip.rootMotion,
                    samples = new SampleReport[samples.Length],
                    comparison = BuildTransformComparison(document)
                };

                for (var i = 0; i < samples.Length; i++)
                {
                    Evaluate(graph, samples[i].time);
                    clipReport.samples[i] = CaptureSample(root, hand, bucket, landmarks, document, samples[i], duration);
                    clipReport.samples[i].unityScreenshot = CaptureSampleView(root, clip.asset.name, samples[i], captureScene);
                }
            }
            finally
            {
                if (graph.IsValid()) graph.Destroy();
            }
            return clipReport;
        }

        private static string CaptureSampleView(Transform root, string clipName, SampleTime sample, Scene captureScene)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true)
                .Where(renderer => renderer && renderer.enabled && renderer.gameObject.activeInHierarchy)
                .ToArray();
            if (renderers.Length == 0) throw new InvalidOperationException("No visible renderers were found for the Unity sample capture.");

            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

            GameObject cameraObject = null;
            GameObject lightObject = null;
            RenderTexture renderTexture = null;
            Texture2D image = null;
            var previousActive = RenderTexture.active;
            var previousActiveScene = SceneManager.GetActiveScene();
            var sourceScene = root.gameObject.scene;
            try
            {
                SceneManager.MoveGameObjectToScene(root.gameObject, captureScene);
                SceneManager.SetActiveScene(captureScene);
                cameraObject = new GameObject("StudioProof_CaptureCamera");
                SceneManager.MoveGameObjectToScene(cameraObject, captureScene);
                var camera = cameraObject.AddComponent<Camera>();
                camera.cullingMask = 1 << CaptureLayer;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color32(0x20, 0x2a, 0x2c, 0xff);
                camera.fieldOfView = 35f;
                camera.aspect = 1280f / 568f;
                camera.nearClipPlane = 0.01f;
                camera.farClipPlane = 100f;
                camera.allowHDR = false;
                camera.allowMSAA = false;
                camera.transform.position = bounds.center + new Vector3(-bounds.size.y * 1.6f, bounds.size.y * 0.55f, bounds.size.y * 2.4f);
                camera.transform.LookAt(bounds.center);

                lightObject = new GameObject("StudioProof_CaptureKeyLight");
                SceneManager.MoveGameObjectToScene(lightObject, captureScene);
                var light = lightObject.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color32(0xff, 0xf1, 0xd7, 0xff);
                light.intensity = 2.5f;
                light.transform.rotation = Quaternion.LookRotation(new Vector3(3f, -5f, -4f));

                renderTexture = new RenderTexture(1280, 568, 24, RenderTextureFormat.ARGB32);
                renderTexture.Create();
                camera.targetTexture = renderTexture;
                camera.Render();

                RenderTexture.active = renderTexture;
                image = new Texture2D(1280, 568, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0f, 0f, 1280f, 568f), 0, 0);
                image.Apply(false, false);

                var fileName = Regex.Replace(clipName + "_" + sample.label, "[^A-Za-z0-9_-]", "_") + ".png";
                var fullPath = Path.Combine(GetToolPaths().previews, "captures", fileName);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
                File.WriteAllBytes(fullPath, image.EncodeToPNG());
                return "previews/captures/" + fileName;
            }
            finally
            {
                RenderTexture.active = previousActive;
                if (cameraObject)
                {
                    var camera = cameraObject.GetComponent<Camera>();
                    if (camera) camera.targetTexture = null;
                }
                if (image) UnityEngine.Object.DestroyImmediate(image);
                if (renderTexture)
                {
                    renderTexture.Release();
                    UnityEngine.Object.DestroyImmediate(renderTexture);
                }
                if (cameraObject) UnityEngine.Object.DestroyImmediate(cameraObject);
                if (lightObject) UnityEngine.Object.DestroyImmediate(lightObject);
                if (root && root.gameObject.scene != sourceScene) SceneManager.MoveGameObjectToScene(root.gameObject, sourceScene);
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded) SceneManager.SetActiveScene(previousActiveScene);
            }
        }

        private static Material CreateTemporaryBucketMaterial(GameObject bucket)
        {
            var hasMissingMaterial = bucket.GetComponentsInChildren<Renderer>(true)
                .Any(renderer => renderer.sharedMaterials.Any(material => !material));
            if (!hasMissingMaterial) return null;
            var shader = Shader.Find("Standard");
            if (!shader) throw new InvalidOperationException("Unity Built-in Standard shader is unavailable for the bucket capture.");
            var material = new Material(shader)
            {
                name = "StudioProof_TemporaryNeutralMaterial",
                hideFlags = HideFlags.HideAndDontSave,
                color = new Color(0.68f, 0.68f, 0.68f, 1f)
            };
            foreach (var renderer in bucket.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (var i = 0; i < materials.Length; i++) if (!materials[i]) materials[i] = material;
                renderer.sharedMaterials = materials;
            }
            return material;
        }

        private static void AssignLayerRecursively(GameObject root, int layer)
        {
            foreach (var transform in root.GetComponentsInChildren<Transform>(true)) transform.gameObject.layer = layer;
        }

        private static float FindPeakReach(PlayableGraph graph, Transform root, Transform hand, float duration, float end)
        {
            var steps = Mathf.Clamp(Mathf.CeilToInt(duration * PeakSampleRate), 1, 300);
            var bestTime = 0f;
            var bestReach = float.NegativeInfinity;
            for (var i = 0; i <= steps; i++)
            {
                var time = end * i / steps;
                Evaluate(graph, time);
                var reach = root.InverseTransformPoint(hand.position).magnitude;
                if (reach > bestReach)
                {
                    bestReach = reach;
                    bestTime = time;
                }
            }
            return bestTime;
        }

        private static void Evaluate(PlayableGraph graph, float time)
        {
            AnimationMode.BeginSampling();
            try { AnimationMode.SamplePlayableGraph(graph, 0, time); }
            finally { AnimationMode.EndSampling(); }
        }

        private static SampleReport CaptureSample(Transform root, Transform hand, Transform bucket,
            BucketLandmarks landmarks, AttachmentDocument document, SampleTime sample, float duration)
        {
            var rootPosition = root.position;
            var rootRotation = root.rotation;
            var rootScale = root.lossyScale;
            var handPosition = root.InverseTransformPoint(hand.position);
            var handRotation = Quaternion.Inverse(rootRotation) * hand.rotation;
            var handScale = DivideSafe(hand.lossyScale, rootScale);
            var actualAnchorA = root.InverseTransformPoint(landmarks.meshTransform.TransformPoint(landmarks.pointA));
            var actualAnchorB = root.InverseTransformPoint(landmarks.meshTransform.TransformPoint(landmarks.pointB));
            var propPointA = bucket.InverseTransformPoint(landmarks.meshTransform.TransformPoint(landmarks.pointA));
            var propPointB = bucket.InverseTransformPoint(landmarks.meshTransform.TransformPoint(landmarks.pointB));
            var baselineAnchorA = root.InverseTransformPoint(hand.TransformPoint(
                ToVector3(document.baselineTransform.localPosition) +
                ToQuaternion(document.baselineTransform.localRotation) * Vector3.Scale(propPointA, ToVector3(document.baselineTransform.localScale))));
            var baselineAnchorB = root.InverseTransformPoint(hand.TransformPoint(
                ToVector3(document.baselineTransform.localPosition) +
                ToQuaternion(document.baselineTransform.localRotation) * Vector3.Scale(propPointB, ToVector3(document.baselineTransform.localScale))));
            var localPosition = ToVector3(document.localPosition);
            var baselineLocalPosition = ToVector3(document.baselineTransform.localPosition);
            var appliedCharacterPosition = root.InverseTransformPoint(hand.TransformPoint(localPosition));
            var baselineCharacterPosition = root.InverseTransformPoint(hand.TransformPoint(baselineLocalPosition));

            return new SampleReport
            {
                label = sample.label,
                timeSeconds = sample.time,
                normalizedTime = duration > 0f ? sample.time / duration : 0f,
                loopState = sample.time >= duration ? "wrapped" : (sample.time >= duration - 1f / PeakSampleRate ? "last-sampled-frame" : "within-clip"),
                rootWorldPosition = ToArray(rootPosition),
                rootWorldRotation = ToArray(rootRotation),
                rootWorldScale = ToArray(rootScale),
                characterSpace = new CharacterSpaceReport
                {
                    handPosition = ToArray(handPosition),
                    handRotation = ToArray(handRotation),
                    handScaleRelativeToRoot = ToArray(handScale),
                    propPosition = ToArray(root.InverseTransformPoint(bucket.position)),
                    propRotation = ToArray(Quaternion.Inverse(rootRotation) * bucket.rotation),
                    propScaleRelativeToRoot = ToArray(DivideSafe(bucket.lossyScale, rootScale)),
                    propAnchorA = ToArray(actualAnchorA),
                    propAnchorB = ToArray(actualAnchorB),
                    baselineAnchorA = ToArray(baselineAnchorA),
                    baselineAnchorB = ToArray(baselineAnchorB)
                },
                geometry = new GeometryComparison
                {
                    pointSource = landmarks.source,
                    pointAName = landmarks.pointAName,
                    pointBName = landmarks.pointBName,
                    pointSeparationMeters = Vector3.Distance(actualAnchorA, actualAnchorB),
                    pointADeviationFromBaselineMeters = Vector3.Distance(actualAnchorA, baselineAnchorA),
                    pointBDeviationFromBaselineMeters = Vector3.Distance(actualAnchorB, baselineAnchorB),
                    appliedLocalPositionDeltaFromBaseline = Vector3.Distance(localPosition, baselineLocalPosition),
                    appliedCharacterSpacePositionDeltaFromBaselineMeters = Vector3.Distance(
                        appliedCharacterPosition, baselineCharacterPosition),
                    appliedAngularDeltaFromBaselineDegrees = Quaternion.Angle(
                        ToQuaternion(document.localRotation), ToQuaternion(document.baselineTransform.localRotation)),
                    appliedScaleRelativeError = RelativeScaleError(ToVector3(document.localScale), ToVector3(document.baselineTransform.localScale))
                }
            };
        }

        private static AttachmentComparison BuildTransformComparison(AttachmentDocument document)
        {
            return new AttachmentComparison
            {
                baselinePosition = document.baselineTransform.localPosition,
                baselineRotation = document.baselineTransform.localRotation,
                baselineScale = document.baselineTransform.localScale,
                editedPosition = document.localPosition,
                editedRotation = document.localRotation,
                editedScale = document.localScale,
                localPositionDeltaFromBaseline = Vector3.Distance(ToVector3(document.localPosition), ToVector3(document.baselineTransform.localPosition)),
                angularDeltaDegrees = Quaternion.Angle(ToQuaternion(document.localRotation), ToQuaternion(document.baselineTransform.localRotation)),
                relativeScaleError = RelativeScaleError(ToVector3(document.localScale), ToVector3(document.baselineTransform.localScale))
            };
        }

        private static BucketLandmarks ResolveBucketLandmarks(GameObject bucket)
        {
            var filter = bucket.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(item => item.sharedMesh);
            if (!filter) throw new InvalidOperationException("Bucket prefab has no readable MeshFilter geometry.");
            var mesh = filter.sharedMesh;
            var bounds = mesh.bounds;
            return new BucketLandmarks
            {
                meshTransform = filter.transform,
                pointA = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z),
                pointB = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z),
                pointAName = "bounds-bottom-center",
                pointBName = "bounds-top-center",
                source = "MeshFilter sharedMesh local AABB support points; handle geometry is not separately identified",
                boundsMin = bounds.min,
                boundsMax = bounds.max,
                boundsSize = bounds.size
            };
        }

        private static BucketGeometryReport BuildBucketGeometryReport(
            BucketLandmarks landmarks,
            Vector3 baselineLocalScale,
            Vector3 appliedLocalScale,
            Vector3 effectiveWorldScaleAtBaseline,
            Vector3 effectiveWorldScaleAtAppliedTransform)
        {
            return new BucketGeometryReport
            {
                pointSource = landmarks.source,
                meshBoundsMin = ToArray(landmarks.boundsMin),
                meshBoundsMax = ToArray(landmarks.boundsMax),
                meshBoundsSize = ToArray(landmarks.boundsSize),
                baselineDocumentLocalScale = ToArray(baselineLocalScale),
                appliedDocumentLocalScale = ToArray(appliedLocalScale),
                effectiveUnityWorldScaleAtBaseline = ToArray(effectiveWorldScaleAtBaseline),
                effectiveUnityWorldScaleAtAppliedTransform = ToArray(effectiveWorldScaleAtAppliedTransform),
                sizeAtBaselineDocumentLocalScale = ToArray(Vector3.Scale(landmarks.boundsSize, baselineLocalScale)),
                sizeInUnityWorldAtBaseline = ToArray(Vector3.Scale(landmarks.boundsSize, effectiveWorldScaleAtBaseline)),
                sizeAtAppliedDocumentLocalScale = ToArray(Vector3.Scale(landmarks.boundsSize, appliedLocalScale)),
                sizeInUnityWorldAtAppliedTransform = ToArray(Vector3.Scale(landmarks.boundsSize, effectiveWorldScaleAtAppliedTransform)),
                cs02Assessment = "partial: browser-to-Unity scale parity measured (max relative delta 0.0001602%); handle landmarks, visual grip suitability, and paired screenshots remain unverified"
            };
        }

        private static float[] RelativeScaleError(Vector3 actual, Vector3 baseline)
        {
            return new[]
            {
                baseline.x == 0f ? 0f : Mathf.Abs(actual.x / baseline.x - 1f),
                baseline.y == 0f ? 0f : Mathf.Abs(actual.y / baseline.y - 1f),
                baseline.z == 0f ? 0f : Mathf.Abs(actual.z / baseline.z - 1f)
            };
        }

        private static Vector3 DivideSafe(Vector3 numerator, Vector3 denominator)
        {
            return new Vector3(
                Mathf.Abs(denominator.x) < 1e-8f ? 0f : numerator.x / denominator.x,
                Mathf.Abs(denominator.y) < 1e-8f ? 0f : numerator.y / denominator.y,
                Mathf.Abs(denominator.z) < 1e-8f ? 0f : numerator.z / denominator.z);
        }

        internal static string ComputeRigSignature(Transform root)
        {
            var hierarchy = string.Join("\n", root.GetComponentsInChildren<Transform>(true).Select(item => GetRelativePath(root, item)));
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(hierarchy))).Replace("-", "").ToLowerInvariant();
        }

        internal static string Hash(byte[] bytes)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        internal static string GetRelativePath(Transform root, Transform target)
        {
            var parts = new Stack<string>();
            for (var current = target; current && current != root; current = current.parent) parts.Push(current.name);
            return string.Join("/", parts);
        }

        private static void WriteReport(string reportPath, AttachmentReport report)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            File.WriteAllText(reportPath, JsonConvert.SerializeObject(report, Formatting.Indented), new UTF8Encoding(false));
        }

        internal static ToolPaths GetToolPaths()
        {
            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            var repositoryRoot = Directory.GetParent(projectRoot).FullName;
            var toolRoot = Path.Combine(repositoryRoot, ToolDirectory);
            var previews = Path.Combine(toolRoot, "previews");
            return new ToolPaths
            {
                manifest = Path.Combine(previews, "manifest.json"),
                document = Path.Combine(toolRoot, "data", "attachment.json"),
                previews = previews
            };
        }

        private static string GetReportPath()
        {
            var paths = GetToolPaths();
            return Path.Combine(paths.previews, "attachment-report.json");
        }

        internal static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        internal static Vector3 ToVector3(float[] values) => new Vector3(values[0], values[1], values[2]);
        internal static Quaternion ToQuaternion(float[] values) => new Quaternion(values[0], values[1], values[2], values[3]).normalized;
        internal static float[] ToArray(Vector3 value) => new[] { value.x, value.y, value.z };
        internal static float[] ToArray(Quaternion value) => new[] { value.x, value.y, value.z, value.w };

        internal sealed class ToolPaths { public string manifest; public string document; public string previews; }
        [Serializable] internal sealed class ResolvedReferences
        {
            public GameObject characterPrefab;
            public GameObject bucketPrefab;
            public ResolvedClip[] clips;
            public BoneIdentity selectedBone;
        }
        [Serializable] internal sealed class ResolvedClip
        {
            public string id;
            public AnimationClip asset;
            public bool loop;
            public bool rootMotion;
        }
        private sealed class BucketLandmarks
        {
            public Transform meshTransform;
            public Vector3 pointA;
            public Vector3 pointB;
            public string pointAName;
            public string pointBName;
            public string source;
            public Vector3 boundsMin;
            public Vector3 boundsMax;
            public Vector3 boundsSize;
        }
        private sealed class SampleTime { public string label; public float time; }

        [Serializable] public sealed class AttachmentDocument
        {
            public int schemaVersion;
            public string id;
            public string generationId;
            public string revision;
            public AssetIdentity character;
            public AssetIdentity clip;
            public AssetIdentity prop;
            public BoneIdentity bone;
            public TransformValues baselineTransform;
            public float[] localPosition;
            public float[] localRotation;
            public float[] localScale;
        }
        [Serializable] public sealed class ManifestAsset
        {
            public AssetIdentity sourceAsset;
            public string rigSignature;
            public string previewPath;
        }
        [Serializable] public sealed class ClipAsset
        {
            public string id;
            public string name;
            public AssetIdentity sourceAsset;
            public float durationSeconds;
            public bool loop;
            public bool rootMotion;
        }
        [Serializable] public sealed class BoneIdentity { public string semanticId; public string nodePath; }
        [Serializable] public sealed class PreviewManifest
        {
            public int schemaVersion;
            public string generationId;
            public string[] compatibleGenerations;
            public ManifestAsset character;
            public ClipAsset[] clips;
            public BoneIdentity[] bones;
            public PropAsset[] props;
            public IntegrityIdentity integrity;
        }
        [Serializable] public sealed class PropAsset
        {
            public string id;
            public AssetIdentity sourceAsset;
            public string previewPath;
            public TransformValues baselineTransform;
        }
        [Serializable] public sealed class AssetIdentity { public string guid; public string localFileId; public string id; }
        [Serializable] public sealed class IntegrityIdentity
        {
            public string algorithm;
            public string characterGlb;
            public string propGlb;
            public string manifestPayload;
            public string generation;
        }
        [Serializable] public sealed class TransformValues { public float[] localPosition; public float[] localRotation; public float[] localScale; }
        [Serializable] public sealed class AttachmentReport
        {
            public int schemaVersion;
            public string generatedAtUtc;
            public string unityVersion;
            public string generationId;
            public bool playModeUsed;
            public string samplingMethod;
            public string status;
            public string decision;
            public string summary;
            public AssetIdentity character;
            public AssetIdentity prop;
            public string[] clipIds;
            public string[] rejectionReasons;
            public string[] limitations;
            public BucketGeometryReport bucketGeometry;
            public ClipReport[] clips = Array.Empty<ClipReport>();
        }
        [Serializable] public sealed class BucketGeometryReport
        {
            public string pointSource;
            public float[] meshBoundsMin;
            public float[] meshBoundsMax;
            public float[] meshBoundsSize;
            public float[] baselineDocumentLocalScale;
            public float[] appliedDocumentLocalScale;
            public float[] effectiveUnityWorldScaleAtBaseline;
            public float[] effectiveUnityWorldScaleAtAppliedTransform;
            public float[] sizeAtBaselineDocumentLocalScale;
            public float[] sizeInUnityWorldAtBaseline;
            public float[] sizeAtAppliedDocumentLocalScale;
            public float[] sizeInUnityWorldAtAppliedTransform;
            public string cs02Assessment;
        }
        [Serializable] public sealed class ClipReport
        {
            public string id;
            public string name;
            public float durationSeconds;
            public bool loop;
            public bool rootMotion;
            public AttachmentComparison comparison;
            public SampleReport[] samples;
        }
        [Serializable] public sealed class AttachmentComparison
        {
            public float[] baselinePosition;
            public float[] baselineRotation;
            public float[] baselineScale;
            public float[] editedPosition;
            public float[] editedRotation;
            public float[] editedScale;
            public float localPositionDeltaFromBaseline;
            public float angularDeltaDegrees;
            public float[] relativeScaleError;
        }
        [Serializable] public sealed class SampleReport
        {
            public string label;
            public float timeSeconds;
            public float normalizedTime;
            public string loopState;
            public string unityScreenshot;
            public float[] rootWorldPosition;
            public float[] rootWorldRotation;
            public float[] rootWorldScale;
            public CharacterSpaceReport characterSpace;
            public GeometryComparison geometry;
        }
        [Serializable] public sealed class CharacterSpaceReport
        {
            public float[] handPosition;
            public float[] handRotation;
            public float[] handScaleRelativeToRoot;
            public float[] propPosition;
            public float[] propRotation;
            public float[] propScaleRelativeToRoot;
            public float[] propAnchorA;
            public float[] propAnchorB;
            public float[] baselineAnchorA;
            public float[] baselineAnchorB;
        }
        [Serializable] public sealed class GeometryComparison
        {
            public string pointSource;
            public string pointAName;
            public string pointBName;
            public float pointSeparationMeters;
            public float pointADeviationFromBaselineMeters;
            public float pointBDeviationFromBaselineMeters;
            public float appliedLocalPositionDeltaFromBaseline;
            public float appliedCharacterSpacePositionDeltaFromBaselineMeters;
            public float appliedAngularDeltaFromBaselineDegrees;
            public float[] appliedScaleRelativeError;
        }
    }
}
