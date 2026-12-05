using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Freyja.StudioProof.Tests
{
    // Spec 150 (T001). O tipo vive no assembly Editor (Assembly-CSharp-Editor): acesso por reflexão, como nos testes vizinhos.
    public sealed class StudioRootHeightClassifierTests
    {
        private const BindingFlags Flags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private Type classifier;

        [SetUp] public void SetUp()
        {
            classifier = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Freyja.StudioProof.Editor.StudioRootHeightClassifier")).First(t => t != null);
        }

        private object Classify(float rootStart, float rootEnd, float hipsStart, float hipsEnd, string clip)
        {
            return classifier.GetMethod("Classify", Flags).Invoke(null, new object[] { rootStart, rootEnd, hipsStart, hipsEnd, clip });
        }

        private static string Class(object verdict) => (string)verdict.GetType().GetField("classification", Flags).GetValue(verdict);
        private static float Loss(object verdict) => (float)verdict.GetType().GetField("lossMeters", Flags).GetValue(verdict);
        private static string Warning(object verdict) => (string)verdict.GetType().GetField("warning", Flags).GetValue(verdict);

        [Test] public void SittingEnterCorrigidoEhOk()
        {
            // Após o bake da 149: a raiz desce 0,248 m e o quadril desce junto (0,928 → 0,604).
            var verdict = Classify(0.945f, 0.697f, 0.928f, 0.604f, "Armature|Sitting_Enter");
            Assert.That(Class(verdict), Is.EqualTo("ok"));
            Assert.That(Loss(verdict), Is.EqualTo(0f));
            Assert.That(Warning(verdict), Is.Empty);
        }

        [Test] public void SittingEnterAntigoPerdeAltura()
        {
            // Antes do bake: a raiz desce o mesmo, mas o quadril só vai a 0,853 m.
            var verdict = Classify(0.945f, 0.697f, 0.928f, 0.853f, "Armature|Sitting_Enter");
            Assert.That(Class(verdict), Is.EqualTo("perde-altura"));
            Assert.That(Loss(verdict), Is.GreaterThan(0.1f));
            Assert.That(Warning(verdict), Does.Contain("cm de altura"));
        }

        [Test] public void Death01PerdeAlturaComAviso()
        {
            var verdict = Classify(0.95f, 0.12f, 0.93f, 0.95f, "Armature|Death01");
            Assert.That(Class(verdict), Is.EqualTo("perde-altura"));
            Assert.That(Loss(verdict), Is.EqualTo(0.81f).Within(0.01f));
            Assert.That(Warning(verdict), Does.Contain("perde ~81 cm"));
        }

        [Test] public void JumpStartEhArcoDeLocomocao()
        {
            var verdict = Classify(0.63f, 0.98f, 0.90f, 0.91f, "Armature|Jump_Start");
            Assert.That(Class(verdict), Is.EqualTo("arco"));
            Assert.That(Warning(verdict), Does.Contain("a altura vem do jogo"));
            Assert.That(Warning(verdict), Does.Not.Contain("cm"));
        }

        [Test] public void ClipPlanoEhOk()
        {
            var verdict = Classify(0.93f, 0.93f, 0.93f, 0.93f, "Armature|Idle_Loop");
            Assert.That(Class(verdict), Is.EqualTo("ok"));
        }

        [Test] public void LimiarDeQuatroCentimetros()
        {
            // Variação de raiz de 3,5 cm fica abaixo do limiar; 4,5 cm passa e o quadril parado perde altura.
            Assert.That(Class(Classify(0.90f, 0.865f, 0.93f, 0.93f, "Armature|Pose")), Is.EqualTo("ok"));
            Assert.That(Class(Classify(0.90f, 0.855f, 0.93f, 0.93f, "Armature|Pose")), Is.EqualTo("perde-altura"));
        }

        [Test] public void LimiarDeMetadeDaRaiz()
        {
            // Raiz desce 0,20 m: quadril que acompanha 60% é ok; quadril que acompanha 40% perde altura.
            Assert.That(Class(Classify(0.90f, 0.70f, 0.90f, 0.78f, "Armature|Pose")), Is.EqualTo("ok"));
            Assert.That(Class(Classify(0.90f, 0.70f, 0.90f, 0.82f, "Armature|Pose")), Is.EqualTo("perde-altura"));
        }

        [Test] public void NomesDeArcoSaoReconhecidos()
        {
            var isArc = classifier.GetMethod("IsLocomotionArc", Flags);
            foreach (var name in new[] { "Armature|Roll", "NinjaJump_Start", "Shield_Dash", "Leap_Land" })
                Assert.That((bool)isArc.Invoke(null, new object[] { name }), Is.True, name);
            Assert.That((bool)isArc.Invoke(null, new object[] { "Armature|Sitting_Enter" }), Is.False);
            Assert.That((bool)isArc.Invoke(null, new object[] { null }), Is.False);
        }

        [Test] public void ValoresNaoFinitosSaoOk()
        {
            Assert.That(Class(Classify(float.NaN, 0.1f, 0.9f, 0.9f, "Armature|Death01")), Is.EqualTo("ok"));
        }
    }
}
