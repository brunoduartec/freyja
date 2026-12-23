using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Freyja.Audio;
using UnityEditor;
using UnityEngine;

namespace Freyja.EditorTools.Audio
{
    /// <summary>
    /// Monta a biblioteca de áudio a partir de Assets/_Project/Audio (spec 228) e ajusta a importação:
    /// loops longos em streaming, sons curtos descomprimidos ao carregar.
    /// </summary>
    internal static class FreyjaAudioLibraryBuilder
    {
        private const string AudioRoot = "Assets/_Project/Audio";
        private const string LibraryPath = "Assets/_Project/Resources/Audio/FreyjaAudioLibrary.asset";
        private static readonly string[] Folders = { "Musica", "Ambiente", "Interface", "Itens", "Eventos", "Passos" };
        private static readonly Regex Variant = new(@"_\d+$");

        [MenuItem("Freyja/Áudio/Atualizar biblioteca")]
        public static void Build()
        {
            var groups = new SortedDictionary<string, List<AudioClip>>(System.StringComparer.Ordinal);
            foreach (string folder in Folders)
            {
                string path = $"{AudioRoot}/{folder}";
                if (!AssetDatabase.IsValidFolder(path)) continue;
                foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { path }))
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    ConfigureImport(assetPath, folder);
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
                    if (clip == null) continue;
                    string name = Path.GetFileNameWithoutExtension(assetPath);
                    string key = Variant.Replace(name, string.Empty);
                    if (!groups.TryGetValue(key, out List<AudioClip> list)) groups[key] = list = new List<AudioClip>();
                    list.Add(clip);
                    // A variação também responde pelo nome completo.
                    if (key != name) groups[name] = new List<AudioClip> { clip };
                }
            }

            var library = AssetDatabase.LoadAssetAtPath<FreyjaAudioLibrary>(LibraryPath);
            if (library == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath)!);
                library = ScriptableObject.CreateInstance<FreyjaAudioLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }
            library.SetEntries(groups.Select(pair => new FreyjaAudioLibrary.Entry
            {
                key = pair.Key,
                clips = pair.Value.OrderBy(clip => clip.name).ToArray()
            }).ToList());
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log($"Biblioteca de áudio: {groups.Count} chaves em {LibraryPath}.");
        }

        private static void ConfigureImport(string assetPath, string folder)
        {
            if (AssetImporter.GetAtPath(assetPath) is not AudioImporter importer) return;
            bool longForm = folder is "Musica" or "Ambiente";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            bool streamed = longForm && clip != null && clip.length > 15f;
            var settings = importer.defaultSampleSettings;
            AudioClipLoadType loadType = streamed ? AudioClipLoadType.Streaming :
                longForm ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            AudioCompressionFormat format = streamed || longForm ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            float quality = streamed ? 0.6f : 0.7f;
            if (settings.loadType == loadType && settings.compressionFormat == format &&
                Mathf.Approximately(settings.quality, quality) && importer.loadInBackground == streamed) return;
            settings.loadType = loadType;
            settings.compressionFormat = format;
            settings.quality = quality;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = streamed;
            importer.SaveAndReimport();
        }
    }
}
