namespace Freyja.Prototype.Missions
{
    internal enum TaskKind { Search, Help, Listen }

    /// <summary>
    /// Uma saída de Lara ou Breno a pedido de Nilo (spec 257). Só dados: quem escolhe é o <see cref="CompanionMind"/> e
    /// quem anda é o <see cref="CompanionParty"/>. Nada aqui conclui um caso nem cita quem está possuído.
    /// </summary>
    internal sealed class CompanionTask
    {
        internal const string LeadPrefix = "T257_";

        internal string Id;
        internal int Day;
        internal TaskKind Kind;
        /// <summary>Quem propõe. O outro pode ir no lugar.</summary>
        internal string Friend;
        /// <summary>Morador com quem a pessoa trabalha; nulo, ela vai sozinha até <see cref="Spot"/>.</summary>
        internal string With;
        /// <summary>ObjectId do posto da rotina onde o trabalho acontece; nulo, ao lado de <see cref="With"/>.</summary>
        internal string Spot;
        /// <summary>Horas do jogo: a partir de quando é oferecida, até quando dá para sair e quanto dura.</summary>
        internal float From = 9f, Until = 15.5f, Hours = 1f;

        internal string Offer;
        /// <summary>O que Nilo diz para mandar cada um, e a despedida de quem vai.</summary>
        internal string Send, Leave, Swap, LeaveOther;
        internal string Stay;
        /// <summary>O que se ouve ao passar por lá.</summary>
        internal string Passing, PassingBy;
        /// <summary>O que conta na volta quem propôs, ou o outro.</summary>
        internal string Back, BackOther;

        /// <summary>Pergunta que passa a existir, a quem, e a resposta. O registro só entra quando Nilo pergunta.</summary>
        internal string AskTo, Question, Answer, AnswerRecord;
        /// <summary>A mesma resposta sem o jeito de sempre (spec 250), para quem pode estar possuído.</summary>
        internal string Plain;

        /// <summary>Procurar: o modelo de Resources/Missions, o posto junto do qual ele fica, e o que Nilo lê ao mexer.</summary>
        internal string Model, FindAt, FindLabel, FindRecord, FindPlace, Found;

        /// <summary>Escutar: o que o amigo ouviu, para a página de hipóteses. Não é registro nem prova.</summary>
        internal string Heard;

        internal string Other => Friend == CompanionHints.Lara ? CompanionHints.Breno : CompanionHints.Lara;
        /// <summary>Casa que passa a confiar mais, ou nulo.</summary>
        internal string House => HouseAccess.HomeOf(With);
    }
}
