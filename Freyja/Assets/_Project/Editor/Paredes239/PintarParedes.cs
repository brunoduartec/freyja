using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Leva ao jogo as pinturas de parede da spec 239. Origem: Tools/Paredes239/pintar.py, que gera a imagem e o contorno das falhas.
/// Em cada face e andar, um painel carrega o reboco inteiro daquele trecho e os outros deixam de desenhar a face de fora.
/// Renderers, colisores e a parte interna das paredes não mudam. Rodar de novo dá o mesmo resultado.
/// </summary>
public static class PintarParedes
{
    private const string Art = "Assets/_Project/Art/Environment/Paredes239/";
    private const string Palette = "Assets/_Project/Art/Environment/PaletaCasas195/";
    private const string Source = "../output/Paredes239/Piloto/";
    // O reboco fica à frente do plano da parede. Nas falhas aparece a pedra pintada, no plano original.
    private const float Relief = .01f;
    // O fundo passa um pouco da divisa dos andares: uma fresta de um pixel mostra a mesma pintura.
    private const float Overlap = .02f;
    private const float Storey = 2.6f;
    private const float Thickness = .2f;

    private static readonly (string house, string prefab)[] Houses =
    {
        ("Nogueira", "Casa_Nogueira_192"),
        ("Moura", "Casa_Moura_186"),
        ("Faria", "Casa_Faria_185"),
        ("Batista", "Casa_Batista_189"),
        ("Neves", "Casa_Neves_187"),
        ("Costa", "Casa_Costa_190"),
    };

    [MenuItem("Freyja/Paredes/Pintar casas")]
    public static void Pintar()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Saia do Play Mode.");
        foreach (var (house, prefab) in Houses)
        {
            string path = $"Assets/_Project/Prefabs/{prefab}.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Debug.Log($"Paredes de {house}: {Paint(root.transform, house)}");
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
    }

    private sealed class Face
    {
        internal string Name;
        internal Vector3 Origin, Along, Out;
        internal float X, Y, H;
        // Falhas, em pixels da face: linha e coluna.
        internal readonly HashSet<(int row, int column)> Holes = new HashSet<(int, int)>();
        internal readonly List<Panel> Panels = new List<Panel>();
    }

    private sealed class Panel
    {
        internal MeshRenderer Renderer;
        internal MeshFilter Filter;
        internal Mesh Split;
        internal bool Upper, Gable;
        // Face de fora, em metros: ao longo da parede e altura.
        internal Vector2[] Outside;
        internal float Middle => (Outside.Min(p => p.x) + Outside.Max(p => p.x)) * .5f;
    }

    private static string Paint(Transform root, string house)
    {
        JObject data = JObject.Parse(File.ReadAllText(Source + house + ".json"));
        float scale = (float)data["px_por_metro"];
        var size = new Vector2((float)data["tamanho"][0], (float)data["tamanho"][1]);
        Material paint = PaintMaterial(house);
        Face[] faces = Faces(data);
        CollectPanels(root, faces);

        int drawn = 0, triangles = 0;
        foreach (Face face in faces)
        {
            Grid grid = new Grid(face, scale);
            foreach (IGrouping<bool, Panel> storey in face.Panels.GroupBy(p => p.Upper))
            {
                Panel[] walls = storey.Where(p => !p.Gable).ToArray();
                float center = (walls.Min(p => p.Middle) + walls.Max(p => p.Middle)) * .5f;
                // Sem escala, para a normal do reboco sair certa.
                Panel host = walls.Where(p => (p.Filter.transform.lossyScale - Vector3.one).sqrMagnitude < 1e-6f)
                    .OrderBy(p => Mathf.Abs(p.Middle - center)).First();
                var plaster = new Plaster(face, scale, size);
                grid.Fill(plaster, storey.Key);
                foreach (Panel gable in storey.Where(p => p.Gable))
                    foreach (float depth in new[] { 0f, Relief }) plaster.Triangle(gable.Outside, depth);

                Mesh mesh = Save(plaster.Attach(host, root, $"{house}_{face.Name}_{(storey.Key ? "superior" : "terreo")}"));
                drawn++;
                triangles += plaster.Triangles;
                foreach (Panel panel in storey)
                {
                    // Com um material a menos, a última parte da malha, a face de fora, não é desenhada.
                    panel.Filter.sharedMesh = panel.Split;
                    panel.Renderer.sharedMaterials = Inner(panel);
                }
                host.Filter.sharedMesh = mesh;
                host.Renderer.sharedMaterials = Inner(host).Append(paint).ToArray();
            }
        }
        return $"{faces.Sum(f => f.Panels.Count)} painéis, {drawn} rebocos, {triangles} triângulos";
    }

    // De fora para a casa, da esquerda para a direita, como na imagem.
    private static Face[] Faces(JObject data)
    {
        float width = (float)data["faces"]["fachada"]["metros"], depth = (float)data["faces"]["direita"]["metros"];
        Face Make(string name, Vector3 origin, Vector3 along)
        {
            JToken place = data["faces"][name];
            var face = new Face
            {
                Name = name, Origin = origin, Along = along, Out = Vector3.Cross(Vector3.up, along),
                X = (float)place["x"], Y = (float)place["y"], H = (float)place["h"],
            };
            foreach (JToken run in data["relevo"][name].SelectMany(hole => hole))
                for (int column = (int)run[1]; column < (int)run[2]; column++) face.Holes.Add(((int)run[0], column));
            return face;
        }
        return new[]
        {
            Make("fachada", Vector3.zero, Vector3.right), Make("direita", new Vector3(width, 0f, 0f), Vector3.forward),
            Make("fundo", new Vector3(width, 0f, depth), Vector3.left), Make("esquerda", new Vector3(0f, 0f, depth), Vector3.back),
        };
    }

    // As paredes externas são as que a 195 separou em dentro e fora: a face de fora é a última parte da malha.
    private static void CollectPanels(Transform root, Face[] faces)
    {
        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh original = (PrefabUtility.GetCorrespondingObjectFromSource(filter) ?? filter).sharedMesh;
            if (original == null || filter.sharedMesh == original) continue;
            Mesh split = AssetDatabase.LoadAssetAtPath<Mesh>($"{Palette}Malhas/{original.name}_ext_pz.asset");
            if (split == null) continue;
            Vector3[] vertices = split.vertices;
            Vector3[] outside = split.GetTriangles(split.subMeshCount - 1)
                .Select(i => root.InverseTransformPoint(filter.transform.TransformPoint(vertices[i]))).ToArray();
            Vector3 normal = root.InverseTransformDirection(filter.transform.TransformDirection(Vector3.forward));
            Face face = faces.First(f => Vector3.Dot(f.Out, normal) > .9f);
            float distance = Vector3.Dot(outside[0] - face.Origin, face.Out);
            if (Mathf.Abs(distance) > .02f) throw new InvalidOperationException($"{filter.name} está a {distance:F3} m da face {face.Name}.");
            bool gable = original.name.Contains("empena");
            face.Panels.Add(new Panel
            {
                Renderer = filter.GetComponent<MeshRenderer>(), Filter = filter, Split = split, Gable = gable,
                Upper = gable || outside.Average(p => p.y) > Storey,
                Outside = outside.Select(p => new Vector2(Snap(Vector3.Dot(p - face.Origin, face.Along)), Snap(p.y))).ToArray(),
            });
        }
    }

    private static float Snap(float value) => Mathf.Round(value * 1000f) / 1000f;

    private static Material[] Inner(Panel panel)
    {
        MeshRenderer original = PrefabUtility.GetCorrespondingObjectFromSource(panel.Renderer) ?? panel.Renderer;
        return original.sharedMaterials.Take(panel.Split.subMeshCount - 1).ToArray();
    }

    /// <summary>A face dividida nos cortes dos painéis, das janelas, dos andares e das falhas.</summary>
    private sealed class Grid
    {
        private readonly float[] along, height;
        private readonly bool[,] wall, plaster;

        internal Grid(Face face, float scale)
        {
            Vector2[] corners = face.Panels.Where(p => !p.Gable).SelectMany(p => p.Outside).ToArray();
            var across = new HashSet<float>(corners.Select(p => p.x));
            var up = new HashSet<float>(corners.Select(p => p.y)) { Storey };
            foreach (var (row, column) in face.Holes)
            {
                // Só o contorno: os pixels do meio não cortam a parede.
                if (!face.Holes.Contains((row, column - 1))) across.Add(column / scale);
                if (!face.Holes.Contains((row, column + 1))) across.Add((column + 1) / scale);
                if (!face.Holes.Contains((row - 1, column))) up.Add((face.H - row) / scale);
                if (!face.Holes.Contains((row + 1, column))) up.Add((face.H - row - 1) / scale);
            }
            float length = corners.Max(p => p.x), top = corners.Max(p => p.y);
            along = across.Where(v => v <= length).OrderBy(v => v).ToArray();
            height = up.Where(v => v <= top).OrderBy(v => v).ToArray();
            wall = new bool[along.Length - 1, height.Length - 1];
            plaster = new bool[along.Length - 1, height.Length - 1];
            for (int i = 0; i < along.Length - 1; i++)
                for (int j = 0; j < height.Length - 1; j++)
                {
                    var middle = new Vector2(along[i] + along[i + 1], height[j] + height[j + 1]) * .5f;
                    wall[i, j] = face.Panels.Any(p => !p.Gable && Covers(p.Outside, middle));
                    var pixel = (Mathf.FloorToInt(face.H - middle.y * scale), Mathf.FloorToInt(middle.x * scale));
                    plaster[i, j] = wall[i, j] && !face.Holes.Contains(pixel);
                }
        }

        private static bool Covers(Vector2[] triangles, Vector2 point)
        {
            for (int i = 0; i < triangles.Length; i += 3)
            {
                float a = Side(triangles[i], triangles[i + 1], point), b = Side(triangles[i + 1], triangles[i + 2], point),
                    c = Side(triangles[i + 2], triangles[i], point);
                if (a >= 0f && b >= 0f && c >= 0f || a <= 0f && b <= 0f && c <= 0f) return true;
            }
            return false;
        }

        private static float Side(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);

        internal void Fill(Plaster target, bool upper)
        {
            int divide = Array.FindIndex(height, v => Mathf.Abs(v - Storey) < .0005f);
            int from = upper ? divide : 0, to = upper ? height.Length - 1 : divide;
            foreach (RectInt r in Rectangles(wall, from, to))
                target.Quad(along[r.xMin], along[r.xMax], height[r.yMin] - (upper && r.yMin == from ? Overlap : 0f),
                    height[r.yMax] + (!upper && r.yMax == to ? Overlap : 0f), 0f);
            foreach (RectInt r in Rectangles(plaster, from, to))
                target.Quad(along[r.xMin], along[r.xMax], height[r.yMin], height[r.yMax], Relief);

            // Espessura do reboco em volta das falhas e dos vãos. No resto do contorno, quinas, beiral e embasamento a cobrem.
            bool Solid(int i, int j) => i >= 0 && j >= 0 && i < along.Length - 1 && j < height.Length - 1 && plaster[i, j];
            bool Inside(int i, int j) => i >= 0 && j >= 0 && i < along.Length - 1 && j < height.Length - 1;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < along.Length - 1; i++)
                    for (int j = from; j < to; j++)
                    {
                        if (!Edge(i, j, side, 0)) continue;
                        int end = j;
                        while (end + 1 < to && Edge(i, end + 1, side, 0)) end++;
                        target.Lip(true, along[side > 0 ? i + 1 : i], height[j], height[end + 1], side);
                        j = end;
                    }
                for (int j = from; j < to; j++)
                    for (int i = 0; i < along.Length - 1; i++)
                    {
                        if (!Edge(i, j, 0, side)) continue;
                        int end = i;
                        while (end + 1 < along.Length - 1 && Edge(end + 1, j, 0, side)) end++;
                        target.Lip(false, height[side > 0 ? j + 1 : j], along[i], along[end + 1], side);
                        i = end;
                    }
            }
            bool Edge(int i, int j, int di, int dj) => Solid(i, j) && Inside(i + di, j + dj) && !Solid(i + di, j + dj);
        }

        // Junta as células vizinhas em retângulos, do canto de baixo para cima.
        private static IEnumerable<RectInt> Rectangles(bool[,] cells, int from, int to)
        {
            int width = cells.GetLength(0);
            var used = new bool[width, cells.GetLength(1)];
            for (int j = from; j < to; j++)
                for (int i = 0; i < width; i++)
                {
                    if (!cells[i, j] || used[i, j]) continue;
                    int right = i, top = j;
                    while (right + 1 < width && cells[right + 1, j] && !used[right + 1, j]) right++;
                    while (top + 1 < to && Enumerable.Range(i, right - i + 1).All(k => cells[k, top + 1] && !used[k, top + 1])) top++;
                    for (int x = i; x <= right; x++)
                        for (int y = j; y <= top; y++) used[x, y] = true;
                    yield return new RectInt(i, j, right - i + 1, top - j + 1);
                }
        }
    }

    /// <summary>Malha do reboco, nas medidas da casa, com a pintura presa à casa inteira e não ao painel.</summary>
    private sealed class Plaster
    {
        private readonly Face face;
        private readonly float scale;
        private readonly Vector2 size;
        private readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> indices = new List<int>();

        internal Plaster(Face face, float scale, Vector2 size)
        {
            this.face = face;
            this.scale = scale;
            this.size = size;
        }

        internal int Triangles => indices.Count / 3;

        internal void Quad(float left, float right, float bottom, float top, float depth) =>
            Polygon(face.Out, (left, bottom, depth), (left, top, depth), (right, top, depth), (right, bottom, depth));

        internal void Triangle(Vector2[] corners, float depth) =>
            Polygon(face.Out, corners.Select(p => (p.x, p.y, depth)).ToArray());

        /// <summary>Borda na espessura do reboco. Usa a cor do meio pixel de dentro.</summary>
        internal void Lip(bool upright, float at, float from, float to, int side)
        {
            float inside = at - side * .5f / scale;
            Vector3 normal = upright ? face.Along * side : Vector3.up * side;
            int first = points.Count;
            foreach (var (v, depth) in new[] { (from, 0f), (from, Relief), (to, Relief), (to, 0f) })
            {
                Add(upright ? at : v, upright ? v : at, depth, normal);
                uvs[uvs.Count - 1] = Uv(upright ? inside : v, upright ? v : inside);
            }
            Fan(first, 4, normal);
        }

        private void Polygon(Vector3 normal, params (float along, float height, float depth)[] corners)
        {
            int first = points.Count;
            foreach (var (along, height, depth) in corners) Add(along, height, depth, normal);
            Fan(first, corners.Length, normal);
        }

        private void Add(float along, float height, float depth, Vector3 normal)
        {
            points.Add(Place(along, height, depth));
            normals.Add(normal);
            uvs.Add(Uv(along, height));
        }

        private Vector3 Place(float along, float height, float depth) =>
            face.Origin + face.Along * along + Vector3.up * height + face.Out * depth;

        private Vector2 Uv(float along, float height) =>
            new Vector2((face.X + along * scale) / size.x, 1f - (face.Y + face.H - height * scale) / size.y);

        private void Fan(int first, int count, Vector3 normal)
        {
            bool front = Vector3.Dot(Vector3.Cross(points[first + 1] - points[first], points[first + 2] - points[first]), normal) > 0f;
            for (int i = 1; i < count - 1; i++)
            {
                indices.Add(first);
                indices.Add(first + (front ? i : i + 1));
                indices.Add(first + (front ? i + 1 : i));
            }
        }

        /// <summary>Junta o reboco à parte interna do painel, que não muda.</summary>
        internal Mesh Attach(Panel host, Transform root, string name)
        {
            Mesh inner = host.Split;
            int last = inner.subMeshCount - 1;
            var map = new Dictionary<int, int>();
            var vertices = new List<Vector3>();
            var directions = new List<Vector3>();
            var coordinates = new List<Vector2>();
            Vector3[] innerPoints = inner.vertices, innerNormals = inner.normals;
            Vector2[] innerUvs = inner.uv;
            var parts = new List<int[]>();
            for (int part = 0; part < last; part++)
                parts.Add(inner.GetTriangles(part).Select(index =>
                {
                    if (map.TryGetValue(index, out int known)) return known;
                    vertices.Add(innerPoints[index]);
                    directions.Add(innerNormals[index]);
                    coordinates.Add(innerUvs[index]);
                    return map[index] = vertices.Count - 1;
                }).ToArray());
            int first = vertices.Count;
            Transform body = host.Filter.transform;
            vertices.AddRange(points.Select(p => body.InverseTransformPoint(root.TransformPoint(p))));
            directions.AddRange(normals.Select(n => body.InverseTransformDirection(root.TransformDirection(n))));
            coordinates.AddRange(uvs);
            parts.Add(indices.Select(i => i + first).ToArray());

            var mesh = new Mesh { name = name, subMeshCount = parts.Count };
            mesh.SetVertices(vertices);
            mesh.SetNormals(directions);
            mesh.SetUVs(0, coordinates);
            for (int part = 0; part < parts.Count; part++) mesh.SetTriangles(parts[part], part);
            mesh.RecalculateTangents();
            // A Unity escolhe até quatro luzes por objeto pela caixa dele. Com a face inteira na caixa, os dois andares
            // recebem as mesmas luzes e a parede não muda de cor na divisa deles à noite.
            mesh.bounds = GeometryUtility.CalculateBounds(face.Panels.SelectMany(p => p.Outside)
                .SelectMany(p => new[] { Relief, -Thickness }.Select(depth => Place(p.x, p.y, depth))).ToArray(),
                body.worldToLocalMatrix * root.localToWorldMatrix);
            return mesh;
        }
    }

    // Atualiza a malha que já existe, para o prefab não perder a referência.
    private static Mesh Save(Mesh mesh)
    {
        Folder("Malhas");
        string path = $"{Art}Malhas/{mesh.name}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, existing);
        EditorUtility.SetDirty(existing);
        UnityEngine.Object.DestroyImmediate(mesh);
        return existing;
    }

    private static Material PaintMaterial(string house)
    {
        string picture = $"{Art}Texturas/{house}.png", path = $"{Art}Materiais/parede_{house.ToLowerInvariant()}.mat";
        Folder("Texturas");
        Folder("Materiais");
        byte[] source = File.ReadAllBytes(Source + house + ".png");
        if (!File.Exists(picture) || !File.ReadAllBytes(picture).SequenceEqual(source))
        {
            File.WriteAllBytes(picture, source);
            AssetDatabase.ImportAsset(picture, ImportAssetOptions.ForceSynchronousImport);
        }
        var importer = (TextureImporter)AssetImporter.GetAtPath(picture);
        if (importer.filterMode != FilterMode.Point || importer.textureCompression != TextureImporterCompression.Uncompressed ||
            importer.wrapMode != TextureWrapMode.Clamp || !importer.mipmapEnabled)
        {
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }
        // Mesmo acabamento do reboco da 195. Precisa ser Standard: a janela do Nilo só recorta esse shader.
        var model = AssetDatabase.LoadAssetAtPath<Material>(Palette + "Materiais/reboco_terracota_clara.mat");
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool fresh = material == null;
        if (fresh) material = new Material(model);
        else material.CopyPropertiesFromMaterial(model);
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(picture);
        if (fresh) AssetDatabase.CreateAsset(material, path);
        else EditorUtility.SetDirty(material);
        return material;
    }

    private static void Folder(string name)
    {
        if (!AssetDatabase.IsValidFolder(Art.TrimEnd('/'))) AssetDatabase.CreateFolder(Path.GetDirectoryName(Art.TrimEnd('/')).Replace('\\', '/'), "Paredes239");
        if (!AssetDatabase.IsValidFolder(Art + name)) AssetDatabase.CreateFolder(Art.TrimEnd('/'), name);
    }
}
