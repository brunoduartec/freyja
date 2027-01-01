using Freyja.Prototype.Missions;
using UnityEngine;

namespace Freyja.Prototype
{
    // O que dá para mexer na ilha só por mexer (IslandTouches). Cede o botão a qualquer pessoa, pista, item ou tarefa.
    public sealed partial class IslandDialogue
    {
        internal bool OffersTouch => nearbySpot != null && nearbySpot.Idle;

        private MissionSpot FindTouch() =>
            nearby != null || lizardFirst || CrabInReach || nearbyPickup != null || nearbyUse != null || DoorAtHand != null ||
            Missions == null || !Missions.isActiveAndEnabled ? null : Missions.Get<IslandTouches>()?.Nearest(player.position, player.forward);

        /// <summary>Alguém da ilha já ocupa este lugar.</summary>
        internal bool SomeoneAt(Vector3 place, float reach)
        {
            foreach (Resident resident in residents)
                if (resident.Anchor != null && resident.Anchor.gameObject.activeInHierarchy &&
                    (resident.Anchor.position - place).sqrMagnitude < reach * reach) return true;
            return false;
        }

        // Da entrada da mina e da ilhota, a luneta não diz o nome: achar as duas é parte da história.
        private const float SightDegrees = 3.2f, SightFrom = 14f;

        /// <summary>O lugar que está no meio da luneta, ou nulo.</summary>
        internal string Sighted(Vector3 eye, Vector3 way)
        {
            string best = null;
            float closest = SightDegrees;
            foreach (Landmark place in Landmarks)
            {
                if (place.Name == Mine || place.Name == Islet) continue;
                Vector3 line = place.Position + Vector3.up * 2.5f - eye;
                float angle = Vector3.Angle(way, line);
                if (line.magnitude < SightFrom || angle >= closest) continue;
                // Um morro no meio do caminho esconde; a parede do próprio lugar, não.
                if (Physics.Raycast(eye, line.normalized, out RaycastHit hit, line.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    line.magnitude - hit.distance > 9f) continue;
                closest = angle;
                best = place.Name;
            }
            return best;
        }

        internal bool KnowsPlace(string name) => namedPlaces.Contains(name);
    }
}
