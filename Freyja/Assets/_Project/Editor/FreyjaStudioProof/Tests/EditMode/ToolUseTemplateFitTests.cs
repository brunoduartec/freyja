#if UNITY_EDITOR
using Freyja.Studio.ToolUse;
using NUnit.Framework;
using UnityEngine;

namespace Freyja.StudioProof.Tests
{
    // Spec 129 (T004): mesmos vetores de Tools/FreyjaStudioProof/template-fit.test.mjs (T002).
    // A conversão em C# (ToolUseTemplate.ToBoneLocal) e a do Studio (templateToFit) devem dar o mesmo resultado.
    public sealed class ToolUseTemplateFitTests
    {
        const float Tolerance = 1e-6f;

        static void AssertVector(Vector3 expected, Vector3 actual)
        {
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(Tolerance), "x");
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(Tolerance), "y");
            Assert.That(actual.z, Is.EqualTo(expected.z).Within(Tolerance), "z");
        }

        [Test]
        public void RightHandDividesPositionAndScaleByBoneScale()
        {
            ToolUseTemplate.ToBoneLocal(new Vector3(0.5f, 0.2f, -0.1f), Vector3.one, 100f, out var position, out var scale);
            AssertVector(new Vector3(0.005f, 0.002f, -0.001f), position);
            AssertVector(new Vector3(0.01f, 0.01f, 0.01f), scale);
        }

        [Test]
        public void NonUniformScaleIsKeptAxisByAxis()
        {
            ToolUseTemplate.ToBoneLocal(Vector3.zero, new Vector3(2f, 1.5f, 0.5f), 50f, out _, out var scale);
            AssertVector(new Vector3(0.04f, 0.03f, 0.01f), scale);
        }

        [Test]
        public void InvalidBoneScaleFallsBackToOne()
        {
            ToolUseTemplate.ToBoneLocal(new Vector3(0.5f, 0.2f, -0.1f), Vector3.one, 0f, out var position, out var scale);
            AssertVector(new Vector3(0.5f, 0.2f, -0.1f), position);
            AssertVector(Vector3.one, scale);
        }
    }
}
#endif
