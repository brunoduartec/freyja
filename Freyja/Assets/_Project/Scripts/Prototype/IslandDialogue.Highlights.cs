using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    // O que há para usar em volta de Nilo, para o contorno fraco. Pessoas ficam de fora.
    public sealed partial class IslandDialogue
    {
        private const float UsePropReach = 1.5f;

        /// <summary>Nilo anda livre: sem tela, conversa, cena ou objeto em uso.</summary>
        internal bool ShowsHighlights => CanExplore && activeUse == null && (cinematics == null || !cinematics.Staged);

        internal Vector3 PlayerPosition => player.position;

        internal void GatherHighlights(List<HighlightCandidate> into)
        {
            if (Missions != null && Missions.isActiveAndEnabled) Missions.GatherHighlights(player.position, into);
            foreach (IslandUse use in islandUses)
                if (use.Prop != null) into.Add(new HighlightCandidate(use.Prop, use.Point.position, true));
            if (inventory != null) inventory.GatherHighlights(into);
            if (Crabs != null && Crabs.Loose is IReadOnlyList<ShoreCrab> crabs)
                foreach (ShoreCrab crab in crabs)
                    into.Add(new HighlightCandidate(crab.transform, crab.transform.position, crab.Catchable));
            if (Lizard != null && Lizard.Takeable)
                into.Add(new HighlightCandidate(Lizard.Animal.transform, Lizard.Position, true));
        }

        /// <summary>A peça de um uso da ilha que está neste ponto, ou nulo.</summary>
        internal Transform UsePropNear(Vector3 place)
        {
            foreach (IslandUse use in islandUses)
                if (use.Prop != null && (use.Point.position - place).sqrMagnitude <= UsePropReach * UsePropReach)
                    return use.Prop;
            return null;
        }
    }
}
