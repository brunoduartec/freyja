using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>Um lugar de que a dupla se afasta enquanto dura um desafio.</summary>
    internal readonly struct QuietZone
    {
        internal readonly Vector3 Center;
        internal readonly float Radius;
        /// <summary>O desafio já começou: ali dentro, Nilo não é visto.</summary>
        internal readonly bool Hides;

        internal QuietZone(Vector3 center, float radius, bool hides)
        {
            Center = center;
            Radius = radius;
            Hides = hides;
        }

        internal bool Contains(Vector3 point) =>
            Mathf.Abs(point.y - Center.y) < 6f && CompanionTrail.Flat(point - Center).sqrMagnitude <= Radius * Radius;
    }

    /// <summary>Por onde a dupla anda em cada hora dos dias 2 e 3 (spec 249), sem cena.</summary>
    internal static class PoliceRounds
    {
        internal enum Round { Village, Hillside, Shore, Supply, Church }

        internal readonly struct Stop
        {
            internal readonly Vector3 Place;
            /// <summary>Aqui eles param e interrogam quem estiver perto.</summary>
            internal readonly bool Asks;

            internal Stop(float x, float y, float z, bool asks = false)
            {
                Place = new Vector3(x, y, z);
                Asks = asks;
            }
        }

        private static readonly Stop Store = new(371.4f, 2f, -42.3f, true), Ramp = new(395f, 7f, -10.45f), Bend = new(401.75f, 7f, -9.55f),
            School = new(408.6f, 7.1f, -5.1f, true), Steps = new(404.6f, 7f, 2.9f, true), Cistern = new(409.2f, 10.3f, 8.9f, true), Mine = new(405.9f, 19.4f, 36.4f, true),
            Beach = new(417f, 1.7f, -36f, true), Bakery = new(411f, 4f, -20.8f, true), Pier = new(364.1f, 1.52f, -55.4f, true),
            Porch = new(389.4f, 7.1f, -3f, true),
            ChurchDoor = new(395.1f, 13.8f, 18.9f, true), ChurchYard = new(390f, 13.8f, 15f);
        /// <summary>Longe do abrigo do cais, para recomeçar depois de uma captura.</summary>
        internal static readonly Vector3 SchoolDoor = School.Place, SchoolBend = Bend.Place, StoreDoor = Store.Place;

        private static readonly Dictionary<Round, Stop[]> stops = new()
        {
            [Round.Village] = new[] { Store, Ramp, Porch, Bend, School, Steps, Bend, Ramp },
            [Round.Hillside] = new[] { Cistern, Mine },
            [Round.Shore] = new[] { Store, Beach, Bakery, Beach },
            [Round.Supply] = new[] { Pier, Store },
            [Round.Church] = new[] { ChurchDoor, ChurchYard }
        };

        internal static Stop[] Of(Round round) => stops[round];

        /// <summary>O percurso da hora. Chamados ao barco de mantimentos, eles esperam no píer.</summary>
        internal static Round Planned(int day, float hour, bool called)
        {
            if (day >= 3) return called || hour is >= 9f and < 13f ? Round.Supply : hour < 15f ? Round.Village : hour < 16.5f ? Round.Shore : Round.Hillside;
            return hour < 10f ? Round.Village : hour < 12f ? Round.Hillside : hour < 13.5f ? Round.Shore : hour < 16f ? Round.Village : Round.Hillside;
        }

        internal static bool Crosses(Round round, IReadOnlyList<QuietZone> zones)
        {
            foreach (Stop stop in stops[round])
                foreach (QuietZone zone in zones)
                    if (zone.Contains(stop.Place)) return true;
            return false;
        }

        /// <summary>O percurso da hora ou, se ele passa por um desafio, o primeiro que não passa.</summary>
        internal static Round Choose(Round planned, IReadOnlyList<QuietZone> zones)
        {
            if (!Crosses(planned, zones)) return planned;
            foreach (Round other in new[] { Round.Hillside, Round.Shore, Round.Supply, Round.Village })
                if (!Crosses(other, zones)) return other;
            return planned;
        }

        internal static int Nearest(Round round, Vector3 from)
        {
            Stop[] line = stops[round];
            int best = 0;
            for (int i = 1; i < line.Length; i++)
                if ((line[i].Place - from).sqrMagnitude < (line[best].Place - from).sqrMagnitude) best = i;
            return best;
        }
    }
}
