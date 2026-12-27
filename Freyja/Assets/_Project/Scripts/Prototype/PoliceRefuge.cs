using System;
using UnityEngine;
using UnityEngine.AI;

namespace Freyja.Prototype
{
    internal sealed class PoliceRefuge
    {
        private BuildingReveal house, checkedRoom;
        private bool fits;
        private Vector3 safe;
        internal Func<string, bool> IsOpen { private get; set; }

        internal bool Shelters(BuildingReveal building) =>
            building != null && (HouseAccess.IsPrivate(building.DisplayName)
                ? IsOpen?.Invoke(building.DisplayName) == true
                : building.DisplayName.IndexOf("escola", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    building.DisplayName.IndexOf("salão", StringComparison.OrdinalIgnoreCase) >= 0);

        internal void Remember(Vector3 feet, BuildingReveal building)
        {
            if (!Shelters(building) || !Ground(feet, .55f, out var point) || BuildingReveal.At(point) != building) return;
            if (building == house && (point - safe).sqrMagnitude < .75f * .75f) return;
            // Para um retorno em grupo, uma sala estreita continua sendo esconderijo,
            // mas o último ponto de reencontro precisa comportar os três.
            if (checkedRoom != building)
            {
                checkedRoom = building;
                fits = CompanionParty.FreeArea(building) >= CompanionParty.RoomForThree;
            }
            if (!fits || !ClearAt(point)) return;
            house = building;
            safe = point;
        }

        internal Vector3 Resolve()
        {
            if (Shelters(house) && BuildingReveal.At(safe) == house && ClearAt(safe)) return safe;
            return PoliceDock.Cover;
        }

        internal static bool Ground(Vector3 point, float radius, out Vector3 position)
        {
            bool found = NavMesh.SamplePosition(point, out var hit, radius, NavMesh.AllAreas);
            position = hit.position;
            return found;
        }

        private static bool ClearAt(Vector3 point) =>
            !Physics.CheckCapsule(point + Vector3.up * .4f, point + Vector3.up * 1.45f, .23f,
                LayerMask.GetMask("CaisSolid"), QueryTriggerInteraction.Ignore);
    }
}
