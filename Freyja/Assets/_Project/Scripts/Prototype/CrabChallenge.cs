using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Regras da coleta de caranguejos (spec 243), sem cena: tempo, contagem e entrega. Quem chama decide quando o
    /// tempo corre; com um menu aberto, basta não chamar <see cref="Tick"/>.
    /// </summary>
    public sealed class CrabChallenge
    {
        public enum Stage { Waiting, Running, Full, Done }

        public readonly int Goal;
        public readonly float Seconds;

        public Stage Current { get; private set; }
        public int Caught { get; private set; }
        public float Remaining { get; private set; }
        /// <summary>Tentativas que terminaram sem os cinco.</summary>
        public int Misses { get; private set; }

        public CrabChallenge(int goal, float seconds)
        {
            Goal = Mathf.Max(1, goal);
            Seconds = Remaining = Mathf.Max(1f, seconds);
        }

        /// <summary>Partida retomada (spec 245). Uma corrida nunca é gravada no meio.</summary>
        internal void Resume(Stage stage, int misses)
        {
            Current = stage == Stage.Running ? Stage.Waiting : stage;
            Caught = Current == Stage.Full ? Goal : 0;
            Misses = Mathf.Max(0, misses);
        }

        /// <summary>Começa do zero. Só quando não há tentativa correndo nem coleta completa.</summary>
        public bool Start()
        {
            if (Current != Stage.Waiting) return false;
            Current = Stage.Running;
            Caught = 0;
            Remaining = Seconds;
            return true;
        }

        /// <returns>Verdadeiro no instante em que o tempo acaba.</returns>
        public bool Tick(float seconds)
        {
            if (Current != Stage.Running) return false;
            Remaining = Mathf.Max(0f, Remaining - Mathf.Max(0f, seconds));
            if (Remaining > 0f) return false;
            Miss();
            return true;
        }

        /// <returns>Verdadeiro se a captura contou.</returns>
        public bool Catch()
        {
            if (Current != Stage.Running) return false;
            if (++Caught >= Goal) Current = Stage.Full;
            return true;
        }

        /// <summary>Encerra a tentativa como se o tempo tivesse acabado.</summary>
        public void Miss()
        {
            if (Current != Stage.Running) return;
            Current = Stage.Waiting;
            Caught = 0;
            Misses++;
        }

        /// <returns>Verdadeiro uma única vez, na troca pelos cinco.</returns>
        public bool Deliver()
        {
            if (Current != Stage.Full) return false;
            Current = Stage.Done;
            return true;
        }
    }
}
