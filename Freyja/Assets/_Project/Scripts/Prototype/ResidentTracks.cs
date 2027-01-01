using System.Collections.Generic;
using Freyja.NpcScheduling.Unity;
using Freyja.Prototype.Cinematics;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Pegadas dos moradores na areia e na terra, do tamanho de cada um. O rastro fica mesmo sem ninguém olhando: dá para
    /// ver depois que alguém passou e para onde foi.
    /// </summary>
    [DefaultExecutionOrder(95)] // depois de todos andarem, junto com os passos de Nilo
    [DisallowMultipleComponent]
    internal sealed class ResidentTracks : MonoBehaviour
    {
        private const float Smallest = .65f, Largest = 1.15f;

        private sealed class Walker
        {
            public NpcActivityController Routine;
            public float Size;
            public GroundMarks.Gait Gait;
        }

        private readonly List<Walker> walkers = new List<Walker>();
        private CinematicDirector scenes;
        private IslandInterfacePanels panels;

        internal void Init(CinematicDirector director, IslandInterfacePanels owner)
        {
            scenes = director;
            panels = owner;
        }

        /// <summary>Tamanho do pé em relação ao de Nilo, pela altura dos dois.</summary>
        internal static float Size(float height, float reference) =>
            height <= 0f || reference <= 0f ? 1f : Mathf.Clamp(height / reference, Smallest, Largest);

        private void LateUpdate()
        {
            // Numa cena o elenco é posto no lugar, e não anda até ele.
            if (scenes == null || panels == null || panels.Player == null || scenes.Staged) return;
            if (walkers.Count == 0) Gather();
            foreach (Walker walker in walkers)
            {
                if (walker.Routine == null || !walker.Routine.gameObject.activeInHierarchy) continue;
                bool escort = scenes.Party != null && scenes.Party.Escorts(walker.Routine);
                GroundMarks.Walk(ref walker.Gait, walker.Routine.transform, walker.Size, escort);
            }
        }

        private void Gather()
        {
            float reference = Height(panels.Player);
            foreach (NpcActivityController routine in FindObjectsByType<NpcActivityController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                walkers.Add(new Walker { Routine = routine, Size = Size(Height(routine.transform), reference) });
        }

        private static float Height(Transform body)
        {
            foreach (Animator animator in body.GetComponentsInChildren<Animator>(true))
                if (animator.isHuman) return animator.humanScale * animator.transform.lossyScale.y;
            return 0f;
        }
    }
}
