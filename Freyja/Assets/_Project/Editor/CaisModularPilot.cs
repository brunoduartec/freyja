using System.Linq;
using Freyja.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Freyja.Editor
{
    public static class CaisModularPilot
    {
        public const string ScenePath = "Assets/_Project/Scenes/Ilha_Principal.unity";
        public const string ModularName = "Cais_Modular_171";
        public const string ModularNavigation = "Assets/_Project/Data/CaisModular171/Navegacao.asset";
        private const string OriginalNavigation = "Assets/_Project/Data/IlhaWaypointNavigation.asset";

        private static readonly string[] OriginalParts =
        {
            "11 — Cais, píer e galpão Tripo", "Colisão do convés", "Colisão do galpão", "Passagem lateral",
            "Passagem do convés", "Apoio da junção do píer", "Apoio oeste do píer"
        };

        // Deslocamento de cada objeto entre o cais atual e o modular.
        private static readonly (string path, Vector3 delta)[] Moves =
        {
            ("Smart Object - Pier Fishing", new Vector3(0f, 0f, 3.50f)),
            ("Waypoints da ilha/Ponto de pesca - Cais", new Vector3(0f, 0f, 3.50f)),
            ("Waypoints da ilha/Destinos principais/Píer — convés", new Vector3(0f, 0f, 3.50f)),
            ("Barco do pescador", new Vector3(-4.25f, 0f, -3.25f)),
            ("Bote dos visitantes", new Vector3(1.65f, 0f, 0.80f)),
            ("Luzes noturnas da vila/Lampião do percurso 1", new Vector3(4.45f, 0f, 1.95f)),
            ("Island023/Spawn023", new Vector3(-1.26f, 0f, 0f)),
            ("Cais Session/Aviso de embarque", new Vector3(0f, 0f, 0.80f)),
            ("Cais Session/Atril do aviso", new Vector3(0f, 0f, 0.80f))
        };

        [MenuItem("Freyja/Piloto Cais/Ativar cais modular")]
        private static void UseModular() => SetModular(true);

        [MenuItem("Freyja/Piloto Cais/Restaurar cais anterior")]
        private static void RestoreOriginal() => SetModular(false);

        [MenuItem("Freyja/Piloto Cais/Abrir porta do galpão")]
        private static void OpenDoor() => SetDoorOpen(true);

        [MenuItem("Freyja/Piloto Cais/Fechar porta do galpão")]
        private static void CloseDoor() => SetDoorOpen(false);

        public static void SetDoorOpen(bool open)
        {
            string group = "Island023/Cais e píer/" + ModularName + "/Galpão/";
            foreach (var (name, openYaw) in new[] { ("galpao_folha_azul_e_01", 98f), ("galpao_folha_azul_d_01", 262f) })
            {
                Transform leaf = Find(group + name);
                if (!Application.isPlaying)
                    Undo.RecordObject(leaf, "Porta do galpão");
                leaf.localRotation = Quaternion.Euler(0f, open ? openYaw : 180f, 0f);
                if (!Application.isPlaying)
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(leaf);
                    EditorSceneManager.MarkSceneDirty(leaf.gameObject.scene);
                }
            }
        }

        public static Transform Find(string path)
        {
            string[] names = path.Split('/');
            Transform current = SceneManager.GetActiveScene().GetRootGameObjects()
                .Single(root => root.name == names[0]).transform;
            foreach (string name in names.Skip(1))
                current = current.Find(name) ?? throw new System.InvalidOperationException("Ausente: " + path);
            return current;
        }

        public static void SetModular(bool useModular)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || Application.isPlaying)
                throw new System.InvalidOperationException("Abra Ilha_Principal fora do Play Mode.");

            Transform pier = Find("Island023/Cais e píer");
            Transform modular = pier.Find(ModularName);
            var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(useModular ? ModularNavigation : OriginalNavigation);
            if (!modular || !data)
                throw new System.InvalidOperationException("Montagem ou navegação do piloto do cais ausente.");
            if (modular.gameObject.activeSelf == useModular)
                return;

            foreach (var (path, delta) in Moves)
            {
                Transform target = Find(path);
                Undo.RecordObject(target, "Alternar piloto do cais");
                target.position += useModular ? delta : -delta;
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            }

            foreach (string name in OriginalParts)
                Toggle(pier.Find(name).gameObject, !useModular);
            Toggle(modular.gameObject, useModular);

            var network = new SerializedObject(Find("Waypoints da ilha").GetComponent<IslandWaypointNetwork>());
            network.FindProperty("navigation").objectReferenceValue = data;
            network.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static void Toggle(GameObject target, bool active)
        {
            Undo.RecordObject(target, "Alternar piloto do cais");
            target.SetActive(active);
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }
    }
}
