using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Prototype
{
    /// <summary>
    /// Água solta da abertura (248): pingos que saltam e anéis de espuma que se abrem. Serve ao remo, à esteira do
    /// motor, à proa na tempestade e à chuva no píer.
    /// </summary>
    internal sealed class SeaSpray : MonoBehaviour
    {
        private static readonly Color Foam = new Color(.80f, .91f, .97f, .9f);
        private ParticleSystem drops, rings;
        private Material dropInk, ringInk;

        internal static SeaSpray Make(Transform parent)
        {
            var spray = new GameObject("Respingos").AddComponent<SeaSpray>();
            spray.transform.SetParent(parent, false);
            spray.gameObject.layer = parent.gameObject.layer;
            var shader = Resources.Load<Shader>("Hotel248/Respingo");
            spray.drops = spray.Emitter("Pingos", spray.dropInk = new Material(shader), ParticleSystemRenderMode.Billboard, 700, 1.5f);
            spray.ringInk = new Material(shader);
            spray.ringInk.SetFloat("_Ring", 1f);
            spray.rings = spray.Emitter("Anéis", spray.ringInk, ParticleSystemRenderMode.HorizontalBillboard, 320, 0f);
            var grow = spray.rings.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, .16f, 0f, 2.4f), new Keyframe(1f, 1f, .3f, 0f)));
            var fade = spray.rings.colorOverLifetime;
            fade.enabled = true;
            var tone = new Gradient();
            // O verde conta a idade do anel para o shader.
            tone.SetKeys(new[] { new GradientColorKey(new Color(1f, 0f, 1f), 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.85f, .45f), new GradientAlphaKey(0f, 1f) });
            fade.color = tone;
            return spray;
        }

        private ParticleSystem Emitter(string label, Material ink, ParticleSystemRenderMode mode, int most, float gravity)
        {
            var system = new GameObject(label) { layer = gameObject.layer }.AddComponent<ParticleSystem>();
            system.transform.SetParent(transform, false);
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = most;
            main.gravityModifier = gravity;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = mode;
            renderer.sharedMaterial = ink;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            system.Play();
            return system;
        }

        /// <summary>Algo bate na água: pingos para cima e um anel.</summary>
        internal void Splash(Vector3 at, float power = 1f, int count = 16, bool ring = true)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 side = Random.insideUnitCircle * (1.5f * power);
                var speed = new Vector3(side.x, Random.Range(1.1f, 3.3f) * power, side.y);
                // Já espalhados ao nascer. Todos no mesmo ponto formam um borrão.
                Drop(at + speed * Random.Range(.02f, .13f), speed, Random.Range(.02f, .052f) * (.6f + .4f * power), Random.Range(.3f, .7f));
            }
            if (ring) Ring(at, 1.5f * power, .75f);
        }

        internal void Drop(Vector3 at, Vector3 speed, float size, float seconds)
        {
            drops.Emit(new ParticleSystem.EmitParams
            {
                position = at, velocity = speed, startSize = size, startLifetime = seconds, startColor = Foam, rotation = Random.Range(0f, 90f)
            }, 1);
        }

        internal void Ring(Vector3 at, float size, float seconds, float alpha = .8f)
        {
            rings.Emit(new ParticleSystem.EmitParams
            {
                position = at, velocity = Vector3.zero, startSize = size, startLifetime = seconds,
                startColor = new Color(1f, 1f, Random.value, alpha), rotation = 0f
            }, 1);
        }

        private void LateUpdate()
        {
            // Espuma não brilha: acompanha a luz da noite e os relâmpagos.
            Color light = RenderSettings.ambientSkyColor * 2.1f + RenderSettings.sun.color * (RenderSettings.sun.intensity * .4f);
            light = Color.Lerp(light, Color.white * light.maxColorComponent, .45f);
            light = new Color(Mathf.Clamp01(light.r), Mathf.Clamp01(light.g), Mathf.Clamp01(light.b), 1f);
            dropInk.SetColor("_Light", light);
            ringInk.SetColor("_Light", light);
        }

        private void OnDestroy()
        {
            Destroy(dropInk);
            Destroy(ringInk);
        }
    }
}
