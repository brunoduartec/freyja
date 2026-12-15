#if UNITY_EDITOR
using System.Collections.Generic;
using Freyja.Environment;
using UnityEditor;
using UnityEngine;

namespace Freyja.EditorTools
{
    /// <summary>
    /// Spec 209: amplia o alcance dos lampiões noturnos da ilha v3 e acrescenta postes nos vãos.
    /// Idempotente: recria o grupo "Luzes externas 209" e mantém só as 63 luminárias originais no VillageNightLights.
    /// </summary>
    public static class ExteriorNightLights209
    {
        private const string GroupName = "Luzes externas 209";
        private const int OriginalFixtureCount = 63;
        private const float LampRange = 12f;
        private const float LampIntensity = 2.1f;
        private const string MaterialPath = "Assets/_Project/Art/Luz209/ExteriorNightLight209.mat";

        // Posições (x,z) nos vãos entre lampiões existentes; y vem do raycast para baixo.
        private static readonly (string name, float x, float z, Color color)[] NewPosts =
        {
            ("Poste 209 — cais meio", 382f, -37f, Amber),
            ("Poste 209 — cais escada", 391f, -43f, Amber),
            ("Poste 209 — largo sul", 392f, -16f, Amber),
            ("Poste 209 — largo centro", 389f, -4f, Magenta),
            ("Poste 209 — subida", 387f, 22f, Amber),
            ("Poste 209 — praia oeste", 406f, -28f, Amber),
            ("Poste 209 — praia leste", 432f, -28f, Cyan),
        };

        private static Color Amber => new Color(1f, 0.65f, 0.32f);
        private static Color Magenta => new Color(1f, 0.62f, 0.78f);
        private static Color Cyan => new Color(0.6f, 0.85f, 1f);

        [MenuItem("Freyja/Luz 209/Aplicar luzes externas")]
        public static void Apply()
        {
            VillageNightLights vnl = null;
            foreach (var candidate in Object.FindObjectsByType<VillageNightLights>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (candidate.transform.root.name.StartsWith("Ilha v3")) vnl = candidate;
            if (vnl == null) { Debug.LogError("209: VillageNightLights da ilha v3 não encontrado."); return; }

            var so = new SerializedObject(vnl);
            var fixtures = so.FindProperty("fixtures");

            // Reverte execuções anteriores.
            var old = vnl.transform.Find(GroupName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            if (fixtures.arraySize > OriginalFixtureCount) fixtures.arraySize = OriginalFixtureCount;

            // 1) Mais alcance nos lampiões existentes (luzes de poste: range 5.6, nightIntensity 2–2.7).
            int widened = 0;
            for (int i = 0; i < OriginalFixtureCount; i++)
            {
                var light = fixtures.GetArrayElementAtIndex(i).FindPropertyRelative("source").objectReferenceValue as Light;
                if (light == null || !light.transform.parent.name.StartsWith("Lamp")) continue;
                Undo.RecordObject(light, "Alcance 209");
                light.range = LampRange;
                fixtures.GetArrayElementAtIndex(i).FindPropertyRelative("nightIntensity").floatValue = LampIntensity;
                widened++;
            }

            // 2) Novos postes.
            var material = GetOrCreateMaterial();
            var group = new GameObject(GroupName).transform;
            group.SetParent(vnl.transform, false);
            group.position = Vector3.zero;
            int placed = 0;
            foreach (var p in NewPosts)
            {
                if (!Physics.Raycast(new Vector3(p.x, 120f, p.z), Vector3.down, out var hit, 300f, ~0, QueryTriggerInteraction.Ignore))
                {
                    Debug.LogWarning($"209: sem chão em ({p.x},{p.z}); {p.name} ignorado.");
                    continue;
                }

                var post = new GameObject(p.name).transform;
                post.SetParent(group, false);
                post.position = hit.point;

                var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.name = "Haste";
                Object.DestroyImmediate(pole.GetComponent<Collider>());
                pole.transform.SetParent(post, false);
                pole.transform.localScale = new Vector3(0.14f, 1.4f, 0.14f);
                pole.transform.localPosition = new Vector3(0f, 1.4f, 0f);
                pole.GetComponent<Renderer>().sharedMaterial = GetOrCreatePoleMaterial();

                var lantern = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                lantern.name = "Vidro";
                Object.DestroyImmediate(lantern.GetComponent<Collider>());
                lantern.transform.SetParent(post, false);
                lantern.transform.localScale = Vector3.one * 0.36f;
                lantern.transform.localPosition = new Vector3(0f, 3.0f, 0f);
                var renderer = lantern.GetComponent<Renderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                var lightGo = new GameObject("Luz local");
                lightGo.transform.SetParent(post, false);
                lightGo.transform.localPosition = new Vector3(0f, 3.1f, 0f);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = p.color;
                light.range = LampRange;
                light.intensity = 0f;
                float nightIntensity = p.color == Amber ? LampIntensity : 1.1f;
                light.range = p.color == Amber ? LampRange : 9f;
                light.shadows = LightShadows.None;
                light.enabled = false;

                int index = fixtures.arraySize++;
                var fx = fixtures.GetArrayElementAtIndex(index);
                fx.FindPropertyRelative("source").objectReferenceValue = light;
                var panes = fx.FindPropertyRelative("panes");
                panes.arraySize = 1;
                panes.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
                fx.FindPropertyRelative("nightIntensity").floatValue = nightIntensity;
                fx.FindPropertyRelative("nightEmission").colorValue = p.color * 2.2f;
                fx.FindPropertyRelative("delayHours").floatValue = 0f;
                placed++;
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(vnl);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(vnl.gameObject.scene);
            Debug.Log($"209: {widened} lampiões ampliados (range {LampRange}), {placed} postes novos.");
        }

        private static Material GetOrCreatePoleMaterial()
        {
            const string path = "Assets/_Project/Art/Luz209/PostePoste209.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Art/Luz209")) AssetDatabase.CreateFolder("Assets/_Project/Art", "Luz209");
            m = new Material(Shader.Find("Standard")) { name = "PostePoste209" };
            m.color = new Color(0.16f, 0.12f, 0.1f);
            m.SetFloat("_Glossiness", 0.1f);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Material GetOrCreateMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material != null) return material;
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Art/Luz209")) AssetDatabase.CreateFolder("Assets/_Project/Art", "Luz209");
            material = new Material(Shader.Find("Standard")) { name = "ExteriorNightLight209" };
            material.color = new Color(0.25f, 0.18f, 0.1f);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.SetColor("_EmissionColor", Color.black);
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }
    }
}
#endif
