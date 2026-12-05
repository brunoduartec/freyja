using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Tests
{
    // Spec 150 (T002). Medição em dois clips reais do UAL1: Sitting_Enter (com bake da 149) e Death01 (sem bake).
    public sealed class StudioClipHeightProbeTests
    {
        private const string Ual1 = "Assets/ThirdParty/Quaternius/Universal Animation Library/UAL1_Standard.fbx";
        private const BindingFlags Flags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private Type probe;
        private Type classifier;

        [SetUp] public void SetUp()
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            probe = assemblies.Select(a => a.GetType("Freyja.StudioProof.Editor.StudioClipHeightProbe")).First(t => t != null);
            classifier = assemblies.Select(a => a.GetType("Freyja.StudioProof.Editor.StudioRootHeightClassifier")).First(t => t != null);
        }

        private static AnimationClip FindClip(string name)
        {
            return AssetDatabase.LoadAllAssetsAtPath(Ual1).OfType<AnimationClip>()
                .First(clip => clip.name == name || clip.name.EndsWith("|" + name, StringComparison.Ordinal));
        }

        private object Measure(AnimationClip clip)
        {
            return probe.GetMethod("Measure", Flags).Invoke(null, new object[] { clip });
        }

        private static float Field(object target, string name) => (float)target.GetType().GetField(name, Flags).GetValue(target);

        [Test] public void SittingEnterComBakeMedeAlturaOk()
        {
            var clip = FindClip("Sitting_Enter");
            var result = Measure(clip);

            Assert.That((bool)result.GetType().GetField("hasRootCurve", Flags).GetValue(result), Is.True);
            // Valores medidos na 149 (raiz 0,945 → 0,697; quadril 0,928 → 0,604), tolerância de 1 cm.
            Assert.That(Field(result, "rootStart"), Is.EqualTo(0.945f).Within(0.01f));
            Assert.That(Field(result, "rootEnd"), Is.EqualTo(0.697f).Within(0.01f));
            Assert.That(Field(result, "hipsStart"), Is.EqualTo(0.928f).Within(0.01f));
            Assert.That(Field(result, "hipsEnd"), Is.EqualTo(0.604f).Within(0.01f));

            var classify = classifier.GetMethod("Classify", Flags);
            var verdict = classify.Invoke(null, new object[] { Field(result, "rootStart"), Field(result, "rootEnd"), Field(result, "hipsStart"), Field(result, "hipsEnd"), clip.name });
            Assert.That((string)verdict.GetType().GetField("classification", Flags).GetValue(verdict), Is.EqualTo("ok"));
        }

        [Test] public void DeathSemBakePerdeAltura()
        {
            var clip = FindClip("Death01");
            var result = Measure(clip);

            Assert.That((bool)result.GetType().GetField("hasRootCurve", Flags).GetValue(result), Is.True);
            Assert.That(Field(result, "rootEnd"), Is.EqualTo(0.12f).Within(0.02f));

            var samples = (float[])result.GetType().GetField("hipsSamples", Flags).GetValue(result);
            Assert.That(samples.Length, Is.EqualTo(11));

            var classify = classifier.GetMethod("Classify", Flags);
            var verdict = classify.Invoke(null, new object[] { Field(result, "rootStart"), Field(result, "rootEnd"), Field(result, "hipsStart"), Field(result, "hipsEnd"), clip.name });
            Assert.That((string)verdict.GetType().GetField("classification", Flags).GetValue(verdict), Is.EqualTo("perde-altura"));
        }
    }
}
