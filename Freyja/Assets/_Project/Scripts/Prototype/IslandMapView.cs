using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Vista do mapa ilustrado (spec 241), na direção da câmera do jogo. O desenho e as marcações usam a mesma
    /// conta, por isso um lugar da cena cai no mesmo ponto do papel.
    /// </summary>
    public static class IslandMapView
    {
        public const float Pitch = 35.26f, Yaw = 45f;
        /// <summary>Metros da vista cobertos pelo desenho.</summary>
        public const float Width = 146f, Height = 109.5f;
        private static readonly Vector3 Origin = new(400f, 0f, 0f);
        private static readonly Vector2 Center = new(-11f, 9.2f);

        public static readonly Quaternion Rotation = Quaternion.Euler(Pitch, Yaw, 0f);
        public static readonly Vector3 Right = Rotation * Vector3.right, Up = Rotation * Vector3.up,
            Forward = Rotation * Vector3.forward;

        /// <summary>Ponto da cena que fica no meio do desenho.</summary>
        public static Vector3 Middle => Origin + Right * Center.x + Up * Center.y;

        /// <summary>Lugar no desenho, de 0 a 1, com y para cima.</summary>
        public static Vector2 Project(Vector3 world)
        {
            Vector3 offset = world - Middle;
            return new Vector2(Vector3.Dot(offset, Right) / Width + .5f, Vector3.Dot(offset, Up) / Height + .5f);
        }
    }
}
