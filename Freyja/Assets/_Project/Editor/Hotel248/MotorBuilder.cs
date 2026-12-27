using Freyja.Environment;
using UnityEditor;
using UnityEngine;

namespace Freyja.EditorTools
{
    /// <summary>Monta o motor de popa dos três (248) a partir de Source/Blender/Prologo248/motor.py.</summary>
    internal static class MotorBuilder
    {
        private const string Out = "Assets/_Project/Resources/Hotel248/";
        private const string Inventory = "Assets/_Project/Art/PropsInventario199/Prefabs/INT-070_motor_de_popa.prefab";

        private const string Gull = "Assets/_Project/Art/Characters/Animals/Gaivotas039/Gaivota.fbx";
        private const string Boat = "Assets/_Project/Prefabs/Bote_Visitantes.prefab";

        [MenuItem("Freyja/Hotel 248/Montar motor e remo")]
        internal static void Build()
        {
            var smoke = AssetDatabase.LoadAssetAtPath<Material>(Out + "FumacaMotor.mat");
            if (!smoke) AssetDatabase.CreateAsset(smoke = new Material(Shader.Find("Freyja/Fumaca")), Out + "FumacaMotor.mat");
            smoke.SetColor("_Light", new Color(.50f, .49f, .52f));
            smoke.SetColor("_Shade", new Color(.17f, .16f, .20f));
            smoke.SetFloat("_Life", 2.9f);
            smoke.SetFloat("_Rise", 1.7f);
            smoke.SetFloat("_Drift", 1.5f);
            smoke.SetFloat("_Size", .25f);
            smoke.SetFloat("_Least", .03f);
            EditorUtility.SetDirty(smoke);

            var paint = AssetDatabase.LoadAssetAtPath<GameObject>(Inventory).GetComponentInChildren<Renderer>().sharedMaterial;
            var root = new GameObject("Motor");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Out + "MotorDePopa.fbx").transform;
            Transform Part(string id, Transform parent)
            {
                var part = Object.Instantiate(model.Find(id), parent);
                part.name = id;
                part.SetLocalPositionAndRotation(model.Find(id).localPosition, Quaternion.identity);
                part.GetComponent<Renderer>().sharedMaterial = paint;
                return part;
            }
            var body = Part("Motor", root.transform);
            var tiller = Part("Cana", root.transform);
            var damage = Part("Avaria", body);
            damage.gameObject.SetActive(false);
            var vent = new GameObject("Rombo").transform;
            vent.SetParent(body, false);
            vent.localPosition = new Vector3(.014f, .35f, -.36f);
            var motor = new SerializedObject(root.AddComponent<OutboardMotor>());
            void Set(string field, Object value) => motor.FindProperty(field).objectReferenceValue = value;
            Set("body", body);
            Set("tiller", tiller);
            Set("vent", vent);
            Set("damage", damage.gameObject);
            Set("smoke", smoke);
            motor.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, Out + "Motor.prefab");
            Object.DestroyImmediate(root);

            // O remo que Nilo perde sai da malha do próprio bote (Source/Blender/Barcos/danificar_bote.py).
            var oar = new GameObject("Remo", typeof(MeshFilter), typeof(MeshRenderer));
            oar.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Out + "RemoDoBote.fbx");
            oar.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<GameObject>(Boat).GetComponentInChildren<Renderer>().sharedMaterial;
            PrefabUtility.SaveAsPrefabAsset(oar, Out + "Remo.prefab");
            Object.DestroyImmediate(oar);

            // As gaivotas do cais reaproveitam a malha da ilha (039).
            var gull = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Gull));
            PrefabUtility.SaveAsPrefabAsset(gull, Out + "Gaivota.prefab");
            Object.DestroyImmediate(gull);
            AssetDatabase.SaveAssets();
        }
    }
}
