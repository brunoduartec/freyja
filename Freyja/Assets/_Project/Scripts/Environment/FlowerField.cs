using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Environment
{
    /// <summary>
    /// Flores da ilha em malhas instanciadas. A câmera, as luzes da noite e as clareiras vêm da grama.
    /// O plantio fica num layout, refeito em Freyja/Campo florido.
    /// </summary>
    [DefaultExecutionOrder(501)]
    [DisallowMultipleComponent]
    public sealed class FlowerField : MonoBehaviour
    {
        private const int MaxSubmission = 511;
        private const float Fade = 3f;

        [SerializeField] private CoastalGrass grass;
        [SerializeField] private CoastalGrassLayout layout;
        [SerializeField] private Material material;
        [Tooltip("Uma malha por espécie, na ordem do layout.")]
        [SerializeField] private Mesh[] detailed = Array.Empty<Mesh>();
        [Tooltip("Versão leve de cada espécie, na mesma ordem.")]
        [SerializeField] private Mesh[] simple = Array.Empty<Mesh>();
        [SerializeField, Min(1)] private float detailDistance = 18f;
        [SerializeField, Min(1)] private float drawDistance = 60f;
        [SerializeField] private bool castShadows = true;

        private static readonly int LodId = Shader.PropertyToID("_FlowerLod");

        private sealed class Submission
        {
            public readonly Matrix4x4[] Matrices = new Matrix4x4[MaxSubmission];
            public Bounds Bounds;
            public int Count;
        }

        private readonly Plane[] planes = new Plane[6];
        private Submission[] submissions;
        private Matrix4x4[][][] planted;
        // Até onde as flores aparecem na lente em uso.
        private float reach;
        private MaterialPropertyBlock plain;
        private MaterialPropertyBlock lit;
        private int exclusionVersion = -1;

        public int SubmittedInstances { get; private set; }
        public int SubmittedTriangles { get; private set; }

        private void Awake()
        {
            plain = new MaterialPropertyBlock();
            lit = new MaterialPropertyBlock();
            submissions = new Submission[detailed.Length * 2];
            for (int i = 0; i < submissions.Length; i++)
                submissions[i] = new Submission();
        }

        private void LateUpdate()
        {
            SubmittedInstances = SubmittedTriangles = 0;
            if (!grass || !layout || !material || detailed.Length == 0 || simple.Length != detailed.Length ||
                grass.Mode == CoastalGrass.RenderMode.Off || !SystemInfo.supportsInstancing)
                return;
            Camera view = grass.ViewCamera;
            if (!view || !view.isActiveAndEnabled)
                return;
            if (exclusionVersion != grass.ExclusionVersion)
                Plant();
            Submit(view);
        }

        // Tira as flores das clareiras (o corpo na virada do dia, por exemplo).
        private void Plant()
        {
            exclusionVersion = grass.ExclusionVersion;
            CoastalGrassLayout.Cell[] cells = layout.Cells;
            planted ??= new Matrix4x4[cells.Length][][];
            var kept = new List<Matrix4x4>();
            for (int c = 0; c < cells.Length; c++)
            {
                CoastalGrassLayout.Batch[] batches = cells[c].Batches;
                planted[c] ??= new Matrix4x4[batches.Length][];
                for (int b = 0; b < batches.Length; b++)
                {
                    kept.Clear();
                    foreach (Matrix4x4 matrix in batches[b].Instances)
                        if (!grass.IsExcluded(matrix.GetColumn(3)))
                            kept.Add(matrix);
                    planted[c][b] = kept.Count == batches[b].Instances.Length ? batches[b].Instances : kept.ToArray();
                }
            }
        }

        private void Submit(Camera view)
        {
            // Na câmera de cima, a distância não encolhe as flores: a versão completa vale para a tela inteira.
            reach = view.orthographic ? drawDistance : drawDistance * CoastalGrass.DistantReach;
            float near = view.orthographic ? drawDistance : detailDistance * Mathf.Clamp(58f / Mathf.Max(1f, view.fieldOfView), 1f, 2f);
            Vector3 eye = view.transform.position;
            GeometryUtility.CalculateFrustumPlanes(view, planes);
            CoastalGrass.ApplyAmbient(plain);
            CoastalGrass.ApplyAmbient(lit);
            var render = new RenderParams(material)
            {
                camera = view,
                layer = gameObject.layer,
                receiveShadows = true,
                lightProbeUsage = LightProbeUsage.Off,
                reflectionProbeUsage = ReflectionProbeUsage.Off,
                motionVectorMode = MotionVectorGenerationMode.ForceNoMotion
            };

            CoastalGrassLayout.Cell[] cells = layout.Cells;
            for (int c = 0; c < cells.Length; c++)
            {
                Bounds bounds = cells[c].Bounds;
                float closest = Mathf.Sqrt(bounds.SqrDistance(eye));
                if (closest > reach + Fade || !GeometryUtility.TestPlanesAABB(planes, bounds))
                    continue;

                float farthest = Vector3.Max(bounds.max - eye, eye - bounds.min).magnitude;
                MaterialPropertyBlock block = grass.ApplyLights(bounds, plain, lit, out int lights);
                for (int b = 0; b < planted[c].Length; b++)
                {
                    int species = cells[c].Batches[b].MeshIndex;
                    if (closest < near + Fade)
                        Queue(ref render, species, planted[c][b], bounds, block, near, lights > 0);
                    if (near < reach && farthest > near)
                        Queue(ref render, detailed.Length + species, planted[c][b], bounds, block, near, lights > 0);
                }
            }

            for (int i = 0; i < submissions.Length; i++)
                Draw(ref render, i, plain, near);
        }

        private void Queue(ref RenderParams render, int index, Matrix4x4[] matrices, Bounds bounds,
            MaterialPropertyBlock block, float near, bool localized)
        {
            Submission submission = submissions[index];
            if (localized)
                Draw(ref render, index, plain, near);
            for (int offset = 0; offset < matrices.Length;)
            {
                int count = Mathf.Min(matrices.Length - offset, MaxSubmission - submission.Count);
                if (submission.Count == 0)
                    submission.Bounds = bounds;
                else
                    submission.Bounds.Encapsulate(bounds);
                Array.Copy(matrices, offset, submission.Matrices, submission.Count, count);
                offset += count;
                submission.Count += count;
                if (submission.Count == MaxSubmission)
                    Draw(ref render, index, block, near);
            }
            if (localized)
                Draw(ref render, index, block, near);
        }

        private void Draw(ref RenderParams render, int index, MaterialPropertyBlock block, float near)
        {
            Submission submission = submissions[index];
            if (submission.Count == 0)
                return;
            bool detail = index < detailed.Length;
            Mesh mesh = detail ? detailed[index] : simple[index - detailed.Length];
            block.SetVector(LodId, detail ? new Vector4(-2f, -1f, near, near + Fade)
                : new Vector4(near, near + Fade, reach - Fade, reach));
            render.worldBounds = submission.Bounds;
            render.matProps = block;
            render.shadowCastingMode = castShadows && detail ? ShadowCastingMode.On : ShadowCastingMode.Off;
            Graphics.RenderMeshInstanced(render, mesh, 0, submission.Matrices, submission.Count);
            SubmittedInstances += submission.Count;
            SubmittedTriangles += submission.Count * (int)(mesh.GetIndexCount(0) / 3);
            submission.Count = 0;
        }

#if UNITY_EDITOR
        public void Configure(CoastalGrass source, CoastalGrassLayout baked, Material flowers, Mesh[] full, Mesh[] light)
        {
            grass = source;
            layout = baked;
            material = flowers;
            detailed = full;
            simple = light;
        }
#endif
    }
}
