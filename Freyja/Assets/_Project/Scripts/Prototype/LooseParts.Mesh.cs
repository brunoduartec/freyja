using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    // A cópia da malha ganha, por parte solta, uma forma para cada sentido do balanço. Ossos e pesos não mudam.
    internal sealed partial class LooseParts
    {
        private const int PackShapes = 2;
        private const float BobDepth = .8f; // % da altura

        private sealed class Swing
        {
            public Part Part;
            public int Bone;        // índice em skin.bones do osso que carrega a parte
            public Vector3 Local;   // pivô no espaço desse osso
            public Vector3 Right, Forward, Up; // eixos do corpo no espaço do osso
            public int Shape;       // primeira forma: trás, frente, direita, esquerda (e, na mochila, baixo e cima)
        }

        private sealed class Built
        {
            public Mesh Mesh;
            public Swing[] Swings;
        }

        private static Built Build(SkinnedMeshRenderer skin, Animator animator, Part[] parts)
        {
            Mesh source = skin.sharedMesh;
            var texture = skin.sharedMaterial != null ? skin.sharedMaterial.mainTexture : null;
            if (!source.isReadable || texture == null || source.blendShapeCount > 0)
            {
                Debug.LogWarning("LooseParts: " + source.name + " sem Read/Write ou sem textura; fica parado.", skin);
                return null;
            }
            Transform[] bones = skin.bones;
            Matrix4x4[] binds = source.bindposes;
            int Index(HumanBodyBones bone)
            {
                var found = animator.GetBoneTransform(bone);
                return found == null ? -1 : System.Array.IndexOf(bones, found);
            }
            int head = Index(HumanBodyBones.Head), hips = Index(HumanBodyBones.Hips), chest = Index(HumanBodyBones.UpperChest);
            if (chest < 0) chest = Index(HumanBodyBones.Chest);
            if (chest < 0) chest = Index(HumanBodyBones.Spine);
            int[] legs =
            {
                Index(HumanBodyBones.LeftUpperLeg), Index(HumanBodyBones.LeftLowerLeg), Index(HumanBodyBones.LeftFoot),
                Index(HumanBodyBones.RightUpperLeg), Index(HumanBodyBones.RightLowerLeg), Index(HumanBodyBones.RightFoot)
            };
            if (head < 0 || hips < 0 || chest < 0 || System.Array.IndexOf(legs, -1) >= 0) return null;

            // Eixos do corpo tirados da pose de repouso, sem supor os eixos do arquivo.
            Vector3 Rest(int bone) => binds[bone].inverse.MultiplyPoint3x4(Vector3.zero);
            Vector3 up = (Rest(head) - Rest(hips)).normalized;
            Vector3 right = Vector3.ProjectOnPlane(Rest(legs[3]) - Rest(legs[0]), up).normalized;
            Vector3 forward = Vector3.Cross(right, up);

            Vector3[] vertices = source.vertices;
            BoneWeight[] weights = source.boneWeights;
            Vector2[] uv = source.uv;
            int[] triangles = source.triangles;
            int count = vertices.Length;
            var body = new Vector3[count];
            Vector3 origin = Rest(hips);
            Vector3 Body(Vector3 p) => new Vector3(Vector3.Dot(p - origin, right), Vector3.Dot(p - origin, up), Vector3.Dot(p - origin, forward));
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < count; i++)
            {
                body[i] = Body(vertices[i]);
                low = Mathf.Min(low, body[i].y);
                high = Mathf.Max(high, body[i].y);
            }
            float percent = (high - low) / 100f;
            if (!(percent > 0f) || weights.Length != count || uv.Length != count) return null;
            for (int i = 0; i < count; i++) body[i] /= percent;
            Vector3 headAt = Body(Rest(head)) / percent;

            var arm = new bool[bones.Length];
            var upperArms = new[] { animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), animator.GetBoneTransform(HumanBodyBones.RightUpperArm) };
            for (int i = 0; i < bones.Length; i++)
                arm[i] = bones[i] != null && (bones[i].IsChildOf(upperArms[0]) || bones[i].IsChildOf(upperArms[1]));

            var legDistance = new float[count];
            var knees = new Vector3[6];
            for (int i = 0; i < 6; i++) knees[i] = Body(Rest(legs[i])) / percent;
            for (int i = 0; i < count; i++)
            {
                float near = float.MaxValue;
                for (int k = 0; k < 6; k += 3)
                    near = Mathf.Min(near, Mathf.Min(Distance(body[i], knees[k], knees[k + 1]), Distance(body[i], knees[k + 1], knees[k + 2])));
                legDistance[i] = near;
            }

            Color32[] colors = Colors(texture, uv);
            int[] same = LooseMath.Weld(vertices, percent * .001f, out int welded);
            var mesh = Instantiate(source);
            mesh.name = source.name + "+solta";
            mesh.hideFlags = HideFlags.HideAndDontSave;
            var swings = new List<Swing>();
            var deltas = new Vector3[count];
            int shapes = 0;
            foreach (Part part in parts)
            {
                bool skirt = part.Kind == Kind.Skirt;
                Vector3 start = skirt ? Vector3.zero : headAt;
                var t = new float[count];
                var keep = new float[count];
                // Cor do próprio cabelo, da mochila ou da pele da perna, colhida onde não há dúvida.
                var seen = new bool[18 * 18 * 18];
                float hem = part.Boxes[0].Tip;
                for (int i = 0; i < count; i++)
                {
                    Vector3 q = body[i] - start;
                    bool sample = part.Kind == Kind.Hair ? q.y > 9f && Share(weights[i], head) > .4f
                        : part.Kind == Kind.Pack ? q.z < -9f && q.y < -4f && q.y > -23f && Mathf.Abs(q.x) < 10f
                        : legDistance[i] < 4f && q.y < hem - 3f && q.y > hem - 9f;
                    if (sample) Mark(seen, colors[i]);
                }
                for (int i = 0; i < count; i++)
                {
                    Vector3 q = body[i] - start;
                    float weight = 0f;
                    foreach (Box box in part.Boxes)
                        weight = Mathf.Max(weight, LooseMath.Band(q.x, box.Min.x, box.Max.x) * LooseMath.Band(q.y, box.Min.y, box.Max.y) *
                            LooseMath.Band(q.z, box.Min.z, box.Max.z) * LooseMath.Smooth(box.Root, box.Tip, q[box.Axis]));
                    BoneWeight w = weights[i];
                    float arms = (arm[w.boneIndex0] ? w.weight0 : 0f) + (arm[w.boneIndex1] ? w.weight1 : 0f) +
                        (arm[w.boneIndex2] ? w.weight2 : 0f) + (arm[w.boneIndex3] ? w.weight3 : 0f);
                    weight *= 1f - LooseMath.Smooth(.2f, .6f, arms);
                    if (skirt)
                    {
                        // A perna não é saia.
                        float leg = Seen(seen, colors[i]) ? 1f - LooseMath.Smooth(6.5f, 8f, legDistance[i]) : 0f;
                        keep[i] = LooseMath.Smooth(3.5f, 5f, legDistance[i]) * (1f - leg);
                        weight *= keep[i];
                    }
                    else if (!Seen(seen, colors[i])) weight = 0f;
                    t[i] = weight;
                }
                t = LooseMath.Relax(t, same, welded, triangles, skirt ? 1 : 2);
                if (skirt)
                {
                    keep = LooseMath.Relax(keep, same, welded, triangles, 0);
                    for (int i = 0; i < count; i++) t[i] *= keep[i];
                }

                Vector3 pivot = start + part.Pivot;
                int first = shapes;
                void Shape(string name, Vector3 move, float limit)
                {
                    // Gira o que aponta para baixo em direção a 'move'.
                    Vector3 axis = Vector3.Cross(Vector3.down, move);
                    for (int i = 0; i < count; i++)
                    {
                        if (t[i] < .01f) { deltas[i] = Vector3.zero; continue; }
                        Vector3 from = body[i] - pivot, d = (LooseMath.Rotate(from, axis, limit) - from) * (t[i] * percent);
                        deltas[i] = right * d.x + up * d.y + forward * d.z;
                    }
                    mesh.AddBlendShapeFrame("Solta" + swings.Count + name, 100f, deltas, null, null);
                    shapes++;
                }
                Shape("Tras", Vector3.back, part.Back);
                Shape("Frente", Vector3.forward, part.Front);
                Shape("Direita", Vector3.right, part.Side);
                Shape("Esquerda", Vector3.left, part.Side);
                if (part.Kind == Kind.Pack)
                    for (int way = 0; way < PackShapes; way++)
                    {
                        for (int i = 0; i < count; i++) deltas[i] = up * ((way == 0 ? -1f : 1f) * BobDepth * percent * t[i]);
                        mesh.AddBlendShapeFrame("Solta" + swings.Count + (way == 0 ? "Baixo" : "Cima"), 100f, deltas, null, null);
                        shapes++;
                    }

                int bone = skirt ? hips : part.Kind == Kind.Hair ? head : chest;
                Vector3 place = origin + (right * pivot.x + up * pivot.y + forward * pivot.z) * percent;
                swings.Add(new Swing
                {
                    Part = part, Bone = bone, Shape = first,
                    Local = binds[bone].MultiplyPoint3x4(place),
                    Right = binds[bone].MultiplyVector(right).normalized,
                    Forward = binds[bone].MultiplyVector(forward).normalized,
                    Up = binds[bone].MultiplyVector(up).normalized
                });
            }
            return new Built { Mesh = mesh, Swings = swings.ToArray() };
        }

        private static float Share(BoneWeight w, int bone) =>
            (w.boneIndex0 == bone ? w.weight0 : 0f) + (w.boneIndex1 == bone ? w.weight1 : 0f) +
            (w.boneIndex2 == bone ? w.weight2 : 0f) + (w.boneIndex3 == bone ? w.weight3 : 0f);

        private static float Distance(Vector3 point, Vector3 from, Vector3 to)
        {
            Vector3 along = to - from;
            float t = Mathf.Clamp01(Vector3.Dot(point - from, along) / Mathf.Max(1e-6f, along.sqrMagnitude));
            return Vector3.Distance(point, from + along * t);
        }

        // Faixas de 16 níveis por canal, com uma de folga para cada lado.
        private static void Mark(bool[] seen, Color32 color)
        {
            for (int r = 0; r < 3; r++)
                for (int g = 0; g < 3; g++)
                    for (int b = 0; b < 3; b++)
                        seen[(((color.r >> 4) + r) * 18 + (color.g >> 4) + g) * 18 + (color.b >> 4) + b] = true;
        }

        private static bool Seen(bool[] seen, Color32 color) =>
            seen[(((color.r >> 4) + 1) * 18 + (color.g >> 4) + 1) * 18 + (color.b >> 4) + 1];

        // Cor de cada vértice, lida da textura em baixa resolução. A original só existe na placa de vídeo.
        private static Color32[] Colors(Texture texture, Vector2[] uv)
        {
            const int size = 512;
            var small = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var active = RenderTexture.active;
            Graphics.Blit(texture, small);
            RenderTexture.active = small;
            var copy = new Texture2D(size, size, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(small);
            var pixels = copy.GetPixels32();
            Destroy(copy);
            var colors = new Color32[uv.Length];
            for (int i = 0; i < uv.Length; i++)
            {
                int x = (int)(Mathf.Repeat(uv[i].x, 1f) * (size - 1));
                int y = size - 1 - (int)((1f - Mathf.Repeat(uv[i].y, 1f)) * (size - 1));
                colors[i] = pixels[y * size + x];
            }
            return colors;
        }
    }
}
