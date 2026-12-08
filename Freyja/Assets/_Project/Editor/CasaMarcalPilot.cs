using Freyja.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Freyja.Editor
{
    public static class CasaMarcalPilot
    {
        public const string ModularName = "Casa_Marcal_173";
        public const string LotPath = "Island023/Construções — 12 casas e 5 serviços/B1";
        public const string ModularNavigation = "Assets/_Project/Data/CasaMarcal173/Navegacao.asset";

        // Porta nova 0,5 m à frente da anterior; os pontos de chegada avançam além dos degraus.
        private static readonly Quaternion Facing = Quaternion.Euler(0f, 345f, 0f);
        private static readonly (string path, Vector3 delta)[] Moves =
        {
            (LotPath + "/Door023", Facing * new Vector3(0f, .32f, -.5f)),
            ("Waypoints da ilha/Acessos/B1", Facing * new Vector3(0f, 0f, -.9f)),
            ("Waypoints da ilha/Pontos de locais/Ponto - front_B1", Facing * new Vector3(0f, 0f, -.9f)),
            // A janela acesa passa para a janela térrea da direita.
            ("Luzes noturnas da vila/B1 — Luz da casa",
                new Vector3(-28.45f, 3.92f, -28.66f) + Facing * new Vector3(4.5f, 1.4f, .12f)
                - new Vector3(-24.16f, 5.31f, -25.90f))
        };

        [MenuItem("Freyja/Piloto Casa Marçal/Ativar casa modular")]
        private static void UseModular() => SetModular(true);

        [MenuItem("Freyja/Piloto Casa Marçal/Restaurar casa anterior")]
        private static void RestoreOriginal() => SetModular(false);

        [MenuItem("Freyja/Piloto Casa Marçal/Abrir porta")]
        private static void OpenDoor() => SetDoorOpen(true);

        [MenuItem("Freyja/Piloto Casa Marçal/Fechar porta")]
        private static void CloseDoor() => SetDoorOpen(false);

        public static void SetDoorOpen(bool open)
        {
            Transform leaf = CaisModularPilot.Find("Island023/" + ModularName + "/Entrada/folha_porta_azul_01");
            if (!Application.isPlaying)
                Undo.RecordObject(leaf, "Porta da Casa Marçal");
            leaf.localRotation = Quaternion.Euler(0f, open ? -95f : 0f, 0f);
            if (!Application.isPlaying)
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(leaf);
                EditorSceneManager.MarkSceneDirty(leaf.gameObject.scene);
            }
        }

        public static void SetModular(bool useModular)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != CaisModularPilot.ScenePath || Application.isPlaying)
                throw new System.InvalidOperationException("Abra Ilha_Principal fora do Play Mode.");

            Transform modular = CaisModularPilot.Find("Island023").Find(ModularName);
            var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(
                useModular ? ModularNavigation : ArmazemModularPilot.ModularNavigation);
            if (!modular || !data)
                throw new System.InvalidOperationException("Montagem ou navegação da casa ausente.");
            if (modular.gameObject.activeSelf == useModular)
                return;

            foreach (var (path, delta) in Moves)
            {
                Transform target = CaisModularPilot.Find(path);
                Undo.RecordObject(target, "Alternar piloto da casa");
                target.position += useModular ? delta : -delta;
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            }

            Transform lot = CaisModularPilot.Find(LotPath);
            Toggle(lot.Find("B1_Tripo_Interior").gameObject, !useModular);
            var box = lot.GetComponent<BoxCollider>();
            Undo.RecordObject(box, "Alternar piloto da casa");
            box.enabled = !useModular;
            PrefabUtility.RecordPrefabInstancePropertyModifications(box);
            Toggle(modular.gameObject, useModular);

            // A janela acesa cobre o vão novo, maior que o da casa anterior.
            Transform glow = CaisModularPilot.Find("Luzes noturnas da vila/B1 — Luz da casa");
            Undo.RecordObject(glow, "Alternar piloto da casa");
            glow.localScale = useModular ? new Vector3(1.3f, 1.12f, 1f) : Vector3.one;

            var network = new SerializedObject(
                CaisModularPilot.Find("Waypoints da ilha").GetComponent<IslandWaypointNetwork>());
            network.FindProperty("navigation").objectReferenceValue = data;
            network.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static void Toggle(GameObject target, bool active)
        {
            Undo.RecordObject(target, "Alternar piloto da casa");
            target.SetActive(active);
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }
    }
}
