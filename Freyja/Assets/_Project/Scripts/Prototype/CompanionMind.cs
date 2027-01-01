using System;
using System.Collections.Generic;
using Freyja.Prototype.Missions;

namespace Freyja.Prototype
{
    /// <summary>
    /// Como Lara e Breno escolhem o que propor (spec 257): cada um dá nota às próprias tarefas e fica com a maior. A conta só
    /// recebe o que o amigo viu, a hora, a distância e o que a casa pensa deles. Quem está possuído não entra aqui.
    /// </summary>
    internal static class CompanionMind
    {
        internal const float Never = float.NegativeInfinity;
        // Depois disto não dá mais para ir, trabalhar e voltar com sol.
        private const float LatestReturn = 17f;
        private const int Patience = 3;
        private const float CloseCall = .9f;

        /// <summary>O que um amigo sabe de uma tarefa na hora de pensar.</summary>
        internal struct View
        {
            public float Hour, Distance;
            public HouseTrust Trust;
            /// <summary>Ele já viu Nilo conversar com essa pessoa.</summary>
            public bool Met;
            /// <summary>Registros de hoje que ele viu entrar no caderno.</summary>
            public int Known;
            /// <summary>Nilo já disse “agora não” a esta tarefa.</summary>
            public bool Refused;
            /// <summary>Pistas que Nilo deixou para trás.</summary>
            public int Missed;
        }

        internal static float Score(CompanionTask task, in View view)
        {
            if (view.Refused || view.Hour < task.From || view.Hour > task.Until || view.Hour + task.Hours > LatestReturn) return Never;
            float score = Taste(task.Friend, task.Kind) - Math.Min(view.Distance, 120f) / 60f;
            // Caderno magro pede o que dá para anotar.
            if (task.FindRecord != null || task.AnswerRecord != null) score += Math.Max(0, 6 - view.Known) * .2f;
            // Ajudar rende mais onde ainda desconfiam deles.
            if (task.Kind == TaskKind.Help) score += (HouseTrust.Confia - view.Trust) * .5f;
            if (task.With != null && view.Met) score += .4f;
            // Quem passa direto pelos objetos ouve mais chamados de Breno para olhar lugares.
            if (task.Kind == TaskKind.Search) score += Math.Min(view.Missed, 4) * .3f;
            if (task.Until - view.Hour < 1f) score += .5f;
            return score;
        }

        // Lara prefere gente, falas e papéis. Breno prefere lugares, objetos e ajudar com as mãos.
        private static float Taste(string friend, TaskKind kind) => (friend == CompanionHints.Lara, kind) switch
        {
            (true, TaskKind.Listen) => 2.2f,
            (true, TaskKind.Help) => 2f,
            (true, _) => 1.4f,
            (false, TaskKind.Search) => 2.1f,
            (false, TaskKind.Help) => 2.2f,
            _ => 1f
        };

        /// <summary>A tarefa de maior nota deste amigo, ou nulo.</summary>
        internal static CompanionTask Choose(string friend, IReadOnlyList<CompanionTask> tasks, Func<CompanionTask, View> look, out float best)
        {
            CompanionTask choice = null;
            best = Never;
            foreach (CompanionTask task in tasks)
            {
                if (task.Friend != friend) continue;
                float score = Score(task, look(task));
                if (score <= best) continue;
                best = score;
                choice = task;
            }
            return choice;
        }

        /// <summary>As duas ideias valem quase o mesmo: o outro discorda em voz alta. Só depois do primeiro dia.</summary>
        internal static bool Disagree(int day, CompanionTask spoken, float score, CompanionTask other, float otherScore) =>
            day > 1 && spoken != null && other != null && spoken != other && Math.Abs(score - otherScore) <= CloseCall;

        internal static CompanionHints.Line Objection(string friend) => friend == CompanionHints.Lara
            ? CompanionHints.Says(CompanionHints.Lara, "Discordo. Tenho ideia melhor, gênio. Fala comigo antes.")
            : CompanionHints.Says(CompanionHints.Breno, "Eu iria por outro lado, Nilão. Fala comigo antes.");

        /// <summary>Chamados ignorados em seguida tornam os próximos mais raros.</summary>
        internal static float Rest(float seconds, int ignored) => ignored >= Patience ? seconds * 3f : seconds;
    }

    /// <summary>O que uma casa pensa de Nilo e dos amigos. Abre caminho extra e nunca tranca a solução do dia.</summary>
    internal enum HouseTrust { Desconfia, Conversa, Confia }

    internal static class HouseTrusts
    {
        /// <param name="helped">Ajudas dos amigos e de Nilo a esta casa.</param>
        /// <param name="wronged">Vezes em que Nilo entregou o lagarto a alguém dela à toa.</param>
        /// <param name="grudge">A casa se fechou por causa de um chute (spec 254).</param>
        internal static HouseTrust Of(int helped, int wronged, bool grudge)
        {
            int points = helped - wronged;
            return grudge || points <= 0 ? HouseTrust.Desconfia : points == 1 ? HouseTrust.Conversa : HouseTrust.Confia;
        }

        internal static string Word(HouseTrust trust) => trust switch
        {
            HouseTrust.Confia => "confia",
            HouseTrust.Conversa => "conversa",
            _ => "desconfia"
        };
    }
}
