using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Pausa curtíssima no instante do impacto: o mundo quase para e o som continua. Conta em tempo real, e o pedido
    /// mais longo vale.
    /// </summary>
    internal sealed class HitStop : MonoBehaviour
    {
        // Não chega a zero: quem trata tempo parado como jogo pausado seguiria outro caminho.
        private const float Slow = .03f, Longest = .25f;
        private static HitStop host;
        private float until, before;

        /// <summary>O tranco ainda está em curso.</summary>
        internal static bool Active => host != null && host.enabled;

        internal static void Hold(float seconds)
        {
            // Jogo já parado por outro motivo fica como está.
            if (!Application.isPlaying || !Active && Time.timeScale <= 0f) return;
            if (host == null)
            {
                var made = new GameObject("Tranco") { hideFlags = HideFlags.HideInHierarchy };
                DontDestroyOnLoad(made);
                host = made.AddComponent<HitStop>();
                host.enabled = false;
            }
            float end = Time.unscaledTime + Mathf.Min(seconds, Longest);
            if (host.enabled)
            {
                host.until = Mathf.Max(host.until, end);
                return;
            }
            host.before = Time.timeScale;
            host.until = end;
            host.enabled = true;
            Time.timeScale = host.before * Slow;
        }

        private void Update()
        {
            if (Time.unscaledTime >= until) enabled = false;
        }

        // Também ao fechar o jogo ou trocar de cena: o tempo nunca fica preso.
        private void OnDisable()
        {
            if (before > 0f) Time.timeScale = before;
            before = 0f;
        }
    }
}
