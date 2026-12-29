using UnityEngine;

namespace Freyja.Environment
{
    /// <summary>Tempo que faz na ilha agora (spec 245). Quem faz chover escreve; quem reage à chuva só lê.</summary>
    public static class IslandWeather
    {
        public static bool Raining { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Raining = false;
    }
}
