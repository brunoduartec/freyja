using System.Collections.Generic;

namespace Freyja.Prototype
{
    /// <summary>Os próximos passos da aba Hoje: poucos, o da missão na frente e depois os mais recentes.</summary>
    internal static class TodaySteps
    {
        internal const int Most = 3;

        /// <param name="mission">Objetivo da primeira missão; nulo, não há.</param>
        /// <param name="leads">Próximos passos na ordem em que entraram no caderno.</param>
        internal static List<string> Pick(string mission, IReadOnlyList<string> leads)
        {
            var steps = new List<string>();
            if (!string.IsNullOrWhiteSpace(mission)) steps.Add(mission);
            for (int i = leads.Count - 1; i >= 0 && steps.Count < Most; i--)
                if (!string.IsNullOrWhiteSpace(leads[i]) && !steps.Contains(leads[i])) steps.Add(leads[i]);
            return steps;
        }
    }
}
