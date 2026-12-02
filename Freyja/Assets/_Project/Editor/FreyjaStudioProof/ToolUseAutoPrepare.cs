using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Editor
{
    /// <summary>
    /// Mantém o Studio em dia com as pastas fixas de ferramentas: tudo que entrar em
    /// Art/Props/Tools ou Art/Animations/Tools é preparado (GLB de prévia com Ivo) sem seleção manual.
    /// </summary>
    internal sealed class ToolUseAutoPrepare : AssetPostprocessor
    {
        private static bool scheduled;

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (Application.isBatchMode) return;
            if (imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(IsToolPath)) Schedule();
        }

        private static bool IsToolPath(string path) =>
            path.StartsWith(StudioProofSourceCatalog.DefaultPropsFolder + "/", StringComparison.Ordinal) ||
            path.StartsWith(StudioProofSourceCatalog.DefaultAnimationsFolder + "/", StringComparison.Ordinal);

        private static void Schedule()
        {
            if (scheduled) return;
            scheduled = true;
            EditorApplication.delayCall += () =>
            {
                scheduled = false;
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
                try { PrepareAll(); }
                catch (Exception ex) { Debug.LogWarning("Freyja Studio: preparação automática das ferramentas falhou: " + ex.Message); }
            };
        }

        /// <summary>Prepara Ivo, todas as animações e todos os props das pastas fixas que ainda não estão prontos.</summary>
        [MenuItem("Freyja/Studio/Preparar ferramentas para o Studio")]
        internal static int PrepareAll() => Prepare(onlyMissing: true);

        [MenuItem("Freyja/Studio/Repreparar todas as ferramentas")]
        internal static int RepareEverything() => Prepare(onlyMissing: false);

        private static int Prepare(bool onlyMissing)
        {
            var folders = StudioProofSourceCatalog.LoadFolders();
            var discovered = StudioProofSourceCatalog.Discover(folders);
            var published = ReadPublishedReady();
            // Spec 130: animações de outros pacotes só são preparadas pelo lote do Studio, não pelo preparo automático das ferramentas.
            var pending = discovered.Where(item => (item.type != "animation" || item.path.StartsWith(StudioProofSourceCatalog.DefaultAnimationsFolder + "/", StringComparison.Ordinal)) &&
                (!onlyMissing || !published.Contains(item.type + "|" + item.id))).ToList();
            if (pending.Count == 0)
            {
                StudioProofExporter.RefreshPublishedSourceCatalog();
                return 0;
            }
            var result = StudioProofExporter.PrepareSelectedSources(pending);
            var failed = result.Where(item => item.status != "ready").ToList();
            foreach (var item in failed) Debug.LogWarning($"Freyja Studio: {item.name} não foi preparado: {item.diagnostic}");
            Debug.Log($"Freyja Studio: {result.Count - failed.Count} ferramenta(s) preparada(s) para o Studio.");
            return result.Count - failed.Count;
        }

        private static System.Collections.Generic.HashSet<string> ReadPublishedReady()
        {
            var set = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            try
            {
                var path = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../Tools/FreyjaStudioProof/previews/source-catalog.json"));
                if (!System.IO.File.Exists(path)) return set;
                var manifest = JsonUtility.FromJson<StudioProofSourceCatalog.Manifest>(System.IO.File.ReadAllText(path));
                var ivo = AssetDatabase.AssetPathToGUID(StudioProofSourceCatalog.DefaultModelsFolder + "/IvoBatista.prefab");
                foreach (var item in manifest?.items ?? Array.Empty<StudioProofSourceCatalog.Item>())
                {
                    if (item.status != "ready") continue;
                    // Animações preparadas para outro personagem precisam ser refeitas com Ivo.
                    if (item.type == "animation" && item.character?.guid != ivo) continue;
                    set.Add(item.type + "|" + item.id);
                }
            }
            catch (Exception ex) { Debug.LogWarning("Freyja Studio: catálogo publicado ilegível: " + ex.Message); }
            return set;
        }
    }
}
