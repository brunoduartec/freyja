using System;
using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Studio.Actions
{
    // Biblioteca única de ações Studio (spec 115). Guarda só definições; o estado de execução fica no NPC.
    // Os NPCs resolvem ações por ActionId nesta biblioteca, sem listar cada ação manualmente.
    public sealed class StudioActionLibrary : ScriptableObject
    {
        [SerializeField] private List<StudioAction> actions = new List<StudioAction>();

        public IReadOnlyList<StudioAction> Actions
        {
            get
            {
                Compact();
                return actions;
            }
        }

        // Registra ou atualiza pelo ActionId. Duplicata do mesmo ID é substituída, nunca acrescentada.
        public bool TryRegister(StudioAction action, out string reason)
        {
            reason = null;
            if (!action || string.IsNullOrWhiteSpace(action.ActionId))
            {
                reason = "studio_action_invalid";
                return false;
            }
            Compact();
            int index = IndexOf(action.ActionId);
            if (index >= 0) actions[index] = action;
            else actions.Add(action);
            return true;
        }

        // Remove pelo ActionId. Ação usada por atividade publicada não sai da biblioteca.
        public bool TryRemove(string actionId, bool publishedUse, out string reason)
        {
            reason = null;
            Compact();
            int index = IndexOf(actionId);
            if (index < 0)
            {
                reason = "studio_action_not_registered";
                return false;
            }
            if (publishedUse)
            {
                reason = "studio_action_in_use";
                return false;
            }
            actions.RemoveAt(index);
            return true;
        }

        public StudioAction Find(string actionId)
        {
            int index = IndexOf(actionId);
            return index >= 0 ? actions[index] : null;
        }

        private int IndexOf(string actionId)
        {
            if (string.IsNullOrWhiteSpace(actionId)) return -1;
            for (int i = 0; i < actions.Count; i++)
                if (actions[i] && string.Equals(actions[i].ActionId, actionId, StringComparison.Ordinal)) return i;
            return -1;
        }

        private void Compact() => actions.RemoveAll(a => a == null);
    }
}
