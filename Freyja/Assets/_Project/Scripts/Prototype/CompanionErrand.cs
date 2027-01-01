namespace Freyja.Prototype
{
    /// <summary>
    /// Quando Lara ou Breno sai do lado de Nilo para fazer algo (spec 244): ir até uma pista e chamar, ou andar na frente
    /// até quem falta ouvir. Só a decisão; quem anda é o <see cref="CompanionParty"/>.
    /// </summary>
    internal static class CompanionErrand
    {
        internal enum Move { Go, Wait, There, Quit }

        /// <summary>Quem guia não se afasta mais que isto e só volta a andar quando Nilo chega perto.</summary>
        internal const float Lead = 7f, Resume = 4.5f;
        /// <summary>Longe assim, Nilo escolheu outro caminho.</summary>
        internal const float Lost = 18f;
        internal const float WaitSeconds = 14f, ThereSeconds = 20f;

        /// <summary>Chama olhando para Nilo, aponta por um tempo, descansa o braço e repete.</summary>
        internal static bool Points(float stood) => stood > 1.2f && (stood - 1.2f) % 6.5f < 4f;

        /// <param name="guiding">Vai na frente, à vista de Nilo; falso, vai direto.</param>
        /// <param name="left">Quanto falta andar.</param>
        /// <param name="gap">Distância até Nilo.</param>
        /// <param name="waiting">Já estava parado à espera dele.</param>
        /// <param name="stood">Segundos parado, à espera ou no destino.</param>
        internal static Move Decide(bool guiding, bool arrived, float left, float reach, float gap, bool waiting, float stood)
        {
            if (gap > Lost) return Move.Quit;
            if (arrived || left <= reach) return stood > ThereSeconds && arrived ? Move.Quit : Move.There;
            if (!guiding) return Move.Go;
            if (gap > (waiting ? Resume : Lead)) return waiting && stood > WaitSeconds ? Move.Quit : Move.Wait;
            return Move.Go;
        }
    }
}
