using System.Collections.Generic;
using Freyja.Audio;
using UnityEngine;

namespace Freyja.Prototype
{
    internal sealed partial class HotelEscape
    {
        private readonly List<Object> temporary = new List<Object>();
        private Material glint;
        private readonly List<(Transform hull, Vector3 pivot)> fishingBoats = new List<(Transform, Vector3)>();
        private Light halo, flare;
        private readonly Transform[] sparks = new Transform[17];
        private AudioClip knock, motor, foot, gunshot, impact;
        private AudioSource audioFx;

        private T Own<T>(T obj) where T : Object
        {
            temporary.Add(obj);
            return obj;
        }

        private void OnDestroy()
        {
            police?.Dispose();
            if (purr.IsValid()) purr.Destroy();
            ReleaseTrace();
            foreach (var obj in temporary) Destroy(obj);
        }

        private void Sound(AudioClip clip)
        {
            if (clip) audioFx.PlayOneShot(clip, FreyjaAudio.EffectsVolume * (clip == foot ? .28f : .78f));
        }

        private Light Lamp(Vector3 position, Color color, float range, float intensity)
        {
            var lamp = new GameObject("Luz").AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            lamp.transform.position = position;
            lamp.color = color;
            lamp.range = range;
            lamp.intensity = intensity * .22f;
            lamp.renderMode = LightRenderMode.ForcePixel;
            if (color.r > color.b) lamps.Add((lamp, lamp.intensity));
            return lamp;
        }

        private void Haunt(Transform root)
        {
            foreach (var part in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = part.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var original = mats[i];
                    if (!original) continue;
                    var mat = Own(new Material(Resources.Load<Shader>("Hotel248/Aparicao")));
                    if (original.HasProperty("_MainTex")) mat.mainTexture = original.GetTexture("_MainTex");
                    if (original.HasProperty("_Color")) mat.color = original.color;
                    mats[i] = mat;
                }
                part.sharedMaterials = mats;
                haunted.Add(part);
            }
        }

        private void DressSet(Transform set, ParticleSystem rain)
        {
            var amber = new Color(1, .69f, .38f);
            var blue = new Color(.23f, .7f, 1);
            var gap = Lamp(Upstairs(2.3f, .56f, 1.1f), amber, 3.65f, 4.5f);
            gap.shadows = LightShadows.Hard;
            gap.shadowStrength = .94f;
            Lamp(Upstairs(-1.52f, 1.04f, 1.38f), amber, 5, 4);
            Lamp(Upstairs(-3.52f, 1.62f, 1.33f), blue, 4, 1.45f);
            foreach (float z in new[] { -31f, -23 }) Lamp(At(.71f, 6.1f, z), amber, 5, 3.5f);
            foreach (float z in new[] { -34f, -27, -19 }) Lamp(At(3.29f, 6.1f, z), amber, 5, 3.5f);
            Lamp(At(.71f, 5.05f, -15), amber, 5.6f, 4);
            Lamp(At(3.29f, 3.05f, -11), amber, 5.6f, 4);
            Lamp(At(1.9f, 4.1f, -7.3f), amber, 7.4f, 6);
            Lamp(At(-.41f, 1.48f, -5.82f), amber, 4.6f, 3);
            Lamp(At(3.26f, 2.1f, -3.15f), amber, 5, 3.5f);
            foreach (float z in new[] { 1f, 5.2f }) Lamp(At(.71f, 2.1f, z), amber, 5, 3.6f);
            foreach (float z in new[] { 12f, 19, 26 }) Lamp(At(.52f, 2.27f, z), amber, 6.4f, 4);
            Lamp(At(3.52f, 2.27f, 15.5f), amber, 6, 3);
            Lamp(At(5.3f, 1.9f, 26), amber, 5, 2);
            Lamp(At(-2.15f, 2.55f, 7.88f), amber, 6, 4);
            Lamp(At(4.94f, 2.55f, -3.6f), amber, 6, 4);
            Lamp(At(5.13f, 4.8f, 6.3f), amber, 7, 3);
            Lamp(At(-1.08f, 1.82f, 13.4f), amber, 5, 4);
            Lamp(At(5.35f, 2.54f, 19.3f), amber, 5, 2.8f);
            Lamp(At(-2.62f, 2.4f, 24.32f), blue, 6.3f, 3.1f);
            halo = Lamp(origin, blue, 4.5f, 0);
            flare = Lamp(origin, amber, 4, 0);
            lamps.RemoveAt(lamps.Count - 1);
            Lamp(Upstairs(-.36f, 1.9f, -.77f), blue, 2.7f, 1.2f);
            Shader.SetGlobalVector("_HotelOrigin", origin);
            Shader.SetGlobalFloat(Awake_, .62f);
            var converted = new Dictionary<Material, Material>();
            foreach (var r in set.GetComponentsInChildren<Renderer>())
            {
                if (r.name.StartsWith("Traineira_"))
                {
                    var pivot = r.bounds.center;
                    pivot.y = origin.y - .85f;
                    fishingBoats.Add((r.transform, pivot - origin));
                }
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (!converted.TryGetValue(m, out var copy))
                    {
                        copy = Finish(m);
                        converted.Add(m, copy);
                    }
                    mats[i] = copy;
                }
                r.sharedMaterials = mats;
            }
            Haunt(woman.transform);
            CreateMist();
            Haunt(cape);
            cape.gameObject.SetActive(false);
            var water = Own(new Material(Resources.Load<Shader>("Hotel248/Enseada")));
            water.SetVector("_Origin", origin);
            var surface = new GameObject("Mar do continente");
            surface.transform.SetParent(transform, false);
            surface.transform.localPosition = new Vector3(0, -.85f, 20);
            surface.AddComponent<MeshFilter>().sharedMesh = Own(OpeningSequence.BuildSea(130, 144));
            var sheet = surface.AddComponent<MeshRenderer>();
            sheet.sharedMaterial = water;
            sheet.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var reflection = GameObject.CreatePrimitive(PrimitiveType.Quad);
            reflection.GetComponent<Collider>().enabled = false;
            reflection.transform.SetParent(transform, false);
            reflection.transform.localRotation = Quaternion.Euler(90, 0, 0);
            reflection.transform.localScale = new Vector3(2, 5, 1);
            glint = Own(new Material(Resources.Load<Shader>("Hotel248/Mare")));
            reflection.GetComponent<Renderer>().sharedMaterial = glint;
            sheen = reflection.transform;
            var drops = Instantiate(rain, transform);
            drops.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            drops.transform.position = At(7, 15, 23);
            var shape = drops.shape;
            shape.scale = new Vector3(32, 1, 28);
            var main = drops.main;
            main.startSize = .015f;
            main.startColor = new Color(.69f, .82f, 1, .33f);
            drops.gameObject.SetActive(true);
            drops.Play();
            BuildRope();
            var hot = Own(new Material(scenery));
            hot.SetColor("_Glow", amber * 2.8f);
            for (int i = 0; i < sparks.Length; i++)
            {
                var spark = GameObject.CreatePrimitive(PrimitiveType.Cube);
                spark.GetComponent<Collider>().enabled = false;
                spark.GetComponent<Renderer>().sharedMaterial = hot;
                spark.transform.SetParent(transform, false);
                sparks[i] = spark.transform;
            }
            audioFx = gameObject.AddComponent<AudioSource>();
            AudioClip Load(string name) => Resources.Load<AudioClip>("Hotel248/" + name);
            knock = Load("Batida");
            foot = Load("Passo");
            gunshot = Load("Disparo");
            motor = Load("Arranque");
            impact = Load("Impacto");
            Liven(set);
        }

        private Transform sheen;

        private float sink, sinkRate, heel, heelRate, trim;

        // Alguém caiu no bote: ele afunda, aderna e se recompõe.
        private void Thud(float weight)
        {
            sinkRate -= .62f * weight;
            heelRate -= 46 * weight;
            for (int side = -1; side <= 1; side += 2)
                for (int i = -1; i <= 1; i++)
                {
                    Vector3 at = boat.TransformPoint(side * .82f, 0, i * .8f);
                    at.y = origin.y - .8f;
                    spray.Splash(at, .5f * weight, 7);
                }
        }

        private void FloatBoat(Vector3 castOff, float dt)
        {
            for (float left = Mathf.Min(dt, .1f); left > 0; left -= .01f)
            {
                float h = Mathf.Min(left, .01f);
                sinkRate += (-sink * 58 - sinkRate * 5.2f) * h;
                sink += sinkRate * h;
                heelRate += (-heel * 44 - heelRate * 3.6f) * h;
                heel += heelRate * h;
            }
            float t = Time.time;
            boat.SetPositionAndRotation(At(5.54f, -.76f + .028f * Mathf.Sin(t * 1.7f) + .012f * Mathf.Sin(t * 2.9f) + sink, 27) + castOff,
                Quaternion.Euler(trim + .9f * Mathf.Sin(t * 1.3f), 0, 1.7f * Mathf.Sin(t * 1.9f) + heel));
        }

        private void LateUpdate()
        {
            for (int i = 0; i < fishingBoats.Count; i++)
            {
                var (hull, pivot) = fishingBoats[i];
                float swell = Time.time * 1.73f + i * 2.47f;
                Quaternion lean = Quaternion.Euler(.8f * Mathf.Cos(swell), 0, 2.3f * Mathf.Sin(swell));
                // As malhas compartilham a origem do cais. Girar cada uma em torno da própria quilha.
                hull.localRotation = lean;
                hull.localPosition = pivot - lean * pivot + Vector3.up * (.057f * Mathf.Sin(swell * 1.17f));
            }
            Pose(Time.deltaTime);
            var pos = woman.transform.position;
            halo.transform.position = pos + Vector3.up;
            halo.intensity = woman.gameObject.activeSelf ? 1.12f + bob * .18f : 0;
            UpdateMist(pos);
            Stir(Time.deltaTime);
            ShineLamps();
            TraceWoman();
            float localZ = pos.z - origin.z;
            // Não desenhar uma mancha plana flutuando acima da escada.
            sheen.gameObject.SetActive(localZ <= Top || localZ >= Bottom);
            sheen.position = new Vector3(pos.x, origin.y + Floor(localZ) + .045f, pos.z);
            glint.SetVector("_Guia", new Vector4(pos.x, pos.y, pos.z, halo.intensity / 3));
            float t = beat == Beat.Board ? age : -1;
            PoseRope(t, ropeNear, ropeFar, Time.deltaTime);
            float burst = t < Hit ? t - Shot : t - Hit;
            Vector3 at = t < Hit ? gun.TransformPoint(0, .065f, .19f) : engine.Vent;
            flare.transform.position = at;
            flare.intensity = burst < 0 ? 0 : 4.5f * Mathf.Clamp01(1 - burst * 6);
            for (int i = 0; i < sparks.Length; i++)
            {
                var s = sparks[i];
                bool lit = burst >= 0 && burst < (t < Hit ? .12f : .24f + i * .016f);
                s.gameObject.SetActive(lit);
                if (!lit) continue;
                var v = new Vector3(Mathf.Sin(i * 7.2f), .65f + .081f * i, Mathf.Cos(i * 7.2f)) * 1.7f;
                if (t < Hit) v = gun.forward * 2.7f + v * .32f;
                s.position = at + v * burst + Physics.gravity * (.5f * burst * burst);
                s.rotation = Quaternion.LookRotation(v + Physics.gravity * burst);
                s.localScale = new Vector3(.014f, .014f, .13f);
            }
        }
    }
}
