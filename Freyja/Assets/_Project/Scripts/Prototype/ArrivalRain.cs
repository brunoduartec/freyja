using Freyja.Audio;
using Freyja.Environment;
using UnityEngine;

namespace Freyja.Prototype
{
    // Só existe do clarão até o controle voltar a Nilo, quando a HeavyRain assume (spec 245), ou até a subida do largo. A iluminação-base é recalculada
    // pelo CoastalDayNight a cada Update, mesmo com a hora parada.
    [DefaultExecutionOrder(400)]
    internal sealed class ArrivalRain : MonoBehaviour
    {
        private const float DrySeconds = 6f;
        private CaisCameraRig rig;
        private Transform player;
        private ParticleSystem drops;
        private AudioSource rain;
        private Material wet;
        private Light amber;
        private WetGround ground;
        private float strength = 1;
        private float outdoorSeconds;
        private bool clearing, yielding;
        // Tábuas molhadas e reflexo do lampião.
        private float shine = 1;
        internal float SoundLevel { get; set; } = 1;

        internal void Begin(CaisCameraRig cameraRig, ParticleSystem source, Vector3 origin, float height, AudioClip fallback)
        {
            rig = cameraRig;
            ground = WetGround.Shared();
            ground.Settle(true); // já chovia antes de o bote chegar
            drops = Instantiate(source, transform);
            drops.name = "Chuva de chegada";
            drops.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = drops.main;
            main.startColor = new Color(.7f, .84f, 1f, .35f);
            main.startSize = .014f;
            main.startLifetime = 1.3f;
            main.maxParticles = 5200;
            var shape = drops.shape;
            shape.scale = new Vector3(32, 1, 32);
            var renderer = drops.GetComponent<ParticleSystemRenderer>();
            renderer.velocityScale = .026f;
            drops.transform.position = origin + new Vector3(5, 15, 3);
            drops.Simulate(1.25f, true, true);
            drops.Play();
            rain = gameObject.AddComponent<AudioSource>();
            rain.clip = FreyjaAudio.Clip("Tempestade") ?? fallback;
            rain.volume = .22f * FreyjaAudio.AmbientVolume;
            rain.loop = true;
            if (rain.clip != null) rain.Play();

            // Filme de água sobre o trecho descoberto do píer.
            Vector3 edge = new Vector3(origin.x + 1.2f, height, origin.z + .2f);
            var deck = GameObject.CreatePrimitive(PrimitiveType.Quad);
            deck.name = "Tábuas molhadas";
            deck.GetComponent<Collider>().enabled = false;
            deck.transform.SetParent(transform, false);
            deck.transform.SetPositionAndRotation(edge + new Vector3(.90f, .012f, 1.8f), Quaternion.Euler(90, 0, 0));
            deck.transform.localScale = new Vector3(1.79f, 9, 1);
            wet = new Material(Resources.Load<Shader>("PierRain"));
            deck.GetComponent<Renderer>().sharedMaterial = wet;
            amber = new GameObject("Reflexo do lampião").AddComponent<Light>();
            amber.transform.SetParent(transform, false);
            amber.transform.position = edge + new Vector3(1.7f, 1.75f, 2.2f);
            amber.range = 5.8f;
            amber.color = new Color(1, .59f, .26f);
        }

        internal void ClearAtLargo(Transform target)
        {
            player = target;
            clearing = true;
        }

        /// <summary>A chuva forte assume: esta some enquanto a outra engrossa. O píer fica molhado até a chuva passar.</summary>
        internal void YieldToStorm() => yielding = true;

        private void LateUpdate()
        {
            if (rig == null || drops == null) return;
            if (yielding)
            {
                strength = Mathf.MoveTowards(strength, 0, Time.deltaTime / HeavyRain.FadeSeconds);
                shine = Mathf.MoveTowards(shine, IslandWeather.Raining ? 1 : 0, Time.deltaTime / DrySeconds);
                if (shine <= 0) { Destroy(gameObject); return; }
            }
            else if (clearing)
            {
                float toSquare = player == null ? 0 : Vector3.Distance(player.position, FirstMissionGuide.Square);
                if (rig.OccupiedBuilding == null) outdoorSeconds += Time.deltaTime;
                float fade = Mathf.Max(Mathf.InverseLerp(40, 20, toSquare),
                    Mathf.InverseLerp(95, 125, outdoorSeconds));
                // Quem contorna a vila também sai da chuva ao deixar a zona costeira.
                if (player != null)
                    fade = Mathf.Max(fade, Mathf.InverseLerp(3.2f, 6.5f, player.position.y));
                strength = Mathf.Min(strength, 1 - Mathf.SmoothStep(0, 1, fade));
                if (strength <= 0) { Destroy(gameObject); return; }
                shine = strength;
            }

            if (!yielding && ground != null) ground.Pour(strength);
            bool shelter = clearing && rig.OccupiedBuilding != null;
            float outside = shelter ? 0 : strength;
            float mist = clearing ? outside * .48f : outside;
            rain.volume = strength * SoundLevel * FreyjaAudio.AmbientVolume * (shelter ? .045f : .24f);
            if (shelter && drops.isPlaying) drops.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (!shelter && !drops.isPlaying) drops.Play();
            var emit = drops.emission;
            // Na devolução do controle os traços já emitidos caem até o fim.
            // Só a chuva da ilha emite novos traços sobre os personagens.
            emit.rateOverTime = yielding ? 0 : 3700 * outside;
            var cam = rig.ViewCamera;
            Vector3 focus = cam.orthographic && player != null ? player.position :
                cam.transform.position + cam.transform.forward * 6f;
            drops.transform.position = focus + new Vector3(5, 12, 2.5f);
            amber.intensity = 2.75f * shine;
            wet.SetFloat("_Rain", shine);
            if (outside <= 0) return;
            Material sky = RenderSettings.skybox;
            void Tint(string key, Color color)
            {
                if (sky != null) sky.SetColor(key, Color.Lerp(sky.GetColor(key), color, outside));
            }
            Tint("_Zenith", new Color(.1f,.17f,.29f));
            Tint("_Middle", new Color(.26f,.37f,.49f));
            Tint("_Horizon", new Color(.61f,.69f,.74f));
            Tint("_CloudShade", new Color(.20f,.28f,.38f));
            Tint("_CloudLight", new Color(.54f,.64f,.74f));
            Tint("_SolarTint", Color.black);
            Light sun = RenderSettings.sun;
            if (sun != null)
            {
                sun.intensity *= 1 - .65f * outside;
                sun.color = Color.Lerp(sun.color, new Color(.69f,.80f,1), outside);
            }
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, new Color(.47f,.58f,.71f), outside);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, new Color(.36f,.44f,.54f), outside);
            var weather = Shader.GetGlobalVector("_FreyjaWeather");
            weather.x = Mathf.Lerp(weather.x, .65f, mist);
            weather.y *= 1 - outside;
            Shader.SetGlobalVector("_FreyjaWeather", weather);
            Shader.SetGlobalColor("_FreyjaMist", Color.Lerp(Shader.GetGlobalColor("_FreyjaMist"),
                new Color(.53f, .63f, .73f), outside));
        }

        private void OnDestroy()
        {
            if (wet != null) Destroy(wet);
        }
    }
}
