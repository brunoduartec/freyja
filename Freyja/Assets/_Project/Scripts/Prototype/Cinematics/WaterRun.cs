using UnityEngine;

namespace Freyja.Prototype.Cinematics
{
    /// <summary>
    /// Calha que rega um canteiro (spec 237). Corre até a cena da seca acontecer, vista ou não; daí a água baixa e as
    /// mudas escurecem para o resto da partida.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WaterRun : MonoBehaviour
    {
        private const string DryScene = "E04_CalhaSeca";
        private const float DrainSeconds = 7f;
        private static readonly int Tint = Shader.PropertyToID("_Color");

        [SerializeField] private Renderer channel, fall, seedlings;
        [SerializeField] private Color water = new Color(.42f, .78f, .92f), wet = new Color(.38f, .62f, .24f), withered = new Color(.24f, .17f, .10f);

        private CinematicDirector scenes;
        private MaterialPropertyBlock paint;
        private Vector3 channelRest, fallScale;
        private float drained;

        internal void Init(CinematicDirector director) => scenes = director;

        /// <summary>Numa partida retomada depois da seca, a água já baixou (spec 245).</summary>
        internal void SkipDraining()
        {
            if (scenes.HasPlayed(DryScene)) drained = .999f;
        }

        private void Awake()
        {
            paint = new MaterialPropertyBlock();
            channelRest = channel.transform.localPosition;
            fallScale = fall.transform.localScale;
            Paint(channel, water);
            Paint(seedlings, wet);
        }

        private void Update()
        {
            if (scenes != null && scenes.HasPlayed(DryScene) && drained < 1f)
            {
                drained = Mathf.Min(1f, drained + Time.deltaTime / DrainSeconds);
                Paint(seedlings, Color.Lerp(wet, withered, drained));
                channel.transform.localPosition = channelRest + Vector3.down * (.05f * drained);
                if (drained >= 1f) channel.enabled = false;
                fall.enabled = drained < .45f;
            }
            if (!fall.enabled) return;
            // O fio afina e treme enquanto resta água.
            float width = (1f - drained * 2f) * (.92f + .08f * Mathf.Sin(Time.time * 17f));
            fall.transform.localScale = new Vector3(fallScale.x * Mathf.Max(.05f, width), fallScale.y, fallScale.z);
            Paint(fall, Color.Lerp(water, Color.white, .25f + .15f * Mathf.Sin(Time.time * 11f)));
        }

        private void Paint(Renderer part, Color color)
        {
            paint.SetColor(Tint, color);
            part.SetPropertyBlock(paint);
        }
    }
}
