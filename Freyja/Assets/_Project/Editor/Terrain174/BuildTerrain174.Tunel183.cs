using Freyja.Prototype;
using UnityEditor;
using UnityEngine;

// Acessos da mina (specs 183 e 235): boca, chegadas e passagens com escurecimento (PassagemMina). A gruta
// enterrada a −24 m e a saída de pedra na ilhota vêm de BuildGruta235; o terreno não muda.
public static partial class BuildTerrain174
{
    static readonly Vector2 IsletExit = new Vector2(-1f, 92f); // perto do lote do Joaquim, fora dele

    static void PlaceTunnel183()
    {
        var root = GameObject.Find(RootName)?.transform;
        var ruin = root ? root.Find("Lotes/Ruína (entrada da mina)/Construção — Ruina_179") : null;
        if (!root || !ruin) return;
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

        // Saída na ilhota: BuildGruta235 põe a boca de pedra e ajusta estes pontos.
        var exit = Ground(root, IsletExit);
        var d = exit - door; d.y = 0; d.Normalize();
        var hatchRot = Quaternion.LookRotation(d);
        var hatchZone = Marker(mine, "Passagem — alçapão (ilhota)", exit + Vector3.up, hatchRot);
        hatchZone.gameObject.AddComponent<PassagemMina>().tamanho = new Vector3(1.4f, 2f, .8f);
        var onIslet = Marker(mine, "Chegada — na ilhota", Ground(root, ToLocal(root, exit - d * 1.9f)) + Vector3.up * .1f,
            Quaternion.LookRotation(-d));

        // Spec 235: a gruta ocupa todo o trajeto e liga as quatro passagens.
        Debug.Log(BuildGruta235.PlaceInScene());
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
