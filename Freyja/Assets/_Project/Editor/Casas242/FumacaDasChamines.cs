using System.Collections.Generic;
using System.Linq;
using Freyja.NpcScheduling.Unity;
using Freyja.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Liga cada chaminé à sua fumaça e põe a da padaria sobre o forno (spec 242). Refazer depois de mudar uma chaminé
/// de lugar ou de reconstruir uma casa.
/// </summary>
public static class FumacaDasChamines
{
    private const string RootName = "Fumaça das chaminés", BakeryStack = "chamine_forno";
    private const string MaterialPath = "Assets/_Project/Art/Environment/Fumaca242/Fumaca.mat";

    private static readonly Dictionary<string, (string cook, string workplace)> Cooks = new Dictionary<string, (string, string)>
    {
        ["Casa dos Neves"] = ("world_elisa_neves", "vida_conservas"),
        ["Casa de Teresa Faria"] = ("world_clara_faria", "vida_cozinha"),
        ["Padaria"] = ("world_joana_nogueira", "vida_massa")
    };

    // Sem fogão: a chaminé existe, mas ninguém acende.
    private static readonly string[] Cold = { "Armazém do cais", "Galpão do cais" };

    [MenuItem("Freyja/Casas/Refazer fumaça das chaminés")]
    public static void Refazer()
    {
        BuildingReveal[] houses = Object.FindObjectsByType<BuildingReveal>(FindObjectsSortMode.None);
        BuildingReveal bakery = houses.First(house => house.DisplayName == "Padaria");
        PlaceBakeryStack(bakery, houses);

        var residents = Object.FindObjectsByType<NpcActivityController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var chimneys = new List<ChimneySmoke.Chimney>();
        foreach (BuildingReveal house in houses.OrderBy(house => house.DisplayName))
        {
            Renderer stack = Stack(house);
            if (stack == null || Cold.Contains(house.DisplayName)) continue;
            var chimney = new ChimneySmoke.Chimney { Stack = stack };
            if (Cooks.TryGetValue(house.DisplayName, out var cook))
            {
                chimney.Cook = residents.First(resident => resident.NpcId == cook.cook);
                chimney.Workplace = cook.workplace;
            }
            chimneys.Add(chimney);
        }

        var smoke = Object.FindFirstObjectByType<ChimneySmoke>(FindObjectsInactive.Include);
        if (smoke == null)
        {
            smoke = new GameObject(RootName).AddComponent<ChimneySmoke>();
            Undo.RegisterCreatedObjectUndo(smoke.gameObject, RootName);
            smoke.transform.SetParent(bakery.transform.root, false);
        }
        Undo.RecordObject(smoke, RootName);
        smoke.Chimneys = chimneys.ToArray();
        var serialized = new SerializedObject(smoke);
        serialized.FindProperty("material").objectReferenceValue = SharedMaterial();
        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(smoke);
        EditorSceneManager.MarkSceneDirty(smoke.gameObject.scene);
        Debug.Log($"Fumaça: {chimneys.Count} chaminés, {chimneys.Count(chimney => chimney.Cook != null)} pela rotina de quem cozinha.");
    }

    private static Renderer Stack(BuildingReveal house) => house.GetComponentsInChildren<MeshRenderer>()
        .FirstOrDefault(part => part.enabled && part.name.StartsWith("chamine"));

    private static Material SharedMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material != null) return material;
        material = new Material(Shader.Find("Freyja/Fumaca")) { enableInstancing = true };
        AssetDatabase.CreateAsset(material, MaterialPath);
        return material;
    }

    // Mesma peça das outras casas, mais alta porque o forno fica na água de trás, abaixo da cumeeira.
    private static void PlaceBakeryStack(BuildingReveal bakery, BuildingReveal[] houses)
    {
        if (Stack(bakery) != null) return;
        Renderer model = houses.Select(Stack).First(stack => stack != null);
        Renderer oven = bakery.GetComponentsInChildren<MeshRenderer>().First(part => part.name.Contains("forno_pao"));
        Transform roof = bakery.GetComponentsInChildren<Transform>().First(part => part.name == "Telhado");
        Vector3 center = oven.bounds.center;
        float tiles = Height(roof, center.x, center.z);

        var stack = new GameObject(BakeryStack);
        Undo.RegisterCreatedObjectUndo(stack, BakeryStack);
        stack.transform.SetParent(roof, false);
        var part = Object.Instantiate(model.gameObject, stack.transform).GetComponent<MeshRenderer>();
        part.name = "chamine";
        part.forceRenderingOff = false;
        part.transform.SetPositionAndRotation(center, model.transform.rotation);
        Vector3 scale = part.transform.localScale;
        scale.y *= 1.55f;
        part.transform.localScale = scale;
        Bounds bounds = part.bounds;
        part.transform.position += new Vector3(center.x - bounds.center.x, tiles - .35f - bounds.min.y, center.z - bounds.center.z);

        // Some com o telhado quando a padaria abre.
        Undo.RecordObject(bakery, BakeryStack);
        BuildingReveal.Floor floor = bakery.Floors[0];
        floor.Hidden = floor.Hidden.Where(hidden => hidden != null).Append(part).ToArray();
        EditorUtility.SetDirty(bakery);
        PrefabUtility.RecordPrefabInstancePropertyModifications(bakery);
    }

    private static float Height(Transform roof, float x, float z)
    {
        float top = float.NegativeInfinity;
        foreach (MeshFilter filter in roof.GetComponentsInChildren<MeshFilter>())
        {
            Bounds bounds = filter.GetComponent<Renderer>().bounds;
            if (x < bounds.min.x || x > bounds.max.x || z < bounds.min.z || z > bounds.max.z) continue;
            Vector3[] corners = filter.sharedMesh.vertices.Select(filter.transform.TransformPoint).ToArray();
            int[] faces = filter.sharedMesh.triangles;
            for (int i = 0; i < faces.Length; i += 3)
            {
                Vector3 a = corners[faces[i]], b = corners[faces[i + 1]], c = corners[faces[i + 2]];
                float area = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                if (Mathf.Abs(area) < 1e-7f) continue;
                float u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / area;
                float v = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / area;
                if (u < 0f || v < 0f || u + v > 1f) continue;
                top = Mathf.Max(top, u * a.y + v * b.y + (1f - u - v) * c.y);
            }
        }
        return top;
    }
}
