using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Freyja.StudioProof.Editor
{
    /// <summary>
    /// Spec 150 (T002): mede um clip Humanoid como o runtime o avalia (applyRootMotion = false).
    /// RootT.y é lido da curva do clip; a altura do quadril vem de 11 amostras avaliadas com um PlayableGraph manual
    /// num personagem de referência (mesmo método da spec 149). Grafo e personagem são sempre destruídos.
    /// </summary>
    internal static class StudioClipHeightProbe
    {
        internal const string ReferencePrefabPath = "Assets/_Project/Art/Characters/Residents/Moradores060/IvoBatista/IvoBatista.prefab";
        internal const int SampleCount = 11;

        internal sealed class Result
        {
            /// <summary>Falso quando o clip não tem curva RootT.y (não Humanoid ou sem raiz); os demais campos ficam zerados.</summary>
            public bool hasRootCurve;
            public float rootStart, rootEnd;
            public float hipsStart, hipsEnd;
            /// <summary>Altura do quadril em SampleCount amostras uniformes, do início ao fim do clip.</summary>
            public float[] hipsSamples = Array.Empty<float>();
        }

        internal static Result Measure(AnimationClip clip)
        {
            if (!clip) throw new ArgumentNullException(nameof(clip));
            var result = new Result();
            var rootCurve = RootHeightCurve(clip);
            if (rootCurve == null) return result;

            result.hasRootCurve = true;
            result.rootStart = rootCurve.Evaluate(0f);
            result.rootEnd = rootCurve.Evaluate(clip.length);
            result.hipsSamples = SampleHips(clip);
            result.hipsStart = result.hipsSamples[0];
            result.hipsEnd = result.hipsSamples[SampleCount - 1];
            return result;
        }

        private static AnimationCurve RootHeightCurve(AnimationClip clip)
        {
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                if (binding.path == "" && binding.propertyName == "RootT.y")
                    return AnimationUtility.GetEditorCurve(clip, binding);
            }
            return null;
        }

        private static float[] SampleHips(AnimationClip clip)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ReferencePrefabPath);
            if (!prefab) throw new InvalidOperationException("Personagem de referência não encontrado: " + ReferencePrefabPath);

            var samples = new float[SampleCount];
            var instance = UnityEngine.Object.Instantiate(prefab);
            var graph = default(PlayableGraph);
            try
            {
                var animator = instance.GetComponentInChildren<Animator>();
                if (!animator || !animator.avatar || !animator.avatar.isValid)
                    throw new InvalidOperationException("Personagem de referência sem Animator humanoide válido.");
                animator.applyRootMotion = false;
                var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                if (!hips) throw new InvalidOperationException("Quadril não encontrado no personagem de referência.");

                graph = PlayableGraph.Create("FreyjaClipHeightProbe");
                var output = AnimationPlayableOutput.Create(graph, "FreyjaClipHeightProbe", animator);
                var clipPlayable = AnimationClipPlayable.Create(graph, clip);
                output.SetSourcePlayable(clipPlayable);
                for (var i = 0; i < SampleCount; i++)
                {
                    clipPlayable.SetTime(clip.length * i / (SampleCount - 1));
                    graph.Evaluate(0f);
                    samples[i] = hips.position.y;
                }
            }
            finally
            {
                if (graph.IsValid()) graph.Destroy();
                UnityEngine.Object.DestroyImmediate(instance);
            }
            return samples;
        }
    }
}
