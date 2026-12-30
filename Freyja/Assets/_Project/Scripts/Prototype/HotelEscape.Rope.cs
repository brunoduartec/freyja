using UnityEngine;

namespace Freyja.Prototype
{
    // A amarra do bote é uma corda com peso: laçada no cabeço, pende até a borda, solta-se e é recolhida.
    internal sealed partial class HotelEscape
    {
        private const int Knots = 49, Lashed = 30, Loose = 44;
        private const float Link = .085f, PostRadius = .088f;
        private const float Untie = 1.78f, Hauled = 3.3f;
        private readonly Vector3[] rope = new Vector3[Knots], ropeBefore = new Vector3[Knots];
        private LineRenderer cord;
        private bool flung;

        private Vector3 Cleat => boat.TransformPoint(-.96f, .85f, -1.02f);
        private Vector3 Post => At(3.55f, 0, 25.6f);

        // Duas voltas no cabeço. O chicote que sobra descansa nas tábuas.
        private Vector3 Lashing(int knot)
        {
            float turn = (knot - Lashed) * Link / PostRadius;
            return Post + new Vector3(Mathf.Cos(turn) * PostRadius, .13f + .0085f * (knot - Lashed), Mathf.Sin(turn) * PostRadius);
        }

        private void BuildRope()
        {
            var weave = Own(new Texture2D(8, 8, TextureFormat.RGB24, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat });
            for (int x = 0; x < 8; x++)
                for (int y = 0; y < 8; y++)
                    weave.SetPixel(x, y, (x + y) % 8 < 2 ? new Color(.5f, .38f, .23f) : new Color(.93f, .79f, .55f));
            weave.Apply();
            cord = new GameObject("Amarra").AddComponent<LineRenderer>();
            cord.transform.SetParent(transform, false);
            var fiber = Own(new Material(Shader.Find("Standard")) { mainTexture = weave });
            fiber.SetFloat("_Glossiness", .05f);
            // Um mínimo de luz própria: a corda precisa ser lida à noite, da popa ao cabeço.
            fiber.EnableKeyword("_EMISSION");
            fiber.SetTexture("_EmissionMap", weave);
            fiber.SetColor("_EmissionColor", new Color(.46f, .37f, .23f));
            cord.sharedMaterial = fiber;
            cord.textureMode = LineTextureMode.Tile;
            cord.textureScale = new Vector2(14, 1);
            cord.widthMultiplier = .054f;
            cord.positionCount = Knots;
            cord.numCornerVertices = 3;
            cord.numCapVertices = 2;
            cord.generateLightingData = true;
            BuildPost();
            for (int i = 0; i < Knots; i++)
                rope[i] = ropeBefore[i] = i < Lashed ? Vector3.Lerp(Cleat, Lashing(Lashed), i / (float)Lashed)
                    : i < Loose ? Lashing(i) : Post + new Vector3(-.12f - .06f * (i - Loose), .04f, -.05f * (i - Loose));
        }

        // Cabeço de oito faces, com a cabeça mais larga para segurar a laçada.
        private void BuildPost()
        {
            float[,] ring = { { 0, .078f }, { .3f, .072f }, { .315f, .108f }, { .4f, .1f }, { .425f, 0 } };
            const int sides = 8;
            var points = new System.Collections.Generic.List<Vector3>();
            for (int r = 0; r < ring.GetLength(0) - 1; r++)
                for (int s = 0; s < sides; s++)
                {
                    Vector3 P(int level, int side)
                    {
                        float a = side * Mathf.PI * 2 / sides;
                        return new Vector3(Mathf.Cos(a) * ring[level, 1], ring[level, 0], Mathf.Sin(a) * ring[level, 1]);
                    }
                    Vector3 a = P(r, s), b = P(r, s + 1), c = P(r + 1, s + 1), d = P(r + 1, s);
                    points.AddRange(new[] { a, c, b, a, d, c });
                }
            var mesh = Own(new Mesh { name = "Cabeço" });
            mesh.SetVertices(points);
            var order = new int[points.Count];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            mesh.SetTriangles(order, 0);
            mesh.RecalculateNormals();
            var post = new GameObject("Cabeço");
            post.transform.SetParent(transform, false);
            post.transform.position = Post;
            post.AddComponent<MeshFilter>().sharedMesh = mesh;
            var iron = Own(new Material(Shader.Find("Standard")) { color = new Color(.52f, .39f, .32f) });
            iron.SetFloat("_Glossiness", .15f);
            post.AddComponent<MeshRenderer>().sharedMaterial = iron;
        }

        // A mão segura um ponto entre dois nós, para a corda correr sem saltos.
        private void Grip(float knot, Vector3 hand)
        {
            int i = Mathf.Clamp((int)knot, 1, Knots - 2);
            Vector3 pull = hand - Vector3.Lerp(rope[i], rope[i + 1], knot - i);
            rope[i] += pull;
            rope[i + 1] += pull;
        }

        private void PoseRope(float t, Vector3? near, Vector3? far, float dt)
        {
            cord.enabled = t < Chase + .24f;
            if (!cord.enabled || dt <= 0) return;
            bool tied = t < Untie;
            // Mão sobre mão, a corda entra no bote e a folga cai junto aos pés.
            float held = Mathf.Lerp(16, 43, Ease((t - Untie - .12f) / (Hauled - Untie - .12f)));
            float step = Mathf.Min(dt, .034f) / 3, keep = Mathf.Exp(-2.3f * step);
            if (!tied && !flung)
            {
                // O repelão ergue a laçada por cima do cabeço.
                flung = true;
                for (int i = Lashed - 4; i < Knots; i++) ropeBefore[i] = rope[i] - new Vector3(.5f, 2.1f, .1f) * step;
            }
            for (int pass = 0; pass < 3; pass++)
            {
                for (int i = 0; i < Knots; i++)
                {
                    Vector3 drift = (rope[i] - ropeBefore[i]) * keep;
                    ropeBefore[i] = rope[i];
                    rope[i] += drift + Physics.gravity * (step * step);
                }
                for (int solve = 0; solve < 18; solve++)
                {
                    Pin();
                    if (near.HasValue) Grip(held, near.Value);
                    if (far.HasValue) Grip(held - 2.6f, far.Value);
                    for (int i = 1; i < Knots; i++)
                    {
                        Vector3 gap = rope[i] - rope[i - 1];
                        float distance = gap.magnitude;
                        if (distance < .0001f) continue;
                        Vector3 fix = gap * (.5f * (distance - Link) / distance);
                        rope[i - 1] += fix;
                        rope[i] -= fix;
                    }
                }
                for (int i = 1; i < Knots; i++) Rest(ref rope[i], ref ropeBefore[i]);
                Pin();
            }
            cord.SetPositions(rope);

            void Pin()
            {
                rope[0] = Cleat;
                if (!tied) return;
                for (int i = Lashed; i < Loose; i++) rope[i] = Lashing(i);
            }
        }

        // Repousa nas tábuas do píer, no fundo do bote ou na água, e o atrito a segura.
        private void Rest(ref Vector3 point, ref Vector3 before)
        {
            float edge = origin.x + 4.02f, planks = origin.y + .025f;
            if (point.x < edge && point.y < planks - .13f)
            {
                // Pendurada ao lado do píer: a borda a segura do lado de fora, não por cima.
                point.x = edge;
                before.x = Mathf.Lerp(before.x, edge, .5f);
            }
            Vector3 aboard = boat.InverseTransformPoint(point);
            float floor = point.x < edge ? planks
                : Mathf.Abs(aboard.x) < .95f && aboard.z > -1.7f && aboard.z < .85f ? boat.TransformPoint(aboard.x, .23f, aboard.z).y
                : origin.y - .8f;
            if (point.y >= floor) return;
            point.y = floor;
            before = Vector3.Lerp(before, point, .5f);
        }
    }
}
