using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Freyja.Prototype
{
    /// <summary>
    /// Um caranguejo da costa (spec 243). Segue só o próprio ciclo, com gente por perto ou não. O clipe avança pela
    /// distância andada de lado, e um montinho de areia marca onde ele está enterrado.
    /// </summary>
    public sealed class ShoreCrab : MonoBehaviour
    {
        // Distância que o corpo percorre em um ciclo do clipe.
        private const float StrideLength = .083f;
        private const float WalkSpeed = .42f;
        private const float TurnDegrees = 95f;
        private const float BurialDepth = .2f;
        private const float ShakeSpeed = 26f;

        [Tooltip("Pai do modelo: desce e treme sem mexer na pose importada.")]
        [SerializeField] private Transform body;
        [SerializeField] private Animator animator;
        [SerializeField] private AnimationClip walk;
        [SerializeField] private Transform mound;
        [Tooltip("Lado para onde o clipe anda, no eixo X do corpo: 1 ou -1.")]
        [SerializeField] private float clipSide = -1f;

        private CrabColony colony;
        private CrabCycle cycle;
        private Renderer shell;
        private Renderer sand;
        private PlayableGraph graph;
        private AnimationClipPlayable playable;
        private Vector3 moundScale;
        private float stride, side, left, heading, rest;

        internal bool Caught { get; private set; }
        /// <summary>À mostra e solto.</summary>
        internal bool Catchable => !Caught && cycle != null && cycle.Showing;
        internal CrabPhase Phase => cycle.Phase;

        internal void Settle(CrabColony owner, CrabCycle rhythm, Vector3 place)
        {
            colony = owner;
            cycle = rhythm;
            shell = animator.GetComponentInChildren<Renderer>();
            sand = mound.GetComponentInChildren<Renderer>();
            moundScale = mound.localScale;
            heading = Random.Range(0f, 360f);
            Place(place);
            Pose();
        }

        private void OnEnable()
        {
            graph = PlayableGraph.Create(nameof(ShoreCrab));
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            playable = AnimationClipPlayable.Create(graph, walk);
            AnimationPlayableOutput.Create(graph, "Crab locomotion", animator).SetSourcePlayable(playable);
            graph.Play();
            graph.Evaluate();
        }

        private void OnDisable()
        {
            if (graph.IsValid()) graph.Destroy();
        }

        /// <summary>Some da praia até o grupo se recompor.</summary>
        internal void Catch()
        {
            Caught = true;
            shell.enabled = sand.enabled = false;
        }

        /// <summary>Volta enterrado em outro ponto da areia.</summary>
        internal void Return(Vector3 place)
        {
            Caught = false;
            cycle.Bury();
            Place(place);
            Pose();
        }

        private void Update()
        {
            if (Caught || cycle == null || colony.Paused) return;
            CrabPhase before = cycle.Phase;
            cycle.Advance(Time.deltaTime);
            if (cycle.Phase == CrabPhase.Exposed)
            {
                if (before != CrabPhase.Exposed) left = rest = 0f;
                Wander(Time.deltaTime);
            }
            Pose();
        }

        // Corridinhas de lado com paradas curtas. Entre elas o corpo gira um pouco.
        private void Wander(float seconds)
        {
            if (left <= 0f)
            {
                rest -= seconds;
                if (rest > 0f) return;
                left = Random.Range(.35f, 1.3f);
                side = Random.value < .5f ? -1f : 1f;
                heading += Random.Range(-TurnDegrees, TurnDegrees) * .5f;
                rest = Random.Range(.25f, 1.1f);
            }
            float step = Mathf.Min(left, WalkSpeed * seconds);
            Vector3 next = transform.position + Quaternion.Euler(0f, heading, 0f) * Vector3.right * (side * step);
            if (!colony.IsShore(next))
            {
                // Fim da areia: descansa e tenta outro rumo.
                left = 0f;
                heading += 180f;
                return;
            }
            left -= step;
            stride = Mathf.Repeat(stride + step * side * clipSide, StrideLength);
            Place(next);
        }

        private void Place(Vector3 point)
        {
            Vector3 up = colony.Ground(ref point);
            transform.SetPositionAndRotation(point, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, heading, 0f));
        }

        private void Pose()
        {
            float depth = cycle.Depth;
            bool digging = depth > 0f && depth < 1f;
            shell.enabled = depth < 1f;
            sand.enabled = depth > .05f;
            // Enterra remexendo: treme de lado enquanto desce.
            float shake = digging ? Mathf.Sin(Time.time * ShakeSpeed) : 0f;
            body.localPosition = new Vector3(shake * .012f, -BurialDepth * Mathf.SmoothStep(0f, 1f, depth), 0f);
            body.localRotation = Quaternion.Euler(0f, shake * 5f, 0f);
            mound.localScale = moundScale * Mathf.SmoothStep(.35f, 1f, depth);
            if (!shell.isVisible || !graph.IsValid()) return;
            float phase = digging ? Mathf.Repeat(Time.time * 2.4f, 1f) : stride / StrideLength;
            playable.SetTime(walk.length * phase);
            graph.Evaluate();
        }
    }
}
