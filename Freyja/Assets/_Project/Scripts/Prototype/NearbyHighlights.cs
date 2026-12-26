using System;
using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>Um objeto que pode ganhar o contorno fraco.</summary>
    internal readonly struct HighlightCandidate
    {
        internal readonly Transform Thing;
        /// <summary>Onde se age nele: é daqui que se medem distância e parede.</summary>
        internal readonly Vector3 Place;
        /// <summary>Há ação disponível agora.</summary>
        internal readonly bool Open;

        internal HighlightCandidate(Transform thing, Vector3 place, bool open)
        {
            Thing = thing;
            Place = place;
            Open = open;
        }
    }

    /// <summary>Quais objetos em volta de Nilo ganham o contorno fraco, além do que a placa anuncia.</summary>
    internal static class NearbyHighlights
    {
        internal const float Range = 6f;
        internal const int Limit = 8;
        private const float FadeFrom = 4f, Faint = .4f;

        /// <summary>Opacidade pela distância: some devagar até o limite do alcance.</summary>
        internal static float Alpha(float distance) => Faint * Mathf.Clamp01((Range - distance) / (Range - FadeFrom));

        /// <summary>Deixa em <paramref name="chosen"/> os mais próximos, sem repetir objeto.</summary>
        /// <param name="announced">Já tem o contorno cheio.</param>
        /// <param name="sameRoom">O ponto está do mesmo lado das paredes que Nilo.</param>
        internal static void Select(Vector3 player, List<HighlightCandidate> all, Transform announced,
            Func<Vector3, bool> sameRoom, List<HighlightCandidate> chosen)
        {
            chosen.Clear();
            foreach (HighlightCandidate each in all)
            {
                if (!each.Open || each.Thing == null || each.Thing == announced || !each.Thing.gameObject.activeInHierarchy) continue;
                float distance = (each.Place - player).sqrMagnitude;
                if (distance > Range * Range || !sameRoom(each.Place)) continue;
                int at = 0, same = -1;
                for (int i = 0; i < chosen.Count; i++)
                {
                    if (chosen[i].Thing == each.Thing) same = i;
                    if ((chosen[i].Place - player).sqrMagnitude <= distance) at = i + 1;
                }
                if (same >= 0)
                {
                    // Dois pontos no mesmo objeto, como os três vãos do degrau: vale o mais próximo.
                    if (same < at) continue;
                    chosen.RemoveAt(same);
                }
                if (at >= Limit) continue;
                chosen.Insert(at, each);
                if (chosen.Count > Limit) chosen.RemoveAt(Limit);
            }
        }
    }
}
