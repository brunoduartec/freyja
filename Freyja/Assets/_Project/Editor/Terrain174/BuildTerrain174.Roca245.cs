using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Freyja.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Roça do leste (spec 245): alarga a ilha sobre o mar, aplaina e lavra um campo, planta e refaz a malha de caminhada.
// O gerador usa a mesma conta (Farm), então a ilha refeita do zero sai com o campo no lugar.
public static partial class BuildTerrain174
{
    const string FarmPlan = "Assets/_Project/Data/Roca245/roca.json", FarmKit = "Assets/_Project/Resources/Oficios/Pecas.fbx",
        FarmPaint = "Assets/_Project/Resources/Oficios/Tinta.mat", FarmTrail = "trilha_roca", FarmName = "Roça 245";
    // Daqui para leste a ilha pode crescer. Para oeste o campo só aplaina o que já existe.
    const float ShoreFrom = 41f, ShoreTo = 45f;
    static Lot farm;

    [Serializable] class FarmDocument { public float x, z, width, depth, height; public FarmItem[] items; }
    [Serializable] class FarmItem { public string name; public float x, z, yaw, scale; public bool solid; }

    static float Farm(float x, float z, float h)
    {
        if (farm == null) return h;
        var p = new Vector2(x, z);
        // Aterro com contorno irregular, descendo ao fundo do mar como o resto da costa.
        float angle = Mathf.Atan2(z - farm.c.y, x - farm.c.x);
        float shore = Mathf.Max(0f, RectDist(p, farm.c, farm.w + 2f, farm.d + 2f) + .9f * Mathf.Sin(3f * angle + .6f) + .6f * Mathf.Sin(7f * angle + 2f));
        float land = Mathf.Lerp(Mathf.Lerp(farm.y, Sea, S(0f, 10f, shore)), BaseY + .05f, S(8f, 20f, shore));
        h = Mathf.Max(h, Mathf.Lerp(BaseY, land, S(ShoreFrom, ShoreTo, x)));
        // Campo plano, sem mexer nas casas nem nas trilhas vizinhas.
        float flat = 1f - S(1f, 3.5f, RectDist(p, farm.c, farm.w, farm.d));
        foreach (var lot in lots) flat *= S(.5f, 1.5f, RectDist(p, lot.c, lot.w, lot.d));
        foreach (var road in roads.Where(road => road.name != FarmTrail)) flat *= S(road.width * .5f, road.width * .5f + 1.8f, RoadSample(road, p).Item1);
        return Mathf.Lerp(h, farm.y, flat);
    }

    [MenuItem("Freyja/Roça 245/Montar a roça do leste")]
    public static void MenuFarm() => Debug.Log(BuildFarm());

    /// <summary>Pode repetir: o aterro só entra uma vez e as plantas são trocadas.</summary>
    public static string BuildFarm()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "Ilha_Principal") throw new InvalidOperationException("Abra Ilha_Principal em Edit Mode.");
        var island = scene.GetRootGameObjects().FirstOrDefault(item => item.name == RootName)?.transform;
        var terrain = island ? island.Find("Terreno v3 (heightmap)")?.GetComponent<Terrain>() : null;
        var lotsRoot = island ? island.Find("Lotes") : null;
        if (!terrain || !lotsRoot) throw new InvalidOperationException("Terreno ou lotes da ilha v3 ausentes.");
        Load(); ResolveLevels();
        if (farm == null) throw new InvalidOperationException("layout.json sem a Roça.");
        var plan = JsonUtility.FromJson<FarmDocument>(File.ReadAllText(FarmPlan));

        bool widened = WidenIsland(terrain, island);
        int hidden = ClearField(island, lotsRoot, terrain);
        PlantField(island, lotsRoot, terrain, plan);
        int grass = KeepGrassAway(island);
        IslandWaypointSetup.BakeNavMesh();
        EditorSceneManager.MarkSceneDirty(scene);
        return $"Roça 245: terreno {(widened ? "alargado" : "já estava pronto")}, {plan.items.Length} peças, {hidden} plantas soltas desligadas, {grass} áreas sem capim, malha refeita. Salve a cena.";
    }

    static bool WidenIsland(Terrain terrain, Transform island)
    {
        TerrainData data = terrain.terrainData;
        if (data.heightmapResolution != Res || data.alphamapResolution != AlphaRes || data.alphamapLayers < 5) throw new InvalidOperationException("Terrain174 incompatível.");
        // O canto leste do campo era mar. Se já está na altura, o aterro foi feito.
        float corner = data.GetInterpolatedHeight(Mathf.InverseLerp(MinX, MaxX, farm.c.x + farm.w * .45f), Mathf.InverseLerp(MinZ, MaxZ, farm.c.y)) + BaseY;
        if (Mathf.Abs(corner - farm.y) < .05f) return false;

        Undo.RegisterCompleteObjectUndo(data, "Roça 245");
        int x0 = Mathf.FloorToInt(Mathf.InverseLerp(MinX, MaxX, farm.c.x - farm.w) * (Res - 1)), z0 = Mathf.FloorToInt(Mathf.InverseLerp(MinZ, MaxZ, farm.c.y - 32f) * (Res - 1));
        int z1 = Mathf.CeilToInt(Mathf.InverseLerp(MinZ, MaxZ, farm.c.y + 32f) * (Res - 1)), width = Res - x0, depth = z1 - z0;
        float[,] before = data.GetHeights(x0, z0, width, depth), after = (float[,])before.Clone();
        for (int z = 0; z < depth; z++)
            for (int x = 0; x < width; x++)
                after[z, x] = Mathf.Clamp01((Farm(Across(x0 + x, Res), Along(z0 + z, Res), before[z, x] * SizeY + BaseY) - BaseY) / SizeY);
        data.SetHeights(x0, z0, after);
        Reseat(island, before, after, x0, z0);

        // Mesma regra de pintura do gerador, só onde o chão mudou: 0 grama, 1 areia, 3 terra.
        float[,,] paint = data.GetAlphamaps(x0, z0, AlphaRes - x0, depth);
        int layers = data.alphamapLayers;
        Road trail = roads.First(road => road.name == FarmTrail);
        for (int z = 1; z < depth - 1; z++)
            for (int x = 1; x < AlphaRes - x0; x++)
            {
                var p = new Vector2(Across(x0 + x, AlphaRes), Along(z0 + z, AlphaRes));
                float tilled = 1f - S(.2f, .7f, RectDist(p, farm.c, farm.w, farm.d)), trod = 1f - S(trail.width * .5f - .2f, trail.width * .5f + .2f, RoadSample(trail, p).Item1);
                bool moved = Mathf.Abs(after[z, x] - before[z, x]) * SizeY > .02f;
                if (!moved)
                {
                    float over = Mathf.Max(tilled, trod);
                    if (over <= 0f) continue;
                    for (int i = 0; i < layers; i++) paint[z, x, i] = Mathf.Lerp(paint[z, x, i], i == 3 ? 1f : 0f, over);
                    continue;
                }
                int right = Mathf.Min(x + 1, width - 1);
                float slopeX = (after[z, right] - after[z, x - 1]) * SizeY / ((right - x + 1) * (MaxX - MinX) / (Res - 1)), slopeZ = (after[z + 1, x] - after[z - 1, x]) * SizeY / (2f * (MaxZ - MinZ) / (Res - 1));
                float slope = Mathf.Atan(Mathf.Sqrt(slopeX * slopeX + slopeZ * slopeZ)) * Mathf.Rad2Deg, h = after[z, x] * SizeY + BaseY;
                float deep = 1f - S(-2.6f, -1f, h);
                float soil = Mathf.Max(Mathf.Max(tilled, trod), Mathf.Max(deep, S(26f, 36f, slope) * S(2f, 5f, RectDist(p, farm.c, farm.w, farm.d))));
                float sand = (1f - S(.8f, 2f, h)) * (1f - S(18f, 28f, slope)) * (1f - deep) * (1f - soil);
                for (int i = 0; i < layers; i++) paint[z, x, i] = i == 3 ? soil : i == 1 ? sand : i == 0 ? Mathf.Max(0f, 1f - soil - sand) : 0f;
            }
        data.SetAlphamaps(x0, z0, paint);
        terrain.Flush();
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssetIfDirty(data);
        return true;
    }

    // As plantas em volta do campo acompanham o chão que subiu ou desceu.
    static void Reseat(Transform island, float[,] before, float[,] after, int x0, int z0)
    {
        foreach (string group in new[] { "Matas", "Arbustos", "Flores" })
        {
            Transform plants = island.Find(group);
            if (!plants) continue;
            foreach (Transform plant in plants)
            {
                int x = Mathf.RoundToInt((plant.position.x - Origin.x - MinX) / (MaxX - MinX) * (Res - 1)) - x0, z = Mathf.RoundToInt((plant.position.z - Origin.z - MinZ) / (MaxZ - MinZ) * (Res - 1)) - z0;
                if (x < 0 || z < 0 || x >= after.GetLength(1) || z >= after.GetLength(0)) continue;
                float moved = (after[z, x] - before[z, x]) * SizeY;
                if (Mathf.Abs(moved) < .03f) continue;
                Undo.RecordObject(plant, "Roça 245");
                plant.position += Vector3.up * moved;
            }
        }
    }

    static float Across(int cell, int cells) => Mathf.Lerp(MinX, MaxX, cell / (cells - 1f));
    static float Along(int cell, int cells) => Mathf.Lerp(MinZ, MaxZ, cell / (cells - 1f));

    // Flores, moitas e pedras soltas dentro do campo saem de vista. Nada é apagado.
    static int ClearField(Transform island, Transform lotsRoot, Terrain terrain)
    {
        int count = 0;
        foreach (var item in island.GetComponentsInChildren<MeshRenderer>())
        {
            if (item.transform.IsChildOf(lotsRoot) || item.transform.IsChildOf(terrain.transform)) continue;
            Transform top = item.transform;
            while (top.parent && top.parent != island) top = top.parent;
            Bounds bounds = item.bounds;
            var at = new Vector2(bounds.center.x - Origin.x, bounds.center.z - Origin.z);
            if (top.name.StartsWith(FarmName) || bounds.size.x > 6f || bounds.size.z > 6f || RectDist(at, farm.c, farm.w, farm.d) > .5f) continue;
            Undo.RecordObject(item.gameObject, "Roça 245");
            item.gameObject.SetActive(false);
            count++;
        }
        return count;
    }

    static void PlantField(Transform island, Transform lotsRoot, Terrain terrain, FarmDocument plan)
    {
        var kit = AssetDatabase.LoadAssetAtPath<GameObject>(FarmKit);
        var paint = AssetDatabase.LoadAssetAtPath<Material>(FarmPaint);
        if (!kit || !paint) throw new InvalidOperationException("Peças da roça ausentes: " + FarmKit);
        // O que fica em Lotes barra a caminhada. A terra sem planta fica fora, para se poder pisar.
        Transform crops = Renew(lotsRoot, FarmName), soil = Renew(island, FarmName + " — terra");
        foreach (FarmItem item in plan.items)
        {
            Transform model = kit.transform.Find(item.name);
            if (!model) throw new InvalidOperationException("Peça ausente em Pecas.fbx: " + item.name);
            bool bare = item.name is "Leira" or "Leira_Mudas", row = item.name.StartsWith("Leira");
            var piece = new GameObject(item.name);
            piece.transform.SetParent(bare ? soil : crops, false);
            var at = new Vector3(Origin.x + plan.x + item.x, 0f, Origin.z + plan.z + item.z);
            at.y = terrain.SampleHeight(at) + terrain.transform.position.y;
            piece.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, item.yaw, 0f));
            piece.transform.localScale = Vector3.one * item.scale;
            var shape = UnityEngine.Object.Instantiate(model.gameObject, piece.transform);
            shape.name = "Forma";
            shape.transform.localPosition = Vector3.zero;
            var renderer = shape.GetComponent<Renderer>();
            renderer.sharedMaterial = paint;
            Bounds bounds = shape.GetComponent<MeshFilter>().sharedMesh.bounds;
            if (row || item.solid)
            {
                var box = piece.AddComponent<BoxCollider>();
                Matrix4x4 toPiece = piece.transform.worldToLocalMatrix * shape.transform.localToWorldMatrix;
                Vector3 size = toPiece.MultiplyVector(bounds.size), center = toPiece.MultiplyPoint3x4(bounds.center);
                size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
                // Entre dois canteiros precisa caber uma pessoa: o corpo da planta é mais estreito que a terra.
                if (row) { size = new Vector3(1.9f, bare ? .13f : Mathf.Max(.5f, center.y + size.y * .5f), bare ? .46f : .30f); center = new Vector3(0f, size.y * .5f, 0f); }
                box.size = size;
                box.center = center;
            }
            foreach (Transform part in piece.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic);
        }
    }

    static Transform Renew(Transform parent, string name)
    {
        Transform old = parent.Find(name);
        if (old) Undo.DestroyObjectImmediate(old.gameObject);
        var made = new GameObject(name);
        made.transform.SetParent(parent, false);
        made.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Undo.RegisterCreatedObjectUndo(made, "Roça 245");
        return made.transform;
    }

    static int KeepGrassAway(Transform island)
    {
        Transform areas = Renew(island, FarmName + " — sem capim");
        Road trail = roads.First(road => road.name == FarmTrail);
        int count = 0;
        foreach (var grass in UnityEngine.Object.FindObjectsByType<CoastalGrass>(FindObjectsSortMode.None))
        {
            // O capim guarda a altura antiga: sai também da faixa em volta, onde o chão mudou.
            Bare(areas, grass, farm.c, 0f, new Vector3(farm.w + 4.4f, 8f, farm.d + 4.4f));
            for (int i = 1; i < trail.pts.Count; i++)
            {
                Vector2 a = trail.pts[i - 1], b = trail.pts[i];
                Bare(areas, grass, (a + b) / 2f, Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg, new Vector3(trail.width, 6f, Vector2.Distance(a, b)));
            }
            count += trail.pts.Count;
        }
        return count;
    }

    static void Bare(Transform parent, CoastalGrass grass, Vector2 center, float yaw, Vector3 size)
    {
        var area = new GameObject("Sem capim");
        area.transform.SetParent(parent, false);
        area.transform.SetPositionAndRotation(new Vector3(Origin.x + center.x, farm.y, Origin.z + center.y), Quaternion.Euler(0f, yaw, 0f));
        area.AddComponent<GrassExclusionVolume>().Configure(grass, Vector3.zero, size);
    }
}
