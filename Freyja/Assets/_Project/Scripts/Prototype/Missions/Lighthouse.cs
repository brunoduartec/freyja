using System.Collections;
using System.Collections.Generic;
using Freyja.Environment;
using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// O farol aceso à noite, com o facho girando sobre a ilha e o mar, e a alavanca que liga e desliga. Quem apaga à
    /// noite deixa o farol apagado até alguém acender; aceso de dia, ele volta ao relógio quando escurece.
    /// </summary>
    public sealed class Lighthouse : CampaignMission
    {
        private const float FullBeacon = 2.4f, TurnsPerMinute = 4f, Reach = 46f, Dip = 7f, LampDip = 19f, LampPower = 3.4f;
        private const int Sides = 12, MineLayer = 11;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color BeamColor = new Color(1.9f, 1.2f, .58f), Warm = new Color(1f, .78f, .46f);

        private VillageNightLights lights;
        private Light beacon, lamp;
        private Transform tower, lever, head;
        private Quaternion leverRest;
        private Renderer beam;
        private MaterialPropertyBlock paint;
        private Mesh cone;
        private Material ink;
        private Texture2D fade;
        private BuildingReveal room;
        private bool dark, kept, swinging, warned;

        private bool Lit => beacon != null && beacon.enabled && beacon.intensity > FullBeacon * .15f;

        protected override void Prepare()
        {
            Transform lens = Board.Locate("Luz da lente"), old = Board.Locate("Facho");
            tower = Board.Locate("Farol_Lente");
            if (lens == null || old == null || tower == null) return;
            beacon = lens.GetComponent<Light>();
            lights = lens.GetComponentInParent<VillageNightLights>();
            room = lens.GetComponentInParent<BuildingReveal>();
            if (beacon == null || lights == null) return;

            BuildBeam(lens, old.GetComponent<Renderer>());

            // Na sala do vigia, encostada na parede de frente para a câmera, longe da porta e da escada.
            Transform floor = lens.parent;
            Vector3 place = floor.position + new Vector3(-.8f, 0f, -1.5f);
            float turn = Quaternion.LookRotation(new Vector3(.45f, 0f, .9f)).eulerAngles.y;
            GameObject stand = Put("Alavanca_Base", place, turn, floor);
            stand.AddComponent<BoxCollider>();
            lever = Put("Alavanca_Haste", place + Vector3.up * .34f, turn, floor).transform;
            leverRest = lever.rotation;
            lever.rotation = Posed(Lit);
            Spot(place + Vector3.up * .8f, 1.7f, Label, Pull, reaching: true).Thing = () => lever;
            // Lá em cima, direto na lente.
            Spot(lens.position, 2f, Label, Pull, reaching: true).Thing = () => tower;
        }

        private string Label() => swinging ? null : Lit ? "Apagar o farol" : "Acender o farol";

        private Quaternion Posed(bool on) => leverRest * Quaternion.Euler(0f, 0f, on ? -34f : 34f);

        private void Pull()
        {
            bool on = !Lit;
            bool night = lights.ClockLights(beacon);
            dark = !on && night;
            kept = on && !night;
            Apply();
            MissionBoard.Sound("Alavanca");
            MissionBoard.Sound("Lampiao_Acender", on ? .8f : .4f);
            if (on) MissionBurst.Sparks(beacon.transform.position, 12);
            StartCoroutine(Throw(on));
            Dialogue.Announce(on ? night ? "A lente se enche de luz. O facho sai varrendo o mar." : "O farol acende em pleno dia. Quando escurecer, ele já está pronto."
                : night ? "O farol se apaga. O mar some no escuro." : "O farol se apaga. À noite ele acende de novo.");
            if (on || !night || warned || Scenes.Party == null || !Scenes.Party.CanTalk(CompanionHints.Lara, Player.position, 14f)) return;
            warned = true;
            Scenes.Voice.Say(CompanionHints.Lara, "Nilo, tem barco lá fora. Não deixa isso apagado muito tempo.");
        }

        // As partes sem luz própria (lente e vidros) são as únicas de fonte nula no prefab do farol.
        private void Apply()
        {
            bool? state = dark ? false : kept ? true : null;
            lights.Force(beacon, state);
            lights.Force(null, state);
        }

        private IEnumerator Throw(bool on)
        {
            swinging = true;
            Quaternion from = lever.rotation, to = Posed(on);
            for (float t = 0f; t < 1f; t += Time.deltaTime * 3.2f)
            {
                lever.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            lever.rotation = to;
            swinging = false;
        }

        internal override void Capture(SavedPage page)
        {
            page.Write("apagado", dark);
            page.Write("aceso", kept);
        }

        internal override void Restore(SavedPage page)
        {
            if (lever == null) return;
            dark = page.Is("apagado");
            kept = page.Is("aceso");
            Apply();
        }

        private void LateUpdate()
        {
            if (lever == null || beam == null) return;
            if (kept && lights.ClockLights(beacon))
            {
                kept = false;
                Apply();
            }
            if (!swinging) lever.rotation = Posed(Lit);

            float amount = beacon.enabled ? Mathf.Clamp01(beacon.intensity / FullBeacon) : 0f;
            beam.enabled = lamp.enabled = amount > .01f;
            if (!beam.enabled) return;
            head.rotation = Quaternion.Euler(0f, Time.time * TurnsPerMinute * 6f % 360f, 0f);
            // Ao lado da lente o facho cobriria a sala inteira.
            bool near = room != null && room.ContainsPoint(Player.position);
            paint.SetColor(EmissionId, BeamColor * (amount * (near ? .3f : 1f)));
            beam.SetPropertyBlock(paint);
            lamp.intensity = LampPower * amount;
        }

        // Um facho comprido e uma luz que passa pelo chão, no lugar do facho curto e parado do prefab.
        private void BuildBeam(Transform lens, Renderer old)
        {
            old.forceRenderingOff = true;
            head = new GameObject("Facho giratório").transform;
            head.SetParent(lens, false);

            fade = new Texture2D(64, 1, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int i = 0; i < 64; i++)
            {
                float far = i / 63f, light = Mathf.Pow(1f - far, 1.4f) * .36f * Mathf.SmoothStep(0f, 1f, far * 14f);
                fade.SetPixel(i, 0, new Color(light, light, light));
            }
            fade.Apply();
            ink = new Material(old.sharedMaterial) { hideFlags = HideFlags.DontSave, mainTexture = fade };
            cone = Cone();
            var body = new GameObject("Facho", typeof(MeshFilter), typeof(MeshRenderer));
            body.transform.SetParent(head, false);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, -Dip);
            body.GetComponent<MeshFilter>().sharedMesh = cone;
            beam = body.GetComponent<MeshRenderer>();
            beam.sharedMaterial = ink;
            beam.shadowCastingMode = ShadowCastingMode.Off;
            beam.receiveShadows = false;
            beam.enabled = false;
            paint = new MaterialPropertyBlock();

            lamp = new GameObject("Luz do facho").AddComponent<Light>();
            lamp.transform.SetParent(head, false);
            lamp.transform.localRotation = Quaternion.Euler(LampDip, 90f, 0f);
            lamp.type = LightType.Spot;
            lamp.color = Warm;
            lamp.range = 95f;
            lamp.spotAngle = 30f;
            lamp.shadows = LightShadows.None;
            lamp.renderMode = LightRenderMode.ForcePixel;
            lamp.cullingMask = ~(1 << MineLayer);
            lamp.enabled = false;
        }

        // Ao longo de +x, com as duas faces: o sombreador descarta as de trás.
        private static Mesh Cone()
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var faces = new List<int>();
            for (int i = 0; i <= Sides; i++)
            {
                float angle = Mathf.PI * 2f * i / Sides;
                var way = new Vector3(0f, Mathf.Cos(angle), Mathf.Sin(angle));
                points.Add(new Vector3(.3f, 0f, 0f) + way * .3f);
                points.Add(new Vector3(Reach, 0f, 0f) + way * 4.2f);
                uvs.Add(new Vector2(0f, .5f));
                uvs.Add(new Vector2(1f, .5f));
                normals.Add(way);
                normals.Add(way);
                if (i == Sides) continue;
                int k = i * 2;
                faces.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3, k, k + 2, k + 1, k + 2, k + 3, k + 1 });
            }
            var mesh = new Mesh { name = "Facho giratório", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDestroy()
        {
            if (cone != null) Destroy(cone);
            if (ink != null) Destroy(ink);
            if (fade != null) Destroy(fade);
        }
    }
}
