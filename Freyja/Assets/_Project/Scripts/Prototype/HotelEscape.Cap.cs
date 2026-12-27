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
            List<int> cloth = new List<int>(all.Length), body = new List<int>(all.Length / 3);
            for (int i = 0; i < all.Length; i += 3)
            {
                var part = Bare(all[i], all[i + 1], all[i + 2]) ? body : cloth;
                for (int k = 0; k < 3; k++) part.Add(all[i + k]);
            }
            mesh.subMeshCount = 2;
            mesh.SetTriangles(cloth, 0, false);
            mesh.SetTriangles(body, 1, false);
            skin.sharedMesh = mesh;
            var uniform = Own(new Material(original) { color = new Color(.24f, .34f, .56f) });
            if (plain)
            {
                uniform.mainTexture = null;
                uniform.color = new Color(.09f, .14f, .27f);
            }
            skin.sharedMaterials = new[] { uniform, original };
        }
    }
}
