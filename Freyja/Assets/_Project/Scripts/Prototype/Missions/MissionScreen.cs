using System;

namespace Freyja.Prototype.Missions
{
    /// <summary>Tela de uma missão, com o jogo parado por baixo: foto, papel, encaixe (spec 243).</summary>
    internal abstract class MissionScreen
    {
        internal FocusRing Focus;
        internal IslandDialogue Owner;
        internal Action Closed;

        /// <summary>Desenha numa tela de pelo menos 900 × 560.</summary>
        internal abstract void Draw(float width, float height);
        internal virtual void Tick() { }
        /// <summary>A tela saiu sem passar por <see cref="Closed"/>, cortada por uma cena: solta o que ela criou.</summary>
        internal virtual void Dropped() { }
        /// <summary>Voltar fecha a tela; falso, a tela usou o botão para outra coisa.</summary>
        internal virtual bool Back() => true;
    }
}
