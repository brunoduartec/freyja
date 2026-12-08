using Freyja.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Freyja.Editor
{
    public static class ArmazemModularPilot
    {
        public const string ModularName = "Armazem_Modular_172";
        public const string OriginalPath =
            "Island023/Construções — 12 casas e 5 serviços/Armazém do cais (apoio em terra)";
        public const string ModularNavigation = "Assets/_Project/Data/ArmazemModular172/Navegacao.asset";

        private const string ArturPath = "Elenco da ilha 045/Artur Marçal";
        private static readonly Vector3 ArturDelta = new Vector3(0f, 0f, -1.5f);

        [MenuItem("Freyja/Piloto Armazém/Ativar armazém modular")]
        private static void UseModular() => SetModular(true);

        [MenuItem("Freyja/Piloto Armazém/Restaurar armazém anterior")]
        private static void RestoreOriginal() => SetModular(false);

        [MenuItem("Freyja/Piloto Armazém/Abrir portões")]
        private static void OpenDoors() => SetDoorsOpen(true);

        [MenuItem("Freyja/Piloto Armazém/Fechar portões")]
        private static void CloseDoors() => SetDoorsOpen(false);

        public static void SetDoorsOpen(bool open)
        {
            Transform doors = CaisModularPilot.Find("Island023/" + ModularName + "/Portas");
            // Ordem do layout: sul esquerda e direita, norte esquerda e direita (yaw Unity).
            var leaves = new[]
            {
                ("portao_carga_e_01", 0f, -95f), ("portao_carga_d_01", 0f, 95f),
                ("portao_carga_e_02", 180f, 85f), ("portao_carga_d_02", 180f, 275f)
            };
            foreach (var (name, closedYaw, openYaw) in leaves)
            {
                Transform leaf = doors.Find(name);
                if (!Application.isPlaying)
                    Undo.RecordObject(leaf, "Portões do armazém");
                leaf.localRotation = Quaternion.Euler(0f, open ? openYaw : closedYaw, 0f);
                if (!Application.isPlaying)
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(leaf);
                    EditorSceneManager.MarkSceneDirty(leaf.gameObject.scene);
                }
            }
        }

        public static void SetModular(bool useModular)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != CaisModularPilot.ScenePath || Application.isPlaying)
                throw new System.InvalidOperationException("Abra Ilha_Principal fora do Play Mode.");

            Transform island = CaisModularPilot.Find("Island023");
            Transform modular = island.Find(ModularName);
            var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(
                useModular ? ModularNavigation : CaisModularPilot.ModularNavigation);
            if (!modular || !data)
                throw new System.InvalidOperationException("Montagem ou navegação do armazém ausente.");

            if (modular.gameObject.activeSelf != useModular)
            {
                // Artur fica do lado de fora: a posição anterior cai dentro da planta maior.
                Transform artur = island.Find(ArturPath);
                Undo.RecordObject(artur, "Alternar piloto do armazém");
                artur.position += useModular ? ArturDelta : -ArturDelta;
                PrefabUtility.RecordPrefabInstancePropertyModifications(artur);
            }

            Toggle(CaisModularPilot.Find(OriginalPath).gameObject, !useModular);
            Toggle(modular.gameObject, useModular);

            var network = new SerializedObject(
                CaisModularPilot.Find("Waypoints da ilha").GetComponent<IslandWaypointNetwork>());
            network.FindProperty("navigation").objectReferenceValue = data;
            network.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static void Toggle(GameObject target, bool active)
        {
            Undo.RecordObject(target, "Alternar piloto do armazém");
            target.SetActive(active);
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }
    }
}
