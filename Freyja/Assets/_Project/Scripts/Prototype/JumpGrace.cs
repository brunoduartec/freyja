using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Folga do pulo: vale por um instante depois que o chão acaba (degrau, beirada) e guarda o botão apertado pouco
    /// antes de pousar. Um aperto dá um pulo só.
    /// </summary>
    internal struct JumpGrace
    {
        internal const float Ledge = .1f, Early = .12f;
        private float sinceGround, wanted;
        private bool stood;

        /// <returns>Verdadeiro no quadro em que o pulo começa.</returns>
        internal bool Step(bool allowed, bool pressed, bool grounded, bool jumping, float dt)
        {
            if (!allowed)
            {
                wanted = 0f;
                stood = false;
                return false;
            }
            wanted = pressed ? Early : Mathf.Max(0f, wanted - dt);
            if (jumping) stood = false;
            else if (grounded)
            {
                stood = true;
                sinceGround = 0f;
            }
            else sinceGround += dt;
            if (wanted <= 0f || !grounded && (!stood || sinceGround > Ledge) || jumping) return false;
            wanted = 0f;
            stood = false;
            return true;
        }
    }
}
