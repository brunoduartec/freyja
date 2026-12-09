using Freyja.Prototype;
using UnityEditor;
using UnityEngine;

// Spec 183: túnel da mina sob a ilha, da boca da ruína (spec 179) até a ilhota. O túnel é um volume
// enterrado a −24 m (abaixo do fundo do estreito, −16 m); o terreno não muda. Nas pontas, passagens com
// escurecimento (PassagemMina) levam da boca da ruína ao pé da descida e do alto da subida ao alçapão.
public static partial class BuildTerrain174
{
    const string TunnelPrefab = "Assets/_Project/Prefabs/Tunel_183.prefab";
    const string HatchModel = "Assets/_Project/Art/Environment/Tunel183/alcapao_ilhota.fbx";
    const float TunnelDepth = -24f;
    static readonly Vector2 IsletExit = new Vector2(-1f, 92f); // perto do lote do Joaquim, fora dele

    static void PlaceTunnel183()
    {
        var root = GameObject.Find(RootName)?.transform;
        var ruin = root ? root.Find("Lotes/Ruína (entrada da mina)/Construção — Ruina_179") : null;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TunnelPrefab);
        if (!root || !ruin || !prefab) return;
        var old = root.Find("Mina — túnel 183");
        if (old) Object.DestroyImmediate(old.gameObject);
        var mine = new GameObject("Mina — túnel 183").transform;
        mine.SetParent(root, false);

        // Boca da ruína: zona no vão da boca e chegada de volta, de costas para ela.
        var door = ruin.TransformPoint(new Vector3(6.3f, 0, 5.15f));
        var mouth = Marker(mine, "Passagem — boca da mina (ruína)", ruin.TransformPoint(new Vector3(6.3f, 1f, 4.95f)), ruin.rotation);
        mouth.gameObject.AddComponent<PassagemMina>().tamanho = new Vector3(1f, 2f, .5f);
        var backInRuin = Marker(mine, "Chegada — de volta à ruína", ruin.TransformPoint(new Vector3(6.3f, .1f, 3.9f)),
            ruin.rotation * Quaternion.Euler(0, 180, 0));

        // Saída na ilhota: alçapão no chão e chegada ao lado, olhando para longe da boca.
        var exit = Ground(root, IsletExit);
        var d = exit - door; d.y = 0; d.Normalize();
        var hatchRot = Quaternion.LookRotation(d);
        var hatch = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HatchModel), mine);
        hatch.name = "Alçapão da mina (ilhota)";
        hatch.transform.SetPositionAndRotation(exit, hatchRot);
        var hatchZone = Marker(mine, "Passagem — alçapão (ilhota)", exit + Vector3.up, hatchRot);
        hatchZone.gameObject.AddComponent<PassagemMina>().tamanho = new Vector3(1.4f, 2f, .8f);
        var onIslet = Marker(mine, "Chegada — na ilhota", Ground(root, ToLocal(root, exit - d * 1.9f)) + Vector3.up * .1f,
            Quaternion.LookRotation(-d));

        // Túnel: eixo local +X da boca da ruína para a ilhota, linha central em z 2,7, piso a −24 m.
        var rot = Quaternion.LookRotation(d) * Quaternion.Euler(0, -90, 0);
        var start = new Vector3(door.x, root.TransformPoint(new Vector3(0, TunnelDepth, 0)).y, door.z);
        var tunnel = (GameObject)PrefabUtility.InstantiatePrefab(prefab, mine);
        tunnel.transform.SetPositionAndRotation(start - rot * new Vector3(0, 0, 2.7f), rot);

        Link(mouth, tunnel.transform.Find("Chegada — vindo da ruína"));
        Link(tunnel.transform.Find("Passagem — volta à ruína"), backInRuin);
        Link(tunnel.transform.Find("Passagem — sobe à ilhota"), onIslet);
        Link(hatchZone, tunnel.transform.Find("Chegada — vindo da ilhota"));
    }

    static Transform Marker(Transform parent, string name, Vector3 position, Quaternion rotation)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.SetPositionAndRotation(position, rotation);
        return t;
    }

    static void Link(Transform zone, Transform target)
    {
        var p = zone ? zone.GetComponent<PassagemMina>() : null;
        if (p) p.destino = target;
    }

    static Vector2 ToLocal(Transform root, Vector3 world)
    {
        var l = root.InverseTransformPoint(world);
        return new Vector2(l.x, l.z);
    }

    static Vector3 Ground(Transform root, Vector2 local)
    {
        var top = root.TransformPoint(new Vector3(local.x, 120f, local.y));
        Physics.SyncTransforms();
        return Physics.Raycast(top, Vector3.down, out var hit, 300f, ~0, QueryTriggerInteraction.Ignore)
            ? hit.point : root.TransformPoint(new Vector3(local.x, 0, local.y));
    }
}
