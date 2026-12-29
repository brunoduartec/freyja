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

        public static string Objective(Step step) => step switch
        {
            Step.Notice => "Por que ele queria o Breno no barco?",
            Step.Nuno => "Pergunte a Nuno quando sai o próximo barco.",
            // Depois de Nuno, três conversas abertas, em qualquer ordem (spec 245). A volta segue por Luana.
            Step.Luana => "Escolha por onde seguir: Luana no salão, ou Rosa e Caio no cais.",
            Step.Ivo => "Encontre Ivo na escadaria entre o largo e a igreja.",
            Step.Mauro => "Leve o recado de Ivo a Mauro, na horta.",
            Step.Harbour => "Volte ao cais e procure Artur.",
            _ => null
        };

        /// <summary>Lugar do mapa do caderno para onde a etapa leva.</summary>
        public static string Place(Step step) => step switch
        {
            Step.Luana => "Salão comunitário",
            Step.Ivo => "Degraus",
            Step.Mauro => "Horta",
            Step.Notice or Step.Done => null,
            _ => "Cais"
        };
    }
}
