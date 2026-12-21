using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Audio
{
    public enum AudioBus { Music, Ambient, Interface, Effects }

    /// <summary>
    /// Motor de áudio do Freyja (spec 228). Quem dirige o jogo pede, a cada quadro, quais camadas
    /// contínuas devem soar e com que volume (<see cref="SetBed"/>, <see cref="SetMusic"/>). Camadas não
    /// pedidas somem em fade. Sons curtos saem por <see cref="Play"/>. Tudo roda em tempo real, inclusive
    /// com o jogo pausado.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class FreyjaAudio : MonoBehaviour
    {
        private const string MusicPreference = "freyja.volume.music";
        private const string AmbientPreference = "freyja.volume.ambient";
        private const string EffectsPreference = "freyja.volume.effects";
        private const float OpenCutoff = 22000f;
        private const int VoiceCount = 12;

        private sealed class Layer
        {
            public AudioSource Source;
            public AudioLowPassFilter Filter;
            public AudioBus Bus;
            public float Target, Level, FadeSeconds;
            public bool Requested;
        }

        private static FreyjaAudio instance;
        private static FreyjaAudioLibrary library;

        public static float MusicVolume { get; set; } = 1f;
        public static float AmbientVolume { get; set; } = 1f;
        public static float EffectsVolume { get; set; } = 1f;

        /// <summary>Corte do passa-baixa aplicado ao ambiente (menus, interiores). 22 kHz = aberto.</summary>
        public static float AmbientCutoff { get; set; } = OpenCutoff;
        /// <summary>Multiplicador da música, para abaixá-la durante as conversas.</summary>
        public static float MusicDuck { get; set; } = 1f;

        private readonly Dictionary<string, Layer> layers = new();
        private readonly List<string> finished = new();
        private readonly AudioSource[] voices = new AudioSource[VoiceCount];
        private int nextVoice;
        private float cutoff = OpenCutoff;
        private float duck = 1f;

        public static bool Available => Library != null;

        private static FreyjaAudioLibrary Library
        {
            get
            {
                if (library == null) library = Resources.Load<FreyjaAudioLibrary>(FreyjaAudioLibrary.ResourcePath);
                return library;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            library = null;
            AmbientCutoff = OpenCutoff;
            MusicDuck = 1f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void LoadPreferences()
        {
            MusicVolume = PlayerPrefs.GetFloat(MusicPreference, 1f);
            AmbientVolume = PlayerPrefs.GetFloat(AmbientPreference, 1f);
            EffectsVolume = PlayerPrefs.GetFloat(EffectsPreference, 1f);
        }

        public static void SavePreferences()
        {
            PlayerPrefs.SetFloat(MusicPreference, MusicVolume);
            PlayerPrefs.SetFloat(AmbientPreference, AmbientVolume);
            PlayerPrefs.SetFloat(EffectsPreference, EffectsVolume);
        }

        private static FreyjaAudio Instance
        {
            get
            {
                if (instance != null || !Application.isPlaying || !Available) return instance;
                var root = new GameObject("FreyjaAudio");
                DontDestroyOnLoad(root);
                instance = root.AddComponent<FreyjaAudio>();
                return instance;
            }
        }

        public static AudioClip Clip(string key)
        {
            AudioClip[] clips = Library != null ? Library.Get(key) : null;
            return clips == null || clips.Length == 0 ? null : clips[Random.Range(0, clips.Length)];
        }

        /// <summary>Som curto. Chaves com variações (Gaivota_1, Gaivota_2...) sorteiam uma delas.</summary>
        public static void Play(string key, AudioBus bus = AudioBus.Interface, float volume = 1f,
            float pitchSpread = 0.04f, float pan = 0f, float delay = 0f)
        {
            FreyjaAudio audio = Instance;
            AudioClip clip = Clip(key);
            if (audio == null || clip == null) return;
            AudioSource voice = audio.voices[audio.nextVoice];
            audio.nextVoice = (audio.nextVoice + 1) % VoiceCount;
            voice.Stop();
            voice.clip = clip;
            voice.volume = Mathf.Clamp01(volume * BusVolume(bus));
            voice.pitch = 1f + Random.Range(-pitchSpread, pitchSpread);
            voice.panStereo = Mathf.Clamp(pan, -1f, 1f);
            if (delay > 0f) voice.PlayDelayed(delay);
            else voice.Play();
        }

        /// <summary>Mantém um loop de ambiente neste quadro. Sem novo pedido, ele some.</summary>
        public static void SetBed(string key, float volume, float fadeSeconds = 2.5f) =>
            Instance?.Request(key, AudioBus.Ambient, volume, fadeSeconds, true);

        /// <summary>Mantém uma faixa de música neste quadro. Sem novo pedido, ela some.</summary>
        public static void SetMusic(string key, float volume, float fadeSeconds = 3f, bool loop = true) =>
            Instance?.Request(key, AudioBus.Music, volume, fadeSeconds, loop);

        private static float BusVolume(AudioBus bus) => bus switch
        {
            AudioBus.Music => MusicVolume,
            AudioBus.Ambient => AmbientVolume,
            _ => EffectsVolume
        };

        private void Awake()
        {
            for (int i = 0; i < VoiceCount; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].spatialBlend = 0f;
                voices[i].ignoreListenerPause = true;
            }
        }

        private void Request(string key, AudioBus bus, float volume, float fadeSeconds, bool loop)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (!layers.TryGetValue(key, out Layer layer))
            {
                if (volume <= 0.001f) return;
                AudioClip clip = Clip(key);
                if (clip == null) return;
                var holder = new GameObject(key);
                holder.transform.SetParent(transform, false);
                layer = new Layer { Source = holder.AddComponent<AudioSource>(), Bus = bus };
                layer.Source.clip = clip;
                layer.Source.loop = loop;
                layer.Source.playOnAwake = false;
                layer.Source.spatialBlend = 0f;
                layer.Source.ignoreListenerPause = true;
                layer.Source.volume = 0f;
                // Loops de ambiente começam em ponto aleatório para não soarem iguais a cada cena.
                if (loop && bus == AudioBus.Ambient) layer.Source.time = Random.Range(0f, clip.length * 0.9f);
                if (bus == AudioBus.Ambient) layer.Filter = holder.AddComponent<AudioLowPassFilter>();
                layer.Source.Play();
                layers.Add(key, layer);
            }
            layer.Target = Mathf.Max(layer.Target, volume);
            layer.FadeSeconds = Mathf.Max(0.05f, fadeSeconds);
            layer.Requested = true;
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            // Corte em escala logarítmica: a abertura e o fechamento do filtro soam por igual.
            float logCutoff = Mathf.MoveTowards(Mathf.Log(cutoff), Mathf.Log(Mathf.Clamp(AmbientCutoff, 200f, OpenCutoff)), dt * 4f);
            cutoff = Mathf.Exp(logCutoff);
            duck = Mathf.MoveTowards(duck, Mathf.Clamp01(MusicDuck), dt * 1.5f);

            finished.Clear();
            foreach (KeyValuePair<string, Layer> pair in layers)
            {
                Layer layer = pair.Value;
                float target = layer.Requested ? layer.Target : 0f;
                layer.Level = Mathf.MoveTowards(layer.Level, target, dt / layer.FadeSeconds);
                float bus = BusVolume(layer.Bus) * (layer.Bus == AudioBus.Music ? duck : 1f);
                layer.Source.volume = layer.Level * bus;
                if (layer.Filter != null) layer.Filter.cutoffFrequency = cutoff;
                bool ended = !layer.Source.loop && !layer.Source.isPlaying;
                if ((!layer.Requested && layer.Level <= 0f) || ended) finished.Add(pair.Key);
                layer.Requested = false;
                layer.Target = 0f;
            }
            foreach (string key in finished)
            {
                Destroy(layers[key].Source.gameObject);
                layers.Remove(key);
            }
        }

        /// <summary>Verdadeiro enquanto a faixa sem loop ainda toca.</summary>
        public static bool IsPlaying(string key) =>
            instance != null && instance.layers.TryGetValue(key, out Layer layer) && layer.Source.isPlaying;
    }
}
