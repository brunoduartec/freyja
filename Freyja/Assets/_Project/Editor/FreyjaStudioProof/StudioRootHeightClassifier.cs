using System;

namespace Freyja.StudioProof.Editor
{
    /// <summary>
    /// Spec 150 (T001): classifica a perda de altura de raiz de um clip Humanoid medido com applyRootMotion = false.
    /// Função pura (sem assets nem Unity): entrada são as alturas de raiz e de quadril no início e no fim do clip.
    /// </summary>
    internal static class StudioRootHeightClassifier
    {
        internal const string Ok = "ok";
        internal const string LosesHeight = "perde-altura";
        internal const string LocomotionArc = "arco";

        /// <summary>Variação de RootT.y abaixo disto (em metros) não conta como altura perdida.</summary>
        internal const float MinRootDeltaMeters = 0.04f;

        /// <summary>Fração da variação da raiz que o quadril precisa acompanhar para o clip ser ok.</summary>
        internal const float MinFollowRatio = 0.5f;

        /// <summary>Nomes de clips de arco de locomoção (a altura vem do jogo, não do clip).</summary>
        internal static readonly string[] LocomotionArcTerms = { "Jump", "Roll", "Dash", "Ninja", "Leap" };

        internal sealed class Verdict
        {
            public string classification = Ok;
            /// <summary>Variação de raiz que o quadril não acompanha (m). Zero quando o clip é ok.</summary>
            public float lossMeters;
            /// <summary>Texto do aviso não bloqueante. Vazio quando o clip é ok.</summary>
            public string warning = "";
        }

        internal static Verdict Classify(float rootStart, float rootEnd, float hipsStart, float hipsEnd, string clipName)
        {
            var verdict = new Verdict();
            if (!float.IsFinite(rootStart) || !float.IsFinite(rootEnd) || !float.IsFinite(hipsStart) || !float.IsFinite(hipsEnd))
                return verdict;
            var rootDelta = Math.Abs(rootEnd - rootStart);
            if (rootDelta <= MinRootDeltaMeters) return verdict;
            var hipsDelta = Math.Abs(hipsEnd - hipsStart);
            if (hipsDelta / rootDelta >= MinFollowRatio) return verdict;

            verdict.lossMeters = Math.Max(0f, rootDelta - hipsDelta);
            if (IsLocomotionArc(clipName))
            {
                verdict.classification = LocomotionArc;
                verdict.warning = "arco de locomoção: a altura vem do jogo";
                return verdict;
            }
            var centimeters = (int)Math.Round(verdict.lossMeters * 100f, MidpointRounding.AwayFromZero);
            verdict.classification = LosesHeight;
            verdict.warning = $"perde ~{centimeters} cm de altura; o personagem pula nos cortes";
            return verdict;
        }

        internal static bool IsLocomotionArc(string clipName)
        {
            if (string.IsNullOrEmpty(clipName)) return false;
            foreach (var term in LocomotionArcTerms)
            {
                if (clipName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }
    }
}
