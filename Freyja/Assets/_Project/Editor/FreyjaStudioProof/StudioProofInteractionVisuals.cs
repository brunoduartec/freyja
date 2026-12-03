using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Freyja.StudioProof.Editor
{
    // Visuais dos objetos de interação (spec 133, T005b): origem não-GLB (ex.: FBX) exportada para GLB servível ao preview.
    // Instância temporária em cena de preview, sem tocar em assets; o GLB usa o mesmo caminho UnityGLTF dos props.
    internal static class StudioProofInteractionVisuals
    {
        internal const string Folder = "interaction-visuals";
        private const string MenuPath = "Freyja/Studio Proof/Exportar visuais dos objetos de interação";

        /// <summary>Caminho do GLB relativo a previews/, derivado do nome do asset de origem.</summary>
        internal static string GlbRelativePath(string assetPath) =>
            Folder + "/" + Path.GetFileNameWithoutExtension(assetPath) + ".glb";

        [Serializable]
        internal sealed class ExportResult
        {
            public string assetPath = "", glb = "", error = "";
            public long bytes;
        }

        private sealed class Target
        {
            public string AssetPath;
            public Transform Source;
            public Vector3 VisualScale;
        }

        [MenuItem(MenuPath)]
        private static void ExportFromMenu()
        {
            var results = ExportAll();
            var failed = results.Where(result => result.error.Length > 0).ToArray();
            var message = string.Join("\n", results.Select(result => result.error.Length > 0
                ? result.assetPath + ": " + result.error
                : result.glb + " (" + result.bytes + " bytes)"));
            if (results.Length == 0) message = "Nenhum visual de objeto de interação precisa de GLB.";
            EditorUtility.DisplayDialog(failed.Length == 0 ? "Visuais exportados" : "Exportação com falhas", message, "OK");
        }

        /// <summary>
        /// Exporta um GLB por origem não-GLB dos visuais dos objetos de interação. A origem é o nó do FBX que o prefab usa
        /// como visual, com posição e rotação zeradas e escala própria: a pose vai no catálogo (visual.localPosition/Rotation).
        /// Não altera assets nem a cena ativa; escrita atômica. Nomes repetidos entre origens diferentes saem como erro.
        /// </summary>
        internal static ExportResult[] ExportAll(string previewRoot = null)
        {
            previewRoot ??= StudioProofSourceCatalog.PreviewsRoot;
            var targets = ReadTargets();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var results = new ExportResult[targets.Count];
            for (var i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                var result = new ExportResult { assetPath = target.AssetPath };
                results[i] = result;
                try
                {
                    if (!names.Add(Path.GetFileNameWithoutExtension(target.AssetPath)))
                        throw new InvalidOperationException("Nome de GLB repetido entre origens diferentes.");
                    var glb = GlbRelativePath(target.AssetPath);
                    var path = Path.Combine(previewRoot, glb);
                    ExportOne(target, path);
                    result.glb = glb;
                    result.bytes = new FileInfo(path).Length;
                }
                catch (Exception exception) { result.error = exception.Message; }
            }
            return results;
        }

        private static List<Target> ReadTargets()
        {
            var targets = new List<Target>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var prefabPath in StudioProofSourceCatalog.InteractionPrefabPaths.Distinct(StringComparer.Ordinal).OrderBy(path => path, StringComparer.Ordinal))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (!prefab) continue;
                foreach (var smartObject in prefab.GetComponentsInChildren<Freyja.SmartObjects.SmartObject>(true))
                {
                    var visual = StudioProofSourceCatalog.FindVisualRoot(smartObject);
                    if (!visual) continue;
                    var source = PrefabUtility.GetCorrespondingObjectFromSource(visual.gameObject);
                    var assetPath = source ? AssetDatabase.GetAssetPath(source) : "";
                    if (!NeedsGlb(assetPath) || !seen.Add(assetPath)) continue;
                    targets.Add(new Target { AssetPath = assetPath, Source = source.transform, VisualScale = visual.localScale });
                }
            }
            return targets.OrderBy(target => target.AssetPath, StringComparer.Ordinal).ToList();
        }

        private static bool NeedsGlb(string assetPath) =>
            !string.IsNullOrEmpty(assetPath) && !assetPath.EndsWith(".glb", StringComparison.OrdinalIgnoreCase);

        private static void ExportOne(Target target, string path)
        {
            var name = Path.GetFileNameWithoutExtension(target.AssetPath);
            var model = target.Source.root.gameObject;
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject instance = null;
            Transform node = null;
            try
            {
                instance = PrefabUtility.InstantiatePrefab(model, scene) as GameObject;
                if (!instance) throw new InvalidOperationException("Não foi possível instanciar a origem.");
                node = FollowChildPath(instance.transform, target.Source);
                if ((node.localScale - target.VisualScale).magnitude > 1e-3f)
                    throw new InvalidOperationException("Escala do visual no prefab difere da origem FBX; o GLB não representaria o visual.");
                // Sem SetParent: nó de instância de prefab não pode ser reparentado; o root exporta o TRS local (escala mantida).
                node.name = name;
                node.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                WriteAtomically(path, stream => StudioProofExporter.WritePropGlb(node.gameObject, stream, name));
            }
            finally
            {
                if (instance) UnityEngine.Object.DestroyImmediate(instance);
                if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        // Mesmo caminho de índices do nó de origem, a partir do root do modelo instanciado.
        private static Transform FollowChildPath(Transform instanceRoot, Transform assetNode)
        {
            var root = assetNode.root;
            var indices = new List<int>();
            for (var current = assetNode; current != root; current = current.parent) indices.Insert(0, current.GetSiblingIndex());
            var node = instanceRoot;
            foreach (var index in indices) node = node.GetChild(index);
            return node;
        }

        private static void WriteAtomically(string path, Action<Stream> write)
        {
            var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = File.Create(temporaryPath)) write(stream);
                if (File.Exists(path)) File.Replace(temporaryPath, path, null);
                else File.Move(temporaryPath, path);
            }
            finally
            {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }
        }
    }
}
