using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Freyja.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Spec 235: monta o prefab da gruta a partir dos FBX e da montagem gerados em Source/Blender/Dungeon235,
/// e o coloca na cena no lugar do túnel 183. Os dois acessos (encosta e alçapão) ficam onde estavam.
/// </summary>
public static class BuildGruta235
{
    const string Art = "Assets/_Project/Art/Environment/Gruta235/";
    const string Prefab = "Assets/_Project/Prefabs/Gruta_235.prefab";
    const string Rustico = "Assets/_Project/Art/Environment/Tunel183Rustico/";
    const string RootName = "Mina — gruta 235";
    // Os colisores ficam fora de CaisSolid: a câmera trata essa camada como obstáculo e daria o jogador por escondido.
    const int MineLayer = 11, SolidLayer = MineLayer, WaterLayer = 4;
    static readonly Vector3 Origin = new Vector3(400f, -24f, 16f);

    [Serializable] class Prop { public string model; public float[] pos; public float rot, scale; public int level; public bool solid, flip; public string water; }
    [Serializable] class Lamp { public float[] pos, color; public float range, power; public int level; public string kind; }
    [Serializable] class LakeMap { public float[] min, size; public float reach; }
    [Serializable] class Montage { public float water; public Prop[] props; public Lamp[] lights; public string[] sectors; public LakeMap lakeMap; }

    static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

    [MenuItem("Freyja/Gruta/1 · Montar o prefab")]
    public static string Build()
    {
        NameLayer();
        CopySources();
        ImportSettings();
        MakeMaterials();
        // As zonas têm contornos em listas de listas, que o JsonUtility não lê.
        string json = File.ReadAllText(Art + "montagem.json");
        var plan = JsonUtility.FromJson<Montage>(json);

        var root = new GameObject("Gruta_235");
        try
        {
            var always = Child(root, "Ligações entre níveis"); var shoring = Child(root, "Nível das escoras");
            var lake = Child(root, "Nível do lago"); var solid = Child(root, "Colisão"); var ceiling = Child(lake, "Teto visto só no reflexo");
            Transform Level(int n) => (n == 0 ? always : n == 1 ? shoring : n == 3 ? ceiling : lake).transform;

            foreach (string name in plan.sectors)
            {
                int level = name.Contains("_N1") ? 1 : 2;
                Place(name, Level(level), Vector3.zero, 0, 1, level, null);
            }
            Transform fall = null;
            foreach (Prop p in plan.props)
            {
                var at = new Vector3(p.pos[0], p.pos[1], p.pos[2]);
                var made = Place(p.model, Level(p.level), at, p.rot, p.scale, p.level, string.IsNullOrEmpty(p.water) ? null : p.water);
                if (p.flip) made.transform.localRotation = Quaternion.Euler(180, 0, 0) * made.transform.localRotation;
                if (p.solid && made) Block(solid.transform, made);
                if (p.water == "queda") fall = made.transform;
            }
            Collider(solid.transform, "COL_Gruta_N1", Vector3.zero, 0);
            Collider(solid.transform, "COL_Gruta_N2", Vector3.zero, 0);
            foreach (var pair in new[] { ("Poco_Vagonetes", "COL_Poco_Vagonetes"), ("Poco_Bomba", "COL_Poco_Bomba"), ("Ponte_Baixa", "COL_Ponte_Baixa") })
            {
                Prop p = plan.props.First(q => q.model == pair.Item1);
                Collider(solid.transform, pair.Item2, new Vector3(p.pos[0], p.pos[1], p.pos[2]), p.rot);
            }
            // Guarda-corpo do patamar da bomba: sem ele dava para cair no canal e ficar preso.
            Wall(solid.transform, "Guarda norte", new Vector3(5.5f, -2.1f, -9.68f), new Vector3(4.6f, 1.4f, .12f));
            Wall(solid.transform, "Guarda oeste", new Vector3(3.28f, -2.1f, -10.35f), new Vector3(.12f, 1.4f, 1.4f));
            Wall(solid.transform, "Guarda leste", new Vector3(7.72f, -2.1f, -10.35f), new Vector3(.12f, 1.4f, 1.4f));
            Slope(solid.transform, "Degraus da encosta", new Vector3(5.9f, 0f, 22.55f), 2.6f, 1.2f, 2.5f);

            var surface = lake.transform.Find("Lago_Superficie_Gruta");
            surface.gameObject.layer = WaterLayer;
            var mirror = surface.gameObject.AddComponent<LagoReflexo>();
            mirror.soNoReflexo = ceiling.GetComponentsInChildren<Renderer>();
            mirror.agua = surface.GetComponentInChildren<Renderer>();

            var cave = root.AddComponent<GrutaDaMina>();
            cave.nivelDasEscoras = shoring; cave.nivelDoLago = lake; cave.ligacoes = always; cave.lago = mirror; cave.cascata = fall;
            cave.alturaDaAgua = plan.water; cave.camadaDaMina = MineLayer;
            cave.materialDaRocha = materials["Rocha_N1"];
            cave.mapaDoLago = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "mapa_do_lago.png");
            cave.mapaCanto = new Vector2(plan.lakeMap.min[0], plan.lakeMap.min[1]);
            cave.mapaTamanho = new Vector2(plan.lakeMap.size[0], plan.lakeMap.size[1]);
            cave.luzes = plan.lights.Select(l => new GrutaDaMina.Luz
            {
                posicao = new Vector3(l.pos[0], l.pos[1], l.pos[2]), cor = new Color(l.color[0], l.color[1], l.color[2]),
                alcance = l.range, forca = l.power, nivel = l.level, tipo = l.kind,
            }).ToArray();
            cave.zonas = Zones(json);
            var box = new Bounds();
            foreach (var r in root.GetComponentsInChildren<Renderer>()) if (box.size == Vector3.zero) box = r.bounds; else box.Encapsulate(r.bounds);
            cave.limites = new Bounds(new Vector3(box.center.x, -2f, box.center.z), new Vector3(box.size.x, 10.5f, box.size.z));

            // Interior: mantém a câmera isométrica, cala o som de fora e mostra o nome do lugar.
            var reveal = root.AddComponent<BuildingReveal>();
            reveal.Interior = cave.limites; reveal.PlaceName = "A mina";

            Gate(root.transform, "Passagem — volta à encosta", new Vector3(5.9f, 1.3f, 24.3f), new Vector3(2.6f, 2.6f, .9f));
            Arrival(root.transform, "Chegada — vindo da encosta", new Vector3(5.7f, .06f, 20.9f), 200f);
            Gate(root.transform, "Passagem — sobe à ilhota", new Vector3(-.9f, 1f, 73.0f), new Vector3(1.7f, 2f, .7f));
            Arrival(root.transform, "Chegada — vindo da ilhota", new Vector3(-.9f, .06f, 71.0f), 180f);

            Directory.CreateDirectory("Assets/_Project/Prefabs");
            PrefabUtility.SaveAsPrefabAsset(root, Prefab);
            int tris = root.GetComponentsInChildren<MeshFilter>().Sum(m => m.sharedMesh ? (int)(m.sharedMesh.triangles.LongLength / 3) : 0);
            return $"prefab ok; renderers={root.GetComponentsInChildren<Renderer>().Length} tris={tris} colisores={root.GetComponentsInChildren<Collider>().Length} luzes={cave.luzes.Length} zonas={cave.zonas.Length} limites={cave.limites}";
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    [MenuItem("Freyja/Gruta/2 · Pôr na cena no lugar do túnel antigo")]
    public static string PlaceInScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var all = UnityEngine.Object.FindObjectsByType<PassagemMina>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        PassagemMina mouth = all.FirstOrDefault(p => p.name == "Passagem — boca da mina (ruína)"), hatch = all.FirstOrDefault(p => p.name == "Passagem — alçapão (ilhota)");
        if (!mouth || !hatch) return "ERRO: acessos da encosta ou da ilhota não encontrados";
        Transform access = mouth.transform.parent;
        Transform outside = access.Find("Chegada — de volta à ruína"), islet = access.Find("Chegada — na ilhota");
        if (!outside || !islet) return "ERRO: chegadas de fora não encontradas";

        var old = access.Find("Tunel_183");
        bool hadOld = old;
        if (hadOld) Undo.DestroyObjectImmediate(old.gameObject);
        var previous = access.Find(RootName);
        if (previous) Undo.DestroyObjectImmediate(previous.gameObject);
        var cave = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab), scene);
        cave.name = RootName;
        cave.transform.SetParent(access, false);
        cave.transform.SetPositionAndRotation(Origin, Quaternion.identity);
        Undo.RegisterCreatedObjectUndo(cave, "Gruta 235");

        Link(mouth, cave.transform.Find("Chegada — vindo da encosta"));
        Link(hatch, cave.transform.Find("Chegada — vindo da ilhota"));
        Link(cave.transform.Find("Passagem — volta à encosta").GetComponent<PassagemMina>(), outside);
        Link(cave.transform.Find("Passagem — sobe à ilhota").GetComponent<PassagemMina>(), islet);
        string surface = FixIslet(access);
        EditorSceneManager.MarkSceneDirty(scene);
        return surface + $" | gruta em {cave.transform.position}; túnel antigo removido={hadOld}; escala do pai={access.lossyScale}";
    }

    // Ilhota: a única chegada é por baixo. Boca de pedra no plano, canteiro do Joaquim e nada de travessia por fora.
    static readonly Vector3 IsletMouth = new Vector3(399.7f, 0f, 95.4f), IsletBeds = new Vector3(395.0f, 0f, 98f);

    static string FixIslet(Transform access)
    {
        Transform island = access.parent, lots = island.Find("Lotes");
        var gone = new[] { access.Find("Alçapão da mina (ilhota)"), access.Find("Saída da mina (ilhota)"), island.Find("Elementos provisórios/Travessia na maré baixa"), lots ? lots.Find("Mudas") : null };
        int removed = 0;
        foreach (var t in gone) if (t) { Undo.DestroyObjectImmediate(t.gameObject); removed++; }

        Vector3 mouth = Ground(IsletMouth), beds = Ground(IsletBeds);
        var exit = Outdoor("Ilhota_Saida", "Saída da mina (ilhota)", access, mouth);
        Side(exit, "Pedra oeste", new Vector3(-1.62f, 1f, .85f), new Vector3(1.45f, 2.6f, 1.9f));
        Side(exit, "Pedra leste", new Vector3(1.52f, 1f, .85f), new Vector3(1.25f, 2.6f, 1.9f));
        Side(exit, "Pedra do fundo", new Vector3(0f, 1f, 1.95f), new Vector3(3.6f, 2.6f, 1.1f));
        NightLamp(exit, new Vector3(-.52f, 1.70f, -.55f));
        var bed = Outdoor("Ilhota_Canteiro", "Mudas", lots ? lots : access, beds);
        foreach (float x in new[] { -1.45f, 0f, 1.45f }) Side(bed, "Leira", new Vector3(x, .06f, 0f), new Vector3(1.05f, .2f, 3.3f));

        var gate = access.Find("Passagem — alçapão (ilhota)");
        Undo.RecordObject(gate, "Ilhota");
        gate.SetPositionAndRotation(mouth + new Vector3(0f, 1f, .30f), Quaternion.identity);
        gate.GetComponent<PassagemMina>().tamanho = new Vector3(1.5f, 2f, .7f);
        foreach (var (name, z, turn) in new[] { ("Chegada — na ilhota", -1.5f, 180f), ("Acesso NPC — ilhota", -1.1f, 0f) })
        {
            var t = access.Find(name);
            if (!t) continue;
            Undo.RecordObject(t, "Ilhota");
            t.SetPositionAndRotation(Ground(mouth + new Vector3(0f, 0f, z)) + Vector3.up * .06f, Quaternion.Euler(0f, turn, 0f));
        }
        // A boca antiga na ruína não existe mais: os moradores entram pela mesma encosta do jogador.
        Transform npc = access.Find("Acesso NPC — ruína"), slope = access.Find("Chegada — de volta à ruína");
        if (npc && slope)
        {
            Undo.RecordObject(npc, "Ilhota");
            npc.position = slope.position;
        }
        return $"ilhota: {removed} removidos, boca em {mouth}";
    }

    // O lampião da boca acende e apaga com os da vila.
    static void NightLamp(GameObject owner, Vector3 at)
    {
        var clock = UnityEngine.Object.FindAnyObjectByType<Freyja.Environment.CoastalDayNight>(FindObjectsInactive.Include);
        if (!clock) return;
        var g = new GameObject("Luz local");
        g.transform.position = owner.transform.position + at;
        g.transform.SetParent(owner.transform, true);
        var l = g.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(1f, .61f, .31f); l.range = 4.5f; l.intensity = 0f;
        owner.SetActive(false);
        var night = owner.AddComponent<Freyja.Environment.VillageNightLights>();
        var so = new SerializedObject(night);
        so.FindProperty("clock").objectReferenceValue = clock;
        var all = so.FindProperty("fixtures"); all.arraySize = 1;
        var one = all.GetArrayElementAtIndex(0);
        one.FindPropertyRelative("source").objectReferenceValue = l;
        var panes = owner.GetComponentsInChildren<Renderer>(true);
        var list = one.FindPropertyRelative("panes"); list.arraySize = panes.Length;
        for (int i = 0; i < panes.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = panes[i];
        one.FindPropertyRelative("nightIntensity").floatValue = 2f;
        one.FindPropertyRelative("nightEmission").colorValue = new Color(1f, .48f, .14f) * 2f;
        so.ApplyModifiedPropertiesWithoutUndo();
        owner.SetActive(true);
    }

    static Vector3 Ground(Vector3 at)
    {
        var land = Terrain.activeTerrain;
        at.y = land.SampleHeight(at) + land.transform.position.y;
        return at;
    }

    static GameObject Outdoor(string model, string name, Transform parent, Vector3 at)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Art + model + ".fbx");
        var g = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        Undo.RegisterCreatedObjectUndo(g, "Ilhota");
        g.name = name;
        g.transform.SetPositionAndRotation(at, asset.transform.rotation);
        foreach (var r in g.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = r.sharedMaterials.Select(m => OutdoorMaterial(m.name.Replace("Gruta_Ext_", ""))).ToArray();
        return g;
    }

    static void Side(GameObject owner, string name, Vector3 at, Vector3 size)
    {
        var g = new GameObject(name) { layer = 8 };     // CaisSolid: na superfície a câmera deve contar a pedra como obstáculo
        g.transform.SetParent(owner.transform.parent, false);
        g.transform.position = owner.transform.position + at;
        g.AddComponent<BoxCollider>().size = size;
        var cut = g.AddComponent<UnityEngine.AI.NavMeshObstacle>();   // moradores contornam sem refazer a navegação da ilha
        cut.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
        cut.size = size;
        cut.carving = true;
        g.transform.SetParent(owner.transform, true);
    }

    // Mesma cor de Source/Blender/Dungeon235/Sculta/gruta.py, com a textura em pixels só variando o tom.
    static Material OutdoorMaterial(string key)
    {
        var (color, texture, scale) = key switch
        {
            "Ardosia_Neutra" => (new Color(.47f, .44f, .39f), "rocha_mina_64", .5f),
            "Ardosia_Quente" => (new Color(.56f, .51f, .42f), "rocha_mina_64", .5f),
            "Madeira_Cerne" => (new Color(.38f, .29f, .22f), "madeira_podre_32", .9f),
            "Madeira_Cinza" => (new Color(.46f, .40f, .33f), "madeira_podre_32", .9f),
            "Madeira_Clara" => (new Color(.52f, .44f, .35f), "madeira_podre_32", .9f),
            "Madeira_Fim" => (new Color(.32f, .26f, .22f), "madeira_podre_32", .9f),
            "Terra_Leira" => (new Color(.36f, .24f, .15f), "terra_mina_32", .8f),
            "Folha_Muda" => (new Color(.26f, .46f, .17f), null, 1f),
            "Folha_Clara" => (new Color(.44f, .60f, .22f), null, 1f),
            "Ferro_Mina" => (new Color(.27f, .29f, .29f), null, 1f),
            "Ferro_Ferrugem" => (new Color(.39f, .25f, .19f), null, 1f),
            "Vidro_Ambar" => (new Color(1f, .74f, .38f), null, 1f),
            _ => (new Color(.012f, .012f, .016f), (string)null, 1f),
        };
        var m = Plain("Ext_" + key, "Standard");
        m.SetFloat("_Glossiness", 0f); m.SetFloat("_Metallic", 0f);
        m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        m.SetFloat("_GlossyReflections", 0f); m.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
        if (texture != null)
        {
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(Rustico + "Texturas/" + texture + ".png");
            m.mainTexture = map; m.mainTextureScale = Vector2.one * scale;
            Color average = AverageColor(map), linear = color.linear;
            color = new Color(linear.r / average.r, linear.g / average.g, linear.b / average.b).gamma;
        }
        if (key == "Vidro_Ambar") { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(1f, .55f, .2f) * .8f); }
        color.a = 1f;
        m.color = color;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Color AverageColor(Texture2D texture)
    {
        var copy = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        copy.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(texture)));
        var pixels = copy.GetPixels();
        UnityEngine.Object.DestroyImmediate(copy);
        Color sum = Color.black;
        foreach (var p in pixels) sum += p.linear;
        sum /= pixels.Length;
        return new Color(Mathf.Max(.01f, sum.r), Mathf.Max(.01f, sum.g), Mathf.Max(.01f, sum.b));
    }

    static void Link(PassagemMina gate, Transform target)
    {
        Undo.RecordObject(gate, "Ligar passagem");
        gate.destino = target;
        PrefabUtility.RecordPrefabInstancePropertyModifications(gate);
        EditorUtility.SetDirty(gate);
    }

    static void NameLayer()
    {
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var slot = tags.FindProperty("layers").GetArrayElementAtIndex(MineLayer);
        if (slot.stringValue == "Mina") return;
        if (!string.IsNullOrEmpty(slot.stringValue)) throw new InvalidOperationException($"Camada {MineLayer} já é usada por {slot.stringValue}");
        slot.stringValue = "Mina";
        tags.ApplyModifiedPropertiesWithoutUndo();
    }

    static void CopySources()
    {
        string from = Path.Combine(Application.dataPath, "../../output/Dungeon235/Gruta/");
        foreach (string name in new[] { "montagem.json", "mapa_do_lago.png" }) File.Copy(from + name, Art + name, true);
        AssetDatabase.Refresh();
        var map = (TextureImporter)AssetImporter.GetAtPath(Art + "mapa_do_lago.png");
        if (map.sRGBTexture || map.npotScale != TextureImporterNPOTScale.None)
        {
            map.sRGBTexture = false; map.npotScale = TextureImporterNPOTScale.None; map.mipmapEnabled = false;
            map.filterMode = FilterMode.Bilinear; map.wrapMode = TextureWrapMode.Clamp; map.textureCompression = TextureImporterCompression.Uncompressed;
            map.SaveAndReimport();
        }
    }

    static void ImportSettings()
    {
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string path in Directory.GetFiles(Art, "*.fbx"))
            {
                var fbx = (ModelImporter)AssetImporter.GetAtPath(path);
                if (fbx.userData == "gruta235") continue;
                fbx.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                fbx.materialLocation = ModelImporterMaterialLocation.InPrefab;
                fbx.importAnimation = false; fbx.animationType = ModelImporterAnimationType.None;
                fbx.importCameras = false; fbx.importLights = false; fbx.importBlendShapes = false;
                fbx.importNormals = ModelImporterNormals.Import; fbx.importTangents = ModelImporterTangents.None;
                fbx.isReadable = false; fbx.generateSecondaryUV = false; fbx.preserveHierarchy = false;
                fbx.userData = "gruta235";
                fbx.SaveAndReimport();
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.Refresh();
    }

    static void MakeMaterials()
    {
        materials.Clear();
        var rock = AssetDatabase.LoadAssetAtPath<Texture2D>(Rustico + "Texturas/rocha_mina_64.png");
        var wood = AssetDatabase.LoadAssetAtPath<Texture2D>(Rustico + "Texturas/madeira_podre_32.png");
        for (int level = 0; level < 3; level++)
        {
            float wet = level == 2 ? .95f : level == 0 ? .35f : .12f;
            Solid($"Rocha_N{level}", rock, .5f, .60f, level, 0, wet);
            Solid($"Piso_N{level}", AssetDatabase.LoadAssetAtPath<Texture2D>(Rustico + "Texturas/terra_mina_32.png"), .8f, .50f, level, 0, wet * .8f);
            Solid($"Madeira_N{level}", wood, .9f, .45f, level, 0, wet * .3f);
            Solid($"Metal_N{level}", rock, 1.4f, .45f, level, 0, .9f);
            Solid($"Brilho_N{level}", rock, 1.1f, .16f, level, 3.8f, 1.6f);
        }
        Solid("Luz_Dia", rock, 1.1f, .10f, 1, 2.6f, 0);
        materials["Luz_Dia"].SetFloat("_SegueDia", 1);
        // Teto do lago (nível 3): luz própria, porque só aparece espelhado e nenhum lampião o alcança.
        Solid("Rocha_N3", rock, .5f, .60f, 2, 0, 0, .34f);
        Solid("Teto_N3", rock, .5f, .60f, 2, 0, 0, 1.5f);
        Solid("Brilho_N3", rock, 1.1f, .16f, 2, 3.0f, 0, .5f);
        var water = Plain("Agua_Lago", "Freyja/Lago da Gruta");
        water.SetFloat("_Onda", .0045f); water.SetFloat("_Reflexo", 1.35f);
        EditorUtility.SetDirty(water);
        foreach (var (name, kind) in new[] { ("queda", 0f), ("espuma", 1f), ("ondas", 2f) })
        {
            Plain("Agua_" + name, "Freyja/Cascata da Gruta").SetFloat("_Tipo", kind);
            EditorUtility.SetDirty(materials["Agua_" + name]);
        }
        AssetDatabase.SaveAssets();
    }

    static Material Plain(string name, string shader)
    {
        string path = Art + "Materiais/Gruta_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.shader = Shader.Find(shader);
        return materials[name] = m;
    }

    static void Solid(string name, Texture2D texture, float scale, float strength, int level, float glow, float wet, float own = 0)
    {
        var m = Plain(name, "Freyja/Gruta");
        m.SetTexture("_Tex", texture); m.SetFloat("_Escala", scale); m.SetFloat("_Forca", strength); m.SetFloat("_Media", Average(texture));
        m.SetFloat("_Nivel", level); m.SetFloat("_Brilho", glow); m.SetFloat("_Molhado", wet); m.SetFloat("_Proprio", own);
        EditorUtility.SetDirty(m);
    }

    // Média em espaço linear, para a textura só variar a cor do vértice sem escurecer.
    static float Average(Texture2D texture)
    {
        var copy = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        copy.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(texture)));
        float sum = copy.GetPixels().Average(c => { c = c.linear; return c.r * .3f + c.g * .59f + c.b * .11f; });
        UnityEngine.Object.DestroyImmediate(copy);
        return Mathf.Max(.005f, sum);
    }

    static GameObject Child(GameObject root, string name)
    {
        var g = new GameObject(name);
        g.transform.SetParent(root.transform, false);
        return g;
    }

    static GameObject Place(string model, Transform parent, Vector3 at, float turn, float scale, int level, string water)
    {
        string path = Art + model + ".fbx";
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!asset) throw new FileNotFoundException(path);
        var g = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = at;
        g.transform.localRotation = Quaternion.Euler(0, turn, 0) * asset.transform.localRotation;
        g.transform.localScale = asset.transform.localScale * scale;
        g.name = model;
        foreach (var r in g.GetComponentsInChildren<Renderer>())
        {
            r.gameObject.layer = MineLayer;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            r.sharedMaterials = r.sharedMaterials.Select(m =>
            {
                string kind = m ? m.name.Replace("Gruta_", "") : "Rocha";
                if (kind == "Agua") return materials[water == null ? "Agua_Lago" : "Agua_" + water];
                if (kind == "Brilho" && model.StartsWith("Saida_")) return materials["Luz_Dia"];
                return materials[$"{kind}_N{level}"];
            }).ToArray();
        }
        g.layer = MineLayer;
        if (water == null) GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic);
        return g;
    }

    static void Collider(Transform parent, string model, Vector3 at, float turn)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Art + model + ".fbx");
        var filter = asset.GetComponentInChildren<MeshFilter>();
        var g = new GameObject(model) { layer = SolidLayer };
        g.transform.SetParent(parent, false);
        g.transform.localPosition = at;
        g.transform.localRotation = Quaternion.Euler(0, turn, 0) * filter.transform.rotation;
        g.transform.localScale = filter.transform.lossyScale;
        g.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
    }

    static void Block(Transform parent, GameObject prop)
    {
        var rs = prop.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        var g = new GameObject("Bloqueio " + prop.name) { layer = SolidLayer };
        g.transform.SetParent(parent, false);
        g.transform.localPosition = b.center;
        var c = g.AddComponent<BoxCollider>();
        // Um pouco menor que a peça, para não estreitar a passagem ao redor.
        c.size = new Vector3(b.size.x * .78f, b.size.y, b.size.z * .78f);
    }

    static void Wall(Transform parent, string name, Vector3 at, Vector3 size)
    {
        var g = new GameObject(name) { layer = SolidLayer };
        g.transform.SetParent(parent, false);
        g.transform.localPosition = at;
        g.AddComponent<BoxCollider>().size = size;
    }

    static void Slope(Transform parent, string name, Vector3 foot, float width, float rise, float run)
    {
        var g = new GameObject(name) { layer = SolidLayer };
        g.transform.SetParent(parent, false);
        float length = Mathf.Sqrt(rise * rise + run * run);
        g.transform.localRotation = Quaternion.Euler(-Mathf.Atan2(rise, run) * Mathf.Rad2Deg, 0, 0);
        g.transform.localPosition = foot + new Vector3(0, rise / 2, run / 2) - g.transform.localRotation * Vector3.up * .1f;
        g.AddComponent<BoxCollider>().size = new Vector3(width, .2f, length);
    }

    static void Gate(Transform parent, string name, Vector3 at, Vector3 size)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = at;
        g.AddComponent<PassagemMina>().tamanho = size;
    }

    static void Arrival(Transform parent, string name, Vector3 at, float heading)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = at;
        g.transform.localRotation = Quaternion.Euler(0, heading, 0);
    }

    static GrutaDaMina.Zona[] Zones(string json)
    {
        var list = new List<GrutaDaMina.Zona>();
        int start = json.IndexOf("\"zones\"", StringComparison.Ordinal);
        string text = json.Substring(start, json.IndexOf("\"sectors\"", StringComparison.Ordinal) - start);
        foreach (string item in text.Split(new[] { "\"name\":" }, StringSplitOptions.None).Skip(1))
        {
            float Number(string key) => float.Parse(System.Text.RegularExpressions.Regex.Match(item, "\"" + key + "\":\\s*(-?[\\d.]+)").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            var pairs = System.Text.RegularExpressions.Regex.Matches(item, "\\[\\s*(-?[\\d.]+),\\s*(-?[\\d.]+)\\s*\\]");
            list.Add(new GrutaDaMina.Zona
            {
                nome = item.Split('"')[1], nivel = (int)Number("level"), enquadramento = Number("size"),
                contorno = pairs.Cast<System.Text.RegularExpressions.Match>().Select(m => new Vector2(
                    float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture),
                    float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture))).ToArray(),
            });
        }
        return list.ToArray();
    }
}
