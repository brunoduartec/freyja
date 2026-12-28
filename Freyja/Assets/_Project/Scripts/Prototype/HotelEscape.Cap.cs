using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    // Farda da polícia: quepe na medida da cabeça, cabelo assentado por baixo dele e só a roupa azul.
    internal sealed partial class PoliceCast
    {
        // Meias-medidas do aro no figurino.py.
        private const float BandWidth = .125f, BandLength = .14f;

        private sealed class Cap
        {
            private readonly HotelActor owner;
            private readonly Transform hat;
            private readonly Quaternion upright, tilt;
            private readonly Vector3 seat;
            private readonly float width, length;

            public GameObject gameObject => hat.gameObject;

            /// <param name="seat">Centro do aro a partir do osso da cabeça, com o corpo de pé.</param>
            /// <param name="back">Quanto a nuca fica mais baixa que a testa, em graus.</param>
            public Cap(HotelActor owner, Transform hat, float width, float length, Vector3 seat, float back)
            {
                this.owner = owner;
                this.hat = hat;
                this.width = width;
                this.length = length;
                this.seat = seat;
                tilt = Quaternion.Euler(-back, 0, 0);
                upright = Quaternion.Inverse(owner.Bone(HumanBodyBones.Head).rotation) * owner.transform.rotation;
                hat.localScale = new Vector3(width / BandWidth, 1, length / BandLength);
            }

            public void Wear()
            {
                var head = owner.Bone(HumanBodyBones.Head);
                Quaternion turn = head.rotation * upright;
                hat.SetPositionAndRotation(head.position + turn * seat, turn * tilt);
            }

            /// <summary>Da malha em repouso para eixos de pé, em metros, a partir do osso da cabeça.</summary>
            public Matrix4x4 FromHead(Matrix4x4 bind) => Matrix4x4.Rotate(Quaternion.Inverse(upright)) *
                Matrix4x4.Scale(Vector3.one * owner.Bone(HumanBodyBones.Head).lossyScale.y) * bind;

            /// <summary>Comprime cabelo e gorro para dentro do quepe. Abaixo do aro, o volume cede aos poucos.</summary>
            public void Press(Vector3[] vertices, BoneWeight[] weights, Matrix4x4 bind, int bone)
            {
                const float soft = .05f, rim = .95f, brow = .01f, crown = .068f;
                Matrix4x4 toCap = Matrix4x4.Rotate(Quaternion.Inverse(tilt)) * Matrix4x4.Translate(-seat) * FromHead(bind);
                Matrix4x4 back = toCap.inverse;
                float top = crown;
                for (int i = 0; i < vertices.Length; i++)
                    if (Weight(weights[i], bone) >= .5f) top = Mathf.Max(top, toCap.MultiplyPoint3x4(vertices[i]).y);
                float squash = (crown - brow) / (top - brow);
                for (int i = 0; i < vertices.Length; i++)
                {
                    if (Weight(weights[i], bone) < .5f) continue;
                    Vector3 p = toCap.MultiplyPoint3x4(vertices[i]);
                    if (p.y < -soft) continue;
                    float reach = new Vector2(p.x / width, p.z / length).magnitude;
                    if (reach > rim)
                    {
                        float inside = Mathf.Lerp(1, rim / reach, Mathf.SmoothStep(0, 1, (p.y + soft) / (soft - .004f)));
                        p.x *= inside;
                        p.z *= inside;
                    }
                    if (p.y > brow) p.y = brow + (p.y - brow) * squash;
                    vertices[i] = back.MultiplyPoint3x4(p);
                }
            }
        }

        private static float Weight(BoneWeight w, int bone) =>
            (w.boneIndex0 == bone ? w.weight0 : 0) + (w.boneIndex1 == bone ? w.weight1 : 0) +
            (w.boneIndex2 == bone ? w.weight2 : 0) + (w.boneIndex3 == bone ? w.weight3 : 0);

        // Cores da textura em baixa resolução. A original só existe na placa de vídeo.
        private static Color32[] Swatch(Texture texture, int size)
        {
            var small = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var active = RenderTexture.active;
            Graphics.Blit(texture, small);
            RenderTexture.active = small;
            var copy = new Texture2D(size, size, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(small);
            var pixels = copy.GetPixels32();
            Object.Destroy(copy);
            return pixels;
        }

        // A malha do morador é uma peça só. A cópia separa rosto, cabelo e mãos, que mantêm a cor original.
        // Queixo, nuca e gola respondem ao mesmo osso e se encostam abaixo de 'nape'. Ali a cor decide: pele e cabelo são quentes.
        private void Enlist(HotelActor actor, Cap cap, float nape, bool plain)
        {
            const int size = 512;
            var skin = actor.Body.GetComponentInChildren<SkinnedMeshRenderer>();
            var original = skin.sharedMaterial;
            var mesh = Own(Object.Instantiate(skin.sharedMesh));
            var bones = skin.bones;
            var head = actor.Bone(HumanBodyBones.Head);
            Transform left = actor.Bone(HumanBodyBones.LeftHand), right = actor.Bone(HumanBodyBones.RightHand);
            var neck = actor.Bone(HumanBodyBones.Neck);
            bool[] hand = new bool[bones.Length], face = new bool[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                if (!bones[i]) continue;
                hand[i] = bones[i].IsChildOf(left) || bones[i].IsChildOf(right);
                face[i] = bones[i].IsChildOf(neck);
            }
            var weights = mesh.boneWeights;
            var vertices = mesh.vertices;
            int headBone = System.Array.IndexOf(bones, head);
            Matrix4x4 bind = mesh.bindposes[headBone], fromHead = cap.FromHead(bind);
            // Antes de assentar o cabelo, para medir a nuca onde ela está.
            var place = new Vector3[vertices.Length];
            for (int i = 0; i < place.Length; i++) place[i] = fromHead.MultiplyPoint3x4(vertices[i]);
            cap.Press(vertices, weights, bind, headBone);
            mesh.vertices = vertices;

            float Share(int vertex, bool[] set)
            {
                var w = weights[vertex];
                return (set[w.boneIndex0] ? w.weight0 : 0) + (set[w.boneIndex1] ? w.weight1 : 0) +
                    (set[w.boneIndex2] ? w.weight2 : 0) + (set[w.boneIndex3] ? w.weight3 : 0);
            }
            var uv = mesh.uv;
            var colors = Swatch(original.mainTexture, size);
            bool Bare(int a, int b, int c)
            {
                if (Share(a, hand) + Share(b, hand) + Share(c, hand) >= 1.5f) return true;
                Vector3 p = (place[a] + place[b] + place[c]) / 3;
                Vector2 at = (uv[a] + uv[b] + uv[c]) / 3;
                var color = colors[Mathf.Clamp((int)(Mathf.Repeat(at.y, 1) * size), 0, size - 1) * size + Mathf.Clamp((int)(Mathf.Repeat(at.x, 1) * size), 0, size - 1)];
                // O gorro roxo que sobra sob o aro vira forro do quepe.
                if (p.y > nape || Weight(weights[a], headBone) + Weight(weights[b], headBone) + Weight(weights[c], headBone) >= 1.5f)
                    return !plain || color.b < color.r * 1.2f;
                float near = Share(a, face) + Share(b, face) + Share(c, face);
                // Costeleta grisalha e queixo ficam à frente da gola, seja qual for a cor.
                if (near >= 1.2f && p.z > 0 && p.y > -.084f - .95f * p.z) return true;
                if (p.y < nape - .17f || p.y < nape - .05f && near < .9f) return false;
                return color.r > color.b * 1.12f;
            }
            var all = mesh.triangles;
            List<int> cloth = new List<int>(all.Length), body = new List<int>(all.Length / 3), sleeve = new List<int>();
            // O morador usa manga curta. O antebraço nu vira manga, no tom médio do pano do braço.
            bool[] Under(HumanBodyBones a, HumanBodyBones b)
            {
                var set = new bool[bones.Length];
                for (int i = 0; i < bones.Length; i++)
                    set[i] = bones[i] && !hand[i] && (bones[i].IsChildOf(actor.Bone(a)) || bones[i].IsChildOf(actor.Bone(b)));
                return set;
            }
            bool[] fore = Under(HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm), arm = Under(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm);
            Color tone = Color.black;
            int samples = 0;
            for (int i = 0; i < all.Length; i += 3)
            {
                int a = all[i], b = all[i + 1], c = all[i + 2];
                float forearm = Share(a, fore) + Share(b, fore) + Share(c, fore);
                bool bare = Bare(a, b, c);
                var part = bare ? body : forearm >= 1.5f ? sleeve : cloth;
                for (int k = 0; k < 3; k++) part.Add(all[i + k]);
                if (bare || forearm > .3f || Share(a, arm) + Share(b, arm) + Share(c, arm) < 2.4f) continue;
                Vector2 at = (uv[a] + uv[b] + uv[c]) / 3;
                Color pixel = colors[Mathf.Clamp((int)(Mathf.Repeat(at.y, 1) * size), 0, size - 1) * size + Mathf.Clamp((int)(Mathf.Repeat(at.x, 1) * size), 0, size - 1)];
                tone += pixel.linear;
                samples++;
            }
            mesh.subMeshCount = 3;
            mesh.SetTriangles(cloth, 0, false);
            mesh.SetTriangles(body, 1, false);
            mesh.SetTriangles(sleeve, 2, false);
            skin.sharedMesh = mesh;
            var uniform = Own(new Material(original) { color = new Color(.24f, .34f, .56f) });
            var plainCloth = Own(new Material(uniform) { mainTexture = null });
            tone = tone / Mathf.Max(1, samples) * uniform.color.linear;
            tone.a = 1;
            plainCloth.color = tone.gamma;
            if (plain)
            {
                uniform.mainTexture = null;
                plainCloth.color = uniform.color = new Color(.09f, .14f, .27f);
            }
            skin.sharedMaterials = new[] { uniform, original, plainCloth };
            var trim = Own(new Material(plainCloth) { color = plainCloth.color * .55f });
            for (int side = 0; side < 2; side++)
            {
                var lower = actor.Bone(side == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                int from = System.Array.IndexOf(bones, lower), to = System.Array.IndexOf(bones, side == 0 ? left : right);
                if (from >= 0 && to >= 0) Cuff(lower, mesh.bindposes[from], mesh.bindposes[to], vertices, weights, hand, trim);
            }
        }

        // Punho da farda. Contorna o pulso medido na malha e cobre a emenda entre a manga e a pele.
        private void Cuff(Transform lower, Matrix4x4 bind, Matrix4x4 handBind, Vector3[] vertices, BoneWeight[] weights, bool[] hand, Material cloth)
        {
            const int sides = 14;
            Vector3 end = (bind * handBind.inverse).MultiplyPoint3x4(Vector3.zero);
            float length = end.magnitude;
            Vector3 axis = end / length, u = Vector3.Cross(axis, Mathf.Abs(axis.y) < .8f ? Vector3.up : Vector3.right).normalized, v = Vector3.Cross(axis, u);
            var girth = new float[sides];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = bind.MultiplyPoint3x4(vertices[i]);
                float along = Vector3.Dot(p, axis) / length;
                Vector3 off = p - axis * (along * length);
                if (along < .74f || along > .98f || off.magnitude > length * .4f) continue;
                int k = Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(Vector3.Dot(off, v), Vector3.Dot(off, u)) / (2 * Mathf.PI), 1) * sides) % sides;
                girth[k] = Mathf.Max(girth[k], off.magnitude);
            }
            float widest = Mathf.Max(girth);
            if (widest <= 0) return;
            var smooth = new float[sides];
            for (int k = 0; k < sides; k++)
                smooth[k] = Mathf.Max(widest * .72f, Mathf.Max(girth[k], .5f * (girth[(k + 1) % sides] + girth[(k + sides - 1) % sides])));
            var rings = new[] { (.76f, 1.02f), (.775f, 1.13f), (1.03f, 1.17f), (1.045f, .8f) };
            var points = new List<Vector3>();
            for (int r = 0; r + 1 < rings.Length; r++)
                for (int k = 0; k < sides; k++)
                {
                    Vector3 At_(int ring, int side)
                    {
                        side %= sides;
                        float angle = side * 2 * Mathf.PI / sides;
                        return axis * (rings[ring].Item1 * length) + (u * Mathf.Cos(angle) + v * Mathf.Sin(angle)) * (smooth[side] * rings[ring].Item2);
                    }
                    Vector3 a = At_(r, k), b = At_(r, k + 1), c = At_(r + 1, k + 1), d = At_(r + 1, k);
                    points.AddRange(new[] { a, b, c, a, c, d });
                }
            // Fora para fora, seja qual for a mão do osso.
            Vector3 centre = axis * (.9f * length), first = Vector3.Cross(points[7 * 6 + 1] - points[7 * 6], points[7 * 6 + 2] - points[7 * 6]);
            bool inward = Vector3.Dot(first, points[7 * 6] - centre) < 0;
            var order = new int[points.Count];
            for (int i = 0; i < order.Length; i++) order[i] = inward ? i / 3 * 3 + 2 - i % 3 : i;
            var mesh = Own(new Mesh { name = "Punho" });
            mesh.SetVertices(points);
            mesh.triangles = order;
            mesh.RecalculateNormals();
            var item = new GameObject("Punho", typeof(MeshFilter), typeof(MeshRenderer)) { layer = lower.gameObject.layer };
            item.transform.SetParent(lower, false);
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            item.GetComponent<MeshRenderer>().sharedMaterial = cloth;
        }
    }
}
