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

public static partial class BuildTerrain174
{
    const string RootName = "Ilha v3 — teste";
    const string Kit = "Assets/_Project/Art/Environment/Terrain/Terrain020/";
    const string Data = "Assets/_Project/Data/Terrain174/";
    public static readonly Vector3 Origin = new Vector3(400, 0, 0);
    // 08/12/2026: blocos do tamanho dos lotes (só volume, para dimensão). Rodada 3: matas provisórias e marcadores ligados (só visualização).
    public static bool GerarConstrucoes = true, GerarMatas = true, GerarMarcadores = true;

    // Área do heightmap (coordenadas da planta, metros).
    const float MinX = -75, MaxX = 75, MinZ = -72, MaxZ = 116;
    const float BaseY = -16, SizeY = 58; // spec 175 rodada 3: fundo até −16 m (mesmo topo, 42 m)
    const int Res = 513, AlphaRes = 512;
    const float Sea = -2.5f;

    static float IsleX = 4, IsleZ = 96;
    static string SpecDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../specs/174-terreno-ilha-v3"));

    class Lot { public string name, type; public Vector2 c; public float w, d, y; public float yaw; public bool walled; public float? fixedY; public string prefab; public float prefabY, prefabYaw; public JToken apoio, anexos, modular; }
    class Road { public string name; public List<Vector2> pts = new List<Vector2>(); public List<float> ys = new List<float>(); public float width; public bool trail; }

    static Dictionary<(int, int), float> grid;
    static List<Lot> lots;
    static List<Road> roads;
    static Lot largo, horta, joaquim;
    static List<Lot> terraces = new List<Lot>();
    static List<Lot> extras = new List<Lot>(); // mirante, cisterna e mudas (patamares sem bloco de casa)
    static Vector2? chafariz; static float chafarizR;
    static float[,] smooth; const int SmMin = -60, SmSize = 116;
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

        // Grade suavizada (1 m, três passadas de média 7×7): tira os degraus da grade antiga na costa e na face norte.
        smooth = new float[SmSize, SmSize];
        for (int i = 0; i < SmSize; i++) for (int j = 0; j < SmSize; j++) smooth[i, j] = GridLinear(SmMin + i, SmMin + j);
        for (int pass = 0; pass < 3; pass++)
        {
            var tmp = new float[SmSize, SmSize];
            for (int i = 0; i < SmSize; i++) for (int j = 0; j < SmSize; j++)
                {
                    float sum = 0; int cnt = 0;
                    for (int a = -3; a <= 3; a++) for (int b = -3; b <= 3; b++)
                        {
                            int ii = Mathf.Clamp(i + a, 0, SmSize - 1), jj = Mathf.Clamp(j + b, 0, SmSize - 1);
                            sum += smooth[ii, jj]; cnt++;
                        }
                    tmp[i, j] = sum / cnt;
                }
            smooth = tmp;
        }

        var layout = JObject.Parse(File.ReadAllText(Path.Combine(SpecDir, "layout.json")));
        lots = layout["lotes"].Select(l => new Lot
        {
            name = (string)l["nome"], type = (string)l["tipo"],
            c = new Vector2((float)l["x"], (float)l["z"]), w = (float)l["largura"], d = (float)l["profundidade"],
            // Spec 175: construção com interior já pronta no lugar do bloco provisório.
            fixedY = (float?)l["altura"], // spec 175: cota fixa do patamar (Faria (Teresa) na altura da rua)
            apoio = l["construcao"]?["apoio"], anexos = l["construcao"]?["anexos"], prefab = (string)l["construcao"]?["prefab"], prefabY = (float?)l["construcao"]?["y"] ?? 0, prefabYaw = (float?)l["construcao"]?["giro"] ?? 0,
            modular = l["construcao"]?["modular"] // spec 176: casa modular alternativa no mesmo lote
        }).ToList();
        joaquim = lots.FirstOrDefault(l => l.name.StartsWith("Joaquim"));
        extras.Clear(); chafariz = null;
        foreach (var o in layout["outros"])
        {
            var n = (string)o["nome"];
            var oc = new Vector2((float)o["x"], (float)o["z"]);
            if (n == "Mirante" || n == "Cisterna") { float r = (float)o["raio"]; extras.Add(new Lot { name = n, type = n.ToLower(), c = oc, w = 2 * r, d = 2 * r, fixedY = o["altura"] != null ? (float?)(float)o["altura"] : null }); }
            if (n == "Mudas") extras.Add(new Lot { name = n, type = "mudas", c = oc, w = (float)o["largura"], d = (float)o["profundidade"] });
            if (n == "Chafariz") { chafariz = oc; chafarizR = (float)o["raio"]; }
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
        // Salão e Oficina com borda seca + muro: a Oficina fica num terraço acima do largo sem deformar o largo.
        // Faria (Teresa) ganha muro na integração: a rampa suave deixava 0,85 m de desnível na borda do lote.
        foreach (var l in lots) if (l.name.StartsWith("Salão") || l.name.StartsWith("Oficina") || l.name.StartsWith("Faria (Teresa)")) l.walled = true;
        roads = new List<Road>();
        foreach (var kv in (JObject)layout["caminhos"])
        {
            bool trail = kv.Key.StartsWith("trilha");
            var r = new Road { name = kv.Key, trail = trail, width = kv.Key == "cais_largo" ? 3.6f : trail ? 1.2f : 2.6f };
            foreach (var p in kv.Value) r.pts.Add(new Vector2((float)p[0], (float)p[1]));
            roads.Add(r);
        }
        forests = ((JObject)layout["matas"]).Properties().Select(p => p.Value.Select(v => new Vector2((float)v[0], (float)v[1])).ToArray()).ToList();
    }

    // ---------- relevo ----------
    static float GridAt(int x, int z) => grid.TryGetValue((x, z), out var y) ? y : Sea;
    static float GridLinear(float x, float z)
    {
        float gx = Mathf.Clamp(x, -55, 50), gz = Mathf.Clamp(z, -55, 50);
        int x0 = Mathf.Min(Mathf.FloorToInt((gx + 55) / 5) * 5 - 55, 45), z0 = Mathf.Min(Mathf.FloorToInt((gz + 55) / 5) * 5 - 55, 45);
        float tx = (gx - x0) / 5, tz = (gz - z0) / 5;
        return Mathf.Lerp(Mathf.Lerp(GridAt(x0, z0), GridAt(x0 + 5, z0), tx), Mathf.Lerp(GridAt(x0, z0 + 5), GridAt(x0 + 5, z0 + 5), tx), tz);
    }
    static float Smooth(float x, float z)
    {
        float fx = Mathf.Clamp(x - SmMin, 0, SmSize - 1.001f), fz = Mathf.Clamp(z - SmMin, 0, SmSize - 1.001f);
        int i = (int)fx, j = (int)fz; float tx = fx - i, tz = fz - j;
        return Mathf.Lerp(Mathf.Lerp(smooth[i, j], smooth[i + 1, j], tx), Mathf.Lerp(smooth[i, j + 1], smooth[i + 1, j + 1], tx), tz);
    }

    // Relevo atual, bilinear sobre a grade de 5 m, descendo ao mar fora dela.
    static float Base(float x, float z)
    {
        float gx = Mathf.Clamp(x, -55, 50), gz = Mathf.Clamp(z, -55, 50);
        int x0 = Mathf.FloorToInt((gx + 55) / 5) * 5 - 55, z0 = Mathf.FloorToInt((gz + 55) / 5) * 5 - 55;
        x0 = Mathf.Min(x0, 45); z0 = Mathf.Min(z0, 45);
        float tx = S(0, 1, (gx - x0) / 5), tz = S(0, 1, (gz - z0) / 5);
        float h = Mathf.Lerp(Mathf.Lerp(GridAt(x0, z0), GridAt(x0 + 5, z0), tx), Mathf.Lerp(GridAt(x0, z0 + 5), GridAt(x0 + 5, z0 + 5), tx), tz);
        // Rodada 3: na metade norte e perto do mar usa a grade suavizada (queda contínua, sem paredões em degraus).
        float wSmooth = Mathf.Max(S(20, 32, z), 1 - S(2, 8, h));
        h = Mathf.Lerp(h, Smooth(x, z), wSmooth);
        // Montanha ao norte (pedido de 08/12): pico de ~37 m a noroeste do mirante, encosta descendo até a vila.
        h += Mountain(x, z);
        // Fora da grade: falésia/praia descendo ao mar em 12 m.
        // Rodada 4: contorno orgânico (retângulo de cantos arredondados com ondulação), em vez da borda reta da grade.
        float qx = Mathf.Abs(x + 2.5f) - (52.5f - CoastR), qz = Mathf.Abs(z + 2.5f) - (52.5f - CoastR);
        float sd = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qz, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qz), 0) - CoastR;
        float th = Mathf.Atan2(z + 2.5f, x + 2.5f);
        sd += 2f + 2.5f * Mathf.Sin(3 * th + 1f) + 1.8f * Mathf.Sin(5 * th + 2.3f) + 1.1f * Mathf.Sin(8 * th + 0.7f);
        float outside = Mathf.Max(0, sd);
        // Ao norte a montanha desce mais devagar (20 m) até o mar; nos outros lados, 12 m.
        h = Mathf.Lerp(h, Sea, S(0, z > 50 ? 20 : 12, outside));
        // Spec 175: com o mar transparente da ilha atual, o fundo desce até a base do heightmap longe da costa
        // (sem a borda do terreno aparecer como um retângulo de areia sob a água).
        // Rodada 3: desce mais perto da costa (6–20 m) e mais fundo, para a borda do terreno ficar sob água funda
        // (antes, o terreno inteiro a −2,5 m aparecia como um retângulo claro no mar).
        if (GerarAmbiente) h = Mathf.Lerp(h, BaseY + 0.05f, S(6, 20, outside));
        // Ilhota ao norte.
        if (joaquim != null)
        {
            float e = new Vector2((x - IsleX) / 14f, (z - IsleZ) / 9f).magnitude;
            float isle = Mathf.Lerp(3.2f, Sea, S(0.55f, 1.05f, e));
            // Spec 175 rodada 3: longe da ilhota o piso dela continua descendo (antes ficava em Sea e prendia todo o fundo do mar a −2,5 m).
            if (GerarAmbiente && e > 1.05f) isle = Mathf.Lerp(Sea, BaseY + 0.05f, S(1.05f, 2.2f, e));
            h = Mathf.Max(h, isle);
        }
        return h;
    }

    const float PeakX = -10, PeakZ = 52, PeakH = 15, CoastR = 22;
    static JArray secretsRep = new JArray();
    public static string paintDiag = "";
    static float[,,] lastAlpha;
    static float Mountain(float x, float z)
    {
        float dx = (x - PeakX) / 20f, dz = (z - PeakZ) / 13f;
        float ridge = Mathf.Exp(-(dx * dx + dz * dz));
        // Só atua do meio da ilha para o norte (z > 6), sem mexer no largo nem nas casas baixas.
        return PeakH * ridge * S(6, 16, z);
    }

    static bool miranteRamp = true;
    static float Height(float x, float z)
    {
        float h = Base(x, z);
        var p = new Vector2(x, z);
        // Patamares (largo, horta, lotes), com 1 m de folga e transição de 2,5 m.
        float inner = float.MaxValue;
        // Lotes com muro por último: a borda seca deles não é desfeita pela rampa suave dos vizinhos.
        var plats = Plateaus().OrderBy(l => l.walled).ToList();
        foreach (var l in plats)
        {
            float d = RectDist(p, l.c, l.w, l.d); inner = Mathf.Min(inner, d);
            // Rodada 5: a borda seca de um patamar com muro não invade outro patamar vizinho (o terraço sul da
            // horta ficava com uma faixa subindo junto ao muro do terraço norte); o muro segura o desnível.
            if (l.walled && d > 0 && d < 1.2f && plats.Any(k => k != l && RectDist(p, k.c, k.w, k.d) <= 0)) continue;
            // Lotes com muro de arrimo: borda seca (o muro segura o desnível); os demais, rampa suave.
            h = Mathf.Lerp(h, l.y, l.walled ? 1 - S(0.15f, 1.2f, d) : 1 - S(1.0f, 3.5f, d));
        }
        // Spec 175: lote com construção fica plano até a borda (a rampa de um vizinho não invade o piso da casa).
        foreach (var l in lots.Where(l => l.prefab != null))
            h = Mathf.Lerp(h, l.y, 1 - S(0f, 0.4f, RectDist(p, l.c, l.w, l.d)));
        // Caminhos por último: rampa contínua entre vértices, sem invadir o interior dos lotes.
        float keep = S(0, 1, inner);
        foreach (var r in roads)
        {
            var (dist, y) = RoadSample(r, p);
            h = Mathf.Lerp(h, y, (1 - S(r.width * 0.5f, r.width * 0.5f + 1.8f, dist)) * keep);
        }
        if (!miranteRamp) return h;
        // Rampa contínua no acesso ao mirante, preservando os lotes próximos.
        var start = new Vector2(12.5f, 40f); var end = new Vector2(11f, 47f);
        var axis = end - start; float length = axis.magnitude; var direction = axis / length;
        float along = Vector2.Dot(p - start, direction);
        float side = Mathf.Abs((p.x - start.x) * direction.y - (p.y - start.y) * direction.x);
        float weight = (1 - S(4f, 5.5f, side)) * S(-2f, 0f, along) * (1 - S(length + 1f, length + 3f, along));
        foreach (var lot in lots) weight *= S(0.5f, 1.5f, RectDist(p, lot.c, lot.w, lot.d));
        float startY = RoadSample(roads.First(r => r.name == "rota_fundos"), start).Item2;
        float endY = extras.First(l => l.name == "Mirante").y;
        h = Mathf.Lerp(h, Mathf.Lerp(startY, endY, along / length), weight);
        return h;
    }

    // Atualiza somente a área da rampa no asset existente, sem reconstruir a cena.
    [MenuItem("Freyja/Terreno 174/Atualizar acesso ao mirante")]
    public static void UpdateMiranteAccess()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "Ilha_Principal")
            throw new InvalidOperationException("Abra Ilha_Principal em Edit Mode.");
        var terrain = AssetDatabase.LoadAssetAtPath<TerrainData>(Data + "Terrain174.asset");
        if (!terrain || terrain.heightmapResolution != Res) throw new InvalidOperationException("Terrain174 incompatível.");
        Load(); ResolveLevels();
        const int x0 = 270, z0 = 290, width = 57, height = 54;
        var heights = terrain.GetHeights(x0, z0, width, height);
        try
        {
            for (int z = 0; z < height; z++) for (int x = 0; x < width; x++)
            {
                float px = Mathf.Lerp(MinX, MaxX, (x0 + x) / (float)(Res - 1));
                float pz = Mathf.Lerp(MinZ, MaxZ, (z0 + z) / (float)(Res - 1));
                miranteRamp = false; float before = Height(px, pz);
                miranteRamp = true; float after = Height(px, pz);
                if (Mathf.Abs(after - before) < 0.0001f) continue;
                float current = BaseY + heights[z, x] * SizeY;
                if (Mathf.Min(Mathf.Abs(current - before), Mathf.Abs(current - after)) > 0.01f)
                    throw new InvalidOperationException($"Terreno alterado em ({px:F2}, {pz:F2}); atualização cancelada.");
                heights[z, x] = (after - BaseY) / SizeY;
            }
        }
        finally { miranteRamp = true; }
        terrain.SetHeights(x0, z0, heights);
        EditorUtility.SetDirty(terrain);
        AssetDatabase.SaveAssetIfDirty(terrain);
    }

    static IEnumerable<Lot> Plateaus()
    {
        if (largo != null) yield return largo;
        foreach (var t in terraces) yield return t;
        foreach (var e in extras) yield return e;
        foreach (var l in lots) yield return l;
    }

    static void ResolveLevels()
    {
        foreach (var l in Plateaus()) l.y = l.fixedY ?? Mathf.Round(Base(l.c.x, l.c.y) * 4) / 4f; // "altura" no layout fixa o patamar (mirante na cota da ruína)
        if (largo != null) largo.y = 7f;
        // Rodada 5: lote que invade o retângulo do largo (o Salão avança 2,5 m na planta) fica na cota do largo,
        // senão a parte sobreposta do largo afundava 0,75 m.
        if (largo != null)
            foreach (var l in lots.Where(l => !l.fixedY.HasValue && Mathf.Abs(l.c.x - largo.c.x) < (l.w + largo.w) / 2 - 0.5f && Mathf.Abs(l.c.y - largo.c.y) < (l.d + largo.d) / 2 - 0.5f))
                l.y = largo.y;
        foreach (var r in roads)
        {
            r.ys.Clear(); var locked = new List<bool>();
            foreach (var v in r.pts)
            {
                // Vértice dentro de um patamar herda a altura dele.
                var on = Plateaus().FirstOrDefault(l => RectDist(v, l.c, l.w + 2, l.d + 2) <= 0.01f);
                // Vértice que coincide com o de um caminho já resolvido (entroncamento) herda a altura dele.
                int ri = roads.IndexOf(r); float? joint = null;
                for (int k = 0; k < ri && joint == null; k++)
                    for (int m = 0; m < roads[k].pts.Count; m++) if (Vector2.Distance(roads[k].pts[m], v) < 0.3f) { joint = roads[k].ys[m]; break; }
                r.ys.Add(on != null ? on.y : joint ?? Mathf.Max(0.9f, Base(v.x, v.y))); locked.Add(on != null || joint != null);
            }
            // Rodada 4: vértices livres redistribuem o desnível para nenhum trecho passar de ~33° (corta/aterra o terreno no caminho).
            float t = Mathf.Tan(33 * Mathf.Deg2Rad);
            for (int pass = 0; pass < 60; pass++)
                for (int i = 0; i < r.pts.Count; i++)
                {
                    if (locked[i]) continue;
                    float lo = float.MinValue, hi = float.MaxValue;
                    if (i > 0) { float d = Vector2.Distance(r.pts[i], r.pts[i - 1]) * t; lo = Mathf.Max(lo, r.ys[i - 1] - d); hi = Mathf.Min(hi, r.ys[i - 1] + d); }
                    if (i < r.pts.Count - 1) { float d = Vector2.Distance(r.pts[i], r.pts[i + 1]) * t; lo = Mathf.Max(lo, r.ys[i + 1] - d); hi = Mathf.Min(hi, r.ys[i + 1] + d); }
                    r.ys[i] = lo <= hi ? Mathf.Clamp(r.ys[i], lo, hi) : (lo + hi) / 2;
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

    // Spec 197: o jogo já começa na ilha v3 (Spawn174); o antigo desvio IlhaV3Visita saiu.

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
        Load(); ResolveLevels(); buildingRep = new JArray(); ambienteRep = new JObject();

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

        // Camadas: 0 grama, 1 areia, 2 calçamento (kit 020), 3 terra de encosta e 4 grama de mata (geradas aqui, 128 px, Point).
        string[] tex = { "Grass", "Sand", "Paving", "Terra", "Mata" };
        var texTerra = PixelTex("Terra", new[] { new Color(.42f, .30f, .19f), new Color(.36f, .25f, .16f), new Color(.48f, .35f, .22f), new Color(.31f, .22f, .14f) });
        var texMata = PixelTex("Mata", new[] { new Color(.17f, .29f, .12f), new Color(.14f, .25f, .10f), new Color(.20f, .33f, .14f), new Color(.12f, .21f, .09f) });
        var layers = new TerrainLayer[5];
        for (int i = 0; i < 5; i++)
        {
            string path = Data + tex[i] + ".terrainlayer";
            AssetDatabase.DeleteAsset(path);
            var dif = i == 3 ? texTerra : i == 4 ? texMata : AssetDatabase.LoadAssetAtPath<Texture2D>(Kit + tex[i] + ".png");
            layers[i] = new TerrainLayer { diffuseTexture = dif, tileSize = Vector2.one * (i == 2 ? 3 : 4), smoothness = 0 };
            AssetDatabase.CreateAsset(layers[i], path);
        }
        // Spec 175: chão verde (grama e mata) e areia com as mesmas camadas da ilha atual.
        if (GerarAmbiente)
        {
            var islandTerrain = Island()?.GetComponentsInChildren<Terrain>(true).FirstOrDefault();
            var islandLayers = islandTerrain ? islandTerrain.terrainData.terrainLayers : null;
            TerrainLayer Pick(string ln) => islandLayers?.FirstOrDefault(t => t && t.name == ln);
            if (Pick("Grass")) { layers[0] = Pick("Grass"); layers[4] = Pick("Grass"); }
            if (Pick("BeachSand")) layers[1] = Pick("BeachSand");
        }
        td.terrainLayers = layers;
        var al = new float[AlphaRes, AlphaRes, 5];
        float cellX = (MaxX - MinX) / (Res - 1), cellZ = (MaxZ - MinZ) / (Res - 1);
        for (int z = 0; z < AlphaRes; z++)
            for (int x = 0; x < AlphaRes; x++)
            {
                float wx = Mathf.Lerp(MinX, MaxX, x / (AlphaRes - 1f)), wz = Mathf.Lerp(MinZ, MaxZ, z / (AlphaRes - 1f));
                var p = new Vector2(wx, wz);
                float h = Height(wx, wz);
                // Inclinação lida do próprio heightmap.
                int hx = Mathf.Clamp(Mathf.RoundToInt(x * (Res - 1f) / (AlphaRes - 1f)), 1, Res - 2), hz = Mathf.Clamp(Mathf.RoundToInt(z * (Res - 1f) / (AlphaRes - 1f)), 1, Res - 2);
                float gx = (hm[hz, hx + 1] - hm[hz, hx - 1]) * SizeY / (2 * cellX), gz = (hm[hz + 1, hx] - hm[hz - 1, hx]) * SizeY / (2 * cellZ);
                float slope = Mathf.Atan(Mathf.Sqrt(gx * gx + gz * gz)) * Mathf.Rad2Deg;
                // Terra só nas encostas grandes: some a menos de 2–5 m dos patamares da vila (sem manchas na beira dos lotes).
                float nearPlat = float.MaxValue;
                foreach (var l in Plateaus()) nearPlat = Mathf.Min(nearPlat, RectDist(p, l.c, l.w, l.d));
                float pave = 0, soil = S(26, 36, slope) * S(2, 5, nearPlat);
                foreach (var r in roads)
                {
                    float k = 1 - S(r.width * 0.5f - 0.2f, r.width * 0.5f + 0.2f, RoadSample(r, p).Item1);
                    if (r.trail) soil = Mathf.Max(soil, k); else pave = Mathf.Max(pave, k);
                }
                if (largo != null) pave = Mathf.Max(pave, 1 - S(0, 0.4f, RectDist(p, largo.c, largo.w, largo.d)));
                foreach (var l in terraces.Concat(extras.Where(e => e.type == "mudas"))) soil = Mathf.Max(soil, 1 - S(0, 0.6f, RectDist(p, l.c, l.w, l.d)));
                // Areia só na praia e na linha d'água plana.
                float sand = Mathf.Max(Inside(beach, p) ? 1 : 0, 1 - S(0.8f, 2.0f, h)) * (1 - S(18, 28, slope));
                if (GerarAmbiente) { float deep = 1 - S(-2.6f, -1.0f, h); soil = Mathf.Max(soil, deep); sand *= 1 - deep; } // fundo escuro sob o mar
                float mata = 0;
                foreach (var poly in forests) if (Inside(poly, p)) mata = 1;
                float wp = pave, ws = soil * (1 - wp), wsa = sand * (1 - wp) * (1 - soil), wm = mata * (1 - wp) * (1 - soil) * (1 - sand);
                al[z, x, 2] = wp; al[z, x, 3] = ws; al[z, x, 1] = wsa; al[z, x, 4] = wm; al[z, x, 0] = Mathf.Max(0, 1 - wp - ws - wsa - wm);
            }
        // Grava o asset e só então aplica alturas e pintura (na ordem anterior uma das duas saía zerada).
        AssetDatabase.DeleteAsset(Data + "Terrain174.asset");
        AssetDatabase.CreateAsset(td, Data + "Terrain174.asset");
        td.terrainLayers = layers;
        td.SetHeights(0, 0, hm);
        td.SetAlphamaps(0, 0, al); lastAlpha = al;
        EditorUtility.SetDirty(td);
        { var sums = new float[5]; int nan = 0; for (int z = 0; z < AlphaRes; z += 4) for (int x = 0; x < AlphaRes; x += 4) for (int i = 0; i < 5; i++) { if (float.IsNaN(al[z, x, i])) nan++; else sums[i] += al[z, x, i]; }
          var back = td.GetAlphamaps(256, 256, 1, 1); paintDiag = $"pintura: nan={nan} somas={string.Join("/", sums.Select(v => v.ToString("0")))} lido(256,256)={string.Join("/", Enumerable.Range(0, 5).Select(i => back[0, 0, i].ToString("0.00")))}"; }
        var tgo = Terrain.CreateTerrainGameObject(td); tgo.name = "Terreno v3 (heightmap)";
        tgo.transform.SetParent(root, false); tgo.transform.localPosition = new Vector3(MinX, BaseY, MinZ); tgo.layer = 8;
        var terrain = tgo.GetComponent<Terrain>(); terrain.heightmapPixelError = 2; terrain.drawInstanced = true;
        if (GerarAmbiente) { var it = Island()?.GetComponentsInChildren<Terrain>(true).FirstOrDefault(); if (it) terrain.materialTemplate = it.materialTemplate; }

        // Mar
        if (GerarAmbiente) SeaV3();
        else Cube(root, "Mar", new Vector3(0, -0.18f, 15), new Vector3(240, 0.15f, 260), Mat("Mar", new Color(.10f, .43f, .49f), "Unlit/Color"), false);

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
            if (!string.IsNullOrEmpty(l.prefab) && PlaceBuilding(g, l)) { PlaceModular176(g, l); continue; }
            float hgt = l.type == "casa" ? 5.4f : l.type == "hist" ? 1.6f : l.name == "Igreja" ? 7f : 4f;
            var mat = colors.TryGetValue(l.type ?? "casa", out var m) ? m : colors["casa"];
            Cube(g, "Volume", new Vector3(0, hgt / 2, 0), new Vector3(w, hgt, d), mat, true);
            if (l.type != "hist") Cube(g, "Telhado", new Vector3(0, hgt + 0.1f, 0), new Vector3(w + 0.4f, 0.2f, d + 0.4f), roofM, false);
            Cube(g, "Frente", new Vector3(0, 1.05f, d / 2 + 0.03f), new Vector3(1.1f, 2.1f, 0.06f), doorM, false);
            PlaceModular176(g, l); // spec 177: construção modular no lugar do bloco provisório (o bloco fica desativado)
        }
        var igreja = lots.FirstOrDefault(l => l.name == "Igreja");
        if (GerarConstrucoes && igreja != null) Cube(lotsRoot, "Igreja — torre do sino", new Vector3(igreja.c.x - 2, igreja.y + 5, igreja.c.y + 9), new Vector3(3.5f, 10, 3.5f), colors["com"], true);

        // Mirante, cisterna, mudas e chafariz (volumes provisórios)
        if (GerarConstrucoes)
        {
            var stone = Mat("Pedra", new Color(.66f, .62f, .55f)); var water = Mat("Agua", new Color(.25f, .55f, .70f));
            foreach (var e in extras)
            {
                if (e.type == "mirante") { Prim(lotsRoot, PrimitiveType.Cylinder, "Mirante", new Vector3(e.c.x, e.y + 0.1f, e.c.y), new Vector3(e.w, 0.1f, e.w), stone, false); Prim(lotsRoot, PrimitiveType.Cylinder, "Binóculo", new Vector3(e.c.x, e.y + 0.6f, e.c.y + e.w / 2 - 0.6f), new Vector3(0.25f, 0.6f, 0.25f), colors["hist"], true); }
                if (e.type == "cisterna") { Prim(lotsRoot, PrimitiveType.Cylinder, "Cisterna", new Vector3(e.c.x, e.y + 0.6f, e.c.y), new Vector3(e.w, 0.6f, e.w), stone, true); Prim(lotsRoot, PrimitiveType.Cylinder, "Cisterna — água", new Vector3(e.c.x, e.y + 1.21f, e.c.y), new Vector3(e.w - 0.5f, 0.01f, e.w - 0.5f), water, false); }
                if (e.type == "mudas") Cube(lotsRoot, "Mudas", new Vector3(e.c.x, e.y + 0.15f, e.c.y), new Vector3(e.w, 0.3f, e.d), Mat("Canteiro", new Color(.30f, .45f, .20f)), false);
            }
            if (chafariz.HasValue && largo != null)
            {
                var cf = chafariz.Value;
                Prim(lotsRoot, PrimitiveType.Cylinder, "Chafariz", new Vector3(cf.x, largo.y + 0.3f, cf.y), new Vector3(2 * chafarizR, 0.3f, 2 * chafarizR), stone, true);
                Prim(lotsRoot, PrimitiveType.Cylinder, "Chafariz — água", new Vector3(cf.x, largo.y + 0.61f, cf.y), new Vector3(2 * chafarizR - 0.4f, 0.01f, 2 * chafarizR - 0.4f), water, false);
                Prim(lotsRoot, PrimitiveType.Cylinder, "Chafariz — bica", new Vector3(cf.x, largo.y + 1.0f, cf.y), new Vector3(0.3f, 0.7f, 0.3f), stone, false);
            }
        }

        // Cais e píer (kit 020)
        if (GerarConstrucoes && GerarAmbiente) PierAndBoats();
        if (GerarConstrucoes && !GerarAmbiente) Piece(root, "Pier_10m", new Vector3(-36, 1.0f, -44), Vector3.one * 1f, 180, false).AddComponent<BoxCollider>();
        if (GerarConstrucoes && !GerarAmbiente) Cube(root, "Cais de pedra", new Vector3(-31, 0.5f, -44), new Vector3(12, 1, 4), Mat("BaseCais", new Color(.59f, .52f, .39f)), true);

        // Escadarias: trechos com rampa acima de 20° ganham degraus visuais (sem colisor; o piso é o terreno).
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
                // Rodada 5: cada degrau lê o terreno final (que é o piso de verdade): o topo fica na altura do terreno
                // no meio do degrau e o bloco desce até abaixo do ponto mais baixo sob ele, sem flutuar nem afundar.
                float stepW = r.width - 0.4f, stepL = run / steps; var side = new Vector2(dir.y, -dir.x);
                // Curva fechada no começo/fim do lance: sem meio-fio perto do vértice (os lances se cruzam ali).
                float Turn(int j) => j <= 0 || j >= r.pts.Count - 1 ? 0 : Vector2.Angle(r.pts[j] - r.pts[j - 1], r.pts[j + 1] - r.pts[j]);
                float turnA = Turn(i), turnB = Turn(i + 1), clear = stepW + 0.6f;
                for (int k = 0; k < steps; k++)
                {
                    float t = (k + 0.5f) / steps; var q = Vector2.Lerp(a, b, t);
                    float top = TerrainAt(terrain, q) + 0.03f, low = float.MaxValue;
                    foreach (var sx in new[] { -0.5f, 0.5f }) foreach (var sz in new[] { -0.5f, 0.5f })
                        low = Mathf.Min(low, TerrainAt(terrain, q + side * (sx * stepW) + dir * (sz * stepL)));
                    float bottom = Mathf.Max(Mathf.Min(low, top - 0.18f) - 0.15f, top - 0.9f); // no máximo 0,9 m de bloco
                    var st = Cube(seg, "Degrau", new Vector3(q.x, (top + bottom) / 2, q.y), new Vector3(stepW, top - bottom, stepL + 0.02f), stepM, false);
                    st.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                }
                // Meio-fio inclinado (Curb_2m do kit 020) dos dois lados, em peças de ~2 m que acompanham o lance.
                // Perto de curva fechada fica de fora: ali os lances se cruzam.
                float c0 = turnA > 45 ? clear : 0, c1 = run - (turnB > 45 ? clear : 0);
                if (c1 - c0 > 0.5f)
                {
                    int pieces = Mathf.Max(1, Mathf.RoundToInt((c1 - c0) / 1.98f)); float plen = (c1 - c0) / pieces;
                    float slope = Mathf.Atan2(rise, run) * Mathf.Rad2Deg, plen3 = plen / Mathf.Cos(slope * Mathf.Deg2Rad);
                    for (int k = 0; k < pieces; k++)
                        foreach (var sgn in new[] { -1f, 1f })
                        {
                            var cc = a + dir * (c0 + (k + 0.5f) * plen); var cq = cc + side * (sgn * (stepW / 2 + 0.16f));
                            // Sem meio-fio onde outro caminho passa ao lado (rota_fundos e igreja_ruina correm juntas perto da ruína).
                            if (roads.Any(o => o != r && RoadSample(o, cq).Item1 < o.width / 2 + 0.6f)) continue;
                            float topY = TerrainAt(terrain, cc) + 0.15f; // mesma referência dos degraus (terreno no eixo)
                            var cp = Piece(seg, "Curb_2m", new Vector3(cq.x, topY - 0.56f, cq.y), new Vector3((plen3 + 0.04f) / 1.98f, 2f, 1), 0, false);
                            cp.transform.localRotation = Quaternion.Euler(0, yaw - 90, 0) * Quaternion.Euler(0, 0, slope);
                            cp.name = "Meio-fio";
                        }
                }
                // Sem rampa de colisão: o terreno já é aplainado na linha do caminho e serve de piso. No teste
                // andando, as caixas de rampa formavam quina nas curvas fechadas (igreja→ruína) e prendiam o personagem.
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
                if (woods.Cast<Transform>().Any(t => (new Vector2(t.localPosition.x, t.localPosition.z) - p).sqrMagnitude < (GerarAmbiente ? 10.9f : 4.4f))) continue; // MegaKit: copas de ~5 m, 3,3 m entre troncos
                float y = Height(p.x, p.y); if (y < 0.5f) continue;
                float k = 0.8f + (float)rng.NextDouble() * 0.6f;
                var t = new GameObject("Árvore").transform; t.SetParent(woods, false); t.localPosition = new Vector3(p.x, y, p.y);
                if (GerarAmbiente) { Tree(t, rng); continue; }
                Prim(t, PrimitiveType.Cylinder, "Tronco", new Vector3(0, 1.4f * k, 0), new Vector3(0.35f, 1.4f * k, 0.35f), trunkM, true);
                Prim(t, PrimitiveType.Sphere, "Copa", new Vector3(0, 3.6f * k, 0), new Vector3(3.2f, 2.8f, 3.2f) * k, leafM, false);
            }
        }

        // Pedras da costa (kit 020), na linha d'água. Desde a spec 188 a ilha v3 não as põe (GerarPedrasCosta),
        // mas o sorteio continua igual para não mexer nos arbustos que usam o mesmo rng depois.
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
                var rockId = "Rock_" + (char)('A' + rng.Next(3)); float rockYaw = rng.Next(360);
                if (GerarPedrasCosta) Piece(rocks, rockId, new Vector3(p.x, h - 0.4f, p.y), new Vector3(k, 0.9f + k * .35f, k), rockYaw, true);
            }
        if (!GerarPedrasCosta) UnityEngine.Object.DestroyImmediate(rocks.gameObject);
        if (GerarAmbiente) Palms();

        // Marcadores (sem conteúdo final)
        var marks = new GameObject("Marcadores").transform; marks.SetParent(root, false);
        var layout = JObject.Parse(File.ReadAllText(Path.Combine(SpecDir, "layout.json")));
        var pink = Mat("Lagarta", new Color(1f, .37f, .66f), "Unlit/Color"); var gold = Mat("Segredo", new Color(1f, .83f, .3f), "Unlit/Color");
        int n = 1;
        if (GerarMarcadores) {
        foreach (var v in layout["lagarta"]) Marker(marks, $"Lagarta {n++:00}", new Vector2((float)v[0], (float)v[1]), pink, 0.5f);
        secretsRep = new JArray();
        foreach (var kv in (JObject)layout["segredos"])
        {
            var p0 = new Vector2((float)kv.Value[0], (float)kv.Value[1]); var p1 = FirmPoint(p0);
            secretsRep.Add(new JObject { ["segredo"] = kv.Key, ["planta"] = new JArray(p0.x, p0.y), ["final"] = new JArray(Math.Round(p1.x, 1), Math.Round(p1.y, 1)), ["movido_m"] = Math.Round(Vector2.Distance(p0, p1), 1), ["altura"] = Math.Round(Height(p1.x, p1.y), 1) });
            Marker(marks, "Segredo " + kv.Key, p1, gold, 0.7f);
        }
        Marker(marks, "Entrada da mina", new Vector2(3, 39), Mat("Mina", new Color(.15f, .1f, .08f), "Unlit/Color"), 0.9f);
        Marker(marks, "Binóculo do mirante", new Vector2(10, 50), gold, 0.4f);
        }

        // Rodada 4: travessia na maré baixa, boca do túnel da mina e barcos (volumes provisórios, só visuais)
        if (GerarConstrucoes)
        {
            var extrasRoot = new GameObject("Elementos provisórios").transform; extrasRoot.SetParent(root, false);
            var wetSand = Mat("Areia molhada", new Color(.78f, .68f, .48f)); var dark = Mat("Mina", new Color(.15f, .1f, .08f), "Unlit/Color");
            var stoneM = Mat("Pedra", new Color(.66f, .62f, .55f)); var hullM = Mat("Casco", new Color(.92f, .90f, .84f)); var rimM = Mat("Borda do barco", new Color(.45f, .28f, .16f));
            var aSecret = secretsRep.FirstOrDefault(j => ((string)j["segredo"]).StartsWith("A"));
            var start = aSecret != null ? new Vector2((float)aSecret["final"][0], (float)aSecret["final"][1]) : new Vector2(44, 44);
            var cross = new[] { start, new Vector2(41, 58), new Vector2(30, 74), new Vector2(17, 90) };
            var tv = new GameObject("Travessia na maré baixa").transform; tv.SetParent(extrasRoot, false);
            for (int i = 0; i < cross.Length - 1; i++)
            {
                float len = Vector2.Distance(cross[i], cross[i + 1]); int nSeg = Mathf.CeilToInt(len / 2f);
                var dir = (cross[i + 1] - cross[i]).normalized; float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                for (int k = 0; k < nSeg; k++)
                {
                    var q = Vector2.Lerp(cross[i], cross[i + 1], (k + 0.5f) / nSeg);
                    if (Height(q.x, q.y) > 0.2f) continue; // em terra a faixa não aparece
                    var seg = Cube(tv, "Banco de areia", new Vector3(q.x, -0.06f, q.y), new Vector3(2.4f, 0.12f, len / nSeg + 0.1f), wetSand, false);
                    seg.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                    if (k % 2 == 0) Piece(tv, "Rock_" + (char)('A' + (k % 3)), new Vector3(q.x + (k % 4 == 0 ? 1.4f : -1.4f), -0.25f, q.y), Vector3.one * 0.55f, k * 37, false);
                }
            }
            var ruin = lots.FirstOrDefault(l => l.name.StartsWith("Ruína"));
            if (ruin != null)
            {
                var bt = new GameObject("Boca do túnel da mina").transform; bt.SetParent(extrasRoot, false);
                bt.localPosition = new Vector3(ruin.c.x - 2, ruin.y, ruin.c.y + ruin.d / 2 - 0.7f);
                Cube(bt, "Pilar oeste", new Vector3(-1.3f, 1.5f, 0), new Vector3(0.7f, 3f, 1.4f), stoneM, true);
                Cube(bt, "Pilar leste", new Vector3(1.3f, 1.5f, 0), new Vector3(0.7f, 3f, 1.4f), stoneM, true);
                Cube(bt, "Verga", new Vector3(0, 3.2f, 0), new Vector3(3.3f, 0.6f, 1.4f), stoneM, true);
                Cube(bt, "Escuro", new Vector3(0, 1.45f, -0.3f), new Vector3(1.9f, 2.9f, 0.4f), dark, false);
            }
            if (!GerarAmbiente) foreach (var (nm, pos, size) in new[] { ("Bote dos visitantes", new Vector3(-39.4f, 0.1f, -50.5f), new Vector3(1.4f, 0.5f, 3.6f)), ("Barco do pescador", new Vector3(-32.6f, 0.2f, -51.5f), new Vector3(2.2f, 0.9f, 6f)) })
            {
                var b = new GameObject(nm).transform; b.SetParent(extrasRoot, false); b.localPosition = pos;
                Cube(b, "Casco", Vector3.zero, size, hullM, true);
                Cube(b, "Borda", new Vector3(0, size.y / 2 + 0.05f, 0), new Vector3(size.x + 0.1f, 0.1f, size.z + 0.1f), rimM, false);
            }
        }

        if (GerarAmbiente) { Bushes(rng); Flowers(); GrassV3(terrain); DunaV3(); }
        if (GerarAmbiente && GerarConstrucoes) NightLightsV3();

        var spawn = new GameObject("Spawn174").transform; spawn.SetParent(root, false);
        spawn.localPosition = new Vector3(-28.5f, Height(-28.5f, -44.5f) + 0.1f, -44.5f); spawn.localRotation = Quaternion.Euler(0f, 33.5f, 0f); // spec 197: chegada no cais de pedra, de frente para o largo

        Physics.SyncTransforms();
        var report = Report();
        File.WriteAllText(Path.Combine(SpecDir, "evidencias", "relatorio-gerador.json"), report.ToString());
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        // A pintura às vezes não "pega" logo após criar o asset; reaplica no fim e confere no largo.
        var tdf = terrain.terrainData; tdf.SetAlphamaps(0, 0, lastAlpha); EditorUtility.SetDirty(tdf); AssetDatabase.SaveAssets();
        int lx = Mathf.RoundToInt((largo != null ? largo.c.x - MinX : 75) / (MaxX - MinX) * (AlphaRes - 1)), lz = Mathf.RoundToInt((largo != null ? largo.c.y - MinZ : 72) / (MaxZ - MinZ) * (AlphaRes - 1));
        paintDiag += $" | largo após reaplicar: calçamento={tdf.GetAlphamaps(lx, lz, 1, 1)[0, 0, 2]:0.00}";
        PlaceTunnel183(); // spec 183: túnel da mina até a ilhota
        SyncMinaMouth(); // a boca antiga some enquanto a ruína modular (spec 179) está ativa
        return $"Ilha v3 gerada: {lots.Count} lotes, {woods.childCount} árvores, {(GerarPedrasCosta ? placed.Count : 0)} pedras. Relatório em specs/174-terreno-ilha-v3/evidencias/relatorio-gerador.json";
    }

    // Spec 175: instancia a construção no lote. A porta dos prefabs fica no −Z local e a frente do lote é +Z,
    // por isso o giro de 180°. A caixa dos renderizadores fica centrada no lote; "y" rebaixa casas de encosta (B3, L3).
    static JArray buildingRep = new JArray();
    static bool PlaceBuilding(Transform g, Lot l)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(l.prefab);
        if (!asset) { Debug.LogWarning($"Spec 175: prefab ausente para {l.name}: {l.prefab}"); return false; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, g);
        go.name = "Construção — " + asset.name;
        go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.Euler(0, 180 + l.prefabYaw, 0); go.transform.localScale = Vector3.one;
        // Anexos copiados da mesma casa na ilha atual (escada, rampa e colisões da varanda), na mesma pose relativa.
        if (l.anexos != null)
        {
            var src = GameObject.Find((string)l.anexos["origem"])?.transform;
            var srcBase = src?.Find((string)l.anexos["base"]);
            if (!srcBase) Debug.LogWarning($"Spec 175: origem dos anexos ausente para {l.name}");
            else foreach (var n in l.anexos["pecas"])
            {
                var piece = src.Find((string)n);
                if (!piece) { Debug.LogWarning($"Spec 175: anexo ausente: {n}"); continue; }
                var copy = UnityEngine.Object.Instantiate(piece.gameObject, go.transform);
                copy.name = piece.name;
                copy.transform.localPosition = srcBase.InverseTransformPoint(piece.position);
                copy.transform.localRotation = Quaternion.Inverse(srcBase.rotation) * piece.rotation;
                copy.transform.localScale = piece.lossyScale;
            }
            // Ajustes só na cópia da v3 (deslocamento no espaço da casa), sem tocar a ilha atual.
            if (l.anexos["ajustes"] != null)
                foreach (var a in l.anexos["ajustes"])
                {
                    var t = go.transform.Find((string)a["peca"]);
                    if (!t) { Debug.LogWarning($"Spec 175: ajuste sem alvo: {a["peca"]}"); continue; }
                    t.position += go.transform.TransformVector(new Vector3((float?)a["dx"] ?? 0, (float?)a["dy"] ?? 0, (float?)a["dz"] ?? 0));
                    // Colisor sem a faixa indicada (espaço da casa): gera uma malha de colisão própria da v3.
                    if (a["remover_min"] != null && t.TryGetComponent<MeshCollider>(out var mc) && mc.sharedMesh)
                    {
                        Vector3 V(JToken j) => new Vector3((float)j[0], (float)j[1], (float)j[2]);
                        var bx = new Bounds(); bx.SetMinMax(V(a["remover_min"]), V(a["remover_max"]));
                        var srcMesh = mc.sharedMesh; var verts = srcMesh.vertices; var tris = srcMesh.triangles; var keep = new List<int>();
                        for (int k = 0; k < tris.Length; k += 3)
                        {
                            var cen = (verts[tris[k]] + verts[tris[k + 1]] + verts[tris[k + 2]]) / 3f;
                            if (!bx.Contains(go.transform.InverseTransformPoint(t.TransformPoint(cen)))) keep.AddRange(new[] { tris[k], tris[k + 1], tris[k + 2] });
                        }
                        string mp = (string)a["malha"];
                        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(mp);
                        if (!mesh) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, mp); }
                        mesh.Clear(); mesh.name = Path.GetFileNameWithoutExtension(mp); mesh.indexFormat = srcMesh.indexFormat;
                        mesh.vertices = verts; mesh.triangles = keep.ToArray(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
                        mc.sharedMesh = mesh;
                        buildingRep.Add(new JObject { ["lote"] = l.name, ["colisor_ajustado"] = t.name, ["triangulos_removidos"] = (tris.Length - keep.Count) / 3 });
                    }
                }
        }
        var rs = go.GetComponentsInChildren<Renderer>(true);
        var b = new Bounds(g.InverseTransformPoint(rs[0].bounds.center), Vector3.zero);
        foreach (var r in rs)
        {
            var rb = r.bounds;
            for (int i = 0; i < 8; i++)
                b.Encapsulate(g.InverseTransformPoint(rb.center + Vector3.Scale(rb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2f - 1))));
        }
        go.transform.localPosition = new Vector3(-b.center.x, l.prefabY + 0.02f, -b.center.z);
        // Apoio de acesso (como os apoios de soleira da 147): bloco de pedra no lote, coordenadas locais do lote.
        if (l.apoio != null)
        {
            var ap = l.apoio; float hgt = (float)ap["altura"];
            Cube(g, "Apoio de acesso", new Vector3((float)ap["x"], hgt / 2 - 0.15f, (float)ap["z"]), new Vector3((float)ap["largura"], hgt + 0.3f, (float)ap["profundidade"]), Mat("Degrau", new Color(.62f, .58f, .50f)), true);
        }
        // Tamanho ocupado nos eixos do mundo, comparado ao patamar do lote.
        bool rotated = Mathf.Abs(Mathf.DeltaAngle(l.yaw, 90)) < 1 || Mathf.Abs(Mathf.DeltaAngle(l.yaw, -90)) < 1;
        float wx = rotated ? b.size.z : b.size.x, wz = rotated ? b.size.x : b.size.z;
        buildingRep.Add(new JObject
        {
            ["lote"] = l.name, ["prefab"] = asset.name, ["ocupa_x_m"] = Math.Round(wx, 2), ["ocupa_z_m"] = Math.Round(wz, 2),
            ["lote_x_m"] = l.w, ["lote_z_m"] = l.d, ["cabe"] = wx <= l.w + 0.01f && wz <= l.d + 0.01f
        });
        return true;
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
        return new JObject { ["lotes"] = lotRep, ["caminhos"] = roadRep, ["caminhos_encostados_em_lotes_menos_de_1m"] = touching, ["muros_de_arrimo"] = root.Find("Muros de arrimo")?.childCount ?? 0, ["segredos"] = secretsRep, ["construcoes"] = buildingRep, ["ambiente"] = ambienteRep };
    }

    // ---------- utilitários ----------
    // Textura 128 px no estilo do kit 020 (blocos de 2 px, sem filtro), gerada uma vez em Data/Terrain174.
    static Texture2D PixelTex(string name, Color[] palette)
    {
        string path = Data + name + ".png";
        if (!File.Exists(path))
        {
            var rng = new System.Random(name.GetHashCode());
            var t = new Texture2D(128, 128, TextureFormat.RGB24, false);
            for (int y = 0; y < 128; y += 2) for (int x = 0; x < 128; x += 2)
                {
                    var c = palette[rng.Next(palette.Length)];
                    for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) t.SetPixel(x + a, y + b, c);
                }
            File.WriteAllBytes(path, t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.filterMode = FilterMode.Point; imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true; imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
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
    // Ponto firme mais próximo: acima de 1,2 m, inclinação < 28° e fora dos lotes.
    static Vector2 FirmPoint(Vector2 p)
    {
        bool Ok(Vector2 q)
        {
            float h = Height(q.x, q.y); if (h < 1.2f) return false;
            float gx = (Height(q.x + .5f, q.y) - Height(q.x - .5f, q.y)), gz = (Height(q.x, q.y + .5f) - Height(q.x, q.y - .5f));
            if (Mathf.Atan(Mathf.Sqrt(gx * gx + gz * gz)) * Mathf.Rad2Deg > 28) return false;
            return !lots.Any(l => RectDist(q, l.c, l.w + 1, l.d + 1) <= 0);
        }
        if (Ok(p)) return p;
        for (float r = 0.5f; r < 20; r += 0.5f)
            for (int k = 0; k < 32; k++) { var q = p + new Vector2(Mathf.Cos(k * Mathf.PI / 16), Mathf.Sin(k * Mathf.PI / 16)) * r; if (Ok(q)) return q; }
        return p;
    }
    static void Marker(Transform parent, string name, Vector2 p, Material mat, float r)
    {
        var go = Prim(parent, PrimitiveType.Sphere, name, new Vector3(p.x, Height(p.x, p.y) + 1.2f, p.y), Vector3.one * r, mat, false);
    }
    // Altura do terreno final (coordenadas locais da ilha), lida do heightmap já gravado.
    static float TerrainAt(Terrain t, Vector2 p) => t.SampleHeight(Origin + new Vector3(p.x, 0, p.y)) + t.transform.position.y - Origin.y;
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
