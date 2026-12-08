using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Freyja.Editor;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

const string environment = "Assets/_Project/Art/Environment/";
const string prefabPath = "Assets/_Project/Prefabs/Casa_Marcal_173.prefab";
var scene = SceneManager.GetActiveScene();
if (Application.isPlaying || scene.path != CaisModularPilot.ScenePath)
    throw new InvalidOperationException("Abra a cena principal fora do Play Mode.");

var manifest = JObject.Parse(File.ReadAllText(environment + "CasaMarcal173/montagem.json"));
var folders = new Dictionary<string, string>
    { { "b2", "B2Modular158" }, { "cais", "CaisModular171" }, { "a", "ArmazemModular172" }, { "c", "CasaMarcal173" } };
int solid = LayerMask.NameToLayer("CaisSolid");
var island = CaisModularPilot.Find("Island023");
var lot = CaisModularPilot.Find(CasaMarcalPilot.LotPath);
var original = lot.Find("B1_Tripo_Interior");
var lotBox = lot.GetComponent<BoxCollider>();
var existing = island.Find(CasaMarcalPilot.ModularName);
if (existing && existing.gameObject.activeSelf)
    throw new InvalidOperationException("Restaure a casa anterior antes de remontar.");
if (existing) UnityEngine.Object.DestroyImmediate(existing.gameObject);

var root = new GameObject(CasaMarcalPilot.ModularName);
var groups = new Dictionary<string, Transform>();
var serial = new Dictionary<string, int>();
foreach (var spec in manifest["instances"])
{
    string[] source = ((string)spec["asset"]).Split('/');
    string asset = source[1], group = (string)spec["group"], collision = (string)spec["collision"];
    if (!groups.TryGetValue(group, out var parent))
    {
        parent = new GameObject(group).transform;
        parent.SetParent(root.transform, false);
        groups[group] = parent;
    }
    var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{environment}{folders[source[0]]}/{asset}.fbx");
    if (!model) throw new FileNotFoundException(asset);
    serial.TryGetValue(group + asset, out int n);
    serial[group + asset] = ++n;
    var piece = new GameObject($"{asset}_{n:00}");
    piece.transform.SetParent(parent, false);
    piece.transform.SetLocalPositionAndRotation(
        new Vector3((float)spec["x"], (float)spec["z"], (float)spec["y"]),
        Quaternion.Euler(0f, -(float)spec["yaw"], 0f));
    piece.transform.localScale = new Vector3((float)spec["sx"], (float)spec["sz"], (float)spec["sy"]);
    piece.layer = solid;
    var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, piece.transform);
    // O FBX do Blender chega com os dois eixos horizontais invertidos.
    visual.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * visual.transform.localRotation;
    float pitch = (float)spec["pitch"];
    if (pitch != 0f)
    {
        // Peças planas (papéis, corda) em pé, viradas para fora da parede.
        visual.transform.localRotation = Quaternion.Euler(-pitch, 0f, 0f) * visual.transform.localRotation;
    }
    foreach (var child in visual.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = solid;

    var filters = visual.GetComponentsInChildren<MeshFilter>(true);
    if (collision == "mesh")
        foreach (var filter in filters)
            filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
    else if (collision == "box")
    {
        var bounds = new Bounds();
        bool first = true;
        foreach (var filter in filters)
        {
            var mesh = filter.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = mesh.center + Vector3.Scale(mesh.extents,
                    new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                var local = piece.transform.InverseTransformPoint(filter.transform.TransformPoint(corner));
                if (first) { bounds = new Bounds(local, Vector3.zero); first = false; }
                else bounds.Encapsulate(local);
            }
        }
        var box = piece.AddComponent<BoxCollider>();
        box.center = bounds.center;
        box.size = bounds.size;
    }
}

foreach (var position in new[] { new Vector3(2.4f, 2.2f, 2.6f), new Vector3(2.7f, 4.8f, 1.8f), new Vector3(2.2f, 4.8f, 4.9f) })
{
    var lamp = new GameObject("Luz interna");
    lamp.transform.SetParent(root.transform, false);
    lamp.transform.localPosition = position;
    var light = lamp.AddComponent<Light>();
    light.type = LightType.Point;
    light.color = new Color(1f, .9f, .78f);
    light.range = 4.5f;
    light.intensity = .7f;
}

// Rampas lisas sob os degraus: escada interna e degraus da entrada.
Ramp("Rampa da escada", new Vector3(1.06f, 0f, 6.55f), new Vector3(4.3f, 2.6f, 6.55f), .9f);
Ramp("Rampa da entrada", new Vector3(2.7f, -.42f, -1.25f), new Vector3(2.7f, 0f, -.12f), 1.16f);

PrefabUtility.SaveAsPrefabAsset(root, prefabPath, out bool saved);
UnityEngine.Object.DestroyImmediate(root);
if (!saved) throw new IOException("Falha ao salvar " + prefabPath);

var instance = ((GameObject)PrefabUtility.InstantiatePrefab(
    AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath), scene)).transform;
// Mesma orientação da B1 anterior; piso acima do terreno mais alto do lote.
instance.SetPositionAndRotation(new Vector3(-28.45f, 3.92f, -28.66f), Quaternion.Euler(0f, 345f, 0f));
instance.SetParent(island, true);
// A grama é desenhada à parte do terreno; sem exclusão ela atravessa o piso.
foreach (var grass in UnityEngine.Object.FindObjectsByType<Freyja.Environment.CoastalGrass>(
    FindObjectsInactive.Include, FindObjectsSortMode.None))
{
    var cut = new GameObject("Sem grama - " + grass.name);
    cut.transform.SetParent(instance, false);
    var volume = cut.AddComponent<Freyja.Environment.GrassExclusionVolume>();
    volume.Configure(grass, new Vector3(2.15f, 0f, 3.2f), new Vector3(6.9f, 2f, 8.4f));
    EditorUtility.SetDirty(volume);
}
instance.gameObject.SetActive(false);

// Navegação própria: ativa o modular, calcula com as mesmas regras da rede e restaura.
var buildings = island.Find("Construções — 12 casas e 5 serviços");
var cast = island.Find("Elenco da ilha 045");
var residents = island.Find("Moradores060");
int count;
try
{
    original.gameObject.SetActive(false);
    lotBox.enabled = false;
    instance.gameObject.SetActive(true);
    Physics.SyncTransforms();
    var sources = new List<NavMeshBuildSource>();
    UnityEngine.AI.NavMeshBuilder.CollectSources(island, -1, NavMeshCollectGeometry.PhysicsColliders, 0,
        new List<NavMeshBuildMarkup>(), sources);
    sources.RemoveAll(s => s.component is Collider c && (c.isTrigger || c.transform.IsChildOf(cast)
        || c.transform.IsChildOf(residents) || c.GetComponentInParent<Freyja.Prototype.ShopkeeperRoutine>() != null));
    for (int i = 0; i < sources.Count; i++)
        if (sources[i].component.transform.parent == buildings)
        {
            var s = sources[i];
            s.area = NavMesh.GetAreaFromName("Not Walkable");
            sources[i] = s;
        }
    var settings = NavMesh.GetSettingsByIndex(0);
    settings.agentRadius = .25f;
    settings.agentHeight = 1.65f;
    settings.agentClimb = .4f;
    settings.agentSlope = 46f;
    settings.overrideVoxelSize = true;
    settings.voxelSize = .09f;
    settings.minRegionArea = 1f;
    var data = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(settings, sources,
        new Bounds(new Vector3(0f, 15.5f, -8f), new Vector3(170f, 30f, 150f)), Vector3.zero, Quaternion.identity);
    Directory.CreateDirectory(Path.GetDirectoryName(CasaMarcalPilot.ModularNavigation));
    AssetDatabase.Refresh();
    AssetDatabase.DeleteAsset(CasaMarcalPilot.ModularNavigation);
    AssetDatabase.CreateAsset(data, CasaMarcalPilot.ModularNavigation);
    count = sources.Count;
}
finally
{
    instance.gameObject.SetActive(false);
    original.gameObject.SetActive(true);
    lotBox.enabled = true;
}
AssetDatabase.SaveAssets();
CasaMarcalPilot.SetModular(true);
EditorSceneManager.SaveScene(scene);
return $"prefab={prefabPath} pieces={manifest["instances"].Count()} navSources={count}";

void Ramp(string name, Vector3 from, Vector3 to, float width)
{
    var ramp = new GameObject(name);
    ramp.transform.SetParent(root.transform, false);
    ramp.layer = solid;
    var slope = to - from;
    var rotation = Quaternion.LookRotation(slope.normalized, Vector3.up);
    ramp.transform.localRotation = rotation;
    ramp.transform.localPosition = (from + to) * .5f - rotation * Vector3.up * .06f;
    ramp.AddComponent<BoxCollider>().size = new Vector3(width, .12f, slope.magnitude);
}
