using System;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.StudioProof.Editor
{
    internal static class StudioProofPropScale
    {
        internal static Vector3 Measure(GameObject source, bool includeSkinnedMeshes = false)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = CreatePreparedRoot(source, scene, 1f, source ? source.name : "Prop");
                return MeasureRoot(root, includeSkinnedMeshes);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        internal static bool TryScale(Vector3 original, float factor, out Vector3 result)
        {
            result = original * factor;
            return float.IsFinite(factor) && factor > 0f &&
                IsFinite(result) && (result.x > 0f || result.y > 0f || result.z > 0f) &&
                (original.x == 0f || result.x > 0f) &&
                (original.y == 0f || result.y > 0f) &&
                (original.z == 0f || result.z > 0f);
        }

        internal static void PrepareAndExport(GameObject source, float factor, string prefabPath, string glbPath,
            Action<GameObject, Stream, string> export)
        {
            ValidateDestinations(prefabPath, glbPath);
            var scene = EditorSceneManager.NewPreviewScene();
            var stagingPath = Path.Combine(Path.GetDirectoryName(glbPath), "." + Guid.NewGuid().ToString("N") + ".tmp");
            var stagingCreated = false;
            var prefabCreationStarted = false;
            var published = false;
            try
            {
                var root = CreatePreparedRoot(source, scene, 1f, Path.GetFileNameWithoutExtension(prefabPath));
                if (!TryScale(MeasureRoot(root, false), factor, out _))
                    throw new ArgumentException("O fator deve produzir dimensões positivas e finitas.");
                root.transform.GetChild(0).localScale = Vector3.one * factor;
                MeasureRoot(root, false);

                using (var stream = new FileStream(stagingPath, FileMode.CreateNew, FileAccess.Write))
                {
                    stagingCreated = true;
                    export(root, stream, Path.GetFileNameWithoutExtension(glbPath));
                    if (stream.Length == 0) throw new IOException("O exportador produziu um GLB vazio.");
                }

                // Save the clean hierarchy. The export callback restores any preview-only materials.
                prefabCreationStarted = true;
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath, out var succeeded);
                if (!succeeded) throw new IOException("O Unity não conseguiu salvar o prefab preparado.");
                File.Move(stagingPath, glbPath);
                published = true;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                if (!published && prefabCreationStarted && AssetDatabase.LoadMainAssetAtPath(prefabPath))
                    AssetDatabase.DeleteAsset(prefabPath);
                if (stagingCreated && File.Exists(stagingPath)) File.Delete(stagingPath);
            }
        }

        private static void ValidateDestinations(string prefabPath, string glbPath)
        {
            if (string.IsNullOrWhiteSpace(prefabPath) || !prefabPath.StartsWith("Assets/", StringComparison.Ordinal) ||
                !prefabPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) ||
                prefabPath.Split('/').ContainsDotSegment() ||
                !AssetDatabase.IsValidFolder(Path.GetDirectoryName(prefabPath).Replace('\\', '/')))
                throw new ArgumentException("Escolha um caminho de prefab dentro da pasta Assets do projeto.");
            if (File.Exists(prefabPath) || File.Exists(prefabPath + ".meta") || AssetDatabase.LoadMainAssetAtPath(prefabPath))
                throw new IOException("Já existe um asset no caminho do prefab. Escolha um nome novo.");
            if (string.IsNullOrWhiteSpace(glbPath) || !Path.IsPathFullyQualified(glbPath) ||
                !glbPath.EndsWith(".glb", StringComparison.OrdinalIgnoreCase) ||
                !Directory.Exists(Path.GetDirectoryName(glbPath)))
                throw new ArgumentException("Escolha um arquivo GLB em uma pasta existente.");
            if (File.Exists(glbPath) || Directory.Exists(glbPath))
                throw new IOException("Já existe uma saída nesse caminho. Escolha um nome novo.");
        }

        private static bool ContainsDotSegment(this string[] segments)
        {
            foreach (var segment in segments)
                if (segment == "." || segment == ".." || segment.Contains('\\')) return true;
            return false;
        }

        private static GameObject CreatePreparedRoot(GameObject source, Scene scene, float factor, string name)
        {
            if (!source || !PrefabUtility.IsPartOfPrefabAsset(source) ||
                AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GetAssetPath(source)) != source)
                throw new ArgumentException("Selecione a raiz de um modelo importado ou prefab do projeto.");

            var root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, scene);
            var content = new GameObject("PropContent");
            content.transform.SetParent(root.transform, false);
            content.transform.localScale = Vector3.one * factor;
            var visual = PrefabUtility.InstantiatePrefab(source, content.transform) as GameObject;
            if (!visual) throw new InvalidOperationException("Não foi possível abrir uma cópia do modelo.");
            visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            visual.transform.localScale = source.transform.localScale;
            return root;
        }

        private static Vector3 MeasureRoot(GameObject root, bool includeSkinnedMeshes)
        {
            var frame = root.transform.worldToLocalMatrix;
            var bounds = new Bounds();
            var first = true;

            void Accumulate(Mesh mesh, Transform transform)
            {
                if (!mesh || mesh.vertexCount == 0) return;
                using var meshData = MeshUtility.AcquireReadOnlyMeshData(mesh);
                using var vertices = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp);
                meshData[0].GetVertices(vertices);
                var toRoot = frame * transform.localToWorldMatrix;
                foreach (var vertex in vertices)
                {
                    var point = toRoot.MultiplyPoint3x4(vertex);
                    if (!IsFinite(point)) throw new InvalidOperationException("A malha contém coordenadas inválidas.");
                    if (first)
                    {
                        bounds = new Bounds(point, Vector3.zero);
                        first = false;
                    }
                    else bounds.Encapsulate(point);
                }
            }

            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
                if (filter.TryGetComponent<MeshRenderer>(out var renderer) && renderer.enabled &&
                    !IsEditorOnly(filter.transform, root.transform))
                    Accumulate(filter.sharedMesh, filter.transform);

            foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!renderer.enabled || !renderer.sharedMesh || IsEditorOnly(renderer.transform, root.transform)) continue;
                if (!includeSkinnedMeshes)
                    throw new InvalidOperationException("A tabela prepara props com malhas estáticas.");
                var snapshot = new Mesh();
                try
                {
                    // Bake in renderer-local units. toRoot applies the renderer's scale once.
                    renderer.BakeMesh(snapshot, true);
                    Accumulate(snapshot, renderer.transform);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(snapshot);
                }
            }

            var size = bounds.size;
            if (first || !TryScale(size, 1f, out _))
                throw new InvalidOperationException("Sem dimensões para medir na geometria ativa do modelo.");
            return size;
        }

        private static bool IsFinite(Vector3 vector) =>
            float.IsFinite(vector.x) && float.IsFinite(vector.y) && float.IsFinite(vector.z);

        private static bool IsEditorOnly(Transform node, Transform root)
        {
            for (; node != root; node = node.parent)
                if (node.CompareTag("EditorOnly")) return true;
            return false;
        }
    }
}
