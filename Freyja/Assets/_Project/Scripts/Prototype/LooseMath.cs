using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>Um eixo de mola amortecida com limite. Estável em qualquer intervalo de quadro.</summary>
    internal struct LooseSpring
    {
        private const float MaxStep = 1f / 120f, MaxFrame = .1f;
        public float Value, Speed;

        /// <param name="target">Repouso do momento: o arrasto de quem anda.</param>
        /// <param name="push">Aceleração de fora, na unidade do valor por s².</param>
        public void Step(float target, float push, float hertz, float damping, float min, float max, float dt)
        {
            if (!(dt > 0f)) return; // jogo parado
            dt = Mathf.Min(dt, MaxFrame);
            int steps = Mathf.CeilToInt(dt / MaxStep);
            float step = dt / steps, omega = 2f * Mathf.PI * hertz;
            for (int i = 0; i < steps; i++)
            {
                Speed += (omega * omega * (target - Value) - 2f * damping * omega * Speed + push) * step;
                Value += Speed * step;
                if (Value > max) { Value = max; Speed = Mathf.Min(Speed, 0f); }
                else if (Value < min) { Value = min; Speed = Mathf.Max(Speed, 0f); }
            }
        }
    }

    /// <summary>Velocidade e aceleração de um ponto que anda. Salto grande é teleporte e não empurra nada.</summary>
    internal struct LooseTracker
    {
        private const float TeleportSpeed = 12f, TeleportStep = .5f, Blur = .06f, MaxPush = 15f;
        private Vector3 last, velocity;
        private bool tracking;

        public void Reset() => tracking = false;

        /// <returns>Falso quando não há história: primeiro quadro ou teleporte.</returns>
        public bool Track(Vector3 point, float dt, out Vector3 speed, out Vector3 push)
        {
            speed = velocity;
            push = Vector3.zero;
            if (!(dt > 0f)) return tracking;
            Vector3 moved = point - last;
            last = point;
            if (!tracking || moved.magnitude > Mathf.Max(TeleportStep, TeleportSpeed * dt))
            {
                tracking = true;
                speed = velocity = Vector3.zero;
                return false;
            }
            // Suaviza o tremor da animação antes de derivar.
            Vector3 next = Vector3.Lerp(velocity, moved / dt, 1f - Mathf.Exp(-dt / Blur));
            push = Vector3.ClampMagnitude((next - velocity) / dt, MaxPush);
            speed = velocity = next;
            return true;
        }
    }

    /// <summary>Peso de cada ponto das partes soltas.</summary>
    internal static class LooseMath
    {
        /// <summary>0 em 'from', 1 em 'to', sem degrau. 'to' pode ser menor que 'from'.</summary>
        internal static float Smooth(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Dentro da faixa, com borda macia.</summary>
        internal static float Band(float value, float low, float high) =>
            Smooth(low - 1f, low + .5f, value) * (1f - Smooth(high - .5f, high + 1f, value));

        /// <summary>Gira em torno do eixo, pela fórmula de Rodrigues.</summary>
        internal static Vector3 Rotate(Vector3 point, Vector3 axis, float degrees)
        {
            axis = axis.normalized;
            float cos = Mathf.Cos(degrees * Mathf.Deg2Rad), sin = Mathf.Sin(degrees * Mathf.Deg2Rad);
            return point * cos + Vector3.Cross(axis, point) * sin + axis * (Vector3.Dot(axis, point) * (1f - cos));
        }

        /// <summary>Junta os vértices que a emenda de textura separou.</summary>
        internal static int[] Weld(Vector3[] points, float grain, out int count)
        {
            var first = new Dictionary<Vector3Int, int>(points.Length);
            var same = new int[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                var key = Vector3Int.RoundToInt(points[i] / grain);
                if (!first.TryGetValue(key, out same[i])) first.Add(key, same[i] = first.Count);
            }
            count = first.Count;
            return same;
        }

        /// <summary>Média por ponto soldado e mistura com os vizinhos, para a borda não rasgar.</summary>
        internal static float[] Relax(float[] weights, int[] same, int count, int[] triangles, int passes)
        {
            var value = new float[count];
            var copies = new int[count];
            for (int i = 0; i < weights.Length; i++)
            {
                value[same[i]] += weights[i];
                copies[same[i]]++;
            }
            for (int i = 0; i < count; i++) value[i] /= Mathf.Max(1, copies[i]);

            var edges = new HashSet<long>();
            for (int i = 0; i < triangles.Length; i++)
            {
                int a = same[triangles[i]], b = same[triangles[i % 3 == 2 ? i - 2 : i + 1]];
                if (a != b) edges.Add((long)Mathf.Min(a, b) << 32 | (uint)Mathf.Max(a, b));
            }
            var sum = new float[count];
            var degree = new int[count];
            for (int pass = 0; pass < passes; pass++)
            {
                System.Array.Clear(sum, 0, count);
                System.Array.Clear(degree, 0, count);
                foreach (long edge in edges)
                {
                    int a = (int)(edge >> 32), b = (int)edge;
                    sum[a] += value[b];
                    sum[b] += value[a];
                    degree[a]++;
                    degree[b]++;
                }
                for (int i = 0; i < count; i++)
                    if (degree[i] > 0) value[i] = .5f * (value[i] + sum[i] / degree[i]);
            }
            var result = new float[weights.Length];
            for (int i = 0; i < result.Length; i++) result[i] = value[same[i]];
            return result;
        }
    }
}
