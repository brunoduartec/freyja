// Spec 174 — terreno da ilha gerado a partir da planta v3.
// Fonte única: specs/174-terreno-ilha-v3/layout.json e alturas-atuais-5m.json.
// Menu: Freyja/Terreno 174/Gerar ilha v3. Rodar em Edit Mode com a cena Ilha_Principal aberta.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildTerrain174
{
    const string RootName = "Ilha v3 — teste";
    const string Kit = "Assets/_Project/Art/Environment/Terrain/Terrain020/";
    const string Data = "Assets/_Project/Data/Terrain174/";
    public static readonly Vector3 Origin = new Vector3(400, 0, 0);
    // 08/12/2026: terreno com blocos do tamanho dos lotes (só volume, para dimensão). Matas e marcadores desligados.
    public static bool GerarConstrucoes = true, GerarMatas = false, GerarMarcadores = false;

    // Área do heightmap (coordenadas da planta, metros).
    const float MinX = -75, MaxX = 75, MinZ = -72, MaxZ = 116;
    const float BaseY = -4, SizeY = 46;
    const int Res = 513, AlphaRes = 512;
    const float Sea = -2.5f;

    static float IsleX = 4, IsleZ = 96;
    static string SpecDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../specs/174-terreno-ilha-v3"));

    class Lot { public string name, type; public Vector2 c; public float w, d, y; public float yaw; public bool walled; }
    class Road { public string name; public List<Vector2> pts = new List<Vector2>(); public List<float> ys = new List<float>(); public float width; }

    static Dictionary<(int, int), float> grid;
    static List<Lot> lots;
    static List<Road> roads;
    static Lot largo, horta, joaquim;
    static List<Lot> terraces = new List<Lot>();
    static List<Vector2[]> forests;
    static Vector2[] beach =
    {
        new Vector2(-8,-34), new Vector2(20,-33), new Vector2(42,-27), new Vector2(47,-22),
        new Vector2(48,-30), new Vector2(40,-40), new Vector2(10,-45), new Vector2(-8,-45)
    };
    static Transform root;

    // ---------- leitura ----------
    static void Load()
    {
        var alt = JArray.Parse(File.ReadAllText(Path.Combine(SpecDir, "alturas-atuais-5m.json")));
        grid = new Dictionary<(int, int), float>();
        foreach (var p in alt) grid[((int)p[0], (int)p[1])] = (float)p[2];
        // Fecha buracos internos (peças faltantes) com a média dos vizinhos.
        for (int pass = 0; pass < 2; pass++)
        {
            var add = new Dictionary<(int, int), float>();
            for (int x = -55; x <= 50; x += 5)
                for (int z = -55; z <= 50; z += 5)
                {
                    if (grid.ContainsKey((x, z))) continue;
                    var n = new[] { (x + 5, z), (x - 5, z), (x, z + 5), (x, z - 5) }.Where(grid.ContainsKey).Select(k => grid[k]).ToList();
                    if (n.Count >= 3) add[(x, z)] = n.Average();
                }
            foreach (var kv in add) grid[kv.Key] = kv.Value;
        }

        var layout = JObject.Parse(File.ReadAllText(Path.Combine(SpecDir, "layout.json")));
        lots = layout["lotes"].Select(l => new Lot
        {
            name = (string)l["nome"], type = (string)l["tipo"],
            c = new Vector2((float)l["x"], (float)l["z"]), w = (float)l["largura"], d = (float)l["profundidade"]
        }).ToList();
        joaquim = lots.FirstOrDefault(l => l.name.StartsWith("Joaquim"));
        foreach (var o in layout["outros"])
        {
            var n = (string)o["nome"];
            if (n == "Largo") largo = new Lot { name = n, c = new Vector2((float)o["x"], (float)o["z"]), w = (float)o["largura"], d = (float)o["profundidade"], type = "praca" };
            if (n == "Ilhota") { IsleX = (float)o["x"]; IsleZ = (float)o["z"]; }
            if (n == "Horta") horta = new Lot { name = n, c = new Vector2((float)o["x"], (float)o["z"]), w = (float)o["largura"], d = (float)o["profundidade"], type = "horta" };
        }
        // Horta em dois terraços (metade sul mais baixa, metade norte mais alta), com muro de arrimo na borda baixa.
        terraces.Clear();
        if (horta != null)
        {
            terraces.Add(new Lot { name = "Horta (terraço sul)", type = "horta", c = horta.c + new Vector2(0, -horta.d / 4), w = horta.w, d = horta.d / 2, walled = true });
            terraces.Add(new Lot { name = "Horta (terraço norte)", type = "horta", c = horta.c + new Vector2(0, horta.d / 4), w = horta.w, d = horta.d / 2, walled = true });
        }
        foreach (var l in lots) if (l.name.StartsWith("Salão")) l.walled = true;
        roads = new List<Road>();
        foreach (var kv in (JObject)layout["caminhos"])
        {
            var r = new Road { name = kv.Key, width = kv.Key == "cais_largo" ? 3.6f : 2.6f };
            foreach (var p in kv.Value) r.pts.Add(new Vector2((float)p[0], (float)p[1]));
            roads.Add(r);
        }
        forests = ((JObject)layout["matas"]).Properties().Select(p => p.Value.Select(v => new Vector2((float)v[0], (float)v[1])).ToArray()).ToList();
    }

    // ---------- relevo ----------
    static float GridAt(int x, int z) => grid.TryGetValue((x, z), out var y) ? y : Sea;

    // Relevo atual, bilinear sobre a grade de 5 m, descendo ao mar fora dela.
    static float Base(float x, float z)
    {
        float gx = Mathf.Clamp(x, -55, 50), gz = Mathf.Clamp(z, -55, 50);
        int x0 = Mathf.FloorToInt((gx + 55) / 5) * 5 - 55, z0 = Mathf.FloorToInt((gz + 55) / 5) * 5 - 55;
        x0 = Mathf.Min(x0, 45); z0 = Mathf.Min(z0, 45);
        float tx = S(0, 1, (gx - x0) / 5), tz = S(0, 1, (gz - z0) / 5);
        float h = Mathf.Lerp(Mathf.Lerp(GridAt(x0, z0), GridAt(x0 + 5, z0), tx), Mathf.Lerp(GridAt(x0, z0 + 5), GridAt(x0 + 5, z0 + 5), tx), tz);
        // Montanha ao norte (pedido de 08/12): pico de ~37 m a noroeste do mirante, encosta descendo até a vila.
        h += Mountain(x, z);
        // Fora da grade: falésia/praia descendo ao mar em 12 m.
        float outside = new Vector2(Mathf.Max(0, Mathf.Abs(x + 2.5f) - 52.5f), Mathf.Max(0, Mathf.Abs(z + 2.5f) - 52.5f)).magnitude;
        // Ao norte a montanha desce mais devagar (20 m) até o mar; nos outros lados, 12 m.
        h = Mathf.Lerp(h, Sea, S(0, z > 50 ? 20 : 12, outside));
        // Ilhota ao norte.
        if (joaquim != null)
        {
            float e = new Vector2((x - IsleX) / 14f, (z - IsleZ) / 9f).magnitude;
            float isle = Mathf.Lerp(3.2f, Sea, S(0.55f, 1.05f, e));
            h = Mathf.Max(h, isle);
        }
        return h;
    }

    const float PeakX = -10, PeakZ = 52, PeakH = 15;
    static float Mountain(float x, float z)
    {
        float dx = (x - PeakX) / 20f, dz = (z - PeakZ) / 13f;
        float ridge = Mathf.Exp(-(dx * dx + dz * dz));
        // Só atua do meio da ilha para o norte (z > 6), sem mexer no largo nem nas casas baixas.
        return PeakH * ridge * S(6, 16, z);
    }

    static float Height(float x, float z)
    {
        float h = Base(x, z);
        var p = new Vector2(x, z);
        // Patamares (largo, horta, lotes), com 1 m de folga e transição de 2,5 m.
        float inner = float.MaxValue;
        // Lotes com muro por último: a borda seca deles não é desfeita pela rampa suave dos vizinhos.
        foreach (var l in Plateaus().OrderBy(l => l.walled))
        {
            float d = RectDist(p, l.c, l.w, l.d); inner = Mathf.Min(inner, d);
            // Lotes com muro de arrimo: borda seca (o muro segura o desnível); os demais, rampa suave.
            h = Mathf.Lerp(h, l.y, l.walled ? 1 - S(0.15f, 1.2f, d) : 1 - S(1.0f, 3.5f, d));
        }
        // Caminhos por último: rampa contínua entre vértices, sem invadir o interior dos lotes.
        float keep = S(0, 1, inner);
        foreach (var r in roads)
        {
            var (dist, y) = RoadSample(r, p);
            h = Mathf.Lerp(h, y, (1 - S(r.width * 0.5f, r.width * 0.5f + 1.8f, dist)) * keep);
        }
        return h;
    }

    static IEnumerable<Lot> Plateaus()
    {
        if (largo != null) yield return largo;
        foreach (var t in terraces) yield return t;
        foreach (var l in lots) yield return l;
    }

    static void ResolveLevels()
    {
        foreach (var l in Plateaus()) l.y = Mathf.Round(Base(l.c.x, l.c.y) * 4) / 4f;
        if (largo != null) largo.y = 7f;
        foreach (var r in roads)
        {
            r.ys.Clear();
            foreach (var v in r.pts)
            {
                // Vértice dentro de um patamar herda a altura dele.
                var on = Plateaus().FirstOrDefault(l => RectDist(v, l.c, l.w + 2, l.d + 2) <= 0.01f);
                r.ys.Add(on != null ? on.y : Mathf.Max(0.9f, Base(v.x, v.y)));
            }
        }
        // Frente de cada lote voltada para o caminho mais próximo.
        foreach (var l in lots)
        {
            Vector2 best = l.c + Vector2.down; float bd = float.MaxValue;
            foreach (var r in roads)
                for (int i = 0; i < r.pts.Count - 1; i++)
                {
                    var q = Closest(r.pts[i], r.pts[i + 1], l.c);
                    float d = Vector2.Distance(q, l.c); if (d < bd) { bd = d; best = q; }
                }
            var dir = best - l.c;
            float ang = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            l.yaw = Mathf.Round(ang / 90f) * 90f; // fachadas alinhadas à grade
        }
    }

    // ---------- geometria auxiliar ----------
    static float S(float a, float b, float x) { var t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
    static float RectDist(Vector2 p, Vector2 c, float w, float d) =>
        new Vector2(Mathf.Max(0, Mathf.Abs(p.x - c.x) - w / 2), Mathf.Max(0, Mathf.Abs(p.y - c.y) - d / 2)).magnitude;
    static Vector2 Closest(Vector2 a, Vector2 b, Vector2 p)
    {
        float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude); return a + (b - a) * t;
    }
    static (float, float) RoadSample(Road r, Vector2 p)
    {
        float best = float.MaxValue, y = 0;
        for (int i = 0; i < r.pts.Count - 1; i++)
        {
            var a = r.pts[i]; var b = r.pts[i + 1];
            float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
            float d = Vector2.Distance(p, a + (b - a) * t);
            if (d < best) { best = d; y = Mathf.Lerp(r.ys[i], r.ys[i + 1], t); }
        }
        return (best, y);
    }
    static bool Inside(Vector2[] poly, Vector2 p)
    {
        bool c = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) c = !c;
        return c;
    }
    static float NearRoad(Vector2 p) => roads.Min(r => RoadSample(r, p).Item1);

    // ---------- construção ----------
    [MenuItem("Freyja/Terreno 174/Gerar ilha v3")]
    public static void MenuBuild() => Debug.Log(Build());

    [MenuItem("Freyja/Terreno 174/Alternar ilha atual × v3")]
    public static void Toggle()
    {
        var v3 = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
        if (v3) { v3.SetActive(!v3.activeSelf); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); }
    }

    public static string Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Saia de Play Mode.");
        if (SceneManager.GetActiveScene().name != "Ilha_Principal") throw new InvalidOperationException("Abra Ilha_Principal.");
        Load(); ResolveLevels();

        var old = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
        if (old) UnityEngine.Object.DestroyImmediate(old);
        Directory.CreateDirectory(Data); AssetDatabase.Refresh();

        root = new GameObject(RootName).transform; root.position = Origin;

        // Terreno
        var td = new TerrainData { heightmapResolution = Res, alphamapResolution = AlphaRes, baseMapResolution = 512 };
        td.size = new Vector3(MaxX - MinX, SizeY, MaxZ - MinZ);
        var hm = new float[Res, Res];
        for (int z = 0; z < Res; z++)
            for (int x = 0; x < Res; x++)
            {
                float wx = Mathf.Lerp(MinX, MaxX, x / (Res - 1f)), wz = Mathf.Lerp(MinZ, MaxZ, z / (Res - 1f));
                hm[z, x] = Mathf.Clamp01((Height(wx, wz) - BaseY) / SizeY);
            }
        td.SetHeights(0, 0, hm);

        string[] tex = { "Grass", "Sand", "Paving" };
        var layers = new TerrainLayer[3];
        for (int i = 0; i < 3; i++)
        {
            string path = Data + tex[i] + ".terrainlayer";
            AssetDatabase.DeleteAsset(path);
            layers[i] = new TerrainLayer { diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Kit + tex[i] + ".png"), tileSize = Vector2.one * (i == 2 ? 3 : 4), smoothness = 0 };
            AssetDatabase.CreateAsset(layers[i], path);
        }
        td.terrainLayers = layers;
        var al = new float[AlphaRes, AlphaRes, 3];
        for (int z = 0; z < AlphaRes; z++)
            for (int x = 0; x < AlphaRes; x++)
            {
                float wx = Mathf.Lerp(MinX, MaxX, x / (AlphaRes - 1f)), wz = Mathf.Lerp(MinZ, MaxZ, z / (AlphaRes - 1f));
                var p = new Vector2(wx, wz);
                float h = Height(wx, wz);
                float sand = Mathf.Max(Inside(beach, p) ? 1 : 0, 1 - S(0.8f, 2.0f, h));
                if (horta != null) sand = Mathf.Max(sand, 1 - S(0, 0.6f, RectDist(p, horta.c, horta.w, horta.d)));
                float pave = 0;
                foreach (var r in roads) pave = Mathf.Max(pave, 1 - S(r.width * 0.5f - 0.2f, r.width * 0.5f + 0.2f, RoadSample(r, p).Item1));
                if (largo != null) pave = Mathf.Max(pave, 1 - S(0, 0.4f, RectDist(p, largo.c, largo.w, largo.d)));
                al[z, x, 2] = pave; al[z, x, 1] = sand * (1 - pave); al[z, x, 0] = (1 - sand) * (1 - pave);
            }
        // Grava o asset e só então aplica alturas e pintura (na ordem anterior uma das duas saía zerada).
        AssetDatabase.DeleteAsset(Data + "Terrain174.asset");
        AssetDatabase.CreateAsset(td, Data + "Terrain174.asset");
        td.terrainLayers = layers;
        td.SetHeights(0, 0, hm);
        td.SetAlphamaps(0, 0, al);
        EditorUtility.SetDirty(td);
        var tgo = Terrain.CreateTerrainGameObject(td); tgo.name = "Terreno v3 (heightmap)";
        tgo.transform.SetParent(root, false); tgo.transform.localPosition = new Vector3(MinX, BaseY, MinZ); tgo.layer = 8;
        var terrain = tgo.GetComponent<Terrain>(); terrain.heightmapPixelError = 2; terrain.drawInstanced = true;

        // Mar
        var sea = Mat("Mar", new Color(.10f, .43f, .49f), "Unlit/Color");
        Cube(root, "Mar", new Vector3(0, -0.18f, 15), new Vector3(240, 0.15f, 260), sea, false);

        // Lotes
        var colors = new Dictionary<string, Material>
        {
            ["casa"] = Mat("Casa", new Color(.86f, .80f, .64f)),
            ["trab"] = Mat("Trabalho", new Color(.85f, .58f, .40f)),
            ["com"] = Mat("Comum", new Color(.78f, .48f, .36f)),
            ["hist"] = Mat("Ruina", new Color(.55f, .50f, .44f)),
        };
        var roofM = Mat("Telhado", new Color(.56f, .24f, .12f)); var doorM = Mat("Porta", new Color(.12f, .29f, .28f));
        var lotsRoot = new GameObject("Lotes").transform; lotsRoot.SetParent(root, false);
        foreach (var l in GerarConstrucoes ? lots : new List<Lot>())
        {
            var g = new GameObject(l.name).transform; g.SetParent(lotsRoot, false);
            g.localPosition = new Vector3(l.c.x, l.y, l.c.y); g.localRotation = Quaternion.Euler(0, l.yaw, 0);
            bool rotated = Mathf.Abs(Mathf.DeltaAngle(l.yaw, 90)) < 1 || Mathf.Abs(Mathf.DeltaAngle(l.yaw, -90)) < 1;
            float w = rotated ? l.d : l.w, d = rotated ? l.w : l.d;
            float hgt = l.type == "casa" ? 5.4f : l.type == "hist" ? 1.6f : l.name == "Igreja" ? 7f : 4f;
            var mat = colors.TryGetValue(l.type ?? "casa", out var m) ? m : colors["casa"];
            Cube(g, "Volume", new Vector3(0, hgt / 2, 0), new Vector3(w, hgt, d), mat, true);
            if (l.type != "hist") Cube(g, "Telhado", new Vector3(0, hgt + 0.1f, 0), new Vector3(w + 0.4f, 0.2f, d + 0.4f), roofM, false);
            Cube(g, "Frente", new Vector3(0, 1.05f, d / 2 + 0.03f), new Vector3(1.1f, 2.1f, 0.06f), doorM, false);
        }
        var igreja = lots.FirstOrDefault(l => l.name == "Igreja");
        if (GerarConstrucoes && igreja != null) Cube(lotsRoot, "Igreja — torre do sino", new Vector3(igreja.c.x - 2, igreja.y + 5, igreja.c.y + 9), new Vector3(3.5f, 10, 3.5f), colors["com"], true);

        // Cais e píer (kit 020)
        if (GerarConstrucoes) Piece(root, "Pier_10m", new Vector3(-36, 1.0f, -44), Vector3.one * 1f, 180, false).AddComponent<BoxCollider>();
        if (GerarConstrucoes) Cube(root, "Cais de pedra", new Vector3(-31, 0.5f, -44), new Vector3(12, 1, 4), Mat("BaseCais", new Color(.59f, .52f, .39f)), true);

        // Escadarias: trechos com rampa acima de 20° ganham degraus visuais e uma rampa de colisão.
        var stairs = new GameObject("Escadarias").transform; stairs.SetParent(root, false);
        var stepM = Mat("Degrau", new Color(.62f, .58f, .50f));
        foreach (var r in roads)
            for (int i = 0; i < r.pts.Count - 1; i++)
            {
                var a = r.pts[i]; var b = r.pts[i + 1]; float run = Vector2.Distance(a, b), rise = r.ys[i + 1] - r.ys[i];
                if (Mathf.Atan2(Mathf.Abs(rise), run) * Mathf.Rad2Deg < 20) continue;
                var seg = new GameObject($"Escadaria {r.name} {i}").transform; seg.SetParent(stairs, false);
                var dir = (b - a).normalized; float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                int steps = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(rise) / 0.18f));
                for (int k = 0; k < steps; k++)
                {
                    float t = (k + 0.5f) / steps; var q = Vector2.Lerp(a, b, t);
                    var st = Cube(seg, "Degrau", new Vector3(q.x, Mathf.Lerp(r.ys[i], r.ys[i + 1], t) - 0.15f, q.y), new Vector3(r.width - 0.4f, 0.3f, run / steps + 0.02f), stepM, false);
                    st.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                }
                var mid = (a + b) / 2; float ang = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
                var ramp = new GameObject("Rampa de colisão").transform; ramp.SetParent(seg, false);
                ramp.localPosition = new Vector3(mid.x, (r.ys[i] + r.ys[i + 1]) / 2 - 0.05f, mid.y);
                ramp.localRotation = Quaternion.Euler(-ang, yaw, 0);
                var bc = ramp.gameObject.AddComponent<BoxCollider>(); bc.size = new Vector3(r.width - 0.4f, 0.1f, Mathf.Sqrt(run * run + rise * rise)); ramp.gameObject.layer = 8;
            }

        // Muros de arrimo (Wall_2m do kit 020) no lado baixo dos lotes com desnível.
        var walls = new GameObject("Muros de arrimo").transform; walls.SetParent(root, false);
        foreach (var l in Plateaus().Where(l => l.walled))
        {
            var sides = new[] { (n: Vector2.up, len: l.w), (n: Vector2.down, len: l.w), (n: Vector2.right, len: l.d), (n: Vector2.left, len: l.d) };
            foreach (var (nrm, len) in sides)
            {
                var along = new Vector2(nrm.y, -nrm.x);
                var edge = l.c + new Vector2(nrm.x * l.w / 2, nrm.y * l.d / 2);
                int count = Mathf.CeilToInt(len / 2.06f); float seg = len / count;
                for (int k = 0; k < count; k++)
                {
                    var q = edge + along * ((k + 0.5f) * seg - len / 2);
                    float ground = Mathf.Min(Height(q.x + nrm.x * 1.6f, q.y + nrm.y * 1.6f), Height(q.x + nrm.x * 0.62f, q.y + nrm.y * 0.62f));
                    float drop = l.y - ground; if (drop < 0.6f) continue;
                    float bottom = ground - 0.3f, hgt = l.y + 0.35f - bottom;
                    float yaw = Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg - 90;
                    var wp = new Vector3(q.x + nrm.x * 0.31f, bottom, q.y + nrm.y * 0.31f);
                    Piece(walls, "Wall_2m", wp, new Vector3(seg / 2.06f, hgt / 1.1f, 1), yaw, true).name = $"Muro {l.name}";
                }
            }
        }

        // Matas: troncos sólidos, copas sem colisão.
        var trunkM = Mat("Tronco", new Color(.36f, .25f, .15f)); var leafM = Mat("Copa", new Color(.22f, .38f, .17f));
        var woods = new GameObject("Matas").transform; woods.SetParent(root, false);
        var rng = new System.Random(174);
        foreach (var poly in GerarMatas ? forests : new List<Vector2[]>())
        {
            float x0 = poly.Min(v => v.x), x1 = poly.Max(v => v.x), z0 = poly.Min(v => v.y), z1 = poly.Max(v => v.y);
            for (int i = 0; i < 2600; i++)
            {
                var p = new Vector2(Mathf.Lerp(x0, x1, (float)rng.NextDouble()), Mathf.Lerp(z0, z1, (float)rng.NextDouble()));
                if (!Inside(poly, p) || NearRoad(p) < 1.6f) continue;
                if (woods.Cast<Transform>().Any(t => (new Vector2(t.localPosition.x, t.localPosition.z) - p).sqrMagnitude < 4.4f)) continue;
                float y = Height(p.x, p.y); if (y < 0.5f) continue;
                float k = 0.8f + (float)rng.NextDouble() * 0.6f;
                var t = new GameObject("Árvore").transform; t.SetParent(woods, false); t.localPosition = new Vector3(p.x, y, p.y);
                Prim(t, PrimitiveType.Cylinder, "Tronco", new Vector3(0, 1.4f * k, 0), new Vector3(0.35f, 1.4f * k, 0.35f), trunkM, true);
                Prim(t, PrimitiveType.Sphere, "Copa", new Vector3(0, 3.6f * k, 0), new Vector3(3.2f, 2.8f, 3.2f) * k, leafM, false);
            }
        }

        // Pedras da costa (kit 020), na linha d'água.
        var rocks = new GameObject("Pedras da costa").transform; rocks.SetParent(root, false);
        var placed = new List<Vector2>();
        for (float z = MinZ + 2; z < MaxZ - 2; z += 2.5f)
            for (float x = MinX + 2; x < MaxX - 2; x += 2.5f)
            {
                var p = new Vector2(x + (float)rng.NextDouble(), z + (float)rng.NextDouble());
                float h = Height(p.x, p.y);
                if (h < -0.7f || h > 0.5f || Inside(beach, p) || placed.Any(q => (q - p).sqrMagnitude < 16)) continue;
                if (p.x > -42 && p.x < -24 && p.y < -38) continue; // livre no cais
                placed.Add(p); float k = 1.1f + (float)rng.NextDouble();
                Piece(rocks, "Rock_" + (char)('A' + rng.Next(3)), new Vector3(p.x, h - 0.4f, p.y), new Vector3(k, 0.9f + k * .35f, k), rng.Next(360), true);
            }

        // Marcadores (sem conteúdo final)
        var marks = new GameObject("Marcadores").transform; marks.SetParent(root, false);
        var layout = JObject.Parse(File.ReadAllText(Path.Combine(SpecDir, "layout.json")));
        var pink = Mat("Lagarta", new Color(1f, .37f, .66f), "Unlit/Color"); var gold = Mat("Segredo", new Color(1f, .83f, .3f), "Unlit/Color");
        int n = 1;
        if (GerarMarcadores) {
        foreach (var v in layout["lagarta"]) Marker(marks, $"Lagarta {n++:00}", new Vector2((float)v[0], (float)v[1]), pink, 0.5f);
        foreach (var kv in (JObject)layout["segredos"]) Marker(marks, "Segredo " + kv.Key, new Vector2((float)kv.Value[0], (float)kv.Value[1]), gold, 0.7f);
        Marker(marks, "Entrada da mina", new Vector2(3, 39), Mat("Mina", new Color(.15f, .1f, .08f), "Unlit/Color"), 0.9f);
        Marker(marks, "Binóculo do mirante", new Vector2(10, 50), gold, 0.4f);
        }

        var spawn = new GameObject("Spawn174").transform; spawn.SetParent(root, false);
        spawn.localPosition = new Vector3(-30, Height(-30, -42) + 0.1f, -42); spawn.localRotation = Quaternion.identity;

        Physics.SyncTransforms();
        var report = Report();
        File.WriteAllText(Path.Combine(SpecDir, "evidencias", "relatorio-gerador.json"), report.ToString());
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        return $"Ilha v3 gerada: {lots.Count} lotes, {woods.childCount} árvores, {placed.Count} pedras. Relatório em specs/174-terreno-ilha-v3/evidencias/relatorio-gerador.json";
    }

    // Planicidade dos lotes e inclinação máxima dos caminhos, lidas do próprio terreno.
    static JObject Report()
    {
        Directory.CreateDirectory(Path.Combine(SpecDir, "evidencias"));
        var terrain = root.GetComponentInChildren<Terrain>();
        float At(Vector2 p) => terrain.SampleHeight(Origin + new Vector3(p.x, 0, p.y)) + terrain.transform.position.y - Origin.y;
        var lotRep = new JArray();
        foreach (var l in Plateaus())
        {
            float worst = 0;
            for (int i = 0; i <= 4; i++) for (int j = 0; j <= 4; j++)
                {
                    var p = l.c + new Vector2((i / 4f - .5f) * l.w * 0.8f, (j / 4f - .5f) * l.d * 0.8f); // 10% para dentro: a borda é do vizinho/muro
                    worst = Mathf.Max(worst, Mathf.Abs(At(p) - l.y));
                }
            lotRep.Add(new JObject { ["nome"] = l.name, ["altura"] = l.y, ["desvio_max_m"] = Math.Round(worst, 3) });
        }
        var roadRep = new JArray(); var touching = new JArray();
        foreach (var r in roads)
        {
            float maxDeg = 0, len = 0;
            for (int i = 0; i < r.pts.Count - 1; i++)
            {
                var a = r.pts[i]; var b = r.pts[i + 1]; int steps = Mathf.CeilToInt(Vector2.Distance(a, b) / 0.5f);
                len += Vector2.Distance(a, b);
                for (int s = 0; s < steps; s++)
                {
                    var p0 = Vector2.Lerp(a, b, s / (float)steps); var p1 = Vector2.Lerp(a, b, (s + 1) / (float)steps);
                    maxDeg = Mathf.Max(maxDeg, Mathf.Atan2(Mathf.Abs(At(p1) - At(p0)), Vector2.Distance(p0, p1)) * Mathf.Rad2Deg);
                }
            }
            var segs = new JArray();
            for (int i = 0; i < r.pts.Count - 1; i++)
            {
                float deg = Mathf.Atan2(Mathf.Abs(r.ys[i + 1] - r.ys[i]), Vector2.Distance(r.pts[i], r.pts[i + 1])) * Mathf.Rad2Deg;
                segs.Add(deg > 35 ? $"{i}: {deg:0}° REFAZER TRAÇADO" : deg >= 20 ? $"{i}: {deg:0}° escadaria" : $"{i}: {deg:0}°");
            }
            // Folga: menor distância entre a borda da faixa do caminho e a borda de um lote construído.
            float gapMin = float.MaxValue; string near = "";
            foreach (var l in lots)
                for (int i = 0; i < r.pts.Count - 1; i++)
                {
                    int n = Mathf.CeilToInt(Vector2.Distance(r.pts[i], r.pts[i + 1]) / 0.25f);
                    for (int s = 0; s <= n; s++)
                    {
                        float g = RectDist(Vector2.Lerp(r.pts[i], r.pts[i + 1], s / (float)n), l.c, l.w, l.d) - r.width / 2;
                        if (g < gapMin) { gapMin = g; near = l.name; }
                    }
                }
            if (gapMin < 1f) touching.Add($"{r.name} ↔ {near}: {gapMin:0.00} m");
            roadRep.Add(new JObject { ["caminho"] = r.name, ["comprimento_m"] = Math.Round(len, 1), ["inclinacao_max_terreno_graus"] = Math.Round(maxDeg, 1), ["folga_min_lote_m"] = Math.Round(gapMin, 2), ["lote_mais_proximo"] = near, ["trechos"] = segs });
        }
        return new JObject { ["lotes"] = lotRep, ["caminhos"] = roadRep, ["caminhos_encostados_em_lotes_menos_de_1m"] = touching, ["muros_de_arrimo"] = root.Find("Muros de arrimo")?.childCount ?? 0 };
    }

    // ---------- utilitários ----------
    static Material Mat(string name, Color c, string shader = "Standard")
    {
        string path = Data + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.color = c; if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0); return m;
    }
    static GameObject Prim(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, bool solid)
    {
        var go = GameObject.CreatePrimitive(type); go.name = name; go.transform.SetParent(parent, false);
        go.transform.localPosition = pos; go.transform.localScale = scale; go.GetComponent<Renderer>().sharedMaterial = mat;
        go.layer = solid ? 8 : 0; if (!solid) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>()); return go;
    }
    static GameObject Cube(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool solid) => Prim(parent, PrimitiveType.Cube, name, pos, scale, mat, solid);
    static void Marker(Transform parent, string name, Vector2 p, Material mat, float r)
    {
        var go = Prim(parent, PrimitiveType.Sphere, name, new Vector3(p.x, Height(p.x, p.y) + 1.2f, p.y), Vector3.one * r, mat, false);
    }
    static GameObject Piece(Transform parent, string id, Vector3 pos, Vector3 scale, float yaw, bool solid)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + id + ".fbx"); if (!asset) throw new Exception("Peça ausente: " + id);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset); go.name = id; go.transform.SetParent(parent, false);
        go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0, yaw, 0); go.transform.localScale = scale;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
        {
            mf.gameObject.layer = solid ? 8 : 0;
            if (solid) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }
        return go;
    }
}
