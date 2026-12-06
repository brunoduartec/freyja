using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.Editor
{
    public static class B2ModularPilot
    {
        public const string ScenePath = "Assets/_Project/Scenes/Ilha_Principal.unity";
        public const string OriginalName = "B2_Tripo_Interior";
        public const string ModularName = "B2_Modular_158";
        public const string DoorName = "Porta";
        public const float OpenDoorAngle = 97f;

        [MenuItem("Freyja/Piloto B2/Ativar montagem modular")]
        private static void UseModular() => SetModular(true);

        [MenuItem("Freyja/Piloto B2/Restaurar casa anterior")]
        private static void RestoreOriginal() => SetModular(false);

        [MenuItem("Freyja/Piloto B2/Abrir porta modular")]
        private static void OpenDoor() => SetDoorOpen(true);

        [MenuItem("Freyja/Piloto B2/Fechar porta modular")]
        private static void CloseDoor() => SetDoorOpen(false);

        public static Transform FindLot()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
                throw new System.InvalidOperationException("Abra Ilha_Principal para operar o piloto B2.");

            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Single(transform => transform.name == "B2" && transform.Find(OriginalName));
        }

        public static void SetModular(bool useModular)
        {
            Transform lot = FindLot();
            Transform modularTransform = lot.Find(ModularName);
            if (!modularTransform)
                throw new System.InvalidOperationException("A montagem modular da B2 não foi encontrada.");
            GameObject original = lot.Find(OriginalName).gameObject;
            GameObject modular = modularTransform.gameObject;

            if (!Application.isPlaying)
                Undo.RecordObjects(new Object[] { original, modular }, "Alternar piloto B2");

            GameObject previous = useModular ? original : modular;
            GameObject next = useModular ? modular : original;
            previous.SetActive(false);
            next.SetActive(true);

            if (!Application.isPlaying)
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(original);
                PrefabUtility.RecordPrefabInstancePropertyModifications(modular);
                EditorSceneManager.MarkSceneDirty(lot.gameObject.scene);
            }
        }

        public static void SetDoorOpen(bool open)
        {
            Transform door = FindLot().Find(ModularName + "/" + DoorName);
            if (!door)
                throw new System.InvalidOperationException("A porta do piloto B2 não foi encontrada.");

            if (!Application.isPlaying)
                Undo.RecordObject(door, "Mover porta modular B2");
            door.localRotation = Quaternion.Euler(0f, open ? OpenDoorAngle : 0f, 0f);
            if (!Application.isPlaying)
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(door);
                EditorSceneManager.MarkSceneDirty(door.gameObject.scene);
            }
        }
    }
}
