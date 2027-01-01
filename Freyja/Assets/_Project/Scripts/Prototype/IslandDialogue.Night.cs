using System.Collections.Generic;
using Freyja.NpcScheduling.Unity;
using UnityEngine;

namespace Freyja.Prototype
{
    // O que a noite da spec 258 usa das pessoas da ilha.
    public sealed partial class IslandDialogue
    {
        private bool AtNight => cinematics != null && cinematics.AtNight;

        /// <summary>O corpo de cada morador vivo, menos Joaquim, que passa a noite acordado. Inclui Lara e Breno.</summary>
        internal IEnumerable<GameObject> Bodies()
        {
            foreach (Resident resident in residents)
            {
                if (resident.Anchor == null || resident.Name == "Joaquim Neves" || IsDeadResident(resident.Name)) continue;
                var routine = resident.Anchor.GetComponentInParent<NpcActivityController>(true);
                yield return routine != null ? routine.gameObject : resident.Anchor.gameObject;
            }
        }
    }
}
