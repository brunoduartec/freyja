using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Prototype
{
    internal sealed partial class HotelEscape
    {
        private Material mist;
        private ParticleSystem veil, wake;
        private Transform face;
        private float trailRemainder;

        private void CreateMist()
        {
            mist = Own(new Material(Resources.Load<Shader>("Hotel248/FumacaAzul")));
            face = Bone(woman, HumanBodyBones.Head);
            veil = Wisps("Fumaça do xale", true);
            wake = Wisps("Rastro azul", false);
        }

        // Uma camada acompanha o corpo. A outra permanece no lugar e se desfaz atrás dela.
        private ParticleSystem Wisps(string label, bool attached)
        {
            var system = new GameObject(label).AddComponent<ParticleSystem>();
            system.transform.SetParent(transform, false);
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.simulationSpace = attached ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
            main.maxParticles = attached ? 52 : 30;
            main.startLifetime = attached ? new ParticleSystem.MinMaxCurve(.85f, 1.57f) : new ParticleSystem.MinMaxCurve(.42f, .82f);
            main.startSize = new ParticleSystem.MinMaxCurve(.38f, .79f);
            main.startSpeed = 0;
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            var emission = system.emission;
            emission.rateOverTime = attached ? 33 : 0;
            emission.rateOverDistance = 0;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = attached ? .44f : .3f;
            shape.radiusThickness = .23f;
            shape.rotation = new Vector3(90, 0, 0);
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.y = attached ? 1.28f : .62f;
            velocity.orbitalY = attached ? 1.35f : .52f;
            velocity.radial = .084f;
            var rotation = system.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .68f, 1, 1.55f));
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.43f, .21f),
                    new GradientAlphaKey(.26f, .63f), new GradientAlphaKey(0, 1) });
            var color = system.colorOverLifetime;
            color.enabled = true;
            color.color = fade;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mist;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        private void UpdateMist(Vector3 pos)
        {
            if (!woman.gameObject.activeSelf)
            {
                if (veil.isEmitting) veil.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                if (wake.isEmitting) wake.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                return;
            }
            mist.SetVector("_Face", face.position + Vector3.up * .08f);
            veil.transform.position = pos + Vector3.up * .15f;
            Vector3 lower = pos + Vector3.up * .39f;
            if (!veil.isPlaying)
            {
                wake.transform.position = lower;
                veil.Simulate(1.6f, false, true);
                veil.Play(false);
                wake.Play(false);
                return;
            }

            // O palco inteiro está parado. Emitir pela distância da guia, já atualizada neste quadro.
            float moved = Vector3.Distance(lower, wake.transform.position);
            wake.transform.position = lower;
            trailRemainder += Mathf.Min(moved, .6f) * 7;
            int count = Mathf.FloorToInt(trailRemainder);
            if (count > 0)
            {
                wake.Emit(count);
                trailRemainder -= count;
            }
        }
    }
}
