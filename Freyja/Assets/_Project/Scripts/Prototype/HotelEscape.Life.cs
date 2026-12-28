using System.Collections.Generic;
using Freyja.Audio;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Freyja.Prototype
{
    // O que se mexe sem que ninguém peça: vento nos panos e lampiões, chuva no píer, farol, bichos e relâmpagos.
    internal sealed partial class HotelEscape
    {
        private readonly List<(Transform part, float reach, float phase)> hanging = new List<(Transform, float, float)>();
        private readonly List<Pano> cloths = new List<Pano>();
        private readonly List<Gull> gulls = new List<Gull>();
        private readonly List<(Transform wing, Vector3 lamp, float phase)> moths = new List<(Transform, Vector3, float)>();
        private readonly bool[,] soles = new bool[5, 2];
        private SeaSpray spray;
        private Transform beam, beacon;
        private Material beamInk, beaconInk;
        private AudioClip thunderClap;
        private float sinceBolt = 99, nextBolt = 7, wakeDue, rumble = -1;
        private bool revealed;

        /// <summary>Claridade do relâmpago, de 0 a 1. A abertura aplica no céu, no sol e na luz ambiente.</summary>
        internal float Lightning => (beat == Beat.Room ? .42f : .8f) * Mathf.Max(Mathf.Exp(-sinceBolt * 11), sinceBolt > .15f ? .8f * Mathf.Exp(-(sinceBolt - .15f) * 6.5f) : 0);

        // Luz das janelas na fachada. Só acende no plano que mostra o hotel de fora.
        private readonly List<Light> facade = new List<Light>();

        private void Liven(Transform set)
        {
            foreach (var (x, y, z) in new[] { (.2f, 5.4f, 9.1f), (6.2f, 5.3f, 4.2f), (6.3f, 5.3f, -3.4f), (6.3f, 5.3f, -11.5f) })
            {
                var spill = Lamp(At(x, y, z), new Color(1, .69f, .38f), 7.5f, 5.2f);
                lamps.RemoveAt(lamps.Count - 1);
                spill.enabled = false;
                facade.Add(spill);
            }
            spray = SeaSpray.Make(transform);
            thunderClap = FreyjaAudio.Clip("Trovao");
            foreach (Transform part in set)
                if (part.name.StartsWith("Balanca_"))
                {
                    float reach = part.name.EndsWith("Lustre") ? .7f : part.name.Contains("Cesto") ? 4 : 7.5f;
                    hanging.Add((part, reach, hanging.Count * 1.9f));
                    // A luz vai junto com o lampião.
                    foreach (var (light, _) in lamps)
                    {
                        Vector3 gap = light.transform.position - part.position;
                        if (gap.y < 0 && gap.y > -4.2f && new Vector2(gap.x, gap.z).magnitude < .35f) light.transform.SetParent(part, true);
                    }
                }
            Bunting();
            Banner();
            Curtains();
            Lighthouse();
            Animals(set);
            foreach (var lamp in new[] { At(.42f, 6.2f, -31), At(3.58f, 6.2f, -27), At(.42f, 6.2f, -23), At(1.9f, 4.4f, -7.3f) })
                for (int i = 0; i < 4; i++) moths.Add((Moth(), lamp, moths.Count * 2.3f));
        }

        private Material Cloth(string html)
        {
            ColorUtility.TryParseHtmlString("#" + html, out var color);
            return Finish("Pano", color);
        }

        // Bandeirinhas de festa sobre o píer, encharcadas e batendo no vento.
        private void Bunting()
        {
            var inks = new[] { Cloth("d64129"), Cloth("dfdcd3"), Cloth("4885a0"), Cloth("e9a355"), Cloth("ba926a") };
            foreach (float z in new[] { 13.2f, 17.6f })
            {
                var pano = Weave("Bandeirinhas", inks);
                const int count = 14;
                Vector3 Line(float k)
                {
                    float t = k / count;
                    return At(Mathf.Lerp(-.22f, 4.22f, t), 4.9f - .55f * 4 * t * (1 - t), z);
                }
                for (int k = 0; k < count; k++)
                {
                    float sag = .3f * Mathf.Sin(Mathf.PI * (k + .5f) / count);
                    int a = pano.Knot(Line(k), sag, k * .7f), b = pano.Knot(Line(k + 1), sag, k * .7f);
                    int c = pano.Knot(Line(k) + Vector3.down * .022f, sag, k * .7f), d = pano.Knot(Line(k + 1) + Vector3.down * .022f, sag, k * .7f);
                    pano.Face(4, a, b, d);
                    pano.Face(4, a, d, c);
                    int tip = pano.Knot(Line(k + .5f) + Vector3.down * .39f, 1, k * .7f);
                    pano.Face(k % 4, pano.Knot(Line(k + .1f), sag, k * .7f), pano.Knot(Line(k + .9f), sag, k * .7f), tip);
                }
                pano.Finish(new Vector3(.1f, .05f, .3f), 5.2f);
            }
        }

        // Bandeira no mastro do mirante.
        private void Banner()
        {
            var pano = Weave("Bandeira", Cloth("8b283a"), Cloth("eee4c7"));
            const int long_ = 9;
            var knots = new int[long_ + 1, 4];
            for (int i = 0; i <= long_; i++)
                for (int j = 0; j < 4; j++)
                {
                    float t = i / (float)long_;
                    knots[i, j] = pano.Knot(At(2.7f + 1.75f * t, 12.78f - .27f * j - .2f * t, 5.9f - .3f * t), t, -t * 6.5f + j * .25f);
                }
            for (int i = 0; i < long_; i++)
                for (int j = 0; j < 3; j++)
                {
                    pano.Face(j == 1 ? 1 : 0, knots[i, j], knots[i + 1, j], knots[i + 1, j + 1]);
                    pano.Face(j == 1 ? 1 : 0, knots[i, j], knots[i + 1, j + 1], knots[i, j + 1]);
                }
            pano.Finish(new Vector3(.02f, .07f, .3f), 8.5f);
        }

        // Cortinas do quarto: o vento da tempestade entra pela veneziana.
        private void Curtains()
        {
            var pano = Weave("Cortinas", Cloth("dfdcd3"), Cloth("b9b3a4"));
            const int wide = 6, tall = 7;
            for (int side = 0; side < 2; side++)
            {
                var knots = new int[wide + 1, tall + 1];
                for (int i = 0; i <= wide; i++)
                    for (int j = 0; j <= tall; j++)
                    {
                        float u = i / (float)wide, v = j / (float)tall;
                        float x = side == 0 ? Mathf.Lerp(-4.06f, -3.42f + .1f * v, u) : Mathf.Lerp(-1.54f, -2.14f - .1f * v, u);
                        float fold = i % 2 == 0 ? .045f : -.035f;
                        knots[i, j] = pano.Knot(Upstairs(x, 2.64f - 1.86f * v, 1.83f + fold * (.4f + .6f * v)), v * v * (.55f + .45f * u), u * 1.3f + side * 2.1f - v * 1.6f);
                    }
                for (int i = 0; i < wide; i++)
                    for (int j = 0; j < tall; j++)
                    {
                        pano.Face(i % 2, knots[i, j], knots[i + 1, j], knots[i + 1, j + 1]);
                        pano.Face(i % 2, knots[i, j], knots[i + 1, j + 1], knots[i, j + 1]);
                    }
            }
            pano.Finish(new Vector3(.05f, .03f, -.24f), 1.9f, new Vector3(.02f, .05f, -.26f));
        }

        private Pano Weave(string name, params Material[] inks)
        {
            var pano = new Pano(name, transform, Own(new Mesh { name = name }), inks);
            cloths.Add(pano);
            return pano;
        }

        /// <summary>Pano leve de poucos triângulos, sem vértices compartilhados para manter as facetas.</summary>
        private sealed class Pano
        {
            private readonly Mesh mesh;
            private readonly List<Vector3> rest = new List<Vector3>();
            private readonly List<Vector2> loose = new List<Vector2>();
            private readonly List<int>[] faces;
            private readonly Transform root;
            private Vector3[] now, corners;
            private int[] order;
            private Vector3 wave, lean;
            private float speed;

            internal Pano(string name, Transform parent, Mesh mesh, Material[] inks)
            {
                this.mesh = mesh;
                faces = new List<int>[inks.Length];
                for (int i = 0; i < faces.Length; i++) faces[i] = new List<int>();
                var item = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = parent.gameObject.layer };
                root = item.transform;
                root.SetParent(parent, false);
                item.GetComponent<MeshFilter>().sharedMesh = mesh;
                item.GetComponent<MeshRenderer>().sharedMaterials = inks;
            }

            internal int Knot(Vector3 at, float slack, float phase)
            {
                rest.Add(root.InverseTransformPoint(at));
                loose.Add(new Vector2(slack, phase));
                return rest.Count - 1;
            }

            // Frente e verso.
            internal void Face(int ink, int a, int b, int c) => faces[ink].AddRange(new[] { a, b, c, a, c, b });

            internal void Finish(Vector3 wave, float speed, Vector3 lean = default)
            {
                this.wave = wave;
                this.speed = speed;
                this.lean = lean;
                var all = new List<int>();
                foreach (var list in faces) all.AddRange(list);
                order = all.ToArray();
                now = new Vector3[rest.Count];
                corners = new Vector3[order.Length];
                var metres = new Vector2[order.Length];
                var tones = new Color[order.Length];
                for (int i = 0; i < order.Length; i++)
                {
                    Vector3 p = rest[order[i]];
                    metres[i] = new Vector2(p.x + p.z, p.y);
                    tones[i] = new Color(1, 1, .5f, 1);
                }
                Flutter(0);
                mesh.uv = metres;
                mesh.colors = tones;
                mesh.subMeshCount = faces.Length;
                for (int s = 0, first = 0; s < faces.Length; s++)
                {
                    var list = new int[faces[s].Count];
                    for (int i = 0; i < list.Length; i++) list[i] = first + i;
                    first += list.Length;
                    mesh.SetTriangles(list, s);
                }
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                var bounds = mesh.bounds;
                bounds.Expand(1);
                mesh.bounds = bounds;
            }

            internal void Flutter(float t)
            {
                float gust = .55f + .9f * Mathf.PerlinNoise(t * .45f, speed);
                for (int i = 0; i < now.Length; i++)
                {
                    float slack = loose[i].x * gust, phase = loose[i].y;
                    now[i] = rest[i] + lean * slack + slack * new Vector3(
                        wave.x * Mathf.Sin(t * speed * .7f + phase * 1.3f),
                        wave.y * Mathf.Sin(t * speed * 1.6f + phase * 2.1f),
                        wave.z * (.35f + .65f * Mathf.Sin(t * speed + phase)));
                }
                for (int i = 0; i < corners.Length; i++) corners[i] = now[order[i]];
                mesh.vertices = corners;
                if (mesh.subMeshCount == faces.Length && t > 0) mesh.RecalculateNormals();
            }
        }

        private void Lighthouse()
        {
            var shader = Resources.Load<Shader>("Hotel248/Facho");
            Transform Sheet(string name, Mesh mesh, Material ink)
            {
                var item = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = gameObject.layer };
                item.transform.SetParent(transform, false);
                item.transform.position = At(-9, 7.35f, 39.75f);
                item.GetComponent<MeshFilter>().sharedMesh = mesh;
                var skin = item.GetComponent<MeshRenderer>();
                skin.sharedMaterial = ink;
                skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return item.transform;
            }
            // Dois fachos opostos num plano que se vira para a câmera.
            var beams = Own(new Mesh { name = "Facho" });
            beams.vertices = new[] { new Vector3(0, -5, 0), new Vector3(0, 5, 0), new Vector3(0, 5, 58), new Vector3(0, -5, 58),
                                     new Vector3(0, -5, 0), new Vector3(0, 5, 0), new Vector3(0, 5, -58), new Vector3(0, -5, -58) };
            beams.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0),
                               new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            beams.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 };
            beam = Sheet("Facho do farol", beams, beamInk = Own(new Material(shader)));
            var disc = Own(new Mesh { name = "Clarão" });
            disc.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(-1, 1, 0), new Vector3(1, 1, 0), new Vector3(1, -1, 0) };
            disc.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            disc.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            beacon = Sheet("Clarão do farol", disc, beaconInk = Own(new Material(shader)));
            beaconInk.SetFloat("_Round", 1);
        }

        private Transform Moth()
        {
            var item = new GameObject("Mariposa", typeof(MeshFilter), typeof(MeshRenderer)) { layer = gameObject.layer };
            item.transform.SetParent(transform, false);
            if (!mothMesh)
            {
                mothMesh = Own(new Mesh { name = "Mariposa" });
                mothMesh.vertices = new[] { Vector3.zero, new Vector3(1, .1f, .7f), new Vector3(.9f, .1f, -.5f), new Vector3(-1, .1f, .7f), new Vector3(-.9f, .1f, -.5f) };
                mothMesh.triangles = new[] { 0, 1, 2, 0, 2, 1, 0, 3, 4, 0, 4, 3 };
                mothMesh.colors = new[] { Color.white, Color.white, Color.white, Color.white, Color.white };
                // Frente e verso no mesmo vértice: a média das normais daria zero.
                mothMesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up };
                mothMesh.uv = new Vector2[5];
                mothInk = Cloth("dccfae");
            }
            item.GetComponent<MeshFilter>().sharedMesh = mothMesh;
            var skin = item.GetComponent<MeshRenderer>();
            skin.sharedMaterial = mothInk;
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return item.transform;
        }

        private Mesh mothMesh;
        private Material mothInk;

        // ---- Bichos ----

        private PlayableGraph purr;
        private Transform cat;
        private Transform catHead;
        private AnimationMixerPlayable catGait;
        private AnimationClipPlayable catWalk;
        private float catWalkLength, catFled = -1;

        private void Animals(Transform set)
        {
            var body = CatWander.Figure(transform, 0, out var idle, out var walk);
            if (body)
            {
                cat = body.transform;
                cat.SetPositionAndRotation(At(-.52f, 1.12f, -4.62f), Quaternion.Euler(0, 152, 0));
                foreach (var bone in cat.GetComponentsInChildren<Transform>())
                    if (bone.name == "tripo::Head_0") catHead = bone;
                purr = PlayableGraph.Create("Gato da portaria");
                catGait = AnimationMixerPlayable.Create(purr, 2);
                purr.Connect(AnimationClipPlayable.Create(purr, idle), 0, catGait, 0);
                catWalk = AnimationClipPlayable.Create(purr, walk);
                catWalkLength = walk.length;
                purr.Connect(catWalk, 0, catGait, 1);
                catGait.SetInputWeight(0, 1);
                AnimationPlayableOutput.Create(purr, "Gato", body).SetSourcePlayable(catGait);
                purr.Play();
            }
            var bird = Resources.Load<GameObject>("Hotel248/Gaivota");
            var still = set.Find("Gaivota_pousada");
            if (!bird || !still) return;
            // Alturas das estacas e guarda-corpos impressas por hotel.py.
            // A estaca (3.91, 22) fica livre: ali a ave tapa o motor na hora do tiro.
            foreach (var (perch, heading) in new[]
                     {
                         (At(3.91f, .89f, 10.28f), 215f), (At(.09f, .89f, 8.21f), 60f), (At(3.91f, .81f, 16), 290f),
                         (At(.09f, .87f, 22), 130f), (At(.09f, .71f, 28), 20f)
                     })
                gulls.Add(new Gull(Instantiate(bird, transform).transform, Instantiate(still, transform), perch, heading, gulls.Count));
            still.gameObject.SetActive(false);
        }

        /// <summary>Gaivota encolhida na chuva. Levanta voo quando alguém chega perto.</summary>
        private sealed class Gull
        {
            private readonly Transform body, still, left, right;
            private readonly Quaternion leftRest, rightRest;
            private readonly Vector3 perch, away;
            private readonly float heading, phase, reach;
            private float flight = -1;

            internal Gull(Transform body, Transform still, Vector3 perch, float heading, int index)
            {
                this.body = body;
                this.still = still;
                this.perch = perch;
                this.heading = heading;
                phase = index * 1.7f;
                reach = 3.4f + index % 3 * .7f;
                left = body.Find("Left Wing");
                right = body.Find("Right Wing");
                leftRest = left.localRotation;
                rightRest = right.localRotation;
                body.gameObject.SetActive(false);
                away = new Vector3(perch.x > body.parent.position.x + 2 ? 4.6f : -4.2f, 2.5f + .5f * (index % 2), 3.4f - index % 3);
            }

            internal void Live(float t, float dt, Vector3 runner)
            {
                if (flight < 0 && new Vector2(runner.x - perch.x, runner.z - perch.z).magnitude < reach) flight = 0;
                if (flight < 0)
                {
                    // Pousada: vira-se de um lado para o outro e se equilibra no vento.
                    float look = Mathf.SmoothStep(-1, 1, (Mathf.PerlinNoise(t * .5f, phase) - .4f) * 5);
                    still.SetPositionAndRotation(perch, Quaternion.Euler(3 * Mathf.Sin(t * 1.6f + phase), heading + 24 * look, 0));
                    return;
                }
                if (flight == 0)
                {
                    still.gameObject.SetActive(false);
                    body.gameObject.SetActive(true);
                }
                flight += dt;
                if (flight > 7)
                {
                    body.gameObject.SetActive(false);
                    return;
                }
                float open = Mathf.Clamp01(flight * 5);
                float climb = Mathf.Min(flight, 1.5f);
                Vector3 speed = away * Mathf.Clamp01(.25f + flight * .9f);
                body.position = perch + Vector3.up * (.1f + .9f * climb * open) + away * (flight * Mathf.Clamp01(flight * .8f) * .8f);
                var facing = Quaternion.LookRotation(new Vector3(speed.x, speed.y * .35f, speed.z)) * Quaternion.Euler(-14 * Mathf.Exp(-flight), 0, 9 * Mathf.Sin(flight * 1.4f + phase));
                body.rotation = Quaternion.Slerp(Quaternion.Euler(0, heading, 0), facing, flight * 3);
                float beat = Mathf.Sin(flight * (flight < 1.6f ? 27 : 17)) * Mathf.Lerp(48, 27, flight / 2);
                left.localRotation = Quaternion.Euler(0, 0, beat + 8) * leftRest;
                right.localRotation = Quaternion.Euler(0, 0, -beat - 8) * rightRest;
            }
        }

        // O gato da portaria acompanha a correria com a cabeça e foge do balcão quando a mulher passa.
        private void LiveCat(float dt)
        {
            if (!cat) return;
            Vector3 runner = hero.transform.position;
            if (catFled < 0 && beat == Beat.Run && distance > -9.6f) catFled = 0;
            float going = 0;
            if (catFled >= 0)
            {
                catFled += dt;
                // Corre pelo balcão e salta para trás dele.
                float along = Mathf.Clamp01(catFled / .85f), leap = Mathf.Clamp01((catFled - .85f) / .42f);
                Vector3 at = Vector3.Lerp(At(-.52f, 1.12f, -4.62f), At(-1.72f, 1.12f, -5.5f), along);
                at = Vector3.Lerp(at, At(-2.5f, 0, -4.5f), leap) + Vector3.up * (.35f * Mathf.Sin(Mathf.PI * leap));
                going = along < 1 ? 1 : 0;
                float turn = Mathf.SmoothStep(152, 234, catFled / .25f);
                cat.SetPositionAndRotation(at, Quaternion.Euler(-24 * Mathf.Sin(2 * Mathf.PI * leap), Mathf.Lerp(turn, 322, leap), 0));
                if (leap >= 1) cat.gameObject.SetActive(false);
            }
            if (!cat.gameObject.activeSelf || !purr.IsValid()) return;
            catGait.SetInputWeight(0, 1 - going);
            catGait.SetInputWeight(1, going);
            catWalk.SetTime(Mathf.Repeat(catFled * 3.1f, catWalkLength));
            if (!catHead || catFled >= 0) return;
            Vector3 toward = runner + Vector3.up * 1.1f - catHead.position;
            float yaw = Mathf.Clamp(Mathf.DeltaAngle(cat.eulerAngles.y, Quaternion.LookRotation(toward).eulerAngles.y), -62, 62);
            float pitch = Mathf.Clamp(Mathf.Atan2(toward.y, new Vector2(toward.x, toward.z).magnitude) * Mathf.Rad2Deg, -20, 32);
            catHead.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(-pitch, cat.right) * catHead.rotation;
        }

        // ---- Chuva, passos e esteira ----

        private void Puddles(float dt)
        {
            if (dt <= 0) return;
            float z = beat == Beat.Board ? 24 : distance;
            if (z > 1.5f)
                for (float left = dt * 150; left > 0; left--)
                {
                    if (left < 1 && Random.value > left) break;
                    float along = Random.Range(Mathf.Max(7.4f, z - 3), Mathf.Min(29, z + 9));
                    Vector3 at = At(Random.Range(.1f, 3.9f), .02f, along);
                    for (int i = 0; i < 2; i++)
                        spray.Drop(at, new Vector3(Random.Range(-.5f, .5f), Random.Range(.7f, 1.5f), Random.Range(-.5f, .5f)), Random.Range(.008f, .017f), .17f);
                }
            var cast = new[] { hero, lara, breno, officer, partner };
            for (int a = 0; a < cast.Length; a++)
            {
                if (!cast[a].gameObject.activeSelf) continue;
                float ground = cast[a].transform.position.y;
                for (int f = 0; f < 2; f++)
                {
                    Vector3 toe = Bone(cast[a], f == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes).position;
                    float height = toe.y - ground;
                    bool down = height < (soles[a, f] ? .12f : .075f);
                    bool onPier = toe.z - origin.z > 7.2f && ground - origin.y < .1f && ground - origin.y > -.1f;
                    if (down && !soles[a, f] && onPier && cast[a].Pace > .8f)
                        spray.Splash(new Vector3(toe.x, origin.y + .02f, toe.z), .2f + .07f * cast[a].Pace, cast[a].Pace > 2.4f ? 9 : 4, false);
                    soles[a, f] = down;
                }
            }
        }

        // Espuma do hélice, que fica para trás enquanto o bote avança.
        private void Wake(float dt)
        {
            if (beat != Beat.Board || age < Launch + .15f || age > Hit + .5f) return;
            wakeDue -= dt;
            if (wakeDue > 0) return;
            wakeDue = .035f;
            float push = age < Hit ? Mathf.Clamp01((age - Launch) * 1.6f) : .35f;
            float sea = origin.y - .8f;
            Vector3 At_(float x, float z)
            {
                Vector3 p = boat.TransformPoint(x, 0, z);
                p.y = sea;
                return p;
            }
            spray.Ring(At_(Random.Range(-.2f, .2f), -2.05f), Random.Range(.7f, 1.3f) * (.5f + .5f * push), 1.5f, .75f);
            for (int s = -1; s <= 1; s += 2)
            {
                spray.Ring(At_(s * .62f, -1.3f), .55f * push + .2f, 1.1f, .5f);
                spray.Drop(At_(s * .36f, 1.3f), boat.TransformDirection(s * 1.3f, 1.2f, .3f) * push, Random.Range(.02f, .045f), .5f);
            }
            for (int i = 0; i < 4; i++)
                spray.Drop(At_(Random.Range(-.16f, .16f), -2f), boat.TransformDirection(Random.Range(-.7f, .7f), Random.Range(1f, 2.5f), Random.Range(-2.4f, -.8f)) * push,
                    Random.Range(.02f, .05f), Random.Range(.3f, .6f));
        }

        // ---- Relâmpago, farol e vento ----

        private void Strike(float delay)
        {
            sinceBolt = 0;
            rumble = delay;
        }

        private void Weather(float dt)
        {
            sinceBolt += dt;
            nextBolt -= dt;
            if (rumble > 0 && (rumble -= dt) <= 0) Sound(thunderClap);
            // Um clarão pela veneziana logo na primeira imagem, outros durante a corrida e um que mostra o hotel inteiro.
            if (beat == Beat.Room && age < .6f) nextBolt = 7;
            if (beat == Beat.Room && age > 1.62f && !revealed)
            {
                revealed = true;
                Strike(.7f);
            }
            if (beat == Beat.Run && distance > -1 && nextBolt < 0)
            {
                nextBolt = Random.Range(5.2f, 7.5f);
                Strike(Random.Range(.6f, 1.3f));
            }
            if (beat == Beat.Board)
            {
                if (age > Chase + .7f && revealed)
                {
                    revealed = false;
                    Strike(.5f);
                }
                foreach (var spill in facade) spill.enabled = age > Chase && age < Launch + .5f;
                // A gritaria acorda os hóspedes.
                Shader.SetGlobalFloat(Awake_, Mathf.Lerp(.62f, .97f, (age - Chase - .4f) / 1.9f));
            }
        }

        private void Stir(float dt)
        {
            float t = Time.time;
            foreach (var (part, reach, phase) in hanging)
            {
                float gust = .45f + 1.1f * Mathf.PerlinNoise(t * .4f, phase);
                part.localRotation = Quaternion.Euler(reach * gust * Mathf.Sin(t * 2.3f + phase), 0, reach * gust * .7f * Mathf.Sin(t * 1.9f + phase * 1.6f) + reach * .25f);
            }
            foreach (var pano in cloths) pano.Flutter(t + 1);
            foreach (var (wing, lamp, phase) in moths)
            {
                float a = t * (2.1f + .5f * Mathf.Sin(phase)) + phase;
                float r = .17f + .17f * Mathf.PerlinNoise(t * 1.7f, phase);
                wing.position = lamp + new Vector3(r * Mathf.Cos(a), .12f * Mathf.Sin(a * 2.3f + phase) + .06f, r * Mathf.Sin(a));
                wing.rotation = Quaternion.Euler(20 * Mathf.Sin(a * 3), -a * Mathf.Rad2Deg, 0);
                wing.localScale = new Vector3(.021f * (.25f + .75f * Mathf.Abs(Mathf.Sin(t * 31 + phase))), .02f, .02f);
            }
            foreach (var gull in gulls) gull.Live(t, dt, hero.transform.position);
            LiveCat(dt);
            Puddles(dt);
            Wake(dt);

            var view = session.CameraRig.ViewCamera.transform;
            Vector3 axis = Quaternion.Euler(0, t * 33, 0) * Vector3.forward;
            Vector3 eye = (view.position - beam.position).normalized;
            // O plano gira em torno do facho até mostrar a face à câmera.
            Vector3 up = Vector3.Cross(axis, eye);
            beam.rotation = Quaternion.LookRotation(axis, up.sqrMagnitude > 1e-4f ? up : Vector3.up);
            float along = Mathf.Abs(Vector3.Dot(axis, eye));
            beamInk.SetColor("_Color", new Color(1, .82f, .5f) * (.34f * Mathf.Clamp01(1.25f - along * along)));
            beacon.rotation = Quaternion.LookRotation(-eye);
            float glare = Mathf.Pow(along, 26);
            beacon.localScale = Vector3.one * (1.9f + 4.2f * glare);
            beaconInk.SetColor("_Color", new Color(1, .74f, .38f) * (.42f + 1.5f * glare));
        }
    }
}
