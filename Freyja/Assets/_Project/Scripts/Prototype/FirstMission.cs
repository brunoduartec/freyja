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

        public static Step Current(bool noticeRead, bool nextBoat, bool helena, bool departure, bool message, bool tornPage)
        {
            if (!noticeRead) return Step.Notice;
            if (!nextBoat) return Step.Nuno;
            if (!helena) return Step.Luana;
            if (!departure) return Step.Ivo;
            if (!message) return Step.Mauro;
            return tornPage ? Step.Done : Step.Harbour;
        }

        public static string Objective(Step step) => step switch
        {
            Step.Notice => "Examine o aviso de embarque no galpão do cais.",
            Step.Nuno => "Pergunte a Nuno quando sai o próximo barco.",
            Step.Luana => "Suba ao largo e procure Luana no salão comunitário.",
            Step.Ivo => "Encontre Ivo nos degraus da casa dos Batista, a oeste do largo.",
            Step.Mauro => "Leve o recado de Ivo a Mauro, na horta.",
            Step.Harbour => "Volte ao cais e procure Artur.",
            _ => null
        };

        /// <summary>Lugar do mapa do caderno para onde a etapa leva.</summary>
        public static string Place(Step step) => step switch
        {
            Step.Luana => "Salão comunitário",
            Step.Ivo => "Casa dos Batista",
            Step.Mauro => "Horta",
            Step.Done => null,
            _ => "Cais"
        };
    }
}
