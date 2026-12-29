using UnityEngine;

namespace Freyja.Prototype
{
    public enum CrabPhase { Buried, Emerging, Exposed, Burrowing }

    /// <summary>Ciclo de um caranguejo da costa (spec 243): emerge, anda à mostra, se enterra e espera embaixo da areia.</summary>
    public sealed class CrabCycle
    {
        public const float BurrowSeconds = .9f, EmergeSeconds = .8f;

        private readonly System.Random random;
        private readonly Vector2 exposedSeconds, buriedSeconds;
        private float elapsed, duration;

        public CrabPhase Phase { get; private set; }

        /// <summary>0 sobre a areia, 1 inteiro embaixo dela.</summary>
        public float Depth => Phase switch
        {
            CrabPhase.Buried => 1f,
            CrabPhase.Exposed => 0f,
            CrabPhase.Emerging => 1f - elapsed / duration,
            _ => elapsed / duration
        };

        /// <summary>Mais da metade do corpo aparece: dá para pegar.</summary>
        public bool Showing => Depth < .5f;

        /// <param name="exposed">Menor e maior tempo à mostra, em segundos.</param>
        /// <param name="buried">Menor e maior tempo enterrado, em segundos.</param>
        /// <param name="start">Ponto do ciclo em que começa, de 0 a 1, para o grupo não andar em coro.</param>
        public CrabCycle(int seed, Vector2 exposed, Vector2 buried, float start)
        {
            random = new System.Random(seed);
            exposedSeconds = exposed;
            buriedSeconds = buried;
            Enter(CrabPhase.Buried);
            float skip = Mathf.Repeat(start, 1f) * (duration + EmergeSeconds + (exposed.x + exposed.y) * .5f + BurrowSeconds);
            Advance(skip);
        }

        public void Advance(float seconds)
        {
            elapsed += Mathf.Max(0f, seconds);
            while (elapsed >= duration)
            {
                float left = elapsed - duration;
                Enter(Phase == CrabPhase.Burrowing ? CrabPhase.Buried : Phase + 1);
                elapsed = left;
            }
        }

        /// <summary>Volta para baixo da areia com a espera inteira pela frente.</summary>
        public void Bury() => Enter(CrabPhase.Buried);

        private void Enter(CrabPhase phase)
        {
            Phase = phase;
            elapsed = 0f;
            duration = phase switch
            {
                CrabPhase.Buried => Between(buriedSeconds),
                CrabPhase.Exposed => Between(exposedSeconds),
                CrabPhase.Emerging => EmergeSeconds,
                _ => BurrowSeconds
            };
        }

        private float Between(Vector2 range) => Mathf.Max(.1f, Mathf.Lerp(range.x, range.y, (float)random.NextDouble()));
    }
}
