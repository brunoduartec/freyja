#if UNITY_EDITOR
using System.Linq;
using Freyja.Environment;
using UnityEditor;
using UnityEngine;

namespace Freyja.EditorTools
{
    /// <summary>
    /// Spec 209: amplia o alcance dos lampiões noturnos da ilha v3 e acrescenta postes nos vãos.
    /// Os postes são cópias do lampião da vila e, ao refazer, reaproveitam a própria entrada no VillageNightLights.
    /// </summary>
    public static class ExteriorNightLights209
    {
        private const string GroupName = "Luzes externas 209";
        private const int OriginalFixtureCount = 63;
        private const float LampRange = 12f;
        private const float LampIntensity = 2.1f;
        private const string LanternName = "Lampião (v3 — cais_largo)";
        private const string GlassName = "Vidro do lampião";

        // Posições (x,z) nos vãos entre lampiões existentes, na beira dos caminhos; y vem do terreno.
        private static readonly (string name, float x, float z, Color color)[] NewPosts =
        {
            ("Poste 209 — cais meio", 383.5f, -41.5f, Amber),
            ("Poste 209 — cais escada", 394.6f, -45.2f, Amber),
            ("Poste 209 — largo sul", 392f, -16f, Amber),
            ("Poste 209 — largo centro", 389f, -4f, Magenta),
            ("Poste 209 — subida", 389.2f, 17.8f, Amber),
            ("Poste 209 — praia oeste", 406f, -28f, Amber),
            ("Poste 209 — praia leste", 432f, -28f, Cyan),
        };

        private static Color Amber => new Color(1f, 0.65f, 0.32f);
        private static Color Magenta => new Color(1f, 0.62f, 0.78f);
        private static Color Cyan => new Color(0.6f, 0.85f, 1f);

        [MenuItem("Freyja/Luz 209/Aplicar luzes externas")]
        public static void Apply()
        {
            var vnl = FindIslandLights();
            if (vnl == null) { Debug.LogError("209: VillageNightLights da ilha v3 não encontrado."); return; }

            var so = new SerializedObject(vnl);
            var fixtures = so.FindProperty("fixtures");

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

            int placed = PlacePosts(vnl, fixtures);

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(vnl);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(vnl.gameObject.scene);
            Debug.Log($"209: {widened} lampiões ampliados (range {LampRange}), {placed} postes novos.");
        }

        [MenuItem("Freyja/Luz 209/Refazer só os postes")]
        public static void RedoPosts()
        {
            var vnl = FindIslandLights();
            if (vnl == null) { Debug.LogError("209: VillageNightLights da ilha v3 não encontrado."); return; }
            var so = new SerializedObject(vnl);
            int placed = PlacePosts(vnl, so.FindProperty("fixtures"));
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(vnl);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(vnl.gameObject.scene);
            Debug.Log($"209: {placed} postes refeitos.");
        }

        private static VillageNightLights FindIslandLights() =>
            Object.FindObjectsByType<VillageNightLights>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(v => v.transform.parent != null && v.transform.parent.name.StartsWith("Ilha v3"));

        private static int PlacePosts(VillageNightLights vnl, SerializedProperty fixtures)
        {
            Transform lantern = vnl.transform.Find(LanternName);
            Terrain terrain = Terrain.activeTerrain;
            if (lantern == null || terrain == null) { Debug.LogError("209: falta o lampião-modelo ou o terreno."); return 0; }

            Transform group = vnl.transform.Find(GroupName);
            if (group == null)
            {
                group = new GameObject(GroupName).transform;
                group.SetParent(vnl.transform, false);
                group.position = Vector3.zero;
            }

            Color glow = fixtures.GetArrayElementAtIndex(IndexOf(fixtures, lantern.GetComponentInChildren<Light>(true)))
                .FindPropertyRelative("nightEmission").colorValue;
            foreach (var p in NewPosts)
            {
                Transform old = group.Find(p.name);
                int index = old != null ? IndexOf(fixtures, old.GetComponentInChildren<Light>(true)) : -1;
                if (index < 0) index = fixtures.arraySize++;
                if (old != null) Object.DestroyImmediate(old.gameObject);

                Transform post = Object.Instantiate(lantern.gameObject, group).transform;
                post.name = p.name;
                float ground = terrain.SampleHeight(new Vector3(p.x, 0f, p.z)) + terrain.transform.position.y;
                post.SetPositionAndRotation(new Vector3(p.x, ground - 0.02f, p.z), Quaternion.identity);

                bool amber = p.color == Amber;
                var light = post.GetComponentInChildren<Light>(true);
                light.color = p.color;
                light.range = amber ? LampRange : 9f;
                light.intensity = 0f;
                light.enabled = false;

                var fixture = fixtures.GetArrayElementAtIndex(index);
                fixture.FindPropertyRelative("source").objectReferenceValue = light;
                var panes = fixture.FindPropertyRelative("panes");
                panes.arraySize = 1;
                panes.GetArrayElementAtIndex(0).objectReferenceValue = post.Find(GlassName).GetComponent<Renderer>();
                fixture.FindPropertyRelative("nightIntensity").floatValue = amber ? LampIntensity : 1.1f;
                fixture.FindPropertyRelative("nightEmission").colorValue = amber ? glow : p.color * glow.maxColorComponent;
                fixture.FindPropertyRelative("delayHours").floatValue = 0f;
            }
            return NewPosts.Length;
        }

        private static int IndexOf(SerializedProperty fixtures, Light light)
        {
            for (int i = 0; light != null && i < fixtures.arraySize; i++)
                if (fixtures.GetArrayElementAtIndex(i).FindPropertyRelative("source").objectReferenceValue == light) return i;
            return -1;
        }
    }
}
#endif
