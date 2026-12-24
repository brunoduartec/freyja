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
/// Nos prédios públicos esse painel leva também a parte interna das paredes da face, porque elas somem todas juntas.
/// Renderers e colisores não mudam. Rodar de novo dá o mesmo resultado.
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
        ("Gomes", "Casa_Gomes_176"),
        ("Marcal_Artur", "Casa_Marcal_173"),
        ("Marcal_Raul", "Casa_Marcal_Raul_194"),
        ("Pires", "B2_Modular_158"),
        ("Seixas", "Casa_Seixas_193"),
        ("Igreja", "Igreja_180"),
        ("Salao", "Salao_178"),
        ("Venda", "Venda_177"),
        ("Padaria", "Padaria_181"),
        ("Armazem", "Armazem_Modular_172"),
    };
    // Na cena, só a empena da sacristia some com o telhado da Igreja. As paredes dela ficam, então os rebocos são dois.
    private const string GableApart = "sacristia_direita";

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
        // Prédio público: cada volume tem a própria altura e as paredes de uma face somem juntas, sem divisão por andar.
        internal string Volume;
        internal float Length, Base, Top;
        // Falhas, em pixels da face: linha e coluna.
        internal readonly HashSet<(int row, int column)> Holes = new HashSet<(int, int)>();
        internal readonly List<Panel> Panels = new List<Panel>();
    }

    private sealed class Panel
    {
        internal MeshRenderer Renderer;
        internal MeshFilter Filter;
        internal Mesh Original, Split;
        internal bool Upper, Gable, Apart;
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
            foreach (IGrouping<(bool upper, bool apart), Panel> storey in face.Panels.GroupBy(p => (p.Upper, p.Apart)))
            {
                bool upper = storey.Key.upper, apart = storey.Key.apart;
                Panel[] walls = storey.Where(p => !p.Gable || apart).ToArray();
                float center = (walls.Min(p => p.Middle) + walls.Max(p => p.Middle)) * .5f;
                // Sem escala, para a normal do reboco sair certa.
                Panel host = walls.Where(p => apart || (p.Filter.transform.lossyScale - Vector3.one).sqrMagnitude < 1e-6f)
                    .OrderBy(p => Mathf.Abs(p.Middle - center)).First();
                var plaster = new Plaster(face, scale, size);
                if (!apart) grid.Fill(plaster, upper);
                foreach (Panel gable in storey.Where(p => p.Gable && !grid.Gabled))
                    foreach (float depth in new[] { 0f, Relief })
                        for (int i = 0; i < gable.Outside.Length; i += 3) plaster.Flat(gable.Outside.Skip(i).Take(3), depth);

                string part = apart ? "_empena" : face.Volume != null ? "" : upper ? "_superior" : "_terreo";
                bool whole = face.Volume != null;
                Material[] inner = whole ? storey.SelectMany(Inner).Distinct().ToArray() : Inner(host);
                Mesh mesh = Save(plaster.Attach(host, whole ? storey.ToArray() : new[] { host }, inner, root, $"{house}_{face.Name}{part}"));
                drawn++;
                triangles += plaster.Triangles;
                foreach (Panel panel in storey)
                {
                    // Com um material a menos, a última parte da malha, a face de fora, não é desenhada. Sem nenhum, nada é.
                    panel.Filter.sharedMesh = whole ? panel.Original : panel.Split;
                    panel.Renderer.sharedMaterials = whole ? new Material[0] : Inner(panel);
                }
                host.Filter.sharedMesh = mesh;
                host.Renderer.sharedMaterials = inner.Append(paint).ToArray();
            }
        }
        return $"{faces.Sum(f => f.Panels.Count)} painéis, {drawn} rebocos, {triangles} triângulos";
    }

    // De fora para a casa, da esquerda para a direita, como na imagem.
    private static Face[] Faces(JObject data)
    {
        Face Make(string name, Vector3 origin, Vector3 along)
        {
            JToken place = data["faces"][name];
            var face = new Face
            {
                Name = name, Origin = origin, Along = along, Out = Vector3.Cross(Vector3.up, along),
                X = (float)place["x"], Y = (float)place["y"], H = (float)place["h"], Length = (float)place["metros"],
            };
            if (place["origem"] != null)
            {
                face.Volume = name.Substring(0, name.LastIndexOf('_') + 1);
                face.Base = (float)place["base"];
                face.Top = (float)place["alto"];
            }
            foreach (JToken run in data["relevo"][name].SelectMany(hole => hole))
                for (int column = (int)run[1]; column < (int)run[2]; column++) face.Holes.Add(((int)run[0], column));
            return face;
        }
        Vector3 Ground(JToken pair) => new Vector3((float)pair[0], 0f, (float)pair[1]);
        if (data["faces"]["fachada"]?["origem"] != null || data["faces"]["fachada"] == null)
            return ((JObject)data["faces"]).Properties()
                .Select(f => Make(f.Name, Ground(f.Value["origem"]), Ground(f.Value["eixo"]))).ToArray();
        float width = (float)data["faces"]["fachada"]["metros"], depth = (float)data["faces"]["direita"]["metros"];
        return new[]
        {
            Make("fachada", Vector3.zero, Vector3.right), Make("direita", new Vector3(width, 0f, 0f), Vector3.forward),
            Make("fundo", new Vector3(width, 0f, depth), Vector3.left), Make("esquerda", new Vector3(0f, 0f, depth), Vector3.back),
        };
    }

    // Quase todas as paredes de fora já vêm da 195 com a face externa separada, na última parte da malha.
    // Onde ela não passou, entram as paredes e empenas que estão no plano de fora.
    private static void CollectPanels(Transform root, Face[] faces)
    {
        bool volumes = faces[0].Volume != null;
        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh original = (PrefabUtility.GetCorrespondingObjectFromSource(filter) ?? filter).sharedMesh;
            if (original == null) continue;
            bool gable = original.name.Contains("empena");
            bool parted = filter.sharedMesh != original;
            bool panel = volumes ? original.name.Contains("parede") || original.name.Contains("painel_vao") : original.name.StartsWith("parede");
            if (!parted && !gable && !panel) continue;
            bool found = false;
            // Nos prédios, toda parede de fora olha para +z. Do outro lado só há pontas de paredes vizinhas.
            foreach (var (axis, suffix, face) in Sides.Take(volumes ? 1 : Sides.Length).SelectMany(s => faces, (s, f) => (s.axis, s.suffix, f)))
            {
                Vector3 normal = root.InverseTransformDirection(filter.transform.TransformDirection(axis));
                Mesh split = Vector3.Dot(face.Out, normal) < .9f ? null : Split(original, axis, suffix, p => OnFace(face, root, filter.transform, p), !volumes);
                if (split == null) continue;
                Vector3[] vertices = split.vertices;
                Vector3[] outside = split.GetTriangles(split.subMeshCount - 1)
                    .Select(i => root.InverseTransformPoint(filter.transform.TransformPoint(vertices[i]))).ToArray();
                if (!outside.All(p => Mathf.Abs(Vector3.Dot(p - face.Origin, face.Out)) < .02f)) continue;
                if (volumes && (!outside.All(p => Within(Vector3.Dot(p - face.Origin, face.Along), 0f, face.Length)) || Buried(face, faces, outside))) continue;
                face.Panels.Add(new Panel
                {
                    Renderer = filter.GetComponent<MeshRenderer>(), Filter = filter, Original = original, Split = split, Gable = gable,
                    Upper = !volumes && outside.Average(p => p.y) > Storey, Apart = gable && face.Name == GableApart,
                    Outside = outside.Select(p => new Vector2(Snap(Vector3.Dot(p - face.Origin, face.Along)), Snap(p.y))).ToArray(),
                });
                found = true;
                break;
            }
            if (parted && !found && filter.sharedMesh.name.Contains("_ext_"))
                throw new InvalidOperationException($"{filter.name} tem face de fora separada, mas não está em nenhuma face da casa.");
        }
        // Casa de um andar: a empena fica com a parede de baixo.
        Panel[] panels = faces.SelectMany(f => f.Panels).ToArray();
        if (!panels.Any(p => p.Upper && !p.Gable)) foreach (Panel panel in panels) panel.Upper = false;
    }

    private static bool Within(float value, float from, float to) => value > from - .01f && value < to + .01f;

    /// <summary>Parede de um volume que dá para dentro de outro, como a frente da nave atrás da torre. Continua com o creme de dentro.</summary>
    private static bool Buried(Face face, Face[] faces, Vector3[] outside)
    {
        foreach (IGrouping<string, Face> volume in faces.Where(f => f.Volume != face.Volume).GroupBy(f => f.Volume))
        {
            Vector3[] corners = volume.SelectMany(f => new[] { f.Origin, f.Origin + f.Along * f.Length }).ToArray();
            float top = volume.Max(f => f.Top);
            if (outside.Select(p => p + face.Out * .05f).All(p => p.y < top + .01f &&
                Within(p.x, corners.Min(c => c.x), corners.Max(c => c.x)) && Within(p.z, corners.Min(c => c.z), corners.Max(c => c.z)))) return true;
        }
        return false;
    }

    private static readonly (Vector3 axis, string suffix)[] Sides = { (Vector3.forward, "pz"), (Vector3.left, "nx") };

    private static bool OnFace(Face face, Transform root, Transform body, Vector3 point) =>
        Mathf.Abs(Vector3.Dot(root.InverseTransformPoint(body.TransformPoint(point)) - face.Origin, face.Out)) < .02f;

    /// <summary>A malha com a face de fora numa parte própria, a última. Usa a da 195 quando existe.</summary>
    private static Mesh Split(Mesh original, Vector3 axis, string suffix, Func<Vector3, bool> outer, bool keep)
    {
        string name = $"{original.name}_ext_{suffix}";
        Mesh known = AssetDatabase.LoadAssetAtPath<Mesh>($"{Palette}Malhas/{name}.asset");
        if (known != null) return known;
        Vector3[] points = original.vertices, normals = original.normals;
        List<int> outside = new List<int>(), rest = new List<int>();
        int plaster = 0;
        float largest = 0f;
        // O reboco é a parte com mais área no plano de fora. Na empena do Armazém, a pedra e a grade vêm antes dele.
        for (int part = 0; part < original.subMeshCount; part++)
        {
            int[] all = original.GetTriangles(part);
            List<int> on = new List<int>(), off = new List<int>();
            float area = 0f;
            for (int i = 0; i < all.Length; i += 3)
            {
                int[] triangle = { all[i], all[i + 1], all[i + 2] };
                bool front = triangle.All(v => Vector3.Dot(normals[v], axis) > .9f && outer(points[v]));
                (front ? on : off).AddRange(triangle);
                if (front) area += Vector3.Cross(points[all[i + 1]] - points[all[i]], points[all[i + 2]] - points[all[i]]).magnitude;
            }
            if (area <= largest) continue;
            (outside, rest, plaster, largest) = (on, off, part, area);
        }
        if (outside.Count == 0) return null;
        Mesh mesh = UnityEngine.Object.Instantiate(original);
        mesh.name = name;
        mesh.subMeshCount = original.subMeshCount + 1;
        mesh.SetTriangles(rest, plaster);
        mesh.SetTriangles(outside, original.subMeshCount);
        return keep ? Save(mesh) : mesh;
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
        private readonly bool volume;
        // Onde a parede acaba e a empena começa, e a cumeeira.
        private readonly float eave;
        private readonly Vector2 ridge;

        /// <summary>Há falhas que sobem da parede para a empena: as duas entram na mesma grade, cortada na linha do telhado.</summary>
        internal readonly bool Gabled;

        internal Grid(Face face, float scale)
        {
            Vector2[] corners = face.Panels.Where(p => !p.Gable).SelectMany(p => p.Outside).ToArray();
            Vector2[] gable = face.Panels.Where(p => p.Gable && !p.Apart).SelectMany(p => p.Outside).ToArray();
            volume = face.Volume != null;
            eave = corners.Max(p => p.y);
            Gabled = volume && gable.Length > 0 && face.Holes.Any(h => (face.H - h.row) / scale + face.Base > eave + .001f);
            if (Gabled)
            {
                ridge = gable.OrderByDescending(p => p.y).First();
                corners = corners.Concat(gable).ToArray();
            }
            var across = new HashSet<float>(corners.Select(p => p.x));
            var up = new HashSet<float>(corners.Select(p => p.y));
            if (!volume) up.Add(Storey);
            foreach (var (row, column) in face.Holes)
            {
                // Só o contorno: os pixels do meio não cortam a parede.
                if (!face.Holes.Contains((row, column - 1))) across.Add(column / scale);
                if (!face.Holes.Contains((row, column + 1))) across.Add((column + 1) / scale);
                if (!face.Holes.Contains((row - 1, column))) up.Add((face.H - row) / scale + face.Base);
                if (!face.Holes.Contains((row + 1, column))) up.Add((face.H - row - 1) / scale + face.Base);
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
                    if (Gabled && middle.y > eave)
                    {
                        List<Vector2> visible = Clip(along[i], along[i + 1], height[j], height[j + 1]);
                        wall[i, j] = visible.Count > 2 && Covers(gable, visible.Aggregate((a, b) => a + b) / visible.Count);
                    }
                    else wall[i, j] = face.Panels.Any(p => !p.Gable && Covers(p.Outside, middle));
                    var pixel = (Mathf.FloorToInt(face.H - (middle.y - face.Base) * scale), Mathf.FloorToInt(middle.x * scale));
                    plaster[i, j] = wall[i, j] && !face.Holes.Contains(pixel);
                }
        }

        // Altura do telhado sobre um ponto da parede.
        private float Roof(float x) => eave + (ridge.y - eave) * Mathf.Min(x / ridge.x, (along[along.Length - 1] - x) / (along[along.Length - 1] - ridge.x));

        /// <summary>O retângulo sem o que passa das duas águas do telhado.</summary>
        private List<Vector2> Clip(float left, float right, float bottom, float top)
        {
            var shape = new List<Vector2> { new Vector2(left, bottom), new Vector2(left, top), new Vector2(right, top), new Vector2(right, bottom) };
            float length = along[along.Length - 1];
            foreach (var (from, to) in new[] { (new Vector2(0f, eave), ridge), (ridge, new Vector2(length, eave)) })
            {
                var kept = new List<Vector2>();
                for (int i = 0; i < shape.Count; i++)
                {
                    Vector2 a = shape[i], b = shape[(i + 1) % shape.Count];
                    float under = Side(to, from, a), next = Side(to, from, b);
                    if (under >= 0f) kept.Add(a);
                    if (under > 0f != next > 0f && under != 0f && next != 0f) kept.Add(Vector2.Lerp(a, b, under / (under - next)));
                }
                shape = kept;
            }
            for (int i = shape.Count - 1; i >= 0 && shape.Count > 0; i--)
                if ((shape[i] - shape[(i + 1) % shape.Count]).sqrMagnitude < 1e-8f) shape.RemoveAt(i);
            return shape;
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
            int divide = volume ? height.Length - 1 : Array.FindIndex(height, v => Mathf.Abs(v - Storey) < .0005f);
            int from = upper ? divide : 0, to = upper ? height.Length - 1 : divide;
            bool above = divide < height.Length - 1;
            foreach (RectInt r in Rectangles(wall, from, to))
                if (Gabled && height[r.yMax] > eave) target.Flat(Clip(along[r.xMin], along[r.xMax], height[r.yMin], height[r.yMax]), 0f);
                else target.Quad(along[r.xMin], along[r.xMax], height[r.yMin] - (upper && r.yMin == from ? Overlap : 0f),
                    height[r.yMax] + (!upper && above && r.yMax == to ? Overlap : 0f), 0f);
            // Nos prédios, o reboco avança a própria espessura nas pontas: na nave há uma quina sem pedra.
            float corner = volume ? Relief : 0f;
            foreach (RectInt r in Rectangles(plaster, from, to))
                if (Gabled && height[r.yMax] > eave) target.Flat(Clip(along[r.xMin], along[r.xMax], height[r.yMin], height[r.yMax]), Relief);
                else target.Quad(along[r.xMin] - (r.xMin == 0 ? corner : 0f), along[r.xMax] + (r.xMax == along.Length - 1 ? corner : 0f),
                    height[r.yMin], height[r.yMax], Relief);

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
                        float x = along[side > 0 ? i + 1 : i], top = Gabled ? Mathf.Min(height[end + 1], Roof(x)) : height[end + 1];
                        if (top - height[j] > .0005f) target.Lip(true, x, height[j], top, side);
                        j = end;
                    }
                for (int j = from; j < to; j++)
                    for (int i = 0; i < along.Length - 1; i++)
                    {
                        if (!Edge(i, j, 0, side)) continue;
                        int end = i;
                        while (end + 1 < along.Length - 1 && Edge(end + 1, j, 0, side)) end++;
                        float y = height[side > 0 ? j + 1 : j], first = along[i], last = along[end + 1];
                        if (Gabled && y > eave)
                        {
                            float rise = (y - eave) / (ridge.y - eave), length = along[along.Length - 1];
                            first = Mathf.Max(first, ridge.x * rise);
                            last = Mathf.Min(last, length - (length - ridge.x) * rise);
                        }
                        if (last - first > .0005f) target.Lip(false, y, first, last, side);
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

        internal void Flat(IEnumerable<Vector2> corners, float depth) =>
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
            new Vector2((face.X + along * scale) / size.x, 1f - (face.Y + face.H - (height - face.Base) * scale) / size.y);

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

        /// <summary>Junta o reboco à parte interna dos painéis, que não muda: uma parte da malha por material.</summary>
        internal Mesh Attach(Panel host, Panel[] panels, Material[] materials, Transform root, string name)
        {
            var vertices = new List<Vector3>();
            var directions = new List<Vector3>();
            var coordinates = new List<Vector2>();
            var parts = materials.Select(_ => new List<int>()).ToList();
            Transform body = host.Filter.transform;
            foreach (Panel panel in panels)
            {
                Mesh inner = panel.Split;
                Transform from = panel.Filter.transform;
                Material[] own = Inner(panel);
                var map = new Dictionary<int, int>();
                Vector3[] innerPoints = inner.vertices, innerNormals = inner.normals;
                Vector2[] innerUvs = inner.uv;
                for (int part = 0; part < inner.subMeshCount - 1; part++)
                    parts[Array.IndexOf(materials, own[part])].AddRange(inner.GetTriangles(part).Select(index =>
                    {
                        if (map.TryGetValue(index, out int known)) return known;
                        vertices.Add(panel == host ? innerPoints[index] : body.InverseTransformPoint(from.TransformPoint(innerPoints[index])));
                        directions.Add(panel == host ? innerNormals[index] : body.InverseTransformDirection(from.TransformDirection(innerNormals[index])));
                        coordinates.Add(innerUvs[index]);
                        return map[index] = vertices.Count - 1;
                    }));
            }
            int first = vertices.Count;
            vertices.AddRange(points.Select(p => body.InverseTransformPoint(root.TransformPoint(p))));
            directions.AddRange(normals.Select(n => body.InverseTransformDirection(root.TransformDirection(n))));
            coordinates.AddRange(uvs);
            parts.Add(indices.Select(i => i + first).ToList());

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
            if (panels.Length < 2) return mesh;
            // A madeira da empena passa um pouco da parede.
            Bounds bounds = mesh.bounds;
            foreach (Vector3 point in vertices) bounds.Encapsulate(point);
            mesh.bounds = bounds;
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
        // Sem isto a placa de vídeo continua com os vértices antigos até o Editor reabrir.
        existing.vertices = mesh.vertices;
        existing.UploadMeshData(false);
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
