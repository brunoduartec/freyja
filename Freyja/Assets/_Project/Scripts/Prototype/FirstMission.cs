namespace Freyja.Prototype
{
    /// <summary>
    /// Etapas da M01 (spec 233). A atual sai do que o jogador já descobriu, então encontrar alguém fora de ordem
    /// apenas adianta a missão.
    /// </summary>
    public static class FirstMission
    {
        /// <summary>Marco registrado entre as cenas tocadas quando a volta termina. Adianta a C04.</summary>
        public const string WalkDone = "M01_VoltaPelaIlha";

        public enum Step { Notice, Nuno, Luana, Ivo, Mauro, Harbour, Done }

        public static Step Current(bool noticeRead, bool nextBoat, bool helena, bool departure, bool message, bool tornPage,
            bool askedAboard = false, bool pierFamily = false)
        {
            if (!noticeRead && !askedAboard) return Step.Notice;
            if (!nextBoat) return Step.Nuno;
            // Rosa e Caio, ouvidos, também fecham a volta (spec 245). Luana, Ivo e Mauro seguem abertos.
            if (pierFamily) return tornPage ? Step.Done : Step.Harbour;
            if (!helena) return Step.Luana;
            if (!departure) return Step.Ivo;
            if (!message) return Step.Mauro;
            return tornPage ? Step.Done : Step.Harbour;
        }

        /// <summary>Caio troca o cais pelo largo, como na agenda dele.</summary>
        internal const float CaioLeavesAt = 9f;

        /// <param name="pageDropped">Artur já expulsou Caio do cais. Quem diz aonde ele foi é Rosa.</param>
        public static string Objective(Step step, float hour = 8f, bool pageDropped = false) => step switch
        {
            Step.Notice => "Por que ele queria o Breno no barco? Veja o aviso no Galpão do cais ou fale com Nuno.",
            Step.Nuno => "Pergunte a Nuno quando sai o próximo barco.",
            // Depois de Nuno, três conversas abertas, em qualquer ordem (spec 245). A volta segue por Luana.
            Step.Luana => pageDropped ? "Escolha por onde seguir: Luana no salão ou Rosa no cais."
                : hour < CaioLeavesAt ? "Escolha por onde seguir: Luana no salão, ou Rosa e Caio no cais."
                : "Escolha por onde seguir: Luana no salão, Rosa no cais ou Caio no largo.",
            Step.Ivo => hour < CompanionHints.IvoLeavesAt ? "Encontre Ivo na escadaria entre o largo e a igreja."
                : "Encontre Ivo na casa dos Batista, a oeste do largo.",
            Step.Mauro => "Leve o recado de Ivo a Mauro, na horta.",
            Step.Harbour => hour < CompanionHints.ArturMovesAt ? "Volte ao cais e procure Artur, no Armazém." : "Volte ao cais e procure Artur, junto das cordas.",
            _ => null
        };

        /// <summary>Lugar do mapa do caderno para onde a etapa leva.</summary>
        public static string Place(Step step, float hour = 8f) => step switch
        {
            Step.Luana => "Salão comunitário",
            Step.Ivo => hour < CompanionHints.IvoLeavesAt ? "Degraus" : "Casa dos Batista",
            Step.Mauro => "Horta",
            Step.Notice or Step.Done => null,
            _ => "Cais"
        };
    }
}
