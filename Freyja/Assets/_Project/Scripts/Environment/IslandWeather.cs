using UnityEngine;

namespace Freyja.Environment
{
    /// <summary>Tempo que faz na ilha agora (spec 245). Quem faz chover escreve; quem reage à chuva só lê.</summary>
    public static class IslandWeather
    {
        public static bool Raining { get; set; }

        /// <summary>Altura da água parada. O mar não tem colisor, e a esplanada do cais fica só 0,9 m acima dele.</summary>
        public static float FindSeaLevel()
        {
            GameObject sea = GameObject.Find("Mar (mesmo da ilha atual)");
            return sea != null ? sea.transform.position.y : 0f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Raining = false;
    }
}
