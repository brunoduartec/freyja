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
const string prefabPath = "Assets/_Project/Prefabs/Tunel_183.prefab";
// Spec 183: só monta o prefab; o gerador da v3 o enterra entre a ruína e a ilhota e liga as passagens.
if (Application.isPlaying)
    throw new InvalidOperationException("Saia do Play Mode.");

var manifest = JObject.Parse(File.ReadAllText(environment + "Tunel183/montagem.json"));
var folders = new Dictionary<string, string>
    { { "b2", "B2Modular158" }, { "cais", "CaisModular171" }, { "a", "ArmazemModular172" }, { "m", "CasaMarcal173" }, { "g", "CasaGomes176" }, { "t", "Tunel183" }, { "r", "Tunel183Rustico" } };
int solid = LayerMask.NameToLayer("CaisSolid");
var root = new GameObject("Tunel_183");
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
    // A galeria tem faces dos dois lados: sem sombra própria (manchas escuras), só recebe a dos lampiões.
    if (asset.StartsWith("galeria"))
        foreach (var r in visual.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

    var filters = visual.GetComponentsInChildren<MeshFilter>(true);
    if (asset.EndsWith("_colisao"))
        foreach (var r in visual.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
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
        if (group == "Objetos" && bounds.min.y < .2f && bounds.max.y < top)
            bounds.SetMinMax(bounds.min, new Vector3(bounds.max.x, top, bounds.max.z));
        var box = piece.AddComponent<BoxCollider>();
        box.center = bounds.center;
        box.size = bounds.size;
    }
}

// Lampiões velhos da mina (posições da chama vindas do layout: x, altura, y), fracos e quentes; entre eles fica escuro.
foreach (var spot in manifest["lamps"])
{
    var lamp = new GameObject("Lampião");
    lamp.transform.SetParent(root.transform, false);
    lamp.transform.localPosition = new Vector3((float)spot[0], (float)spot[1], (float)spot[2]);
    var light = lamp.AddComponent<Light>();
    light.type = LightType.Point;
    light.color = new Color(1f, .74f, .46f);
    light.range = 5f;
    light.intensity = 1.35f;
    light.shadows = LightShadows.Hard;
}
// Passagens: zonas nas pontas (o gerador liga o destino) e pontos de chegada. Giro Unity: 90 olha para +X.
foreach (var (name, position, yaw, zone) in new[] {
    ("Passagem — volta à ruína", new Vector3(.6f, 3.0f, 2.7f), 0f, true),
    ("Chegada — vindo da ruína", new Vector3(4.6f, .1f, 2.7f), 90f, false),
    ("Passagem — sobe à ilhota", new Vector3(51.6f, 3.0f, 2.7f), 0f, true),
    ("Chegada — vindo da ilhota", new Vector3(47.6f, .1f, 2.7f), -90f, false) })
{
    var mark = new GameObject(name);
    mark.transform.SetParent(root.transform, false);
    mark.transform.localPosition = position;
    mark.transform.localRotation = Quaternion.Euler(0, yaw, 0);
    if (zone) mark.AddComponent<Freyja.Prototype.PassagemMina>().tamanho = new Vector3(.8f, 2f, 1.8f);
}

// O túnel fica abaixo do mar: a sessão não deve recuperar o jogador como se tivesse caído.
root.AddComponent<Freyja.Prototype.VolumeSubterraneo>();
// Lá dentro é escuro: sem céu nem sol, névoa escura; só os lampiões e a luz do jogador.
root.AddComponent<Freyja.Prototype.LuzDeMina>();

// Rampas lisas sob o piso irregular das pontas da galeria.
Ramp("Rampa da descida", new Vector3(.2f, 2.0f, 2.7f), new Vector3(3.6f, 0f, 2.7f), 1.7f);
Ramp("Rampa da subida", new Vector3(48.6f, 0f, 2.7f), new Vector3(52.0f, 2.0f, 2.7f), 1.7f);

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
