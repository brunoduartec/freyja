using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    // Dados planos de um candidato de interacao. Mantem o seletor puro e testavel sem instancias de SmartObject.
    public readonly struct PlayerInteractionCandidate
    {
        public PlayerInteractionCandidate(string objectId, string slotId, Vector3 position, bool available)
        {
            ObjectId = objectId;
            SlotId = slotId;
            Position = position;
            Available = available;
        }

        public string ObjectId { get; }
        public string SlotId { get; }
        public Vector3 Position { get; }
        public bool Available { get; }
    }

    // Escolhe o alvo de interacao do jogador. Usa distancia planar (XZ) ate o approach do slot.
    public static class PlayerInteractionSelector
    {
        public const float SwitchHysteresis = 0.25f;

        // Retorna o indice do candidato escolhido ou -1. O alvo atual (identificado por ObjectId/SlotId)
        // so e trocado quando o novo estiver pelo menos SwitchHysteresis metros mais perto.
        public static int Select(Vector3 origin, Vector3 forward, float range, IReadOnlyList<PlayerInteractionCandidate> candidates, string currentObjectId, string currentSlotId)
        {
            if (candidates == null) return -1;

            int best = -1;
            float bestDistance = 0f;
            int current = -1;
            float currentDistance = 0f;

            for (int i = 0; i < candidates.Count; i++)
            {
                PlayerInteractionCandidate candidate = candidates[i];
                if (!candidate.Available || string.IsNullOrEmpty(candidate.ObjectId) || string.IsNullOrEmpty(candidate.SlotId)) continue;

                float distance = PlanarDistance(origin, candidate.Position);
                if (distance > range) continue;

                if (current < 0 && string.Equals(candidate.ObjectId, currentObjectId, System.StringComparison.Ordinal)
                    && string.Equals(candidate.SlotId, currentSlotId, System.StringComparison.Ordinal))
                {
                    current = i;
                    currentDistance = distance;
                }

                if (best < 0 || IsBetter(origin, forward, candidate, distance, candidates[best], bestDistance))
                {
                    best = i;
                    bestDistance = distance;
                }
            }

            if (current >= 0 && best != current && bestDistance > currentDistance - SwitchHysteresis)
                return current;
            return best;
        }

        // Graus fora da frente do jogador que pesam tanto quanto todo o alcance da conversa.
        private const float ConversationAngleWeight = 45f;

        // Custo para escolher com quem conversar em grupo: menor e melhor. Quem esta a frente vence quem esta
        // um pouco mais perto, mas ao lado ou atras.
        public static float ConversationCost(Vector3 origin, Vector3 forward, float range, Vector3 position)
        {
            float angle = Mathf.Acos(Mathf.Clamp(Facing(origin, forward, position), -1f, 1f)) * Mathf.Rad2Deg;
            return PlanarDistance(origin, position) / Mathf.Max(0.01f, range) + angle / ConversationAngleWeight;
        }

        private static bool IsBetter(Vector3 origin, Vector3 forward, PlayerInteractionCandidate candidate, float distance, PlayerInteractionCandidate other, float otherDistance)
        {
            if (distance != otherDistance) return distance < otherDistance;

            // Empate exato de distancia: prefere o que esta mais a frente do jogador.
            float facing = Facing(origin, forward, candidate.Position);
            float otherFacing = Facing(origin, forward, other.Position);
            if (facing != otherFacing) return facing > otherFacing;

            int objectOrder = string.CompareOrdinal(candidate.ObjectId, other.ObjectId);
            if (objectOrder != 0) return objectOrder < 0;
            return string.CompareOrdinal(candidate.SlotId, other.SlotId) < 0;
        }

        private static float PlanarDistance(Vector3 origin, Vector3 position)
        {
            return new Vector2(position.x - origin.x, position.z - origin.z).magnitude;
        }

        private static float Facing(Vector3 origin, Vector3 forward, Vector3 position)
        {
            var planarForward = new Vector2(forward.x, forward.z);
            var toPosition = new Vector2(position.x - origin.x, position.z - origin.z);
            if (planarForward.sqrMagnitude < 1e-6f || toPosition.sqrMagnitude < 1e-6f) return 0f;
            return Vector2.Dot(planarForward.normalized, toPosition.normalized);
        }
    }
}
