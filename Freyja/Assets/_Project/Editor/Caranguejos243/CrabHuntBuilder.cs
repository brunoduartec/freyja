using System.Collections.Generic;
using System.Linq;
using Freyja.EditorTools.Audio;
using Freyja.NpcScheduling.Unity;
using Freyja.Prototype;
using Freyja.SmartObjects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Freyja.EditorTools
{
    /// <summary>
    /// Monta os assets da missão dos caranguejos (spec 243): materiais, prefabs, ajustes, ponto na praia e exceção de
    /// rotina na cena. Pode rodar de novo: atualiza o que já existe e preserva os ajustes feitos à mão.
    /// </summary>
    internal static class CrabHuntBuilder
    {
        private const string Props = "Assets/_Project/Art/Props/Caranguejos243/";
        private const string CrabModel = "Assets/_Project/Art/Animals/Caranguejo/Caranguejo.fbx";
        private const string Interface = "Assets/_Project/Resources/IslandUI/";
        private const string SettingsPath = "Assets/_Project/Resources/CrabHunt.asset";
        private const string Workplaces = "Assets/_Project/Resources/IslandWorkplaces.prefab";
        private const string Override = "Assets/_Project/NpcScheduling/Data/overrides/world_caranguejos_tomas.json";
        private const string Island = "Assets/_Project/Scenes/Ilha_Principal.unity";
        // Areia seca no meio do trecho por onde os caranguejos andam.
        private static readonly Vector3 Shore = new Vector3(418f, 0f, -37f);
        // Medido na malha de Tomás: a aba pousa na altura da testa, um pouco para trás.
        private static readonly Vector3 HatOnModel = new Vector3(.002f, 1.165f, -.005f);
        private const float HatTilt = -6f;

        [MenuItem("Freyja/Caranguejos/Montar")]
        public static void Build()
        {
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.OpenScene(Island);
            foreach (string picture in new[] { "InventoryHat", "CrabCounter", "PlantaDosMineiros" }) ConfigurePicture(picture);
            GameObject hat = BuildHat();
            BuildCrabs();
            BuildSettings(hat);
            BuildWorkplace();
            if (AddOverride())
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
            FreyjaAudioLibraryBuilder.Build();
            Debug.Log("CARANGUEJOS_OK");
        }

        private static void ConfigurePicture(string name)
        {
            // As mesmas escolhas dos outros ícones do inventário, que o IMGUI lê em memória.
            var model = (TextureImporter)AssetImporter.GetAtPath(Interface + "InventoryFloat.png");
            var importer = (TextureImporter)AssetImporter.GetAtPath(Interface + name + ".png");
            var choices = new TextureImporterSettings();
            model.ReadTextureSettings(choices);
            importer.SetTextureSettings(choices);
            importer.isReadable = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }

        private static Material Matte(string path, Texture texture)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.mainTexture = texture;
            material.SetFloat("_Glossiness", .05f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject BuildHat()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Props + "Chapeu_Paleta.png");
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            Material straw = Matte(Props + "Chapeu_Palha.mat", AssetDatabase.LoadAssetAtPath<Texture2D>(Props + "Chapeu_Paleta.png"));
            var root = new GameObject("Chapeu_Palha");
            Model(Props + "Chapeu_Palha.fbx", root.transform, straw);
            return Save(root, Props + "Chapeu_Palha.prefab");
        }

        private static void BuildCrabs()
        {
            TerrainLayer sand = Terrain.activeTerrain.terrainData.terrainLayers.First(layer => layer != null && layer.name.Contains("Sand"));
            Material mound = Matte(Props + "Monte_Areia.mat", sand.diffuseTexture);
            // Areia revolvida é mais úmida: na cor da praia o monte some na câmera do jogo.
            mound.color = new Color(.66f, .53f, .4f);

            var root = new GameObject("Caranguejo");
            var crab = root.AddComponent<ShoreCrab>();
            var body = new GameObject("Corpo").transform;
            body.SetParent(root.transform, false);
            GameObject model = Model(CrabModel, body, null);
            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.applyRootMotion = false;
            AnimationClip walk = AssetDatabase.LoadAllAssetsAtPath(CrabModel).OfType<AnimationClip>()
                .First(clip => !clip.name.StartsWith("__preview"));
            var pile = new GameObject("Monte de areia").transform;
            pile.SetParent(root.transform, false);
            GameObject heap = Model(Props + "Monte_Areia.fbx", pile, mound);
            var data = new SerializedObject(crab);
            data.FindProperty("body").objectReferenceValue = body;
            data.FindProperty("animator").objectReferenceValue = animator;
            data.FindProperty("walk").objectReferenceValue = walk;
            data.FindProperty("mound").objectReferenceValue = pile;
            data.FindProperty("clipSide").floatValue = WalkingSide(model, walk);
            data.ApplyModifiedPropertiesWithoutUndo();
            GameObject prefab = Save(root, Props + "Caranguejo_Costa.prefab");

            const string path = "Assets/_Project/Resources/Animals/IslandCrabs.prefab";
            var colony = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            GameObject group = colony != null ? PrefabUtility.LoadPrefabContents(path) : new GameObject("IslandCrabs", typeof(CrabColony));
            var settings = new SerializedObject(group.GetComponent<CrabColony>());
            settings.FindProperty("crab").objectReferenceValue = prefab.GetComponent<ShoreCrab>();
            settings.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(group, path);
            if (colony != null) PrefabUtility.UnloadPrefabContents(group);
            else Object.DestroyImmediate(group);
        }

        // As patas apoiadas correm para o lado contrário ao da caminhada.
        private static float WalkingSide(GameObject model, AnimationClip walk)
        {
            GameObject copy = Object.Instantiate(model);
            copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            const int steps = 32;
            Transform[] tips = copy.GetComponentsInChildren<Transform>().Where(bone => bone.childCount == 0 && bone.GetComponent<Renderer>() == null).ToArray();
            var path = new Vector3[tips.Length, steps + 1];
            for (int step = 0; step <= steps; step++)
            {
                walk.SampleAnimation(copy, walk.length * step / steps);
                for (int i = 0; i < tips.Length; i++) path[i, step] = tips[i].position;
            }
            float drift = 0f;
            for (int i = 0; i < tips.Length; i++)
            {
                float lowest = Enumerable.Range(0, steps + 1).Min(step => path[i, step].y);
                for (int step = 0; step < steps; step++)
                    if (path[i, step].y < lowest + .004f && path[i, step + 1].y < lowest + .004f)
                        drift += path[i, step + 1].x - path[i, step].x;
            }
            Object.DestroyImmediate(copy);
            Debug.Log($"Caranguejo: patas apoiadas correm {drift:F3} m em X somadas ({tips.Length} pontas).");
            return drift > 0f ? -1f : 1f;
        }

        private static GameObject Model(string path, Transform parent, Material material)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            model.transform.SetParent(parent, false);
            if (material != null)
                foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
                    part.sharedMaterials = Enumerable.Repeat(material, part.sharedMaterials.Length).ToArray();
            return model;
        }

        private static GameObject Save(GameObject root, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static NpcActivityController Boy => Object.FindObjectsByType<NpcActivityController>(FindObjectsInactive.Include,
            FindObjectsSortMode.None).Single(npc => npc.name == CrabHunt.Boy);

        private static void BuildSettings(GameObject hat)
        {
            var settings = AssetDatabase.LoadAssetAtPath<CrabHuntSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<CrabHuntSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            Transform boy = Boy.transform;
            Transform head = boy.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
            var data = new SerializedObject(settings);
            data.FindProperty("hat").objectReferenceValue = hat;
            data.FindProperty("hatPosition").vector3Value = head.InverseTransformPoint(boy.TransformPoint(HatOnModel));
            data.FindProperty("hatAngles").vector3Value =
                (Quaternion.Inverse(head.rotation) * boy.rotation * Quaternion.Euler(HatTilt, 0f, 0f)).eulerAngles;
            data.FindProperty("hatScale").vector3Value = Vector3.one * (boy.lossyScale.x / head.lossyScale.x);
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildWorkplace()
        {
            var place = Resources.Load<CrabHuntSettings>("CrabHunt").Place;
            NavMesh.AddNavMeshData((NavMeshData)new SerializedObject(Object.FindFirstObjectByType<IslandWaypointNetwork>())
                .FindProperty("navigation").objectReferenceValue);
            Vector3 spot = Shore;
            spot.y = Terrain.activeTerrain.SampleHeight(spot) + Terrain.activeTerrain.transform.position.y;
            if (!NavMesh.SamplePosition(spot, out NavMeshHit shore, 1f, NavMesh.AllAreas)) throw new System.InvalidOperationException("Praia fora da navegação.");
            ReportRoute("escola", Boy.transform.position, shore.position);

            GameObject root = PrefabUtility.LoadPrefabContents(Workplaces);
            Transform point = root.transform.Find(place);
            if (point == null)
            {
                // O ponto do lagarto já tem a mesma atividade; só muda de lugar e de nome.
                Transform model = root.transform.Find("vida_lagarto");
                point = Object.Instantiate(model, root.transform);
                point.name = place;
                var data = new SerializedObject(point.GetComponent<SmartObject>());
                data.FindProperty("objectId").stringValue = place;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            InteractionSlot slot = point.GetComponent<SmartObject>().Slots[0];
            point.position += shore.position - slot.Approach.position;
            PrefabUtility.SaveAsPrefabAsset(root, Workplaces);
            Debug.Log($"Ponto {place}: {slot.SlotId}, {string.Join(",", slot.ActivityIds)}, aproximação {slot.Approach.position}, pose {slot.Pose.position}");
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void ReportRoute(string from, Vector3 start, Vector3 end)
        {
            var path = new NavMeshPath();
            NavMesh.SamplePosition(start, out NavMeshHit hit, 2f, NavMesh.AllAreas);
            NavMesh.CalculatePath(hit.position, end, NavMesh.AllAreas, path);
            float length = 0f;
            for (int i = 1; i < path.corners.Length; i++) length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            Debug.Log($"Rota {from} → praia: {path.status}, {length:F0} m.");
            foreach (PassagemMina gate in Object.FindObjectsByType<PassagemMina>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Debug.Log($"Passagem {gate.name}: {gate.transform.position}, ativa {gate.isActiveAndEnabled}");
        }

        /// <returns>Verdadeiro se a cena mudou.</returns>
        private static bool AddOverride()
        {
            var exception = AssetDatabase.LoadAssetAtPath<TextAsset>(Override);
            var provider = new SerializedObject(Boy).FindProperty("dataProvider").objectReferenceValue;
            var data = new SerializedObject(provider);
            SerializedProperty list = data.FindProperty("overrides");
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == exception) return false;
            list.InsertArrayElementAtIndex(list.arraySize);
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = exception;
            data.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }
    }
}
