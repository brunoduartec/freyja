using System.Collections.Generic;
using System.Linq;
using Freyja.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Põe o fogo no forno, nos fogões e nas velas (spec 242). Rodar depois de "Refazer fumaça das chaminés" e antes de
/// "Refazer interiores ocultos", sempre que um fogão, uma panela ou um castiçal mudar de lugar.
/// </summary>
public static class FogoDasCasas
{
    private const string RootName = "Fogo das casas", Folder = "Assets/_Project/Art/Environment/Fogo242/";
    private const string Oven = "INT-011_forno_pao_130", Stove = "Fogao Frente", Pan = "Panela", Candle = "INT-092_castical";

    [MenuItem("Freyja/Casas/Refazer fogo das casas")]
    public static void Refazer()
    {
        var smoke = Object.FindFirstObjectByType<ChimneySmoke>();
        MeshRenderer[] parts = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(part => part.enabled).ToArray();
        MeshRenderer[] pans = parts.Where(part => part.name == Pan).ToArray();
        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        var fires = new List<HearthFire.Fire>();
        int added = 0;
        foreach (ChimneySmoke.Chimney chimney in smoke.Chimneys)
        {
            var house = chimney.Stack.GetComponentInParent<BuildingReveal>();
            MeshRenderer hearth = parts.FirstOrDefault(part => (part.name == Oven || part.name == Stove) &&
                part.GetComponentInParent<BuildingReveal>() == house);
            if (hearth == null) { Debug.LogWarning($"{house.DisplayName}: chaminé sem forno nem fogão."); continue; }
            if (hearth.name == Oven) AddOven(fires, hearth, chimney.Stack, lights.First(light => light.name == "Fogo do forno"));
            else
            {
                MeshRenderer pan = pans.FirstOrDefault(part => IsOn(part, hearth));
                if (pan == null) { pan = PlacePan(pans[0], hearth, house); added++; }
                AddStove(fires, hearth, pan, chimney.Stack);
            }
        }
        foreach (MeshRenderer candle in parts.Where(part => part.name == Candle))
        {
            Vector3 tip = Top(candle, 0.004f);
            fires.Add(new HearthFire.Fire
            {
                Shape = HearthFire.Shape.Candle, Host = candle, Position = tip + Vector3.down * 0.035f,
                Light = lights.Where(light => light.name == "Vela").OrderBy(light => (light.transform.position - tip).sqrMagnitude).First()
            });
        }

        var root = Object.FindFirstObjectByType<HearthFire>(FindObjectsInactive.Include);
        if (root == null)
        {
            root = new GameObject(RootName).AddComponent<HearthFire>();
            Undo.RegisterCreatedObjectUndo(root.gameObject, RootName);
            root.transform.SetParent(smoke.transform.parent, false);
        }
        Undo.RecordObject(root, RootName);
        root.Fires = fires.ToArray();
        var serialized = new SerializedObject(root);
        serialized.FindProperty("fireMaterial").objectReferenceValue = SharedMaterial("Fogo", "Freyja/Fogo");
        serialized.FindProperty("steamMaterial").objectReferenceValue = SharedMaterial("Vapor", "Freyja/Fumaca");
        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(root);
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        Debug.Log($"Fogo: {fires.Count(fire => fire.Shape == HearthFire.Shape.Oven)} forno, " +
            $"{fires.Count(fire => fire.Shape == HearthFire.Shape.Grate)} fogões, " +
            $"{fires.Count(fire => fire.Shape == HearthFire.Shape.Candle)} velas e {added} panelas novas.");
    }

    // Lenha acesa no canto da câmara, ao lado dos pães.
    private static void AddOven(List<HearthFire.Fire> fires, Renderer oven, Renderer stack, Light light)
    {
        Bounds bounds = oven.bounds;
        Vector3 mouth = Flat(oven.transform.up), side = Vector3.Cross(Vector3.up, mouth);
        Vector3 front = Floor(bounds) + mouth * Mathf.Abs(Vector3.Dot(bounds.extents, mouth));
        fires.Add(new HearthFire.Fire
        {
            Shape = HearthFire.Shape.Oven, Host = oven, Stack = stack, Light = light,
            Position = front - mouth * 0.47f + side * 0.335f + Vector3.up * 0.8f, Rotation = Quaternion.LookRotation(mouth)
        });
        // A luz ficou na lateral, onde era a boca do forno antigo.
        Undo.RecordObject(light.transform, RootName);
        light.transform.position = front - mouth * 0.2f + side * 0.12f + Vector3.up * 1.08f;
        PrefabUtility.RecordPrefabInstancePropertyModifications(light.transform);
        EditorUtility.SetDirty(light.transform);
    }

    private static void AddStove(List<HearthFire.Fire> fires, Renderer stove, Renderer pan, Renderer stack)
    {
        Bounds bounds = stove.bounds;
        Vector3 door = Flat(stove.transform.forward), side = Flat(stove.transform.right);
        Vector3 floor = Floor(bounds);
        float width = Mathf.Abs(stove.transform.lossyScale.x);
        fires.Add(new HearthFire.Fire
        {
            Shape = HearthFire.Shape.Grate, Host = stove, Stack = stack, Rotation = Quaternion.LookRotation(door),
            Position = floor + door * 0.295f + side * 0.02f * width + Vector3.up * 0.45f, Scale = new Vector3(width, 1f, 1f)
        });
        Vector3 lid = Top(pan, 0.02f);
        fires.Add(new HearthFire.Fire
        {
            Shape = HearthFire.Shape.Plate, Host = stove, Stack = stack, Position = new Vector3(lid.x, floor.y + 0.797f, lid.z)
        });
        fires.Add(new HearthFire.Fire { Shape = HearthFire.Shape.Steam, Host = pan, Stack = stack, Position = lid });
    }

    // Cópia da panela das outras cozinhas, sobre a boca da frente, longe do cano.
    private static MeshRenderer PlacePan(MeshRenderer model, Renderer stove, BuildingReveal house)
    {
        Bounds bounds = stove.bounds;
        var pan = Object.Instantiate(model.gameObject, stove.transform.parent.parent).GetComponent<MeshRenderer>();
        pan.name = Pan;
        Undo.RegisterCreatedObjectUndo(pan.gameObject, Pan);
        pan.transform.SetPositionAndRotation(Vector3.zero, Quaternion.LookRotation(Flat(stove.transform.right)));
        Vector3 place = Floor(bounds) + Flat(stove.transform.forward) * 0.06f + Flat(stove.transform.right) * 0.13f + Vector3.up * 0.76f;
        Vector3 lid = Top(pan, 0.02f);
        pan.transform.position += new Vector3(place.x - lid.x, place.y - pan.bounds.min.y, place.z - lid.z);

        // Some e volta junto com o fogão no corte da casa.
        Undo.RecordObject(house, Pan);
        foreach (BuildingReveal.Floor floor in house.Floors)
        {
            if (floor.Hidden.Contains(stove)) floor.Hidden = floor.Hidden.Append(pan).ToArray();
            foreach (BuildingReveal.Section section in floor.Sections)
                if (section.Structure.Contains(stove)) section.Structure = section.Structure.Append(pan).ToArray();
        }
        EditorUtility.SetDirty(house);
        PrefabUtility.RecordPrefabInstancePropertyModifications(house);
        return pan;
    }

    private static bool IsOn(Renderer pan, Renderer stove)
    {
        Bounds bounds = stove.bounds;
        Vector3 center = pan.bounds.center;
        return Mathf.Abs(center.x - bounds.center.x) < bounds.extents.x && Mathf.Abs(center.z - bounds.center.z) < bounds.extents.z &&
            center.y > bounds.min.y && center.y < bounds.max.y;
    }

    private static Vector3 Flat(Vector3 direction) => Vector3.ProjectOnPlane(direction, Vector3.up).normalized;

    private static Vector3 Floor(Bounds bounds) => new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

    // Centro da ponta: o puxador da tampa ou o pavio.
    private static Vector3 Top(Renderer part, float slice)
    {
        Vector3[] corners = part.GetComponent<MeshFilter>().sharedMesh.vertices.Select(part.transform.TransformPoint).ToArray();
        float top = corners.Max(corner => corner.y);
        Vector3[] tip = corners.Where(corner => corner.y > top - slice).ToArray();
        return new Vector3(tip.Average(corner => corner.x), top, tip.Average(corner => corner.z));
    }

    private static Material SharedMaterial(string name, string shader)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + name + ".mat");
        if (material != null) return material;
        material = new Material(Shader.Find(shader)) { enableInstancing = true };
        if (name == "Vapor")
        {
            material.SetFloat("_Life", 2.4f);
            material.SetFloat("_Rise", 0.46f);
            material.SetFloat("_Drift", 0f);
            material.SetFloat("_Size", 0.062f);
            material.SetColor("_Light", new Color(0.90f, 0.87f, 0.85f));
            material.SetColor("_Shade", new Color(0.67f, 0.61f, 0.71f));
            material.SetFloat("_Least", 0.014f);
        }
        AssetDatabase.CreateAsset(material, Folder + name + ".mat");
        return material;
    }
}
