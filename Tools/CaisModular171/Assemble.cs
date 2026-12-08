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

const string art = "Assets/_Project/Art/Environment/CaisModular171";
const string prefabPath = "Assets/_Project/Prefabs/Cais_Modular_171.prefab";
var scene = SceneManager.GetActiveScene();
if (Application.isPlaying || scene.path != CaisModularPilot.ScenePath)
    throw new InvalidOperationException("Abra a cena principal fora do Play Mode.");

var manifest = JObject.Parse(File.ReadAllText(art + "/montagem.json"));
int solid = LayerMask.NameToLayer("CaisSolid");
var pier = CaisModularPilot.Find("Island023/Cais e píer");
var existing = pier.Find(CaisModularPilot.ModularName);
if (existing && existing.gameObject.activeSelf)
    throw new InvalidOperationException("Restaure o cais anterior antes de remontar.");
if (existing) UnityEngine.Object.DestroyImmediate(existing.gameObject);

var root = new GameObject(CaisModularPilot.ModularName);
var groups = new Dictionary<string, Transform>();
var serial = new Dictionary<string, int>();
foreach (var spec in manifest["instances"])
{
    string asset = (string)spec["asset"], group = (string)spec["group"];
    if (!groups.TryGetValue(group, out var parent))
    {
        parent = new GameObject(group).transform;
        parent.SetParent(root.transform, false);
        groups[group] = parent;
    }
    var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{art}/{asset}.fbx");
    if (!model) throw new FileNotFoundException(asset);
    serial.TryGetValue(asset, out int n);
    serial[asset] = ++n;
    var piece = new GameObject($"{asset}_{n:00}");
    piece.transform.SetParent(parent, false);
    piece.transform.SetLocalPositionAndRotation(
        new Vector3((float)spec["x"], (float)spec["z"], (float)spec["y"]),
        Quaternion.Euler(0f, -(float)spec["yaw"], 0f));
    piece.transform.localScale = Vector3.one * (float)spec["scale"];
    piece.layer = solid;
    var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, piece.transform);
    // O FBX do Blender chega com os dois eixos horizontais invertidos.
    visual.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * visual.transform.localRotation;
    foreach (var child in visual.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = solid;

    // Coordenadas locais da peça: X ao longo do módulo, Y altura, Z = Y do Blender.
    if (asset.StartsWith("galpao_painel"))
        foreach (var filter in visual.GetComponentsInChildren<MeshFilter>(true))
            filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
    else if (asset == "pier_deque_180_180") Box(piece, new Vector3(.9f, -.07f, .9f), new Vector3(1.8f, .14f, 1.8f));
    else if (asset == "pier_corda_de_guarda_180" || asset == "pier_rede_de_pesca_180")
        Box(piece, new Vector3(.9f, .5f, 0f), new Vector3(1.8f, 1f, .08f));
    else if (asset == "pier_poste_de_corda_072") Box(piece, new Vector3(0f, .36f, 0f), new Vector3(.2f, .73f, .2f));
    else if (asset == "galpao_folha_azul_e") Box(piece, new Vector3(.345f, 1.01f, .01f), new Vector3(.69f, 2f, .08f));
    else if (asset == "galpao_folha_azul_d") Box(piece, new Vector3(-.345f, 1.01f, .01f), new Vector3(.69f, 2f, .08f));
    else if (asset == "pier_guincho_com_gancho") Box(piece, new Vector3(0f, 1.34f, 0f), new Vector3(.3f, 2.68f, .3f));
    else if (asset == "barril_baixo" || asset == "pier_caixa_de_pesca_reaproveitada"
        || (asset.StartsWith("interior_") && asset != "interior_caderno_de_chegadas"))
    {
        var mesh = visual.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
        var center = piece.transform.InverseTransformPoint(visual.GetComponentInChildren<MeshFilter>().transform.TransformPoint(mesh.center));
        var size = piece.transform.InverseTransformVector(visual.GetComponentInChildren<MeshFilter>().transform.TransformVector(mesh.size));
        Box(piece, center, new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)));
    }
}

var lamp = new GameObject("Luz interna");
lamp.transform.SetParent(root.transform, false);
lamp.transform.localPosition = new Vector3(0f, 2.3f, -15.3f);
var light = lamp.AddComponent<Light>();
light.type = LightType.Point;
light.color = new Color(1f, .9f, .78f);
light.range = 4f;
light.intensity = .7f;

PrefabUtility.SaveAsPrefabAsset(root, prefabPath, out bool saved);
UnityEngine.Object.DestroyImmediate(root);
if (!saved) throw new IOException("Falha ao salvar " + prefabPath);

var instance = ((GameObject)PrefabUtility.InstantiatePrefab(
    AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath), scene)).transform;
// Girado 180°: o galpão fica em terra, no lugar do anterior, e o braço avança no mar.
instance.SetPositionAndRotation(new Vector3(-33.9f, 1.82f, -63.8f), Quaternion.Euler(0f, 180f, 0f));
instance.SetParent(pier, true);
instance.gameObject.SetActive(false);

// Navegação própria do piloto: ativa o cais modular, calcula e restaura.
var island = CaisModularPilot.Find("Island023");
var buildings = island.Find("Construções — 12 casas e 5 serviços");
var cast = island.Find("Elenco da ilha 045");
var residents = island.Find("Moradores060");
string[] originals = { "11 — Cais, píer e galpão Tripo", "Colisão do convés", "Colisão do galpão", "Passagem lateral",
    "Passagem do convés", "Apoio da junção do píer", "Apoio oeste do píer" };
int vertices;
try
{
    foreach (var name in originals) pier.Find(name).gameObject.SetActive(false);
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
    Directory.CreateDirectory(Path.GetDirectoryName(CaisModularPilot.ModularNavigation));
    AssetDatabase.Refresh();
    AssetDatabase.DeleteAsset(CaisModularPilot.ModularNavigation);
    AssetDatabase.CreateAsset(data, CaisModularPilot.ModularNavigation);
    vertices = sources.Count;
}
finally
{
    instance.gameObject.SetActive(false);
    foreach (var name in originals) pier.Find(name).gameObject.SetActive(true);
}
AssetDatabase.SaveAssets();
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
return $"prefab={prefabPath} pieces={manifest["instances"].Count()} navSources={vertices}";

void Box(GameObject piece, Vector3 center, Vector3 size)
{
    var box = piece.AddComponent<BoxCollider>();
    box.center = center;
    box.size = size;
}
