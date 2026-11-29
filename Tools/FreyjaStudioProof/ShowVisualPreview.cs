using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.StudioProof.Editor
{
    public static class ShowVisualPreview
    {
        private const string ToolDirectory = "Tools/FreyjaStudioProof";

        public static string Close()
        {
            var temporaryScenes = Enumerable.Range(0, SceneManager.sceneCount)
                .Select(SceneManager.GetSceneAt)
                .Where(scene => scene.IsValid() && scene.isLoaded && string.IsNullOrEmpty(scene.path))
                .ToArray();
            if (temporaryScenes.Length != 1)
                throw new InvalidOperationException($"Expected one temporary Studio Proof scene, found {temporaryScenes.Length}.");

            var savedScene = Enumerable.Range(0, SceneManager.sceneCount)
                .Select(SceneManager.GetSceneAt)
                .FirstOrDefault(scene => scene.IsValid() && scene.isLoaded && !string.IsNullOrEmpty(scene.path));
            if (!savedScene.IsValid()) throw new InvalidOperationException("No saved scene is open to return to.");
            SceneManager.SetActiveScene(savedScene);
            EditorSceneManager.CloseScene(temporaryScenes[0], true);
            return "Closed the temporary unsaved Studio Proof preview; saved scenes and assets were not changed.";
        }

        public static string Run()
        {
            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            var toolRoot = Path.Combine(Directory.GetParent(projectRoot).FullName, ToolDirectory);
            var previewRoot = Path.Combine(toolRoot, "previews");
            var manifest = JObject.Parse(File.ReadAllText(Path.Combine(previewRoot, "manifest.json")));
            var document = JObject.Parse(File.ReadAllText(Path.Combine(toolRoot, "data", "attachment.json")));
            var report = JObject.Parse(File.ReadAllText(Path.Combine(previewRoot, "attachment-report.json")));

            var boneReference = document["bone"] as JObject
                ?? throw new InvalidOperationException("The saved attachment has no bone reference.");
            var semanticId = (string)boneReference["semanticId"];
            var nodePath = (string)boneReference["nodePath"];
            var matchingBone = manifest["bones"]?.Children<JObject>().SingleOrDefault(item =>
                (string)item["semanticId"] == semanticId && (string)item["nodePath"] == nodePath);
            if (matchingBone == null)
                throw new InvalidOperationException("The selected semantic hand and node path do not match the current preview manifest.");
            HumanBodyBones humanBone;
            if (semanticId == "RightHand") humanBone = HumanBodyBones.RightHand;
            else if (semanticId == "LeftHand") humanBone = HumanBodyBones.LeftHand;
            else throw new InvalidOperationException($"Unsupported Humanoid hand '{semanticId}'.");
            var handLabel = semanticId == "LeftHand" ? "LeftHand" : "RightHand";

            var characterPrefab = LoadAsset<GameObject>((JObject)manifest["character"]["sourceAsset"]);
            var bucketPrefab = LoadAsset<GameObject>((JObject)manifest["props"][0]["sourceAsset"]);
            var position = ReadVector(document["localPosition"], 3);
            var rotation = ReadQuaternion(document["localRotation"]);
            var scale = ReadVector(document["localScale"], 3);
            var existingScene = SceneManager.GetActiveScene();
            if (!existingScene.IsValid() || !existingScene.isLoaded || existingScene.isDirty)
                throw new InvalidOperationException("Open a saved, clean scene before creating the temporary Studio Proof preview.");

            var previewScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(previewScene);
            var roots = new System.Collections.Generic.List<GameObject>();
            Transform focusHand = null;
            var fallbackShader = Shader.Find("Standard");
            if (!fallbackShader) throw new InvalidOperationException("Unity Built-in Standard shader is unavailable for the temporary bucket preview.");
            var fallbackMaterial = new Material(fallbackShader)
            {
                name = "StudioProof_TemporaryNeutralMaterial",
                hideFlags = HideFlags.HideAndDontSave
            };

            try
            {
                var clipEntries = manifest["clips"].Children<JObject>().ToArray();
                var offsets = new[] { 0f, 2.2f };
                for (var i = 0; i < clipEntries.Length; i++)
                {
                    var clipEntry = clipEntries[i];
                    var clip = LoadAsset<AnimationClip>((JObject)clipEntry["sourceAsset"]);
                    var reportEntry = report["clips"].Children<JObject>()
                        .Single(item => (string)item["id"] == (string)clipEntry["id"]);
                    var sample = reportEntry["samples"].Children<JObject>()
                        .Single(item => (string)item["label"] == "peak-reach");
                    var sampleTime = (float)sample["timeSeconds"];

                    var character = PrefabUtility.InstantiatePrefab(characterPrefab, previewScene) as GameObject;
                    if (!character) throw new InvalidOperationException("Ivo prefab could not be instantiated in the temporary preview scene.");
                    character.name = $"StudioProof_{clip.name}_peak_{sampleTime:0.000}s";
                    clip.SampleAnimation(character, sampleTime);
                    character.transform.position = new Vector3(offsets[i], 0f, 0f);

                    var animator = character.GetComponentInChildren<Animator>(true);
                    var hand = animator ? animator.GetBoneTransform(humanBone) : null;
                    if (!hand) throw new InvalidOperationException($"The temporary Ivo instance has no resolved Humanoid {handLabel}.");
                    var actualNodePath = GetRelativePath(character.transform, hand);
                    if (!string.Equals(actualNodePath, nodePath, StringComparison.Ordinal))
                        throw new InvalidOperationException($"The {handLabel} node path does not match the saved attachment reference.");
                    if (i == 0) focusHand = hand;

                    var bucket = PrefabUtility.InstantiatePrefab(bucketPrefab, previewScene) as GameObject;
                    if (!bucket) throw new InvalidOperationException("Bucket prefab could not be instantiated in the temporary preview scene.");
                    bucket.name = "StudioProof_WaterBucket_0.015x";
                    bucket.transform.SetParent(hand, false);
                    bucket.transform.localPosition = position;
                    bucket.transform.localRotation = rotation;
                    bucket.transform.localScale = scale;
                    AssignFallbackMaterial(bucket, fallbackMaterial);
                    roots.Add(character);
                }

                Selection.objects = new UnityEngine.Object[] { roots[0] };
                var sceneView = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
                sceneView.in2DMode = false;
                sceneView.LookAtDirect(focusHand.position + new Vector3(0f, 0.12f, 0f), Quaternion.Euler(12f, 180f, 0f), 1.25f);
                return $"Temporary preview opened in scene '{previewScene.name}' with both clips at peak {handLabel}; no scene or source asset was saved. "
                    + $"TRS: ({position.x:0.####}, {position.y:0.####}, {position.z:0.####}), scale {scale.x:0.####}.";
            }
            catch
            {
                foreach (var root in roots) if (root) UnityEngine.Object.DestroyImmediate(root);
                if (previewScene.IsValid() && previewScene.isLoaded) EditorSceneManager.CloseScene(previewScene, true);
                if (fallbackMaterial) UnityEngine.Object.DestroyImmediate(fallbackMaterial);
                SceneManager.SetActiveScene(existingScene);
                throw;
            }
        }

        private static T LoadAsset<T>(JObject identity) where T : UnityEngine.Object
        {
            var guid = (string)identity["guid"];
            var localFileId = (string)identity["localFileId"];
            var path = AssetDatabase.GUIDToAssetPath(guid);
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<T>().FirstOrDefault(asset =>
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out var actualGuid, out long actualLocalId) &&
                actualGuid == guid && actualLocalId.ToString(System.Globalization.CultureInfo.InvariantCulture) == localFileId);
        }

        private static string GetRelativePath(Transform root, Transform target)
        {
            var parts = new System.Collections.Generic.Stack<string>();
            for (var current = target; current && current != root; current = current.parent) parts.Push(current.name);
            return string.Join("/", parts);
        }

        private static Vector3 ReadVector(JToken token, int count)
        {
            if (token == null || token.Count() != count) throw new InvalidOperationException("Saved attachment vector has the wrong length.");
            return new Vector3((float)token[0], (float)token[1], (float)token[2]);
        }

        private static Quaternion ReadQuaternion(JToken token)
        {
            if (token == null || token.Count() != 4) throw new InvalidOperationException("Saved attachment quaternion has the wrong length.");
            return new Quaternion((float)token[0], (float)token[1], (float)token[2], (float)token[3]).normalized;
        }

        private static void AssignFallbackMaterial(GameObject root, Material fallback)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (var i = 0; i < materials.Length; i++) if (!materials[i]) materials[i] = fallback;
                renderer.sharedMaterials = materials;
            }
        }
    }
}
