using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Editor
{
    /// <summary>
    /// Spec 150 (T003): relatório de altura de raiz dos clips UAL1/UAL2. Grava
    /// Tools/FreyjaStudioProof/validacao-manual/altura-raiz-ual.json e .md; retorno JSON mínimo (status/processed/errors).
    /// </summary>
    public static class StudioClipHeightReport
    {
        private static readonly string[] SourceFbxNames = { "UAL1_Standard", "UAL2_Standard" };
        private const string PreviewMarker = "__preview__";

        [Serializable] internal sealed class Row
        {
            public string library, clip, classification, warning;
            public float rootStart, rootEnd, hipsStart, hipsEnd, lossMeters;
        }

        [Serializable] internal sealed class ReportFile
        {
            public int schemaVersion = 1;
            public Row[] clips;
        }

        [Serializable] internal sealed class RunResult
        {
            public string status;
            public int processed;
            public string[] errors;
        }

        [MenuItem("Freyja/Studio Proof/Relatório de altura de raiz")]
        public static void RunFromMenu()
        {
            Debug.Log("Relatório de altura de raiz: " + Run());
        }

        /// <summary>Mede os clips UAL1/UAL2 e grava o relatório. Retorna um JSON mínimo com status, processed e errors.</summary>
        public static string Run()
        {
            var rows = new List<Row>();
            var errors = new List<string>();
            try
            {
                foreach (var name in SourceFbxNames)
                {
                    var path = FindFbx(name);
                    if (path == null) { errors.Add("FBX não encontrado: " + name); continue; }
                    foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>())
                    {
                        if (clip.name.Contains(PreviewMarker)) continue;
                        try
                        {
                            var measure = StudioClipHeightProbe.Measure(clip);
                            if (!measure.hasRootCurve) continue;
                            var verdict = StudioRootHeightClassifier.Classify(measure.rootStart, measure.rootEnd, measure.hipsStart, measure.hipsEnd, clip.name);
                            rows.Add(new Row
                            {
                                library = name.StartsWith("UAL1") ? "UAL1" : "UAL2", clip = clip.name,
                                rootStart = measure.rootStart, rootEnd = measure.rootEnd,
                                hipsStart = measure.hipsStart, hipsEnd = measure.hipsEnd,
                                lossMeters = verdict.lossMeters, classification = verdict.classification, warning = verdict.warning,
                            });
                        }
                        catch (Exception ex) { errors.Add(name + "/" + clip.name + ": " + ex.Message); }
                    }
                }

                rows = rows.OrderBy(row => row.library, StringComparer.Ordinal).ThenBy(row => row.clip, StringComparer.Ordinal).ToList();
                var outputDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tools/FreyjaStudioProof/validacao-manual"));
                Directory.CreateDirectory(outputDir);
                var file = new ReportFile { clips = rows.ToArray() };
                File.WriteAllText(Path.Combine(outputDir, "altura-raiz-ual.json"), JsonUtility.ToJson(file, true) + "\n");
                File.WriteAllText(Path.Combine(outputDir, "altura-raiz-ual.md"), Markdown(rows));
            }
            catch (Exception ex) { errors.Add(ex.Message); }

            return JsonUtility.ToJson(new RunResult
            {
                status = errors.Count == 0 ? "ok" : "failed",
                processed = rows.Count,
                errors = errors.ToArray(),
            });
        }

        private static string FindFbx(string fileName)
        {
            foreach (var guid in AssetDatabase.FindAssets(fileName + " t:Model"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == fileName && path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) return path;
            }
            return null;
        }

        private static string Markdown(IReadOnlyList<Row> rows)
        {
            var text = new StringBuilder();
            text.AppendLine("# Altura de raiz nos clips UAL1/UAL2");
            text.AppendLine();
            text.AppendLine("Gerado por `StudioClipHeightReport` (Freyja/Studio Proof). Quadril medido com `applyRootMotion = false` no personagem de referência; raiz pela curva RootT.y do clip. Regra: variação de raiz > 4 cm e quadril acompanha menos de 50% = perde altura (arco se o nome for de salto, rolamento, dash, ninja ou leap).");
            text.AppendLine();
            text.AppendLine("| Biblioteca | Clip | Raiz início→fim (m) | Quadril início→fim (m) | Perda (cm) | Classe |");
            text.AppendLine("|---|---|---|---|---|---|");
            foreach (var row in rows)
            {
                text.AppendLine($"| {row.library} | {row.clip.Replace("|", "\\|")} | {Metric(row.rootStart)}→{Metric(row.rootEnd)} | {Metric(row.hipsStart)}→{Metric(row.hipsEnd)} | {(row.lossMeters * 100f).ToString("0", CultureInfo.InvariantCulture)} | {row.classification} |");
            }
            return text.ToString();
        }

        private static string Metric(float meters) => meters.ToString("0.000", CultureInfo.InvariantCulture).Replace('.', ',');
    }
}
