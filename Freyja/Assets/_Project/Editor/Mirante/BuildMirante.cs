using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Mirante modelado no Sculta. Fontes em Source/Blender/Mirante. Rodar os dois menus refaz tudo sem duplicar.
public static class BuildMirante
{
    const string Art = "Assets/_Project/Art/Environment/Mirante/";
    const string PrefabPath = Art + "Mirante.prefab";
    const string Island = "Ilha v3 — teste";
    const string PlantsName = "Mirante — rochas e plantas";
    static readonly Vector3 Center = new Vector3(410f, 25.90f, 50f);    // nível do piso, 0,40 m acima do patamar
    const float Yaw = -18.52f;                                          // eixo da escada que já subia do caminho dos fundos
    static readonly Vector3 SpyglassSpot = new Vector3(.35f, 0f, .75f);

    [MenuItem("Freyja/Mirante/1 · Montar o prefab")]
    public static void BuildPrefab()
    {
        ImportSettings();
        var root = new GameObject("Mirante");
        try
        {
            Model(root.transform, "Mirante_Plataforma", "Plataforma");
            Model(root.transform, "Mirante_Escada", "Escada");
            Model(root.transform, "Mirante_Guarda", "Guarda-corpo");

            // Base fixa, garfo gira no eixo Y e tubo inclina no eixo X. O descanso aponta para o mar aberto, a noroeste.
            var stand = Model(root.transform, "Luneta_Base", "Luneta");
            stand.localPosition = SpyglassSpot;
            var body = stand.gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, .65f, 0f); body.size = new Vector3(.62f, 1.3f, .62f);
            var fork = Model(stand, "Luneta_Garfo", "Giro");
            fork.localPosition = new Vector3(0f, 1.15f, 0f);
            fork.localRotation = Quaternion.Euler(0f, -45f - Yaw, 0f);
            var tube = Model(fork, "Luneta_Tubo", "Tubo");
            tube.localPosition = new Vector3(0f, .40f, 0f);
            tube.localRotation = Quaternion.Euler(-13f, 0f, 0f);

            foreach (string name in new[] { "Piso", "Rampa", "Guarda" })
            {
                var g = new GameObject("Colisão — " + name.ToLowerInvariant());
                g.transform.SetParent(root.transform, false);
                g.AddComponent<MeshCollider>().sharedMesh = MeshOf("COL_Mirante_" + name);
            }
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    // modelo, x, z, giro, escala, quanto enterra
    static readonly (string model, float x, float z, float yaw, float scale, float sink)[] Around =
    {
        // Encosta oeste, de frente para a câmera
        ("Rocha_Larga", 404.2f, 50.9f, 80f, .90f, .12f), ("Rocha_Costao", 402.0f, 53.0f, 20f, 1.0f, .35f),
        ("Rocha_Costao", 401.0f, 49.4f, 150f, .85f, .35f), ("Rocha_Costao", 404.1f, 55.6f, 250f, 1.05f, .35f),
        ("Rocha_Larga", 404.3f, 48.3f, 15f, .90f, .15f), ("Rocha_Media", 406.3f, 47.2f, 40f, .95f, .08f),
        ("Rocha_Pequena", 407.3f, 46.6f, 110f, 1.0f, .04f), ("Rocha_Media", 402.4f, 47.0f, 200f, 1.1f, .10f),
        ("Pedrinhas", 405.6f, 46.4f, 0f, 1.0f, .02f), ("Pedrinhas", 408.6f, 45.3f, 80f, .9f, .02f),
        // Beirada norte e leste, atrás do guarda-corpo
        ("Rocha_Larga", 408.1f, 54.7f, 200f, .80f, .25f), ("Rocha_Alta", 411.9f, 54.9f, 300f, .75f, .30f),
        ("Rocha_Alta", 414.7f, 51.4f, 80f, .80f, .45f), ("Rocha_Costao", 415.3f, 49.4f, 100f, 1.0f, 1.10f),
        ("Rocha_Larga", 414.9f, 47.7f, 120f, .75f, .15f), ("Pedrinhas", 412.7f, 46.5f, 30f, .9f, .02f),
        // Pé da escada
        ("Rocha_Media", 409.9f, 44.4f, 75f, .85f, .10f), ("Rocha_Pequena", 410.5f, 43.2f, 10f, 1.0f, .05f),
        // Arbustos e flores
        ("Arbusto_Largo", 406.2f, 53.2f, 30f, 1.0f, .04f), ("Arbusto_Largo", 402.9f, 48.0f, 100f, 1.1f, .05f),
        ("Arbusto_Largo", 407.9f, 46.0f, 200f, .95f, .05f), ("Arbusto_Baixo", 405.4f, 49.9f, 0f, 1.1f, .03f),
        ("Arbusto_Baixo", 413.3f, 47.0f, 60f, 1.1f, .03f), ("Arbusto_Baixo", 412.6f, 54.5f, 60f, 1.2f, .03f),
        ("Arbusto_Largo", 413.6f, 53.8f, 140f, .9f, .05f), ("Arbusto_Baixo", 415.4f, 46.3f, 20f, 1.0f, .03f),
        ("Flor_Amarela", 405.9f, 48.6f, 20f, 1.1f, .03f), ("Flor_Amarela", 403.2f, 46.7f, 140f, 1.1f, .03f),
        ("Flor_Amarela", 409.0f, 46.3f, 250f, .95f, .03f), ("Flor_Amarela", 410.6f, 54.6f, 10f, 1.0f, .03f),
        ("Flor_Lilas", 406.5f, 48.0f, 0f, 1.1f, .02f), ("Flor_Lilas", 408.5f, 45.9f, 70f, 1.1f, .02f),
        ("Flor_Lilas", 413.9f, 47.6f, 160f, 1.1f, .02f), ("Flor_Lilas", 404.6f, 46.8f, 210f, 1.0f, .02f),
        ("Flor_Branca", 407.0f, 46.0f, 0f, 1.1f, .01f), ("Flor_Branca", 409.4f, 45.0f, 90f, 1.1f, .01f), ("Flor_Branca", 405.1f, 47.3f, 45f, 1.1f, .01f),
    };

    [MenuItem("Freyja/Mirante/2 · Pôr na cena no lugar do provisório")]
    public static void PlaceInScene()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "Ilha_Principal") throw new InvalidOperationException("Abra Ilha_Principal em Edit Mode.");
        var island = GameObject.Find(Island).transform;
        var lots = island.Find("Lotes");
        var terrain = island.Find("Terreno v3 (heightmap)").GetComponent<Terrain>();

        foreach (string path in new[] { "Lotes/Mirante", "Lotes/Binóculo", "Escadarias/Escadaria rota_fundos 8" }) Off(island.Find(path));
        foreach (var old in new[] { island.Find("Mirante"), lots.Find(PlantsName) }) if (old) Undo.DestroyObjectImmediate(old.gameObject);

        // Fora de Lotes, para o piso e a rampa da escada entrarem na malha de navegação.
        var view = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), scene);
        Undo.RegisterCreatedObjectUndo(view, "Mirante");
        view.transform.SetParent(island, false);
        view.transform.SetPositionAndRotation(Center, Quaternion.Euler(0f, Yaw, 0f));

        // Dentro de Lotes, onde o bake marca tudo como não caminhável.
        var group = new GameObject(PlantsName);
        Undo.RegisterCreatedObjectUndo(group, "Rochas e plantas do mirante");
        group.transform.SetParent(lots, false);
        foreach (var (model, x, z, yaw, scale, sink) in Around)
        {
            var g = Model(group.transform, model, model.Replace('_', ' '));
            float y = terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
            g.SetPositionAndRotation(new Vector3(x, y - sink, z), Quaternion.Euler(0f, yaw, 0f));
            g.localScale = Vector3.one * scale;
            if (!model.StartsWith("Rocha", StringComparison.Ordinal)) continue;
            g.gameObject.AddComponent<MeshCollider>().sharedMesh = MeshOf(model);
            if (g.GetComponent<Renderer>().bounds.size.y > 1.4f) g.gameObject.layer = 8;    // CaisSolid: a câmera trata como obstáculo
        }

        Move(island.Find("Waypoints da ilha/Destinos principais/Mirante"), new Vector3(Center.x, Center.y + .06f, Center.z));
        Move(island.Find("Marcadores/Binóculo do mirante"), view.transform.TransformPoint(SpyglassSpot + Vector3.up * 2.2f));
        BuildEscadas.RegisterRamps(island);
        GrassAround(terrain);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    // O calçamento que levava ao piso antigo morreria na parede: vira grama em volta da plataforma e a oeste da escada.
    // O trecho a leste continua, porque liga a trilha leste ao pé da escada.
    static void GrassAround(Terrain terrain)
    {
        var data = terrain.terrainData;
        int size = data.alphamapResolution;
        Vector3 origin = terrain.transform.position;
        int x0 = (int)((404f - origin.x) / data.size.x * size), z0 = (int)((42f - origin.z) / data.size.z * size);
        int w = (int)(12f / data.size.x * size), h = (int)(13f / data.size.z * size);
        var map = data.GetAlphamaps(x0, z0, w, h);
        var toLocal = Quaternion.Inverse(Quaternion.Euler(0f, Yaw, 0f));
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                var world = new Vector3(origin.x + (x0 + i + .5f) / size * data.size.x, Center.y, origin.z + (z0 + j + .5f) / size * data.size.z);
                Vector3 p = toLocal * (world - Center);
                float ring = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.0f, 4.9f, new Vector2(p.x, p.z).magnitude));
                float west = p.z < 0f ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.6f, -1.2f, p.x)) : 0f;
                float grass = Mathf.Max(ring, west);
                float moved = map[j, i, 2] * grass;     // só a camada Paving
                map[j, i, 2] -= moved;
                map[j, i, 0] += moved;
            }
        Undo.RegisterCompleteObjectUndo(data.alphamapTextures, "Grama em volta do mirante");
        data.SetAlphamaps(x0, z0, map);
        EditorUtility.SetDirty(data);
    }

    static void Off(Transform t)
    {
        if (!t || !t.gameObject.activeSelf) return;
        Undo.RecordObject(t.gameObject, "Desligar provisório");
        t.gameObject.SetActive(false);
    }

    static void Move(Transform t, Vector3 at)
    {
        if (!t) return;
        Undo.RecordObject(t, "Ajustar ponto do mirante");
        t.position = at;
    }

    static Transform Model(Transform parent, string model, string name)
    {
        var mesh = MeshOf(model);
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Art + model + ".fbx").GetComponentInChildren<Renderer>();
        g.AddComponent<MeshRenderer>().sharedMaterials = source.sharedMaterials.Select(m => Surface(m.name)).ToArray();
        return g.transform;
    }

    static Mesh MeshOf(string model) =>
        AssetDatabase.LoadAllAssetsAtPath(Art + model + ".fbx").OfType<Mesh>().FirstOrDefault()
        ?? throw new InvalidOperationException($"Malha {model} ausente em {Art}.");

    static Material Surface(string name)
    {
        string path = Art + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Freyja/Mirante")), path);
        var (texture, scale, metal, gloss) = name switch
        {
            "Mirante_Madeira" => ("Mirante_Madeira", new Vector2(.25f, .5f), 0f, 0f),
            "Mirante_Metal" => ("Mirante_Metal", new Vector2(.5f, .5f), .25f, .42f),
            "Mirante_Lente" => ("Mirante_Metal", new Vector2(.5f, .5f), 0f, .80f),
            "Mirante_Folha" => ("Mirante_Folha", Vector2.one, 0f, 0f),
            _ => ("Mirante_Pedra", new Vector2(.25f, .25f), 0f, 0f),
        };
        m.shader = Shader.Find("Freyja/Mirante");
        m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Texturas/" + texture + ".png"));
        m.SetVector("_Escala", scale);
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Glossiness", gloss);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void ImportSettings()
    {
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string guid in AssetDatabase.FindAssets("", new[] { Art.TrimEnd('/') }))
            {
                var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (importer is ModelImporter model)
                {
                    model.importAnimation = false; model.importCameras = false; model.importLights = false;
                    model.animationType = ModelImporterAnimationType.None;
                    model.importNormals = ModelImporterNormals.Import; model.importTangents = ModelImporterTangents.None;
                    model.isReadable = model.assetPath.Contains("/COL_") || model.assetPath.Contains("/Rocha");
                    model.SaveAndReimport();
                }
                else if (importer is TextureImporter texture)
                {
                    texture.sRGBTexture = false; texture.filterMode = FilterMode.Point; texture.wrapMode = TextureWrapMode.Repeat;
                    texture.textureCompression = TextureImporterCompression.Uncompressed; texture.mipmapEnabled = true;
                    texture.SaveAndReimport();
                }
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.Refresh();
    }
}
