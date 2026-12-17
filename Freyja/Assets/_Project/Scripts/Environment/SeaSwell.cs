using UnityEngine;

namespace Freyja.Environment
{
    /// <summary>Posição e inclinação de um barco sobre a mesma onda desenhada por IslandWater.shader.</summary>
    internal static class SeaSwell
    {
        public static void Float(Transform boat, Vector3 berth, Quaternion heading, float amplitude, float time,
            float tilt = 1f)
        {
            float a = .43f * berth.x + .20f * berth.z - 1.04f * time;
            float b = -.19f * berth.x + .36f * berth.z - .76f * time;
            float height = amplitude * (.72f * Mathf.Sin(a) + .28f * Mathf.Sin(b));
            float da = amplitude * .72f * Mathf.Cos(a) * tilt;
            float db = amplitude * .28f * Mathf.Cos(b) * tilt;
            var normal = new Vector3(-.43f * da + .19f * db, 1, -.20f * da - .36f * db);
            boat.SetPositionAndRotation(berth + Vector3.up * height,
                Quaternion.FromToRotation(Vector3.up, normal.normalized) * heading);
        }
    }
}
