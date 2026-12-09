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
const string prefabPath = "Assets/_Project/Prefabs/Ruina_179.prefab";
// Spec 179: só monta o prefab; a ruína entra na ilha v3 pelo gerador (lote da ruína).
if (Application.isPlaying)
    throw new InvalidOperationException("Saia do Play Mode.");

var manifest = JObject.Parse(File.ReadAllText(environment + "Ruina179/montagem.json"));
var folders = new Dictionary<string, string>
    { { "b2", "B2Modular158" }, { "cais", "CaisModular171" }, { "a", "ArmazemModular172" }, { "m", "CasaMarcal173" }, { "g", "CasaGomes176" }, { "v", "Venda177" }, { "c", "Ruina179" }, { "t", "Tunel183" } };
int solid = LayerMask.NameToLayer("CaisSolid");
var root = new GameObject("Ruina_179");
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
        // Spec 178: móveis baixos no chão (bancos, carteiras, caixas) ganham colisão até 1 m,
        // para o protagonista não subir neles pelo degrau do CharacterController.
        float top = 1f / Mathf.Max(.01f, piece.transform.lossyScale.y);
        if (group is "Ruína" && bounds.min.y < .2f && bounds.max.y < top)
            bounds.SetMinMax(bounds.min, new Vector3(bounds.max.x, top, bounds.max.z));
        var box = piece.AddComponent<BoxCollider>();
        box.center = bounds.center;
        box.size = bounds.size;
    }
}

// Ruína sem telhado: sem luz interna nem janelas acesas.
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
