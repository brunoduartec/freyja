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
const string prefabPath = "Assets/_Project/Prefabs/Igreja_180.prefab";
// Depois de remontar, rodar Tools/Igreja180/vitrais.py, que devolve a cruz e os vitrais.
// Spec 180: só monta o prefab; a igreja entra na ilha v3 pelo gerador (lote da Igreja).
if (Application.isPlaying)
    throw new InvalidOperationException("Saia do Play Mode.");

var manifest = JObject.Parse(File.ReadAllText(environment + "Igreja180/montagem.json"));
var folders = new Dictionary<string, string>
    { { "b2", "B2Modular158" }, { "cais", "CaisModular171" }, { "a", "ArmazemModular172" }, { "m", "CasaMarcal173" }, { "g", "CasaGomes176" }, { "s", "Salao178" }, { "c", "Igreja180" } };
int solid = LayerMask.NameToLayer("CaisSolid");
var root = new GameObject("Igreja_180");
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
        // Móveis baixos com colisão até 1 m, para o jogador não subir neles (como no salão 178).
        float top = 1f / Mathf.Max(.01f, piece.transform.lossyScale.y);
        if (group is "Nave" or "Sacristia" && bounds.min.y < .2f && bounds.max.y < top)
            bounds.SetMinMax(bounds.min, new Vector3(bounds.max.x, top, bounds.max.z));
        var box = piece.AddComponent<BoxCollider>();
        box.center = bounds.center;
        box.size = bounds.size;
    }
}

// Luz interna da nave e da sacristia e as velas dos castiçais (local: x, altura, y da planta).
var warm = new Color(1f, .88f, .7f);
var flame = new Color(1f, .7f, .35f);
foreach (var (name, position, color, range, intensity) in new[] {
    ("Luz interna", new Vector3(3.6f, 3.2f, 3.0f), warm, 6f, .6f),
    ("Luz interna", new Vector3(3.6f, 3.2f, 8.0f), warm, 6f, .6f),
    ("Vela", new Vector3(2.25f, 1.6f, 11.2f), flame, 3f, .8f),
    ("Vela", new Vector3(4.95f, 1.6f, 11.2f), flame, 3f, .8f),
    ("Luz interna", new Vector3(9.0f, 2.1f, 10.35f), warm, 3.5f, .6f),
    ("Luz interna", new Vector3(3.6f, 2.3f, -1.8f), warm, 3f, .5f) })
{
    var lamp = new GameObject(name);
    lamp.transform.SetParent(root.transform, false);
    lamp.transform.localPosition = position;
    var light = lamp.AddComponent<Light>();
    light.type = LightType.Point;
    light.color = color;
    light.range = range;
    light.intensity = intensity;
}
// Marcas das janelas acesas à noite: o gerador da v3 põe aqui a luminária de janela da vila.
foreach (var (name, position) in new[] {
    ("Janela acesa — nave oeste 1", new Vector3(.12f, 1.4f, 2.7f)), ("Janela acesa — nave oeste 2", new Vector3(.12f, 1.4f, 6.3f)),
    ("Janela acesa — nave oeste 3", new Vector3(.12f, 1.4f, 9.9f)), ("Janela acesa — nave leste 1", new Vector3(7.08f, 1.4f, 2.7f)),
    ("Janela acesa — nave leste 2", new Vector3(7.08f, 1.4f, 6.3f)), ("Janela acesa — sacristia", new Vector3(10.68f, 1.4f, 10.35f)) })
{
    var mark = new GameObject(name);
    mark.transform.SetParent(root.transform, false);
    mark.transform.localPosition = position;
}

// Rampa lisa sob a soleira da torre (o piso fica 0,15 m acima do lote).
Ramp("Rampa da entrada", new Vector3(3.6f, -.15f, -4.35f), new Vector3(3.6f, 0f, -3.7f), 1.7f);

PrefabUtility.SaveAsPrefabAsset(root, prefabPath, out bool saved);
UnityEngine.Object.DestroyImmediate(root);
if (!saved) throw new IOException("Falha ao salvar " + prefabPath);
AssetDatabase.SaveAssets();
return $"prefab={prefabPath} pieces={manifest["instances"].Count()}";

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
