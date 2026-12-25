using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Freyja.NpcScheduling.Unity
{
    /// <summary>
    /// Quadros-chave em laço. Cada chave é um texto "tempo v1 v2 …". Entre duas chaves o valor nunca passa delas,
    /// então a mão não entra na mesa numa curva, e chaves repetidas seguram a pose parada.
    /// </summary>
    internal sealed class CraftTrack
    {
        private readonly float[] times;
        private readonly float[][] values, slopes;
        private readonly float length;

        internal IReadOnlyList<float> Times => times;

        internal static CraftTrack Parse(string[] keys, int width, float length) =>
            keys == null || keys.Length == 0 ? null : new CraftTrack(keys, width, length);

        private CraftTrack(string[] keys, int width, float length)
        {
            if (length <= 0f) throw new ArgumentException("gesto sem duração");
            this.length = length;
            times = new float[keys.Length];
            values = new float[keys.Length][];
            slopes = new float[keys.Length][];
            for (int i = 0; i < keys.Length; i++)
            {
                string[] parts = keys[i].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != width + 1) throw new ArgumentException("chave com número errado de valores: " + keys[i]);
                times[i] = Number(parts[0]);
                if (times[i] < 0f || times[i] >= length || i > 0 && times[i] <= times[i - 1])
                    throw new ArgumentException("chave fora de ordem: " + keys[i]);
                values[i] = new float[width];
                slopes[i] = new float[width];
                for (int v = 0; v < width; v++) values[i][v] = Number(parts[v + 1]);
            }
            for (int i = 0; i < keys.Length && keys.Length > 1; i++)
                for (int v = 0; v < width; v++) slopes[i][v] = Slope(i, v);
        }

        internal void Sample(float time, float[] result)
        {
            int next = 0;
            while (next < times.Length && times[next] <= time) next++;
            int from = (next + times.Length - 1) % times.Length;
            next %= times.Length;
            if (from == next)
            {
                Array.Copy(values[from], result, result.Length);
                return;
            }
            float span = Span(from);
            float t = Mathf.Repeat(time - times[from], length) / span;
            float t2 = t * t, t3 = t2 * t;
            for (int v = 0; v < result.Length; v++)
                result[v] = (2f * t3 - 3f * t2 + 1f) * values[from][v] + (t3 - 2f * t2 + t) * span * slopes[from][v] +
                    (3f * t2 - 2f * t3) * values[next][v] + (t3 - t2) * span * slopes[next][v];
        }

        private float Span(int from) => Mathf.Repeat(times[(from + 1) % times.Length] - times[from], length);

        // Média harmônica das inclinações vizinhas; zero num pico ou numa pausa.
        private float Slope(int key, int v)
        {
            int before = (key + times.Length - 1) % times.Length, after = (key + 1) % times.Length;
            float left = Span(before), right = Span(key);
            float falling = (values[key][v] - values[before][v]) / left;
            float rising = (values[after][v] - values[key][v]) / right;
            if (falling * rising <= 0f) return 0f;
            float a = 2f * right + left, b = right + 2f * left;
            return (a + b) / (a / falling + b / rising);
        }

        internal static float Number(string text) => float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
    }
}
