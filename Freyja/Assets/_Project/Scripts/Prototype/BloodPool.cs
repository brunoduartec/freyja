using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>Malha low poly irregular, moldada ao relevo, para a poça sob o corpo (spec 221, FR-006).</summary>
    internal static class BloodPool
    {
        private const int Sides = 18;
        private const int Rings = 4;
        private const float Lift = .012f;

        internal static GameObject Create(Vector3 center, float radius, Material material, LayerMask ground)
        {
            center = OnGround(center, center.y, ground);
            var vertices = new Vector3[1 + Sides * Rings];
            var triangles = new int[Sides * 3 * (2 * Rings - 1)];
            float turn = Random.value * Mathf.PI * 2f;
            int t = 0;
            for (int side = 0; side < Sides; side++)
            {
                float angle = side * Mathf.PI * 2f / Sides;
                // Dois lobos largos e um serrilhado curto: contorno orgânico que ainda lê em poucos pixels.
                float reach = radius * (1f + .2f * Mathf.Sin(angle * 2f + turn) + .12f * Mathf.Sin(angle * 3f - turn * 2f)
                    + Random.Range(-.07f, .07f));
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                int next = (side + 1) % Sides;
                for (int ring = 0; ring < Rings; ring++)
                {
                    Vector3 point = center + direction * (reach * (ring + 1) / Rings);
                    vertices[1 + ring * Sides + side] = OnGround(point, center.y, ground) - center;
                    int a = 1 + ring * Sides + side, b = 1 + ring * Sides + next;
                    if (ring == 0)
                    {
                        triangles[t++] = 0; triangles[t++] = b; triangles[t++] = a;
                        continue;
                    }
                    int c = a - Sides, d = b - Sides;
                    triangles[t++] = c; triangles[t++] = b; triangles[t++] = a;
                    triangles[t++] = c; triangles[t++] = d; triangles[t++] = b;
                }
            }

            var mesh = new Mesh { name = "Poça", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var pool = new GameObject("Poça de sangue");
            pool.transform.position = center + Vector3.up * Lift;
            pool.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = pool.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return pool;
        }

        internal static void Remove(GameObject pool)
        {
            if (pool == null) return;
            Object.Destroy(pool.GetComponent<MeshFilter>().sharedMesh);
            Object.Destroy(pool);
        }

        internal static Vector3 OnGround(Vector3 point, float height, LayerMask ground)
        {
            point.y = height;
            if (Physics.Raycast(point + Vector3.up * .8f, Vector3.down, out RaycastHit hit, 2f, ground,
                    QueryTriggerInteraction.Ignore)) point.y = hit.point.y;
            return point;
        }
    }
}
