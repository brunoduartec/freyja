using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    // Quanto uma árvore tapa a visão ao longo de um raio. A folhagem não tem colisor e tem vãos,
    // por isso vale a área de folhas e galhos em cada célula da copa.
    internal sealed class TreeCover
    {
        private const int Cells = 16;
        private static readonly Dictionary<Mesh, float[]> Grids = new Dictionary<Mesh, float[]>();

        private readonly Matrix4x4 toLocal;
        private readonly Bounds local;
        private readonly Bounds world;
        private readonly float[] grid;

        internal static TreeCover Create(Transform root)
        {
            MeshFilter largest = null;
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
                if (filter.sharedMesh != null && filter.sharedMesh.isReadable &&
                    (largest == null || filter.sharedMesh.vertexCount > largest.sharedMesh.vertexCount)) largest = filter;
            return largest == null ? null : new TreeCover(largest);
        }

        private TreeCover(MeshFilter filter)
        {
            toLocal = filter.transform.worldToLocalMatrix;
            local = filter.sharedMesh.bounds;
            world = filter.GetComponent<Renderer>().bounds;
            if (Grids.TryGetValue(filter.sharedMesh, out grid)) return;
            grid = Build(filter.sharedMesh);
            Grids.Add(filter.sharedMesh, grid);
        }

        // Área de superfície por volume, em unidades da malha.
        private static float[] Build(Mesh mesh)
        {
            var cells = new float[Cells * Cells * Cells];
            Bounds bounds = mesh.bounds;
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            float step = Mathf.Min(bounds.size.x, Mathf.Min(bounds.size.y, bounds.size.z)) / Cells * 0.5f;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]];
                Vector3 ab = vertices[triangles[i + 1]] - a;
                Vector3 ac = vertices[triangles[i + 2]] - a;
                float area = Vector3.Cross(ab, ac).magnitude * 0.5f;
                int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(ab.magnitude, ac.magnitude) / step), 1, 32);
                float share = area / (n * n);
                // Centro de cada um dos n² triângulos menores.
                for (int u = 0; u < n; u++)
                    for (int v = 0; v < n - u; v++)
                    {
                        Add(cells, bounds, a + ab * ((u + 1f / 3f) / n) + ac * ((v + 1f / 3f) / n), share);
                        if (v < n - u - 1) Add(cells, bounds, a + ab * ((u + 2f / 3f) / n) + ac * ((v + 2f / 3f) / n), share);
                    }
            }
            float volume = bounds.size.x * bounds.size.y * bounds.size.z / cells.Length;
            for (int i = 0; i < cells.Length; i++) cells[i] /= volume;
            return cells;
        }

        private static void Add(float[] cells, Bounds bounds, Vector3 point, float area)
        {
            int index = Index(bounds, point);
            if (index >= 0) cells[index] += area;
        }

        private static int Index(Bounds bounds, Vector3 point)
        {
            Vector3 p = point - bounds.min;
            int x = Mathf.Min(Cells - 1, (int)(p.x / bounds.size.x * Cells));
            int y = Mathf.Min(Cells - 1, (int)(p.y / bounds.size.y * Cells));
            int z = Mathf.Min(Cells - 1, (int)(p.z / bounds.size.z * Cells));
            return x < 0 || y < 0 || z < 0 ? -1 : x + Cells * (y + Cells * z);
        }

        // Área de folhas atravessada por unidade de área do raio. Zero quando a árvore está fora dele.
        internal float Along(Ray ray, float distance)
        {
            if (!world.Contains(ray.origin) && (!world.IntersectRay(ray, out float near) || near > distance)) return 0f;
            Vector3 origin = toLocal.MultiplyPoint3x4(ray.origin);
            Vector3 direction = toLocal.MultiplyVector(ray.direction);
            float scale = direction.magnitude;
            direction /= scale;
            float from = 0f;
            float to = distance * scale;
            for (int axis = 0; axis < 3; axis++)
            {
                if (Mathf.Abs(direction[axis]) < 1e-6f)
                {
                    if (origin[axis] < local.min[axis] || origin[axis] > local.max[axis]) return 0f;
                    continue;
                }
                float a = (local.min[axis] - origin[axis]) / direction[axis];
                float b = (local.max[axis] - origin[axis]) / direction[axis];
                from = Mathf.Max(from, Mathf.Min(a, b));
                to = Mathf.Min(to, Mathf.Max(a, b));
            }
            if (to <= from) return 0f;
            const int steps = 24;
            float length = (to - from) / steps;
            float sum = 0f;
            for (int i = 0; i < steps; i++)
            {
                int index = Index(local, origin + direction * (from + (i + 0.5f) * length));
                if (index >= 0) sum += grid[index];
            }
            return sum * length;
        }
    }
}
