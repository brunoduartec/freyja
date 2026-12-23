using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Freyja.Editor;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

const string artPath = "Assets/_Project/Art/Environment/B2Modular158";
const string prefabPath = "Assets/_Project/Prefabs/B2_Modular_158.prefab";
if (Application.isPlaying)
    throw new InvalidOperationException("Saia de Play Mode antes de remontar o piloto.");

var scene = SceneManager.GetActiveScene();
if (scene.path != B2ModularPilot.ScenePath || scene.isDirty)
    throw new InvalidOperationException("Abra a cena principal e salve as mudanças pendentes.");

var lot = B2ModularPilot.FindLot();
string manifestPath = artPath + "/montagem.json";
AssetDatabase.ImportAsset(manifestPath, ImportAssetOptions.ForceSynchronousImport);
var raw = AssetDatabase.LoadAssetAtPath<TextAsset>(manifestPath);
var assembly = JsonConvert.DeserializeObject<HouseAssembly>(raw.text);
if (assembly.instances.Length == 0 || assembly.instances.Count(part => part.name == B2ModularPilot.DoorName) != 1)
    throw new InvalidOperationException("O manifesto deve ter peças e uma única Porta.");

int solidLayer = LayerMask.NameToLayer("CaisSolid");
if (solidLayer < 0)
    throw new InvalidOperationException("A camada CaisSolid é necessária para a montagem.");
var parts = assembly.instances.Select(part => new {
    Spec = part,
    Model = AssetDatabase.LoadAssetAtPath<GameObject>(artPath + "/" + part.asset + ".fbx")
}).ToArray();
if (parts.Any(part => !part.Model))
    throw new FileNotFoundException("FBX ausente: " + string.Join(", ", parts.Where(part => !part.Model).Select(part => part.Spec.asset)));

var totals = assembly.instances.GroupBy(part => part.name).ToDictionary(group => group.Key, group => group.Count());
var serials = new Dictionary<string, int>();
var root = new GameObject(B2ModularPilot.ModularName);
try
{
    foreach (var part in parts)
    {
        var spec = part.Spec;
        serials.TryGetValue(spec.name, out int serial);
        serials[spec.name] = ++serial;
        var piece = new GameObject(totals[spec.name] == 1 ? spec.name : $"{spec.name}_{serial:00}");
        piece.transform.SetParent(root.transform, false);
        piece.transform.SetLocalPositionAndRotation(
            new Vector3(spec.x, spec.z, spec.y),
            Quaternion.Euler(0f, -spec.yaw, 0f));
        piece.transform.localScale = new Vector3(spec.sx, 1f, 1f);

        var model = (GameObject)PrefabUtility.InstantiatePrefab(part.Model, piece.transform);
        // Blender FBX arrives with both horizontal axes reversed in Unity.
        model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        foreach (Transform child in model.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = solidLayer;

        string collision = spec.asset switch
        {
            "caixilho" => "window",
            "porta" => "leaf",
            _ => spec.collision
        };
        switch (collision)
        {
            case "none":
                break;
            case "leaf":
                AddSolidBox(piece, new Vector3(.479f, 1.044f, .016f), new Vector3(.958f, 2.07f, .063f));
                break;
            case "window":
                AddSolidBox(piece, new Vector3(0f, .5f, -.025f), new Vector3(.90f, 1f, .050f));
                break;
            case "mesh":
                foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
                {
                    var collider = filter.gameObject.AddComponent<MeshCollider>();
                    collider.sharedMesh = filter.sharedMesh;
                }
                break;
            default:
                throw new InvalidOperationException("Tipo de colisão desconhecido: " + spec.collision);
        }

        if (spec.name == B2ModularPilot.DoorName)
            piece.transform.localRotation = Quaternion.Euler(0f, B2ModularPilot.OpenDoorAngle, 0f);
    }

    PrefabUtility.SaveAsPrefabAsset(root, prefabPath, out bool saved);
    if (!saved) throw new IOException("Falha ao salvar " + prefabPath);
}
finally
{
    UnityEngine.Object.DestroyImmediate(root);
}

var instance = lot.Find(B2ModularPilot.ModularName);
bool newInstance = !instance;
if (newInstance)
{
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
    instance = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, lot)).transform;
}
var location = new Vector3(-.90f - assembly.doorX, .025f, -1.55f);
if (newInstance || instance.localPosition != location || instance.localRotation != Quaternion.identity)
{
    instance.SetLocalPositionAndRotation(location, Quaternion.identity);
    PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
    EditorSceneManager.MarkSceneDirty(scene);
}
if (newInstance)
    B2ModularPilot.SetModular(false);
if (scene.isDirty && !EditorSceneManager.SaveScene(scene))
    throw new IOException("Falha ao salvar " + scene.path);
return new { prefabPath, scene = scene.path, modules = parts.Length, assembly.width, assembly.depth };

void AddSolidBox(GameObject piece, Vector3 center, Vector3 size)
{
    piece.layer = solidLayer;
    var collider = piece.AddComponent<BoxCollider>();
    collider.center = center;
    collider.size = size;
}

class HouseAssembly
{
    public float width { get; set; }
    public float depth { get; set; }
    public float doorX { get; set; }
    public HousePart[] instances { get; set; }
}

class HousePart
{
    public string asset { get; set; }
    public string name { get; set; }
    public float x { get; set; }
    public float y { get; set; }
    public float z { get; set; }
    public float yaw { get; set; }
    public float sx { get; set; } = 1f;
    public string collision { get; set; }
}
