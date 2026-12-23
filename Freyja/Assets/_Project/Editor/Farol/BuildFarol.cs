using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Freyja.Environment;
using Freyja.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Farol na crista leste, ao lado do mirante. Monta o prefab com os FBX de Source/Blender/Farol (Sculta) e os móveis
/// que já existiam, abre o promontório no terreno e põe tudo na cena. Os três passos podem ser refeitos.
/// </summary>
public static class BuildFarol
{
    const string Art = "Assets/_Project/Art/Environment/Farol/", Env = "Assets/_Project/Art/Environment/", Inv = "Assets/_Project/Art/PropsInventario199/Models/";
    const string Prefab = "Assets/_Project/Prefabs/Farol.prefab", GrassAsset = "Assets/_Project/Data/GramaFarolLayout.asset";
    const string Backup = "../Source/Blender/Farol/terreno_antes.bytes";
    const int Solid = 8;
    const float Floor = 5.6f, Ground = 23f, Step = .45f;
    static readonly Vector2 Center = new Vector2(426.3f, 50.4f);
    static readonly Vector2[] Path = { new Vector2(414.4f, 45.6f), new Vector2(416.6f, 47.3f), new Vector2(421.9f, 50.4f) };
    static readonly Vector2 TrailA = new Vector2(414.6f, 45.45f), TrailB = new Vector2(429.6f, 38.5f);   // escada da trilha leste

    // ---------- materiais ----------
    static readonly Dictionary<string, (Color c, string tex, float scale)> Look = new Dictionary<string, (Color, string, float)>
    {
        ["Pedra_A"] = (C(.56,.51,.50), "rocha", .6f), ["Pedra_B"] = (C(.49,.45,.45), "rocha", .6f), ["Pedra_C"] = (C(.62,.56,.52), "rocha", .6f), ["Rejunte"] = (C(.33,.29,.30), null, 1),
        ["Reboco"] = (C(.88,.79,.65), "reboco", 1), ["Reboco_Interno"] = (C(.74,.61,.48), "reboco", 1), ["Reboco_Falha"] = (C(.67,.53,.41), "reboco", 1),
        ["Terracota"] = (C(.66,.29,.20), "reboco", 1), ["Cornija"] = (C(.70,.46,.38), "reboco", 1),
        ["Tabua_A"] = (C(.56,.39,.27), "madeira", 1), ["Tabua_B"] = (C(.48,.33,.23), "madeira", 1), ["Viga"] = (C(.38,.25,.17), "madeira", 1),
        ["Ferro"] = (C(.21,.19,.20), null, 1), ["Ferro_Degrau"] = (C(.33,.30,.30), "rocha", 1), ["Cobre"] = (C(.43,.57,.50), "cobre", 1), ["Cobre_Nervura"] = (C(.47,.34,.26), null, 1),
        ["Latao"] = (C(.60,.42,.22), null, 1), ["Laje_A"] = (C(.53,.47,.47), "rocha", .8f), ["Laje_B"] = (C(.46,.41,.42), "rocha", .8f), ["Laje_C"] = (C(.59,.53,.50), "rocha", .8f),
        ["Porta_Verde"] = (C(.36,.46,.28), "madeira", 1), ["Corda"] = (C(.72,.56,.36), "madeira", 2), ["Pano_Branco"] = (C(.86,.80,.71), null, 1), ["Pano_Faixa"] = (C(.70,.33,.26), null, 1), ["Pano_Azul"] = (C(.36,.42,.56), null, 1),
        ["Lata"] = (C(.42,.42,.44), null, 1), ["Almotolia"] = (C(.53,.30,.21), null, 1), ["Pena"] = (C(.90,.87,.80), null, 1), ["Tinta"] = (C(.14,.14,.20), null, 1),
        ["Rocha_A"] = (C(.47,.41,.42), "rocha", .4f), ["Rocha_B"] = (C(.55,.48,.46), "rocha", .4f), ["Rocha_C"] = (C(.40,.35,.38), "rocha", .4f),
        ["Colisao"] = (C(.6,.5,.7), null, 1), ["Vidro_Lanterna"] = (C(.95,.80,.58), null, 1), ["Vidro_Lente"] = (C(.98,.80,.50), null, 1), ["Vidro_Lampiao"] = (C(.98,.80,.50), null, 1), ["Chama"] = (C(1,.82,.45), null, 1), ["Vidro_Janela"] = (C(.30,.36,.46), null, 1),
    };
    static Color C(double r, double g, double b) => new Color((float)r, (float)g, (float)b);
    static Texture2D Tex(string key) => AssetDatabase.LoadAssetAtPath<Texture2D>(key switch
    {
        "rocha" => Art + "Texturas/pedra_farol_64.png", "reboco" => Art + "Texturas/reboco_farol_64.png",
        "madeira" => Env + "CaisModular171/Materiais/madeira_castanha.png", _ => Art + "Texturas/cobre_oxidado_64.png",
    });

    static Material Mat(string key)
    {
        string path = Art + "Materiais/Farol_" + key + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { Directory.CreateDirectory(Art + "Materiais"); m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
        var (color, texture, scale) = Look[key];
        m.SetFloat("_Glossiness", 0); m.SetFloat("_Metallic", 0); m.SetFloat("_SpecularHighlights", 0); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        m.SetFloat("_GlossyReflections", 0); m.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
        if (texture != null)
        {
            var map = Tex(texture); Color mean = Average(map), linear = color.linear;
            m.mainTexture = map; m.mainTextureScale = Vector2.one * scale;
            color = new Color(linear.r / mean.r, linear.g / mean.g, linear.b / mean.b).gamma;
        }
        color.a = key == "Vidro_Lanterna" ? .05f : key == "Vidro_Lente" ? .42f : 1f;
        if (color.a < 1) Transparent(m);
        if (key.StartsWith("Vidro") || key == "Chama") Emissive(m);
        m.color = color; EditorUtility.SetDirty(m);
        return m;
    }
    static void Transparent(Material m)
    {
        m.SetFloat("_Mode", 3); m.SetOverrideTag("RenderType", "Transparent"); m.SetInt("_SrcBlend", 1); m.SetInt("_DstBlend", 10); m.SetInt("_ZWrite", 0);
        m.DisableKeyword("_ALPHATEST_ON"); m.DisableKeyword("_ALPHABLEND_ON"); m.EnableKeyword("_ALPHAPREMULTIPLY_ON"); m.renderQueue = 3000;
    }
    static void Emissive(Material m) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor", Color.black); }   // acende pelo VillageNightLights
    static Color Average(Texture2D texture)
    {
        var copy = new Texture2D(2, 2, TextureFormat.RGBA32, false); copy.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(texture)));
        Color sum = Color.black; var all = copy.GetPixels(); foreach (var p in all) sum += p.linear; UnityEngine.Object.DestroyImmediate(copy); return sum / all.Length;
    }

    static void Import()
    {
        AssetDatabase.Refresh();
        foreach (string name in new[] { "cobre_oxidado", "pedra_farol", "reboco_farol" })
        {
            var tex = (TextureImporter)AssetImporter.GetAtPath(Art + "Texturas/" + name + "_64.png");
            if (tex.filterMode != FilterMode.Point) { tex.filterMode = FilterMode.Point; tex.textureCompression = TextureImporterCompression.Uncompressed; tex.SaveAndReimport(); }
        }
        var made = Look.Keys.ToDictionary(k => k, Mat);
        foreach (string path in Directory.GetFiles(Art + "Modelos", "*.fbx"))
        {
            var fbx = (ModelImporter)AssetImporter.GetAtPath(path);
            var map = fbx.GetExternalObjectMap(); bool changed = fbx.userData != "farol";
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
            {
                string key = m.name.Replace("Farol_", ""); var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name);
                if (!map.ContainsKey(id) && made.ContainsKey(key)) { fbx.AddRemap(id, made[key]); changed = true; }
            }
            if (!changed) continue;
            fbx.importAnimation = false; fbx.animationType = ModelImporterAnimationType.None; fbx.importCameras = fbx.importLights = fbx.importBlendShapes = false;
            fbx.importNormals = ModelImporterNormals.Import; fbx.importTangents = ModelImporterTangents.None; fbx.isReadable = Path_(path).StartsWith("COL_"); fbx.userData = "farol"; fbx.SaveAndReimport();
        }
    }
    static string Path_(string p) => System.IO.Path.GetFileName(p);

    // ---------- prefab ----------
    static GameObject Child(Transform parent, string name) { var g = new GameObject(name); g.transform.SetParent(parent, false); return g; }
    static Transform Put(string asset, Transform parent, Vector3 at, float yaw = 0, float scale = 1, string name = null, bool box = false)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(asset); if (!source) throw new InvalidOperationException("Modelo ausente: " + asset);
        var holder = Child(parent, name ?? System.IO.Path.GetFileNameWithoutExtension(asset)); holder.layer = Solid;
        var g = (GameObject)PrefabUtility.InstantiatePrefab(source, holder.transform); g.transform.localPosition = Vector3.zero;
        foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.layer = Solid;
        if (box)
        {
            var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);   // o suporte ainda está sem giro
            b.center -= holder.transform.position; var c = holder.AddComponent<BoxCollider>(); c.center = b.center; c.size = b.size;
            if (b.size.y < 1) { c.size = new Vector3(b.size.x, 1, b.size.z); c.center = new Vector3(b.center.x, b.min.y + .5f, b.center.z); }      // móvel baixo não vira degrau
        }
        holder.transform.localPosition = at; holder.transform.localRotation = Quaternion.Euler(0, yaw, 0); holder.transform.localScale = Vector3.one * scale;
        return holder.transform;
    }
    static Transform Part(string model, Transform parent, Vector3 at = default, float yaw = 0, float scale = 1, bool box = false) => Put(Art + "Modelos/" + model + ".fbx", parent, at, yaw, scale, model, box);
    static void MeshSolid(string model, Transform parent)
    {
        var g = Child(parent, model); g.layer = Solid; var f = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Modelos/" + model + ".fbx").GetComponentInChildren<MeshFilter>();
        g.transform.localRotation = f.transform.localRotation; g.transform.localScale = f.transform.localScale; g.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
    }
    static Light Lamp(Transform parent, string name, Vector3 at, Color color, float power, float range, bool on)
    {
        var l = Child(parent, name).AddComponent<Light>(); l.transform.localPosition = at; l.type = LightType.Point; l.color = color; l.intensity = power; l.range = range; l.shadows = LightShadows.None; l.enabled = on; return l;
    }

    [MenuItem("Freyja/Farol/1 · Montar o prefab")]
    public static string Build()
    {
        Import();
        var root = new GameObject("Farol");
        try
        {
            var tower = Child(root.transform, "Torre").transform; var parts = new Dictionary<string, Renderer>();
            foreach (string model in Directory.GetFiles(Art + "Modelos", "Farol_*.fbx").Select(System.IO.Path.GetFileNameWithoutExtension).OrderBy(n => n))
                if (model != "Farol_Porta") parts[model] = Part(model, tower).GetComponentInChildren<Renderer>();
            Part("Farol_Porta", tower, new Vector3(-3.32f, 0, .5f), 195, 1, true);

            var solid = Child(root.transform, "Colisão").transform;
            foreach (string model in new[] { "COL_Farol_Paredes", "COL_Farol_Escada", "COL_Farol_Piso" }) MeshSolid(model, solid);

            var room = Child(root.transform, "Sala do faroleiro").transform; const float wall = 2.3f, d = .70710678f;
            Vector3 NE(float along, float y, float off) => new Vector3(d * (wall - off) - d * along, y, d * (wall - off) + d * along);   // parede de frente para a câmera
            Put(Env + "CaisModular171/interior_mesa_de_registro_105.fbx", room, new Vector3(-.17f, 0, wall - .28f), 180, 1, "Escrivaninha", true);
            Put(Env + "CaisModular171/interior_caderno_de_chegadas.fbx", room, new Vector3(-.24f, .80f, wall - .36f), 174, 1.2f, "Livro de vigia");
            var lamp = Put(Env + "Gruta235/Lampiao_Gruta.fbx", room, new Vector3(-.57f, .80f + .42f * .85f, wall - .20f), 0, .85f, "Lampião da mesa").GetComponentInChildren<Renderer>();   // origem na alça
            lamp.sharedMaterials = lamp.sharedMaterials.Select(m => Mat(m.name.Contains("Brilho") ? "Vidro_Lampiao" : "Ferro")).ToArray();   // o material da gruta só vale lá embaixo
            Put(Env + "CasaFaria185/grupo_livros.fbx", room, new Vector3(.17f, .80f, wall - .20f), 180, .72f, "Livros");
            Part("Item_Tinteiro_Pena", room, new Vector3(.08f, .80f, wall - .44f), 200, 1.1f);
            Part("Item_Banquinho", room, new Vector3(-.42f, 0, wall - .92f), 20, 1, true);
            Put(Env + "B2Modular158/armario.fbx", room, NE(.30f, -.06f, .27f), 225, 1, "Armário de manutenção", true);
            Put(Inv + "INT-076_caixa_de_pequenos_reparos.fbx", room, NE(.44f, .92f, .27f), 225, .92f, "Caixa de reparos");
            Part("Item_Ferramentas_Pote", room, NE(.02f, .92f, .24f), 225);
            Part("Item_Panos_Ganchos", room, NE(.30f, 1.62f, .005f), 45);
            Put(Env + "Padaria181/prateleira_leve_090.fbx", room, NE(.30f, 1.98f, .02f), 225, 1, "Prateleira");
            Part("Item_Rolo_Corda", room, NE(.55f, 2.02f, .14f), 130, .62f); Part("Item_Lata_Oleo", room, NE(.24f, 2.02f, .13f), 90); Part("Item_Almotolia", room, NE(.03f, 2.02f, .13f), 190);
            Put(Env + "Venda177/latas_querosene.fbx", room, new Vector3(-d * (wall - .18f), 0, d * (wall - .18f)), 135, 1, "Latas de querosene", true);

            var lights = Child(root.transform, "Luzes").transform; var warm = new Color(1, .9f, .78f);
            Lamp(lights, "Luz interna", new Vector3(-.5f, 2.3f, -.3f), warm, .7f, 4.5f, true); Lamp(lights, "Luz interna", new Vector3(-.3f, 4.5f, .2f), warm, .55f, 4.5f, true);
            var beacon = Lamp(lights, "Luz da lente", new Vector3(-.28f, Floor + 1f, 0), new Color(1, .70f, .36f), 2.4f, 17f, false);
            var desk = Lamp(lights, "Luz do lampião", new Vector3(-.5f, 1.25f, wall - .5f), new Color(1, .62f, .28f), 1.5f, 4.5f, false);
            var beam = Beam(lights);

            // Os vidros e luzes usam o mesmo sistema noturno das casas; o relógio da cena entra no passo 3.
            var night = root.AddComponent<VillageNightLights>(); var so = new SerializedObject(night); var list = so.FindProperty("fixtures");
            void Fixture(Light source, Color glow, float power, params Renderer[] panes)
            {
                int i = list.arraySize++; var f = list.GetArrayElementAtIndex(i); f.FindPropertyRelative("source").objectReferenceValue = source; f.FindPropertyRelative("nightIntensity").floatValue = power;
                f.FindPropertyRelative("nightEmission").colorValue = glow; f.FindPropertyRelative("delayHours").floatValue = 0; var p = f.FindPropertyRelative("panes"); p.arraySize = panes.Length;
                for (int k = 0; k < panes.Length; k++) p.GetArrayElementAtIndex(k).objectReferenceValue = panes[k];
            }
            Fixture(beacon, new Color(1.9f, 1.15f, .5f), 2.4f, parts["Farol_Chama"], beam);
            Fixture(null, new Color(.85f, .46f, .14f), 0, parts["Farol_Lente"]);
            Fixture(null, new Color(.30f, .16f, .05f), 0, parts["Farol_Lanterna_Fundo"], parts["Farol_Lanterna_Frente"]);
            Fixture(desk, new Color(1f, .55f, .18f), 1.5f, lamp, parts["Farol_Parede_N"], parts["Farol_Parede_S"], parts["Farol_Parede_SW"]);
            so.ApplyModifiedPropertiesWithoutUndo(); night.enabled = false;

            // Corte: no térreo somem as faces voltadas para a câmera fixa; na lanterna, a cobertura e o vidro da frente.
            var reveal = root.AddComponent<BuildingReveal>(); reveal.PlaceName = "Farol"; reveal.Interior = new Bounds(new Vector3(0, 3, 0), new Vector3(4.5f, 7.2f, 4.5f));
            Renderer[] Pick(params string[] names) => names.Select(n => parts["Farol_" + n]).ToArray();
            reveal.Floors = new[]
            {
                new BuildingReveal.Floor { Interior = new Bounds(new Vector3(0, 1.8f, 0), new Vector3(4.5f, 4.8f, 4.5f)), Elevation = 0, Hidden = Pick("Parede_W", "Parede_SW", "Parede_S", "Galeria_Frente", "Guarda_Frente", "Lanterna_Frente") },
                new BuildingReveal.Floor { Interior = new Bounds(new Vector3(0, 5.6f, 0), new Vector3(6.1f, 3.0f, 6.1f)), Elevation = Floor, Hidden = Pick("Cobertura", "Lanterna_Frente") },
            };
            PrefabUtility.SaveAsPrefabAsset(root, Prefab);
            int tris = root.GetComponentsInChildren<MeshFilter>().Sum(m => (int)Enumerable.Range(0, m.sharedMesh.subMeshCount).Sum(s => (long)m.sharedMesh.GetIndexCount(s)) / 3);
            return $"prefab ok; renderers={root.GetComponentsInChildren<Renderer>().Length} tris={tris} colisores={root.GetComponentsInChildren<Collider>().Length}";
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    /// <summary>Facho curto sobre o mar: cone só com emissão, que o mesmo sistema noturno acende.</summary>
    static Renderer Beam(Transform parent)
    {
        string mesh = Art + "Materiais/Farol_Facho.asset", tex = Art + "Texturas/facho_64.png", mat = Art + "Materiais/Farol_Facho.mat";
        if (!File.Exists(tex))
        {
            var t = new Texture2D(64, 1, TextureFormat.RGB24, false); for (int i = 0; i < 64; i++) { float k = i / 63f, v = Mathf.Pow(1 - k, 1.7f) * .20f * Mathf.SmoothStep(0, 1, k * 9); t.SetPixel(i, 0, new Color(v, v, v)); }
            File.WriteAllBytes(tex, t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t); AssetDatabase.ImportAsset(tex);
            var importer = (TextureImporter)AssetImporter.GetAtPath(tex); importer.wrapMode = TextureWrapMode.Clamp; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.mipmapEnabled = false; importer.SaveAndReimport();
        }
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(mesh); bool isNew = !m; if (isNew) m = new Mesh(); m.Clear(); m.name = "Farol_Facho";
        const int n = 10; const float length = 15; var v3 = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        for (int i = 0; i <= n; i++)
        {
            float a = Mathf.PI * 2 * i / n; var dir = new Vector3(0, Mathf.Cos(a), Mathf.Sin(a)); v3.Add(new Vector3(.3f, 0, 0) + dir * .30f); uv.Add(new Vector2(0, .5f)); v3.Add(new Vector3(length, 0, 0) + dir * 1.7f); uv.Add(new Vector2(1, .5f));
            if (i < n) { int k = i * 2; tri.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3, k, k + 2, k + 1, k + 2, k + 3, k + 1 }); }
        }
        m.SetVertices(v3); m.SetUVs(0, uv); m.SetNormals(v3.Select((_, i) => new Vector3(-.093f, Mathf.Cos(Mathf.PI * 2 * (i / 2) / n), Mathf.Sin(Mathf.PI * 2 * (i / 2) / n)).normalized).ToList()); m.SetTriangles(tri, 0); m.RecalculateBounds(); if (isNew) AssetDatabase.CreateAsset(m, mesh);
        var glow = AssetDatabase.LoadAssetAtPath<Material>(mat); if (!glow) { glow = new Material(Shader.Find("Freyja/Farol/Facho")); AssetDatabase.CreateAsset(glow, mat); }
        glow.shader = Shader.Find("Freyja/Farol/Facho"); glow.shaderKeywords = Array.Empty<string>(); glow.renderQueue = -1; glow.SetColor("_EmissionColor", Color.black);
        glow.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(tex)); EditorUtility.SetDirty(glow);
        var g = Child(parent, "Facho"); g.transform.localPosition = new Vector3(-.28f, Floor + 1.1f, 0); g.transform.localRotation = Quaternion.Euler(0, 40, -3);   // para sudeste, mar aberto
        g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = glow; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return r;
    }

    // ---------- terreno ----------
    static Transform Island => GameObject.Find("Ilha v3 — teste").transform;
    static Terrain Land => Island.Find("Terreno v3 (heightmap)").GetComponent<Terrain>();
    static float Segment(Vector2 p, Vector2 a, Vector2 b, out float t) { t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude); return Vector2.Distance(p, Vector2.Lerp(a, b, t)); }
    static float RouteDistance(Vector2 p, out float along)
    {
        float d0 = Segment(p, Path[0], Path[1], out float t0), d1 = Segment(p, Path[1], Path[2], out float t1); along = d0 < d1 ? t0 * .31f : .31f + t1 * .69f; return Mathf.Min(d0, d1);
    }
    static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));   // o SmoothStep do Unity interpola valores, não limites
    static float Rim(Vector2 p) { var v = p - Center; float a = Mathf.Atan2(v.y, v.x); return v.magnitude - (5.9f + .35f * Mathf.Sin(3 * a + 1) + .25f * Mathf.Sin(5 * a + 2.2f)); }
    /// <summary>Altura do promontório e distância até a borda (negativa do lado de dentro).</summary>
    static float Shape(Vector2 p, float old, out float edge)
    {
        float plateau = Rim(p), route = RouteDistance(p, out float along) - 1.35f; edge = Mathf.Min(plateau, route);
        float lane = Mathf.Lerp(24.1f, Ground, Mathf.SmoothStep(0, 1, along)), top = Mathf.Lerp(lane, Ground, Mathf.Clamp01(.5f + (route - plateau) * .5f));
        top += (Mathf.PerlinNoise(p.x * .7f, p.y * .7f) - .5f) * .10f * Mathf.Clamp01((Vector2.Distance(p, Center) - 4.9f));
        if (edge > 0)
        {
            var away = (p - Center).normalized; float sea = Mathf.Clamp01(.5f + .5f * (away.x + away.y) * .7071f), steep = Mathf.Lerp(2.3f, 4.2f, sea);   // o lado do mar cai quase a prumo
            top -= steep * (edge - .25f * (1 - Mathf.Exp(-edge / .25f))) * (1 + .35f * (Mathf.PerlinNoise(p.x * .55f + 9, p.y * .55f) - .5f));
        }
        float near = 1 - Smooth(1f, 2.2f, route + 1.35f), cap = old + Mathf.Max(0, Segment(p, TrailA, TrailB, out _) - Mathf.Lerp(1.5f, 1.25f, near)) * Mathf.Lerp(3.2f, 5f, near);      // folga para a escada da trilha
        float now = Mathf.Max(old, Mathf.Min(top, cap));
        return now > lane ? Mathf.Lerp(now, lane, 1 - Smooth(.55f, 1.15f, route + 1.35f)) : now;      // a trilha corta a lombada que havia entre a escada e o patamar
    }

    [MenuItem("Freyja/Farol/2 · Abrir o lugar no terreno")]
    public static string Carve()
    {
        var land = Land; var data = land.terrainData; Vector3 o = land.transform.position, size = data.size; int n = data.heightmapResolution, na = data.alphamapResolution, layers = data.alphamapLayers;
        var area = Rect.MinMaxRect(411, 37, 446, 68);
        int X(float x, int r) => Mathf.RoundToInt((x - o.x) / size.x * (r - 1)); int Z(float z, int r) => Mathf.RoundToInt((z - o.z) / size.z * (r - 1));
        int hx = X(area.xMin, n), hz = Z(area.yMin, n), hw = X(area.xMax, n) - hx, hh = Z(area.yMax, n) - hz, ax = X(area.xMin, na), az = Z(area.yMin, na), aw = X(area.xMax, na) - ax, ah = Z(area.yMax, na) - az;
        // A cópia do terreno original permite refazer ou desfazer. Apague-a se o entorno for mudado por outra entrega.
        if (File.Exists(Backup)) Restore(data, hx, hz, hw, hh, ax, az, aw, ah, layers); else Save(data, hx, hz, hw, hh, ax, az, aw, ah, layers);

        var before = data.GetHeights(hx, hz, hw, hh); var heights = (float[,])before.Clone(); int changed = 0;
        for (int j = 0; j < hh; j++) for (int i = 0; i < hw; i++)
        {
            var p = new Vector2(o.x + (hx + i) * size.x / (n - 1), o.z + (hz + j) * size.z / (n - 1)); float old = before[j, i] * size.y + o.y, now = Shape(p, old, out _);
            if (Mathf.Abs(now - old) > .001f) { heights[j, i] = (now - o.y) / size.y; changed++; }
        }
        data.SetHeights(hx, hz, heights);

        var paint = data.GetAlphamaps(ax, az, aw, ah);   // 0 grama, 2 calçamento, 3 terra
        for (int j = 0; j < ah; j++) for (int i = 0; i < aw; i++)
        {
            var p = new Vector2(o.x + (ax + i) * size.x / (na - 1), o.z + (az + j) * size.z / (na - 1)); float old = Sample(before, hx, hz, p, o, size, n), now = Shape(p, old, out float edge);
            float noise = Mathf.PerlinNoise(p.x * 1.7f, p.y * 1.7f) - .5f, route = RouteDistance(p, out float along); bool raised = now > old + .04f;
            float mix = raised ? 1 : edge < 0 ? Mathf.Clamp01(-edge * 3) : 0; if (mix <= 0) continue;
            float lane = 1 - Smooth(.55f, 1.05f, route + noise * .7f), yard = 1 - Smooth(3.5f, 4.1f, Vector2.Distance(p, Center) + noise * .8f), cliff = Smooth(.05f, .75f, edge + noise * .6f);
            float dirt = Mathf.Max(cliff, Mathf.Max(lane, yard)), sand = .5f * Mathf.Max(lane, yard * .6f) * (1 - cliff); if (along < .12f && paint[j, i, 2] > .4f) mix *= .25f;
            for (int k = 0; k < layers; k++) paint[j, i, k] = Mathf.Lerp(paint[j, i, k], k == 3 ? dirt - sand : k == 1 ? sand : k == 0 ? 1 - dirt : 0, mix);
        }
        data.SetAlphamaps(ax, az, paint); EditorUtility.SetDirty(data);

        // Árvores soterradas saem; arbustos e flores sobem com o chão ou saem se caíram no paredão.
        int off = 0, moved = 0;
        foreach (string group in new[] { "Matas", "Arbustos", "Flores" }) foreach (Transform t in Island.Find(group))
        {
            var p = new Vector2(t.position.x, t.position.z); if (!area.Contains(p)) continue; float old = Sample(before, hx, hz, p, o, size, n), now = Shape(p, old, out float edge); if (now < old + .15f) continue;
            Undo.RecordObject(t.gameObject, "Farol"); Undo.RecordObject(t, "Farol");
            if (group == "Matas" || edge > -.3f || Vector2.Distance(p, Center) < 4) { if (t.gameObject.activeSelf) off++; t.gameObject.SetActive(false); }
            else { t.position = new Vector3(p.x, now, p.y); moved++; }
        }
        var mark = Island.Find("Marcadores/Lagarta 08"); if (mark) { var p = mark.position; p.y = land.SampleHeight(p) + o.y + .5f; mark.position = p; }
        EditorSceneManager.MarkSceneDirty(land.gameObject.scene); AssetDatabase.SaveAssets();
        return $"alturas mudadas={changed} vegetação retirada={off} reassentada={moved}";
    }
    static float Sample(float[,] h, int hx, int hz, Vector2 p, Vector3 o, Vector3 size, int n)
    {
        float x = (p.x - o.x) / size.x * (n - 1) - hx, z = (p.y - o.z) / size.z * (n - 1) - hz; int i = Mathf.Clamp((int)x, 0, h.GetLength(1) - 2), j = Mathf.Clamp((int)z, 0, h.GetLength(0) - 2); float u = Mathf.Clamp01(x - i), v = Mathf.Clamp01(z - j);
        return Mathf.Lerp(Mathf.Lerp(h[j, i], h[j, i + 1], u), Mathf.Lerp(h[j + 1, i], h[j + 1, i + 1], u), v) * size.y + o.y;
    }
    static void Save(TerrainData data, int hx, int hz, int hw, int hh, int ax, int az, int aw, int ah, int layers)
    {
        using var w = new BinaryWriter(File.Create(Backup)); foreach (float v in data.GetHeights(hx, hz, hw, hh)) w.Write(v); foreach (float v in data.GetAlphamaps(ax, az, aw, ah)) w.Write((byte)Mathf.RoundToInt(v * 255));
    }
    static void Restore(TerrainData data, int hx, int hz, int hw, int hh, int ax, int az, int aw, int ah, int layers)
    {
        using var r = new BinaryReader(File.OpenRead(Backup)); var h = new float[hh, hw]; var a = new float[ah, aw, layers];
        for (int j = 0; j < hh; j++) for (int i = 0; i < hw; i++) h[j, i] = r.ReadSingle(); for (int j = 0; j < ah; j++) for (int i = 0; i < aw; i++) for (int k = 0; k < layers; k++) a[j, i, k] = r.ReadByte() / 255f;
        data.SetHeights(hx, hz, h); data.SetAlphamaps(ax, az, a);
    }

    // ---------- cena ----------
    static float HeightAt(Vector2 p) => Land.SampleHeight(new Vector3(p.x, 0, p.y)) + Land.transform.position.y;

    [MenuItem("Freyja/Farol/3 · Pôr na cena")]
    public static string Place()
    {
        var scene = EditorSceneManager.GetActiveScene(); var lots = Island.Find("Lotes"); var old = lots.Find("Farol"); if (old) Undo.DestroyObjectImmediate(old.gameObject);
        var lot = new GameObject("Farol"); Undo.RegisterCreatedObjectUndo(lot, "Farol"); lot.transform.SetParent(lots, false); lot.transform.position = new Vector3(Center.x, Ground + Step, Center.y);
        var tower = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab), lot.transform); tower.name = "Construção — Farol"; tower.transform.localPosition = Vector3.zero;
        var night = tower.GetComponent<VillageNightLights>(); var so = new SerializedObject(night); so.FindProperty("clock").objectReferenceValue = UnityEngine.Object.FindFirstObjectByType<CoastalDayNight>(); so.ApplyModifiedPropertiesWithoutUndo(); night.enabled = true;

        // Rochas: (modelo, ângulo em torno da torre, distância, altura do topo sobre o patamar, escala, giro)
        var site = Child(lot.transform, "Costão").transform; int rocks = 0;
        var tops = new Dictionary<string, float> { ["Rocha_Costao_A"] = 5.1f, ["Rocha_Costao_B"] = 3.2f, ["Rocha_Massa_C"] = 1.7f, ["Rocha_Laje_D"] = .55f, ["Rocha_Pequena_E"] = .6f };
        foreach (var (model, angle, radius, top, scale, turn) in new[]
        {
            ("Rocha_Costao_B", 222f, 6.1f, -.10f, .80f, 0f), ("Rocha_Costao_A", 246f, 6.0f, .10f, .78f, 6f), ("Rocha_Costao_B", 268f, 6.3f, -.25f, .95f, -8f), ("Rocha_Costao_A", 291f, 6.5f, .15f, .95f, 4f),
            ("Rocha_Costao_A", 316f, 6.5f, -.15f, 1.05f, -6f), ("Rocha_Costao_B", 338f, 6.3f, .45f, 1.1f, 5f), ("Rocha_Costao_A", 2f, 6.2f, .35f, 1.05f, 0f), ("Rocha_Costao_A", 32f, 6.1f, .55f, 1.0f, 8f),
            ("Rocha_Costao_A", 62f, 6.1f, .45f, 1.05f, -5f), ("Rocha_Costao_A", 92f, 6.2f, .55f, 1.0f, 6f), ("Rocha_Costao_B", 120f, 6.2f, .60f, 1.15f, 0f), ("Rocha_Costao_B", 147f, 6.0f, .75f, 1.0f, -8f),
            ("Rocha_Massa_C", 163f, 6.4f, .95f, .85f, 20f), ("Rocha_Massa_C", 256f, 7.0f, -2.3f, .85f, 15f), ("Rocha_Massa_C", 279f, 7.6f, -3.6f, 1.0f, -20f), ("Rocha_Massa_C", 303f, 8.1f, -4.2f, 1.1f, 35f),
            ("Rocha_Laje_D", 325f, 5.0f, .30f, .8f, 30f), ("Rocha_Pequena_E", 231f, 4.7f, .42f, .8f, 60f), ("Rocha_Pequena_E", 285f, 4.6f, .36f, .7f, 200f), ("Rocha_Laje_D", 135f, 4.7f, .45f, .75f, 10f),
        })
        {
            float a = angle * Mathf.Deg2Rad; var p = Center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            Rock(site, model, new Vector3(p.x, Ground + top - tops[model] * scale, p.y), 90 - angle + 180 + turn, scale); rocks++;     // face -Y do modelo voltada para fora
        }
        foreach (var (model, x, z, sink, scale, turn) in new[] { ("Rocha_Pequena_E", 417.0f, 50.4f, .1f, .9f, 40f), ("Rocha_Massa_C", 418.6f, 51.5f, .5f, .75f, 160f), ("Rocha_Pequena_E", 420.6f, 46.9f, .1f, .75f, 120f) })
        { Rock(site, model, new Vector3(x, HeightAt(new Vector2(x, z)) - sink, z), turn, scale); rocks++; }

        // Cerca do lado da queda, acompanhando a trilha
        var fence = Child(lot.transform, "Cerca da trilha").transform; var posts = new[] { new Vector2(417.1f, 46.55f), new Vector2(418.65f, 47.4f), new Vector2(420.2f, 48.3f), new Vector2(421.6f, 48.95f) };
        for (int i = 0; i < posts.Length; i++)
        {
            Vector3 Foot(int k) => new Vector3(posts[k].x, HeightAt(posts[k]), posts[k].y); var at = Foot(i); Part("Cerca_Estaca", fence).position = at;
            if (i == posts.Length - 1) continue;
            var span = Foot(i + 1) - at; var g = Part("Cerca_Corrente", fence); g.position = at + Vector3.up * .78f; g.rotation = Quaternion.LookRotation(span) * Quaternion.Euler(0, -90, 0); g.localScale = new Vector3(span.magnitude / 1.9f, 1, 1);   // só a corrente inclina
            var c = g.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(.95f, -.28f, 0); c.size = new Vector3(1.9f, 1.1f, .12f);
        }

        // Arbustos e flores copiados da própria ilha
        var plants = Child(lot.transform, "Vegetação").transform; var rng = new System.Random(236); int planted = 0;
        void Plant(string group, int amount, float min, float max)
        {
            var source = Island.Find(group).Cast<Transform>().Where(t => t.gameObject.activeSelf).ToArray();
            for (int tries = 0, done = 0; done < amount && tries < 400; tries++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2, r = Mathf.Lerp(min, max, (float)rng.NextDouble()); var p = Center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; if (Rim(p) > -.35f || RouteDistance(p, out _) < 1.15f || p.x < Center.x - 3 && Mathf.Abs(p.y - Center.y) < 1.7f) continue;
                var g = UnityEngine.Object.Instantiate(source[rng.Next(source.Length)].gameObject, plants); g.name = group == "Flores" ? "Flor do farol" : "Arbusto do farol"; g.transform.position = new Vector3(p.x, HeightAt(p), p.y); g.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360, 0); done++; planted++;
            }
        }
        Plant("Arbustos", 9, 4.1f, 6f); Plant("Flores", 16, 3.9f, 6f);
        int tufts = Grass(lot.transform, rng);
        EditorSceneManager.MarkSceneDirty(scene);
        return $"rochas={rocks} plantas={planted} tufos={tufts} em {lot.transform.position}";
    }
    static void Rock(Transform parent, string model, Vector3 at, float yaw, float scale)
    {
        var g = Part(model, parent); g.position = at; g.rotation = Quaternion.Euler(0, yaw, 0); g.localScale = Vector3.one * scale; var f = g.GetComponentInChildren<MeshFilter>(); f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
    }

    static int Grass(Transform parent, System.Random rng)
    {
        var source = Island.Find("Grama v3 (CoastalGrass)").GetComponent<CoastalGrass>(); var meshes = new SerializedObject(source).FindProperty("tuftMeshes"); var data = Land.terrainData; Vector3 o = Land.transform.position;
        var cells = new Dictionary<(int, int), (List<Matrix4x4>[] v, Bounds b)>(); int total = 0; const float step = .18f; var box = Rect.MinMaxRect(414, 43, 434, 58);
        for (float z = box.yMin; z < box.yMax; z += step) for (float x = box.xMin; x < box.xMax; x += step)
        {
            var p = new Vector2(x + ((float)rng.NextDouble() - .5f) * step, z + ((float)rng.NextDouble() - .5f) * step); float pick = (float)rng.NextDouble(), size = (float)rng.NextDouble(), yaw = (float)rng.NextDouble() * 360;
            if (Mathf.Min(Rim(p), RouteDistance(p, out _) - 1.35f) > .1f || Vector2.Distance(p, Center) < 3.75f || p.x < 415.6f) continue;
            var a = data.GetAlphamaps(Mathf.RoundToInt((p.x - o.x) / data.size.x * (data.alphamapResolution - 1)), Mathf.RoundToInt((p.y - o.z) / data.size.z * (data.alphamapResolution - 1)), 1, 1); if (a[0, 0, 0] < .4f) continue;
            int kind = pick < .29f ? 0 : pick < .54f ? 1 : 2; var at = new Vector3(p.x, HeightAt(p) + .003f, p.y); float scale = Mathf.Lerp(.57f, 1, size); var key = (Mathf.FloorToInt(at.x / 8), Mathf.FloorToInt(at.z / 8));
            if (!cells.TryGetValue(key, out var c)) c = (Enumerable.Range(0, 3).Select(_ => new List<Matrix4x4>()).ToArray(), new Bounds(at, Vector3.zero));
            c.v[kind].Add(Matrix4x4.TRS(at, Quaternion.Euler(0, yaw, 0), Vector3.one * scale)); var mb = ((Mesh)meshes.GetArrayElementAtIndex(kind).objectReferenceValue).bounds;
            c.b.Encapsulate(new Bounds(at, Vector3.one * 2 * (scale * (mb.center.magnitude + mb.extents.magnitude) + CoastalGrassLayout.MaxWindBend))); cells[key] = c; total++;
        }
        const int max = CoastalGrassLayout.MaxBatchSize;
        var packed = cells.Values.Select(c => new CoastalGrassLayout.Cell { Bounds = c.b, Batches = c.v.SelectMany((l, k) => Enumerable.Range(0, (l.Count + max - 1) / max).Select(b => new CoastalGrassLayout.Batch { MeshIndex = k, Instances = l.Skip(b * max).Take(max).ToArray() })).ToArray() }).ToArray();
        var layout = AssetDatabase.LoadAssetAtPath<CoastalGrassLayout>(GrassAsset); if (!layout) { layout = ScriptableObject.CreateInstance<CoastalGrassLayout>(); AssetDatabase.CreateAsset(layout, GrassAsset); }
        layout.SetCells(packed); EditorUtility.SetDirty(layout); AssetDatabase.SaveAssets();
        var g = Child(parent, "Grama do farol"); g.layer = source.gameObject.layer; g.transform.position = Vector3.zero; var grass = g.AddComponent<CoastalGrass>(); EditorUtility.CopySerialized(source, grass);
        var so = new SerializedObject(grass); so.FindProperty("layout").objectReferenceValue = layout; so.ApplyModifiedPropertiesWithoutUndo(); return total;
    }
}
