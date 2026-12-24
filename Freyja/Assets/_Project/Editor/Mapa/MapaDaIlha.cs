using System.Collections.Generic;
using System.IO;
using System.Linq;
using Freyja.Prototype;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Exporta as camadas da ilha para Source/Mapa/tinta.py desenhar o mapa do caderno (spec 241).
/// Refazer quando casas, escadas ou relevo mudarem: este menu e depois o script.
/// </summary>
public static class MapaDaIlha
{
    private const int Width = 3072, Height = 2304;
    private const float Distance = 300f;
    private const string Island = "Ilha v3 — teste";
    public const string Folder = "Temp/MapaDaIlha";

    // O número vai para a camada e diz ao script como desenhar.
    private static readonly (string Group, int Kind)[] Groups =
    {
        ("Lotes", 2), ("Cais_Modular_171", 3), ("Bote dos visitantes", 4), ("Barco do pescador", 4), ("Escadarias", 5),
        ("Muros de arrimo", 6), ("Mirante", 6), ("Matas", 7), ("Coqueiros da praia", 7), ("Arbustos", 8)
    };

    [MenuItem("Freyja/Mapa/Exportar camadas do desenho")]
    public static void Export()
    {
        Transform island = SceneManager.GetActiveScene().GetRootGameObjects().First(root => root.name == Island).transform;
        var layers = new RenderTexture[2];
        for (int i = 0; i < 2; i++)
            layers[i] = new RenderTexture(Width, Height, i == 0 ? 24 : 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
        var shader = Shader.Find("Hidden/Freyja/MapaCamadas");
        var materials = new Dictionary<(Texture, float, Color), Material>();
        Mesh ground = null;
        var draw = new CommandBuffer { name = "Mapa da ilha" };
        try
        {
            Matrix4x4 view = Matrix4x4.TRS(IslandMapView.Middle - IslandMapView.Forward * Distance, IslandMapView.Rotation, new Vector3(1f, 1f, -1f)).inverse;
            Matrix4x4 lens = Matrix4x4.Ortho(-IslandMapView.Width / 2f, IslandMapView.Width / 2f, -IslandMapView.Height / 2f, IslandMapView.Height / 2f, 1f, Distance * 2f);
            draw.SetRenderTarget(new RenderTargetIdentifier[] { layers[0], layers[1] }, layers[0]);
            draw.ClearRenderTarget(true, true, Color.clear);
            draw.SetViewProjectionMatrices(view, lens);
            draw.SetGlobalVector("_MapForward", IslandMapView.Forward);

            Terrain terrain = island.GetComponentInChildren<Terrain>();
            ground = GroundMesh(terrain);
            draw.SetGlobalFloat("_MapKind", 1f);
            draw.SetGlobalFloat("_MapObject", 0f);
            draw.DrawMesh(ground, Matrix4x4.Translate(terrain.transform.position), Plain(shader, materials, null));

            int number = 0;
            foreach (Transform group in island)
            {
                int kind = Groups.FirstOrDefault(entry => group.name.StartsWith(entry.Group)).Kind;
                if (kind == 0) continue;
                var far = new HashSet<Renderer>(group.GetComponentsInChildren<LODGroup>().SelectMany(lod => lod.GetLODs().Skip(1)).SelectMany(lod => lod.renderers));
                draw.SetGlobalFloat("_MapKind", kind);
                foreach (Renderer renderer in group.GetComponentsInChildren<Renderer>())
                {
                    if (!renderer.enabled || far.Contains(renderer) || !(renderer is MeshRenderer or SkinnedMeshRenderer)) continue;
                    draw.SetGlobalFloat("_MapObject", ++number);
                    Material[] used = renderer.sharedMaterials;
                    for (int i = 0; i < used.Length; i++)
                        // Vidro e o feixe do farol não se desenham.
                        if (used[i] != null && used[i].renderQueue < (int)RenderQueue.Transparent) draw.DrawRenderer(renderer, Plain(shader, materials, used[i]), i, 0);
                }
            }
            Graphics.ExecuteCommandBuffer(draw);

            Directory.CreateDirectory(Folder);
            for (int i = 0; i < 2; i++) File.WriteAllBytes($"{Folder}/camada{i}.raw", Read(layers[i]));
            WriteGround(terrain);
            File.WriteAllText($"{Folder}/vista.txt", string.Join(" ", new[]
            {
                Width, Height, IslandMapView.Width, IslandMapView.Height,
                IslandMapView.Middle.x, IslandMapView.Middle.y, IslandMapView.Middle.z, IslandMapView.Pitch, IslandMapView.Yaw,
                terrain.transform.position.x, terrain.transform.position.z, terrain.terrainData.size.x, terrain.terrainData.size.z,
                terrain.terrainData.alphamapWidth, terrain.terrainData.alphamapHeight, terrain.terrainData.alphamapLayers,
                terrain.terrainData.heightmapResolution
            }.Select(value => value.ToString(System.Globalization.CultureInfo.InvariantCulture))));
            Debug.Log($"Mapa: {number} objetos em {Folder}. Agora rode python3 Source/Mapa/tinta.py");
        }
        finally
        {
            draw.Release();
            foreach (RenderTexture layer in layers) layer.Release();
            foreach (Material material in materials.Values) Object.DestroyImmediate(material);
            Object.DestroyImmediate(ground);
        }
    }

    // Cópia sem luz de cada material, só com a textura e o recorte das folhas.
    private static Material Plain(Shader shader, Dictionary<(Texture, float, Color), Material> made, Material source)
    {
        Texture texture = source != null && source.HasProperty("_MainTex") ? source.mainTexture : null;
        bool cut = source != null && source.HasProperty("_Cutoff") && source.renderQueue >= (int)RenderQueue.AlphaTest;
        float cutoff = cut ? Mathf.Max(.3f, source.GetFloat("_Cutoff")) : 0f;
        Color color = source != null && source.HasProperty("_Color") ? source.color : Color.white;
        if (made.TryGetValue((texture, cutoff, color), out Material plain)) return plain;
        plain = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, mainTexture = texture, color = color };
        plain.SetFloat("_Cutoff", cutoff);
        if (texture != null) { plain.mainTextureScale = source.mainTextureScale; plain.mainTextureOffset = source.mainTextureOffset; }
        return made[(texture, cutoff, color)] = plain;
    }

    private static Mesh GroundMesh(Terrain terrain)
    {
        TerrainData data = terrain.terrainData;
        int size = data.heightmapResolution;
        float[,] heights = data.GetHeights(0, 0, size, size);
        var points = new Vector3[size * size];
        var triangles = new int[(size - 1) * (size - 1) * 6];
        for (int z = 0, n = 0; z < size; z++)
        for (int x = 0; x < size; x++)
        {
            points[z * size + x] = new Vector3(x * data.size.x / (size - 1), heights[z, x] * data.size.y, z * data.size.z / (size - 1));
            if (x == size - 1 || z == size - 1) continue;
            int corner = z * size + x;
            triangles[n++] = corner; triangles[n++] = corner + size; triangles[n++] = corner + 1;
            triangles[n++] = corner + 1; triangles[n++] = corner + size; triangles[n++] = corner + size + 1;
        }
        var mesh = new Mesh { indexFormat = IndexFormat.UInt32, vertices = points, triangles = triangles, hideFlags = HideFlags.HideAndDontSave };
        mesh.RecalculateNormals();
        return mesh;
    }

    private static void WriteGround(Terrain terrain)
    {
        TerrainData data = terrain.terrainData;
        float[,,] paint = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
        var bytes = new byte[paint.Length];
        int n = 0;
        foreach (float weight in paint) bytes[n++] = (byte)Mathf.RoundToInt(weight * 255f);
        File.WriteAllBytes($"{Folder}/chao.raw", bytes);

        int size = data.heightmapResolution;
        float[,] heights = data.GetHeights(0, 0, size, size);
        var metres = new float[size * size];
        n = 0;
        foreach (float height in heights) metres[n++] = height * data.size.y + terrain.transform.position.y;
        bytes = new byte[metres.Length * 4];
        System.Buffer.BlockCopy(metres, 0, bytes, 0, bytes.Length);
        File.WriteAllBytes($"{Folder}/alturas.raw", bytes);
    }

    private static byte[] Read(RenderTexture layer)
    {
        RenderTexture previous = RenderTexture.active;
        var copy = new Texture2D(Width, Height, TextureFormat.RGBAFloat, false, true) { hideFlags = HideFlags.HideAndDontSave };
        RenderTexture.active = layer;
        copy.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        RenderTexture.active = previous;
        byte[] bytes = copy.GetRawTextureData();
        Object.DestroyImmediate(copy);
        return bytes;
    }
}
