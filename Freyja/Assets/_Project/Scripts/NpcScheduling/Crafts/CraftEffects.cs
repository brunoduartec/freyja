using System;
using System.Collections.Generic;
using Freyja.Prototype;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Freyja.NpcScheduling.Unity
{
    /// <summary>
    /// Farinha, faísca, poeira e outros efeitos dos ofícios (spec 245). Um só sistema de partículas por tipo atende a
    /// ilha inteira, e nada sai quando Nilo está longe.
    /// </summary>
    internal static class CraftEffects
    {
        private const float SeenFrom = 18f;

        private sealed class Kind
        {
            public Color First, Second;
            public Vector2 Size, Life, Speed;
            // Abertura do jorro em graus, a partir da direção.
            public float Spread, Gravity, Drag, Growth, Lit = 1f;
            // Direção na frente do morador.
            public Vector3 Way = Vector3.up;
            public ParticleSystem System;
        }

        private static readonly Dictionary<string, Kind> Kinds = new Dictionary<string, Kind>(StringComparer.Ordinal)
        {
            ["farinha"] = new Kind { First = Hex(0xF5EBD8, .55f), Second = Hex(0xE6D5B8, .4f), Size = new Vector2(.03f, .07f), Life = new Vector2(.5f, 1.1f), Speed = new Vector2(.2f, .7f), Spread = 75f, Gravity = .06f, Drag = 2.4f, Growth = 2.1f },
            ["poeira"] = new Kind { First = Hex(0xC9B08A, .5f), Second = Hex(0xA98E6A, .4f), Size = new Vector2(.04f, .09f), Life = new Vector2(.5f, 1.1f), Speed = new Vector2(.25f, .8f), Spread = 85f, Gravity = .03f, Drag = 2.2f, Growth = 2.2f },
            ["giz"] = new Kind { First = Hex(0xF4F1E6, .7f), Second = Hex(0xDAD7CC, .5f), Size = new Vector2(.008f, .02f), Life = new Vector2(.5f, 1f), Speed = new Vector2(.05f, .25f), Spread = 60f, Gravity = .12f, Drag = 2f, Growth = 1.4f, Way = new Vector3(0f, -.4f, -1f) },
            ["faisca"] = new Kind { First = Hex(0xFFD27A, 1f), Second = Hex(0xFF8A2A, 1f), Size = new Vector2(.008f, .018f), Life = new Vector2(.15f, .4f), Speed = new Vector2(1f, 2.6f), Spread = 65f, Gravity = 1f, Growth = .3f, Lit = 0f },
            ["fumaca"] = new Kind { First = Hex(0x8C857C, .35f), Second = Hex(0x6E6861, .3f), Size = new Vector2(.05f, .1f), Life = new Vector2(.9f, 1.6f), Speed = new Vector2(.2f, .5f), Spread = 25f, Gravity = -.03f, Drag = 1f, Growth = 2.4f },
            ["vapor"] = new Kind { First = Hex(0xFFFFFF, .22f), Second = Hex(0xEDE8E0, .16f), Size = new Vector2(.05f, .1f), Life = new Vector2(1.1f, 2f), Speed = new Vector2(.18f, .4f), Spread = 18f, Gravity = -.015f, Drag = .6f, Growth = 2.6f },
            ["cavaco"] = new Kind { First = Hex(0xE8C48A, 1f), Second = Hex(0xCF9E5E, 1f), Size = new Vector2(.014f, .034f), Life = new Vector2(.6f, 1.1f), Speed = new Vector2(.6f, 1.4f), Spread = 40f, Gravity = .9f, Growth = 1f, Way = new Vector3(-.3f, 1f, .5f) },
            ["gota"] = new Kind { First = Hex(0xBFE3EE, .9f), Second = Hex(0x7FB9D0, .8f), Size = new Vector2(.01f, .022f), Life = new Vector2(.25f, .5f), Speed = new Vector2(.4f, 1.1f), Spread = 70f, Gravity = 1f, Growth = .8f },
            ["respingo"] = new Kind { First = Hex(0xE6F6FA, .9f), Second = Hex(0x9CCBDC, .8f), Size = new Vector2(.02f, .05f), Life = new Vector2(.35f, .7f), Speed = new Vector2(.8f, 1.8f), Spread = 40f, Gravity = 1f, Growth = 1f },
            ["escama"] = new Kind { First = Hex(0xE4ECEF, 1f), Second = Hex(0x9FB4BD, 1f), Size = new Vector2(.007f, .015f), Life = new Vector2(.35f, .7f), Speed = new Vector2(.5f, 1.3f), Spread = 60f, Gravity = 1f, Growth = 1f },
            ["palha"] = new Kind { First = Hex(0xE3C36A, 1f), Second = Hex(0xBD973F, 1f), Size = new Vector2(.012f, .028f), Life = new Vector2(.7f, 1.4f), Speed = new Vector2(.3f, .8f), Spread = 75f, Gravity = .3f, Drag = 1.6f, Growth = 1f },
            ["terra"] = new Kind { First = Hex(0x6B4A30, 1f), Second = Hex(0x4C3422, 1f), Size = new Vector2(.012f, .035f), Life = new Vector2(.4f, .8f), Speed = new Vector2(.7f, 1.7f), Spread = 45f, Gravity = 1f, Growth = 1f, Way = new Vector3(0f, 1f, -.35f) },
        };

        private static Material lit, glowing;
        private static CaisPlayerController player;
        private static Light flash;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget()
        {
            foreach (Kind kind in Kinds.Values) kind.System = null;
            lit = glowing = null;
            player = null;
            flash = null;
        }

        internal static bool Knows(string effect) => effect == "clarao" || Kinds.ContainsKey(effect);

        internal static void Emit(string effect, Vector3 position, Quaternion facing, int count)
        {
            if (!player) player = UnityEngine.Object.FindFirstObjectByType<CaisPlayerController>();
            if (!player || (player.transform.position - position).sqrMagnitude > SeenFrom * SeenFrom) return;
            if (effect == "clarao")
            {
                Flash(position);
                return;
            }
            if (!Kinds.TryGetValue(effect, out Kind kind)) return;
            if (!kind.System) kind.System = Create(effect, kind);
            if (!kind.System) return;
            Quaternion way = Quaternion.LookRotation(facing * kind.Way);
            for (int i = 0; i < count; i++)
            {
                Vector2 off = Random.insideUnitCircle * Mathf.Tan(Mathf.Min(kind.Spread, 80f) * Mathf.Deg2Rad);
                var particle = new ParticleSystem.EmitParams
                {
                    position = position + Random.insideUnitSphere * .025f,
                    velocity = way * new Vector3(off.x, off.y, 1f).normalized * Random.Range(kind.Speed.x, kind.Speed.y),
                    startLifetime = Random.Range(kind.Life.x, kind.Life.y),
                    startSize = Random.Range(kind.Size.x, kind.Size.y),
                    startColor = Color.Lerp(kind.First, kind.Second, Random.value)
                };
                kind.System.Emit(particle, 1);
            }
        }

        private static ParticleSystem Create(string name, Kind kind)
        {
            Material material = kind.Lit > 0f ? lit ? lit : lit = NewMaterial(1f) : glowing ? glowing : glowing = NewMaterial(0f);
            if (!material) return null;
            var system = new GameObject("Efeito de ofício — " + name).AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = kind.Gravity;
            main.maxParticles = 160;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            if (kind.Drag > 0f)
            {
                ParticleSystem.LimitVelocityOverLifetimeModule drag = system.limitVelocityOverLifetime;
                drag.enabled = true;
                drag.limit = 100f;
                drag.drag = kind.Drag;
            }
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, kind.Growth));
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.85f, .55f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            system.Play();
            return system;
        }

        private static Material NewMaterial(float shaded)
        {
            var shader = Resources.Load<Shader>("Oficios/CraftParticle");
            if (!shader)
            {
                Debug.LogError("Sombreador dos efeitos ausente: Resources/Oficios/CraftParticle.shader");
                return null;
            }
            var material = new Material(shader) { name = "Efeitos de ofício" };
            material.SetFloat("_Lit", shaded);
            return material;
        }

        private static void Flash(Vector3 position)
        {
            if (!flash)
            {
                flash = new GameObject("Efeito de ofício — clarão").AddComponent<Light>();
                flash.type = LightType.Point;
                flash.range = 4f;
                flash.color = new Color(1f, .74f, .38f);
                flash.gameObject.AddComponent<CraftFlash>();
            }
            flash.transform.position = position;
            flash.GetComponent<CraftFlash>().Strike();
        }

        private static Color Hex(int rgb, float alpha) =>
            new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, alpha);
    }

    /// <summary>Clarão de um lampião que falha: dois lampejos curtos.</summary>
    internal sealed class CraftFlash : MonoBehaviour
    {
        private const float Seconds = .34f, Peak = 1.6f;
        private Light source;
        private float age = Seconds;

        internal void Strike()
        {
            age = 0f;
            enabled = true;
        }

        private void Awake() => source = GetComponent<Light>();

        private void Update()
        {
            age += Time.deltaTime;
            bool on = age < .08f || age > .15f && age < Seconds;
            source.intensity = on ? Peak * (1f - age / Seconds) : 0f;
            source.enabled = age < Seconds;
            if (age >= Seconds) enabled = false;
        }
    }
}
