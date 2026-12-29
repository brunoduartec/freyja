using UnityEngine;

namespace Freyja.Environment
{
    /// <summary>Posição e inclinação de um barco sobre a mesma onda desenhada por IslandWater.shader.</summary>
    internal static class SeaSwell
    {
        private static readonly int Hulls = Shader.PropertyToID("_FreyjaHulls"), HullCount = Shader.PropertyToID("_FreyjaHullCount");
        private static readonly Vector4[] afloat = new Vector4[8];
        private static readonly Transform[] boats = new Transform[8];
        private static int count, frame = -1;

        /// <param name="bow">Lado da proa no eixo do barco. Padrão: +Z.</param>
        public static void Float(Transform boat, Vector3 berth, Quaternion heading, float amplitude, float time,
            float tilt = 1f, Vector3 bow = default)
        {
            Mark(boat, berth, heading * (bow == default ? Vector3.forward : bow));
            float a = .43f * berth.x + .20f * berth.z - 1.04f * time;
            float b = -.19f * berth.x + .36f * berth.z - .76f * time;
            float height = amplitude * (.72f * Mathf.Sin(a) + .28f * Mathf.Sin(b));
            float da = amplitude * .72f * Mathf.Cos(a) * tilt;
            float db = amplitude * .28f * Mathf.Cos(b) * tilt;
            var normal = new Vector3(-.43f * da + .19f * db, 1, -.20f * da - .36f * db);
            boat.SetPositionAndRotation(berth + Vector3.up * height,
                Quaternion.FromToRotation(Vector3.up, normal.normalized) * heading);
        }

        // A onda que bate em pedra e pilar respinga; no casco, que sobe com ela, os pingos caíam dentro do barco.
        private static void Mark(Transform boat, Vector3 place, Vector3 bow)
        {
            if (frame != Time.frameCount)
            {
                frame = Time.frameCount;
                count = 0;
            }
            // O mesmo barco pode ser posicionado mais de uma vez no quadro: vale a última.
            int slot = System.Array.IndexOf(boats, boat, 0, count);
            if (slot < 0 && count == boats.Length) return;
            if (slot < 0) boats[slot = count++] = boat;
            afloat[slot] = new Vector4(place.x, place.z, bow.x, bow.z);
            Shader.SetGlobalVectorArray(Hulls, afloat);
            Shader.SetGlobalFloat(HullCount, count);
        }
    }
}
