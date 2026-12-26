using System.IO;
using System.Linq;
using Freyja.EditorTools.Audio;
using UnityEditor;
using UnityEngine;

namespace Freyja.EditorTools
{
    /// <summary>Importa os objetos, ícones e sons das missões da campanha (spec 243). Pode rodar de novo.</summary>
    internal static class MissionPropsBuilder
    {
        private const string Props = "Assets/_Project/Resources/Missions/";
        private const string Interface = "Assets/_Project/Resources/IslandUI/";

        [MenuItem("Freyja/Missões/Montar objetos")]
        public static string Build()
        {
            var texture = (TextureImporter)AssetImporter.GetAtPath(Props + "Missoes243_Paleta.png");
            texture.filterMode = FilterMode.Point;
            texture.mipmapEnabled = false;
            texture.npotScale = TextureImporterNPOTScale.None;
            texture.textureCompression = TextureImporterCompression.Uncompressed;
            texture.SaveAndReimport();

            const string path = Props + "Missoes243.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find("Standard")), path);
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Props + "Missoes243_Paleta.png");
            material.SetFloat("_Glossiness", .05f);
            // Deixa no jogo a variante que brilha: chamas, marcadores e faíscas.
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(material);
            const string bright = Props + "Missoes243_Brilho.mat";
            var glow = AssetDatabase.LoadAssetAtPath<Material>(bright);
            if (glow == null) AssetDatabase.CreateAsset(glow = new Material(material), bright);
            glow.CopyPropertiesFromMaterial(material);
            glow.EnableKeyword("_EMISSION");
            glow.SetTexture("_EmissionMap", material.mainTexture);
            glow.SetColor("_EmissionColor", Color.white * .75f);
            EditorUtility.SetDirty(glow);

            int models = 0;
            foreach (string file in Directory.GetFiles(Props, "*.fbx"))
            {
                var model = (ModelImporter)AssetImporter.GetAtPath(file);
                if (model.materialImportMode == ModelImporterMaterialImportMode.None && !model.importAnimation) continue;
                model.materialImportMode = ModelImporterMaterialImportMode.None;
                model.animationType = ModelImporterAnimationType.None;
                model.importAnimation = model.importCameras = model.importLights = false;
                model.SaveAndReimport();
                models++;
            }

            // As mesmas escolhas dos outros ícones do inventário, que o IMGUI lê em memória.
            var choices = new TextureImporterSettings();
            ((TextureImporter)AssetImporter.GetAtPath(Interface + "InventoryFloat.png")).ReadTextureSettings(choices);
            int icons = 0;
            foreach (string file in Directory.GetFiles(Interface, "Item_*.png"))
            {
                var picture = (TextureImporter)AssetImporter.GetAtPath(file);
                if (picture.isReadable && !picture.mipmapEnabled && picture.textureCompression == TextureImporterCompression.Uncompressed) continue;
                picture.SetTextureSettings(choices);
                picture.isReadable = true;
                picture.mipmapEnabled = false;
                picture.npotScale = TextureImporterNPOTScale.None;
                picture.textureCompression = TextureImporterCompression.Uncompressed;
                picture.SaveAndReimport();
                icons++;
            }
            AssetDatabase.SaveAssets();
            FreyjaAudioLibraryBuilder.Build();
            return $"{models} modelos, {icons} ícones";
        }
    }
}
