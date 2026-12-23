using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Freyja.Environment;

// Spec 191: praia de pescadores na ilha v3. Barcos (cópias dos do cais) puxados para a areia, objetos de pesca
// provisórios feitos de primitivas (caixas, rede em estacas, troncos, conchas) e capim de duna na borda
// areia/grama, num CoastalGrass próprio. Tudo em coordenadas locais da ilha v3.
public static partial class BuildTerrain174
{
    const string BeachPropsName = "Praia — objetos de pesca";
    const string DunaName = "Capim de duna";

    static Material PropMat(string name, Color c)
    {
        string path = Data + "Praia191_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
        m.color = c; m.SetFloat("_Glossiness", 0.05f); EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Prim(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 euler, Vector3 scale, Material mat, bool solid = false)
    {
        var go = GameObject.CreatePrimitive(type); go.name = name; go.transform.SetParent(parent, false);
        go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(euler); go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        var col = go.GetComponent<Collider>();
        if (solid) go.layer = 8; else Object.DestroyImmediate(col);
        return go;
    }

    const string NetArt = "Assets/_Project/Art/Props/Rede230/";

    // Modelos de Source/Blender/Rede230/build.py. (x, z) é o meio do varal; o monte fica 1,6 m à frente.
    static void BeachNet(Transform parent, float x, float z, System.Func<float, float, float> ground)
    {
        Transform Model(string asset, string name, float px, float pz)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(NetArt + asset + ".fbx"), parent);
            go.name = name; go.transform.localPosition = new Vector3(px, ground(px, pz), pz);
            return go.transform;
        }
        void Solid(Transform model, string name, Vector3 center, Vector3 size)
        {
            var child = new GameObject(name) { layer = 8 }.transform; child.SetParent(model, false);
            var box = child.gameObject.AddComponent<BoxCollider>(); box.center = center; box.size = size;
        }
        var rack = Model("Rede_Varal", "Rede — varal", x, z);
        rack.localRotation = Quaternion.Euler(0, 180, 0); // barriga da rede para o lado da câmera
        foreach (float side in new[] { -2.02f, 2.02f }) Solid(rack, "Colisão — estaca", new Vector3(side, 0.75f, 0), new Vector3(0.18f, 1.6f, 0.18f));
        Solid(rack, "Colisão — pano", new Vector3(0, 0.75f, 0), new Vector3(3.8f, 1.2f, 0.18f));
        // Mais alto que o degrau do agente (0,4 m), para a malha contornar o monte.
        Solid(Model("Rede_MontePraia", "Rede — monte", x - 0.4f, z - 1.6f), "Colisão — monte", new Vector3(0, 0.25f, 0), new Vector3(1.25f, 0.5f, 0.75f));
    }

    static void BeachProps()
    {
        var parent = new GameObject(BeachPropsName).transform; parent.SetParent(root, false);
        var rng = new System.Random(191);
        float G(float x, float z) => Height(x, z);

        // Barcos: cópias dos do cais, sem o balanço do MooredBoat, com colisão em caixa.
        foreach (var (nm, x, z, yaw, roll) in new[] { ("Barco do pescador", 31f, -40.5f, 200f, 5f), ("Bote dos visitantes", 35.5f, -38.6f, 165f, -8f) })
        {
            var src = root.Find(nm); if (!src) { Debug.LogWarning("Spec 191: barco ausente " + nm); continue; }
            var copy = Object.Instantiate(src.gameObject, parent); copy.name = nm + " (na areia)";
            foreach (var mb in copy.GetComponentsInChildren<MooredBoat>(true)) Object.DestroyImmediate(mb);
            var mf = copy.GetComponentInChildren<MeshFilter>();
            copy.transform.position = root.TransformPoint(new Vector3(x, G(x, z) + 0.05f, z));
            copy.transform.rotation = root.rotation * Quaternion.Euler(0, yaw, roll);
            var b = mf.sharedMesh.bounds;
            var bc = mf.gameObject.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = b.size; mf.gameObject.layer = 8;
        }

        // Caixas de peixe empilhadas.
        var wood = PropMat("Madeira", new Color(0.55f, 0.38f, 0.24f)); var blue = PropMat("CaixaAzul", new Color(0.22f, 0.45f, 0.62f));
        float cx = 27.5f, cz = -38.5f, ch = G(cx, cz);
        Prim(parent, "Caixa A", PrimitiveType.Cube, new Vector3(cx, ch + 0.2f, cz), new Vector3(0, 12, 0), new Vector3(0.6f, 0.4f, 0.45f), wood, true);
        Prim(parent, "Caixa B", PrimitiveType.Cube, new Vector3(cx + 0.15f, ch + 0.6f, cz + 0.05f), new Vector3(0, -8, 0), new Vector3(0.6f, 0.4f, 0.45f), blue);
        Prim(parent, "Caixa C", PrimitiveType.Cube, new Vector3(cx + 0.75f, ch + 0.2f, cz - 0.2f), new Vector3(0, 30, 0), new Vector3(0.6f, 0.4f, 0.45f), wood, true);

        // Spec 238: rede secando num varal de 4 m, com o monte no chão.
        BeachNet(parent, 9f, -36.9f, G);

        // Troncos trazidos pelo mar.
        var drift = PropMat("Tronco", new Color(0.62f, 0.55f, 0.47f));
        foreach (var (x, z, len, yaw) in new[] { (13f, -40.2f, 2.6f, 25f), (-2f, -42f, 1.8f, -40f) })
        {
            float y = G(x, z) + 0.06f;
            Prim(parent, "Tronco", PrimitiveType.Cylinder, new Vector3(x, y, z), new Vector3(90, yaw, 0), new Vector3(0.16f, len / 2, 0.16f), drift);
            Prim(parent, "Galho", PrimitiveType.Cylinder, new Vector3(x, y, z) + Quaternion.Euler(0, yaw, 0) * new Vector3(0.1f, 0, len * 0.3f), new Vector3(90, yaw + 35, 0), new Vector3(0.08f, len / 6, 0.08f), drift);
        }

        // Conchas.
        var shellW = PropMat("ConchaBranca", new Color(0.96f, 0.93f, 0.86f)); var shellP = PropMat("ConchaRosa", new Color(0.93f, 0.76f, 0.70f));
        for (int i = 0; i < 16; i++)
        {
            float x = 20 + (float)(rng.NextDouble() * 10 - 5), z = -43.2f + (float)(rng.NextDouble() * 3 - 1.5);
            if (Height(x, z) < 0.15f) continue;
            Prim(parent, "Concha", PrimitiveType.Sphere, new Vector3(x, G(x, z) + 0.02f, z), new Vector3(0, rng.Next(360), 0), new Vector3(0.14f, 0.05f, 0.11f), i % 3 == 0 ? shellP : shellW);
        }
        ambienteRep["praia_objetos"] = parent.childCount;
    }

    // Capim de duna: tufos do CoastalGrass em manchas na borda areia/grama; layout próprio, componente copiado do "Grama v3".
    static int DunaV3()
    {
        var main = root.Find("Grama v3 (CoastalGrass)")?.GetComponent<CoastalGrass>();
        if (!main) { Debug.LogWarning("Spec 191: 'Grama v3 (CoastalGrass)' ausente; capim de duna não gerado."); return 0; }
        var fbx = AssetDatabase.LoadAllAssetsAtPath(GrassArt + "CoastalGrass.fbx").OfType<Mesh>().ToArray();
        var meshes = new[] { "CoastalTuftFan", "CoastalTuftTall", "CoastalTuftSimple" }.Select(n => fbx.Single(m => m.name == n)).ToArray();
        var rng = new System.Random(191); const float cell = 8f;
        var cells = new Dictionary<(int, int), (List<Matrix4x4>[] v, Bounds b)>(); int total = 0, patches = 0;
        for (int tries = 0; tries < 400 && patches < 26; tries++)
        {
            var c = new Vector2(Mathf.Lerp(-6, 38, (float)rng.NextDouble()), Mathf.Lerp(-35.5f, -31.5f, (float)rng.NextDouble()));
            float hc = Height(c.x, c.y);
            if (hc < 0.5f || NearRoad(c) < 2f || InLot(c, 1f)) continue;
            patches++; int n = 4 + rng.Next(7);
            for (int j = 0; j < n; j++)
            {
                var p = c + new Vector2((float)(rng.NextDouble() * 1.6 - 0.8), (float)(rng.NextDouble() * 1.2 - 0.6));
                float h = Height(p.x, p.y); if (h < 0.4f) continue;
                int variant = rng.Next(meshes.Length); float s = 1.8f + 1.2f * (float)rng.NextDouble();
                var world = Origin + new Vector3(p.x, h - 0.03f, p.y);
                var m = Matrix4x4.TRS(world, Quaternion.Euler(0, rng.Next(360), 0), new Vector3(s, s * (1.1f + 0.5f * (float)rng.NextDouble()), s));
                var key = (Mathf.FloorToInt(world.x / cell), Mathf.FloorToInt(world.z / cell));
                if (!cells.TryGetValue(key, out var cc)) cc = (meshes.Select(_ => new List<Matrix4x4>()).ToArray(), new Bounds(world, Vector3.zero));
                cc.v[variant].Add(m);
                var mb = meshes[variant].bounds; float rad = s * 1.6f * (mb.center.magnitude + mb.extents.magnitude) + CoastalGrassLayout.MaxWindBend;
                cc.b.Encapsulate(new Bounds(world, Vector3.one * 2 * rad)); cells[key] = cc; total++;
            }
        }
        var packed = cells.Values.Select(c => new CoastalGrassLayout.Cell
        {
            Bounds = c.b,
            Batches = c.v.SelectMany((list, mi) => Enumerable.Range(0, (list.Count + CoastalGrassLayout.MaxBatchSize - 1) / CoastalGrassLayout.MaxBatchSize)
                .Select(bi => new CoastalGrassLayout.Batch { MeshIndex = mi, Instances = list.GetRange(bi * CoastalGrassLayout.MaxBatchSize, Mathf.Min(CoastalGrassLayout.MaxBatchSize, list.Count - bi * CoastalGrassLayout.MaxBatchSize)).ToArray() })).ToArray()
        }).ToArray();
        string path = Data + "DunaV3Layout.asset";
        var layout = AssetDatabase.LoadAssetAtPath<CoastalGrassLayout>(path);
        if (!layout) { layout = ScriptableObject.CreateInstance<CoastalGrassLayout>(); AssetDatabase.CreateAsset(layout, path); }
        layout.SetCells(packed); EditorUtility.SetDirty(layout);
        var go = new GameObject(DunaName); go.transform.SetParent(root, false); go.layer = main.gameObject.layer; go.transform.position = Vector3.zero;
        var cg = go.AddComponent<CoastalGrass>(); EditorUtility.CopySerialized(main, cg);
        var so = new SerializedObject(cg); so.FindProperty("layout").objectReferenceValue = layout; so.ApplyModifiedPropertiesWithoutUndo();
        ambienteRep["capim_duna"] = total;
        return total;
    }
}
