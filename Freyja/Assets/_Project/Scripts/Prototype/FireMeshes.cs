using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>Formas do fogo para Fogo.shader (spec 242). Para fora da boca do forno ou da porta do fogão é +Z.</summary>
    internal static class FireMeshes
    {
        private const float FlameKind = 0f, EmberKind = 1f, WoodKind = 2f;
        // Raio da chama em cada altura: gota larga embaixo e ponta fina.
        private static readonly Vector2[] Drop =
            { new Vector2(0f, 0.62f), new Vector2(0.18f, 1f), new Vector2(0.42f, 0.82f), new Vector2(0.72f, 0.38f), new Vector2(1f, 0f) };

        private sealed class Builder
        {
            internal readonly List<Vector3> Vertices = new List<Vector3>(), Normals = new List<Vector3>();
            internal readonly List<Vector4> Parts = new List<Vector4>();
            internal readonly List<Vector2> Feet = new List<Vector2>();
            internal readonly List<int> Triangles = new List<int>();

            internal int Add(Vector3 vertex, Vector3 normal, Vector4 part, Vector2 foot = default)
            {
                Vertices.Add(vertex);
                Normals.Add(normal.normalized);
                Parts.Add(part);
                Feet.Add(foot);
                return Vertices.Count - 1;
            }

            internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 part)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a);
                int i = Add(a, normal, part);
                Add(b, normal, part);
                Add(c, normal, part);
                Add(d, normal, part);
                Triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
        }

        internal static Mesh Build(HearthFire.Shape shape)
        {
            var builder = new Builder();
            switch (shape)
            {
                case HearthFire.Shape.Oven: Oven(builder); break;
                case HearthFire.Shape.Grate: Grate(builder); break;
                case HearthFire.Shape.Plate: Plate(builder); break;
                default: Tongue(builder, Vector2.zero, 0.055f, 0.23f, 0f, 7); break;
            }
            var mesh = new Mesh { name = shape.ToString(), hideFlags = HideFlags.DontSave };
            mesh.SetVertices(builder.Vertices);
            mesh.SetNormals(builder.Normals);
            mesh.SetUVs(0, builder.Parts);
            mesh.SetUVs(1, builder.Feet);
            mesh.SetTriangles(builder.Triangles, 0);
            // Na chama, y é só a proporção: a altura real sai do shader.
            mesh.bounds = new Bounds(Vector3.up * 0.25f, new Vector3(0.7f, 1.1f, 0.8f));
            return mesh;
        }

        // Um canto da câmara: lenha cruzada, brasas em volta e as chamas mais altas perto da boca, onde a câmera vê.
        private static void Oven(Builder b)
        {
            Log(b, new Vector3(-0.05f, 0.035f, 0.13f), new Vector3(0.05f, 0.05f, -0.22f), 0.032f, 0.1f);
            Log(b, new Vector3(0.06f, 0.04f, 0.10f), new Vector3(-0.06f, 0.09f, -0.18f), 0.028f, 0.6f);
            Tongue(b, new Vector2(0.01f, 0.05f), 0.080f, 0.34f, 0.00f, 8);
            Tongue(b, new Vector2(-0.05f, -0.06f), 0.070f, 0.29f, 0.37f, 8);
            Tongue(b, new Vector2(0.06f, -0.05f), 0.062f, 0.24f, 0.71f, 8);
            Tongue(b, new Vector2(-0.03f, 0.13f), 0.045f, 0.16f, 0.18f, 7);
            var chance = new System.Random(242);
            for (int i = 0; i < 22; i++)
            {
                float turn = i * 2.4f, away = 0.08f + 0.12f * (float)chance.NextDouble();
                Coal(b, new Vector3(Mathf.Cos(turn) * away * 0.75f, 0.012f, Mathf.Sin(turn) * away * 1.35f),
                    0.024f + 0.018f * (float)chance.NextDouble(), (float)chance.NextDouble());
            }
        }

        // Três frestas na porta do fogão, largas o bastante para os pixels da tela.
        private static void Grate(Builder b)
        {
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1f) * 0.062f, half = 0.018f, top = 0.052f, depth = 0.03f;
                var part = new Vector4(EmberKind, i * 0.21f, 0f, 0f);
                Vector3 A(float sx, float sy, float z) => new Vector3(x + half * sx, top * sy, z);
                b.Quad(A(1, -1, 0), A(1, 1, 0), A(-1, 1, 0), A(-1, -1, 0), part);
                b.Quad(A(1, -1, -depth), A(1, 1, -depth), A(1, 1, 0), A(1, -1, 0), part);
                b.Quad(A(-1, -1, 0), A(-1, 1, 0), A(-1, 1, -depth), A(-1, -1, -depth), part);
                b.Quad(A(1, 1, 0), A(1, 1, -depth), A(-1, 1, -depth), A(-1, 1, 0), part);
            }
        }

        // Aro de brasa em volta do fundo da panela.
        private static void Plate(Builder b)
        {
            const int sides = 12;
            for (int i = 0; i < sides; i++)
            {
                float from = i * Mathf.PI * 2f / sides, to = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 A(float turn, float radius) => new Vector3(Mathf.Cos(turn) * radius, 0f, Mathf.Sin(turn) * radius);
                b.Quad(A(from, 0.100f), A(to, 0.100f), A(to, 0.138f), A(from, 0.138f), new Vector4(EmberKind, i % 3 * 0.17f, 0f, 0f));
            }
        }

        private static void Tongue(Builder b, Vector2 foot, float radius, float height, float phase, int sides)
        {
            int first = b.Vertices.Count;
            var part = new Vector4(FlameKind, phase, height, 0f);
            for (int ring = 0; ring < Drop.Length; ring++)
            for (int side = 0; side < sides; side++)
            {
                float turn = side * Mathf.PI * 2f / sides + phase * 5f;
                var outward = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                Vector2 place = foot + outward * radius * Drop[ring].y;
                b.Add(new Vector3(place.x, Drop[ring].x, place.y), new Vector3(outward.x, Drop[ring].x * 0.5f, outward.y), part, foot);
            }
            for (int ring = 0; ring < Drop.Length - 1; ring++)
            for (int side = 0; side < sides; side++)
            {
                int a = first + ring * sides + side, c = first + ring * sides + (side + 1) % sides;
                b.Triangles.AddRange(new[] { a, a + sides, c, c, a + sides, c + sides });
            }
        }

        private static void Coal(Builder b, Vector3 center, float size, float phase)
        {
            var part = new Vector4(EmberKind, phase, 0.75f, 0f);
            Vector3 top = center + Vector3.up * size * 0.8f;
            for (int side = 0; side < 5; side++)
            {
                Vector3 A(int i) => center + Quaternion.Euler(0f, i * 72f + phase * 90f, 0f) * new Vector3(size, -size * 0.4f, 0f);
                Vector3 low = A(side + 1), next = A(side), normal = Vector3.Cross(top - low, next - low);
                int first = b.Add(low, normal, part);
                b.Add(top, normal, part);
                b.Add(next, normal, part);
                b.Triangles.AddRange(new[] { first, first + 1, first + 2 });
            }
        }

        private static void Log(Builder b, Vector3 from, Vector3 to, float radius, float phase)
        {
            const int sides = 6;
            Quaternion turn = Quaternion.LookRotation(to - from);
            Vector3 A(Vector3 end, int side) => end + turn * (Quaternion.Euler(0f, 0f, side * 360f / sides) * Vector3.up * radius);
            // A ponta virada para a boca está em brasa.
            var wood = new Vector4(WoodKind, phase, 0f, 0f);
            var ember = new Vector4(EmberKind, phase, 0f, 0f);
            Vector3 tip = Vector3.Lerp(from, to, 0.12f);
            for (int side = 0; side < sides; side++)
            {
                b.Quad(A(tip, side + 1), A(to, side + 1), A(to, side), A(tip, side), wood);
                b.Quad(A(from, side + 1), A(tip, side + 1), A(tip, side), A(from, side), ember);
                Vector3 normal = from - to;
                int first = b.Add(from, normal, ember);
                b.Add(A(from, side + 1), normal, ember);
                b.Add(A(from, side), normal, ember);
                b.Triangles.AddRange(new[] { first, first + 1, first + 2 });
            }
        }
    }
}
