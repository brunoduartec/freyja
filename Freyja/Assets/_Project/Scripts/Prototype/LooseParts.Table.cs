using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    // O que balança em cada modelo, conferido malha a malha. Quem não está aqui fica como veio.
    // Medidas em % da altura da malha, em (direita, cima, frente), a partir da cabeça (cabelo e mochila) ou do quadril (saia).
    internal sealed partial class LooseParts
    {
        private enum Kind { Hair, Skirt, Pack }

        private sealed class Box
        {
            public Vector3 Min, Max;
            public float Root, Tip; // onde o peso é 0 e onde é 1
            public int Axis = 1;
        }

        private sealed class Part
        {
            public Kind Kind;
            public Box[] Boxes;
            public Vector3 Pivot;
            public float Back, Front, Side; // limites em graus: ponta para trás, para a frente e para os lados
            public float Hertz, Damping, Length;
        }

        private static Box Area(float x0, float x1, float y0, float y1, float z0, float z1, float root, float tip, int axis = 1) =>
            new Box { Min = new Vector3(x0, y0, z0), Max = new Vector3(x1, y1, z1), Root = root, Tip = tip, Axis = axis };

        private static Part Hair(float rootY, float pivotZ, float back, float front, float side, params Box[] boxes) => new Part
        {
            Kind = Kind.Hair, Boxes = boxes, Pivot = new Vector3(0f, rootY, pivotZ),
            Back = back, Front = front, Side = side, Hertz = 1.8f, Damping = .25f, Length = .3f
        };

        // Cabeleira comprida: atrás da cabeça e dos lados, sem o rosto.
        private static Part Mane(float low) => Hair(9f, -4f, 6f, 2.5f, 4f,
            Area(-17f, 17f, low, 14f, -22f, -2.5f, 9f, -3f),
            Area(-17f, -6.5f, low, 14f, -3f, 3f, 9f, -3f),
            Area(6.5f, 17f, low, 14f, -3f, 3f, 9f, -3f));

        private static Part Skirt(float waist, float hem) => new Part
        {
            Kind = Kind.Skirt, Boxes = new[] { Area(-22f, 22f, hem - 1f, waist, -22f, 22f, waist, hem) },
            Pivot = new Vector3(0f, waist, 0f), Back = 5f, Front = 5f, Side = 4f, Hertz = 1.5f, Damping = .35f, Length = .5f
        };

        private static readonly Dictionary<string, Part[]> Models = new Dictionary<string, Part[]>
        {
            ["Protagonista"] = new[]
            {
                new Part
                {
                    Kind = Kind.Pack, Boxes = new[] { Area(-13f, 13f, -27f, 0f, -17f, -6f, 0f, -1f) },
                    Pivot = new Vector3(0f, -3f, -6f), Back = 6f, Front = 1f, Side = 3f, Hertz = 2.5f, Damping = .4f, Length = .4f
                }
            },
            ["AmigaCoral"] = new[] { Mane(-9f) },
            ["LuanaBatista"] = new[] { Mane(-9f) },
            ["HelenaBatista"] = new[] { Mane(-8f), Skirt(-7f, -33f) },
            ["DudaNeves"] = new[] { Hair(9f, -4f, 6f, 6f, 6f, Area(-20f, 20f, 0f, 20f, -20f, -4f, -4f, -10f, 2)) },
            ["LidiaPires"] = new[] { Hair(1f, -4f, 7f, 2f, 6f, Area(-8f, 8f, -11f, 2f, -13f, -3.5f, 1f, -7f)) },
            // Tranças sobre o peito: quase nada para trás, para não entrar na roupa.
            ["BiaPires"] = new[] { Hair(-1f, 1f, 1.5f, 6f, 3f, Area(-11f, 11f, -20f, -1f, -1f, 13f, -1f, -13f)) },
            ["DalvaSeixas"] = new[] { Hair(-2f, 3f, 1.5f, 6f, 3f, Area(-13f, -1.5f, -21f, -1f, 0f, 15f, -2f, -15f)), Skirt(6f, -31f) },
            ["RosaMarcal"] = new[] { Hair(-1f, 3f, 1.5f, 6f, 3f, Area(-12f, -1.5f, -19f, -1f, -1f, 15f, -1f, -14f)), Skirt(5f, -31f) },
            ["AmeliaFaria"] = new[] { Skirt(-2f, -30f) },
            ["ElisaNeves"] = new[] { Skirt(6f, -38f) },
            ["JoanaNogueira"] = new[] { Skirt(7f, -38f) },
            ["Teresa"] = new[] { Skirt(-2f, -36f) },
            ["ClaraFaria"] = new[] { Skirt(8f, -19f) }
        };
    }
}
