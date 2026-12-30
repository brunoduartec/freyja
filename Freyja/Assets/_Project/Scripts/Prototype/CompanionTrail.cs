using System;
using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>Caminho andado por Nilo (spec 244). Quem o segue passa por onde ele passou.</summary>
    public sealed class CompanionTrail
    {
        public const float Spacing = .4f;
        // Um passo maior que isto é salto ou troca de lugar: o caminho recomeça.
        public const float Break = 1.5f;
        private const int Capacity = 80;

        private readonly List<Vector3> points = new List<Vector3>(Capacity + 1);

        public int Count => points.Count;

        public IReadOnlyList<Vector3> Points => points;

        public void Clear() => points.Clear();

        public void Restore(IEnumerable<Vector3> walked)
        {
            points.Clear();
            points.AddRange(walked);
        }

        public void Record(Vector3 point)
        {
            if (points.Count > 0)
            {
                float step = (point - points[points.Count - 1]).sqrMagnitude;
                if (step < Spacing * Spacing) return;
                if (step > Break * Break) points.Clear();
            }
            points.Add(point);
            if (points.Count > Capacity) points.RemoveAt(0);
        }

        /// <summary>
        /// Ponto do caminho a esta distância de <paramref name="from"/>, em linha reta: ir e voltar no mesmo lugar
        /// não deixa ninguém em cima de Nilo. <paramref name="heading"/> aponta para onde ele seguiu.
        /// </summary>
        public bool Behind(Vector3 from, float distance, out Vector3 point, out Vector3 heading)
        {
            Vector3 newer = from;
            for (int i = points.Count - 1; i >= 0; i--)
            {
                Vector3 older = points[i];
                float reach = Flat(older - from).magnitude;
                if (reach >= distance)
                {
                    float near = Flat(newer - from).magnitude;
                    float share = reach - near > .001f ? Mathf.Clamp01((distance - near) / (reach - near)) : 1f;
                    point = Vector3.Lerp(newer, older, share);
                    heading = Flat(newer - older).normalized;
                    return true;
                }
                newer = older;
            }
            point = newer;
            heading = Vector3.zero;
            return false;
        }

        /// <summary>O ponto mais recente que passa no teste.</summary>
        public bool Latest(Predicate<Vector3> match, out Vector3 point)
        {
            for (int i = points.Count - 1; i >= 0; i--)
                if (match(points[i]))
                {
                    point = points[i];
                    return true;
                }
            point = default;
            return false;
        }

        public static Vector3 Flat(Vector3 offset) => new Vector3(offset.x, 0f, offset.z);
    }
}
